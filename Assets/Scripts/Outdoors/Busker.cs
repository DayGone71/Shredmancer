using System.Collections.Generic;
using System.Linq;
using Shredmancer.Characters;
using Shredmancer.Days;
using Shredmancer.Gear;
using Shredmancer.Story;
using Shredmancer.Tab;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // Leo Pitt. During his hours (ParkRules.LeoPlays, or LeoPlaysInBand) he plays on the bridge. He walks in through the gate, takes his
    // guitar off its stand, and when he's done he puts it back and walks home. He leaves it there, because this is his
    // bridge and everybody knows it. What he plays is in StreamingAssets/SongParts/Leo: put riffs in there, or change
    // them, and he plays those. It's always without an amp.
    [DefaultExecutionOrder(50)] // before the Stroll, which does the legs
    public class Busker : MonoBehaviour
    {
        public enum Doing { Away, Coming, Taking, Resting, Playing, Putting, Going }

        const float WalkSpeed = 1.45f, TakeTime = 1.5f, PutTime = 1.5f;
        const float Behind = 0.35f;       // from the stand to where he stands when he takes it, metres

        public GuitarModel guitar;
        public WindmillBody body;
        public Material strap, pick;

        public Doing Now { get; private set; } = Doing.Away;
        public bool AtTheBridge => Now == Doing.Taking || Now == Doing.Resting || Now == Doing.Playing || Now == Doing.Putting;
        public bool Talking { get; set; } // he stops playing for that
        public Transform Spot => spot;
        public Transform Rest => rest;
        public Transform Shelf { get; private set; } // what the guitar belongs to while nobody has it

        static readonly SaveFolder Folder = new SaveFolder("SongParts/Leo");

        readonly List<Riff> riffs = new List<Riff>();
        Guitarist hands;
        Stroll stroll;
        TabPlayer sound;
        CapsuleCollider block;
        Transform spot, rest;
        int next;
        float walk; // metres from outside the gate to his guitar
        float left; // seconds of this piece or this pause
        double beatsPerSecond = 1.5;

        void Start()
        {
            spot = GameObject.Find("Busker Spot").transform;
            rest = GameObject.Find("Guitar Rest").transform;
            Shelf = guitar.transform.parent;
            walk = LengthOf(WayToTheStand());
            hands = GuitaristBuilder.Build(body, strap, pick);
            hands.HandsFor(false);
            body.standingFeet = body.wideFeet = ParkWalker.FeetApart + 0.03f; // he isn't on a stage
            stroll = body.gameObject.AddComponent<Stroll>();
            stroll.body = body;
            stroll.speed = WalkSpeed;
            block = body.gameObject.AddComponent<CapsuleCollider>();
            block.radius = 0.24f;
            block.height = 1.8f;
            block.center = new Vector3(0f, 0.9f, 0f);

            sound = new GameObject("Leo's guitar", typeof(AudioSource)).AddComponent<TabPlayer>();
            sound.transform.SetParent(transform, false);
            sound.transform.position = spot.position + Vector3.up;
            sound.gameObject.AddComponent<FarSound>(); // after the player, so it gets what that plays
            foreach (string name in Folder.List())
            {
                try
                {
                    Riff riff = Folder.Read<SongPart>(name).ToRiff();
                    riff.ampOn = false;
                    riffs.Add(riff);
                }
                catch (System.Exception problem) // a damaged file only costs him that one
                {
                    Debug.LogWarning($"[Park] Leo can't read \"{name}\": {problem.Message}");
                }
            }
            Snap();
            BuildNotepad();
        }

        void BuildNotepad() => DevKeys.NewPage(this, "The Park")
            .Add(1, "Leo plays", () => DayClock.WaitUntil(Shifts[0].from + 0.1f))
            .Add(2, "Leo's guitar is free", () => DayClock.WaitUntil(Shifts[0].to + 0.1f))
            .Add(3, "Leo comes walking in", () => DayClock.WaitUntil(Shifts[0].from - WalkHours - 0.05f))
            .Add(4, "Leo is about to leave", () => DayClock.WaitUntil(Shifts[0].to - 0.2f))
            .Add(5, "just before midnight", () => DayClock.WaitUntil(23.95f))
            .Add(6, "go to the bridge", () => GoTo("Bridge Start"))
            .Add(7, "go to the midnight stone", () => GoTo("Midnight Spot"))
            .Add(8, "go to the gate", () => GoTo("Player Start"));

        static void GoTo(string marker)
        {
            DoorSpot.StartAt(marker);
            GameMenu.Go(Places.Park);
        }

        static (float from, float to)[] Shifts => MyBand.Has("leo") ? ParkRules.LeoPlaysInBand : ParkRules.LeoPlays;

        static bool OnShift(float hour) => Shifts.Any(shift => DayRules.Between(hour, shift.from, shift.to));
        bool OnTheWay(float hour) => Shifts.Any(shift => DayRules.Between(hour, shift.from - WalkHours, shift.from));

        // How long before his hours he comes in through the gate.
        float WalkHours => (walk / WalkSpeed + ParkRules.LeoSetsUp) / 60f / DayRules.DayMinutesPerHour;

        static float LengthOf(List<Vector3> way)
        {
            float length = 0f;
            for (int i = 1; i < way.Count; i++) length += MetresTo(way[i - 1], way[i]);
            return length;
        }

        static float MetresTo(Vector3 from, Vector3 to) => new Vector2(to.x - from.x, to.z - from.z).magnitude;

        // When he starts again, for who's asking.
        public static float NextShift(float hour) => Shifts.Select(shift => shift.from).OrderBy(from => Mathf.Repeat(from - hour, 24f)).First();

        // Straight to where he should be: you just came in, or time flew.
        void Snap()
        {
            StopPlaying();
            stroll.Stop();
            if (OnShift(DayClock.Hour) && !Busking.IsOn)
            {
                Show(true);
                Stand(spot.position, spot.eulerAngles.y);
                if (hands.guitar == null) hands.Hold(guitar);
                Pause(2f);
            }
            else
            {
                hands.LetGo(rest, Shelf);
                Now = Doing.Away;
                Show(false);
            }
        }

        void Stand(Vector3 place, float yaw)
        {
            body.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, yaw, 0f));
            foreach (HairLocks hair in body.GetComponentsInChildren<HairLocks>()) hair.Restart(); // it remembers where it hung
        }

        void Show(bool on)
        {
            if (body.gameObject.activeSelf != on) body.gameObject.SetActive(on);
        }

        // ---------- Coming and going ----------

        const float InsideOfPath = -0.7f;

        Vector3 AtTheStand => ParkMap.Feet(rest.position + (spot.position - rest.position).normalized * 0.1f + spot.forward * Behind);

        List<Vector3> WayIn()
        {
            var way = new List<Vector3> { new Vector3(-ParkMap.Tip - 1f, 0f, 0f) };
            for (float at = 206f; at > 92f; at -= 4f) way.Add(ParkMap.OnPath(false, at, InsideOfPath));
            way.Add(spot.position + spot.forward * 2.5f + spot.right * 1.35f); // round the case
            return way;
        }

        // From outside the gate to where he picks up his guitar.
        List<Vector3> WayToTheStand()
        {
            var way = new List<Vector3> { new Vector3(-ParkMap.Gate - 0.6f, 0f, 0f) };
            way.AddRange(WayIn());
            way.Add(AtTheStand);
            return way;
        }

        void Come()
        {
            Now = Doing.Coming;
            Show(true);
            List<Vector3> way = WayToTheStand();
            // If you come in while he's on his way, he's as far as he should be by now. So he always starts on time.
            float hour = DayClock.Hour, done = 0f;
            if (!OnShift(hour)) done = walk - Mathf.Max(0f, Mathf.Repeat(NextShift(hour) - hour, 24f) * 60f * DayRules.DayMinutesPerHour - ParkRules.LeoSetsUp) * WalkSpeed;
            while (way.Count > 2 && done >= MetresTo(way[0], way[1]))
            {
                done -= MetresTo(way[0], way[1]);
                way.RemoveAt(0);
            }
            Vector3 along = way[1] - way[0];
            Stand(ParkMap.Feet(Vector3.MoveTowards(way[0], way[1], Mathf.Max(0f, done))), Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg);
            way.RemoveAt(0);
            Vector3 to = rest.position - AtTheStand;
            stroll.Go(way.ToArray(), Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, WaitForTheGuitar);
        }

        // Somebody else may be playing it. He's a gentleman about that.
        void WaitForTheGuitar() => Now = Doing.Taking;

        void Take()
        {
            hands.PickUp(guitar, TakeTime, () => stroll.Go(new[] { spot.position }, spot.eulerAngles.y, () => Pause(3f)));
        }

        void Put()
        {
            StopPlaying();
            Now = Doing.Putting;
            Vector3 to = rest.position - AtTheStand;
            stroll.Go(new[] { AtTheStand }, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, () => hands.PutDown(rest, Shelf, PutTime, Go));
        }

        void Go()
        {
            Now = Doing.Going;
            List<Vector3> way = WayIn();
            way.Reverse();
            way.Add(new Vector3(-ParkMap.Gate - 0.6f, 0f, 0f));
            stroll.Go(way.ToArray(), -90f, () =>
            {
                Now = Doing.Away;
                Show(false);
            });
        }

        // ---------- Playing ----------

        void Pause(float seconds)
        {
            Now = Doing.Resting;
            left = seconds;
        }

        void Play()
        {
            if (riffs.Count == 0) return;
            Riff riff = riffs[next++ % riffs.Count];
            sound.Load(riff);
            sound.Loop = true;
            hands.Follow(riff, sound);
            sound.Play(0);
            beatsPerSecond = riff.tempo / 60.0;
            left = (float)(ParkRules.LeoRepeats * riff.measures * riff.beatsPerMeasure / beatsPerSecond);
            Now = Doing.Playing;
        }

        void StopPlaying()
        {
            if (Now == Doing.Playing) sound.Stop();
        }

        void Update()
        {
            float hour = DayClock.Hour;
            if (DayClock.Raced && !Busking.IsOn && !Talking) Snap();

            bool shift = OnShift(hour) || OnTheWay(hour);
            left -= Time.deltaTime * (Now == Doing.Playing ? 1f : DayClock.Pace); // music never gets rushed
            switch (Now)
            {
                case Doing.Away:
                    if (shift) Come();
                    break;
                case Doing.Taking:
                    if (hands.guitar == null && !Busking.IsOn && !Talking) Take();
                    break;
                case Doing.Resting:
                    if (Talking) left = Mathf.Max(left, 2f);
                    else if (!shift) Put();
                    else if (left <= 0f) Play();
                    break;
                case Doing.Playing:
                    if (Talking || left <= 0f || !shift)
                    {
                        bool finished = !Talking;
                        StopPlaying();
                        if (finished && ParkPeople.Here != null) ParkPeople.Here.SongOver();
                        Pause(ParkRules.LeoRests);
                    }
                    else if (ParkPeople.Here != null) ParkPeople.Here.Music(ParkRules.LeoIsGood, (float)beatsPerSecond, null);
                    break;
            }
            if (hands.guitar == null && body.gameObject.activeSelf) ParkWalker.PosePerson(body, stroll.ArmSwing, 0f, 0f, 0f);
        }

        void LateUpdate()
        {
            if (!body.gameObject.activeSelf) return;
            Vector3 at = body.transform.position;
            at.y = ParkMap.Height(at.x, at.z);
            body.transform.position = at;
        }
    }
}
