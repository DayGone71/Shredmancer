using System.Collections.Generic;
using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Bodies
{
    // What your numbers do to how you look: training bulks and defines, and a beating leaves marks.
    public static class BodyLooks
    {
        static readonly Color Bruise = new Color(0.36f, 0.17f, 0.30f);

        // Your own character with the body you've trained. In a new game that's exactly how you made them.
        public static PersonRecipe Trained(PersonRecipe you)
        {
            PersonRecipe now = you.Copy();
            float strong = Gained(PlayerBody.State.strength, BodyRules.StartStrength), fit = Gained(PlayerBody.State.stamina, BodyRules.StartStamina);
            now.arms *= 1f + 0.35f * strong;
            now.shoulders *= 1f + 0.12f * strong;
            now.chest += 0.5f * strong;
            now.abs += 0.5f * strong + 0.3f * fit;
            now.glutes += 0.3f * strong + 0.2f * fit;
            now.legs *= 1f + 0.12f * strong + 0.1f * fit;
            now.belly *= 1f - 0.4f * fit;
            return now;
        }

        static float Gained(float value, float start) => Mathf.InverseLerp(start, 100f, value);

        // Bare skin that has been hit goes dark. Returns the new materials, for whoever made the body to clean up.
        public static List<Material> Mark(WindmillBody body, Color skin)
        {
            var made = new List<Material>();
            for (int side = 0; side < 2; side++) // 0 = their left
            {
                Limb(body.arms[side], side == 0 ? BodyPart.LeftArm : BodyPart.RightArm);
                Limb(body.legs[side], side == 0 ? BodyPart.LeftLeg : BodyPart.RightLeg);
            }
            Transform head = body.neck.Find("Head");
            if (head != null) Paint(head.GetComponent<Renderer>(), Color.Lerp(Color.white, new Color(0.78f, 0.55f, 0.62f), Marks(BodyPart.Head)));
            return made;

            void Limb(WindmillBody.Limb limb, BodyPart part)
            {
                foreach (Transform piece in new[] { limb.upper, limb.lower, limb.end })
                {
                    var renderer = piece.GetComponent<Renderer>();
                    if (renderer == null || renderer.sharedMaterial == null || !((Color32)renderer.sharedMaterial.color).Equals((Color32)skin)) continue; // it's covered
                    Paint(renderer, Color.Lerp(skin, Bruise, 0.6f * Marks(part)));
                }
            }

            void Paint(Renderer renderer, Color colour)
            {
                if (renderer == null) return;
                var material = new Material(renderer.sharedMaterial) { color = colour };
                made.Add(material);
                renderer.sharedMaterial = material;
            }
        }

        static float Marks(BodyPart part) => Mathf.InverseLerp(85f, 10f, PlayerBody.State[part]);
    }
}
