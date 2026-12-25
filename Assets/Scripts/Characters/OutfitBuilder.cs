using UnityEngine;

namespace Shredmancer.Characters
{
    // Dresses a finished body in an Outfit. MetalheadBuilder calls this.
    public static class OutfitBuilder
    {
        public static void Build(WindmillBody body, MetalheadLook look, Transform torso, Transform head)
        {
            Outfit outfit = look.outfit;
            BodyShape shape = look.shape;
            Transform root = body.transform, hips = body.hips;

            body.standingFeet = outfit.standingFeet;
            body.wideFeet = outfit.wideFeet;
            body.hipCock = outfit.hipCock;
            body.handOnHip = outfit.handOnHip;
            body.hipWidth = 0.075f * shape.torso * shape.hips;
            // Just long enough for the wide stance, so the legs are nearly straight the rest of the time.
            float down = 0.72f + body.rise - body.heel, sideways = body.wideFeet - body.hipWidth;
            body.legBone = 0.508f * Mathf.Sqrt(down * down + sideways * sideways);
            body.toeDrop = outfit.stiletto ? 24f : 0f;

            if (outfit.garmentMesh != null) Worn(outfit.garmentMesh, "Garment", hips, outfit.garment);
            if (outfit.wingsMesh != null) Worn(outfit.wingsMesh, "Wing collar", hips, outfit.wings);
            if (outfit.skirtMesh != null)
                Worn(outfit.skirtMesh, "Skirt", root, outfit.skirt).localPosition = new Vector3(0f, 0.88f + body.rise, 0f);

            if (shape.bust > 0f)
            {
                float size = Mathf.Lerp(0.14f, 0.235f, shape.bust);
                body.chestDepth = size * 0.55f;
                for (int side = -1; side <= 1; side += 2)
                    MetalheadBuilder.Part(PrimitiveType.Sphere, "Bust", hips, outfit.bust,
                        new Vector3(side * Mathf.Max(0.098f * shape.torso, size * 0.43f), 0.46f, 0.125f * shape.torso + size * 0.12f), Vector3.one * size);
            }

            for (int i = 0; i < 2; i++)
            {
                DressLeg(body.legs[i], outfit, look.boots);
                DressArm(body.arms[i], outfit);
            }
            Jewellery(hips, body.neck, head, outfit, shape);
            if (outfit.skirtMesh != null) Skulls(root, hips, outfit, shape);
            Hair(root, torso, head, outfit);
            body.Pose(0f, 0f, 0f);
        }

        static void DressLeg(WindmillBody.Limb leg, Outfit outfit, Material boots)
        {
            if (outfit.shins != null) leg.lower.GetComponent<Renderer>().sharedMaterial = outfit.shins;
            if (outfit.heel <= 0f) return;

            // WindmillBody lays the boot flat: its Y points to the toes and its Z points down.
            Transform sole = Holder("Sole", leg.end);
            sole.localRotation = Quaternion.Euler(outfit.stiletto ? -24f : 0f, 0f, 0f);
            float heel = outfit.heel;
            if (outfit.stiletto)
            {
                Transform spike = MetalheadBuilder.Part(PrimitiveType.Cylinder, "Heel", sole, boots, new Vector3(0f, -0.095f, 0.03f + heel * 0.5f), new Vector3(0.026f, heel * 0.5f + 0.03f, 0.026f));
                spike.localRotation = Quaternion.Euler(90f, 0f, 0f);
                MetalheadBuilder.Part(PrimitiveType.Cube, "Front sole", sole, boots, new Vector3(0f, 0.075f, 0.065f + heel * 0.5f), new Vector3(0.10f, 0.13f, heel - 0.01f));
            }
            else MetalheadBuilder.Part(PrimitiveType.Cube, "Platform", sole, boots, new Vector3(0f, 0f, 0.045f + heel * 0.5f), new Vector3(0.145f, 0.30f, heel + 0.03f));
        }

        static void DressArm(WindmillBody.Limb arm, Outfit outfit)
        {
            if (outfit.gloves != null)
            {
                arm.lower.GetComponent<Renderer>().sharedMaterial = outfit.gloves;
                arm.end.GetComponent<Renderer>().sharedMaterial = outfit.gloves;
            }
            Transform wrist = Holder("Bangles", arm.lower);
            for (int i = 0; i < outfit.bangles; i++)
            {
                float across = arm.thickness * 1.7f + 0.026f + 0.006f * (i % 2);
                MetalheadBuilder.MeshPart(outfit.ringMesh, "Bangle", wrist, outfit.metal, new Vector3(0f, 0.03f + i * 0.021f, 0f), new Vector3(across, 0.12f, across))
                    .localRotation = Quaternion.Euler(i * 7f - 8f, 0f, 6f - i * 5f);
            }
        }

        static void Jewellery(Transform hips, Transform neck, Transform head, Outfit outfit, BodyShape shape)
        {
            float around = 0.15f * shape.neck + 0.018f;
            if (outfit.metal != null)
                MetalheadBuilder.MeshPart(outfit.ringMesh, "Choker", neck, outfit.metal, new Vector3(0f, 0.045f, 0f), new Vector3(around, 0.25f, around));

            if (outfit.cupPendant)
            {
                Transform cup = MetalheadBuilder.Pivot("Cup pendant", neck, new Vector3(0f, -0.005f, around * 0.5f + 0.012f));
                MetalheadBuilder.Part(PrimitiveType.Cylinder, "Cup", cup, outfit.metal, Vector3.zero, new Vector3(0.05f, 0.018f, 0.05f));
                MetalheadBuilder.Part(PrimitiveType.Cylinder, "Fill", cup, outfit.gem, new Vector3(0f, 0.017f, 0f), new Vector3(0.042f, 0.003f, 0.042f));
                MetalheadBuilder.Part(PrimitiveType.Sphere, "Drip", cup, outfit.gem, new Vector3(0.008f, -0.002f, 0.024f), new Vector3(0.013f, 0.032f, 0.010f));
            }
            if (outfit.invertedAnkh) InvertedAnkh(hips, outfit, shape);
            if (outfit.tridentEarring) Trident(head, outfit);

            // The head is a ball 1 unit across, scaled up.
            float unit = head.localScale.x;
            if (outfit.lipRing) // a closed circle through the bottom lip
            {
                Transform lip = MetalheadBuilder.Pivot("Bottom lip", head, Vector3.zero);
                MetalheadBuilder.MeshPart(outfit.ringMesh, "Lip ring", lip, outfit.metal, new Vector3(0.012f, -0.340f, 0.388f), new Vector3(0.040f / unit, 0.075f / unit, 0.040f / unit))
                    .localRotation = Quaternion.Euler(75f, 0f, 0f);
                var mouth = head.GetComponentInChildren<Mouth>();
                if (mouth != null) mouth.lipRing = lip;
            }
            if (outfit.browGem)
            {
                Transform gem = MetalheadBuilder.Part(PrimitiveType.Cube, "Brow gem", head, outfit.gem, new Vector3(0f, 0.255f, 0.445f), Vector3.one * (0.024f / unit));
                gem.localRotation = Quaternion.Euler(-30f, 0f, 45f);
                MetalheadBuilder.MeshPart(outfit.ringMesh, "Circlet", head, outfit.metal, new Vector3(0f, 0.285f, 0f), new Vector3(0.855f, 0.28f, 0.855f))
                    .localRotation = Quaternion.Euler(2f, 0f, 0f);
            }
            if (outfit.earrings > 0f)
                for (int side = -1; side <= 1; side += 2)
                    MetalheadBuilder.MeshPart(outfit.ringMesh, "Earring", head, outfit.metal,
                        new Vector3(side * 0.515f, -0.12f - outfit.earrings * 0.5f / unit, 0.04f), Vector3.one * (outfit.earrings / unit))
                        .localRotation = Quaternion.Euler(0f, side * 25f, 90f);
        }

        // Hangs on the chest: a chain from both sides of the neck, the long end at the top and the loop at the bottom.
        static void InvertedAnkh(Transform hips, Outfit outfit, BodyShape shape)
        {
            float front = 0.175f * shape.torso;
            Transform ankh = MetalheadBuilder.Pivot("Inverted ankh", hips, new Vector3(0f, 0.645f, front - 0.005f));
            ankh.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            MetalheadBuilder.Part(PrimitiveType.Cube, "Stem", ankh, outfit.metal, new Vector3(0f, -0.035f, 0f), new Vector3(0.016f, 0.075f, 0.010f));
            MetalheadBuilder.Part(PrimitiveType.Cube, "Arms", ankh, outfit.metal, new Vector3(0f, -0.070f, 0f), new Vector3(0.076f, 0.016f, 0.010f));
            const int pieces = 12;
            for (int i = 0; i < pieces; i++) Rod("Loop", ankh, outfit.metal, OnLoop(i), OnLoop(i + 1), 0.013f);
            for (int side = -1; side <= 1; side += 2)
                Rod("Chain", hips, outfit.metal, new Vector3(side * 0.075f * shape.torso, 0.735f, 0.165f * shape.torso), new Vector3(0f, 0.645f, front - 0.003f), 0.006f);

            Vector3 OnLoop(int i)
            {
                float angle = i * 2f * Mathf.PI / pieces;
                return new Vector3(Mathf.Sin(angle) * 0.024f, -0.108f + Mathf.Cos(angle) * 0.034f, 0f);
            }
        }

        // Skulls of all sizes on chains around the skirt, most of them on one hip.
        static void Skulls(Transform root, Transform hips, Outfit outfit, BodyShape shape)
        {
            float[] around = { 0.40f, 0.335f, 0.27f, 0.58f, 0.66f, 0.19f, 0.80f };
            float[] sizes = { 0.080f, 0.112f, 0.086f, 0.074f, 0.096f, 0.078f, 0.084f };
            float[] chains = { 0.10f, 0.15f, 0.09f, 0.13f, 0.09f, 0.13f, 0.11f };
            float waist = hips.localPosition.y;
            for (int i = 0; i < Mathf.Min(outfit.skulls, around.Length); i++)
            {
                Vector3 top = OutfitMeshes.OnSkirt(shape, around[i], 0.10f), below = OutfitMeshes.OnSkirt(shape, around[i], 0.75f);
                var outward = new Vector3(top.x, 0f, top.z).normalized;
                Transform chain = MetalheadBuilder.Pivot("Skull " + (i + 1), root, top + outward * 0.012f + Vector3.up * waist);
                // Down along the skirt, with the face looking away from it.
                chain.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.Cross(top - below, outward), top - below), top - below);
                int links = Mathf.RoundToInt(chains[i] / 0.018f);
                for (int l = 0; l < links; l++)
                    MetalheadBuilder.MeshPart(outfit.ringMesh, "Link", chain, outfit.metal, new Vector3(0f, -(l + 0.5f) * chains[i] / links, 0f), new Vector3(0.016f, 0.05f, 0.022f))
                        .localRotation = Quaternion.Euler(90f, l % 2 * 90f, 0f);
                Skull(chain, sizes[i], new Vector3(0f, -chains[i] - sizes[i] * 0.45f, sizes[i] * 0.3f), outfit);
                Hang(chain, chains[i] + sizes[i] * 0.5f, hips);
            }
        }

        static void Skull(Transform chain, float size, Vector3 position, Outfit outfit)
        {
            Transform skull = MetalheadBuilder.Pivot("Skull", chain, position);
            skull.localScale = Vector3.one * size;
            Transform Bit(PrimitiveType kind, string name, Material material, float x, float y, float z, float wide, float tall, float deep) =>
                MetalheadBuilder.Part(kind, name, skull, material, new Vector3(x, y, z), new Vector3(wide, tall, deep));

            Bit(PrimitiveType.Sphere, "Cranium", outfit.bone, 0f, 0.05f, 0f, 1f, 0.92f, 1.08f);
            Bit(PrimitiveType.Cube, "Cheeks", outfit.bone, 0f, -0.27f, 0.18f, 0.62f, 0.34f, 0.56f);
            Bit(PrimitiveType.Cube, "Jaw", outfit.bone, 0f, -0.60f, 0.16f, 0.50f, 0.17f, 0.50f).localRotation = Quaternion.Euler(12f, 0f, 0f);
            for (int side = -1; side <= 1; side += 2)
                Bit(PrimitiveType.Sphere, "Socket", outfit.sockets, side * 0.21f, 0.0f, 0.42f, 0.30f, 0.32f, 0.26f);
            Bit(PrimitiveType.Cube, "Nose", outfit.sockets, 0f, -0.20f, 0.455f, 0.11f, 0.13f, 0.03f).localRotation = Quaternion.Euler(0f, 0f, 45f);
            Bit(PrimitiveType.Cube, "Mouth", outfit.sockets, 0f, -0.47f, 0.20f, 0.52f, 0.12f, 0.50f);
            for (int tooth = 0; tooth < 4; tooth++)
                Bit(PrimitiveType.Cube, "Tooth", outfit.bone, (tooth - 1.5f) * 0.13f, -0.46f, 0.43f, 0.085f, 0.13f, 0.06f);
        }

        // A dinner fork, if you ask her.
        static void Trident(Transform head, Outfit outfit)
        {
            Transform earring = MetalheadBuilder.Pivot("Trident earring", head, new Vector3(0.50f, -0.07f, 0.26f));
            earring.localScale = Vector3.one / head.localScale.x;
            earring.localRotation = Quaternion.Euler(0f, 32f, 0f);
            Transform Bar(string name, float x, float y, float wide, float tall) =>
                MetalheadBuilder.Part(PrimitiveType.Cube, name, earring, outfit.metal, new Vector3(x, y, 0f), new Vector3(wide, tall, 0.008f));

            MetalheadBuilder.MeshPart(outfit.ringMesh, "Hook", earring, outfit.metal, new Vector3(0f, -0.008f, 0f), new Vector3(0.022f, 0.05f, 0.022f))
                .localRotation = Quaternion.Euler(90f, 0f, 0f);
            Bar("Handle", 0f, -0.055f, 0.009f, 0.08f);
            Bar("Neck", 0f, -0.098f, 0.056f, 0.010f);
            for (int prong = -1; prong <= 1; prong++)
            {
                float longer = prong == 0 ? 0.012f : 0f;
                Bar("Prong", prong * 0.0235f, -0.122f - longer * 0.5f, 0.009f, 0.048f + longer);
                Bar("Point", prong * 0.0235f, -0.147f - longer, 0.012f, 0.012f).localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            Hang(earring, 0.10f, null);
        }

        static void Hang(Transform thing, float length, Transform middle)
        {
            var dangle = thing.gameObject.AddComponent<Dangle>();
            dangle.length = length;
            dangle.middle = middle;
        }

        static void Rod(string name, Transform parent, Material material, Vector3 from, Vector3 to, float thick) =>
            MetalheadBuilder.Part(PrimitiveType.Cylinder, name, parent, material, (from + to) * 0.5f, new Vector3(thick, (to - from).magnitude * 0.5f, thick))
                .localRotation = Quaternion.FromToRotation(Vector3.up, to - from);

        static void Hair(Transform root, Transform torso, Transform head, Outfit outfit)
        {
            if (outfit.hornMesh != null)
                for (int side = -1; side <= 1; side += 2)
                    MetalheadBuilder.MeshPart(outfit.hornMesh, "Hair horn", head, outfit.hair, new Vector3(side * 0.24f, 0.36f, 0.02f), Vector3.one)
                        .localRotation = Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f) * Quaternion.Euler(0f, 0f, -14f);
            if (outfit.bangsMesh != null) Worn(outfit.bangsMesh, "Fringe", head, outfit.hair);

            if (outfit.ponytail > 0f)
            {
                HairTail tail = Tail("Ponytail", new Vector3(0f, 0.42f, -0.24f), new Vector3(0f, 0.7f, -1f), outfit.ponytail, 0.125f, outfit.hair);
                tail.ties = 5;
                tail.tieRings = new Transform[tail.ties];
                for (int i = 0; i < tail.ties; i++)
                    tail.tieRings[i] = MetalheadBuilder.MeshPart(outfit.ringMesh, "Hair ring", tail.transform, outfit.metal, Vector3.zero, new Vector3(0.062f, 0.30f, 0.062f));
                if (outfit.spadeMesh != null)
                    tail.tip = MetalheadBuilder.MeshPart(outfit.spadeMesh, "Spade", tail.transform, outfit.hair, Vector3.zero, Vector3.one * 0.19f);
                tail.Restart();
            }
            if (outfit.frontStrands > 0f)
                for (int side = -1; side <= 1; side += 2)
                {
                    Material colour = side < 0 ? outfit.leftStrand : outfit.rightStrand;
                    if (colour == null) continue;
                    Tail("Front strand", new Vector3(side * 0.36f, 0.24f, 0.22f), new Vector3(side, 0.1f, 0.35f), outfit.frontStrands, 0.055f, colour).Restart();
                }

            HairTail Tail(string name, Vector3 rootPoint, Vector3 direction, float length, float width, Material colour)
            {
                var hairObject = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                hairObject.transform.SetParent(root, false);
                hairObject.GetComponent<MeshRenderer>().sharedMaterial = colour;
                var tail = hairObject.AddComponent<HairTail>();
                tail.head = head;
                tail.torso = torso;
                tail.root = rootPoint;
                tail.direction = direction;
                tail.length = length;
                tail.width = width;
                return tail;
            }
        }

        static Transform Worn(Mesh mesh, string name, Transform parent, Material material) =>
            MetalheadBuilder.MeshPart(mesh, name, parent, material, Vector3.zero, Vector3.one);

        // Undoes the stretching of the limb it hangs on. WindmillBody does the same for arms and legs, but not for boots.
        static Transform Holder(string name, Transform limb)
        {
            Transform holder = MetalheadBuilder.Pivot(name, limb, Vector3.zero);
            Vector3 stretched = limb.localScale;
            holder.localScale = new Vector3(1f / stretched.x, 1f / stretched.y, 1f / stretched.z);
            return holder;
        }
    }
}
