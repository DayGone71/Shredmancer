using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Gig
{
    // The little wooden metronome in the practice space, for when there's no drummer. E turns it on or off, and so does
    // M before a song. It only ticks while you play together (see BandPractice).
    public class MetronomeSpot : RoomSpot
    {
        const float Swing = 24f; // degrees

        public Transform arm;

        public static bool IsOn { get; private set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartFresh() => IsOn = true;

        public static void Switch() => IsOn = !IsOn;

        void Update() => prompt = IsOn ? "turn the metronome off" : "turn the metronome on";

        public override void Use(RoomPlayer player)
        {
            Switch();
            player.hud.Say(IsOn ? "On. It ticks when there's nobody on drums." : "Off. Keep time yourselves.");
        }

        // beats: since the song started. It's all the way to one side on every beat.
        public void Move(double beats) => arm.localRotation = Quaternion.Euler(0f, 0f, Swing * Mathf.Cos((float)(beats % 2.0) * Mathf.PI));
        public void Rest() => arm.localRotation = Quaternion.identity;
    }
}
