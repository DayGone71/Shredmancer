using UnityEngine;

namespace Shredmancer.Outdoors
{
    // Every number about the Park and playing in it. Change them as you like: nothing else has to change with them.
    public static class ParkRules
    {
        // ---------- Leo ----------

        // When he plays on the bridge. The rest of the time his guitar is just standing there. He comes in through the
        // gate early enough to start at the hour, and at the end he stops, packs up and walks home.
        public static readonly (float from, float to)[] LeoPlays = { (10f, 14f), (17f, 19f) };
        public static readonly (float from, float to)[] LeoPlaysInBand = { (10f, 14f) }; // once he sings in yours
        public const float LeoSetsUp = 12f;     // seconds from the end of his walk to the first note, a few to spare
        public const float LeoRests = 9f;       // seconds between two pieces
        public const int LeoRepeats = 4;        // times through a riff
        public const float LeoIsGood = 0.85f;   // how well he plays, 0 to 1
        public const float HeardFrom = 60f;     // metres. Past that you don't hear him at all

        // ---------- Who comes to listen ----------

        public const float ComesFor = 0.45f;    // how good it has to be before anybody stops
        public const float LeavesBelow = 0.3f;  // and when they've heard enough
        public const float HearsYou = 60f;      // metres along the path
        public const float StopChance = 0.8f;   // of the people who come past while it's good
        public const float ListensAtLeast = 14f, ListensAtMost = 38f; // seconds before they reach for their pockets
        public const float StaysChance = 0.55f; // after tipping. The others walk on
        public const float WildChance = 0.12f;  // that a tip comes with a windmill, when you're on fire. This isn't that kind of crowd
        public const float WildFrom = 0.9f;

        // ---------- Tips ----------

        // What one person drops in the case. Playing better doesn't get you more from everybody, but more people stop
        // and more of them pay. Once in a while somebody has a ten.
        public static int Tip(float howGood, System.Random dice)
        {
            if (dice.NextDouble() < 0.06 * howGood) return 10;
            return 1 + dice.Next(1 + Mathf.RoundToInt(4f * howGood));
        }

        public const int TipForLeo = 5;         // what you can give him

        // A name you make on a bridge is a small one. rankLevel is WindmillRank.Level: 4 = A.
        public static int Rep(int rankLevel, int tips) => rankLevel >= 4 && tips >= 3 ? 1 : 0;

        // ---------- Bread for the ducks ----------

        public const int BreadAtFirst = 3;      // dollars, while nobody leads the race for Mayor
        public const int BreadPerAct = 1;       // dearer for every act Abel wins, cheaper for every act Cain wins
        public const int BreadAtLeast = 1;      // as long as the race is on
        public const int BreadUnderCain = 0;    // once Cain is the Mayor. Under Abel there's no machine any more
        public const int BreadThrows = 3;       // a half and two quarters

        public static int BreadPrice => Story.Race.Mayor == Story.Candidate.Cain
            ? BreadUnderCain
            : Mathf.Max(BreadAtLeast, BreadAtFirst - BreadPerAct * Story.Race.CainsLead);

        // ---------- How busy it is ----------

        public static int Walkers(float hour) =>
            hour < 5f ? 2 : hour < 8f ? 5 : hour < 11f ? 10 : hour < 20f ? 14 : hour < 22.5f ? 8 : 4;

        public static bool PlayTime(float hour) => hour >= 10f && hour < 19.5f; // the frisbee and the people under the trees
    }
}
