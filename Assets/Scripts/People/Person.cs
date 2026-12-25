using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Sits on the root of everyone PersonBuilder makes. It knows who they are and how big they are,
    // and cleans up the pictures and meshes that were made only for them.
    public class Person : MonoBehaviour
    {
        public PersonRecipe recipe;
        public float height; // metres, to the top of the head without the hair
        public float radius; // metres, from the middle to the widest part of the body
        public float mass;   // kilograms, roughly

        readonly List<Object> owned = new List<Object>();

        internal T Own<T>(T thing) where T : Object
        {
            owned.Add(thing);
            return thing;
        }

        internal void Measure(WindmillBody body, Transform head)
        {
            float scale = transform.localScale.x;
            height = (body.hips.localPosition.y + body.neck.localPosition.y + head.localPosition.y + head.localScale.y * 0.5f) * scale;

            BodyShape shape = recipe.Shape;
            float shoulders = body.shoulderWidth + body.arms[0].thickness, hips = 0.20f * shape.torso * shape.hips;
            float front = 0.17f * shape.torso + body.bellyDepth;
            radius = Mathf.Max(shoulders, hips, front) * scale;

            // The volume of the big parts, as if people were made of slightly airy water.
            float trunk = 0.62f * Mathf.PI * 0.21f * 0.16f * shape.torso * shape.torso * Mathf.Lerp(0.75f, 1f, shape.waist) * (1f + 0.9f * shape.belly + 0.25f * shape.chest);
            float bottom = 0.20f * Mathf.PI * 0.19f * 0.16f * shape.torso * shape.torso * shape.hips * (1f + 0.4f * shape.glutes);
            float limbs = 0f;
            for (int i = 0; i < 2; i++)
                limbs += Mathf.PI * (Square(body.arms[i].thickness) * 0.70f + Square(body.legs[i].thickness) * 2f * body.legBone);
            mass = (trunk + bottom + limbs) * scale * scale * scale * 550f + 5f * shape.head;

            float Square(float x) => x * x;
        }

        void OnDestroy()
        {
            foreach (Object thing in owned) Destroy(thing);
        }
    }
}
