using System;
using Shredmancer.Story;
using Shredmancer.World;

namespace Shredmancer.Days
{
    // When places are open. The doors on the street are locked outside these hours, and the wait list (T twice) can skip to the next one.
    // A place that isn't in the list is always open. The menu (F1) goes everywhere at any time.
    public static class Openings
    {
        public class Hours
        {
            public string scene, name;
            public float from, to;
            public Func<float> closes; // instead of "to", if that changes
            public float Until => closes != null ? closes() : to;
            public bool bands; // bands might be playing all the time it's open, so time goes by slowly in there
        }

        public const float LizzyClosesEarly = 19f; // band practice

        public static readonly Hours[] All =
        {
            new Hours { scene = Places.Store, name = "Jubilation", from = 9f, to = 17f },
            new Hours { scene = Places.Coffee, name = "The coffee shop", from = 7f, closes = () => MyBand.Has("lizzy") ? LizzyClosesEarly : 23f }, // Claude's guess
            new Hours { scene = Places.Club, name = "The Lion's Den", from = 19.1f, to = 2f, bands = true }, // the board outside says doors at 6:66
            new Hours { scene = Places.Hall, name = "Minotaur's Maze", from = 20f, to = 3f, bands = true },
        };

        public static Hours Of(string scene) => Array.Find(All, hours => hours.scene == scene);

        public static bool IsShowTime(string scene)
        {
            Hours hours = Of(scene);
            return hours != null && hours.bands && DayRules.Between(DayClock.Hour, hours.from, hours.Until);
        }

        // Null when you can walk in, or else what the door has to say about it.
        public static string WhyClosed(string scene)
        {
            Hours hours = Of(scene);
            if (hours == null || DayRules.Between(DayClock.Hour, hours.from, hours.Until)) return null;
            return $"Locked. {hours.name} opens at {DayRules.Clock(hours.from)}.\n<size=70%>T twice: wait</size>";
        }
    }
}
