using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Somebody lying on top of the crowd. Nobody carries them anywhere: everyone who's within reach puts
    // their hands up, and passes them on to whoever is next. No people there, no hands, and down they come.
    // It starts as a promise (hands go up where somebody is about to land) and becomes a ride with Board.
    public class CrowdSurf
    {
        const int MostHands = 9, EnoughHands = 2;
        const float Reach = 0.80f;      // from your middle to their body
        const float SlipTime = 0.45f;   // seconds without enough hands before they go through
        const float Head = -0.70f, Feet = 0.85f; // along the body, from the belt

        public Vector3 position;        // on the floor, under their belt
        public Vector3 velocity;
        public Vector3 heading = Vector3.forward; // where the crowd is taking them
        public Vector3 along = Vector3.forward;   // from their head to their feet
        public float height;            // of the hands, in metres
        public float sideways;          // -1..1, how much of their weight hangs over the edge
        public float time;              // seconds they've been up
        public float pace = 1.05f;      // metres per second, with enough hands
        public bool steered;            // somebody else decides on the heading
        public PitPerson goal;          // who they're being passed to, or null
        public bool Riding { get; private set; }
        public int Hands { get; private set; }    // that actually hold them, right now
        public bool Slipped => Riding && slack > SlipTime;

        public readonly PitPerson rider;
        readonly MoshPit pit;
        readonly List<PitMosher> carriers = new List<PitMosher>();
        float slack, nextLook, nextTurn;
        Vector3 turnTo;

        public CrowdSurf(MoshPit pit, PitPerson rider, Vector3 where)
        {
            this.pit = pit;
            this.rider = rider;
            position = MoshPit.Flat(where) + Vector3.up * pit.Floor;
            height = HandHeight();
        }

        public void Board(float from, Vector3 speed)
        {
            Riding = true;
            height = from;
            velocity = MoshPit.Flat(speed);
            turnTo = heading;
            time = slack = 0f;
        }

        public void End()
        {
            foreach (PitMosher person in carriers) person.StopCarrying(this);
            carriers.Clear();
        }

        // The part of their body that's closest to somebody.
        Vector3 Nearest(Vector3 place) =>
            position + along * Mathf.Clamp(Vector3.Dot(MoshPit.Flat(place - position), along), Head, Feet);

        public float DistanceTo(Vector3 place) => MoshPit.Flat(place - Nearest(place)).magnitude;

        // Where to stand to hold them up: next to them, but no further than a step from your own place.
        public Vector3 PlaceFor(PitMosher person)
        {
            Vector3 close = Nearest(person.stood), aside = MoshPit.Flat(person.stood - close);
            float apart = rider is PitPlayer ? 0.48f : 0.36f; // so you don't get their hair in your eyes
            if (aside.magnitude < 0.05f) aside = new Vector3(along.z, 0f, -along.x);
            Vector3 step = close + aside.normalized * apart - person.stood;
            Vector3 place = person.stood + Vector3.ClampMagnitude(MoshPit.Flat(step), Riding ? 0.7f : 1.5f); // for a dive they have time to get there
            if (pit.player.Over != this) return place;
            // You're under there too, and you'd like to see something.
            Vector3 fromYou = MoshPit.Flat(place - pit.player.position);
            return fromYou.magnitude < 1.05f ? pit.player.position + (fromYou.sqrMagnitude > 0.01f ? fromYou.normalized : pit.player.Facing) * 1.05f : place;
        }

        public void Step(float dt)
        {
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.15f;
                FindHands();
            }

            Hands = 0;
            foreach (PitMosher person in carriers)
                if (!person.IsDown && DistanceTo(person.position) < Reach) Hands++;
            PitPlayer you = pit.player;
            if (Riding && rider != you)
            {
                if (you.Over == this) Hands += 2;
                else if (DistanceTo(you.position) < Reach) you.TakeOver(this);
            }
            if (!Riding) return;

            time += dt;
            slack = Hands >= EnoughHands ? Mathf.Max(0f, slack - 2f * dt) : slack + dt;
            float up = HandHeight() * (Hands >= EnoughHands ? 1f : 0.72f);
            height = Mathf.MoveTowards(height, up, dt * (0.25f + 2.5f * Mathf.Abs(up - height)));

            // Where the crowd takes them, and where their weight pulls them.
            if (!steered) FollowTheHands(dt);
            Vector3 across = Vector3.Cross(Vector3.up, heading);
            velocity = Vector3.MoveTowards(velocity, heading * (pace * Mathf.Clamp01(Hands / 4f)) + across * (sideways * 0.7f), dt * 3f);
            position += velocity * dt;

            Rect room = pit.area;
            const float edge = 0.7f;
            var kept = new Vector3(Mathf.Clamp(position.x, room.xMin + edge, room.xMax - edge), position.y, Mathf.Clamp(position.z, room.yMin + edge, room.yMax - edge));
            // Nobody carries them into the wall. They turn around.
            if (kept.x != position.x) heading.x = Mathf.Sign(kept.x - position.x) * Mathf.Max(0.5f, Mathf.Abs(heading.x));
            if (kept.z != position.z) heading.z = Mathf.Sign(kept.z - position.z) * Mathf.Max(0.5f, Mathf.Abs(heading.z));
            heading = MoshPit.Flat(heading).normalized;
            position = Vector3.MoveTowards(position, kept, dt * 3f);
        }

        // People pass them to where there are people.
        void FollowTheHands(float dt)
        {
            if (Time.time >= nextTurn)
            {
                nextTurn = Time.time + 0.4f;
                float best = float.NegativeInfinity;
                for (int i = 0; i < 12; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, i * 30f, 0f) * heading;
                    Vector3 next = position + way * 1.4f, further = position + way * 2.6f;
                    if (!pit.area.Contains(new Vector2(next.x, next.z))) continue;
                    float score = Mathf.Min(4, pit.HandsAt(next, 1f, this)) + 0.5f * Mathf.Min(4, pit.HandsAt(further, 1f, this)) + 1.5f * Vector3.Dot(way, heading);
                    if (goal != null) score += 4f * Vector3.Dot(way, MoshPit.Flat(goal.position - position).normalized);
                    if (score <= best) continue;
                    best = score;
                    turnTo = way;
                }
            }
            heading = Vector3.RotateTowards(heading, turnTo, 1.6f * dt, 0f).normalized;
        }

        // Arms stretched, and high enough to clear the tallest head.
        float HandHeight()
        {
            float sum = 0f, tallest = 0f;
            foreach (PitMosher person in carriers)
            {
                sum += person.height;
                tallest = Mathf.Max(tallest, person.height);
            }
            float average = carriers.Count > 0 ? sum / carriers.Count : 1.75f;
            float up = Mathf.Max(average * 1.12f, tallest * 1.04f);
            if (pit.player.Over == this) up = Mathf.Max(up, 1.98f); // clear of your eyes
            return pit.Floor + Mathf.Clamp(up, 1.75f, 2.2f);
        }

        void FindHands()
        {
            for (int i = carriers.Count - 1; i >= 0; i--)
            {
                PitMosher person = carriers[i];
                if (person.CanCarry(this) && DistanceTo(person.stood) < (Riding ? 1.6f : 2.4f)) continue;
                person.StopCarrying(this);
                carriers.RemoveAt(i);
            }
            // Those just ahead see it coming.
            Vector3 ahead = velocity * 0.5f;
            while (carriers.Count < MostHands)
            {
                PitMosher next = null;
                float best = Riding ? 1.4f : 2.2f;
                foreach (PitMosher person in pit.Crowd)
                {
                    float distance = DistanceTo(person.position - ahead);
                    if (distance >= best || !person.CanCarry(this) || carriers.Contains(person)) continue;
                    best = distance;
                    next = person;
                }
                if (next == null) return;
                carriers.Add(next);
                next.Carry(this);
            }
        }
    }
}
