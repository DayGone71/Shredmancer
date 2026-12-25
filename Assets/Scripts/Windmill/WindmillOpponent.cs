using System;

namespace Shredmancer.Windmill
{
    // Plays the windmill for the computer. It presses real keys on a real WindmillJudge, with human
    // unevenness, so it's scored by exactly the same rules as the player.
    public class WindmillOpponent
    {
        [Serializable]
        public class Skill
        {
            public float unevennessMs = 15f; // typical distance from perfect. Lower = better
            public float moodMs = 2f;        // how much that changes from one duel to the next
            public float slipChance = 0.01f; // chance of fluffing any one press
        }

        readonly WindmillJudge judge;
        readonly double stepSeconds;
        readonly int totalSteps;
        readonly double unevenness, slipChance;
        readonly Random random;

        int step;
        double pressTime;
        bool slipped;

        public WindmillOpponent(WindmillJudge judge, Skill skill, double stepSeconds, int totalSteps, int seed)
        {
            this.judge = judge;
            this.stepSeconds = stepSeconds;
            this.totalSteps = totalSteps;
            random = new Random(seed);
            slipChance = skill.slipChance;
            unevenness = Math.Max(1.0, skill.unevennessMs + Bell() * skill.moodMs) / 1000.0;
            pressTime = double.NegativeInfinity;
            Plan();
        }

        // Call every frame with the time since the first beat.
        public void Advance(double time)
        {
            while (step < totalSteps && pressTime <= time)
            {
                if (!slipped) judge.Press(step % 4, pressTime);
                step++;
                Plan();
            }
            judge.Advance(time);
        }

        // Decides when the next press will land. Half of the slips are late, half never come.
        void Plan()
        {
            double error = Bell() * unevenness;
            slipped = false;
            if (random.NextDouble() < slipChance)
            {
                if (random.Next(2) == 0) slipped = true;
                else error = 0.06;
            }
            double limit = stepSeconds * 0.45; // never so far off that it runs into the next key
            error = Math.Max(-limit, Math.Min(limit, error));
            pressTime = Math.Max(pressTime + 0.001, step * stepSeconds + error);
        }

        // A random number that's usually near 0 and rarely past 2 or -2 (a bell curve).
        double Bell() =>
            Math.Sqrt(-2.0 * Math.Log(1.0 - random.NextDouble())) * Math.Cos(2.0 * Math.PI * random.NextDouble());
    }
}
