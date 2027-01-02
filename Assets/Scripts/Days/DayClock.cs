using System;
using System.Collections.Generic;
using System.Linq;
using Shredmancer.Bodies;
using Shredmancer.Gig;
using Shredmancer.Outdoors;
using Shredmancer.Room;
using Shredmancer.Talk;
using Shredmancer.Venue;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shredmancer.Days
{
    // What time it is in the game. It makes itself when the game starts and stays, so no scene needs to have it.
    //   hold T       time goes by faster, for as long as you hold it
    //   T twice      wait: pick an hour, or the next thing that happens. T stops waiting.
    //
    // Time goes by while you walk around and while you're on stage. It stands still while you talk, pick from a list,
    // have the menu open, or are in a screen like the tab editor, so nobody has to hurry there.
    // Things that take time say so themselves:  DayClock.Pass(DayRules.PracticeHours);
    // All the numbers are in DayRules.
    public class DayClock : MonoBehaviour
    {
        const float SecondsPerHour = 0.6f, ShortestRace = 1.2f, LongestRace = 6f; // when time races
        const float FallAsleep = 0.9f, Asleep = 2.2f, WakeUp = 1.4f;
        const float HintSeconds = 8f;
        const float DoubleTap = 0.35f; // seconds between the two

        static DayClock clock;

        RoomPlayer player;
        BandShow band;
        Scene arrivedIn;
        Routines routines;
        bool justArrived;

        // Racing: from one time to another in a few seconds.
        bool racing, waiting;
        double raceFrom, raceTo;
        float raceAge, raceSeconds;

        // Sleeping
        float sleepAge = -1f; // below 0 = awake
        bool woken;

        bool stopped; // by a code in the notepad
        int savedHour;
        float hintLeft;
        float sinceTap = DoubleTap;
        bool hurrying; // T is held
        bool routinesBehind; // somebody still has to come or go, once you look away
        float untilMovers;   // seconds, until the next look at who has to be somewhere else
        int racedAt = -10; // the frame

        TMP_Text timeText, dayText;
        Image curtain;
        TMP_Text curtainText;

        // ---------- For everybody ----------

        // Hours since midnight before day 1.
        public static double Now => PlayerSave.Current.time;
        public static float Hour => (float)(Now % 24.0);

        public static bool IsBedtime => DayRules.Between(Hour, DayRules.BedFrom, DayRules.BedTo);
        public static double WhenYouWake => IsBedtime ? DayRules.Next(Now, DayRules.WakeAt) : Now + DayRules.NapHours;

        public static bool IsTired => PlayerBody.IsTired;
        public static bool IsRested => !IsTired && PlayerSave.Current.rested && Now - PlayerSave.Current.wokeAt < DayRules.RestedFor;

        // For things you learn from: they go faster when you're rested.
        public static float Effort(float hours) => hours * (IsRested ? DayRules.RestedPractice : IsTired ? DayRules.TiredPractice : 1f);

        // How many times as fast as normal people walk, so they keep up while you hold T or wait.
        public static float Pace => clock != null && (clock.hurrying || clock.racing && clock.waiting) ? DayRules.HoldSpeed : 1f;

        // Time is flying, or it was a moment ago: be where you should be at this hour, without walking there.
        public static bool Raced => clock != null && (clock.racing || Time.frameCount - clock.racedAt <= 1);

        // You've done something that takes this long. The clock races ahead to catch up.
        public static void Pass(float hours)
        {
            if (clock == null || hours <= 0f) return;
            clock.Race((clock.racing ? clock.raceTo : Now) + hours, false);
        }

        public static void Sleep(RoomPlayer player)
        {
            if (clock == null || clock.sleepAge >= 0f) return;
            clock.player = player;
            clock.StopRace();
            player.enabled = false;
            clock.sleepAge = 0f;
            clock.woken = false;
        }

        // The hours until then are gone, and you were out for all of them. It's not a night's rest. See Drinks/Blackout.
        public static void SkipTo(double until)
        {
            if (clock != null) clock.StopRace(!clock.waiting);
            PlayerSave save = PlayerSave.Current;
            if (until <= save.time) return;
            PlayerBody.Sleep(until - save.time);
            save.time = save.wokeAt = until;
            save.rested = false;
            save.Save();
        }

        // ---------- Starting, and new scenes ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var thing = new GameObject("Day Clock", typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(thing);
            thing.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            thing.GetComponent<Canvas>().sortingOrder = 4; // over the walking screen, under conversations and the menu
            var scaler = thing.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            clock = thing.AddComponent<DayClock>();
            clock.Build();
            SceneManager.sceneLoaded += clock.Arrived;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= Arrived;

        // In case Unity doesn't report the very first scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FirstScene() => clock.Arrived(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        // Before anything in the scene starts, so the player finds the beds with the other things to press E on.
        void Arrived(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive || arrivedIn == scene) return; // the first scene is neither Single nor Additive
            arrivedIn = scene;
            sleepAge = -1f;
            waiting = false; // what's left of it still goes by
            player = FindFirstObjectByType<RoomPlayer>(FindObjectsInactive.Include);
            band = FindFirstObjectByType<BandShow>();
            routines = null;
            justArrived = true;
            routinesBehind = false;
            hintLeft = HintSeconds;
            BedSpot.Hang(scene.name);
            SkyOverTime.Hang(scene.name);
        }

        // In the first frame everything that hangs itself in the scene is there.
        void Settle()
        {
            justArrived = false;
            foreach (DoorSpot door in FindObjectsByType<DoorSpot>(FindObjectsSortMode.None))
            {
                string scene = door.door.toScene;
                if (Openings.Of(scene) != null) door.whyNot = () => Openings.WhyClosed(scene);
            }
            routines = new Routines(arrivedIn.name);
            routines.Follow(Hour);
        }

        void Start()
        {
            savedHour = (int)Now;
            DevKeys.NewPage(this, "The clock")
                .Add(1, "8 in the morning", () => JumpTo(8f))
                .Add(2, "noon", () => JumpTo(12f))
                .Add(3, "sunset", () => JumpTo(DayRules.Sunset - 0.5f))
                .Add(4, "10 at night", () => JumpTo(22f))
                .Add(5, "an hour later", () => Race(Now + 1.0, true))
                .Add(6, "stop / start the clock", () => stopped = !stopped)
                .Add(7, "be rested", () => Feel(true, 100f))
                .Add(8, "be tired", () => Feel(false, BodyRules.TiredBelow - 5f));
        }

        // For the notepad of other places too: time flies until it's that hour.
        // Whoever should be here by now is, even if you've been looking at the place they come to. Nobody leaves.
        public static void LetThemIn()
        {
            if (clock != null) clock.routines?.Follow(Hour, null, true, true);
        }

        public static void WaitUntil(float hour) => clock.JumpTo(hour);

        void JumpTo(float hour) => Race(DayRules.Next(Now, hour), true);

        static void Feel(bool rested, float energy)
        {
            PlayerSave.Current.rested = rested;
            PlayerSave.Current.wokeAt = Now;
            PlayerBody.State.energy = energy;
            PlayerSave.Current.Save();
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (justArrived) Settle();
            hurrying = false;
            if (GameMenu.IsOpen)
            {
                Show();
                return;
            }

            Keyboard kb = Keyboard.current;
            hurrying = kb != null && kb.tKey.isPressed && IsWalking && !racing && !stopped && sleepAge < 0f;
            if (sleepAge >= 0f) KeepSleeping();
            else if (racing) KeepRacing();
            else if (!stopped && TimeGoesBy)
                PlayerSave.Current.time += Time.deltaTime / 60f / MinutesPerHour * (hurrying ? DayRules.HoldSpeed : 1f);

            if (hurrying) routinesBehind = true;
            if (routinesBehind && IsWalking && !racing && TalkScreen.Current == null && routines != null) routinesBehind = !routines.Follow(Hour, player.eyes);
            if ((untilMovers -= Time.deltaTime) <= 0f && IsWalking && !racing && TalkScreen.Current == null)
            {
                untilMovers = 0.5f;
                routines?.Follow(Hour, player.eyes, true);
            }
            if ((int)Now != savedHour && !racing) Save();
            if (hintLeft > 0f && IsWalking) hintLeft -= Time.deltaTime;
            Show();

            sinceTap += Time.deltaTime;
            if (kb == null || !kb.tKey.wasPressedThisFrame || !IsWalking || sleepAge >= 0f) return;
            bool twice = sinceTap < DoubleTap;
            sinceTap = twice || waiting ? DoubleTap : 0f;
            if (waiting) StopRace();
            else if (twice && !racing) AskHowLong();
        }

        bool IsWalking => player != null && player.isActiveAndEnabled && !player.hud.Panel.IsOpen;
        bool IsPlaying => band != null && band.Playing || Busking.IsPlaying || BandPractice.IsPlaying;
        bool TimeGoesBy => LivePerformance.Eyes != null ? IsPlaying : IsWalking && TalkScreen.Current == null;
        float MinutesPerHour => IsPlaying || Openings.IsShowTime(arrivedIn.name) ? DayRules.ShowMinutesPerHour : DayRules.DayMinutesPerHour; // music never gets rushed

        void Save()
        {
            savedHour = (int)Now;
            PlayerSave.Current.Save();
        }

        void OnApplicationQuit()
        {
            StopRace(!waiting); // what you did still took its time
            Save();
        }

        // ---------- Racing ahead ----------

        void Race(double to, bool isWaiting)
        {
            raceFrom = Now;
            raceTo = to;
            raceAge = 0f;
            raceSeconds = Mathf.Clamp((float)(raceTo - raceFrom) * SecondsPerHour, ShortestRace, LongestRace);
            racing = true;
            waiting = isWaiting;
        }

        void KeepRacing()
        {
            raceAge += Time.deltaTime;
            racedAt = Time.frameCount;
            float share = Mathf.Clamp01(raceAge / raceSeconds);
            PlayerSave.Current.time = raceFrom + (raceTo - raceFrom) * Mathf.SmoothStep(0f, 1f, share);
            if (waiting && TalkScreen.Current == null) routines?.Follow(Hour);
            if (share >= 1f) StopRace(true);
        }

        void StopRace(bool atTheEnd = false)
        {
            if (!racing) return;
            racedAt = Time.frameCount;
            if (atTheEnd) PlayerSave.Current.time = raceTo;
            if (waiting && TalkScreen.Current == null) routines?.Follow(Hour);
            racing = waiting = false;
            Save();
        }

        // ---------- Waiting ----------

        void AskHowLong()
        {
            var times = new Dictionary<string, double>();
            foreach ((string text, double at) in NextThings().OrderBy(thing => thing.at)) times[$"Until {text}   ({DayRules.Clock(at)})"] = at;
            double hour = Math.Floor(Now) + 1.0;
            for (int i = 0; i < 12; i++) times[$"Until {DayRules.Clock(hour + i)}"] = hour + i;
            List<string> names = times.Keys.ToList();
            player.hud.Panel.AskFromList($"WAIT     It's {DayRules.Clock(Now)}, {DayRules.Weekday(Now)}", names, names[0], name => Race(times[name], true));
        }

        // What's worth waiting for, within a day from now.
        static IEnumerable<(string text, double at)> NextThings()
        {
            foreach (Openings.Hours place in Openings.All)
                if (!DayRules.Between(Hour, place.from, place.to)) yield return (place.name + " opens", DayRules.Next(Now, place.from));
            foreach (Routines.Person person in Routines.All)
            foreach (Routines.Stop stop in person.stops)
                if (stop.wait != null && stop.Counts && !DayRules.Between(Hour, stop.from, stop.to)) yield return (stop.wait, DayRules.Next(Now, stop.from));
            bool isDay = DayRules.Between(Hour, DayRules.Sunrise, DayRules.Sunset);
            yield return isDay ? ("sunset", DayRules.Next(Now, DayRules.Sunset)) : ("sunrise", DayRules.Next(Now, DayRules.Sunrise));
        }

        // ---------- Sleeping ----------

        void KeepSleeping()
        {
            sleepAge += Time.deltaTime;
            if (!woken && sleepAge >= FallAsleep)
            {
                woken = true;
                PlayerSave save = PlayerSave.Current;
                bool night = IsBedtime;
                double until = WhenYouWake;
                bool rested = night ? until - Now >= DayRules.RestedAfter : IsRested;
                PlayerBody.Sleep(until - Now);
                if (night) save.wokeAt = until;
                save.time = until;
                save.rested = rested;
                Save();
                routines?.Follow(Hour);
                curtainText.text = $"{DayRules.Clock(Now)}\n<size=50%>{DayRules.Weekday(Now)}, day {DayRules.Day(Now)}{(IsRested ? "\n\nRested" : "")}</size>";
            }
            if (sleepAge < FallAsleep + Asleep + WakeUp) return;
            sleepAge = -1f;
            if (player != null) player.enabled = true;
        }

        // ---------- What it looks like ----------

        void Build()
        {
            // Under the money.
            timeText = Text("Time", transform, new Vector2(1f, 1f), new Vector2(-190f, -165f), new Vector2(300f, 48f), 36f, TextAlignmentOptions.Right);
            timeText.color = new Color(0.86f, 0.83f, 0.76f);
            dayText = Text("Day", transform, new Vector2(1f, 1f), new Vector2(-290f, -222f), new Vector2(500f, 64f), 22f, TextAlignmentOptions.TopRight);
            dayText.color = new Color(0.62f, 0.60f, 0.58f);

            curtain = new GameObject("Sleep", typeof(RectTransform)).AddComponent<Image>();
            curtain.transform.SetParent(transform, false);
            curtain.rectTransform.anchorMin = Vector2.zero;
            curtain.rectTransform.anchorMax = Vector2.one;
            curtain.rectTransform.sizeDelta = Vector2.zero;
            curtainText = Text("Morning", curtain.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 300f), 72f, TextAlignmentOptions.Center);
            curtainText.color = new Color(0.86f, 0.83f, 0.76f);
            curtain.gameObject.SetActive(false);
        }

        static readonly Color Orange = new Color(1f, 0.55f, 0.1f), Bone = new Color(0.86f, 0.83f, 0.76f);

        void Show()
        {
            bool sleeping = sleepAge >= 0f;
            // It's also there when time races during a conversation, so you see what a lesson cost.
            bool visible = !sleeping && !GameMenu.IsOpen && player != null && LivePerformance.Eyes == null && (IsWalking || racing);
            timeText.gameObject.SetActive(visible);
            dayText.gameObject.SetActive(visible);
            if (visible)
            {
                SetText(timeText, DayRules.Clock(Now));
                timeText.color = racing || hurrying ? Orange : Bone;
                string hint = waiting ? "\nT: stop waiting" : hintLeft > 0f ? "\nHold T: faster     T twice: wait" : "";
                SetText(dayText, $"{DayRules.Weekday(Now)}, day {DayRules.Day(Now)}{(IsRested ? "     rested" : IsTired ? "     tired" : "")}{hint}");
            }

            if (curtain.gameObject.activeSelf != sleeping) curtain.gameObject.SetActive(sleeping);
            if (!sleeping) return;
            float dark = sleepAge < FallAsleep ? sleepAge / FallAsleep : 1f - (sleepAge - FallAsleep - Asleep) / WakeUp;
            curtain.color = new Color(0f, 0f, 0f, Mathf.Clamp01(dark));
            curtainText.alpha = woken ? Mathf.Clamp01(dark) * Mathf.Clamp01((sleepAge - FallAsleep) * 2f) : 0f;
        }

        static void SetText(TMP_Text text, string words)
        {
            if (text.text != words) text.text = words;
        }

        static TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.rectTransform.SetParent(parent, false);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = size;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }
    }
}
