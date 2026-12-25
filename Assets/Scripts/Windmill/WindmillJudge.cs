using System;

namespace Shredmancer.Windmill
{
    public enum Hit { Locked, Steady, Early, Late, Missed, WrongKey }

    // The rules of the windmill. No Unity in here: it only sees key presses and times.
    //
    // Steps are counted from the first beat: step 0 = W, 1 = D, 2 = X, 3 = A, 4 = W again...
    // What counts is being EVEN. If every press is 15 ms late, that is a steady windmill (or slow
    // speakers), so each press is compared with how the last few presses sat against the click.
    public class WindmillJudge
    {
        public const string Sequence = "WDXA";

        const double LockedWindow = 0.022; // seconds
        const double SteadyWindow = 0.045;
        const double MaxHabit = 0.080;     // beyond this you're not steady, you're just off the beat
        const double Reach = 0.75;         // how far from its step a press can land, in steps

        readonly double stepSeconds;
        readonly int totalSteps;

        int nextStep;          // the first step that hasn't been hit or missed yet
        double habit;          // your usual distance from the click: + is late
        bool hasHabit;
        int hitsThisWhirl;
        double quality;        // sum of 0..1 for every judged press
        int judged;
        int locked;

        public event Action<Hit, int> Judged; // what happened, and on which step

        public WindmillJudge(double stepSeconds, int totalSteps)
        {
            this.stepSeconds = stepSeconds;
            this.totalSteps = totalSteps;
        }

        public float Momentum { get; private set; }  // 0..1, how big the head swings
        public int Whirls { get; private set; }      // complete W-D-X-A circles
        public int Streak { get; private set; }      // presses in a row without a miss
        public int BestStreak { get; private set; }
        public float Steadiness => judged == 0 ? 0f : (float)(quality / judged); // 0..1
        public float LockedShare => judged == 0 ? 0f : (float)locked / judged;           // 0..1, wrong keys count against you
        public bool AllLocked => judged > 0 && locked == judged;
        public double Habit => habit;
        public bool Finished => nextStep >= totalSteps;

        // key is 0..3 for W, D, X, A. time is in seconds since step 0.
        public void Press(int key, double time)
        {
            Advance(time);
            if (Finished || time < -Reach * stepSeconds) return; // still counting in

            // Find the turn of this key that's closest to now.
            int step = key + 4 * (int)Math.Round((time / stepSeconds - key) / 4.0);
            double error = time - step * stepSeconds;
            if (step < nextStep || step >= totalSteps || Math.Abs(error) > Reach * stepSeconds)
            {
                Count(Hit.WrongKey, Math.Min(nextStep, totalSteps - 1));
                return;
            }

            while (nextStep < step) Miss(); // a press for a later step gives up on the ones before it
            nextStep++;

            if (!hasHabit)
            {
                habit = Clamp(error);
                hasHabit = true;
            }
            double unevenness = error - habit;
            habit = Clamp(habit + 0.2 * unevenness);

            hitsThisWhirl++;
            double off = Math.Abs(unevenness);
            Count(off <= LockedWindow ? Hit.Locked : off <= SteadyWindow ? Hit.Steady : unevenness < 0 ? Hit.Early : Hit.Late, step);
            EndWhirl(step);
        }

        // Call every frame so steps you never pressed count as missed.
        public void Advance(double time)
        {
            while (!Finished && time > (nextStep + Reach) * stepSeconds) Miss();
        }

        void Miss()
        {
            int step = nextStep++;
            Count(Hit.Missed, step);
            EndWhirl(step);
        }

        void EndWhirl(int step)
        {
            if (step % 4 != 3) return;
            if (hitsThisWhirl == 4) Whirls++;
            hitsThisWhirl = 0;
        }

        void Count(Hit hit, int step)
        {
            judged++;
            switch (hit)
            {
                case Hit.Locked: locked++; quality += 1.0; Swing(0.07f); break;
                case Hit.Steady: quality += 0.75; Swing(0.04f); break;
                case Hit.Early:
                case Hit.Late: quality += 0.35; Swing(-0.03f); break;
                default: Swing(-0.15f); break;
            }

            Streak = hit == Hit.Missed || hit == Hit.WrongKey ? 0 : Streak + 1;
            BestStreak = Math.Max(BestStreak, Streak);
            Judged?.Invoke(hit, step);
        }

        void Swing(float change) => Momentum = Math.Max(0f, Math.Min(1f, Momentum + change));
        static double Clamp(double seconds) => Math.Max(-MaxHabit, Math.Min(MaxHabit, seconds));
    }
}
