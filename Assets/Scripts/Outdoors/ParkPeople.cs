using System.Collections.Generic;
using System.Linq;
using Shredmancer.Characters;
using Shredmancer.Days;
using Shredmancer.Hustle;
using Shredmancer.Pit;
using Shredmancer.Room;
using Shredmancer.Venue;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // Everybody in the Park without a name: the ones who walk, the ones on the benches, three with a frisbee that used
    // to be a cymbal, and a few who stand under the trees talking. Whoever makes music on the bridge says so here every
    // frame (Music), and then people stop, listen, and leave something in the case.
    // They're different every few hours, and the same ones if you come back sooner.
    public class ParkPeople : MonoBehaviour
    {
        public static ParkPeople Here { get; private set; } // null outside the Park

        const float StayFor = 3f;            // hours, for the ones who sit
        const float OutOfSight = 32f;        // metres. Closer than that nobody vanishes or appears
        const float LookEvery = 0.5f;        // seconds
        const float BenchesTaken = 0.3f;     // of all of them, by day
        const float ThrowTime = 1.5f, HoldTime = 1.3f; // seconds the frisbee is in the air, and in somebody's hands
        const float SongIsOver = 9f;         // seconds they wait for the next one
        const float RowOne = 3.2f, RowTwo = 4.45f; // metres from who plays

        // CLAUDE WROTE THESE: placeholders
        static readonly string[] Seen =
        {
            "They've named the ducks. All six. After drummers.",
            "Asleep, or meditating. The ducks are giving them space either way.",
            "They're feeding the ducks pizza crust, one crumb at a time.",
            "They look at the stone like it owes them something.",
        };

        class Group { public Transform root; public bool wanted; }

        readonly List<ParkWalker> walkers = new List<ParkWalker>();
        readonly List<WindmillBody> throwers = new List<WindmillBody>(), talkers = new List<WindmillBody>();
        Vector3[] slots;
        ParkWalker[] taken;
        Group play, talk;
        Transform frisbee, eyes, busker, box;
        int thrower, catcher = 1;
        float air, sinceLook, lastMusic = -99f, good, lastHour;
        System.Action<int> onTip;

        public System.Random Dice { get; } = new System.Random();
        public float BeatsPerSecond { get; private set; } = 1.6f;
        public bool MusicOn => Time.time - lastMusic < 0.4f;
        public int Listeners => walkers.Count(one => one.doing != ParkWalker.Doing.Walking);

        // How the place likes it, for whoever plays: 0 = nobody there, 1 = a full bridge that loves it.
        public float Room => slots == null ? 0f : Mathf.Clamp01(walkers.Where(one => one.doing == ParkWalker.Doing.Listening || one.doing == ParkWalker.Doing.Tipping).Sum(one => one.mood) / (slots.Length * 0.7f));

        // Before the player looks for things to press E on.
        void Awake()
        {
            Here = this;
            lastHour = DayClock.Hour;
            busker = Marker("Busker Spot");
            box = Marker("Busker Case");
            var player = FindFirstObjectByType<RoomPlayer>(FindObjectsInactive.Include);
            eyes = player != null ? player.eyes : transform;
            if (!PersonBuilder.Ready || busker == null || box == null) return;
            MakeSlots();
            var dice = new System.Random((int)(DayClock.Now / StayFor) * 7919 + 11);
            SitDown(dice);
            Frisbee(dice);
            UnderTheTrees(dice);
            Walkers(dice);
            Show(true);
        }

        void OnDestroy()
        {
            if (Here == this) Here = null;
        }

        static Transform Marker(string name)
        {
            GameObject found = GameObject.Find(name);
            return found != null ? found.transform : null;
        }

        // ---------- Making them ----------

        WindmillBody Make(System.Random dice, Transform parent, Vector3 place, float yaw)
        {
            WindmillBody body = PersonBuilder.Build(PersonRecipe.Random(dice.Next()), true);
            body.transform.SetParent(parent, false);
            body.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, yaw, 0f));
            body.standingFeet = body.wideFeet = ParkWalker.FeetApart;
            body.Pose(0f, 0f, 0f);
            PartMerger.Merge(body.transform, body.hips); // drawn in one go
            return body;
        }

        static CapsuleCollider Block(WindmillBody body)
        {
            var block = body.gameObject.AddComponent<CapsuleCollider>();
            block.radius = 0.2f;
            block.height = 1.8f;
            block.center = new Vector3(0f, 0.9f, 0f);
            return block;
        }

        static void HairStays(Component body)
        {
            foreach (HairLocks hair in body.GetComponentsInChildren<HairLocks>()) hair.Restart(); // it remembers where it grew
            foreach (HairStrands hair in body.GetComponentsInChildren<HairStrands>()) hair.Restart();
        }

        void SitDown(System.Random dice)
        {
            float hour = DayClock.Hour;
            float share = DayRules.Between(hour, 23f, 7f) ? 0f : ParkRules.PlayTime(hour) ? BenchesTaken : BenchesTaken * 0.5f;
            var buyers = FindObjectsByType<BuyerSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int line = dice.Next(Seen.Length);
            for (int i = 0; ; i++)
            {
                Transform bench = Marker("Bench " + i);
                if (bench == null) break;
                bool free = dice.NextDouble() < share;
                int who = dice.Next();
                if (!free || buyers.Any(buyer => buyer.place != null && Vector3.Distance(buyer.place.position, bench.position) < 1.5f)) continue;
                WindmillBody body = PersonBuilder.Build(PersonRecipe.Random(who), true);
                body.transform.SetParent(transform, false);
                var seat = new GameObject("Seat").transform;
                seat.SetParent(transform, false);
                seat.SetPositionAndRotation(bench.position + Vector3.up * 0.47f, bench.rotation);
                Lounger.Sit(body, seat, bench.position.y);
                HairStays(body);

                var spot = new GameObject("Somebody on a bench").AddComponent<ReadSpot>();
                spot.transform.SetParent(transform, false);
                spot.transform.position = seat.position;
                spot.boxCentre = new Vector3(0f, 0.45f, 0f);
                spot.boxSize = new Vector3(0.7f, 1.1f, 0.7f);
                spot.prompt = "look at them";
                spot.line = Seen[line = (line + 1) % Seen.Length];
            }
        }

        Group NewGroup(string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            return new Group { root = root };
        }

        void Frisbee(System.Random dice)
        {
            play = NewGroup("Frisbee");
            frisbee = Marker("Frisbee");
            for (int i = 0; i < 3; i++)
            {
                float turn = (i * 120f + 20f) * Mathf.Deg2Rad;
                Vector3 place = ParkMap.Feet(ParkMap.Meadow + new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * 5.6f);
                WindmillBody body = Make(dice, play.root, place, i * 120f + 200f);
                Block(body);
                throwers.Add(body);
            }
        }

        void UnderTheTrees(System.Random dice)
        {
            talk = NewGroup("Talking");
            Transform middle = Marker("Under The Trees");
            if (middle == null) return;
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f + 25f * (float)dice.NextDouble();
                Vector3 outwards = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                WindmillBody body = Make(dice, talk.root, ParkMap.Feet(middle.position + outwards * 1.0f), yaw + 180f);
                Block(body);
                talkers.Add(body);
            }
        }

        void Walkers(System.Random dice)
        {
            int most = Enumerable.Range(0, 24).Max(hour => ParkRules.Walkers(hour));
            for (int i = 0; i < most; i++)
            {
                bool trees = i % 2 == 0, outer = i % 4 < 3;
                float share = (float)dice.NextDouble(), degrees = outer ? Mathf.Lerp(-28f, 208f, share) : Mathf.Lerp(212f, 328f, share);
                Vector3 place = ParkMap.OnPath(trees, degrees);
                WindmillBody body = Make(dice, transform, place, 0f);
                var walker = body.gameObject.AddComponent<ParkWalker>();
                walker.body = body;
                walker.block = Block(body);
                walker.stroll = body.gameObject.AddComponent<Stroll>();
                walker.stroll.body = body;
                walker.stroll.turnSpeed = 150f;
                walker.trees = trees;
                walker.outer = outer;
                walker.way = dice.Next(2) * 2 - 1;
                walker.side = 0.45f + 0.5f * (float)dice.NextDouble();
                walker.Begin(this, eyes, 1.15f + 0.45f * (float)dice.NextDouble());
                walker.WalkOn();
                walkers.Add(walker);
            }
        }

        // ---------- Coming and going ----------

        // atOnce: nobody was looking, because you just came in, or waited.
        void Show(bool atOnce)
        {
            float hour = DayClock.Hour;
            bool wanted = ParkRules.PlayTime(hour);
            foreach (Group group in new[] { play, talk })
            {
                if (group == null || group.root.childCount == 0 || group.root.gameObject.activeSelf == wanted) continue;
                if (!atOnce && !Unseen(group.root.GetChild(0).position)) continue;
                group.root.gameObject.SetActive(wanted);
                if (wanted) HairStays(group.root);
            }
            if (frisbee != null && play != null) frisbee.gameObject.SetActive(play.root.gameObject.activeSelf);

            int want = ParkRules.Walkers(hour), now = walkers.Count(one => one.gameObject.activeSelf);
            foreach (ParkWalker walker in walkers)
            {
                bool on = walker.gameObject.activeSelf;
                if (now == want) break;
                if (on == now < want || on && walker.doing != ParkWalker.Doing.Walking || !atOnce && !Unseen(walker.transform.position)) continue;
                walker.gameObject.SetActive(!on);
                now += on ? -1 : 1;
                if (!on) HairStays(walker);
            }
        }

        bool Unseen(Vector3 place) => (place - eyes.position).sqrMagnitude > OutOfSight * OutOfSight;

        // ---------- Music ----------

        // Call it every frame while there's something to hear. howGood: 0 to 1. tipped: gets the dollars, one tip at a time.
        public void Music(float howGood, float beatsPerSecond, System.Action<int> tipped)
        {
            if (!MusicOn)
                foreach (ParkWalker walker in walkers) walker.deafUntil = 0f; // a new song, a new chance
            good = howGood;
            BeatsPerSecond = beatsPerSecond;
            lastMusic = Time.time;
            onTip = tipped;
        }

        // The last note. Whoever liked it claps, and pays up now.
        public void SongOver()
        {
            float wait = 1f;
            foreach (ParkWalker walker in walkers)
            {
                if (walker.doing != ParkWalker.Doing.Listening || walker.mood < ParkRules.ComesFor) continue;
                walker.Clap();
                if (walker.paid) continue;
                walker.patience = walker.listened + wait;
                wait += 1.4f; // one after the other
            }
        }

        // Asked at a corner.
        public bool CallsFrom(ParkWalker walker) => MusicOn && good >= ParkRules.ComesFor && Time.time > walker.deafUntil && Dice.NextDouble() < 0.6;

        void MakeSlots()
        {
            var places = new List<Vector3>();
            foreach (float yaw in new[] { -14f, 14f, -42f, 42f }) places.Add(At(RowOne, yaw));
            foreach (float yaw in new[] { 0f, -20f, 20f, -40f, 40f }) places.Add(At(RowTwo, yaw));
            slots = places.ToArray();
            taken = new ParkWalker[slots.Length];

            Vector3 At(float metres, float yaw) => ParkMap.Feet(busker.position + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * metres);
        }

        void Audience()
        {
            bool on = MusicOn;
            float quiet = Time.time - lastMusic;
            foreach (ParkWalker walker in walkers)
            {
                if (!walker.gameObject.activeSelf) continue;
                switch (walker.doing)
                {
                    case ParkWalker.Doing.Walking:
                        if (on && good >= ParkRules.ComesFor) Consider(walker);
                        break;

                    case ParkWalker.Doing.Listening:
                        walker.listened += LookEvery;
                        if (on) walker.mood = Mathf.MoveTowards(walker.mood, good, 0.09f * LookEvery);
                        if (walker.mood < ParkRules.LeavesBelow || quiet > SongIsOver) Leave(walker);
                        else if (walker.listened > walker.patience && walker.mood >= ParkRules.ComesFor) Pay(walker);
                        break;

                    case ParkWalker.Doing.Coming:
                        if (quiet > SongIsOver) Leave(walker);
                        break;
                }
            }
        }

        void Consider(ParkWalker walker)
        {
            float far = walker.ToBridge;
            if (!walker.OnPondPath || Time.time < walker.deafUntil || Mathf.Abs(far) > ParkRules.HearsYou) return;
            int slot = System.Array.IndexOf(taken, null);
            if (slot < 0) return;
            if (Dice.NextDouble() > ParkRules.StopChance)
            {
                walker.deafUntil = Time.time + 60f;
                return;
            }
            taken[slot] = walker;
            walker.mood = Mathf.Max(good * 0.9f, ParkRules.ComesFor);
            walker.paid = false;
            walker.patience = Mathf.Lerp(ParkRules.ListensAtLeast, ParkRules.ListensAtMost, (float)Dice.NextDouble());
            walker.ComeTo(slots[slot], busker.position, slot);
        }

        void Leave(ParkWalker walker)
        {
            if (walker.slot >= 0) taken[walker.slot] = null;
            walker.deafUntil = Time.time + 90f;
            walker.WalkOn();
        }

        void Pay(ParkWalker walker)
        {
            Vector3 place = ParkMap.Feet(box.position + new Vector3(Mathf.Clamp(walker.transform.position.x, -0.45f, 0.45f), 0f, 0.72f));
            int dollars = ParkRules.Tip(walker.mood, Dice);
            System.Action<int> to = onTip;
            walker.paid = true;
            walker.GoAndTip(place, slots[walker.slot], busker.position, () =>
            {
                AddCoins(dollars);
                to?.Invoke(dollars);
            }, () =>
            {
                walker.patience = walker.listened + ParkRules.ListensAtMost * 1.5f;
                if (Dice.NextDouble() > ParkRules.StaysChance) Leave(walker);
                else if (MusicOn && good > ParkRules.WildFrom && Dice.NextDouble() < ParkRules.WildChance) walker.GoWild();
            });
        }

        // What's in the case is what people put there.
        void AddCoins(int dollars)
        {
            Transform coin = box.Find("Coin");
            if (coin == null || box.childCount > 90) return;
            for (int i = 0; i < Mathf.Min(dollars, 4); i++)
            {
                Transform one = Instantiate(coin, box);
                one.localPosition = new Vector3(0.28f * ((float)Dice.NextDouble() - 0.5f), 0.036f + 0.003f * i, 0.8f * ((float)Dice.NextDouble() - 0.5f));
            }
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (slots == null) return;
            float hour = DayClock.Hour;
            sinceLook += Time.deltaTime;
            bool jumped = Mathf.Abs(Mathf.DeltaAngle(hour * 15f, lastHour * 15f)) > 15f * 0.02f; // you're waiting, or you slept
            if (sinceLook >= LookEvery || jumped)
            {
                Show(jumped);
                Audience();
                sinceLook = 0f;
            }
            lastHour = hour;
            if (play != null && play.root.gameObject.activeSelf && (ParkMap.Meadow - eyes.position).sqrMagnitude < 60f * 60f) PlayFrisbee();
            if (talkers.Count > 0 && talk.root.gameObject.activeSelf && (talkers[0].transform.position - eyes.position).sqrMagnitude < 40f * 40f) Talk();
        }

        void PlayFrisbee()
        {
            air += Time.deltaTime;
            if (air > ThrowTime + HoldTime)
            {
                air = 0f;
                thrower = catcher; // whoever caught it throws it next
                catcher = (thrower + 1 + Dice.Next(2)) % 3;
            }
            float flight = Mathf.Clamp01((air - HoldTime) / ThrowTime);
            for (int i = 0; i < 3; i++) PoseThrower(i, flight);
            Vector3 from = Hand(throwers[thrower]), to = Hand(throwers[catcher]);
            Vector3 aside = Vector3.Cross(Vector3.up, to - from).normalized;
            float arc = Mathf.Sin(flight * Mathf.PI);
            frisbee.position = Vector3.Lerp(from, to, flight) + Vector3.up * (0.9f * arc) + aside * (0.8f * arc);
            frisbee.rotation = Quaternion.Euler(12f * arc, Time.time * (flight > 0f && flight < 1f ? 900f : 0f), 14f * arc);
        }

        static Vector3 Hand(WindmillBody body) => body.arms[1].end.position + body.transform.forward * 0.12f;

        void PoseThrower(int i, float flight)
        {
            WindmillBody body = throwers[i];
            Vector3 way = throwers[i == thrower ? catcher : thrower].transform.position - body.transform.position;
            way.y = 0f;
            body.transform.rotation = Quaternion.RotateTowards(body.transform.rotation, Quaternion.LookRotation(way), 200f * Time.deltaTime);
            ParkWalker.PosePerson(body, 0f, 0f, 0f, 0f);
            if (i == thrower)
            {
                float swing = Mathf.Clamp01((air - HoldTime + 0.5f) / 0.5f); // from across the chest to far out
                Vector3 ready = Vector3.Lerp(new Vector3(0.2f, 1.35f + body.rise, 0.55f), new Vector3(-0.22f, 1.12f + body.rise, 0.38f), air / 0.5f);
                ParkWalker.Reach(body, 1, Vector3.Lerp(ready, new Vector3(0.42f, 1.2f + body.rise, 0.5f), Mathf.SmoothStep(0f, 1f, swing)) + Vector3.forward * body.bellyDepth);
            }
            else if (i == catcher)
                ParkWalker.Reach(body, 1, Vector3.Lerp(body.arms[1].end.localPosition, new Vector3(0.2f, 1.35f + body.rise, 0.55f), Mathf.SmoothStep(0f, 1f, flight * 2f)));
        }

        void Talk()
        {
            for (int i = 0; i < talkers.Count; i++)
            {
                WindmillBody body = talkers[i];
                int speaker = (int)(Time.time / 4.3f) % talkers.Count;
                ParkWalker.PosePerson(body, 0f, 0f, 0f, 0f);
                Vector3 to = body.transform.InverseTransformPoint(talkers[speaker].transform.position);
                float t = Time.time * 2.2f + i;
                if (i != speaker) body.neck.localRotation = Quaternion.Euler(4f * Mathf.Sin(t), Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -50f, 50f), 0f);
                else ParkWalker.Reach(body, 1, new Vector3(0.26f + 0.08f * Mathf.Sin(t * 1.3f), 1.15f + body.rise + 0.1f * Mathf.Sin(t), 0.36f + body.bellyDepth));
            }
        }
    }
}
