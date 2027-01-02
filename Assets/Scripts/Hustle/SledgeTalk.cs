using Shredmancer.Days;
using Shredmancer.Gig;
using Shredmancer.Room;
using Shredmancer.Story;
using Shredmancer.Tab;
using Shredmancer.Talk;
using UnityEngine;

namespace Shredmancer.Hustle
{
    // What Sledge talks about besides Js: he asks if you play guitar, and then if you want to be in his band.
    // A cutscene with Uncle Jay can take over the introduction later: it only has to call MyBand.Asked() or MyBand.Join().
    public static class SledgeTalk
    {
        public const string Unit = "Unit: Couch"; // the marker of his place in The Ark

        // Returns the part of Sledge.txt he starts with.
        public static string Prepare(TalkGuide guide, System.Action<string> go, bool firstTime, bool atUnit)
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
            guide.actions["plan"] = () =>
            {
                bool drums = MyBand.HasSomebodyOn(Instruments.Drums), vocals = MyBand.HasSomebodyOn(Bandmate.Vocals);
                go(drums ? vocals ? "plan, everybody" : "plan, no singer" : vocals ? "plan, no drummer" : "plan");
            };
            OfferPractice(guide);
            if (firstTime) return "hello";
            if (MyBand.IsIn) return atUnit ? "hello at the unit" : "hello bandmate";
            return MyBand.WasAsked ? "hello again" : "hello, one question"; // you left before he got to it
        }

        // "!practice" ends the conversation, and then you pick a song to play together. For every bandmate.
        public static void OfferPractice(TalkGuide guide)
        {
            var amp = Object.FindFirstObjectByType<PracticeSpot>();
            guide.conditions["can practice"] = () => amp != null && amp.whyNot() == null;
            guide.actions["practice"] = () => TalkScreen.Current.Close(() => amp.Ask(Object.FindFirstObjectByType<RoomPlayer>()));
        }
    }
}
