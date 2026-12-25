using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Venue;
using UnityEngine;
using UnityEngine.Serialization;

namespace Shredmancer.Pit
{
    // The crowd in front of the stage. When the band plays, a pit opens in the middle and the rest
    // stand around it. This makes the people, moves everybody in small steps, and works out who
    // bumps into whom. What each of them wants is in PitMosher.
    [DefaultExecutionOrder(50)] // after the band and the player have moved
    [RequireComponent(typeof(PitSounds))]
    public class MoshPit : MonoBehaviour
    {
        [Header("Who's here")]
        [FormerlySerializedAs("watchers")]
        [Range(0, 200)] public int crowdSize = 10;   // everybody who isn't in the pit. Change it before you press Play
        public int moshers = 4;                      // in the pit
        [Range(0, 12)] public int closeUps = 5;      // how many of the crowd get all their detail when you're near
        public float closeUpDistance = 2.2f;         // and how near that is

        [Header("Filled in by the scene builder")]
        public BandShow band;
        public PitPlayer player;
        public PitCast cast;           // where the people come from
        public Material stillMaterial; // for those who only stand there

        [Header("Where (metres)")]
        public Vector3 middle = new Vector3(-0.4f, 0f, 2.3f);
        public float radius = 1.8f;
        public Rect area = new Rect(-5.1f, -0.3f, 9f, 5.2f); // the free floor, seen from above: X and Z
        public Vector3 stage = new Vector3(0f, 0f, -2f);     // what people look at

        [Header("How rough it is")]
        public float shoveStrength = 3.4f;               // metres per second, for an average person on an average person
        [Range(0f, 1f)] public float tippiness = 0.15f;  // higher = people fall over sooner
        [Range(0f, 1f)] public float playerAppeal = 0.4f; // how often they come for you

        [System.NonSerialized] public PitSounds sounds;
        [System.NonSerialized] public readonly List<PitPerson> people = new List<PitPerson>(); // the player too

        [System.NonSerialized] public readonly List<PitPerson> active = new List<PitPerson>(); // everybody who isn't just standing there
        readonly List<PitPerson> resting = new List<PitPerson>();
        readonly List<PitMosher> crowd = new List<PitMosher>();
        readonly List<PitPerson> inThePit = new List<PitPerson>(); // the moshers and you
        readonly StillCrowd still = new StillCrowd();
        const float LongestStep = 1f / 100f;
        const int MostCatchers = 4; // awake around the pit to shove people back in
        float nextLook, nextNearby, ringTurn;

        public bool Playing { get; private set; }
        public float Energy { get; private set; } // 0 = standing around, 1 = the pit is going
        public bool Moshing => Energy > 0.4f;
        public float Beat { get; private set; }
        public int BeatsPerNod { get; private set; } = 1;
        public float Pace { get; private set; } = 1f; // fast songs, fast feet
        public float Floor => transform.position.y;

        // Before Start, so the player's list of things to press E on has everybody in it.
        void Awake()
        {
            sounds = GetComponent<PitSounds>();
            if (cast == null) cast = GetComponent<PitCast>();
            int atTheEdge = Mathf.Min(crowdSize * 2 / 5, Mathf.RoundToInt(5f * radius)); // about a metre and a half each
            for (int i = 0; i < moshers + crowdSize; i++)
            {
                bool moshes = i < moshers;
                WindmillBody body = cast.Make(i);
                float size = cast.RadiusOf(body);
                Vector3 home;
                if (moshes) home = StartInPit(i);
                else if (!FindSpot(size, i - moshers < atTheEdge, out home))
                {
                    Destroy(body.gameObject);
                    Debug.Log($"[Pit] The floor is full with {i - moshers} people around the pit.");
                    break;
                }
                body.transform.SetParent(transform, false);
                var person = body.gameObject.AddComponent<PitMosher>();
                person.mass = cast.MassOf(body);
                person.radius = size;
                person.Join(this, body, moshes, home, (float)i / moshers, stillMaterial != null ? still : null);
                crowd.Add(person);
                people.Add(person);
                HelpSpot.Make(person, transform);
                if (moshes) inThePit.Add(person);
            }
            player.pit = this;
            people.Add(player);
            inThePit.Add(player);
            if (stillMaterial == null) return;
            still.Finish(transform, stillMaterial);
            foreach (PitMosher person in crowd) person.Sleep(); // moshers don't
        }

        void OnDestroy() => still.Clear();

        // Moshers fill the pit like seeds in a sunflower.
        Vector3 StartInPit(int i)
        {
            float angle = i * 2.4f, far = radius * Mathf.Sqrt((i + 0.6f) / moshers);
            Vector3 place = middle + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * far;
            place.x = Mathf.Clamp(place.x, area.xMin + 0.4f, area.xMax - 0.4f);
            place.z = Mathf.Clamp(place.z, area.yMin + 0.4f, area.yMax - 0.4f);
            place.y = Floor;
            return place;
        }

        // Somewhere free outside the pit. Some want to stand right at the edge of it. The rest spread
        // out over the floor, a bit closer together towards the stage.
        bool FindSpot(float size, bool atTheEdge, out Vector3 spot)
        {
            spot = Vector3.zero;
            float best = float.NegativeInfinity;
            for (int tries = 0, found = 0; tries < 300 && found < (atTheEdge ? 60 : 25); tries++)
            {
                var place = new Vector3(Random.Range(area.xMin + size, area.xMax - size), Floor, Random.Range(area.yMin + size, area.yMax - size));
                float fromPit = Flat(place - middle).magnitude - radius - size - 0.15f;
                if (fromPit < 0f || Flat(place - player.transform.position).magnitude < size + 0.6f || !Free(place, size + 0.08f)) continue;
                found++;
                float elbowRoom = 3f;
                foreach (PitMosher person in crowd)
                    if (!person.Moshes) elbowRoom = Mathf.Min(elbowRoom, Flat(person.position - place).magnitude);
                float score = atTheEdge ? Mathf.Min(elbowRoom, 1.2f) - fromPit : elbowRoom * (1.3f - 0.6f * Flat(place - stage).magnitude / (area.height + area.width));
                if (score <= best) continue;
                best = score;
                spot = place;
            }
            return best > float.NegativeInfinity;
        }

        bool Free(Vector3 place, float size)
        {
            foreach (PitMosher person in crowd)
                if (!person.Moshes && Flat(person.position - place).magnitude < person.radius + size) return false;
            return true;
        }

        public Vector3 PlaceInRing(float place) =>
            middle + Quaternion.Euler(0f, 360f * (place + ringTurn), 0f) * Vector3.forward * (radius * 0.8f);

        void Update()
        {
            float time = Mathf.Min(Time.deltaTime, 0.05f);
            if (time <= 0f) return;
            ListenToTheBand();
            SendHelp();
            WakeTheCrowd();

            player.BeforeSteps(Time.deltaTime);
            int steps = Mathf.CeilToInt(time / LongestStep);
            for (int i = 0; i < steps; i++) Step(time / steps);
            player.AfterSteps();
            foreach (PitMosher person in crowd) person.Draw();
        }

        void ListenToTheBand()
        {
            Playing = band.Started;
            if (Playing)
            {
                BeatsPerNod = band.BeatsPerNod;
                Beat = (float)(band.Beats % (64.0 * BeatsPerNod)); // wrapped, or it gets too coarse after a long song
                Pace = Mathf.Clamp(band.Tempo / 130f, 0.8f, 1.25f);
            }
            ringTurn = Mathf.Repeat(ringTurn + 0.09f * Pace * Time.deltaTime, 1f);
            Energy = Mathf.MoveTowards(Energy, Playing ? 1f : 0f, Time.deltaTime * (Playing ? 0.3f : 0.5f));
        }

        public void Step(float dt)
        {
            active.Clear();
            resting.Clear();
            foreach (PitPerson person in people)
                if (person.Present) (person.Resting ? resting : active).Add(person);

            foreach (PitPerson person in active) person.Step(dt);
            for (int i = 0; i < active.Count; i++)
            {
                for (int j = i + 1; j < active.Count; j++) Bump(active[i], active[j]);
                foreach (PitPerson person in resting) Bump(active[i], person);
            }
            foreach (PitMosher person in crowd) KeepInside(person);
        }

        void Bump(PitPerson a, PitPerson b)
        {
            if (a.IsDown && b.IsDown) return;
            Vector3 between = Flat(b.position - a.position);
            float room = a.radius + b.radius;
            if (between.sqrMagnitude >= room * room) return;
            float distance = between.magnitude;
            a.Pushed();
            b.Pushed();
            Vector3 direction = distance > 0.001f ? between / distance : Vector3.right;

            // Move them apart. The lighter one moves most.
            float shareA = b.mass / (a.mass + b.mass);
            if (a.IsDown) shareA = 0f;
            if (b.IsDown) shareA = 1f;
            float overlap = (room - distance) * 0.35f;
            a.position -= direction * (overlap * shareA);
            b.position += direction * (overlap * (1f - shareA));
            if (a.IsDown || b.IsDown) return;

            float closing = -Vector3.Dot(b.velocity - a.velocity, direction);
            if (closing <= 0f) return;
            float bounce = closing > 0.8f ? Mathf.Max(a.bounce, b.bounce) : 0f;
            float force = (1f + bounce) * closing / (1f / a.mass + 1f / b.mass);
            Vector3 changeA = direction * (-force / a.mass), changeB = direction * (force / b.mass);
            if (closing < 1f) // only brushing past
            {
                a.velocity += changeA;
                b.velocity += changeB;
                return;
            }
            sounds.Play(PitSounds.Kind.Bump, (a.position + b.position) * 0.5f + Vector3.up, closing / 6f);
            a.Knock(changeA, 0.75f, b);
            b.Knock(changeB, 0.75f, a);
        }

        void KeepInside(PitPerson person)
        {
            Vector3 p = person.position, v = person.velocity;
            if (p.x < area.xMin + person.radius) Wall(ref p.x, ref v.x, area.xMin + person.radius, 1f);
            if (p.x > area.xMax - person.radius) Wall(ref p.x, ref v.x, area.xMax - person.radius, -1f);
            if (p.z < area.yMin + person.radius) Wall(ref p.z, ref v.z, area.yMin + person.radius, 1f);
            if (p.z > area.yMax - person.radius) Wall(ref p.z, ref v.z, area.yMax - person.radius, -1f);
            person.position = p;
            person.velocity = v;
        }

        static void Wall(ref float place, ref float speed, float edge, float inward)
        {
            place = edge;
            if (speed * inward < 0f) speed *= -0.3f;
        }

        // ---- questions the moshers ask

        // Somebody upright in the pit, with room for a run-up. Out of a few it takes whoever is most
        // straight across, or everybody ends up in the same corner.
        public PitPerson SomebodyToMosh(PitPerson who)
        {
            // You came here to be shoved, so they pick you more often than each other.
            if (Random.value < playerAppeal && Reachable(who, player)) return player;

            PitPerson best = null;
            float bestAcross = float.NegativeInfinity;
            Vector3 inwards = middle - who.position;
            for (int tries = 0; tries < 6; tries++)
            {
                PitPerson other = inThePit[Random.Range(0, inThePit.Count)];
                if (!Reachable(who, other)) continue;
                float across = Vector3.Dot(other.position - who.position, inwards);
                if (across <= bestAcross) continue;
                best = other;
                bestAcross = across;
            }
            return best;
        }

        static bool Reachable(PitPerson who, PitPerson other)
        {
            if (other == who || !other.Present || !other.InPit) return false;
            float distance = Flat(other.position - who.position).magnitude;
            return distance > 0.9f && distance < 4f;
        }

        // Whoever is flying out of the pit towards you.
        public PitPerson SomebodyFallingOut(PitPerson who, float reach = 0.5f, float speed = 0.8f)
        {
            foreach (PitPerson other in inThePit)
            {
                if (!other.Present || !other.InPit) continue;
                Vector3 way = Flat(who.position - other.position);
                float distance = way.magnitude;
                if (distance < who.radius + other.radius + reach && Vector3.Dot(other.velocity, way) > speed * distance) return other;
            }
            return null;
        }

        // Most of the crowd is asleep on its feet. Those closest to you wake up, and so does whoever is
        // about to get a mosher in the face. A shove or a call for help wakes them too.
        void WakeTheCrowd()
        {
            int catchers = 0;
            foreach (PitMosher person in crowd)
                if (!person.Asleep && !person.Watched && !person.Moshes) catchers++;
            foreach (PitMosher person in crowd)
            {
                if (catchers >= MostCatchers) break;
                if (!person.Asleep || SomebodyFallingOut(person, 0.8f, 1.8f) == null) continue;
                person.Wake();
                catchers++;
            }

            if (Time.time < nextNearby) return;
            nextNearby = Time.time + 0.2f;
            foreach (PitMosher person in crowd) person.Watched = false;
            for (int i = 0; i < closeUps; i++)
            {
                PitMosher nearest = null;
                float best = float.PositiveInfinity;
                foreach (PitMosher person in crowd)
                {
                    if (person.Watched || person.Moshes) continue;
                    float distance = Flat(person.position - player.transform.position).magnitude;
                    if (!person.Asleep) distance -= 0.4f; // or they'd keep swapping places
                    if (distance > closeUpDistance || distance > best) continue;
                    nearest = person;
                    best = distance;
                }
                if (nearest == null) return;
                nearest.Watched = true;
                nearest.Wake();
            }
        }

        // The nearest free pair of hands goes to whoever is on the floor.
        void SendHelp()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.4f;
            foreach (PitPerson fallen in people)
            {
                if (!fallen.Present || !fallen.NeedsHand || fallen.helper != null) continue;
                PitMosher nearest = null;
                float best = 4f;
                foreach (PitMosher person in crowd)
                {
                    float distance = Flat(person.position - fallen.position).magnitude;
                    if (person.IsDown || person.Busy || distance > best) continue;
                    nearest = person;
                    best = distance;
                }
                if (nearest != null) nearest.GoHelp(fallen);
            }
        }

        public void Fell(PitPerson person) => sounds.Play(PitSounds.Kind.Floor, person.position, 1f);

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // The free floor and the pit, in the Scene view.
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f);
            Gizmos.DrawWireCube(new Vector3(area.center.x, 1f, area.center.y), new Vector3(area.width, 2f, area.height));
            Gizmos.DrawWireSphere(middle, radius);
        }
    }
}
