using System;
using UnityEngine;

namespace Shredmancer.Pit
{
    // Where the pit and the player's body meet. The pit doesn't know how a body works: it only reads the
    // numbers here and tells what happened. Whoever keeps track of the body fills them in, as often as they like.
    // With nobody filling them in, you're sober, fresh, of average strength and in one piece.
    public static class PitBody
    {
        // ---- how you are, 0..1

        public static float Strength = 0.5f; // 0.5 = average. How hard you hit, and how firmly you stand
        public static float Stamina = 1f;    // what you can spend right now. Empty = no more running, and weak shoves
        public static float Drunk = 0f;      // 1 = properly drunk. You're easier to knock over
        public static float Wobble = 0f;     // the same, but it goes on to 3 = about to black out. You trip over your own feet
        public static float Legs = 1f;       // 1 = fine. Bad legs are slower and trip sooner

        // ---- what happens to you

        // Something that costs energy. 1 = one shove with everything you've got. Running costs about 0.4 a second.
        public static event Action<float> Tired;

        // You hit the floor. how hard: 0..1. tripped: it was your own feet, or somebody lying there.
        public static event Action<float, bool> Fell;

        // Every knock you take: the change of speed as you feel it (x = to the right, z = forwards, metres
        // per second), and whether your left and your right shoulder were up against it.
        public static event Action<Vector3, bool, bool> Hit;

        internal static void Tire(float effort) => Tired?.Invoke(effort);
        internal static void HitTheFloor(float hard, bool tripped) => Fell?.Invoke(hard, tripped);

        internal static void Knocked(Vector3 change, bool left, bool right) => Hit?.Invoke(change, left, right);

        // Without this, a run in the editor would start with the numbers and listeners of the last one.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartFresh()
        {
            Strength = 0.5f;
            Stamina = Legs = 1f;
            Drunk = Wobble = 0f;
            Tired = null;
            Fell = null;
            Hit = null;
        }
    }
}
