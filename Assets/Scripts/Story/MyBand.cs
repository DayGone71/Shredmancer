using System;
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
    }

    // The band you play in. It's Sledge's. Who else is in it is in Bandmate. What he says is in StreamingAssets/Talk/Sledge.txt.
    public static class MyBand
    {
        // When Sledge is at his unit in The Ark instead of at his wall. Only once you're in the band.
        public const float UnitFrom = 16f, UnitTo = 24f;
        public const float SammieFrom = 17.5f; // Jubilation closes at 5. She leaves when he does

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

        // ---------- For the notepad ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AddCodes() => DevKeys.NewPage(null, "Sledge's band")
            .Add(1, "you never met Sledge", StartOver)
            .Add(2, "you're in the band", Join)
            .Add(3, "in, and he's at the unit", MeetAtUnit)
            .Add(4, "in, and Sammie's there too", MeetEverybody);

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

        static void MeetEverybody()
        {
            Join();
            if (!DayRules.Between(DayClock.Hour, SammieFrom, UnitTo)) DayClock.WaitUntil(SammieFrom);
        }
    }
}
