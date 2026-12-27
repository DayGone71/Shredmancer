using Shredmancer.Gear;
using UnityEngine;
using static Shredmancer.EditorTools.MusicStoreKit;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // What Jubilation sells. Every item stands on its parent's origin and faces +Z, so it fits on any shelf from
    // ShelfFactory. No drum gear: this is a house of strings and pipes.
    public static class StoreGoods
    {
        // In the order of the picture Boxes.png.
        public enum Boxed { Cable, Tuner, EBow, Capo, Mic, Strap, Strings, Slide }

        static readonly Color[] boxColours =
        {
            new Color(0.70f, 0.15f, 0.13f), new Color(0.84f, 0.67f, 0.22f), new Color(0.15f, 0.25f, 0.45f), new Color(0.26f, 0.38f, 0.23f),
            new Color(0.15f, 0.13f, 0.15f), new Color(0.80f, 0.76f, 0.66f), new Color(0.45f, 0.23f, 0.12f), new Color(0.35f, 0.16f, 0.37f),
        };

        static readonly Color[] pedalColours =
        {
            new Color(0.62f, 0.15f, 0.12f), new Color(0.78f, 0.52f, 0.14f), new Color(0.15f, 0.28f, 0.44f), new Color(0.50f, 0.31f, 0.18f),
            new Color(0.62f, 0.60f, 0.52f), new Color(0.13f, 0.12f, 0.15f), new Color(0.24f, 0.44f, 0.31f), new Color(0.55f, 0.12f, 0.33f),
        };

        static Material Black => Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
        static Material Steel => Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f);
        static Material Brass => Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f);

        static Rect Eighth(int i) => new Rect(i / 8f, 0f, 1f / 8f, 1f);

        // A stack of the same box, the front one a bit crooked.
        public static void Box(Transform at, Boxed what, int seed, int behind = 2)
        {
            int kind = (int)what;
            Material card = Plain("Box " + what, boxColours[kind], 0.2f);
            for (int i = 0; i <= behind; i++)
            {
                Transform box = Group("Box", at, new Vector3(0f, 0f, 0.05f - i * 0.052f), i == 0 ? (Random(seed, 3) - 0.5f) * 9f : 0f);
                Put("Card", box, PracticeRoomMeshes.Box(new Vector3(0.11f, 0.147f, 0.048f), 0f, seed, 0.4f), card, Vector3.zero);
                if (i == 0) Put("Front", box, Sheet(0.108f, 0.145f, 0f, Eighth(kind)), StorePrint("Boxes", 0.3f), new Vector3(0f, 0.0735f, 0.0252f), new Vector3(0f, 180f, 0f));
            }
        }

        // Tilted towards you, so you can read what it does to the neighbours.
        public static void Pedal(Transform at, int kind)
        {
            kind = (kind % 8 + 8) % 8;
            Transform pedal = Group("Pedal", at, new Vector3(0f, 0.025f, 0f));
            pedal.localRotation = Quaternion.Euler(24f, 0f, 0f);
            Put("Case", pedal, PracticeRoomMeshes.Box(new Vector3(0.082f, 0.045f, 0.13f), 0f, 1, 0.4f), Plain("Pedal " + kind, pedalColours[kind], 0.55f), Vector3.zero);
            Put("Top", pedal, Sheet(0.08f, 0.128f, 0f, Eighth(kind)), StorePrint("PedalTops", 0.5f), new Vector3(0f, 0.0458f, 0f), new Vector3(90f, 180f, 0f));
            Put("Switch", pedal, Turned(new[] { new Vector2(0.009f, 0f), new Vector2(0.009f, 0.012f), new Vector2(0f, 0.012f) }, 10, 0f, 1), Steel, new Vector3(0f, 0.045f, 0.036f));
        }

        // Hanging from a hook or lying down: round and round.
        public static void CableCoil(Transform at, int seed, bool lying)
        {
            Color[] colours = { new Color(0.07f, 0.07f, 0.075f), new Color(0.55f, 0.10f, 0.08f), new Color(0.72f, 0.55f, 0.15f) };
            const int turns = 4, perTurn = 14;
            var points = new Vector3[turns * perTurn + 1];
            for (int i = 0; i < points.Length; i++)
            {
                float a = i * 2f * Mathf.PI / perTurn, r = 0.085f + 0.008f * Mathf.Sin(i * 1.9f + seed);
                float layer = (float)i / perTurn * 0.011f;
                points[i] = lying ? new Vector3(Mathf.Cos(a) * r, 0.008f + layer, Mathf.Sin(a) * r) : new Vector3(Mathf.Cos(a) * r, -r + Mathf.Sin(a) * r, layer);
            }
            Material cable = Plain("Cable " + seed % 3, colours[seed % 3], 0.4f);
            Put("Coil", at, Cable(points, 0.0055f), cable, Vector3.zero);
            Bar("Plug", at, Steel, points[points.Length - 1], points[points.Length - 1] + (lying ? new Vector3(0.02f, 0f, 0.055f) : new Vector3(0.012f, -0.055f, 0.01f)), 0.007f);
        }

        // Twelve picks in a bag. You'll lose eleven.
        public static void PickBag(Transform at, int seed)
        {
            Color[] colours = { new Color(0.90f, 0.42f, 0.06f), new Color(0.12f, 0.45f, 0.36f), new Color(0.55f, 0.08f, 0.10f), new Color(0.86f, 0.80f, 0.62f), new Color(0.24f, 0.16f, 0.42f) };
            Put("Bag", at, Cushion(new Vector3(0.095f, 0.022f, 0.12f), 3f, 0.1f, seed, 0.4f), Plain("Bag Plastic", new Color(0.62f, 0.66f, 0.66f), 0.85f), Vector3.zero, new Vector3(0f, (Random(seed, 1) - 0.5f) * 50f, 0f));
            for (int i = 0; i < 5; i++)
                Put("Pick", at, Turned(new[] { new Vector2(0.015f, 0f), new Vector2(0.015f, 0.002f), new Vector2(0f, 0.002f) }, 3, 0f, 1), Plain("Pick " + (seed + i) % 5, colours[(seed + i) % 5], 0.6f),
                    new Vector3((Random(seed, 5 + i) - 0.5f) * 0.05f, 0.0215f, (Random(seed, 15 + i) - 0.5f) * 0.07f), new Vector3(0f, Random(seed, 25 + i) * 360f, 0f));
        }

        // Whammy bars, like sweets.
        public static void WhammyJar(Transform at, int seed)
        {
            Put("Jar", at, Turned(new[] { new Vector2(0.062f, 0f), new Vector2(0.066f, 0.02f), new Vector2(0.066f, 0.11f), new Vector2(0.056f, 0.13f), new Vector2(0.058f, 0.14f), new Vector2(0.05f, 0.14f), new Vector2(0.05f, 0.06f), new Vector2(0f, 0.06f) }, 18, 0f, 1),
                Plain("Jar Glass", new Color(0.50f, 0.58f, 0.55f), 0.9f), Vector3.zero);
            for (int i = 0; i < 9; i++)
            {
                Quaternion around = Quaternion.Euler(0f, i * 137.5f + seed * 40f, 0f);
                Vector3 foot = around * new Vector3(0.02f, 0.07f, 0f), bend = around * new Vector3(0.042f, 0.17f + 0.02f * Random(seed, i), 0f), end = bend + around * new Vector3(0.06f, 0.035f, 0.02f);
                Put("Bar", at, Cable(new[] { foot, bend, end }, 0.0032f), Steel, Vector3.zero);
                Put("Tip", at, Cushion(new Vector3(0.011f, 0.022f, 0.011f), 1.4f, 0f, 1, 1f), i % 3 == 0 ? Plain("Bone Tip", new Color(0.86f, 0.80f, 0.66f), 0.4f) : Black, end + Vector3.down * 0.008f);
            }
        }

        // The other half of Genesis 4:21, in a cup.
        public static void WhistleCup(Transform at, int seed)
        {
            Put("Cup", at, Turned(new[] { new Vector2(0.05f, 0f), new Vector2(0.056f, 0.1f), new Vector2(0.05f, 0.1f), new Vector2(0.046f, 0.03f), new Vector2(0f, 0.03f) }, 16, 0f, 1), Surface("Olive Shade", "Enamel", new Color(0.30f, 0.33f, 0.17f), 0.5f), Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, i * 60f + seed * 25f, 0f) * Vector3.forward;
                Vector3 foot = out_ * 0.025f + Vector3.up * 0.03f, top = out_ * 0.055f + Vector3.up * (0.27f + 0.03f * Random(seed, i));
                Bar("Whistle", at, i % 2 == 0 ? Brass : Steel, foot, top, 0.007f);
                Bar("Mouthpiece", at, Plain("Whistle " + i % 3, i % 3 == 0 ? new Color(0.12f, 0.40f, 0.24f) : i % 3 == 1 ? new Color(0.6f, 0.1f, 0.1f) : new Color(0.12f, 0.2f, 0.5f), 0.5f), top, top + (top - foot).normalized * 0.035f, 0.009f);
            }
        }

        // Clipped to the edge of nothing in particular.
        public static void Tuner(Transform at, int seed)
        {
            Transform tuner = Group("Tuner", at, Vector3.zero, (Random(seed, 1) - 0.5f) * 20f);
            Put("Body", tuner, PracticeRoomMeshes.Box(new Vector3(0.1f, 0.065f, 0.025f), 0f, seed, 0.4f), Black, Vector3.zero, new Vector3(-12f, 0f, 0f));
            NoShadow(Put("Screen", tuner, Sheet(0.082f, 0.034f, 0f, Whole), Glowing("Tuner Screen", null, new Color(0.20f, 0.62f, 0.26f)), new Vector3(0f, 0.04f, 0.0065f), new Vector3(-12f, 180f, 0f)));
        }

        public static void EBow(Transform at, int seed)
        {
            Put("E-bow", at, Cushion(new Vector3(0.05f, 0.032f, 0.13f), 1.8f, 0f, 1, 0.4f), Plain("Chrome Blue", new Color(0.35f, 0.45f, 0.58f), 0.85f, 0.6f), Vector3.zero, new Vector3(0f, 60f + Random(seed, 2) * 30f, 0f));
            NoShadow(Put("Light", at, Cushion(Vector3.one * 0.012f, 1f, 0f, 1, 1f), Glowing("E-bow Light", null, new Color(0.2f, 0.5f, 1.2f)), new Vector3(0f, 0.027f, 0f)));
        }

        public static void Capo(Transform at, int seed)
        {
            Transform capo = Group("Capo", at, Vector3.zero, Random(seed, 1) * 60f - 30f);
            Material colour = seed % 2 == 0 ? Black : Brass;
            Bar("Jaw", capo, colour, new Vector3(-0.045f, 0.010f, 0f), new Vector3(0.04f, 0.010f, 0f), 0.009f);
            Bar("Jaw", capo, colour, new Vector3(-0.045f, 0.012f, 0f), new Vector3(0.03f, 0.052f, 0f), 0.008f);
            Bar("Grip", capo, colour, new Vector3(-0.045f, 0.010f, 0f), new Vector3(-0.09f, 0.045f, 0f), 0.007f);
        }

        // Hangs from a rail along X: a hanger and a shirt, seen from the side.
        public static void HangingShirt(Transform at, int kind, float turn = 0f)
        {
            Color[] colours = { new Color(0.10f, 0.095f, 0.11f), new Color(0.25f, 0.28f, 0.16f), new Color(0.80f, 0.76f, 0.66f) };
            Transform shirt = Group("Shirt", at, Vector3.zero, turn);
            Put("Hook", shirt, Cable(new[] { new Vector3(0f, 0.012f, -0.02f), new Vector3(0f, 0.026f, 0f), new Vector3(0f, 0.005f, 0.022f), new Vector3(0f, -0.06f, 0f) }, 0.0035f), Steel, Vector3.zero);
            Material cloth = Surface("Shirt Cloth " + kind % 3, "Cloth", colours[kind % 3], 0.05f);
            Put("Body", shirt, Cushion(new Vector3(0.028f, 0.62f, 0.42f), 3.5f, 0.05f, 750 + kind, 0.5f), cloth, new Vector3(0f, -0.70f, 0f));
            foreach (float side in new[] { -1f, 1f })
                Put("Sleeve", shirt, Cushion(new Vector3(0.024f, 0.24f, 0.13f), 3f, 0.05f, 753 + kind, 0.5f), cloth, new Vector3(0f, -0.33f, side * 0.235f), new Vector3(side * -28f, 0f, 0f));
        }

        // Flat against a wall, so you can read it.
        public static void ShownShirt(Transform parent, string picture, Vector3 place, float turn) =>
            Put(picture, parent, Sheet(0.68f, 0.68f, 0.02f, Whole), StoreStencil(picture), place, new Vector3(0f, turn, 0f));

        // A guitar or bass on a stand on the floor, leaning back a little.
        public static void OnStand(Transform parent, GuitarPreset preset, Vector3 place, float turn)
        {
            Transform stand = Group(preset.name + " on a stand", parent, place, turn);
            const float cradle = 0.30f;
            foreach (float side in new[] { -1f, 1f })
            {
                Bar("Leg", stand, Black, new Vector3(side * 0.2f, 0.01f, 0.16f), new Vector3(0f, 0.5f, -0.10f), 0.011f);
                Bar("Arm", stand, Black, new Vector3(0f, cradle, -0.02f), new Vector3(side * 0.11f, cradle, 0.0f), 0.010f);
                Bar("Hook", stand, Black, new Vector3(side * 0.11f, cradle, 0.0f), new Vector3(side * 0.11f, cradle + 0.02f, 0.09f), 0.010f);
            }
            Bar("Leg", stand, Black, new Vector3(0f, 0.01f, -0.28f), new Vector3(0f, 0.5f, -0.10f), 0.011f);
            Bar("Neck", stand, Black, new Vector3(0f, 0.28f, -0.03f), new Vector3(0f, 0.86f, -0.13f), 0.011f);

            GuitarModel guitar = GearFactory.Guitar(preset);
            Transform hung = Still(guitar, stand);
            float lowest = 0f; // the end of the body, in the guitar's own space
            foreach (Vector2 point in preset.body) lowest = Mathf.Max(lowest, point.x);
            hung.localRotation = Quaternion.Euler(-9f, 0f, 0f) * Quaternion.Euler(0f, 0f, -90f); // neck up, leaning back
            hung.localPosition = new Vector3(0f, cradle + lowest * 0.80f, -0.012f);
            Object.DestroyImmediate(guitar);
            Block("Stand block", stand, new Vector3(0f, 0.6f, -0.05f), new Vector3(0.4f, 1.2f, 0.35f));
        }

        // For show only: it never moves, so it can be glued to the rest.
        public static Transform Still(Component gear, Transform parent)
        {
            foreach (Transform part in gear.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = true;
            gear.transform.SetParent(parent, false);
            return gear.transform;
        }

        public static void Amp(Transform parent, Vector3 place, float turn, bool onCrate)
        {
            Transform spot = Group("Amp", parent, place, turn);
            float up = onCrate ? 0.46f : 0f;
            if (onCrate) Put("Box", spot, PracticeRoomMeshes.Box(new Vector3(0.52f, 0.46f, 0.36f), 0.004f, 991, 0.7f), Surface("Pale Wood", "WoodPale", Color.white, 0.15f), Vector3.zero);
            AmpModel amp = GearFactory.StarterAmp();
            Still(amp, spot).localPosition = new Vector3(0f, up, 0f);
            Object.DestroyImmediate(amp);
            Block("Amp block", spot, new Vector3(0f, (up + 0.45f) / 2f, 0f), new Vector3(0.52f, up + 0.45f, 0.36f));
        }

        // A big cabinet with a head on it, for basses.
        public static void Stack(Transform parent, Vector3 place, float turn, int seed)
        {
            Transform stack = Group("Bass stack", parent, place, turn);
            Material tolex = Surface("Stack Tolex", "Cloth", new Color(0.13f, 0.12f, 0.13f), 0.35f);
            Put("Box", stack, PracticeRoomMeshes.Box(new Vector3(0.76f, 0.75f, 0.36f), 0f, seed, 0.6f), tolex, Vector3.zero);
            Put("Grille", stack, Sheet(0.68f, 0.67f, 0f, Whole), Print("Cab4x12", 0.05f), new Vector3(0f, 0.375f, 0.182f), new Vector3(0f, 180f, 0f));
            Put("Head", stack, PracticeRoomMeshes.Box(new Vector3(0.62f, 0.2f, 0.27f), 0f, seed + 1, 0.6f), tolex, new Vector3(0f, 0.75f, 0f));
            Put("Panel", stack, PracticeRoomMeshes.Box(new Vector3(0.54f, 0.07f, 0.01f), 0f, seed + 2, 0.5f), Brass, new Vector3(0f, 0.80f, 0.137f));
            for (int k = 0; k < 5; k++)
                Put("Knob", stack, Turned(new[] { new Vector2(0.016f, 0f), new Vector2(0.013f, 0.02f), new Vector2(0f, 0.02f) }, 9, 0f, 1), Black, new Vector3(-0.2f + k * 0.08f, 0.835f, 0.142f), new Vector3(90f, 0f, 0f));
            Block("Stack block", stack, new Vector3(0f, 0.475f, 0f), new Vector3(0.76f, 0.95f, 0.36f));
        }

        public static void Stool(Transform parent, Vector3 place, float turn)
        {
            Transform stool = Group("Stool", parent, place, turn);
            Put("Seat", stool, Turned(new[] { new Vector2(0f, 0.5f), new Vector2(0.17f, 0.5f), new Vector2(0.18f, 0.55f), new Vector2(0.15f, 0.575f), new Vector2(0f, 0.57f) }, 16, 0f, 4), Surface("Olive Vinyl", "Cloth", new Color(0.24f, 0.27f, 0.13f), 0.5f), Vector3.zero, default, true);
            for (int i = 0; i < 4; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                Bar("Leg", stool, Steel, out_ * 0.2f, out_ * 0.13f + Vector3.up * 0.51f, 0.013f);
            }
        }

        public static void MusicStand(Transform parent, Vector3 place, float turn)
        {
            Transform stand = Group("Music stand", parent, place, turn);
            for (int i = 0; i < 3; i++)
                Bar("Foot", stand, Black, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.01f, 0.24f), new Vector3(0f, 0.2f, 0f), 0.008f);
            Bar("Pole", stand, Black, new Vector3(0f, 0.15f, 0f), new Vector3(0f, 1.05f, 0f), 0.011f);
            Transform desk = Group("Desk", stand, new Vector3(0f, 1.0f, 0.02f));
            desk.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            Put("Plate", desk, PracticeRoomMeshes.Box(new Vector3(0.48f, 0.34f, 0.012f), 0f, 1, 0.5f), Black, Vector3.zero);
            Put("Lip", desk, PracticeRoomMeshes.Box(new Vector3(0.48f, 0.015f, 0.05f), 0f, 1, 0.5f), Black, new Vector3(0f, 0f, 0.025f));
            Put("Sheet music", desk, Sheet(0.24f, 0.3f, 0f, Whole), Picture("Tab_Elementary"), new Vector3(0.03f, 0.17f, 0.014f), new Vector3(0f, 180f, 2f));
        }
    }
}
