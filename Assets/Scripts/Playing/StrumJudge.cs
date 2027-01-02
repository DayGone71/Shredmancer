using System;
using System.Collections.Generic;
using Shredmancer.Windmill;

namespace Shredmancer.Playing
{
    // The rules of playing guitar. No Unity in here: it only sees keys and times, in seconds from the first beat.
    // The timing is the windmill's, and wider on Easy and Normal. What counts is being even, so always being a
    // little late costs nothing.
    //
    // A strum counts when every key of that moment is down. Every row is like a string: only the rightmost key you hold
    // on it sounds, whatever you hold to the left of it, and keys on other rows never matter. An open note (an empty
    // box) needs no key at all, only the strum.
    public class StrumJudge
    {
        public const int AnyRow = -1; // the arrows on Hard

        const double LockedWindow = 0.022, SteadyWindow = 0.045, MaxHabit = 0.080; // see WindmillJudge
        const double MostReach = 0.14;     // how far from its moment a strum can land
        const double ReachShare = 0.7;     // ...and never more than this much of the way to the next one
        const double FretGrace = 0.05;     // fingers can land this long after the pick
        const double AlternateGrace = 0.3; // after a pause, any stroke can come first

        class Stroke
        {
            public int index;
            public double time, unevenness;
        }

        readonly List<Strum> strums;
        readonly double[] times;
        readonly bool pickPerRow;  // Expert: every row has its own strum key
        readonly double kindness; // how much wider the windows are than the windmill's
        readonly bool[,] held = new bool[FretKeys.Rows, FretKeys.MostColumns];

        int next;          // the first strum that hasn't been judged
        Stroke waiting;    // picked, but the fingers aren't there yet
        double habit;
        bool hasHabit;
        bool lastWasUp;    // the last pick was the one for alternate picking
        double lastPick = double.NegativeInfinity;
        double quality;
        int judged, locked;

        // What happened, on which strum (-1 for a strum too many), and why if it went wrong.
        public event Action<Hit, int, string> Judged;

        // times are in order, one for each strum. grace: how much wider than usual the windows are, like for calm hands.
        public StrumJudge(List<Strum> strums, double[] times, PlayLevel level, double grace = 1.0)
        {
            this.strums = strums;
            this.times = times;
            pickPerRow = level == PlayLevel.Expert;
            kindness = (level == PlayLevel.Easy ? 1.6 : level == PlayLevel.Normal ? 1.3 : 1.0) * grace;
        }

        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public float Steadiness => judged == 0 ? 0f : (float)(quality / judged);
        public float LockedShare => judged == 0 ? 0f : (float)locked / judged;
        public bool AllLocked => judged > 0 && locked == judged;
        public double Habit => habit;
        public bool Finished => next >= times.Length && waiting == null;
        public int Next => next;

        public void SetFret(int row, int column, bool down, double time)
        {
            Advance(time);
            held[row, column] = down;
            if (waiting != null && FingersAreRight(waiting.index)) Land();
        }

        // row is the one whose strum key it was. isUp is the alternate picking key, which works for every row.
        public void Pick(int row, bool isUp, double time)
        {
            Advance(time);
            if (waiting != null) Fumble();

            bool twiceUp = isUp && lastWasUp && time - lastPick < AlternateGrace;
            lastWasUp = isUp;
            lastPick = time;

            int index = Closest(time);
            if (index < 0)
            {
                if (next < times.Length && time > times[0] - MostReach) Count(Hit.WrongKey, -1, "nothing to play there");
                return;
            }

            while (next < index) Miss(); // a later strum gives up on the ones before it
            next++;
            if (twiceUp)
            {
                Count(Hit.WrongKey, index, "go back to the strum key");
                return;
            }
            if (pickPerRow && !isUp && row != strums[index].LowestRow)
            {
                Count(Hit.WrongKey, index, "other row");
                return;
            }

            double error = time - times[index];
            if (!hasHabit)
            {
                habit = Clamp(error);
                hasHabit = true;
            }
            double unevenness = error - habit;
            habit = Clamp(habit + 0.2 * unevenness);

            waiting = new Stroke { index = index, time = time, unevenness = unevenness };
            if (FingersAreRight(index)) Land();
        }

        // Call every frame, so strums you never played count as missed.
        public void Advance(double time)
        {
            if (waiting != null && time > waiting.time + GraceAfter(waiting.index)) Fumble();
            while (next < times.Length && time > times[next] + Math.Max(0.0, habit) + Reach(next)) Miss();
        }

        // The strum that's nearest, if it's near enough.
        int Closest(double time)
        {
            int best = -1;
            double bestDistance = double.MaxValue;
            for (int i = next; i < times.Length && times[i] < time + 2.0 * MostReach; i++)
            {
                double distance = Math.Abs(time - times[i] - habit);
                if (distance > Reach(i) || distance >= bestDistance) continue;
                best = i;
                bestDistance = distance;
            }
            return best;
        }

        double Reach(int index) => Math.Min(MostReach, GapAround(index) * ReachShare);

        double GraceAfter(int index) => Math.Min(FretGrace * kindness, GapAround(index) * 0.5);

        double GapAround(int index)
        {
            double gap = 1.0;
            if (index > 0) gap = Math.Min(gap, times[index] - times[index - 1]);
            if (index + 1 < times.Length) gap = Math.Min(gap, times[index + 1] - times[index]);
            return gap;
        }

        bool FingersAreRight(int index)
        {
            foreach (Press press in strums[index].presses)
                if (!IsRight(press)) return false;
            return true;
        }

        bool IsRight(Press press) => press.open || Fretted(press.row) == press.column;

        // The rightmost key that's down on a row, or -1.
        int Fretted(int row)
        {
            for (int column = FretKeys.MostColumns - 1; column >= 0; column--)
                if (held[row, column]) return column;
            return -1;
        }

        void Land()
        {
            Stroke stroke = waiting;
            waiting = null;
            double off = Math.Abs(stroke.unevenness);
            Count(off <= LockedWindow * kindness ? Hit.Locked : off <= SteadyWindow * kindness ? Hit.Steady : stroke.unevenness < 0 ? Hit.Early : Hit.Late, stroke.index, "");
        }

        void Fumble()
        {
            int index = waiting.index;
            waiting = null;
            Count(Hit.WrongKey, index, WhatWasWrong(index));
        }

        // Like "C held, X needed".
        string WhatWasWrong(int index)
        {
            foreach (Press press in strums[index].presses)
            {
                if (IsRight(press)) continue;
                int there = Fretted(press.row);
                return $"{(there < 0 ? "nothing" : FretKeys.Names[press.row][there].ToString())} held, {FretKeys.Names[press.row][press.column]} needed";
            }
            return "wrong frets";
        }

        void Miss() => Count(Hit.Missed, next++, "");

        void Count(Hit hit, int index, string why)
        {
            judged++;
            if (hit == Hit.Locked) locked++;
            quality += Worth(hit);
            Streak = hit == Hit.Missed || hit == Hit.WrongKey ? 0 : Streak + 1;
            BestStreak = Math.Max(BestStreak, Streak);
            Judged?.Invoke(hit, index, why);
        }

        // What a strum counts for, from 0 to 1.
        public static double Worth(Hit hit) => hit == Hit.Locked ? 1.0 : hit == Hit.Steady ? 0.75 : hit == Hit.Early || hit == Hit.Late ? 0.35 : 0.0;

        static double Clamp(double seconds) => Math.Max(-MaxHabit, Math.Min(MaxHabit, seconds));
    }
}
