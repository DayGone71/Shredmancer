using System;
using System.Collections.Generic;
using System.Linq;
using Shredmancer.Days;
using Shredmancer.Hustle;
using Shredmancer.Room;
using Shredmancer.World;
using UnityEngine;

namespace Shredmancer.Story
{
    // What player.json keeps about it.
    [Serializable]
    public class BandState
    {
        public bool asked;  // Sledge has offered you the spot, whatever you said
        public bool joined;
        public List<string> recruits = new List<string>(); // who you got to join, by their id in Bandmate.CanJoin
    }

    // The band you play in. It's Sledge's. Who else is in it is in Bandmate. What he says is in StreamingAssets/Talk/Sledge.txt.
    public static class MyBand
    {
        // When Sledge is at his unit in The Ark instead of at his wall. Only once you're in the band.
        public const float UnitFrom = 16f, UnitTo = 24f;
        public const float SammieFrom = 17.5f; // Jubilation closes at 5. She leaves when he does
        public const float RecruitsFrom = 19.5f; // Vargoth is in the flat before that

        static BandState State => PlayerSave.Current.band ??= new BandState();

        public static bool WasAsked => State.asked;
        public static bool IsIn => State.joined;

        public static void Asked()
        {
            State.asked = true;
            PlayerSave.Current.Save();
        }

        public static void Join()
        {
            State.asked = State.joined = true;
            PlayerSave.Current.Save();
        }

        public static bool Has(Bandmate who) => State.recruits.Contains(who.id);
        public static bool Has(string id) => State.recruits.Contains(id);

        // Who has the place they'd get, or null. There's one drummer and one singer at a time.
        public static Bandmate OnSamePlace(Bandmate who) => Bandmate.CanJoin.FirstOrDefault(other => other != who && other.plays == who.plays && Has(other));

        public static bool HasSomebodyOn(string plays) => Bandmate.All.Any(one => one.plays == plays);

        public static void Take(Bandmate who)
        {
            Bandmate before = OnSamePlace(who);
            if (before != null) State.recruits.Remove(before.id);
            if (!Has(who)) State.recruits.Add(who.id);
            PlayerSave.Current.Save();
        }

        // ---------- For the notepad ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AddCodes() => DevKeys.NewPage(null, "Sledge's band")
            .Add(1, "you never met Sledge", StartOver)
            .Add(2, "you're in the band", Join)
            .Add(3, "in, and he's at the unit", MeetAtUnit)
            .Add(4, "in, and Sammie's there too", MeetEverybody)
            .Add(5, "everybody, Leo sings", () => MeetWith("leo"))
            .Add(6, "everybody, Lizzy sings", () => MeetWith("lizzy"))
            .Add(7, "Vargoth has a smoke at work", () => DayClock.WaitUntil(SmokeBreak.From));

        static void StartOver()
        {
            PlayerSave.Current.band = new BandState();
            Pockets.Forget("sledge");
        }

        static void MeetAtUnit()
        {
            Join();
            if (!DayRules.Between(DayClock.Hour, UnitFrom, UnitTo)) DayClock.WaitUntil(UnitFrom);
        }

        static void MeetWith(string singer)
        {
            Join();
            Take(Bandmate.Find("vargoth"));
            Take(Bandmate.Find(singer));
            if (!DayRules.Between(DayClock.Hour, RecruitsFrom, UnitTo)) DayClock.WaitUntil(RecruitsFrom);
        }

        static void MeetEverybody()
        {
            Join();
            if (!DayRules.Between(DayClock.Hour, SammieFrom, UnitTo)) DayClock.WaitUntil(SammieFrom);
        }
    }
}
