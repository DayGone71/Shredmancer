using System.Collections;
using Shredmancer.Bodies;
using Shredmancer.Days;
using Shredmancer.Pit;
using Shredmancer.Room;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Drinks
{
    // One too many. It goes black, and you wake up at Uncle Jay's the next afternoon, a bit poorer and with a headache.
    // It makes itself when the game starts and stays, so no scene needs to have it. The numbers are in DrinkRules.
    //   Blackout.Begin(player)
    public class Blackout : MonoBehaviour
    {
        const float GoesDark = 2.2f, StaysDark = 3.2f, ComesBack = 2.5f; // seconds

        static Blackout blackout;

        Image dark;
        TMP_Text words;
        bool busy;

        public static bool IsOut => blackout != null && blackout.busy;

        public static void Begin(RoomPlayer player)
        {
            if (blackout != null && !blackout.busy) blackout.StartCoroutine(blackout.Night(player));
        }

        IEnumerator Night(RoomPlayer player)
        {
            busy = true;
            if (player != null) player.enabled = false;
            dark.gameObject.SetActive(true);
            words.text = "";
            for (float age = 0f; age < GoesDark; age += Time.unscaledDeltaTime)
            {
                float share = age / GoesDark;
                Shade(share * (0.75f + 0.25f * Mathf.Sin(share * 14f))); // it comes in waves
                yield return null;
            }
            Shade(1f);

            Pay();
            RoomVisit.Forget(); // you don't come back to where you stood
            if (GameMenu.Go(Places.Street, null, Places.HouseStart))
            {
                DoorSpot.StartAt(Places.HouseStart); // next to your bed
                yield return null;
                while (GameMenu.IsLoading) yield return null;
                player = FindFirstObjectByType<RoomPlayer>();
                if (player != null) player.enabled = false;
            }
            words.text = $"{DayRules.Clock(DayClock.Now)}\n<size=50%>{DayRules.Weekday(DayClock.Now)}, day {DayRules.Day(DayClock.Now)}\n\nYou remember the first half.</size>"; // CLAUDE WROTE THIS: a placeholder
            yield return new WaitForSecondsRealtime(StaysDark);
            for (float left = ComesBack; left > 0f; left -= Time.unscaledDeltaTime)
            {
                Shade(left / ComesBack);
                words.alpha = left / ComesBack;
                yield return null;
            }
            words.alpha = 1f;
            dark.gameObject.SetActive(false);
            if (player != null) player.enabled = true;
            busy = false;
        }

        // The night happens without you.
        static void Pay()
        {
            using BodyLog.Scope log = BodyLog.During("Blacked out");
            PlayerSave save = PlayerSave.Current;
            DayClock.SkipTo(DayRules.Next(DayClock.Now, DrinkRules.WakesAt));
            BodyState body = PlayerBody.State;
            body.buzz = body.smokeLeft = 0f;
            body.energy = Mathf.Min(body.energy, DrinkRules.BlackoutEnergy);
            body.food = Mathf.Max(0f, body.food - DrinkRules.BlackoutFood);
            PlayerBody.Damage(BodyPart.Head, DrinkRules.BlackoutHead);
            save.cash -= Mathf.Min(DrinkRules.LosesAtMost, Mathf.RoundToInt(save.cash * DrinkRules.LosesShare));
            (save.drinks ??= new DrinkState()).blackouts++;
            save.Save();
        }

        void Shade(float share) => dark.color = new Color(0f, 0f, 0f, Mathf.Clamp01(share));

        // ---------- Starting ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var thing = new GameObject("Blackout", typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(thing);
            thing.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            thing.GetComponent<Canvas>().sortingOrder = 1001; // even over the loading screen
            var scaler = thing.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            blackout = thing.AddComponent<Blackout>();
            blackout.Build();
        }

        void Build()
        {
            dark = new GameObject("Dark", typeof(RectTransform)).AddComponent<Image>();
            dark.transform.SetParent(transform, false);
            dark.rectTransform.anchorMin = Vector2.zero;
            dark.rectTransform.anchorMax = Vector2.one;
            dark.rectTransform.sizeDelta = Vector2.zero;
            dark.raycastTarget = false;
            words = new GameObject("Afternoon", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            words.rectTransform.SetParent(dark.transform, false);
            words.rectTransform.sizeDelta = new Vector2(1200f, 400f);
            words.fontSize = 72f;
            words.alignment = TextAlignmentOptions.Center;
            words.color = new Color(0.86f, 0.83f, 0.76f);
            words.raycastTarget = false;
            dark.gameObject.SetActive(false);
        }

        // ---------- Codes for the notepad ----------

        void Start()
        {
            DevKeys.NewPage(this, "Drinks")
                .Add(1, "$100 in your pocket", () => Rich(100))
                .Add(2, "a beer", () => Have("beer"))
                .Add(3, "a shot", () => Have("shot"))
                .Add(4, "a round for everybody", Round)
                .Add(5, "one from blacking out", () => PlayerBody.State.buzz = 90f)
                .Add(6, "black out", () => Begin(FindFirstObjectByType<RoomPlayer>()))
                .Add(7, "a coffee", () => Have("coffee"))
                .Add(8, "an espresso", () => Have("espresso"))
                .Add(9, "coffee wears off now", () => PlayerBody.State.wiredLeft = 0f)
                .Add(0, "sober, nothing owed", Sober);
        }

        static void Have(string id)
        {
            DrinkInHand.Take(DrinkRules.Find(id)).Sip(); // that also sees to it if it's one too many
        }

        static void Rich(int dollars)
        {
            PlayerSave.Current.cash += dollars;
            PlayerSave.Current.Save();
            var hud = FindFirstObjectByType<RoomHud>();
            if (hud != null) hud.ShowWallet();
        }

        static void Round()
        {
            var pit = FindFirstObjectByType<MoshPit>();
            if (pit != null) Drinking.GiveRound(pit);
        }

        static void Sober()
        {
            using BodyLog.Scope log = BodyLog.During("Sober, nothing owed");
            BodyState body = PlayerBody.State;
            body.buzz = body.smokeLeft = body.wiredLeft = body.jitters = body.energyOwed = 0f;
        }
    }
}
