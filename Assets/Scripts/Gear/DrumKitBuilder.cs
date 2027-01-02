using System;
using UnityEngine;

namespace Shredmancer.Gear
{
    // Builds Vargoth's kit: two bass drums with candles on them, toms held up by bones,
    // and a fast-food bucket to sit on. The plain one is for everybody else. It has the same
    // drums in the same places, so any drummer can play either.
    public static class DrumKitBuilder
    {
        public class Materials
        {
            public Material shell, hoop, metal, dark, cymbal, head, bone, wax, flame, bucket, lid;
            public Material[] kickHeads; // one picture for each bass drum, 0 = the drummer's left
        }

        const float KickRadius = 0.30f, KickDepth = 0.42f, KickX = 0.32f, KickZ = 0.50f;
        static readonly Vector3 Seat = new Vector3(0f, 0.46f, -0.68f);

        public static DrumKitModel Build(Materials look, Func<Mesh, Mesh> keepMesh, bool plain = false)
        {
            Transform root = new GameObject("Drum Kit").transform;
            var kit = root.gameObject.AddComponent<DrumKitModel>();

            // Both are 1 metre across, and get scaled to fit every drum and cymbal.
            Mesh skin = keepMesh(GearMeshes.Lathe("Drum Head", new[] { new Vector2(0.5f, 0f), Vector2.zero }, true));
            Mesh cymbal = keepMesh(GearMeshes.Lathe("Cymbal", CymbalProfile(), true, 40));

            kit.pedals = new DrumKitModel.Pedal[2];
            for (int i = 0; i < 2; i++) kit.pedals[i] = BuildKick(root, look, skin, i, plain);

            Drum("Snare", root, look, skin, look.head, new Vector3(-0.04f, 0.60f, -0.20f), Quaternion.Euler(-4f, 0f, 0f), 0.18f, 0.14f, 8);
            Stand(root, look, new Vector3(-0.04f, 0f, -0.20f), new Vector3(-0.04f, 0.53f, -0.20f), 0.17f);
            kit.snare = new Vector3(-0.04f, 0.68f, -0.21f);

            for (int side = -1; side <= 1; side += 2)
            {
                float radius = side < 0 ? 0.155f : 0.17f;
                var middle = new Vector3(side * 0.20f, 0.80f, 0.24f);
                Drum("Tom", root, look, skin, look.head, middle, Quaternion.Euler(-20f, side * -8f, 0f), radius, 0.24f, 6);
                Vector3 from = new Vector3(side * 0.27f, 0.58f, 0.46f), to = middle + new Vector3(side * 0.02f, 0.02f, 0.13f);
                if (plain) GearParts.Rod("Tom arm", root, look.metal, from, to, 0.013f);
                else Bone(root, look, from, to);
            }

            Drum("Floor Tom", root, look, skin, look.head, new Vector3(0.60f, 0.45f, -0.22f), Quaternion.identity, 0.21f, 0.40f, 8);
            for (int i = 0; i < 3; i++)
            {
                Vector3 around = Quaternion.Euler(0f, 40f + i * 120f, 0f) * Vector3.forward * 0.228f + new Vector3(0.60f, 0f, -0.22f);
                GearParts.Rod("Leg", root, look.metal, around, around + Vector3.up * 0.42f, 0.009f);
                GearParts.Shape(PrimitiveType.Sphere, "Rubber foot", root, look.dark, around + Vector3.up * 0.015f, Vector3.one * 0.035f);
            }

            // Hi-hat: two cymbals that nearly touch.
            var hat = new Vector3(-0.56f, 0f, -0.14f);
            Stand(root, look, hat, hat + Vector3.up * 0.98f, 0.17f);
            Cymbal(root, look, cymbal, hat + Vector3.up * 0.88f, Quaternion.identity, 0.35f);
            Cymbal(root, look, cymbal, hat + Vector3.up * 0.862f, Quaternion.Euler(180f, 0f, 0f), 0.35f);

            CymbalOnBoom(root, look, cymbal, new Vector3(-0.84f, 0f, 0.36f), new Vector3(-0.66f, 1.36f, 0.30f), Quaternion.Euler(-20f, 0f, -14f), 0.44f);
            CymbalOnBoom(root, look, cymbal, new Vector3(0.80f, 0f, 0.46f), new Vector3(0.58f, 1.40f, 0.36f), Quaternion.Euler(-22f, 0f, 14f), 0.46f);
            var ride = new Vector3(0.80f, 0.98f, 0.06f);
            CymbalOnBoom(root, look, cymbal, new Vector3(0.98f, 0f, 0.16f), ride, Quaternion.Euler(-14f, 0f, 12f), 0.54f);
            kit.ride = ride + new Vector3(-0.13f, 0.0f, -0.10f);

            if (plain) BuildStool(root, look);
            else BuildSeat(root, look, keepMesh);
            kit.seat = Seat;
            return kit;
        }

        // A thin bronze plate with a bell in the middle, seen from both sides.
        static Vector2[] CymbalProfile() => new[]
        {
            new Vector2(0.01f, 0.048f), new Vector2(0.075f, 0.036f), new Vector2(0.105f, 0.008f), new Vector2(0.30f, -0.004f), new Vector2(0.5f, -0.030f),
            new Vector2(0.5f, -0.030f), new Vector2(0.5f, -0.022f),
            new Vector2(0.5f, -0.022f), new Vector2(0.30f, 0.006f), new Vector2(0.115f, 0.018f), new Vector2(0.08f, 0.046f), new Vector2(0.01f, 0.058f),
        };

        // Stands upright: the head you hit is on top.
        static Transform Drum(string name, Transform root, Materials look, Mesh skin, Material head, Vector3 middle, Quaternion turned,
                              float radius, float depth, int lugs)
        {
            Transform drum = new GameObject(name).transform;
            drum.SetParent(root, false);
            drum.localPosition = middle;
            drum.localRotation = turned;

            Vector3 up = Vector3.up * (depth * 0.5f);
            GearParts.Rod("Shell", drum, look.shell, -up, up, radius);
            for (int end = -1; end <= 1; end += 2)
            {
                GearParts.Rod("Hoop", drum, look.hoop, up * end - Vector3.up * 0.014f, up * end + Vector3.up * 0.014f, radius + 0.012f);
                Transform side = GearParts.FromMesh(skin, drum, end > 0 ? head : look.head, up * end + Vector3.up * (end * 0.0155f));
                side.localRotation = end > 0 ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f);
                side.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
            }
            for (int i = 0; i < lugs; i++)
            {
                Vector3 outward = Quaternion.Euler(0f, (i + 0.5f) * 360f / lugs, 0f) * Vector3.forward;
                GearParts.Rod("Tension rod", drum, look.metal, outward * (radius + 0.016f) - up, outward * (radius + 0.016f) + up * 1.12f, 0.0045f);
                GearParts.Shape(PrimitiveType.Sphere, "Lug", drum, look.metal, outward * (radius + 0.006f), new Vector3(0.034f, 0.055f, 0.034f));
            }
            return drum;
        }

        static DrumKitModel.Pedal BuildKick(Transform root, Materials look, Mesh skin, int i, bool plain)
        {
            float side = i == 0 ? -1f : 1f, x = side * KickX;
            Drum("Bass Drum", root, look, skin, look.kickHeads[i], new Vector3(x, KickRadius + 0.02f, KickZ), Quaternion.Euler(90f, 0f, 0f), KickRadius, KickDepth, 10);

            // Two legs stop it from walking away.
            for (int leg = -1; leg <= 1; leg += 2)
                GearParts.Rod("Spur", root, look.metal, new Vector3(x + leg * 0.27f, 0.22f, KickZ + 0.10f), new Vector3(x + leg * 0.31f, 0.01f, KickZ + 0.19f), 0.009f);

            // Candles, stuck on with their own wax.
            float top = KickRadius * 2f + 0.02f;
            if (!plain)
            {
                Candle(root, look, new Vector3(x + side * 0.02f, top, KickZ + 0.13f), 0.13f, 0.026f);
                Candle(root, look, new Vector3(x + side * 0.10f, top - 0.018f, KickZ + 0.06f), 0.08f, 0.030f);
                Candle(root, look, new Vector3(x - side * 0.05f, top - 0.006f, KickZ + 0.15f), 0.055f, 0.024f);
            }

            // The pedal: a board under the foot and a beater that hits the back of the drum.
            var heel = new Vector3(x, 0.025f, -0.02f);
            Transform board = GearParts.Shape(PrimitiveType.Cube, "Pedal", root, look.metal, heel + new Vector3(0f, 0.03f, 0.11f), new Vector3(0.10f, 0.012f, 0.27f));
            board.localRotation = Quaternion.Euler(-11f, 0f, 0f);
            GearParts.Shape(PrimitiveType.Cube, "Pedal base", root, look.dark, heel + new Vector3(0f, -0.015f, 0.12f), new Vector3(0.12f, 0.014f, 0.30f));
            for (int post = -1; post <= 1; post += 2)
                GearParts.Rod("Pedal post", root, look.metal, new Vector3(x + post * 0.065f, 0f, 0.20f), new Vector3(x + post * 0.065f, 0.14f, 0.20f), 0.009f);
            GearParts.Rod("Axle", root, look.metal, new Vector3(x - 0.065f, 0.14f, 0.20f), new Vector3(x + 0.065f, 0.14f, 0.20f), 0.007f);

            Transform beater = new GameObject("Beater").transform;
            beater.SetParent(root, false);
            beater.localPosition = new Vector3(x, 0.14f, 0.20f);
            GearParts.Rod("Beater rod", beater, look.metal, Vector3.zero, Vector3.up * 0.19f, 0.005f);
            GearParts.Shape(PrimitiveType.Sphere, "Beater head", beater, look.bone, Vector3.up * 0.20f, new Vector3(0.05f, 0.06f, 0.05f));

            var pedal = new DrumKitModel.Pedal { foot = heel + new Vector3(0f, 0.13f, 0.03f), beater = beater };
            beater.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            return pedal;
        }

        static void Candle(Transform root, Materials look, Vector3 foot, float height, float radius)
        {
            GearParts.Rod("Candle", root, look.wax, foot - Vector3.up * 0.03f, foot + Vector3.up * height, radius);
            GearParts.Shape(PrimitiveType.Sphere, "Wax puddle", root, look.wax, foot - Vector3.up * 0.004f, new Vector3(radius * 4.2f, 0.022f, radius * 3.6f));
            for (int i = 0; i < 5; i++)
            {
                float drip = height * (0.35f + 0.13f * (i * 2 % 5));
                Vector3 outward = Quaternion.Euler(0f, i * 72f + height * 900f, 0f) * Vector3.forward * radius;
                GearParts.Shape(PrimitiveType.Capsule, "Drip", root, look.wax, foot + outward + Vector3.up * (height - drip * 0.5f), new Vector3(0.012f, drip * 0.5f, 0.012f));
            }
            Vector3 wick = foot + Vector3.up * height;
            GearParts.Rod("Wick", root, look.dark, wick, wick + Vector3.up * 0.014f, 0.002f);
            GearParts.Shape(PrimitiveType.Sphere, "Flame", root, look.flame, wick + Vector3.up * 0.030f, new Vector3(0.016f, 0.042f, 0.016f));
        }

        // A thigh bone: a shaft with two knobs at each end.
        static void Bone(Transform root, Materials look, Vector3 from, Vector3 to)
        {
            GearParts.Rod("Bone", root, look.bone, from, to, 0.017f);
            foreach (Vector3 end in new[] { from, to })
                for (int side = -1; side <= 1; side += 2)
                    GearParts.Shape(PrimitiveType.Sphere, "Bone end", root, look.bone, end + Vector3.right * (side * 0.018f), Vector3.one * 0.052f);
        }

        // Three legs and a pole.
        static void Stand(Transform root, Materials look, Vector3 floor, Vector3 top, float spread)
        {
            GearParts.Rod("Pole", root, look.metal, floor + Vector3.up * 0.08f, top, 0.010f);
            GearParts.Rod("Pole sleeve", root, look.metal, floor + Vector3.up * 0.10f, Vector3.Lerp(floor, top, 0.55f), 0.014f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 foot = floor + Quaternion.Euler(0f, 60f + i * 120f, 0f) * Vector3.forward * spread;
                GearParts.Rod("Leg", root, look.metal, foot + Vector3.up * 0.012f, floor + Vector3.up * 0.26f, 0.008f);
                GearParts.Shape(PrimitiveType.Sphere, "Rubber foot", root, look.dark, foot + Vector3.up * 0.014f, Vector3.one * 0.03f);
            }
        }

        static void CymbalOnBoom(Transform root, Materials look, Mesh mesh, Vector3 floor, Vector3 middle, Quaternion turned, float size)
        {
            var elbow = new Vector3(floor.x, middle.y - 0.16f, floor.z);
            Stand(root, look, floor, elbow, 0.19f);
            GearParts.Shape(PrimitiveType.Sphere, "Boom joint", root, look.dark, elbow, Vector3.one * 0.045f);
            GearParts.Rod("Boom", root, look.metal, elbow, middle - turned * Vector3.up * 0.03f, 0.008f);
            Cymbal(root, look, mesh, middle, turned, size);
        }

        static void Cymbal(Transform root, Materials look, Mesh mesh, Vector3 middle, Quaternion turned, float size)
        {
            Transform cymbal = GearParts.FromMesh(mesh, root, look.cymbal, middle);
            cymbal.localRotation = turned;
            cymbal.localScale = Vector3.one * size;
            Vector3 up = turned * Vector3.up;
            GearParts.Rod("Felt", root, look.dark, middle + up * (0.045f * size), middle + up * (0.045f * size + 0.022f), 0.015f);
            GearParts.Rod("Wing nut", root, look.metal, middle - up * 0.03f, middle + up * (0.045f * size + 0.04f), 0.005f);
        }

        static void BuildStool(Transform root, Materials look)
        {
            var floor = new Vector3(Seat.x, 0f, Seat.z);
            Stand(root, look, floor, floor + Vector3.up * 0.39f, 0.2f);
            GearParts.Rod("Seat", root, look.dark, floor + Vector3.up * 0.385f, floor + Vector3.up * 0.455f, 0.17f);
        }

        // An empty dipping blood bucket from Animal Kingdom, upside up, with a cushion taped to the lid.
        static void BuildSeat(Transform root, Materials look, Func<Mesh, Mesh> keepMesh)
        {
            Vector3 floor = new Vector3(Seat.x, 0f, Seat.z);
            Mesh side = keepMesh(GearMeshes.Lathe("Blood Bucket", new[] { new Vector2(0.135f, 0f), new Vector2(0.158f, 0.37f) }, false));
            GearParts.FromMesh(side, root, look.bucket, floor);
            foreach (float y in new[] { 0.315f, 0.345f })
                GearParts.Rod("Bucket rib", root, look.lid, floor + Vector3.up * y, floor + Vector3.up * (y + 0.008f), 0.164f);
            GearParts.Rod("Bucket lid", root, look.lid, floor + Vector3.up * 0.365f, floor + Vector3.up * 0.39f, 0.170f);
            GearParts.Shape(PrimitiveType.Sphere, "Cushion", root, look.dark, floor + Vector3.up * 0.415f, new Vector3(0.36f, 0.10f, 0.34f));
        }
    }
}
