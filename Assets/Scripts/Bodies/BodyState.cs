using System;
using UnityEngine;

namespace Shredmancer.Bodies
{
    public enum BodyPart { Head, Chest, LeftArm, RightArm, LeftLeg, RightLeg }

    // The player's body as plain numbers from 0 to 100. It's part of player.json. PlayerBody makes it live.
    [Serializable]
    public class BodyState
    {
        // Inside
        public float energy = 100f;
        public float food = BodyRules.StartFood;
        public float foodQuality = BodyRules.StartQuality; // 0 = all junk
        public float stamina = BodyRules.StartStamina; // trained. The breath you have right now is in PlayerBody.
        public float buzz;
        public float smokeLeft;                        // hours that the last smoke still works
        public float jLeft, foodOwed;                  // hours that a J still holds off hunger, and the food it will cost
        public float wiredLeft, energyOwed, jitters;   // hours that a coffee still works, the energy it will cost, and the calm you miss meanwhile
        public float calm = BodyRules.StartCalm;       // trained

        // Outside
        public float strength = BodyRules.StartStrength;
        public float[] condition = { 100f, 100f, 100f, 100f, 100f, 100f }; // in the order of BodyPart

        public bool seesReadout;       // somebody taught you to feel what your body is doing
        public GlassMarks glass = new GlassMarks(); // what you drew on the mirror
        public double livedUntil = -1; // hours, like DayClock.Now. Below 0: not used yet.

        // The same numbers, to try something out on.
        public BodyState Copy()
        {
            var copy = (BodyState)MemberwiseClone();
            copy.condition = (float[])condition.Clone();
            return copy;
        }

        public float this[BodyPart part]
        {
            get => condition[(int)part];
            set => condition[(int)part] = Mathf.Clamp(value, 0f, 100f);
        }
    }
}
