using Shredmancer.Gig;
using Shredmancer.Room;
using Shredmancer.Talk;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Bodies
{
    // What can call for attention. The first six are the parts, in the order of BodyPart.
    public enum BodySignal { Head, Chest, LeftArm, RightArm, LeftLeg, RightLeg, Breath, Food, Energy, Buzz }

    // Your body in the bottom right corner while you walk around. It shows up for a moment when something happens to
    // you: only the parts that are calling have colour, the rest is grey. When they call is in BodyRules, under Signals.
    // That works from the start. Learning to check in, in a gym class or in a scene, is a choice: then you see all of it all the time.
    //   PlayerBody.State.seesReadout = true;
    public class BodyReadout : MonoBehaviour
    {
        const float Height = 270f;
        const int Signals = 10;
        const float FadesIn = 0.15f, FadesOut = 0.8f, Flash = 0.35f; // seconds

        readonly float[] left = new float[Signals], calling = new float[Signals], flashing = new float[Signals]; // seconds, and 0 to 1
        readonly float[] seen = new float[Signals];                                // the number it was at when you last noticed
        static BodyReadout readout;
        BodyState watching;
        RoomPlayer player;
        BodyFigure figure;
        CanvasGroup whole;
        float lookAgain;

        public static void Create(Transform parent)
        {
            var thing = new GameObject("Body Readout", typeof(Canvas), typeof(CanvasScaler));
            thing.transform.SetParent(parent, false);
            thing.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            thing.GetComponent<Canvas>().sortingOrder = 3; // under the clock, conversations and the menu
            var scaler = thing.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            readout = thing.AddComponent<BodyReadout>();
            readout.figure = BodyFigure.Create(thing.transform, new Vector2(1f, 0f), new Vector2(-110f, 170f), Height);
            readout.whole = readout.figure.gameObject.AddComponent<CanvasGroup>();
            readout.figure.gameObject.SetActive(false);
        }

        void Update()
        {
            if (player == null && (lookAgain -= Time.unscaledDeltaTime) <= 0f)
            {
                lookAgain = 0.5f;
                player = FindFirstObjectByType<RoomPlayer>();
            }
            Listen();
            bool taught = PlayerBody.State.seesReadout;
            // Also while you talk: that's when you eat and drink. There's room for it beside the words.
            bool canSee = player != null && (player.isActiveAndEnabled || TalkScreen.IsShown) && !player.hud.Panel.IsOpen
                          && !GameMenu.IsOpen && LivePerformance.Eyes == null;

            // What calls while you can't see it, waits until you can.
            float strongest = 0f;
            for (int i = 0; i < Signals && canSee; i++)
            {
                left[i] = Mathf.Max(0f, left[i] - Time.deltaTime);
                calling[i] = Mathf.MoveTowards(calling[i], left[i] > 0f ? 1f : 0f, Time.deltaTime / (left[i] > 0f ? FadesIn : FadesOut));
                flashing[i] = Mathf.Clamp01((left[i] - BodyRules.SignalSeconds + Flash) / Flash);
                strongest = Mathf.Max(strongest, calling[i]);
            }
            bool show = canSee && (taught || strongest > 0f);
            if (figure.gameObject.activeSelf != show) figure.gameObject.SetActive(show);
            whole.alpha = taught ? 1f : strongest;
            figure.flashing = flashing;
            figure.calling = taught ? null : calling;
        }

        // ---------- What calls ----------

        void Listen()
        {
            BodyState body = PlayerBody.State;
            bool known = watching == body; // otherwise it's a new game: start from how you are
            watching = body;
            for (int i = 0; i < 6; i++) Lost(i, body.condition[i], known);
            Dropped(BodySignal.Breath, PlayerBody.Breath, BodyRules.BreathSignals, known);
            Dropped(BodySignal.Food, body.food, BodyRules.FoodSignals, known);
            Dropped(BodySignal.Energy, body.energy, BodyRules.EnergySignals, known);

            float buzz = body.buzz;
            int b = (int)BodySignal.Buzz;
            if (known && buzz - seen[b] >= BodyRules.BuzzSignals) Call(b);
            else if (known && buzz >= seen[b]) return; // it's still adding up
            seen[b] = buzz;
        }

        void Lost(int part, float condition, bool known)
        {
            if (known && seen[part] - condition >= BodyRules.HurtSignals) Call(part);
            else if (known && condition <= seen[part]) return;
            seen[part] = condition;
        }

        // Only on the way down, and once for each: after that it has to recover a little before it can call again.
        void Dropped(BodySignal signal, float now, float[] at, bool known)
        {
            const float recovers = 5f;
            int i = (int)signal;
            if (!known || now > seen[i] + recovers) seen[i] = now;
            if (now >= seen[i]) return;
            foreach (float mark in at)
                if (now < mark && seen[i] >= mark)
                {
                    Call(i);
                    seen[i] = now;
                    return;
                }
        }

        // For what you feel without a number dropping, like a coffee that kicks in.
        public static void Call(BodySignal signal)
        {
            if (readout != null) readout.Call((int)signal);
        }

        void Call(int signal) => left[signal] = BodyRules.SignalSeconds;
    }
}
