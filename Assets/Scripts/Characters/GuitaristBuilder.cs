using UnityEngine;

namespace Shredmancer.Characters
{
    // Turns a finished character into a guitarist: gives them fingers, a pick and a strap.
    public static class GuitaristBuilder
    {
        const int StrapPieces = 7;

        public static Guitarist Build(WindmillBody body, Material strapMaterial, Material pickMaterial)
        {
            Transform root = body.transform;
            var guitarist = root.gameObject.AddComponent<Guitarist>();
            guitarist.body = body;
            guitarist.lean = body.standingLean;
            Material skin = body.arms[0].end.GetComponent<Renderer>().sharedMaterial;

            // Undoes the character's height, so hands and pick always fit the guitar.
            float hand = 1f / root.localScale.x;

            // The fretting hand is a flat palm instead of a fist, so it fits behind the neck.
            guitarist.fist = body.arms[0].end.localScale;
            guitarist.palm = body.arms[0].end.localScale = new Vector3(0.115f, 0.085f, 0.075f) * hand;

            guitarist.fingers = new WindmillBody.Limb[4];
            for (int i = 0; i < 4; i++) guitarist.fingers[i] = Finger("Finger " + (i + 1), root, skin, (i == 3 ? 0.0085f : 0.010f) * hand);
            guitarist.thumb = Finger("Thumb", root, skin, 0.012f * hand);
            guitarist.pickFingers = new[] { Finger("Pick thumb", root, skin, 0.012f * hand), Finger("Pick finger", root, skin, 0.012f * hand) };

            guitarist.pick = Shape(PrimitiveType.Cube, "Pick", root, pickMaterial);
            guitarist.pick.localScale = new Vector3(0.022f, 0.022f, 0.003f) * hand;

            guitarist.strap = new Transform[StrapPieces];
            for (int i = 0; i < StrapPieces; i++) guitarist.strap[i] = Shape(PrimitiveType.Cube, "Strap", body.hips, strapMaterial);
            return guitarist;
        }

        static WindmillBody.Limb Finger(string name, Transform root, Material skin, float thickness)
        {
            var finger = new WindmillBody.Limb
            {
                upper = Shape(PrimitiveType.Capsule, name, root, skin),
                lower = Shape(PrimitiveType.Capsule, name + " end", root, skin),
                end = Shape(PrimitiveType.Sphere, name + " tip", root, skin),
                thickness = thickness,
            };
            finger.end.localScale = Vector3.one * thickness * 1.8f;
            return finger;
        }

        static Transform Shape(PrimitiveType shape, string name, Transform parent, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.name = name;
            part.GetComponent<Renderer>().sharedMaterial = material;
            part.transform.SetParent(parent, false);
            return part.transform;
        }
    }
}
