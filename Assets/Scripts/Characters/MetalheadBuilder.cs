using UnityEngine;

namespace Shredmancer.Characters
{
    // Builds a metalhead out of primitives: capsule body, ball head, capsule limbs.
    // Everybody faces +Z and stands with their feet at the root object's position.
    public static class MetalheadBuilder
    {
        const float HeadSize = 0.42f;

        public static WindmillBody Build(MetalheadLook look)
        {
            var root = new GameObject(look.name).transform;
            var body = root.gameObject.AddComponent<WindmillBody>();

            BodyShape shape = look.shape;
            float width = shape.torso;
            root.localScale = Vector3.one * shape.height;
            Material shirt = look.torso != null ? look.torso : look.clothes;
            Material trousers = look.trousers != null ? look.trousers : look.clothes;

            // Long legs and heels lift everything above them.
            float heel = look.outfit == null ? 0f : look.outfit.heel;
            float rise = 0.84f * (shape.legLength - 1f) + heel;

            Transform hips = Pivot("Hips", root, new Vector3(0f, 0.88f + rise, 0f));
            Transform torso = Part(PrimitiveType.Capsule, "Torso", hips, shirt,
                new Vector3(0f, 0.36f, 0f), new Vector3(0.46f * width * shape.waist, 0.40f, 0.34f * width * Mathf.Lerp(1f, shape.waist, 0.5f)));
            Part(PrimitiveType.Sphere, "Pelvis", root, trousers,
                new Vector3(0f, 0.86f + rise, 0f), new Vector3(0.40f * width * shape.hips, 0.26f, 0.32f * width));
            BuildShape(root, hips, shape, shirt, trousers, rise);

            Transform neck = Pivot("Neck", hips, new Vector3(0f, 0.70f, 0f));
            Part(PrimitiveType.Capsule, "Neck skin", neck, look.skin, new Vector3(0f, 0.05f, 0f), new Vector3(0.15f * shape.neck, 0.12f, 0.15f * shape.neck));

            // Heads keep their size when the body gets taller or shorter.
            float headSize = HeadSize * shape.head / shape.height;
            Transform head = MeshPart(look.headMesh, "Head", neck, look.head,
                new Vector3(0f, 0.06f + 0.21f * headSize / HeadSize, 0f), Vector3.one * headSize);

            if (look.mouths != null)
            {
                Transform layer = MeshPart(look.mouthMesh, "Mouth", head, look.mouth, Vector3.zero, Vector3.one);
                layer.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mouth = layer.gameObject.AddComponent<Mouth>();
                mouth.set = look.mouths;
                mouth.Show(MouthShape.Rest);
            }

            if (look.eyeMesh != null)
            {
                Transform layer = MeshPart(look.eyeMesh, "Eyes", head, look.eye, Vector3.zero, Vector3.one);
                layer.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var eyes = layer.gameObject.AddComponent<Eyes>();
                eyes.irisSize = look.irisSize;
                eyes.offset = look.eyeOffset;
                eyes.Show(look.eyes);
            }

            // Broad shoulders need something to hang on.
            if (shape.shoulders > width || shape.waist < 1f)
                Part(PrimitiveType.Capsule, "Shoulders", hips, shirt, new Vector3(0f, 0.60f, 0f),
                    new Vector3(0.15f, 0.23f * shape.shoulders + 0.06f, 0.16f)).localRotation = Quaternion.Euler(0f, 0f, 90f);

            if (look.workClothes) BuildWorkClothes(root, hips, look, trousers);
            else if (!look.noBelt) BuildBulletBelt(root, look, rise);

            body.hips = hips;
            body.neck = neck;
            body.shoulderWidth = 0.23f * shape.shoulders;
            body.bellyDepth = BellyDepth(shape);
            body.torsoWidth = width;
            body.rise = rise;
            body.heel = heel;
            body.standingLean = look.standingLean;
            body.arms = new WindmillBody.Limb[2];
            body.legs = new WindmillBody.Limb[2];
            for (int side = 0; side < 2; side++)
            {
                string label = side == 0 ? "Left" : "Right";
                Material sleeve = look.bareArms ? look.skin : look.clothes;
                body.arms[side] = new WindmillBody.Limb
                {
                    upper = Part(PrimitiveType.Capsule, label + " upper arm", root, shirt, Vector3.zero, Vector3.one),
                    lower = Part(PrimitiveType.Capsule, label + " forearm", root, sleeve, Vector3.zero, Vector3.one),
                    end = Part(PrimitiveType.Sphere, label + " fist", root, look.skin, Vector3.zero, new Vector3(0.12f, 0.12f, 0.13f)),
                    thickness = 0.065f * shape.arms,
                };
                body.legs[side] = new WindmillBody.Limb
                {
                    upper = Part(PrimitiveType.Capsule, label + " thigh", root, trousers, Vector3.zero, Vector3.one),
                    lower = Part(PrimitiveType.Capsule, label + " shin", root, trousers, Vector3.zero, Vector3.one),
                    end = Part(PrimitiveType.Capsule, label + " boot", root, look.boots, Vector3.zero, new Vector3(0.15f, 0.17f, 0.14f)),
                    thickness = 0.085f * shape.legs,
                };
                if (look.workClothes) BuildRolledSleeveAndPocket(body.arms[side], body.legs[side], side == 0 ? -1f : 1f, look.clothes, trousers);
                if (look.spikedGauntlets) BuildGauntlet(body.arms[side].lower, look);
            }

            if (look.ring != null)
                Part(PrimitiveType.Cube, "Blue diamond ring", body.arms[1].end, look.ring,
                    new Vector3(0.1f, 0.12f, 0.48f), Vector3.one * 0.26f).localRotation = Quaternion.Euler(45f, 0f, 45f);

            body.Pose(0f, 0f, 0f);

            if (look.outfit != null) OutfitBuilder.Build(body, look, torso, head);

            if (look.flatTopMesh != null)
            {
                MeshPart(look.flatTopMesh, "Flat-top", head, look.head, Vector3.zero, Vector3.one);
                return body;
            }

            if (look.hairLength <= 0f) return body;

            var hairObject = new GameObject("Hair", typeof(MeshFilter), typeof(MeshRenderer));
            hairObject.transform.SetParent(root, false);
            hairObject.GetComponent<MeshRenderer>().sharedMaterial = look.head; // the hair is painted on the head texture
            var hair = hairObject.AddComponent<HairLocks>();
            hair.head = head;
            hair.torso = torso;
            hair.length = look.hairLength;
            hair.Restart();
            return body;
        }

        static float BellyDepth(BodyShape shape) => 0.20f * shape.belly;

        // The extra spheres that give a body its shape. A body with every extra at 0 gets none of them.
        static void BuildShape(Transform root, Transform hips, BodyShape shape, Material shirt, Material trousers, float rise)
        {
            float width = shape.torso;
            float front = 0.17f * width * Mathf.Lerp(1f, shape.waist, 0.5f);

            // A narrow waist keeps its full-size ribcage above it.
            if (shape.waist < 1f)
                Part(PrimitiveType.Sphere, "Ribcage", hips, shirt, new Vector3(0f, 0.50f, 0f), new Vector3(0.47f * width, 0.42f, 0.35f * width));

            if (shape.chest > 0f)
                for (int side = -1; side <= 1; side += 2)
                    Part(PrimitiveType.Sphere, "Chest", hips, shirt, new Vector3(side * 0.095f * width, 0.49f, 0.12f * width),
                        new Vector3(0.225f * width, 0.16f, 0.12f + 0.07f * shape.chest));

            if (shape.belly > 0f)
            {
                float size = Mathf.Lerp(0.8f, 1.35f, shape.belly);
                float depth = front + BellyDepth(shape); // from the spine to the front of the belly
                Part(PrimitiveType.Sphere, "Belly", hips, shirt, new Vector3(0f, 0.20f, depth * 0.35f),
                    new Vector3(0.46f * width * size, 0.40f * size, depth * 1.3f));
            }

            if (shape.abs > 0f)
                for (int row = 0; row < 3; row++)
                    for (int side = -1; side <= 1; side += 2)
                        Part(PrimitiveType.Sphere, "Ab", hips, shirt, new Vector3(side * 0.042f, 0.15f + row * 0.085f, front + BellyDepth(shape) - 0.006f),
                            new Vector3(0.078f, 0.076f, 0.02f + 0.035f * shape.abs));

            if (shape.glutes > 0f)
            {
                float size = Mathf.Lerp(0.18f, 0.30f, shape.glutes);
                for (int side = -1; side <= 1; side += 2)
                    Part(PrimitiveType.Sphere, "Glute", root, trousers, new Vector3(side * 0.095f * width * shape.hips, 0.85f + rise, -0.10f * width - 0.05f * shape.glutes),
                        new Vector3(size * shape.hips, size, size));
            }
        }

        static void BuildBulletBelt(Transform root, MetalheadLook look, float rise)
        {
            const int bullets = 22;
            float width = look.shape.torso;
            for (int i = 0; i < bullets; i++)
            {
                float angle = i * 2f * Mathf.PI / bullets;
                var position = new Vector3(Mathf.Sin(angle) * 0.215f * width * look.shape.hips, 0.90f + rise, Mathf.Cos(angle) * 0.175f * width);
                Part(PrimitiveType.Capsule, "Bullet", root, look.metal, position, new Vector3(0.03f, 0.04f, 0.03f));
            }
        }

        // Everything here is thin boxes on the front of the torso, which is where the creases would be.
        static void BuildWorkClothes(Transform root, Transform hips, MetalheadLook look, Material trousers)
        {
            float width = look.shape.torso;
            float front = 0.17f * width;

            // Belt and buckle.
            Part(PrimitiveType.Cylinder, "Belt", root, look.boots, new Vector3(0f, 0.90f, 0f), new Vector3(0.475f * width * look.shape.hips, 0.022f, 0.355f * width));
            Part(PrimitiveType.Cube, "Buckle", root, look.metal, new Vector3(0f, 0.90f, front + 0.008f), new Vector3(0.065f, 0.05f, 0.015f));

            Part(PrimitiveType.Cube, "Button strip", hips, look.clothes, new Vector3(0f, 0.33f, front - 0.002f), new Vector3(0.036f, 0.52f, 0.012f));
            for (int i = 0; i < 6; i++)
                Part(PrimitiveType.Sphere, "Button", hips, look.boots, new Vector3(0f, 0.10f + i * 0.09f, front + 0.005f), new Vector3(0.014f, 0.014f, 0.008f));

            for (int side = -1; side <= 1; side += 2)
            {
                // The torso curves away from the front, so the pockets are turned to lie flat on it.
                Quaternion turned = Quaternion.Euler(0f, side * 22f, 0f);
                var pocket = new Vector3(side * 0.118f * width, 0.47f, front * 0.86f);
                Part(PrimitiveType.Cube, "Pocket", hips, look.clothes, pocket, new Vector3(0.095f, 0.11f, 0.014f)).localRotation = turned;
                Part(PrimitiveType.Cube, "Pocket flap", hips, look.clothes, pocket + new Vector3(0f, 0.045f, 0.004f), new Vector3(0.103f, 0.035f, 0.018f)).localRotation = turned;
                Part(PrimitiveType.Cube, "Collar", hips, look.clothes, new Vector3(side * 0.058f, 0.752f, 0.088f), new Vector3(0.10f, 0.06f, 0.014f))
                    .localRotation = Quaternion.Euler(-50f, side * 24f, side * 20f);
            }
        }

        // The limbs are stretched capsules, so these go in holders that WindmillBody keeps at normal size.
        static void BuildRolledSleeveAndPocket(WindmillBody.Limb arm, WindmillBody.Limb leg, float side, Material shirt, Material trousers)
        {
            Transform cuff = Pivot("Rolled sleeve", arm.upper, new Vector3(0f, 0.62f, 0f));
            float around = arm.thickness * 2f;
            Part(PrimitiveType.Cylinder, "Roll", cuff, shirt, Vector3.zero, new Vector3(around + 0.026f, 0.030f, around + 0.026f));
            Part(PrimitiveType.Cylinder, "Roll edge", cuff, shirt, new Vector3(0f, 0.022f, 0f), new Vector3(around + 0.036f, 0.010f, around + 0.036f));

            Transform cargo = Pivot("Cargo pocket", leg.upper, new Vector3(0f, 0.15f, 0f));
            float outside = side * leg.thickness;
            Part(PrimitiveType.Cube, "Pocket", cargo, trousers, new Vector3(outside, 0f, 0f), new Vector3(0.03f, 0.15f, 0.12f));
            Part(PrimitiveType.Cube, "Flap", cargo, trousers, new Vector3(outside, -0.06f, 0f), new Vector3(0.04f, 0.045f, 0.13f));
        }

        // Three rings of spikes. The forearm is a stretched capsule, so the spikes go in a
        // holder that WindmillBody keeps at normal size.
        static void BuildGauntlet(Transform forearm, MetalheadLook look)
        {
            Transform holder = Pivot("Gauntlet", forearm, Vector3.zero);
            for (int ring = 0; ring < 3; ring++)
            for (int i = 0; i < 6; i++)
            {
                Quaternion around = Quaternion.Euler(0f, i * 60f + ring * 30f, 0f);
                Transform spike = MeshPart(look.spikeMesh, "Spike", holder, look.metal,
                    around * new Vector3(0f, 0f, 0.045f) + Vector3.up * (ring * 0.06f - 0.03f), new Vector3(0.03f, 0.09f, 0.03f));
                spike.localRotation = around * Quaternion.Euler(90f, 0f, 0f);
            }
        }

        internal static Transform Pivot(string name, Transform parent, Vector3 position)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        internal static Transform Part(PrimitiveType shape, string name, Transform parent, Material material, Vector3 position, Vector3 scale)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(part.GetComponent<Collider>()); // nothing bumps into them yet
            return Place(part, name, parent, material, position, scale);
        }

        internal static Transform MeshPart(Mesh mesh, string name, Transform parent, Material material, Vector3 position, Vector3 scale)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            return Place(part, name, parent, material, position, scale);
        }

        static Transform Place(GameObject part, string name, Transform parent, Material material, Vector3 position, Vector3 scale)
        {
            part.name = name;
            part.GetComponent<Renderer>().sharedMaterial = material;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            return part.transform;
        }
    }
}
