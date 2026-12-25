using UnityEngine;

namespace Shredmancer.Characters
{
    // The rules for body types. Everyone is made of the same capsules and spheres on the same joints,
    // so any body can windmill, play guitar or mosh. What differs is in here, and each control has
    // its own limits. To allow more extreme bodies, widen the numbers in the constructor.
    public class BodyShape
    {
        // Sizes, where 1 = Chad.
        public readonly float height, head, torso, shoulders, waist, hips, arms, legs, legLength, neck;

        // Extras, from 0 = none to 1 = as much as possible.
        public readonly float belly, abs, chest, glutes, bust;

        public BodyShape(float height = 1f, float head = 1f, float torso = 1f, float shoulders = 1f, float waist = 1f,
                         float hips = 1f, float arms = 1f, float legs = 1f,
                         float belly = 0f, float abs = 0f, float chest = 0f, float glutes = 0f,
                         float bust = 0f, float legLength = 1f, float neck = 1f)
        {
            this.height = Mathf.Clamp(height, 0.7f, 1.35f);
            this.head = Mathf.Clamp(head, 0.75f, 1.4f);            // stays the same when only the height changes
            this.torso = Mathf.Clamp(torso, 0.75f, 1.6f);
            this.shoulders = Mathf.Clamp(shoulders, 0.7f, 1.7f);
            this.waist = Mathf.Clamp(waist, 0.55f, 1f);            // under 1 with wide shoulders = V, with wide hips = hourglass
            this.hips = Mathf.Clamp(hips, 0.8f, 1.6f);
            this.arms = Mathf.Clamp(arms, 0.6f, 2f);
            this.legs = Mathf.Clamp(legs, 0.6f, 1.7f);
            this.legLength = Mathf.Clamp(legLength, 0.8f, 1.35f);  // legs only, the rest of the body rides on top
            this.neck = Mathf.Clamp(neck, 0.6f, 1.6f);
            this.belly = Mathf.Clamp01(belly);
            this.abs = Mathf.Clamp01(abs);
            this.chest = Mathf.Clamp01(chest);
            this.glutes = Mathf.Clamp01(glutes);
            this.bust = Mathf.Clamp01(bust);
        }
    }
}
