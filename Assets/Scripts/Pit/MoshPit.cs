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
    public partial class MoshPit : MonoBehaviour
    {
        [System.Serializable]
        public class Lane
        {
            public float x, back, width; // back: where the run-up starts
            [System.NonSerialized] public PitPerson taken;
        }

        [Header("Who's here")]
        [FormerlySerializedAs("watchers")]
        [Range(0, 200)] public int crowdSize = 10;   // everybody who isn't in the pit. Change it before you press Play
        public int moshers = 4;                      // in the pit
        [Range(0, 40)] public int hangingAround = 4; // at the bar, against the wall, chatting. On top of the crowd
        [Range(0, 30)] public int circleRunners = 12; // in a circle pit. The moshers get help from the crowd
        [Range(0, 12)] public int closeUps = 5;      // how many of the crowd get all their detail when you're near
        public float closeUpDistance = 2.2f;         // and how near that is

        [Header("Filled in by the scene builder")]
        public BandShow band;
        public PitPlayer player;
        public PitCast cast;           // where the people come from
        public Material stillMaterial; // for those who only stand there

        public ParticleSystem puffs;   // what the smokers blow out
        public Mesh cupMesh, cigaretteMesh;
        public Material cup, cigarette;

        [Header("Where (metres)")]
        public Vector3 middle = new Vector3(-0.4f, 0f, 2.3f);
        public float radius = 1.8f;
        public Rect area = new Rect(-5.1f, -0.3f, 9f, 5.2f); // the free floor, seen from above: X and Z
        public Rect hall = new Rect(-6.4f, -0.5f, 12.8f, 8.3f); // everything they can walk on
        public CrowdSpot[] spots = new CrowdSpot[0]; // for hanging around
        [Header("The stage")]
        public Rect deck = new Rect(-4.4f, -6.6f, 8.8f, 6f); // seen from above. The crowd stands on the +Z side
        public float deckHeight = 0.8f;
        public Lane[] lanes =              // the ways up between the monitors, with room for a run-up
        {
            new Lane { x = 0.08f, back = -2.5f, width = 1.5f }, new Lane { x = -2.22f, back = -2.2f, width = 0.35f }, new Lane { x = 2.3f, back = -1.9f, width = 0.3f },
        };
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
        readonly List<PitMosher> aloft = new List<PitMosher>(); // on the stage, or on top of everybody
        readonly List<CrowdSurf> surfs = new List<CrowdSurf>();
        readonly StillCrowd still = new StillCrowd();
        const float LongestStep = 1f / 100f;
        const int MostCatchers = 4; // awake around the pit to shove people back in
        float nextLook, nextNearby, ringTurn;
        Light lamp;
        float lampLevel, dark;
        bool bandWasPlaying;
        bool pretend; // no band, but they were asked to do something anyway

        public bool Playing { get; private set; }
        public float Energy { get; private set; } // 0 = standing around, 1 = the pit is going
        public bool Moshing => Energy > 0.4f && Move != CrowdMove.Watch;
        public CrowdMove Move { get; private set; } = CrowdMove.Mosh; // what the pit is doing
        public bool BlockDrill { get; set; }    // everybody in the pit keeps their arms up, and everybody comes for you
        public PitMosher InTheMiddle { get; private set; } // of the circle pit
        public float SecondsPerNod { get; private set; } = 0.46f;
        public Vector3 CircleMiddle => (InTheMiddle != null && !InTheMiddle.IsDown ? InTheMiddle.position : middle) + Vector3.up * 1.25f;
        public float Beat { get; private set; }
        public int BeatsPerNod { get; private set; } = 1;
        public float Pace { get; private set; } = 1f; // fast songs, fast feet
        public float Floor => transform.position.y;

        // Before Start, so the player's list of things to press E on has everybody in it.
        void Awake()
        {
            sounds = GetComponent<PitSounds>();
            if (cast == null) cast = GetComponent<PitCast>();
            lamp = GetComponentInChildren<Light>();
            if (lamp != null) lampLevel = lamp.intensity;
            FindTheDoor();
            MeetTheBarGuy();
            var hangers = SpotsToFill(hangingAround);
            int atTheEdge = Mathf.Min(crowdSize * 2 / 5, Mathf.RoundToInt(5f * radius)); // about a metre and a half each
            for (int i = 0; i < moshers + hangers.Count + crowdSize; i++)
            {
                bool moshes = i < moshers;
                CrowdSpot spot = !moshes && i < moshers + hangers.Count ? hangers[i - moshers] : null;
                int standing = i - moshers - hangers.Count;
                WindmillBody body = cast.Make(i);
                float size = cast.RadiusOf(body);
                Vector3 home = Vector3.zero;
                if (moshes) home = StartInPit(i);
                else if (spot == null && !FindSpot(size, standing < atTheEdge, out home))
                {
                    Destroy(body.gameObject);
                    Debug.Log($"[Pit] The floor is full with {standing} people around the pit.");
                    break;
                }
                body.transform.SetParent(transform, false);
                var person = body.gameObject.AddComponent<PitMosher>();
                person.mass = cast.MassOf(body);
                person.radius = size;
                person.Join(this, body, moshes, home, (float)i / Mathf.Max(1, moshers), spot, stillMaterial != null ? still : null);
                Welcome(person);
                if (moshes) inThePit.Add(person);
            }
            RememberTheRounds();
            player.pit = this;
            people.Add(player);
            inThePit.Add(player);
            if (stillMaterial == null) return;
            still.Finish(transform, stillMaterial);
            foreach (PitMosher person in crowd) person.Sleep(); // moshers don't
            SendSomeHome();
        }

        void Welcome(PitMosher person)
        {
            crowd.Add(person);
            people.Add(person);
            person.Number = nextNumber++;
            CrowdHabits.Decide(person, false);
            HelpSpot.Make(person, transform);
        }

        // Others come and go. He's always there, with a beer, at the end of the bar, listening.
        void MeetTheBarGuy()
        {
            CrowdSpot place = System.Array.FindLast(spots, spot => spot.move == CrowdMove.HangAtBar);
            WindmillBody body = place != null ? cast.MakeBarGuy() : null;
            if (body == null) return;
            body.transform.SetParent(transform, false);
            BarGuy = body.gameObject.AddComponent<PitMosher>();
            BarGuy.mass = cast.MassOf(body);
            BarGuy.radius = cast.RadiusOf(body);
            BarGuy.IsBarGuy = true;
            BarGuy.Join(this, body, false, Vector3.zero, 0f, place, null); // no simple copy: he's worth it
            Welcome(BarGuy);
        }

        void OnDestroy() => still.Clear();

        // ---- what others can ask for: the keys in CrowdKeys now, the genre critic later

        // Mosh, CirclePit, Jump, or Watch for no pit at all. Everybody who's in it joins in.
        // Without a band they do it to a beat of their own, until you ask for Watch.
        public void StartPit(CrowdMove move)
        {
            Move = move;
            BlockDrill = false;
            pretend = move != CrowdMove.Watch && !MusicPlays;
            foreach (PitMosher person in crowd) if (person.Recruit) person.LeavePit();
            InTheMiddle = null;
            if (move != CrowdMove.CirclePit) return;

            // One in the middle, and as many around them as there's room for.
            InTheMiddle = crowd.Find(person => person.Moshes);
            int runners = Mathf.Min(circleRunners, Mathf.RoundToInt(2f * Mathf.PI * radius * 0.8f / 0.95f));
            var free = new List<PitMosher>(crowd);
            free.RemoveAll(person => person.Moshes || person.Busy || !person.OnTheFloor);
            free.Sort((a, b) => Flat(a.position - middle).sqrMagnitude.CompareTo(Flat(b.position - middle).sqrMagnitude));
            for (int i = 0; i < free.Count && moshers - 1 + i < runners; i++) free[i].JoinPit();
        }

        // Asks one person to do something. False if there's no free spot for it.
        public bool Send(PitMosher person, CrowdMove move)
        {
            if (person.IsBarGuy) return false; // he's fine where he is
            if (move == CrowdMove.Leave) return Leave(person);
            if (move == CrowdMove.ClimbStage || move == CrowdMove.StageDive || move == CrowdMove.Crowdsurf)
            {
                if (!person.OnTheFloor) return false;
                person.LeavePit();
                return person.LeaveTheFloor(move);
            }
            if (person.Busy) return false; // one thing at a time
            if (move == CrowdMove.CirclePit || move == CrowdMove.Mosh)
            {
                person.JoinPit();
                return true;
            }
            if (move == CrowdMove.Watch || move == CrowdMove.Jump)
            {
                Vector3 place = person.home;
                if (!person.OnTheFloor && BetterPlace(person, true, ref place)) person.BackToTheFloor(place);
                person.LeavePit();
                person.Jumps = move == CrowdMove.Jump;
                return true;
            }
            CrowdSpot spot = FreeSpot(move);
            if (spot == null) return false;
            person.LeavePit();
            person.HangAround(spot);
            return true;
        }

        // The same, for whoever stands closest to you with nothing better to do. Null if nobody can.
        public PitMosher SendSomebody(CrowdMove move)
        {
            PitMosher nearest = Nearest(player.transform.position, float.PositiveInfinity, person => !person.Moshes && person.OnTheFloor && !person.IsDown && !person.Busy && !person.Leaving);
            return nearest != null && Send(nearest, move) ? nearest : null;
        }

        public PitMosher Nearest(Vector3 place, float within, System.Predicate<PitMosher> fits)
        {
            PitMosher nearest = null;
            float best = within;
            foreach (PitMosher person in crowd)
            {
                float distance = Flat(person.position - place).magnitude;
                if (distance >= best || !fits(person)) continue;
                nearest = person;
                best = distance;
            }
            return nearest;
        }

        // ---- off the floor

        public CrowdSurf StartSurf(PitPerson rider, Vector3 where)
        {
            var surf = new CrowdSurf(this, rider, where);
            surfs.Add(surf);
            return surf;
        }

        public void EndSurf(CrowdSurf surf)
        {
            surf.End();
            surfs.Remove(surf);
        }

        public Lane FreeLane(Vector3 from)
        {
            Lane nearest = null;
            foreach (Lane lane in lanes)
                if (lane.taken == null && (nearest == null || Mathf.Abs(lane.x - from.x) < Mathf.Abs(nearest.x - from.x))) nearest = lane;
            return nearest;
        }

        // The closest place on the edge of the stage without a monitor on it.
        public float WayUp(float x)
        {
            float best = x, closest = float.PositiveInfinity;
            foreach (Lane lane in lanes)
            {
                float there = Mathf.Clamp(x, lane.x - lane.width * 0.5f, lane.x + lane.width * 0.5f);
                if (Mathf.Abs(there - x) >= closest) continue;
                closest = Mathf.Abs(there - x);
                best = there;
            }
            return best;
        }

        // Next to friends if there are any, or else the first one free.
        CrowdSpot FreeSpot(CrowdMove move)
        {
            CrowdSpot found = null;
            foreach (CrowdSpot spot in spots)
            {
                if (spot.move != move || spot.taken != null) continue;
                if (move == CrowdMove.Chat && System.Array.Exists(spots, other => other.move == move && other.group == spot.group && other.taken != null)) return spot;
                if (found == null) found = spot;
            }
            return found;
        }

        // Whole groups first, so nobody starts the evening talking to themselves.
        List<CrowdSpot> SpotsToFill(int count)
        {
            var groups = new List<List<CrowdSpot>>();
            foreach (CrowdSpot spot in spots)
            {
                List<CrowdSpot> group = spot.move == CrowdMove.Chat ? groups.Find(other => other[0].move == spot.move && other[0].group == spot.group) : null;
                if (group == null) groups.Add(group = new List<CrowdSpot>());
                group.Add(spot);
            }
            var fill = new List<CrowdSpot>();
            while (groups.Count > 0 && fill.Count < count)
            {
                int pick = Random.Range(0, groups.Count);
                if (fill.Count == 0 || fill.Count + groups[pick].Count <= count) fill.AddRange(groups[pick]);
                groups.RemoveAt(pick);
            }
            return fill;
        }

        public void Joined(PitMosher person) => inThePit.Add(person);
        public void Left(PitMosher person) => inThePit.Remove(person);

        public void Puff(Vector3 mouth)
        {
            if (puffs == null || player.OnStage) return;
            puffs.Emit(new ParticleSystem.EmitParams { position = mouth, applyShapeToPosition = false }, 3);
        }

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

        public Vector3 PlaceInRing(float place, float out_ = 0.8f) =>
            middle + Quaternion.Euler(0f, 360f * (place + ringTurn), 0f) * Vector3.forward * (radius * out_);

        void Update()
        {
            float time = Mathf.Min(Time.deltaTime, 0.05f);
            if (time <= 0f) return;
            ListenToTheBand();
            ComeAndGo();
            Habits();
            SettleTheCrowd();
            SendHelp();
            WakeTheCrowd();

            player.BeforeSteps(Time.deltaTime);
            int steps = Mathf.CeilToInt(time / LongestStep);
            for (int i = 0; i < steps; i++) Step(time / steps);
            player.AfterSteps();
            foreach (PitMosher person in crowd) person.Draw();
            DimForTheStage();
        }

        // From the stage you only see shapes in the dark. Nobody needs their details, or a shadow.
        void DimForTheStage()
        {
            float goal = player.OnStage || SeenFromStage ? 1f : 0f;
            if (dark == goal) return;
            dark = Mathf.MoveTowards(dark, goal, Time.deltaTime * 1.5f);
            still.Darken(dark);
            if (lamp != null) lamp.intensity = lampLevel * (1f - 0.8f * dark);
        }

        void ListenToTheBand()
        {
            // They'd calmed down, but this is a new song. When somebody directs, a pit is theirs to open.
            if (!Directed && band.Started && !bandWasPlaying && Move == CrowdMove.Watch) StartPit(CrowdMove.Mosh);
            bandWasPlaying = band.Started;
            Playing = MusicPlays;
            if (Playing)
            {
                bool other = ListensElsewhere;
                float tempo = other ? otherTempo : band.Tempo;
                BeatsPerNod = other ? tempo > band.halfTimeAbove ? 2 : 1 : band.BeatsPerNod;
                Beat = (float)((other ? otherBeats : band.Beats) % (64.0 * BeatsPerNod)); // wrapped, or it gets too coarse after a long song
                Pace = Mathf.Clamp(tempo / 130f, 0.8f, 1.25f);
                SecondsPerNod = 60f * BeatsPerNod / Mathf.Max(30f, tempo);
            }
            else if (pretend)
            {
                Playing = true;
                BeatsPerNod = 1;
                Pace = 1f;
                SecondsPerNod = 0.46f;
                Beat = Mathf.Repeat(Time.time / SecondsPerNod, 64f);
            }
            if (Move == CrowdMove.Watch) pretend = false;
            ringTurn = Mathf.Repeat(ringTurn + 0.09f * Pace * Time.deltaTime, 1f);
            Energy = Mathf.MoveTowards(Energy, Playing ? 1f : 0f, Time.deltaTime * (Playing ? 0.3f : 0.5f));
        }

        public void Step(float dt)
        {
            active.Clear();
            resting.Clear();
            aloft.Clear();
            foreach (PitPerson person in people)
            {
                if (person.Present) (person.Resting ? resting : active).Add(person);
                else if (person is PitMosher climber) aloft.Add(climber);
            }

            for (int i = surfs.Count - 1; i >= 0; i--) surfs[i].Step(dt);
            foreach (PitPerson person in active) person.Step(dt);
            foreach (PitMosher person in aloft) person.Step(dt);
            for (int i = 0; i < active.Count; i++)
            {
                if (!active[i].Present) continue; // just left
                for (int j = i + 1; j < active.Count; j++) Bump(active[i], active[j]);
                foreach (PitPerson person in resting) Bump(active[i], person);
            }
            foreach (PitMosher person in crowd)
                if (person.Present) KeepInside(person);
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
            a.Knock(a.Blocks(b) ? changeA * 0.4f : changeA, a.Blocks(b) ? 0.25f : 0.75f, b);
            b.Knock(b.Blocks(a) ? changeB * 0.4f : changeB, b.Blocks(a) ? 0.25f : 0.75f, a);
        }

        void KeepInside(PitMosher person)
        {
            Rect area = person.Limits;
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
            if (Random.value < (BlockDrill ? 1f : playerAppeal + 0.2f * Rowdy) && Reachable(who, player)) return player;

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
                // Running past isn't falling out.
                if (Move == CrowdMove.CirclePit && Vector3.Dot(other.velocity, (other.position - middle).normalized) < 1.5f) continue;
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
                if (!person.Asleep && !person.Watched && !person.Moshes && !person.Busy && person.OnTheFloor) catchers++;
            foreach (PitMosher person in crowd)
            {
                if (catchers >= MostCatchers) break;
                if (!person.Asleep || !person.OnTheFloor || SomebodyFallingOut(person, 0.8f, 1.8f) == null) continue;
                person.Wake();
                catchers++;
            }

            if (Time.time < nextNearby) return;
            nextNearby = Time.time + 0.2f;
            foreach (PitMosher person in crowd) person.Watched = false;
            if (player.OnStage || SeenFromStage) return;
            for (int i = 0; i < closeUps; i++)
            {
                PitMosher nearest = null;
                float best = float.PositiveInfinity;
                foreach (PitMosher person in crowd)
                {
                    if (person.Watched || person.Moshes || !person.Present) continue;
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
                    if (person.IsDown || person.Busy || person.Leaving || person.IsBarGuy || distance > best) continue;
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
