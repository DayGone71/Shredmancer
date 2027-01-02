using Shredmancer.Days;

namespace Shredmancer.Bodies
{
    // Every name and number of the player's body, in one place. Change them as you like: nothing else has to change
    // with them. Everything runs from 0 to 100. With the numbers of a new game the pit, the stage and practice play
    // the way they did before there was a body, and it gets better or worse from there.
    public static class BodyRules
    {
        // ---------- What they're called on the screen ----------

        public const string Inside = "INSIDE", Outside = "OUTSIDE";
        public const string Energy = "Energy", Food = "Food", Stamina = "Stamina", Buzz = "Buzz", Calm = "Calm", Strength = "Strength";
        public static readonly string[] Parts = { "Head", "Chest", "Left arm", "Right arm", "Left leg", "Right leg" }; // in the order of BodyPart

        // ---------- A new game ----------

        public const float StartFood = 70f, StartQuality = 50f, StartStamina = 30f, StartStrength = 30f, StartCalm = 50f;

        // ---------- Energy: sleep fills it, being awake drains it ----------

        public const float TiredBelow = 25f;                 // you learn slower and your nerves are worse
        public const float EnergyPerHour = (100f - TiredBelow) / DayRules.TiredAfter; // so a normal day makes you tired after that many hours
        public const float EnergyPerHourAsleep = 15f;
        public const float EnergyPerBreath = 0.02f;          // running and shoving also tire you out: this much for every point of breath
        public const float ShowCosts = 8f, DuelCosts = 3f;   // energy for playing a song live, and for a windmill duel

        // ---------- Food ----------

        public const float FoodPerHour = 4f, FoodPerHourAsleep = 2f;
        public const float HungryBelow = 20f;
        public const float HungryDrain = 1.5f;               // energy goes this much faster then
        public const float MealHours = 0.25f;

        // How good the food in you is: 0 = all junk, 100 = all good. It's the colour of the food bar. A meal mixes with
        // what's already there, so good food only thins the junk out. Fasting is what clears it: once you're below
        // FastingBelow, it gets better by itself, and faster the emptier you are.
        public const float FastingBelow = 50f, FastingPerHour = 6f; // at an empty stomach
        public const float JunkFills = 45f, JunkQuality = 10f;      // a pizza
        public const float HomeFills = 35f, HomeQuality = 50f;      // what's in a fridge
        public const float GoodFills = 25f, GoodQuality = 95f;      // a real meal

        // ---------- Breath: what stamina gives you ----------

        public const float ShoveCosts = 4f;                  // one with everything you've got. The pit counts running as 0.4 of it a second.
        public const float BreathBack = 7f;                  // a second, once you take it easy
        public const float CatchBreathAfter = 0.8f;          // seconds
        public const float WindedBelow = 35f;                // from here on you get slower and weaker

        // ---------- Drinks: they raise the buzz ----------

        public const float BuzzPerHour = 8f;                 // what wears off. A big night lasts the whole show.
        public const float LooseAt = 25f, LooseUntil = 45f;  // loose = a little calmer, most of all at LooseAt
        // How drunk a buzz makes you: 0.27 at 15, 0.65 at 30, 1.6 at 60, 3 at 100. The swaying and how badly you walk follow it.
        public const float DrunkAtMost = 3f, DrunkCurve = 1.27f; // a higher curve = milder at first
        public const float StumbleFrom = 90f;                    // the buzz where your feet start to stumble and trip by themselves
        public const float BlurFrom = 60f, BlurAtFirst = 0.3f;   // the buzz where you start to see double, and how much of it you get right away
        public const float LooseCalm = 15f, TiredCalm = -10f;
        // A drink also lends you breath. Part of what you do costs nothing for now, and it's all owed once you slow down.
        public const float LentAtMost = 0.6f, LendsMostAt = 60f;    // the share that's lent, and the buzz where it gets there
        public const float DebtLandsAfter = 5f, DebtPerSecond = 14f, MostDebt = 160f;

        // ---------- Smokes: they don't raise it, but they hold it ----------

        public const float SmokeFrom = 20f;                  // you don't feel like one with less of a buzz than this
        public const float SmokeHours = 1f, SmokeHolds = 0.2f; // for that long the buzz wears off at only this share of its speed
        public const float SmokeCalm = 15f;                  // and you're calmer for as long
        public const float SmokeBreath = 20f, SmokeStamina = 0.3f; // what it costs right away, and for good
        public const float OverTheEdgeFrom = 75f, OverTheEdge = 12f; // very drunk, it does add to it

        // ---------- Js: you forget you're hungry, and then you really are ----------

        public const float JHours = 2f;                      // for that long your food doesn't go down and hunger doesn't bother you
        public const float MunchiesOwe = 2.5f;               // but you owe this many times what you'd have used
        public const float MunchiesPerHour = 15f;            // and that's how fast it lands afterwards

        // ---------- Coffee: energy that isn't yours ----------

        // It comes at once. When the coffee stops working you pay it all back, and then some. Another cup puts that off.
        public const float CoffeeOwes = 1.4f;                // you owe this many times what you got
        public const float CrashPerHour = 15f;               // and that's how fast it goes
        public const float MostJitters = 35f;                // calm that you can miss, however many you have
        public const float WiredSleep = 0.5f;                // how well you sleep on it

        public const float Swaying = 3.5f;                   // degrees your view swims when you're 1 drunk, so three times that at 100

        // ---------- Getting hurt, and healing ----------

        public const float HurtPerHit = 0.7f;                // for every metre a second that a hit throws you back
        public const float SmallestHit = 0.8f;               // less than this is only being jostled
        public const float FallHurts = 6f;                    // the legs
        public const float BlockedShare = 0.5f;              // what your arms take when you block
        public const float HealPerHour = 2.5f, HealPerHourAsleep = 9f;

        // ---------- Signals: the little body shows up in the corner, with only what's calling in colour ----------

        public const float SignalSeconds = 3.5f;             // how long it stays after the last thing that happened
        public const float HurtSignals = 2f;                 // a part calls after losing this much
        public const float BuzzSignals = 5f;                 // and the buzz after going up this much
        // These call when they drop past one of these.
        public static readonly float[] FoodSignals = { 35f, HungryBelow, 5f };
        public static readonly float[] BreathSignals = { WindedBelow, 10f };
        public static readonly float[] EnergySignals = { TiredBelow, 10f };

        // ---------- Training: a little of it comes from using your body ----------

        public const float StaminaPerBreath = 0.003f;        // for every point of breath you use up
        public const float StrengthPerShove = 0.02f;         // with everything you've got

        // ---------- What it all does: how many times as much at 0, and at 100. A new game's number is always 1. ----------

        public static float PitStrength(float strength) => 0.5f * Around(strength, StartStrength, 0f, 2f); // the pit wants 0 to 1, with 0.5 for average
        public static float Lungs(float stamina) => Around(stamina, StartStamina, 0.7f, 2f);          // how long you last, how fast it comes back
        public static float Nerves(float calm) => Around(calm, StartCalm, 0.85f, 1.3f);               // how much you may be off, playing live

        public static float Fuel(float quality) => Around(quality, StartQuality, 0.9f, 1.08f);         // on all of the above, and on healing

        // The same for a part that's completely wrecked. Nothing changes until it's down to HurtBelow.
        public const float HurtBelow = 75f;
        public const float ArmsShove = 0.65f, ArmsPlaying = 0.85f, ChestBreath = 0.5f;

        static float Around(float value, float start, float atZero, float atHundred)
            => value < start ? atZero + (1f - atZero) * value / start : 1f + (atHundred - 1f) * (value - start) / (100f - start);
    }
}
