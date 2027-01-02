using System.Collections.Generic;
using Shredmancer.Room;
using Shredmancer.Story;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // Six ducks going round and round the pond, each on a loop of their own. Bread in the water is worth a race: whoever
    // gets there eats, until it's gone, and then they go back to their loops.
    // This also brings along what belongs to feeding them: the machine, the bread in your hands, and under Cain the
    // ducklings. So it all comes and goes with the pond, and the scene doesn't have to be built again for it.
    public class Ducks : MonoBehaviour
    {
        const float Speed = 0.35f;                    // metres per second, on their loops
        const float Hurry = 1.7f, GoHome = 0.8f;      // for bread, and back again
        const float Turning = 240f;                   // degrees per second
        const float Apart = 0.42f;                    // metres between two of them
        const float BeakReach = 0.5f, PeckTime = 0.45f;
        const int HalfBites = 8, QuarterBites = 4;

        const float ThrowSpeed = 7f, ThrowUp = 0.35f, Gravity = 9.8f;
        const float FarEnough = -0.9f, SwimRoom = -0.5f; // from the shore, in metres. Below 0 is water
        const float FloatSize = 1.8f;                 // times what you hold, or you'd never see it from the bank
        const float BridgeHalf = 6f;                  // they fit under this much of the bridge, each way from its middle

        const int Ducklings = 5, Mother = 1;
        const float DucklingSize = 0.42f, InLine = 0.3f;

        class Swimmer
        {
            public Transform body;
            public Vector3 at;
            public float turn, size, sincePeck, peck; // peck: how far its head is down, 0 to 1
        }

        class Crumb
        {
            public Transform thing;
            public Vector3 from, speed, at;
            public float age, lands, size;
            public int bites, all;
            public bool Floats => age >= lands;
        }

        readonly List<Swimmer> ducks = new List<Swimmer>(), little = new List<Swimmer>(), everybody = new List<Swimmer>();
        readonly List<Crumb> crumbs = new List<Crumb>();
        Transform feeding, nest;
        BreadMachine machine;

        // Before the player looks for things to press E on.
        void Awake()
        {
            for (int i = 0; i < transform.childCount; i++) ducks.Add(Swims(transform.GetChild(i), At(i, Time.time), At(i, Time.time + 0.5f)));
            feeding = DuckParts.Group("Feeding the ducks", transform.parent);
            machine = BreadMachine.Build(feeding);
            var hands = DuckParts.Group("Bread in hand", feeding).gameObject.AddComponent<BreadInHand>();
            hands.ducks = this;
            MakeDucklings();
            Follow();
            Race.Changed += Follow;
        }

        void OnDestroy() => Race.Changed -= Follow;

        static Swimmer Swims(Transform body, Vector3 at, Vector3 next) => new Swimmer
        {
            body = body,
            at = at,
            turn = Mathf.Atan2(next.x - at.x, next.z - at.z) * Mathf.Rad2Deg,
            size = body.localScale.x,
        };

        void MakeDucklings()
        {
            nest = DuckParts.Group("Ducklings", feeding);
            if (ducks.Count <= Mother) return;
            Swimmer mother = ducks[Mother];
            for (int i = 0; i < Ducklings; i++)
            {
                Transform body = Instantiate(mother.body, nest);
                body.name = "Duckling";
                body.localScale = Vector3.one * DucklingSize;
                foreach (Renderer part in body.GetComponentsInChildren<Renderer>())
                    if (part.name != "Beak") part.material.color = new Color(1f, 0.82f, 0.30f);
                Vector3 behind = Quaternion.Euler(0f, mother.turn, 0f) * Vector3.back;
                little.Add(Swims(body, mother.at + behind * (0.2f + InLine * (i + 1)), mother.at));
            }
        }

        // The world after the last act.
        void Follow()
        {
            machine.Refresh();
            bool born = Race.Mayor == Candidate.Cain;
            nest.gameObject.SetActive(born);
            everybody.Clear();
            everybody.AddRange(ducks);
            if (born) everybody.AddRange(little);
        }

        // ---------- Trying it out ----------

        void Start() => DevKeys.NewPage(this, "The race for Mayor")
            .Add(1, "Abel wins this act", () => Try(() => Race.EndAct(Candidate.Abel)))
            .Add(2, "Cain wins this act", () => Try(() => Race.EndAct(Candidate.Cain)))
            .Add(3, "Abel is the Mayor", () => Try(() => Race.Elect(Candidate.Abel)))
            .Add(4, "Cain is the Mayor", () => Try(() => Race.Elect(Candidate.Cain)))
            .Add(5, "start over: Act Zero", () => Try(Race.StartOver))
            .Add(6, "bread in your hand", () => PlayerSave.Current.bread = ParkRules.BreadThrows)
            .Add(7, "go to the bread machine", GoThere);

        static void Try(System.Action change)
        {
            change();
            var player = FindFirstObjectByType<RoomPlayer>();
            if (player == null) return;
            string bread = Race.Mayor == Candidate.Abel ? "no bread" : "bread is $" + ParkRules.BreadPrice;
            player.hud.Say(Race.Epilogue
                ? $"Epilogue, Mayor {Race.Mayor}: {bread}."
                : $"Act {Race.Act}. Acts won: Cain {Race.Wins(Candidate.Cain)}, Abel {Race.Wins(Candidate.Abel)}: {bread}.");
        }

        static void GoThere()
        {
            var player = FindFirstObjectByType<RoomPlayer>();
            if (player == null) return;
            var body = player.GetComponent<CharacterController>();
            body.enabled = false; // otherwise it moves the player straight back
            player.transform.position = BreadMachine.Stand + Vector3.up * 0.05f;
            body.enabled = true;
        }

        // ---------- Bread ----------

        // Whether a throw from here comes down in the water.
        public bool Reaches(Vector3 from, Vector3 look) => Flight(from, look, out _, out _);

        static bool Flight(Vector3 from, Vector3 look, out Vector3 speed, out float lands)
        {
            speed = (look + Vector3.up * ThrowUp).normalized * ThrowSpeed;
            float drop = from.y - ParkMap.WaterLevel;
            lands = (speed.y + Mathf.Sqrt(Mathf.Max(0f, speed.y * speed.y + 2f * Gravity * drop))) / Gravity;
            for (float t = 0f; t < lands; t += 0.03f) // not against the railing
            {
                Vector3 on = Along(from, speed, t);
                if (ParkMap.OnBridge(on.x, on.z) && on.y < ParkMap.Height(on.x, on.z) + 1.08f) return false;
            }
            Vector3 end = Along(from, speed, lands);
            return !ParkMap.OnBridge(end.x, end.z) && ParkMap.FromShore(end.x, end.z) < FarEnough;
        }

        static Vector3 Along(Vector3 from, Vector3 speed, float t) => from + speed * t + Vector3.down * (0.5f * Gravity * t * t);

        public void Throw(DuckParts.Slice slice, Vector3 from, Vector3 look)
        {
            if (!Flight(from, look, out Vector3 speed, out float lands)) return; // you looked away in the meantime
            Transform thing = DuckParts.Group("Bread", feeding);
            Transform bread = DuckParts.Bread(slice, thing, 0);
            bread.localPosition = -(Vector3)DuckParts.Middle(slice); // it turns around its own middle
            int bites = slice == DuckParts.Slice.LeftHalf ? HalfBites : QuarterBites;
            var crumb = new Crumb { thing = thing, from = from, speed = speed, at = from, lands = lands, size = 1f, bites = bites, all = bites };
            thing.position = from;
            crumbs.Add(crumb);
        }

        void Fly(Crumb crumb)
        {
            crumb.age += Time.deltaTime;
            float t = Mathf.Min(crumb.age, crumb.lands), share = t / crumb.lands;
            crumb.at = Along(crumb.from, crumb.speed, t);
            Vector3 place = crumb.at;
            if (crumb.Floats) place.y = ParkMap.WaterLevel + 0.012f + 0.008f * Mathf.Sin(crumb.age * 3f);
            crumb.size = Mathf.MoveTowards(crumb.size, Mathf.Lerp(0.45f, 1f, (float)crumb.bites / crumb.all), Time.deltaTime);
            crumb.thing.position = place;
            crumb.thing.localScale = Vector3.one * (Mathf.Lerp(1f, FloatSize, share) * crumb.size);
            crumb.thing.rotation = Quaternion.Euler(90f + 720f * (1f - share), crumb.from.x * 90f + crumb.age * 12f, 0f); // flat in the end
        }

        // ---------- Swimming ----------

        void Update()
        {
            foreach (Crumb crumb in crumbs) Fly(crumb);
            for (int i = 0; i < ducks.Count; i++)
            {
                Crumb crumb = Nearest(ducks[i].at, float.PositiveInfinity);
                if (crumb != null) Eat(ducks[i], crumb);
                else Swim(ducks[i], At(i, Time.time), GoHome);
            }
            if (nest.gameObject.activeSelf)
                for (int i = 0; i < little.Count; i++)
                {
                    Crumb crumb = Nearest(little[i].at, 1.2f);
                    if (crumb != null) Eat(little[i], crumb);
                    else Trail(little[i], i == 0 ? ducks[Mother] : little[i - 1]);
                }
            KeepApart();
            for (int i = 0; i < everybody.Count; i++) Show(everybody[i], i);

            for (int i = crumbs.Count - 1; i >= 0; i--)
            {
                if (crumbs[i].bites > 0) continue;
                Destroy(crumbs[i].thing.gameObject);
                crumbs.RemoveAt(i);
            }
        }

        Crumb Nearest(Vector3 place, float within)
        {
            Crumb nearest = null;
            foreach (Crumb crumb in crumbs)
            {
                if (!crumb.Floats || crumb.bites <= 0) continue;
                float far = Flat(crumb.at - place).magnitude;
                if (far >= within) continue;
                within = far;
                nearest = crumb;
            }
            return nearest;
        }

        void Eat(Swimmer duck, Crumb crumb)
        {
            Vector3 way = Flat(crumb.at - duck.at);
            float beak = 0.33f * duck.size; // from its middle
            if (way.magnitude > beak + BeakReach * 0.5f)
            {
                Swim(duck, crumb.at - way.normalized * beak * 0.8f, Hurry);
                duck.sincePeck = 0f;
                return;
            }
            Face(duck, way);
            duck.sincePeck += Time.deltaTime;
            duck.peck = Mathf.Sin(Mathf.Clamp01(duck.sincePeck / PeckTime) * Mathf.PI);
            if (duck.sincePeck < PeckTime) return;
            duck.sincePeck = 0f;
            crumb.bites--;
        }

        // Ducklings swim right behind whoever is in front of them.
        static void Trail(Swimmer duckling, Swimmer ahead)
        {
            Vector3 behind = Quaternion.Euler(0f, ahead.turn, 0f) * Vector3.back;
            Swim(duckling, ahead.at + behind * (InLine + 0.15f * (ahead.size - DucklingSize)), Hurry * 1.1f);
        }

        static void Swim(Swimmer duck, Vector3 goal, float fastest)
        {
            duck.peck = Mathf.MoveTowards(duck.peck, 0f, Time.deltaTime * 4f);
            Vector3 way = Flat(UnderTheBridge(duck.at, goal) - duck.at);
            float far = way.magnitude;
            if (far < 0.02f) return;
            Face(duck, way);
            Vector3 ahead = Quaternion.Euler(0f, duck.turn, 0f) * Vector3.forward;
            float facing = Mathf.Max(0.15f, Vector3.Dot(ahead, way / far)); // slower while it has to turn
            duck.at += ahead * (Mathf.Min(fastest, far * 1.5f) * facing * Time.deltaTime);
        }

        static void Face(Swimmer duck, Vector3 way) =>
            duck.turn = Mathf.MoveTowardsAngle(duck.turn, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Turning * Time.deltaTime);

        // The bridge is only high enough in the middle, so that's where they cross to the other side.
        static Vector3 UnderTheBridge(Vector3 from, Vector3 to)
        {
            float here = Side(from), there = Side(to);
            if (here * there >= 0f) return to;
            float x = Mathf.Lerp(from.x, to.x, here / (here - there));
            if (Mathf.Abs(x) <= BridgeHalf) return to;
            x = Mathf.Sign(x) * (BridgeHalf - 1f);
            float past = ParkMap.Radius + Mathf.Sign(there) * 1.5f;
            return new Vector3(x, to.y, ParkMap.Pond.z - Mathf.Sqrt(past * past - x * x));
        }

        static float Side(Vector3 place) => ParkMap.FromPond(place.x, place.z) - ParkMap.Radius;

        void KeepApart()
        {
            float give = Mathf.Min(0.5f, 6f * Time.deltaTime);
            for (int i = 0; i < everybody.Count; i++)
            {
                Swimmer one = everybody[i];
                for (int k = i + 1; k < everybody.Count; k++)
                {
                    Swimmer two = everybody[k];
                    Vector3 way = Flat(two.at - one.at);
                    float far = way.magnitude, room = Apart * (one.size + two.size) * 0.5f;
                    if (far >= room) continue;
                    way = far > 0.001f ? way / far : Vector3.right;
                    one.at -= way * ((room - far) * give);
                    two.at += way * ((room - far) * give);
                }
                float shore = ParkMap.FromShore(one.at.x, one.at.z) - SwimRoom;
                if (shore > 0f) one.at += Flat(ParkMap.Water - one.at).normalized * shore;
            }
        }

        static void Show(Swimmer duck, int i)
        {
            Vector3 place = duck.at;
            place.y = ParkMap.WaterLevel + 0.012f * Mathf.Sin(Time.time * 1.7f + i * 2f);
            float nod = 3f * Mathf.Sin(Time.time * 1.3f + i) + 28f * duck.peck;
            duck.body.SetPositionAndRotation(place, Quaternion.Euler(nod, duck.turn, 0f));
        }

        static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z);

        public static Vector3 At(int i, float time)
        {
            float size = 1.6f + 0.5f * i, turn = time * Speed / size * (i % 2 == 0 ? 1f : -1f) + i * 2.1f;
            var middle = new Vector3(ParkMap.Water.x - 6f + i * 2.4f, ParkMap.WaterLevel, ParkMap.Water.z + 6f + 2f * (i % 3));
            return middle + new Vector3(Mathf.Cos(turn) * size * 1.4f, 0f, Mathf.Sin(turn) * size + 0.4f * Mathf.Sin(turn * 2f));
        }
    }
}
