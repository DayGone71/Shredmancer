using System;
using Shredmancer.Days;
using Shredmancer.Story;
using Shredmancer.Talk;

namespace Shredmancer.Hustle
{
    // What Sledge talks about besides Js: he asks if you play guitar, and then if you want to be in his band.
    // A cutscene with Uncle Jay can take over the introduction later: it only has to call MyBand.Asked() or MyBand.Join().
    public static class SledgeTalk
    {
        public const string Unit = "Unit: Couch"; // the marker of his place in The Ark

        // Returns the part of Sledge.txt he starts with.
        public static string Prepare(TalkGuide guide, Action<string> go, bool firstTime, bool atUnit)
        {
            guide.words["unit from"] = () => DayRules.Clock(MyBand.UnitFrom);
            guide.words["unit to"] = () => DayRules.Clock(MyBand.UnitTo);
            guide.conditions["in the band"] = () => MyBand.IsIn;
            guide.conditions["at the unit"] = () => atUnit;
            guide.actions["offer"] = () =>
            {
                MyBand.Asked();
                go("offer");
            };
            guide.actions["join"] = () =>
            {
                MyBand.Join();
                go("joined");
            };
            if (firstTime) return "hello";
            if (MyBand.IsIn) return atUnit ? "hello at the unit" : "hello bandmate";
            return MyBand.WasAsked ? "hello again" : "hello, one question"; // you left before he got to it
        }
    }
}
