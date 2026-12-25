using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Somebody lying on top of the crowd, and the people holding them up. The hands belong to whoever is
    // close: they walk along underneath, and hand over to the next ones when they can't keep up.
    // It starts as a promise (hands go up where somebody is about to land) and becomes a ride with Board.
    public class CrowdSurf
    {
        const int MostHands = 7, EnoughHands = 2;
        const float Reach = 1.15f;      // how close you have to be to carry any of the weight
        const float SlipTime = 0.45f;   // seconds without enough hands before they go through
        const float LookAround = 7f;    // how far away people come from

        public Vector3 position;        // on the floor, under their belt
        public Vector3 velocity;
        public Vector3 heading = Vector3.forward; // where the crowd is taking them
        public Vector3 along = Vector3.forward;   // from their head to their feet
        public float height;            // of the hands, in metres
        public float sideways;          // -1..1, how much of their weight hangs over the edge
        public float time;              // seconds they've been up
        public bool Riding { get; private set; }
        public int Hands { get; private set; }    // that actually hold them, right now
        public bool Slipped => Riding && slack > SlipTime;

        public readonly PitPerson rider;
        readonly MoshPit pit;
        readonly List<PitMosher> carriers = new List<PitMosher>();
        float slack, nextLook;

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
            time = slack = 0f;
        }

        public void End()
        {
            foreach (PitMosher person in carriers) person.StopCarrying(this);
            carriers.Clear();
        }

        // Three pairs along the body, and one at the head.
        public Vector3 PlaceOf(PitMosher person)
        {
            int i = carriers.IndexOf(person);
            if (i < 0) return person.position;
            Vector3 across = new Vector3(along.z, 0f, -along.x);
            float apart = rider is PitPlayer ? 0.48f : 0.38f; // so you don't get their hair in your eyes
            if (i == 6) return position - along * 1.15f;
            return position + across * (i % 2 == 0 ? -apart : apart) + along * (i / 2 == 0 ? 0f : i / 2 == 1 ? 0.72f : -0.66f);
        }

        public void Step(float dt)
        {
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.25f;
                FindHands();
            }

            Hands = 0;
            foreach (PitMosher person in carriers)
                if (!person.IsDown && MoshPit.Flat(person.position - position).magnitude < Reach) Hands++;
            if (!Riding) return;

            time += dt;
            slack = Hands >= EnoughHands ? Mathf.Max(0f, slack - 2f * dt) : slack + dt;
            float goal = HandHeight() * (Hands >= EnoughHands ? 1f : 0.72f);
            height = Mathf.MoveTowards(height, goal, dt * (0.25f + 2.5f * Mathf.Abs(goal - height)));

            // Where the crowd takes them, and where their weight pulls them.
            float pace = 1.05f * Mathf.Clamp01(Hands / 4f);
            Vector3 across = Vector3.Cross(Vector3.up, heading);
            velocity = Vector3.MoveTowards(velocity, heading * pace + across * (sideways * 0.7f), dt * 3f);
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
            return pit.Floor + Mathf.Clamp(Mathf.Max(average * 1.12f, tallest * 1.04f), 1.75f, 2.2f);
        }

        void FindHands()
        {
            for (int i = carriers.Count - 1; i >= 0; i--)
            {
                PitMosher person = carriers[i];
                bool tooSlow = Riding && MoshPit.Flat(person.position - position).magnitude > 2f;
                if (person.CanCarry(this) && !tooSlow) continue;
                person.StopCarrying(this);
                carriers.RemoveAt(i);
            }
            while (carriers.Count < MostHands)
            {
                PitMosher next = pit.Nearest(position + velocity * 0.6f, Riding ? 2.5f : LookAround, person => person.CanCarry(this) && !carriers.Contains(person));
                if (next == null) return;
                carriers.Add(next);
                next.Carry(this);
            }
        }
    }
}
