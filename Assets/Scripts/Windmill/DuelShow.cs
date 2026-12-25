using UnityEngine;

namespace Shredmancer.Windmill
{
    // Whatever makes the smoke and lights during a duel: the stage, or the props in the practice room.
    public abstract class DuelShow : MonoBehaviour
    {
        // The genre's colours.
        public abstract LightLook Look { get; set; }

        // Called every frame. smoke and lights: how much each side gets, 0..1, same order as the characters.
        // playing: is a round running?
        public abstract void Tick(float[] smoke, float[] lights, double beats, bool playing);
    }
}
