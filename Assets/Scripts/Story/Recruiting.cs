using System;
using Shredmancer.Days;
using Shredmancer.Talk;

namespace Shredmancer.Story
{
    // Asking somebody to join the band, for everybody in Bandmate.CanJoin. In their Talk file:
    //   [can join]         you're in the band, and they aren't
    //   [in the band]      they are
    //   [somebody else]    their place is taken, by {somebody else}
    //   !join              they're in, and whoever had their place is out. It goes on with "joined"
    //   {unit from}, {unit to}     when they're at the unit
    public static class Recruiting
    {
        public static void Prepare(TalkGuide guide, Bandmate who, Action<string> go)
        {
            guide.conditions["can join"] = () => MyBand.IsIn && !MyBand.Has(who);
            guide.conditions["in the band"] = () => MyBand.Has(who);
            guide.conditions["somebody else"] = () => MyBand.OnSamePlace(who) != null;
            guide.words["somebody else"] = () => MyBand.OnSamePlace(who)?.name ?? "";
            guide.words["unit from"] = () => DayRules.Clock(MyBand.RecruitsFrom);
            guide.words["unit to"] = () => DayRules.Clock(MyBand.UnitTo);
            guide.actions["join"] = () =>
            {
                MyBand.Take(who);
                go("joined");
            };
        }
    }
}
