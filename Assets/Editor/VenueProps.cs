using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // Everything in The Lion's Den that isn't the stage: the bar, the merch table, the desks,
    // the doors, the posters, and what people left on the floor.
    public static class VenueProps
    {
        const float Side = VenueSetup.Side, Front = VenueSetup.Front;
        const float DeskTop = 0.95f;
        public const float DeskZ = 5.6f, BarZ = 3.5f;
        const float Even = 0f; // no wobble in table tops, or the notes on them sink in

        public const float BackstageDoorZ = -4.9f;
        public static readonly Vector3 LightDesk = new Vector3(-0.85f, DeskTop + 0.12f, DeskZ);
        public static readonly Vector3 SoundDesk = new Vector3(0.75f, DeskTop + 0.12f, DeskZ);
        public static readonly Vector3 Lantern = new Vector3(-1.62f, DeskTop, DeskZ);
        public static readonly Vector3 Sandwich = new Vector3(1.68f, DeskTop + 0.05f, DeskZ);
        public static readonly Vector3 BackstageTrash = new Vector3(-Side + 0.36f, 0f, BackstageDoorZ + 0.85f);
        public static readonly Vector3 TipCup = new Vector3(4.86f, 1.2f, 3.55f);

        static Material dark, pale, black, steel, brass, cardboard;

        // Everything here is made of these. Call it before building anything by itself.
        public static void Prepare()
        {
            dark = Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
            pale = Surface("Pale Wood", "WoodPale", Color.white, 0.15f);
            black = Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
            steel = Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f);
            brass = Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f);
            cardboard = Surface("Cardboard", "Cardboard", Color.white, 0.08f);
        }

        public static void Build(Transform venue)
        {
            Prepare();
            Transform props = Group("Props", venue, Vector3.zero);
            BuildBar(Group("Bar", props, new Vector3(Side, 0f, BarZ), -90f));
            BuildDesks(Group("Sound and light", props, Vector3.zero));
            BuildMerch(Group("Merch table", props, new Vector3(-Side + 0.55f, 0f, 4f), 90f));
            BuildBackstageDoor(Group("Backstage door", props, new Vector3(-Side, 0f, BackstageDoorZ), 90f));
            BuildEntrance(Group("Entrance", props, new Vector3(3.6f, 0f, Front), 180f));
            BuildWalls(Group("On the walls", props, Vector3.zero));
            BuildFloor(Group("On the floor", props, Vector3.zero));
        }

        // Built facing +Z with the wall behind it, then turned to face the room.
        // sign is the neon behind the bar and permit the paper beside it. Another number for stock puts other bottles on the shelves.
        public static void BuildBar(Transform bar, string sign = "NeonLion", string permit = "Permit", int stock = 0)
        {
            Put("Counter", bar, Box(new Vector3(3.9f, 1.02f, 0.5f), 0.012f, 600, 0.9f), dark, new Vector3(0f, 0f, 1.35f), default, true);
            Put("Counter top", bar, Box(new Vector3(4.05f, 0.06f, 0.66f), Even, 601, 0.8f), pale, new Vector3(0f, 1.02f, 1.36f));
            Bar("Foot rail", bar, brass, new Vector3(-1.95f, 0.2f, 1.72f), new Vector3(1.95f, 0.2f, 1.72f), 0.02f);

            Color[] glass = { new Color(0.16f, 0.30f, 0.13f), new Color(0.38f, 0.19f, 0.06f), new Color(0.35f, 0.05f, 0.07f), new Color(0.55f, 0.55f, 0.48f) };
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float y = 1.25f + shelf * 0.44f;
                Put("Shelf", bar, Box(new Vector3(3.3f, 0.035f, 0.24f), 0.008f, 603 + shelf, 0.8f), dark, new Vector3(0f, y, 0.14f), new Vector3(0f, 0f, shelf == 1 ? 0.8f : 0f));
                for (int i = 0; i < 17; i++)
                {
                    int n = shelf * 20 + i + stock;
                    if (Random(70, n) < 0.14f) continue; // drunk
                    float tall = 0.24f + 0.10f * Random(71, n), wide = 0.034f + 0.014f * Random(72, n);
                    int color = Mathf.FloorToInt(Random(73, n) * 3.99f);
                    Put("Bottle", bar, Turned(new[] { new Vector2(wide, 0f), new Vector2(wide, tall * 0.6f), new Vector2(0.013f, tall * 0.78f), new Vector2(0.013f, tall), new Vector2(0f, tall) }, 9, 0.02f, n), Plain("Bottle " + color, glass[color], 0.85f),
                        new Vector3(-1.52f + i * 0.19f, y + 0.035f, 0.13f + 0.05f * Random(74, n)));
                }
            }

            // Taps, with a horn, a skull and a cross that isn't a cross.
            Bar("Tap pipe", bar, brass, new Vector3(0.45f, 1.08f, 1.34f), new Vector3(0.45f, 1.42f, 1.34f), 0.03f);
            Bar("Tap pipe", bar, brass, new Vector3(0.18f, 1.42f, 1.34f), new Vector3(0.72f, 1.42f, 1.34f), 0.03f);
            for (int i = 0; i < 3; i++)
            {
                var tap = new Vector3(0.22f + i * 0.23f, 1.42f, 1.30f);
                Bar("Spout", bar, brass, tap, tap + new Vector3(0f, -0.09f, -0.07f), 0.011f);
                Put("Handle", bar, Turned(new[] { new Vector2(0.010f, 0f), new Vector2(0.022f, 0.12f), new Vector2(0.012f, 0.19f), new Vector2(0f, 0.2f) }, 8, 0.06f, 610 + i), i == 0 ? black : i == 1 ? Surface("Bone", "Enamel", new Color(0.86f, 0.78f, 0.6f), 0.25f) : dark, tap + Vector3.up * 0.02f);
            }
            for (int i = 0; i < 4; i++)
                Put("Glass", bar, Turned(new[] { new Vector2(0.028f, 0f), new Vector2(0.038f, 0.13f), new Vector2(0.034f, 0.13f), new Vector2(0.03f, 0.1f), new Vector2(0f, 0.1f) }, 12, 0.02f, 620 + i), Plain(i == 2 ? "Stout" : "Beer", i == 2 ? new Color(0.10f, 0.05f, 0.03f) : new Color(0.72f, 0.42f, 0.10f), 0.85f), new Vector3(-1.4f + i * 0.31f, 1.08f, 1.42f + 0.1f * Random(75, i)));

            // The tip jar is a dipping cup. Same red, same crown.
            Transform tips = Group("Tip cup", bar, new Vector3(0.05f, 1.08f, 1.54f));
            Put("Cup", tips, Turned(new[] { new Vector2(0f, 0.002f), new Vector2(0.05f, 0f), new Vector2(0.066f, 0.13f), new Vector2(0.06f, 0.13f), new Vector2(0.055f, 0.1f), new Vector2(0f, 0.1f) }, 16, 0.02f, 625), Plain("Dipping Blood", new Color(0.42f, 0.03f, 0.03f), 0.75f), Vector3.zero);
            Put("Badge", tips, Sheet(0.07f, 0.098f, 0f, Whole), Picture("AnimalKingdom"), new Vector3(0f, 0.065f, 0.064f), new Vector3(4f, 180f, 0f));

            for (int i = 0; i < 4; i++)
            {
                Transform stool = Group("Bar stool", bar, new Vector3(-1.5f + i * 0.98f, 0f, 2.05f + 0.12f * Random(76, i)), 90f * Random(77, i));
                Put("Seat", stool, Turned(new[] { new Vector2(0f, 0.7f), new Vector2(0.16f, 0.7f), new Vector2(0.17f, 0.75f), new Vector2(0.14f, 0.775f), new Vector2(0f, 0.77f) }, 16, 0.02f, 630 + i), Surface("Red Vinyl", "Cloth", new Color(0.42f, 0.07f, 0.07f), 0.55f), Vector3.zero, default, true);
                for (int leg = 0; leg < 4; leg++)
                {
                    Vector3 out_ = Quaternion.Euler(0f, 45f + leg * 90f, 0f) * Vector3.forward;
                    Bar("Leg", stool, steel, out_ * 0.21f, out_ * 0.12f + Vector3.up * 0.71f, 0.012f);
                }
            }

            Hang("Board_Drinks", bar, 1.0f, 0.63f, new Vector3(-1.15f, 2.95f, 0.05f), 180f, 1.5f, 0f);
            Hang(permit, bar, 0.3f, 0.4f, new Vector3(1.86f, 1.75f, 0.03f), 180f, -3f);

            // The lion is asleep. That's why anybody comes out again. The bull in the big hall is not.
            Transform neon = Put("Neon sign", bar, Sheet(2.3f, 1.15f, 0f, Whole), Lit(sign, Color.white * 1.2f), new Vector3(0.75f, 3.25f, 0.08f), new Vector3(0f, 180f, 0f));
            NoShadow(neon);
            Flicker(Lamp("Neon light", bar, new Vector3(0.75f, 3.1f, 0.8f), new Color(1f, 0.36f, 0.12f), 3f, 8f), neon, 0.06f, 9f, 0.2f);
        }

        // Whoever works here stands at the back and looks over the pit at the stage.
        public static void BuildDesks(Transform booth)
        {
            Put("Table", booth, Box(new Vector3(3.9f, 0.05f, 0.85f), Even, 640, 0.9f), dark, new Vector3(0f, DeskTop - 0.05f, DeskZ), default, true);
            Put("Front panel", booth, Box(new Vector3(3.8f, DeskTop - 0.06f, 0.05f), 0.01f, 641, 0.9f), dark, new Vector3(0f, 0f, DeskZ - 0.36f), default, true);
            for (int side = -1; side <= 1; side += 2)
                Put("Side panel", booth, Box(new Vector3(0.05f, DeskTop - 0.06f, 0.74f), 0.01f, 643 + side, 0.9f), dark, new Vector3(side * 1.88f, 0f, DeskZ), default, true);

            Desk(booth, "MixingDesk", SoundDesk, 1.35f, 645);
            Desk(booth, "LightDesk", LightDesk, 0.95f, 646);

            // Uri's lantern has been lit for as long as anybody can remember.
            Transform lantern = Group("Uri's lantern", booth, Lantern);
            Put("Base", lantern, Turned(new[] { new Vector2(0.075f, 0f), new Vector2(0.08f, 0.03f), new Vector2(0.05f, 0.05f), new Vector2(0f, 0.05f) }, 14, 0.02f, 650), brass, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * 0.058f;
                Bar("Rib", lantern, brass, out_ + Vector3.up * 0.04f, out_ + Vector3.up * 0.23f, 0.004f);
            }
            Put("Roof", lantern, Turned(new[] { new Vector2(0.075f, 0.22f), new Vector2(0.03f, 0.27f), new Vector2(0.012f, 0.29f), new Vector2(0f, 0.29f) }, 14, 0.02f, 651), brass, Vector3.zero);
            Transform flame = Put("Flame", lantern, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.020f, 0.03f), new Vector2(0.014f, 0.07f), new Vector2(0f, 0.13f) }, 9, 0.1f, 652), Glowing("Flame", null, new Color(1f, 0.66f, 0.2f)), new Vector3(0f, 0.055f, 0f));
            NoShadow(flame);
            Flicker(Lamp("Lantern light", lantern, new Vector3(0f, 0.2f, 0.12f), new Color(1f, 0.55f, 0.2f), 1.6f, 3.6f), flame, 0.35f, 5f);
            Lay("Note_Uri", booth, 0.21f, 0.14f, new Vector3(-1.5f, DeskTop + 0.004f, DeskZ + 0.27f), 188f);

            // Bring sandwiches. It's the only way to get a monitor mix.
            Transform plate = Group("Sandwich", booth, new Vector3(1.68f, DeskTop, DeskZ), 24f);
            Put("Plate", plate, Turned(new[] { new Vector2(0.07f, 0f), new Vector2(0.13f, 0.018f), new Vector2(0.12f, 0.02f), new Vector2(0f, 0.01f) }, 18, 0.01f, 655), Surface("White Enamel", "Enamel", new Color(0.86f, 0.84f, 0.76f), 0.45f), Vector3.zero);
            Material bread = Surface("Bread", "Cardboard", new Color(1f, 0.86f, 0.62f), 0.05f);
            Put("Bread", plate, Box(new Vector3(0.14f, 0.022f, 0.13f), 0.006f, 656, 0.4f), bread, new Vector3(0f, 0.014f, 0f));
            Put("Filling", plate, Cushion(new Vector3(0.16f, 0.022f, 0.15f), 3f, 0.12f, 657, 0.4f), Plain("Lettuce", new Color(0.25f, 0.45f, 0.12f), 0.3f), new Vector3(0f, 0.032f, 0f));
            Put("Filling", plate, Box(new Vector3(0.145f, 0.012f, 0.135f), 0.004f, 658, 0.4f), Plain("Ham", new Color(0.75f, 0.36f, 0.33f), 0.4f), new Vector3(0.004f, 0.05f, 0f));
            Put("Bread", plate, Box(new Vector3(0.14f, 0.024f, 0.13f), 0.007f, 659, 0.4f), bread, new Vector3(-0.004f, 0.062f, 0.003f), new Vector3(3f, 5f, 0f));
            Lay("Note_Sandwich", booth, 0.17f, 0.117f, new Vector3(1.62f, DeskTop + 0.004f, DeskZ + 0.28f), 174f);
        }

        // Tipped towards whoever stands behind it, at +Z.
        static void Desk(Transform booth, string picture, Vector3 middle, float width, int seed)
        {
            Transform desk = Group(picture, booth, new Vector3(middle.x, DeskTop + 0.045f, middle.z));
            desk.localRotation = Quaternion.Euler(9f, 0f, 0f);
            Put("Body", desk, Box(new Vector3(width, 0.09f, 0.6f), 0.004f, seed, 0.6f), black, Vector3.zero);
            Put("Face", desk, Sheet(width - 0.05f, 0.55f, 0f, Whole), Print(picture, 0.35f), new Vector3(0f, 0.095f, 0f), new Vector3(90f, 180f, 0f));
        }

        // Built facing +Z with the wall behind it.
        public static void BuildMerch(Transform merch)
        {
            Put("Cloth", merch, Box(new Vector3(2.2f, 0.78f, 0.7f), Even, 660, 0.8f), Surface("Merch Cloth", "Cloth", new Color(0.10f, 0.09f, 0.11f), 0.05f), Vector3.zero, default, true);
            Hang("Sign_Merch", merch, 1.1f, 0.45f, new Vector3(0f, 0.45f, 0.372f), 180f, -1f);
            for (int i = 0; i < 4; i++)
                Put("Shirt", merch, Sheet(0.72f, 0.72f, 0.02f, Whole), Stencil(i % 2 == 0 ? "Shirt_TBA" : "Shirt_Lion"), new Vector3(-0.95f + i * 0.64f, 2.0f + 0.05f * (i % 2), -0.5f), new Vector3(0f, 180f, (Random(80, i) - 0.5f) * 6f));
            Bar("Washing line", merch, black, new Vector3(-1.5f, 2.36f, -0.49f), new Vector3(1.5f, 2.38f, -0.49f), 0.005f);
            for (int i = 0; i < 9; i++)
                Put("Tape", merch, Box(new Vector3(0.11f, 0.018f, 0.07f), 0.001f, 662 + i, 0.4f), i % 3 == 0 ? black : Plain("Tape Case " + i % 3, i % 3 == 1 ? new Color(0.5f, 0.1f, 0.1f) : new Color(0.75f, 0.72f, 0.64f), 0.6f), new Vector3(-0.78f + (i % 3) * 0.14f, 0.785f + i / 3 * 0.019f, 0.12f), new Vector3(0f, (Random(81, i) - 0.5f) * 24f, 0f));
            Put("Folded shirts", merch, Cushion(new Vector3(0.36f, 0.16f, 0.32f), 4f, 0.05f, 672, 0.4f), Surface("Black Shirt", "Cloth", new Color(0.13f, 0.12f, 0.14f), 0.08f), new Vector3(0.72f, 0.78f, 0.05f));

            // The cash box is a skull. You put it in the mouth.
            Transform skull = Group("Cash skull", merch, new Vector3(0.1f, 0.78f, 0.1f), 8f);
            skull.localScale = Vector3.one * 1.5f;
            Material bone = Surface("Bone", "Enamel", new Color(0.86f, 0.78f, 0.6f), 0.25f);
            Put("Cranium", skull, Cushion(new Vector3(0.15f, 0.15f, 0.19f), 1.1f, 0.03f, 21, 0.4f), bone, new Vector3(0f, 0.05f, 0f));
            Put("Jaw", skull, Box(new Vector3(0.09f, 0.03f, 0.08f), 0.005f, 212, 0.4f), bone, new Vector3(0f, 0f, 0.055f));
            Put("Teeth", skull, Box(new Vector3(0.09f, 0.03f, 0.08f), 0.005f, 213, 0.4f), bone, new Vector3(0f, 0.048f, 0.05f));
            foreach (float side in new[] { -0.034f, 0.034f })
                Put("Eye socket", skull, Cushion(new Vector3(0.045f, 0.045f, 0.03f), 1f, 0f, 1, 1f), black, new Vector3(side, 0.095f, 0.082f));
            Put("Money", skull, Box(new Vector3(0.05f, 0.003f, 0.11f), 0.002f, 214, 0.4f), Plain("Money", new Color(0.42f, 0.55f, 0.38f), 0.1f), new Vector3(0.005f, 0.036f, 0.09f), new Vector3(12f, 10f, 0f));
        }

        // Where it ends, one day: a door, and beside it a trash can.
        public static void BuildBackstageDoor(Transform door)
        {
            Door(door, 680);
            Put("Star", door, Sheet(0.5f, 0.5f, 0f, Whole), Stencil("BandStar"), new Vector3(0f, 1.55f, 0.045f), new Vector3(0f, 180f, 6f));
            NoShadow(Put("Exit sign", door, Sheet(0.5f, 0.214f, 0f, Whole), Lit("Sign_ExitLight", Color.white), new Vector3(0f, 2.4f, 0.06f), new Vector3(0f, 180f, 0f)));
            Lamp("Exit light", door, new Vector3(0f, 2.15f, 0.7f), new Color(0.35f, 1f, 0.45f), 1.8f, 5f);
            Hang("Sign_Exit", door, 0.55f, 0.19f, new Vector3(0f, 1.12f, 0.045f), 180f, -1f);
            Hang("Plate_FS", door, 0.24f, 0.083f, new Vector3(-1.02f, 1.62f, 0.012f), 180f, 0f, 0f);

            Transform trash = Group("Trash can", door, new Vector3(-0.85f, 0f, 0.36f));
            Put("Can", trash, Turned(new[] { new Vector2(0f, 0.01f), new Vector2(0.17f, 0f), new Vector2(0.22f, 0.58f), new Vector2(0.235f, 0.58f), new Vector2(0.235f, 0.61f), new Vector2(0.205f, 0.61f), new Vector2(0.165f, 0.04f), new Vector2(0f, 0.04f) }, 20, 0.02f, 684), Plain("Trash Can", new Color(0.32f, 0.34f, 0.35f), 0.5f, 0.6f), Vector3.zero, default, true);
        }

        public static void BuildEntrance(Transform door)
        {
            Door(door, 690);
            // A chalkboard on the way in.
            Transform board = Group("Tonight", door, new Vector3(-1.05f, 0f, 0.45f), 14f);
            Transform leaning = Group("Leaning", board, Vector3.zero);
            leaning.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Put("Frame", leaning, Box(new Vector3(0.72f, 0.98f, 0.03f), 0.006f, 694, 0.6f), pale, Vector3.zero, default, true);
            Hang("Board_Tonight", leaning, 0.64f, 0.87f, new Vector3(0f, 0.49f, 0.022f), 180f, 0f, 0f);
            Hang("Sign_Rules", door, 0.62f, 0.775f, new Vector3(1.15f, 1.65f, 0.02f), 180f, 2f);
        }

        static void Door(Transform door, int seed)
        {
            Put("Door", door, Sheet(0.96f, 2.08f, 0f, Whole), Surface("Venue Door", "Door", new Color(0.62f, 0.5f, 0.5f), 0.35f), new Vector3(0f, 1.04f, 0.035f), new Vector3(0f, 180f, 0f));
            Put("Door core", door, Box(new Vector3(0.96f, 2.08f, 0.03f), 0f, seed, 0.6f), dark, new Vector3(0f, 0f, 0.015f), default, true);
            for (int side = -1; side <= 1; side += 2)
                Put("Frame", door, Box(new Vector3(0.1f, 2.16f, 0.07f), 0.006f, seed + 2 + side, 0.6f), dark, new Vector3(side * 0.53f, 0f, 0.03f));
            Put("Frame", door, Box(new Vector3(1.17f, 0.1f, 0.07f), 0.006f, seed + 3, 0.6f), dark, new Vector3(0f, 2.09f, 0.03f));
            Put("Knob", door, Turned(new[] { new Vector2(0.012f, 0f), new Vector2(0.012f, 0.03f), new Vector2(0.03f, 0.045f), new Vector2(0.026f, 0.07f), new Vector2(0f, 0.075f) }, 12, 0f, 1), brass, new Vector3(-0.38f, 1f, 0.035f), new Vector3(90f, 0f, 0f));
        }

        static void BuildWalls(Transform walls)
        {
            // The whole scene, pasted over itself.
            string[] left = { "IronProphet", "VelvetVenom", "FourfoldFury", "Skyforge" };
            for (int i = 0; i < left.Length; i++) Poster(walls, left[i], new Vector3(Side - 0.015f, 1.62f + 0.12f * Random(90, i), 0.95f - i * 0.86f), 90f, i);
            string[] right = { "SlowEnd", "Bonglords", "IronProphet", "FourfoldFury", "Skyforge" };
            for (int i = 0; i < right.Length; i++) Poster(walls, right[i], new Vector3(-Side + 0.015f, 1.6f + 0.14f * Random(91, i), 2.1f - i * 0.95f), -90f, i + 10);
            string[] back = { "Bonglords", "SlowEnd", "VelvetVenom" };
            for (int i = 0; i < back.Length; i++) Poster(walls, back[i], new Vector3(-4.7f + i * 0.92f, 1.65f + 0.1f * Random(92, i), Front - 0.015f), 0f, i + 20);
            OldPoster(walls, "Poster_ScytheLord", new Vector3(-Side + 0.02f, 1.95f, 6.6f), -90f, -2f);
            OldPoster(walls, "Poster_NightsMaw", new Vector3(-1.1f, 1.7f, Front - 0.015f), 0f, 3f);
            OldPoster(walls, "Poster_Gorelord", new Vector3(0.2f, 1.62f, Front - 0.015f), 0f, -4f);
            // Small, straight, and not under anything.
            Put("Mantra flyer", walls, Sheet(0.3f, 0.39f, 0.01f, Whole), Picture("Flyer_Mantra"), new Vector3(-Side + 0.02f, 1.6f, -3.0f), new Vector3(0f, -90f, 0f));
        }

        public static void Poster(Transform walls, string picture, Vector3 position, float turn, int seed) =>
            Hang("Poster_" + picture, walls, 0.78f, 1.10f, position, turn, (Random(93, seed) - 0.5f) * 9f, 0.05f);

        static void OldPoster(Transform walls, string picture, Vector3 position, float turn, float tilt) =>
            Put(picture, walls, Sheet(0.78f, 1.10f, 0.05f, Whole), Picture(picture), position, new Vector3(0f, turn, tilt));

        static void BuildFloor(Transform floor)
        {
            // Cups end up everywhere except in the ring.
            Material cup = Plain("Plastic Cup", new Color(0.70f, 0.10f, 0.09f), 0.5f), can = Plain("Can 1", new Color(0.75f, 0.72f, 0.66f), 0.65f, 0.5f);
            for (int i = 0; i < 22; i++)
            {
                float angle = i * 2.4f, far = 2.7f + 2.2f * Random(95, i);
                var place = new Vector3(Mathf.Clamp(Mathf.Cos(angle) * far * 1.2f, -5.2f, 4f), 0f, Mathf.Clamp(2.4f + Mathf.Sin(angle) * far, 0.1f, 7.2f));
                bool lying = Random(96, i) > 0.35f;
                Put(i % 3 == 0 ? "Can" : "Cup", floor, Turned(new[] { new Vector2(0f, 0.004f), new Vector2(0.03f, 0f), new Vector2(0.042f, 0.11f), new Vector2(0.038f, 0.11f), new Vector2(0.03f, 0.02f), new Vector2(0f, 0.02f) }, 12, 0.05f, 700 + i), i % 3 == 0 ? can : cup,
                    place + Vector3.up * (lying ? 0.038f : 0f), new Vector3(lying ? 90f : 0f, angle * 57f, 0f));
            }

            // Flight cases waiting in the right aisle, and one lost shoe.
            Transform cases = Group("Flight cases", floor, new Vector3(-5.75f, 0f, -2.75f), 4f);
            Case(cases, Vector3.zero, new Vector3(0.95f, 0.62f, 0.6f), 720);
            Case(cases, new Vector3(0.03f, 0.63f, 0f), new Vector3(0.7f, 0.36f, 0.5f), 721);
            Transform shoe = Group("Lost shoe", floor, new Vector3(0.5f, 0f, 2.6f), 130f);
            Put("Shoe", shoe, Cushion(new Vector3(0.10f, 0.10f, 0.28f), 1.8f, 0.04f, 722, 0.3f), Surface("Sock", "Cloth", new Color(0.75f, 0.72f, 0.64f), 0.05f), new Vector3(0f, 0.015f, 0f));
            Put("Sole", shoe, Box(new Vector3(0.105f, 0.022f, 0.285f), 0.004f, 723, 0.4f), black, Vector3.zero);
        }

        static void Case(Transform parent, Vector3 position, Vector3 size, int seed)
        {
            Transform box = Group("Case", parent, position, (Random(seed, 1) - 0.5f) * 12f);
            Put("Box", box, Box(size, 0.004f, seed, 0.7f), Surface("Flight Case", "Cloth", new Color(0.11f, 0.11f, 0.13f), 0.4f), Vector3.zero, default, true);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var corner = new Vector3(x * size.x / 2f, 0f, z * size.z / 2f);
                Bar("Edge", box, steel, corner, corner + Vector3.up * size.y, 0.012f);
                foreach (float y in new[] { 0.02f, size.y - 0.02f }) Put("Corner", box, Cushion(Vector3.one * 0.06f, 1.3f, 0f, 1, 1f), steel, corner + Vector3.up * (y - 0.03f));
            }
        }
    }
}
