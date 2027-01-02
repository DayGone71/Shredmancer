using System.Text;
using Shredmancer.Controls;
using Shredmancer.Days;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Bodies
{
    // Only for testing and tuning. This isn't how players feel their body: that's BodyReadout and the mirror.
    // It's in the notepad under "Your body", and F9 does the same. It shows every number of your body, everywhere:
    // where it is, how it changes per hour, where it will be in three, what's still working on it or owed, what it
    // does to the way you play, and what happened last with everything that changed.
    // The numbers ahead come from the same sums the game uses, so they're right as long as you do nothing.
    public class BodyNumbers : MonoBehaviour
    {
        const float Ahead = 3f;          // hours
        const float EverySeconds = 0.15f;
        const int LastThings = 5;
        const float Width = 620f, Height = 690f;

        static BodyNumbers numbers;
        GameObject panel;
        TMP_Text words, latest;
        float next;

        public static void Create(Transform parent)
        {
            var thing = new GameObject("Body Numbers", typeof(Canvas), typeof(CanvasScaler));
            thing.transform.SetParent(parent, false);
            thing.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            thing.GetComponent<Canvas>().sortingOrder = 20; // over conversations and the stage, under the menu
            var scaler = thing.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            numbers = thing.AddComponent<BodyNumbers>();
            numbers.Build();
        }

        void Build()
        {
            // The top left corner is free everywhere, and it ends above the words of a conversation.
            panel = Draw.NewImage("Panel", transform, 20f, 20f, Width, Height, new Color(0.03f, 0.03f, 0.04f, 0.88f)).gameObject;
            words = Draw.NewText("Numbers", panel.transform, 20f, 14f, Width - 40f, 480f, 18.5f, TextAlignmentOptions.TopLeft);
            words.color = Draw.Bone;
            latest = Draw.NewText("What happened", panel.transform, 20f, 494f, Width - 40f, 186f, 18f, TextAlignmentOptions.TopLeft);
            latest.color = Draw.Bone;
            latest.textWrappingMode = TextWrappingModes.Normal;
            panel.SetActive(false);
        }

        public static void Toggle()
        {
            if (numbers == null) return;
            numbers.panel.SetActive(!numbers.panel.activeSelf);
            numbers.next = 0f;
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb[Key.F9].wasPressedThisFrame) Toggle();
            if (!panel.activeSelf || (next -= Time.unscaledDeltaTime) > 0f) return;
            next = EverySeconds;
            words.text = Numbers();
            latest.text = Latest();
        }

        // ---------- The numbers ----------

        const string Grey = "<color=#9A968C>", Heading = "<color=#FF8C1A>", Up = "<color=#7FCB5A>", Down = "<color=#F0705A>", End = "</color>";
        const string At2 = "<pos=30%>", At3 = "<pos=45%>", At4 = "<pos=67%>";

        public static string Numbers()
        {
            BodyState body = PlayerBody.State;
            const float little = 0.05f;
            BodyState soon = PlayerBody.Later(little), later = PlayerBody.Later(Ahead);
            var text = new StringBuilder();
            text.Append($"{Heading}YOUR BODY{End}{At2}{Grey}now{At3}per hour{At4}{DayRules.Clock(DayClock.Now + Ahead)}{End}\n");

            Row(BodyRules.Energy, body.energy, soon.energy, later.energy);
            Row(BodyRules.Food, body.food, soon.food, later.food);
            Row("Food quality", body.foodQuality, soon.foodQuality, later.foodQuality);
            Row(BodyRules.Calm, PlayerBody.CalmOf(body), PlayerBody.CalmOf(soon), PlayerBody.CalmOf(later));
            Row(BodyRules.Buzz, body.buzz, soon.buzz, later.buzz);
            text.Append($"Breath{At2}{PlayerBody.Breath:0}{At3}{Grey}{BodyRules.Stamina}{End} {body.stamina:0.0}{At4}{Grey}{BodyRules.Strength}{End} {body.strength:0.0}\n");
            for (int i = 0; i < 6; i += 2) // the parts, in pairs
                text.Append($"{Part(i)}{At3}{Part(i + 1)}\n");

            text.Append($"{Heading}CALM IS MADE OF{End}\n{Calm(body)}\n");
            text.Append($"{Heading}STILL WORKING ON YOU{End}\n{Working(body)}");
            text.Append($"{Heading}WHAT IT DOES{End}  {Grey}1 = a new game{End}\n");
            text.Append($"Shoves {Pit.PitBody.Strength * 2f:0.00}   Lungs {PlayerBody.Lungs:0.00}   Playing live {PlayerBody.Grace:0.00}   Drunk {PlayerBody.Wobble:0.00} of {BodyRules.DrunkAtMost:0}");
            return text.ToString();

            void Row(string name, float now, float shortly, float then)
                => text.Append($"{name}{At2}{now:0.0}{At3}{Signed((shortly - now) / little)}{At4}{then:0.0}\n");
            string Part(int part) => $"{BodyRules.Parts[part]} <color=#{ColorUtility.ToHtmlStringRGB(BodyFigure.Colour(body.condition[part]))}>{body.condition[part]:0}{End}";
        }

        static string Calm(BodyState body)
        {
            var text = new StringBuilder($"{body.calm:0} trained");
            Add(PlayerBody.LooseCalm(body), "drink");
            Add(body.smokeLeft > 0f ? BodyRules.SmokeCalm : 0f, "smoke");
            Add(body.energy < BodyRules.TiredBelow ? BodyRules.TiredCalm : 0f, "tired");
            Add(-body.jitters, "coffee");
            return text.ToString();

            void Add(float points, string why)
            {
                if (Mathf.Abs(points) >= 0.05f) text.Append($"   {Signed(points)} {why}");
            }
        }

        // What isn't over yet: it still works, it's wearing off, or it has to be paid back.
        static string Working(BodyState body)
        {
            var text = new StringBuilder();
            if (body.wiredLeft > 0f) Line($"Coffee, {Hours(body.wiredLeft)} more. Then it takes {Down}{body.energyOwed:0.0} energy{End}, {BodyRules.CrashPerHour:0} an hour");
            else if (body.energyOwed > 0f) Line($"Paying for the coffee: {Down}{body.energyOwed:0.0} energy{End} to go, {BodyRules.CrashPerHour:0} an hour");
            if (body.buzz > 0f) Line($"Drinks: sober in {Hours(SoberIn(body))}{(PlayerBody.Debt > 0f ? "" : $", and they lend {PlayerBody.Lent * 100f:0}% of your breath")}");
            if (PlayerBody.Debt > 0f) Line($"Breath the drinks lent you: {Down}{PlayerBody.Debt:0}{End}, due when you slow down");
            if (body.smokeLeft > 0f) Line($"Smoke, {Hours(body.smokeLeft)} more: the buzz wears off at {BodyRules.SmokeHolds * 100f:0}%");
            if (body.jLeft > 0f) Line($"J, {Hours(body.jLeft)} more: no hunger. Owed so far: {Down}{body.foodOwed:0.0} food{End}");
            else if (body.foodOwed > 0f) Line($"Munchies: {Down}{body.foodOwed:0.0} food{End} to go, {BodyRules.MunchiesPerHour:0} an hour");
            if (body.jLeft <= 0f && body.food < BodyRules.HungryBelow) Line($"Hungry: energy goes {BodyRules.HungryDrain:0.0} times as fast");
            if (body.energy < BodyRules.TiredBelow) Line("Tired: practice takes longer");
            return text.Length > 0 ? text.ToString() : $"{Grey}nothing{End}\n";

            void Line(string line) => text.Append(line).Append('\n');
        }

        // The smoke holds the buzz first, and it goes at full speed after that.
        static float SoberIn(BodyState body)
        {
            float held = body.smokeLeft * BodyRules.SmokeHolds * BodyRules.BuzzPerHour;
            return held >= body.buzz ? body.buzz / (BodyRules.SmokeHolds * BodyRules.BuzzPerHour) : body.smokeLeft + (body.buzz - held) / BodyRules.BuzzPerHour;
        }

        // ---------- What happened ----------

        public static string Latest()
        {
            var text = new StringBuilder($"{Heading}WHAT HAPPENED{End}\n");
            if (BodyLog.Entries.Count == 0) return text.Append($"{Grey}nothing yet{End}").ToString();
            for (int i = 0; i < BodyLog.Entries.Count && i < LastThings; i++)
            {
                BodyLog.Entry entry = BodyLog.Entries[i];
                text.Append($"{Grey}{DayRules.Clock(entry.when)}{End}  {entry.what}");
                if (entry.change != null) text.Append(": ").Append(Changes(entry.change));
                text.Append('\n');
            }
            return text.ToString();
        }

        static string Changes(float[] change)
        {
            var text = new StringBuilder();
            for (int i = 0; i < change.Length; i++)
            {
                if (Mathf.Abs(change[i]) < 0.05f) continue;
                if (text.Length > 0) text.Append(", ");
                BodyLog.Field field = BodyLog.Fields[i];
                text.Append($"{field.name} {Signed(change[i], field.isDebt)}{field.unit}");
            }
            return text.Length > 0 ? text.ToString() : "changed nothing";
        }

        static string Signed(float value, bool moreIsWorse = false)
        {
            if (Mathf.Abs(value) < 0.05f) return $"{Grey}0{End}";
            return $"{(value > 0f != moreIsWorse ? Up : Down)}{(value > 0f ? "+" : "")}{value:0.0}{End}";
        }

        static string Hours(float hours)
        {
            int minutes = Mathf.CeilToInt(hours * 60f);
            return minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60:00}";
        }
    }
}
