namespace Shredmancer.Windmill
{
    // The S ranks are only about LOCKED presses. Below that, it's how steady you were overall.
    public static class WindmillRank
    {
        static readonly string[] Names = { "F", "D", "C", "B", "A", "S", "SS", "SSS" };

        // 0 = F ... 7 = SSS
        public static int Level(float lockedShare, float steadiness, bool allLocked)
        {
            if (allLocked) return 7;
            if (lockedShare >= 0.97f) return 6;
            if (lockedShare >= 0.93f) return 5;
            if (steadiness >= 0.85f) return 4;
            if (steadiness >= 0.70f) return 3;
            if (steadiness >= 0.50f) return 2;
            if (steadiness >= 0.30f) return 1;
            return 0;
        }

        public static int Level(WindmillJudge judge) => Level(judge.LockedShare, judge.Steadiness, judge.AllLocked);

        public static string Name(WindmillJudge judge) => Names[Level(judge)];
        public static string Name(float lockedShare, float steadiness, bool allLocked) => Names[Level(lockedShare, steadiness, allLocked)];

        // Who is ahead? Above 0 = a, below 0 = b, 0 = dead even. Rank first, then steadiness.
        public static int Compare(WindmillJudge a, WindmillJudge b)
        {
            int byRank = Level(a).CompareTo(Level(b));
            return byRank != 0 ? byRank : a.Steadiness.CompareTo(b.Steadiness);
        }
    }
}
