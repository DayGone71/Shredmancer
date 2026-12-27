using System;
using UnityEngine;

namespace Shredmancer.Days
{
    // Every number about time, in one place. Change them as you like: nothing else has to change with them.
    // Hours are on a 24 hour clock, and may have a fraction: 19.5 is half past seven in the evening.
    public static class DayRules
    {
        // ---------- How fast time goes while you walk around, in real minutes for one hour in the game ----------

        // The evening is slow, because that's when a show fits in: three bands and what's around it is
        // 20 to 25 real minutes, so 4 to 5 hours. The day is something you get through.
        public const float DayMinutesPerHour = 1f;
        public const float NightMinutesPerHour = 5f; // also while a band plays by day
        public const float NightFrom = 18f, NightTo = 6f;

        public const float HoldSpeed = 4f; // times as fast while you hold T

        // ---------- What things take, in hours ----------

        public const float LessonHours = 2f;    // one lesson from Mike, passed
        public const float PracticeHours = 1f;  // one time through a riff or a piece of homework
        public const float DuelHours = 0.5f;    // one windmill duel in the flat

        // ---------- Sleep ----------

        public const float BedFrom = 20f, BedTo = 5f;    // going to bed then is a night's sleep. Any other time it's a nap.
        public const float WakeAt = 8f;
        public const float NapHours = 3f;
        public const float RestedAfter = 6f;             // hours of night's sleep it takes to wake up rested
        public const float RestedFor = 16f;              // hours that it lasts
        public const float TiredAfter = 20f;             // hours awake, on a normal day. A hard one tires you sooner (see Bodies/BodyRules).
        public const float RestedPractice = 0.75f, TiredPractice = 1.5f; // how long practice and lessons take then

        // ---------- The sky ----------

        public const float Sunrise = 6.5f, Sunset = 19.5f;

        // ---------- A new game ----------

        public const double StartsAt = 17.0; // 5 PM on day 1

        static readonly string[] Weekdays = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" }; // day 1 is the first

        public static float MinutesPerHour(float hour) => Between(hour, NightFrom, NightTo) ? NightMinutesPerHour : DayMinutesPerHour;

        // Also works past midnight: from 20 to 2.
        public static bool Between(float hour, float from, float to)
        {
            hour = Mathf.Repeat(hour, 24f);
            from = Mathf.Repeat(from, 24f);
            to = Mathf.Repeat(to, 24f);
            return from <= to ? hour >= from && hour < to : hour >= from || hour < to;
        }

        // The first moment after now that it's that hour.
        public static double Next(double now, float hour)
        {
            double at = Math.Floor(now / 24.0) * 24.0 + Mathf.Repeat(hour, 24f);
            return at > now + 0.001 ? at : at + 24.0;
        }

        public static int Day(double time) => (int)Math.Floor(time / 24.0) + 1;
        public static string Weekday(double time) => Weekdays[(Day(time) - 1) % 7];

        // 19.5 becomes "7:30 PM".
        public static string Clock(double time)
        {
            int minutes = (int)Math.Floor(time * 60.0 + 0.001) % (24 * 60);
            int hour = minutes / 60;
            return $"{(hour + 11) % 12 + 1}:{minutes % 60:00} {(hour < 12 ? "AM" : "PM")}";
        }
    }
}
