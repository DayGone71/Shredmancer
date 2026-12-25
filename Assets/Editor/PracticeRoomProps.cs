using Shredmancer.Gear;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;

namespace Shredmancer.EditorTools
{
    // Everything that stands, lies or hangs in the practice room.
    public static class PracticeRoomProps
    {
        // Floor positions other things are arranged around.
        public static readonly Vector3 Guitar = new Vector3(-2.7f, 0f, 1.85f);
        public static readonly Vector3 Amp = new Vector3(-1.95f, 0f, 2.25f);
        public static readonly Vector3 Vargoth = new Vector3(-0.55f, 0f, 1.2f);
        public static readonly Vector3 Challenger = new Vector3(1.45f, 0f, 1.2f);
        public const float DoorX = 1.9f;

        const float East = PracticeRoomSetup.East, North = PracticeRoomSetup.North;

        static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);
        static Material darkWood, paleWood, cardboard, black, steel, white;

        public static void Build(Transform room)
        {
            darkWood = Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
            paleWood = Surface("Pale Wood", "WoodPale", Color.white, 0.15f);
            cardboard = Surface("Cardboard", "Cardboard", Color.white, 0.08f);
            black = Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
            steel = Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f);
            white = Surface("White Enamel", "Enamel", new Color(0.86f, 0.84f, 0.76f), 0.45f);

            BuildGuitarCorner(Group("Guitar corner", room, Vector3.zero));
            BuildDuelCircle(Group("Vargoth's circle", room, Vargoth));
            BuildDuelCircle(Group("Challenger's circle", room, Challenger));
            BuildPizzaTable(Group("Pizza table", room, new Vector3(1.05f, 0f, 2.24f), 2f));
            BuildBed(Group("Bed", room, new Vector3(-2.62f, 0f, -1.52f)));
            BuildBedside(Group("Bedside", room, new Vector3(-1.82f, 0f, -2.32f)));
            BuildTelevision(Group("Television", room, new Vector3(2.76f, 0f, 2.16f), 209f));
            BuildKitchen(Group("Kitchen", room, new Vector3(East - 0.31f, 0f, -1.62f), -90f));
            BuildFridge(Group("Fridge", room, new Vector3(East - 0.36f, 0f, -0.5f), -88f));
            BuildDoor(Group("Door", room, new Vector3(DoorX, 0f, -North), 0f));
            BuildShelf(Group("Record shelf", room, new Vector3(-East + 0.2f, 0f, 0.35f), 90f));
            BuildLaundry(Group("Laundry corner", room, new Vector3(0.3f, 0f, -2.25f)));
            BuildRadiator(Group("Radiator", room, new Vector3(East - 0.1f, 0f, 0.75f), -90f));
            BuildPigeon(Group("Pigeon", room, new Vector3(0.42f, 0.915f, North + 0.03f), 160f));
            BuildMess(Group("Mess", room, Vector3.zero));
            BuildWalls(Group("On the walls", room, Vector3.zero));
        }

        static void BuildGuitarCorner(Transform corner)
        {
            // The amp stands on a beer crate, turned a little towards the stool.
            Transform amp = Group("Amp stand", corner, Amp, 172f);
            Crate(amp, "Beer crate", new Vector3(0f, 0f, 0f), new Vector3(0.5f, 0.34f, 0.34f), new Color(0.55f, 0.12f, 0.08f), 30);
            Transform combo = GearFactory.StarterAmp().transform;
            combo.SetParent(amp, false);
            combo.localPosition = new Vector3(0f, 0.342f, 0f);

            Transform stand = Group("Guitar stand", corner, Guitar, 145f);
            Put("Leg", stand, Cable(new[] { new Vector3(-0.2f, 0.01f, 0.14f), new Vector3(-0.05f, 0.2f, -0.02f), new Vector3(0f, 0.72f, -0.14f) }, 0.011f), black, Vector3.zero);
            Put("Leg", stand, Cable(new[] { new Vector3(0.2f, 0.01f, 0.14f), new Vector3(0.05f, 0.2f, -0.02f), new Vector3(0f, 0.72f, -0.14f) }, 0.011f), black, Vector3.zero);
            Put("Leg", stand, Cable(new[] { new Vector3(0f, 0.01f, -0.28f), new Vector3(0f, 0.36f, -0.1f), new Vector3(0f, 0.72f, -0.14f) }, 0.011f), black, Vector3.zero);
            foreach (float side in new[] { -0.09f, 0.09f })
                Put("Hook", stand, Cable(new[] { new Vector3(side * 0.6f, 0.2f, -0.03f), new Vector3(side, 0.19f, 0.09f), new Vector3(side, 0.24f, 0.11f) }, 0.011f), black, Vector3.zero);

            // The cheap starter guitar, leaning back against the stand.
            Transform guitar = GearFactory.Guitar(GuitarPresets.All[0]).transform;
            guitar.SetParent(stand, false);
            guitar.localPosition = new Vector3(0f, 0.46f, 0f);
            guitar.localRotation = Quaternion.Euler(-12f, 0f, 0f) * Quaternion.Euler(0f, 0f, -90f); // neck up

            Transform stool = Group("Stool", corner, new Vector3(-2.05f, 0f, 0.95f), 20f);
            Put("Seat", stool, Turned(new[] { new Vector2(0f, 0.5f), new Vector2(0.17f, 0.5f), new Vector2(0.18f, 0.55f), new Vector2(0.15f, 0.575f), new Vector2(0f, 0.57f) }, 16, 0.02f, 4), Surface("Red Vinyl", "Cloth", new Color(0.42f, 0.07f, 0.07f), 0.55f), Vector3.zero, default, true);
            for (int i = 0; i < 4; i++)
            {
                Vector3 out_ = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
                Put("Leg", stool, Cable(new[] { out_ * 0.2f, out_ * 0.13f + Vector3.up * 0.51f }, 0.013f), steel, Vector3.zero);
            }

            // Music stand with the first riff ever written here.
            Transform music = Group("Music stand", corner, new Vector3(-1.75f, 0f, 1.45f), -20f);
            for (int i = 0; i < 3; i++)
                Put("Leg", music, Cable(new[] { Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.01f, 0.23f), new Vector3(0f, 0.24f, 0f) }, 0.008f), black, Vector3.zero);
            Put("Pole", music, Cable(new[] { new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0.95f, 0f) }, 0.01f), black, Vector3.zero);
            Transform desk = Group("Desk", music, new Vector3(0f, 0.9f, 0f));
            desk.localRotation = Quaternion.Euler(24f, 0f, -3f);
            Put("Plate", desk, Box(new Vector3(0.48f, 0.32f, 0.012f), 0.008f, 41, 0.5f), black, Vector3.zero);
            Put("Lip", desk, Box(new Vector3(0.48f, 0.02f, 0.05f), 0.004f, 42, 0.5f), black, new Vector3(0f, 0f, -0.02f));
            Put("Elementary", desk, Sheet(0.4f, 0.284f, 0.015f, Whole), Picture("Tab_Elementary"), new Vector3(0.01f, 0.17f, -0.018f), new Vector3(0f, 0f, 2f));

            // A cable that has never once been coiled.
            Put("Guitar cable", corner, Cable(Loops(new Vector3(-2.1f, 0.012f, 1.95f), new Vector3(-2.45f, 0.012f, 1.75f), 0.16f, 3), 0.007f), black, Vector3.zero);

            Put("Rug", corner, Box(new Vector3(1.4f, 0.012f, 0.95f), 0.02f, 44, 0.75f), Surface("Rug", "Flannel", new Color(0.62f, 0.55f, 0.85f), 0.05f), new Vector3(-2.25f, 0f, 1.2f), new Vector3(0f, 3f, 0f));
        }

        // Tape on the carpet with the four windmill keys, and a candle on each.
        static void BuildDuelCircle(Transform circle)
        {
            NoShadow(Put("Tape", circle, Sheet(1.9f, 1.9f, 0f, Whole), CutOut("TapeCircle"), new Vector3(0f, 0.006f, 0f), new Vector3(90f, 0f, 0f)));
            Material wax = Plain("Black Wax", new Color(0.09f, 0.07f, 0.08f), 0.6f), pale = Plain("Pale Wax", new Color(0.78f, 0.72f, 0.58f), 0.5f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 place = Quaternion.Euler(0f, 9f + i * 90f, 0f) * new Vector3(0f, 0f, 0.84f);
                Candle(circle, place, 0.09f + 0.07f * Random(5, i), i % 2 == 0 ? wax : pale, 50 + i, false);
                Candle(circle, place + new Vector3(0.09f, 0f, 0.05f), 0.06f + 0.05f * Random(6, i), i % 2 == 0 ? pale : wax, 60 + i, false);
            }
            Light light = Lamp("Candle light", circle, new Vector3(0f, 0.42f, -0.85f), new Color(1f, 0.52f, 0.18f), 1.2f, 2.8f);
            Flicker(light, null, 0.4f, 5f);
        }

        // Stands by the window, between the duellists, so you see it steam during a duel.
        static void BuildPizzaTable(Transform table)
        {
            Material top = Surface("Folding Table", "Enamel", new Color(0.55f, 0.5f, 0.42f), 0.4f);
            Put("Top", table, Box(new Vector3(0.84f, 0.035f, 0.56f), 0.008f, 280, 0.8f), top, new Vector3(0f, 0.68f, 0f));
            Block("Block", table, new Vector3(0f, 0.36f, 0f), new Vector3(0.84f, 0.72f, 0.56f));
            for (int side = -1; side <= 1; side += 2)
            {
                Put("Leg", table, Cable(new[] { new Vector3(side * 0.37f, 0f, -0.24f), new Vector3(side * 0.3f, 0.69f, 0.2f) }, 0.013f), steel, Vector3.zero);
                Put("Leg", table, Cable(new[] { new Vector3(side * 0.37f, 0f, 0.24f), new Vector3(side * 0.3f, 0.69f, -0.2f) }, 0.013f), steel, Vector3.zero);
            }

            // The pizza: an open box with two slices gone.
            Transform box = Group("Open pizza box", table, new Vector3(-0.08f, 0.717f, -0.03f), -7f);
            Put("Bottom", box, Box(new Vector3(0.42f, 0.035f, 0.42f), 0.005f, 281, 0.5f), cardboard, Vector3.zero);
            Transform lid = Group("Lid", box, new Vector3(0f, 0.03f, 0.21f));
            lid.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            Put("Board", lid, Box(new Vector3(0.42f, 0.4f, 0.012f), 0.005f, 282, 0.5f), cardboard, new Vector3(0f, 0f, 0.01f));
            for (int i = 0; i < 6; i++)
                Put("Slice", box, Slice(0.185f, 44f), Picture("Pizza", 0.55f), new Vector3((Random(40, i) - 0.5f) * 0.01f, 0.036f + 0.004f * Random(41, i), 0f), new Vector3(0f, 95f + i * 45f, 0f));
            Put("Slice on the table", table, Slice(0.185f, 44f), Picture("Pizza", 0.55f), new Vector3(0.29f, 0.719f, -0.13f), new Vector3(0f, 250f, 0f));
            Can(table, new Vector3(0.33f, 0.716f, 0.17f), 283, false);
            Can(table, new Vector3(-0.36f, 0.716f, 0.12f), 284, false);
            Can(table, new Vector3(-0.35f, 0.716f, -0.21f), 285, true);

            Group("Pizza Steam", table, new Vector3(-0.08f, 0.77f, -0.03f));
        }

        static void BuildBed(Transform bed)
        {
            for (int i = 0; i < 6; i++)
                Put("Pallet board", bed, Box(new Vector3(1.04f, 0.022f, 0.2f), 0.006f, 70 + i, 0.6f), paleWood, new Vector3(0f, 0.1f, -0.86f + i * 0.345f), new Vector3(0f, (Random(7, i) - 0.5f) * 3f, 0f));
            for (int i = -1; i <= 1; i++)
                Put("Pallet beam", bed, Box(new Vector3(0.09f, 0.1f, 1.95f), 0.006f, 77 + i, 0.6f), paleWood, new Vector3(i * 0.45f, 0f, 0f));
            Put("Mattress", bed, Cushion(new Vector3(1.04f, 0.24f, 2.0f), 5f, 0.02f, 3, 0.7f), Surface("Mattress", "Mattress", Color.white, 0.08f), new Vector3(0f, 0.115f, 0f), default, true);
            Put("Pillow", bed, Cushion(new Vector3(0.6f, 0.17f, 0.4f), 2.1f, 0.07f, 5, 0.7f), Surface("Pillow", "Mattress", new Color(0.92f, 0.88f, 0.8f), 0.08f), new Vector3(-0.05f, 0.32f, -0.7f), new Vector3(-6f, 12f, 3f));
            Put("Blanket", bed, Cushion(new Vector3(1.13f, 0.2f, 1.25f), 3.6f, 0.06f, 8, 0.62f), Surface("Flannel", "Flannel", Color.white, 0.06f), new Vector3(0.03f, 0.24f, 0.33f), new Vector3(0f, -5f, 0f));
            Put("Blanket heap", bed, Cushion(new Vector3(0.75f, 0.2f, 0.42f), 1.7f, 0.16f, 12, 0.62f), Surface("Flannel", "Flannel", Color.white, 0.06f), new Vector3(0.1f, 0.35f, -0.1f), new Vector3(0f, 24f, 0f));

            // Something drips from the ceiling. It has a pot now.
            Turn("Drip pot", bed, new[] { new Vector2(0.1f, 0f), new Vector2(0.135f, 0.02f), new Vector2(0.14f, 0.17f), new Vector2(0.125f, 0.17f), new Vector2(0.12f, 0.1f), new Vector2(0f, 0.1f) }, steel, new Vector3(0.2f, 0f, 1.3f), 80);
        }

        static void BuildBedside(Transform side)
        {
            Crate(side, "Milk crate", Vector3.zero, new Vector3(0.34f, 0.3f, 0.34f), new Color(0.12f, 0.2f, 0.42f), 90);
            Put("Alarm clock", side, Box(new Vector3(0.2f, 0.085f, 0.09f), 0.006f, 91, 0.4f), black, new Vector3(0.03f, 0.31f, 0.02f), new Vector3(0f, 14f, 0f));
            // Pictures are seen from -Z, so the clock's face is turned round to look into the room.
            Put("Clock face", side, Sheet(0.16f, 0.06f, 0f, Whole), Glowing("Clock", "Clock", Color.white), new Vector3(0.042f, 0.354f, 0.07f), new Vector3(0f, 194f, 0f));
            Can(side, new Vector3(-0.1f, 0.31f, -0.06f), 92, false);
            Can(side, new Vector3(0.27f, 0f, 0.12f), 93, true);
        }

        static void BuildTelevision(Transform tv)
        {
            Crate(tv, "Milk crate", new Vector3(-0.19f, 0f, 0f), new Vector3(0.35f, 0.3f, 0.35f), new Color(0.44f, 0.36f, 0.08f), 100);
            Crate(tv, "Milk crate", new Vector3(0.19f, 0f, 0.01f), new Vector3(0.35f, 0.3f, 0.35f), new Color(0.12f, 0.32f, 0.18f), 101);
            Material shell = Surface("TV Shell", "WoodDark", new Color(0.8f, 0.72f, 0.66f), 0.4f);
            Put("Set", tv, Box(new Vector3(0.62f, 0.46f, 0.36f), 0.012f, 102, 0.5f), shell, new Vector3(0f, 0.305f, 0f), default, true);
            Put("Back", tv, Box(new Vector3(0.4f, 0.32f, 0.14f), 0.02f, 103, 0.5f), black, new Vector3(0f, 0.35f, -0.22f));
            Put("Front", tv, Box(new Vector3(0.46f, 0.38f, 0.02f), 0.006f, 104, 0.5f), black, new Vector3(-0.06f, 0.345f, 0.18f));
            Transform screen = Put("TV Screen", tv, Sheet(0.39f, 0.3f, 0f, Whole), Glowing("TV Static", "Static", new Color(0.75f, 0.85f, 1f)), new Vector3(-0.06f, 0.535f, 0.196f), new Vector3(0f, 180f, 0f));
            for (int i = 0; i < 2; i++)
                Put("Dial", tv, Turned(new[] { new Vector2(0.028f, 0f), new Vector2(0.024f, 0.025f), new Vector2(0f, 0.025f) }, 10, 0f, 1), steel, new Vector3(0.24f, 0.66f - i * 0.09f, 0.18f), new Vector3(90f, 0f, 0f));
            Put("Aerial", tv, Cable(new[] { new Vector3(0f, 0.76f, -0.05f), new Vector3(-0.26f, 1.16f, -0.1f) }, 0.004f), steel, Vector3.zero);
            Put("Aerial", tv, Cable(new[] { new Vector3(0f, 0.76f, -0.05f), new Vector3(0.14f, 1.05f, -0.08f), new Vector3(0.3f, 1.1f, -0.1f) }, 0.004f), steel, Vector3.zero);
            for (int i = 0; i < 4; i++)
                Put("Tape", tv, Box(new Vector3(0.19f, 0.026f, 0.105f), 0.002f, 105 + i, 0.4f), black, new Vector3(0.18f, 0.767f + i * 0.027f, 0.02f), new Vector3(0f, (Random(9, i) - 0.5f) * 40f, 0f));
            Light light = Lamp("TV Light", tv, new Vector3(-0.06f, 0.55f, 0.45f), new Color(0.5f, 0.65f, 1f), 0.8f, 2.4f);
            Flicker(light, screen, 0.35f, 11f);
        }

        // Built facing +Z, with the wall behind it.
        static void BuildKitchen(Transform kitchen)
        {
            Material laminate = Surface("Kitchen Doors", "Enamel", new Color(0.50f, 0.55f, 0.42f), 0.35f);
            Material top = Surface("Counter Top", "Enamel", new Color(0.72f, 0.62f, 0.48f), 0.45f);
            Put("Cupboard", kitchen, Box(new Vector3(1.4f, 0.86f, 0.54f), 0.008f, 110, 0.9f), laminate, Vector3.zero, default, true);
            Put("Counter", kitchen, Box(new Vector3(1.46f, 0.045f, 0.6f), 0.008f, 111, 0.9f), top, new Vector3(0f, 0.86f, 0.01f));
            for (int i = 0; i < 3; i++)
            {
                Put("Cupboard door", kitchen, Box(new Vector3(0.43f, 0.7f, 0.02f), 0.007f, 112 + i, 0.8f), laminate, new Vector3(-0.46f + i * 0.46f, 0.09f, 0.28f), new Vector3(0f, 0f, i == 1 ? -2.5f : 0f));
                Put("Handle", kitchen, Box(new Vector3(0.1f, 0.015f, 0.025f), 0.002f, 116 + i, 0.4f), steel, new Vector3(-0.46f + i * 0.46f, 0.68f, 0.3f));
            }

            // Sink with a tower of dishes. One plate is load-bearing.
            Put("Sink", kitchen, Box(new Vector3(0.44f, 0.012f, 0.38f), 0.002f, 120, 0.4f), steel, new Vector3(0.38f, 0.9f, 0.02f));
            Put("Basin", kitchen, Box(new Vector3(0.36f, 0.004f, 0.3f), 0.002f, 121, 0.4f), black, new Vector3(0.38f, 0.912f, 0.03f));
            Put("Tap", kitchen, Cable(new[] { new Vector3(0.38f, 0.9f, -0.19f), new Vector3(0.38f, 1.14f, -0.19f), new Vector3(0.38f, 1.2f, -0.12f), new Vector3(0.38f, 1.14f, -0.03f) }, 0.014f), steel, Vector3.zero);
            float height = 0.914f;
            for (int i = 0; i < 7; i++)
            {
                float radius = 0.13f - 0.008f * i;
                Turn("Dish", kitchen, new[] { new Vector2(radius * 0.5f, 0f), new Vector2(radius, 0.022f), new Vector2(radius * 0.95f, 0.026f), new Vector2(0f, 0.012f) }, white,
                    new Vector3(0.36f + (Random(10, i) - 0.5f) * 0.05f, height, 0.05f + (Random(11, i) - 0.5f) * 0.05f), 122 + i, new Vector3((Random(12, i) - 0.5f) * 9f, 0f, (Random(13, i) - 0.5f) * 9f));
                height += 0.024f;
            }

            // One hot plate, one pan, and whatever that was.
            Put("Hot plate", kitchen, Box(new Vector3(0.32f, 0.06f, 0.3f), 0.004f, 130, 0.6f), white, new Vector3(-0.12f, 0.905f, -0.02f));
            Turn("Pan", kitchen, new[] { new Vector2(0.1f, 0f), new Vector2(0.125f, 0.045f), new Vector2(0.118f, 0.045f), new Vector2(0.1f, 0.012f), new Vector2(0f, 0.012f) }, black, new Vector3(-0.12f, 0.966f, -0.02f), 131);
            Put("Pan handle", kitchen, Cable(new[] { new Vector3(-0.05f, 1.0f, 0.08f), new Vector3(0.03f, 1.02f, 0.25f) }, 0.011f), black, Vector3.zero);
            Put("Dinner", kitchen, Cushion(new Vector3(0.13f, 0.035f, 0.11f), 1.2f, 0.2f, 6, 0.4f), Plain("Dinner", new Color(0.3f, 0.09f, 0.05f), 0.65f), new Vector3(-0.12f, 0.975f, -0.02f));

            // The bills are winning.
            for (int i = 0; i < 7; i++)
                Put("Bill", kitchen, Sheet(0.17f, 0.222f, 0.02f, Whole), Picture(i % 2 == 0 ? "Bill_Rent" : "Bill_Power"),
                    new Vector3(-0.5f + (Random(14, i) - 0.5f) * 0.2f, 0.912f + i * 0.004f, 0.08f + (Random(15, i) - 0.5f) * 0.12f), new Vector3(90f, 180f + (Random(16, i) - 0.5f) * 70f, 0f));
            for (int i = 0; i < 3; i++) Can(kitchen, new Vector3(-0.62f + i * 0.09f, 0.905f, -0.2f + 0.02f * i), 135 + i, false);

            // Wall cupboard with a door that never closed.
            Transform upper = Group("Wall cupboard", kitchen, new Vector3(-0.2f, 1.62f, -0.13f));
            upper.localRotation = Quaternion.Euler(0f, 0f, -1.6f);
            Put("Box", upper, Box(new Vector3(0.94f, 0.56f, 0.3f), 0.008f, 140, 0.9f), laminate, Vector3.zero, default, true);
            Put("Door", upper, Box(new Vector3(0.45f, 0.53f, 0.02f), 0.006f, 141, 0.8f), laminate, new Vector3(0.235f, 0.015f, 0.165f));
            Put("Loose door", upper, Box(new Vector3(0.45f, 0.53f, 0.02f), 0.006f, 142, 0.8f), laminate, new Vector3(-0.3f, 0f, 0.33f), new Vector3(0f, 58f, 4f));
            Put("Dark inside", upper, Box(new Vector3(0.42f, 0.5f, 0.01f), 0.002f, 143, 0.8f), black, new Vector3(-0.235f, 0.03f, 0.152f));
        }

        static void BuildFridge(Transform fridge)
        {
            Material enamel = Surface("Fridge", "Enamel", new Color(0.80f, 0.77f, 0.62f), 0.5f);
            Put("Body", fridge, Box(new Vector3(0.62f, 1.56f, 0.58f), 0.01f, 150, 1.1f), enamel, Vector3.zero, default, true);
            Put("Freezer door", fridge, Box(new Vector3(0.61f, 0.42f, 0.05f), 0.007f, 151, 1.1f), enamel, new Vector3(0f, 1.13f, 0.31f));
            Put("Door", fridge, Box(new Vector3(0.61f, 1.04f, 0.05f), 0.007f, 152, 1.1f), enamel, new Vector3(0f, 0.07f, 0.31f), new Vector3(0f, 0f, -0.5f));
            Put("Handle", fridge, Cable(new[] { new Vector3(0.24f, 0.72f, 0.335f), new Vector3(0.24f, 0.74f, 0.38f), new Vector3(0.24f, 1.02f, 0.38f), new Vector3(0.24f, 1.04f, 0.335f) }, 0.012f), steel, Vector3.zero);
            Put("Handle", fridge, Cable(new[] { new Vector3(0.24f, 1.2f, 0.335f), new Vector3(0.24f, 1.22f, 0.38f), new Vector3(0.24f, 1.36f, 0.38f), new Vector3(0.24f, 1.38f, 0.335f) }, 0.012f), steel, Vector3.zero);
            OnFridge(fridge, "Chad's card", 0.15f, 0.086f, "Card_MusicStore", new Vector3(-0.08f, 1.4f, 0.342f), 5f);
            OnFridge(fridge, "Mantra flyer", 0.2f, 0.26f, "Flyer_Mantra", new Vector3(-0.1f, 0.86f, 0.342f), -4f);
            OnFridge(fridge, "Power bill", 0.17f, 0.222f, "Bill_Power", new Vector3(0.09f, 0.52f, 0.342f), 7f);
            Pizza(fridge, new Vector3(0f, 1.565f, 0f), 3, 155);
        }

        static void OnFridge(Transform fridge, string name, float width, float height, string picture, Vector3 position, float tilt)
        {
            Put(name, fridge, Sheet(width, height, 0.012f, Whole), Picture(picture), position, new Vector3(0f, 180f, tilt));
            Put("Magnet", fridge, Turned(new[] { new Vector2(0.014f, 0f), new Vector2(0.012f, 0.008f), new Vector2(0f, 0.008f) }, 8, 0f, 1), Plain("Magnet", new Color(0.6f, 0.08f, 0.08f), 0.4f), position + new Vector3(0f, height * 0.42f, 0.004f), new Vector3(90f, 0f, 0f));
        }

        // Built facing into the room.
        static void BuildDoor(Transform door)
        {
            Put("Door", door, Sheet(0.9f, 2.05f, 0f, Whole), Surface("Door", "Door", Color.white, 0.35f), new Vector3(0f, 1.025f, 0.035f), new Vector3(0f, 180f, 0f));
            Put("Door core", door, Box(new Vector3(0.9f, 2.05f, 0.03f), 0f, 160, 0.6f), darkWood, new Vector3(0f, 0f, 0.015f));
            foreach (float side in new[] { -0.5f, 0.5f })
                Put("Frame", door, Box(new Vector3(0.09f, 2.12f, 0.06f), 0.006f, side < 0f ? 161 : 162, 0.6f), darkWood, new Vector3(side, 0f, 0.025f));
            Put("Frame", door, Box(new Vector3(1.09f, 0.09f, 0.06f), 0.006f, 163, 0.6f), darkWood, new Vector3(0f, 2.06f, 0.025f));
            Put("Knob", door, Turned(new[] { new Vector2(0.012f, 0f), new Vector2(0.012f, 0.03f), new Vector2(0.03f, 0.045f), new Vector2(0.026f, 0.07f), new Vector2(0f, 0.075f) }, 12, 0f, 1), Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f), new Vector3(-0.36f, 1f, 0.035f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 3; i++) // the rent matters more than the other two locks
                Put("Lock", door, Box(new Vector3(0.09f, 0.045f, 0.03f), 0.003f, 164 + i, 0.4f), steel, new Vector3(-0.38f, 1.2f + i * 0.16f, 0.045f), new Vector3(0f, 0f, i * 3f - 3f));
            Put("Rent notice", door, Sheet(0.24f, 0.313f, 0.03f, Whole), Picture("Bill_Rent"), new Vector3(0.04f, 1.5f, 0.045f), new Vector3(0f, 180f, 4f));
            Put("Door mat", door, Box(new Vector3(0.75f, 0.015f, 0.42f), 0.012f, 168, 0.5f), Surface("Door Mat", "Cloth", new Color(0.2f, 0.17f, 0.13f), 0.03f), new Vector3(0f, 0f, 0.42f), new Vector3(0f, 6f, 0f));

            // The trash can by the door. The old job is in it.
            Transform trash = Group("Trash can", door, new Vector3(-0.8f, 0f, 0.27f));
            Transform can = Put("Can", trash, Turned(new[] { new Vector2(0f, 0.01f), new Vector2(0.135f, 0f), new Vector2(0.175f, 0.42f), new Vector2(0.185f, 0.42f), new Vector2(0.185f, 0.44f), new Vector2(0.165f, 0.44f), new Vector2(0.14f, 0.3f), new Vector2(0f, 0.3f) }, 18, 0.025f, 169), Plain("Trash Can", new Color(0.32f, 0.34f, 0.35f), 0.5f, 0.6f), Vector3.zero, default, true);
            can.localRotation = Quaternion.Euler(0f, 30f, 0f);
            Put("Animal Kingdom bag", trash, Sheet(0.2f, 0.28f, 0.03f, Whole), Picture("AnimalKingdom"), new Vector3(0.01f, 0.46f, 0.03f), new Vector3(14f, 172f, 9f));
            Put("Bag back", trash, Box(new Vector3(0.2f, 0.27f, 0.07f), 0.008f, 170, 0.5f), cardboard, new Vector3(-0.01f, 0.33f, -0.03f), new Vector3(-14f, -8f, -9f));
            Put("Rubbish", trash, Cushion(new Vector3(0.24f, 0.13f, 0.24f), 1.2f, 0.2f, 14, 0.4f), white, new Vector3(0f, 0.3f, -0.03f));
            Turn("Dipping blood", trash, Cup(0.035f, 0.07f), Plain("Dipping Blood", new Color(0.42f, 0.03f, 0.03f), 0.75f), new Vector3(0.24f, 0f, 0.12f), 171);
        }

        // Planks on cinder blocks. Faces into the room from the west wall.
        static void BuildShelf(Transform shelf)
        {
            Material block = Surface("Cinder Block", "Concrete", Color.white, 0.05f);
            for (int level = 0; level < 2; level++)
            {
                for (int side = -1; side <= 1; side += 2)
                    Put("Cinder block", shelf, Box(new Vector3(0.14f, 0.32f, 0.3f), 0.008f, 180 + level * 2 + side, 0.5f), block, new Vector3(side * 0.52f, level * 0.35f, 0f), new Vector3(0f, side * 3f, 0f));
                Put("Plank", shelf, Box(new Vector3(1.35f, 0.03f, 0.31f), 0.008f, 185 + level, 0.7f), paleWood, new Vector3(0f, 0.32f + level * 0.35f, 0f), new Vector3(0f, level * 2f, 0f), true);
            }

            // Records, one leaning out so you can see the sleeve.
            for (int row = 0; row < 2; row++)
            for (int i = 0; i < 17; i++)
            {
                float shade = 0.12f + 0.5f * Random(17 + row, i);
                Material sleeve = Plain("Sleeve " + i % 6, Color.HSVToRGB(Random(20, i % 6), 0.55f, 0.18f + 0.3f * Random(21, i % 6)), 0.2f);
                Put("Record", shelf, Box(new Vector3(0.011f, 0.25f + 0.012f * shade, 0.25f), 0.002f, 190 + i, 0.4f), sleeve,
                    new Vector3(-0.4f + i * 0.022f, row * 0.35f, 0f), new Vector3(0f, 0f, -4f - 5f * Random(22 + row, i)));
            }
            Sleeve(shelf, 0, new Vector3(0.24f, 0.13f, 0.12f), new Vector3(-10f, 176f, 0f));
            Sleeve(shelf, 6, new Vector3(0.2f, 0.48f, 0.1f), new Vector3(-9f, 186f, 0f));

            // Boombox
            Transform box = Group("Boombox", shelf, new Vector3(-0.32f, 0.705f, 0f), 7f);
            Put("Body", box, Box(new Vector3(0.52f, 0.25f, 0.15f), 0.006f, 210, 0.5f), Plain("Boombox", new Color(0.17f, 0.17f, 0.19f), 0.5f), Vector3.zero);
            foreach (float side in new[] { -0.165f, 0.165f })
            {
                Put("Speaker ring", box, Turned(new[] { new Vector2(0.085f, 0f), new Vector2(0.08f, 0.014f), new Vector2(0.068f, 0.014f), new Vector2(0.03f, 0.002f), new Vector2(0f, 0.01f) }, 18, 0f, 1), steel, new Vector3(side, 0.11f, 0.072f), new Vector3(90f, 0f, 0f));
            }
            Put("Cassette door", box, Box(new Vector3(0.12f, 0.08f, 0.012f), 0.002f, 211, 0.4f), black, new Vector3(0f, 0.05f, 0.078f));
            Put("Handle", box, Cable(new[] { new Vector3(-0.22f, 0.24f, 0f), new Vector3(-0.2f, 0.32f, 0f), new Vector3(0.2f, 0.32f, 0f), new Vector3(0.22f, 0.24f, 0f) }, 0.011f), black, Vector3.zero);

            // A skull. Everybody has one.
            Transform skull = Group("Skull", shelf, new Vector3(0.2f, 0.705f, 0.02f), -14f);
            Material bone = Surface("Bone", "Enamel", new Color(0.86f, 0.78f, 0.6f), 0.25f);
            Put("Cranium", skull, Cushion(new Vector3(0.15f, 0.15f, 0.19f), 1.1f, 0.03f, 21, 0.4f), bone, new Vector3(0f, 0.05f, 0f));
            Put("Jaw", skull, Box(new Vector3(0.09f, 0.075f, 0.08f), 0.007f, 212, 0.4f), bone, new Vector3(0f, 0f, 0.05f));
            foreach (float side in new[] { -0.034f, 0.034f })
                Put("Eye socket", skull, Cushion(new Vector3(0.045f, 0.045f, 0.03f), 1f, 0f, 1, 1f), black, new Vector3(side, 0.09f, 0.082f));
            Put("Nose", skull, Turned(new[] { new Vector2(0.013f, 0f), new Vector2(0f, 0.03f) }, 3, 0f, 1), black, new Vector3(0f, 0.063f, 0.088f));
            for (int i = -2; i <= 2; i++)
                Put("Gap", skull, Box(new Vector3(0.003f, 0.028f, 0.004f), 0f, 213, 1f), black, new Vector3(i * 0.016f, 0.022f, 0.091f));

            Candle(shelf, new Vector3(0.45f, 0.7f, 0.03f), 0.16f, Plain("Pale Wax", new Color(0.78f, 0.72f, 0.58f), 0.5f), 214, true);
        }

        static void BuildLaundry(Transform corner)
        {
            // Laundry day is a concept. The laundromat is right there.
            Material basket = Surface("Laundry Basket", "Enamel", new Color(0.35f, 0.42f, 0.55f), 0.4f);
            Put("Basket", corner, Turned(new[] { new Vector2(0.17f, 0f), new Vector2(0.24f, 0.3f), new Vector2(0.255f, 0.3f), new Vector2(0.255f, 0.33f), new Vector2(0.22f, 0.33f), new Vector2(0.2f, 0.2f), new Vector2(0f, 0.2f) }, 18, 0.03f, 220), basket, Vector3.zero, default, true);
            Material shirt = Surface("Black Shirt", "Cloth", new Color(0.13f, 0.12f, 0.14f), 0.08f);
            Put("Clothes", corner, Cushion(new Vector3(0.46f, 0.32f, 0.44f), 1.4f, 0.2f, 22, 0.35f), shirt, new Vector3(0f, 0.21f, 0f));
            Put("Clothes", corner, Cushion(new Vector3(0.3f, 0.15f, 0.26f), 1.3f, 0.24f, 25, 0.35f), Surface("Grey Shirt", "Cloth", new Color(0.36f, 0.34f, 0.36f), 0.08f), new Vector3(0.05f, 0.42f, -0.05f), new Vector3(8f, 30f, 0f));
            Put("Clothes", corner, Cushion(new Vector3(0.4f, 0.12f, 0.3f), 1.4f, 0.24f, 28, 0.35f), shirt, new Vector3(-0.02f, 0f, -0.42f), new Vector3(0f, 50f, 0f));
            Put("Sock", corner, Cushion(new Vector3(0.18f, 0.05f, 0.08f), 1.4f, 0.2f, 31, 0.35f), Surface("Sock", "Cloth", new Color(0.75f, 0.72f, 0.64f), 0.05f), new Vector3(-0.32f, 0f, -0.2f), new Vector3(0f, -30f, 0f));

        }

        static void BuildRadiator(Transform radiator)
        {
            for (int i = 0; i < 9; i++)
                Put("Rib", radiator, Cushion(new Vector3(0.085f, 0.62f, 0.13f), 3f, 0.01f, 32 + i, 0.6f), white, new Vector3(-0.38f + i * 0.095f, 0.09f, 0f));
            foreach (float height in new[] { 0.17f, 0.62f })
                Put("Pipe", radiator, Cable(new[] { new Vector3(-0.42f, height, 0f), new Vector3(0.5f, height, 0f) }, 0.02f), white, Vector3.zero);
            Put("Pipe", radiator, Cable(new[] { new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 0.17f, 0f) }, 0.018f), white, Vector3.zero);
            Block("Radiator block", radiator, new Vector3(0f, 0.36f, 0f), new Vector3(0.95f, 0.72f, 0.14f));
        }

        // It has been watching. It has a tiny letter.
        static void BuildPigeon(Transform pigeon)
        {
            Material feathers = Surface("Pigeon", "Cloth", new Color(0.42f, 0.44f, 0.52f), 0.2f);
            Put("Body", pigeon, Cushion(new Vector3(0.12f, 0.13f, 0.21f), 1.1f, 0.03f, 41, 0.3f), feathers, new Vector3(0f, 0.05f, 0f), new Vector3(-22f, 0f, 0f));
            // The head turns on its own, so it can nod along.
            Transform head = Group("Pigeon Head", pigeon, new Vector3(0f, 0.16f, 0.05f));
            Put("Neck", pigeon, Cushion(new Vector3(0.075f, 0.14f, 0.075f), 1.1f, 0f, 42, 0.3f), Plain("Pigeon Neck", new Color(0.16f, 0.34f, 0.28f), 0.7f, 0.3f), new Vector3(0f, 0.12f, 0.075f));
            Moving(Put("Skull", head, Cushion(new Vector3(0.068f, 0.066f, 0.078f), 1f, 0f, 43, 0.3f), feathers, new Vector3(0f, 0.065f, 0.035f)));
            Moving(Put("Beak", head, Turned(new[] { new Vector2(0.009f, 0f), new Vector2(0f, 0.035f) }, 6, 0f, 1), black, new Vector3(0f, 0.092f, 0.07f), new Vector3(100f, 0f, 0f)));
            foreach (float side in new[] { -1f, 1f })
            {
                Moving(Put("Eye", head, Cushion(Vector3.one * 0.014f, 1f, 0f, 1, 1f), Glowing("Pigeon Eye", null, new Color(1f, 0.35f, 0.05f)), new Vector3(side * 0.03f, 0.093f, 0.05f)));
                Put("Leg", pigeon, Cable(new[] { new Vector3(side * 0.025f, 0.02f, 0.01f), new Vector3(side * 0.025f, 0.08f, 0f) }, 0.005f), Plain("Pigeon Leg", new Color(0.7f, 0.3f, 0.28f), 0.3f), Vector3.zero);
            }
            Put("Letter", pigeon, Cable(new[] { new Vector3(-0.04f, 0.045f, 0.016f), new Vector3(-0.005f, 0.045f, 0.016f) }, 0.011f), Plain("Letter", new Color(0.85f, 0.8f, 0.66f), 0.1f), Vector3.zero);
        }

        static void BuildMess(Transform mess)
        {
            Pizza(mess, new Vector3(-0.95f, 0f, -2.2f), 2, 250);
            Can(mess, new Vector3(-0.92f, 0f, -1.8f), 251, true);
            Can(mess, new Vector3(2.2f, 0f, 2.42f), 252, false);
            Can(mess, new Vector3(-1.12f, 0f, 2.42f), 253, false);
            Can(mess, new Vector3(-1.05f, 0f, 2.3f), 254, false);
            Can(mess, new Vector3(-1.1f, 0f, 1.98f), 255, true);
            Can(mess, new Vector3(-2.75f, 0f, 1.2f), 256, true);
            Sleeve(mess, 1, new Vector3(-2.5f, 0.02f, 0.3f), new Vector3(90f, 160f, 0f));
            Sleeve(mess, 5, new Vector3(-2.35f, 0.024f, 0.45f), new Vector3(90f, 195f, 0f));

            // Boxes from moving in. That was three years ago.
            Put("Moving box", mess, Box(new Vector3(0.5f, 0.38f, 0.36f), 0.012f, 260, 0.6f), cardboard, new Vector3(-0.38f, 0f, -2.36f), new Vector3(0f, 4f, 0f), true);
            Put("Moving box", mess, Box(new Vector3(0.38f, 0.28f, 0.32f), 0.014f, 261, 0.6f), cardboard, new Vector3(-0.4f, 0.385f, -2.36f), new Vector3(0f, -11f, 0f), true);
            Put("Flap", mess, Box(new Vector3(0.37f, 0.008f, 0.15f), 0.006f, 262, 0.6f), cardboard, new Vector3(-0.37f, 0.67f, -2.2f), new Vector3(-28f, -11f, 0f));

            // Boots, dropped where they came off.
            Material leather = Surface("Boot Leather", "Cloth", new Color(0.1f, 0.085f, 0.09f), 0.5f);
            Boot(Group("Boot", mess, new Vector3(2.44f, 0f, -2.05f), 150f), leather, 270);
            Transform fallen = Group("Boot", mess, new Vector3(2.45f, 0.055f, -2.35f), 60f);
            fallen.localRotation = Quaternion.Euler(0f, 60f, 88f);
            Boot(fallen, leather, 272);
        }

        static void Boot(Transform boot, Material leather, int seed)
        {
            Put("Foot", boot, Cushion(new Vector3(0.11f, 0.11f, 0.29f), 1.8f, 0.03f, seed, 0.3f), leather, new Vector3(0f, 0.015f, 0.05f));
            Turn("Shaft", boot, new[] { new Vector2(0.055f, 0.05f), new Vector2(0.058f, 0.2f), new Vector2(0.066f, 0.29f), new Vector2(0.056f, 0.29f), new Vector2(0.05f, 0.16f), new Vector2(0f, 0.16f) }, leather, new Vector3(0f, 0f, -0.03f), seed);
            Put("Sole", boot, Box(new Vector3(0.115f, 0.025f, 0.29f), 0.005f, seed, 0.4f), black, new Vector3(0f, 0f, 0.05f));
        }

        static void BuildWalls(Transform walls)
        {
            // Egg cartons: the neighbours say they don't work.
            Material carton = Surface("Egg Carton", "EggCarton", Color.white, 0.03f);
            for (int i = 0; i < 8; i++)
            {
                if (i == 6) continue; // that one fell off
                Put("Egg carton", walls, Sheet(0.4f, 0.4f, 0.01f + 0.03f * Random(30, i), Whole), carton,
                    new Vector3(-2.75f + i % 4 * 0.42f, 1.5f + i / 4 * 0.42f, North - 0.02f), new Vector3(0f, 0f, (Random(31, i) - 0.5f) * 7f));
            }
            Put("Egg carton", walls, Sheet(0.4f, 0.4f, 0f, Whole), carton, new Vector3(-2.1f, 0.2f, North - 0.08f), new Vector3(16f, 0f, 9f));

            Poster(walls, "Poster_ScytheLord", new Vector3(-East + 0.012f, 1.6f, 0.72f), -90f, -2f);
            Poster(walls, "Poster_Gorelord", new Vector3(-East + 0.012f, 1.5f, -0.05f), -90f, 3.5f);
            Poster(walls, "Poster_NightsMaw", new Vector3(-1.85f, 1.45f, -North + 0.012f), 180f, -4f);

            // The apron from the old job, on a nail.
            Transform hook = Group("Old apron", walls, new Vector3(2.72f, 1.62f, -North), 0f);
            Put("Nail", hook, Cable(new[] { new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.03f, 0.06f) }, 0.006f), steel, Vector3.zero);
            Put("Apron", hook, Cushion(new Vector3(0.36f, 0.72f, 0.07f), 2.4f, 0.09f, 45, 0.4f), Surface("Apron", "Cloth", new Color(0.62f, 0.12f, 0.1f), 0.08f), new Vector3(0f, -0.72f, 0.045f), new Vector3(0f, 0f, 3f));
            Put("Badge", hook, Sheet(0.17f, 0.238f, 0f, Whole), Picture("AnimalKingdom"), new Vector3(0f, -0.3f, 0.09f), new Vector3(0f, 180f, -3f));

            BuildStringLights(Group("String lights", walls, Vector3.zero));
        }

        static void Poster(Transform walls, string picture, Vector3 position, float turn, float tilt) =>
            Put(picture, walls, Sheet(0.6f, 0.849f, 0.05f, Whole), Picture(picture), position, new Vector3(0f, turn, tilt));

        // Along the top of the west and north walls, up to the window.
        static void BuildStringLights(Transform lights)
        {
            var nails = new[]
            {
                new Vector3(-East + 0.04f, 2.45f, -0.9f), new Vector3(-East + 0.04f, 2.52f, 0.2f), new Vector3(-East + 0.04f, 2.42f, 1.4f),
                new Vector3(-East + 0.06f, 2.55f, North - 0.05f), new Vector3(-2.1f, 2.5f, North - 0.04f), new Vector3(-1.2f, 2.56f, North - 0.04f), new Vector3(-0.52f, 2.46f, North - 0.04f),
            };
            Color[] colours = { new Color(1f, 0.16f, 0.1f), new Color(1f, 0.55f, 0.1f), new Color(0.5f, 0.2f, 1f), new Color(0.15f, 0.8f, 0.35f) };
            const int perSpan = 8;
            var points = new Vector3[(nails.Length - 1) * perSpan + 1];
            for (int i = 0; i < points.Length; i++)
            {
                int span = Mathf.Min(i / perSpan, nails.Length - 2);
                float t = (i - span * perSpan) / (float)perSpan;
                points[i] = Vector3.Lerp(nails[span], nails[span + 1], t) + Vector3.down * (0.5f * t * (1f - t));
                if (i % 2 == 0) continue;
                int colour = i / 2 % colours.Length;
                bool dead = i == 13 || i == 31; // of course two of them are out
                Material glow = dead ? black : Glowing("Fairy Light " + colour, null, colours[colour]);
                NoShadow(Put("Light", lights, Turned(new[] { new Vector2(0f, -0.055f), new Vector2(0.014f, -0.035f), new Vector2(0.012f, -0.01f), new Vector2(0f, 0f) }, 7, 0f, 1), glow, points[i], new Vector3((Random(33, i) - 0.5f) * 40f, 0f, (Random(34, i) - 0.5f) * 40f)));
            }
            NoShadow(Put("Wire", lights, Cable(points, 0.004f), black, Vector3.zero));
            Lamp("String light glow", lights, new Vector3(-2.35f, 2.15f, 1.75f), new Color(0.78f, 0.25f, 0.55f), 1.1f, 3.4f);
        }

        // For the few parts that move while you play.
        static void Moving(Transform thing) => thing.gameObject.isStatic = false;

        // ---- small things that turn up in several places

        static void Crate(Transform parent, string name, Vector3 position, Vector3 size, Color color, int seed)
        {
            Material plastic = Surface(name + " " + seed, "Enamel", color, 0.4f);
            Transform crate = Group(name, parent, position, (Random(seed, 1) - 0.5f) * 5f);
            Block("Block", crate, Vector3.up * (size.y * 0.5f), size);
            Put("Dark inside", crate, Box(new Vector3(size.x - 0.05f, size.y - 0.03f, size.z - 0.05f), 0f, seed, 0.5f), black, Vector3.up * 0.01f);
            const float bar = 0.028f;
            for (int row = 0; row < 4; row++)
            {
                float y = row * (size.y - 0.035f) / 3f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Put("Bar", crate, Box(new Vector3(size.x, 0.035f, bar), 0.002f, seed + row, 0.5f), plastic, new Vector3(0f, y, side * (size.z - bar) / 2f));
                    Put("Bar", crate, Box(new Vector3(size.z, 0.035f, bar), 0.002f, seed + row, 0.5f), plastic, new Vector3(side * (size.x - bar) / 2f, y, 0f), new Vector3(0f, 90f, 0f));
                }
            }
            for (int i = 0; i <= 4; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                float t = i / 4f - 0.5f;
                Put("Bar", crate, Box(new Vector3(bar, size.y, 0.02f), 0.002f, seed + i, 0.5f), plastic, new Vector3(t * (size.x - bar), 0f, side * (size.z - 0.022f) / 2f));
                Put("Bar", crate, Box(new Vector3(0.02f, size.y, bar), 0.002f, seed + i, 0.5f), plastic, new Vector3(side * (size.x - 0.022f) / 2f, 0f, t * (size.z - bar)));
            }
            Put("Lid", crate, Box(new Vector3(size.x - 0.02f, 0.012f, size.z - 0.02f), 0.003f, seed, 0.5f), cardboard, Vector3.up * (size.y - 0.006f));
        }

        static void Candle(Transform parent, Vector3 position, float height, Material wax, int seed, bool ownLight)
        {
            Transform candle = Group("Candle", parent, position);
            float radius = 0.026f + 0.012f * Random(seed, 2);
            Turn("Wax", candle, new[] { new Vector2(radius * 1.9f, 0f), new Vector2(radius * 1.5f, 0.012f), new Vector2(radius, 0.03f), new Vector2(radius * 0.95f, height), new Vector2(radius * 0.6f, height - 0.008f), new Vector2(0f, height - 0.008f) }, wax, Vector3.zero, seed);
            Transform flame = Put("Flame", candle, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.008f, 0.012f), new Vector2(0.0065f, 0.026f), new Vector2(0f, 0.052f) }, 8, 0.1f, seed), Glowing("Flame", null, new Color(1f, 0.66f, 0.2f)), new Vector3(0f, height, 0f));
            NoShadow(flame);
            if (ownLight) Flicker(Lamp("Candle light", candle, new Vector3(0.05f, height + 0.08f, 0.1f), new Color(1f, 0.52f, 0.18f), 0.9f, 1.8f), flame, 0.4f, 5f);
        }

        static void Can(Transform parent, Vector3 position, int seed, bool onItsSide)
        {
            Color[] brands = { new Color(0.62f, 0.12f, 0.1f), new Color(0.75f, 0.72f, 0.66f), new Color(0.15f, 0.3f, 0.2f) };
            int brand = seed % 3;
            var turn = new Vector3(onItsSide ? 90f : 0f, seed * 47f, 0f);
            if (onItsSide) position.y += 0.034f;
            Turn("Can", parent, new[] { new Vector2(0f, 0.004f), new Vector2(0.026f, 0f), new Vector2(0.033f, 0.01f), new Vector2(0.033f, 0.108f), new Vector2(0.026f, 0.12f), new Vector2(0.024f, 0.116f), new Vector2(0f, 0.116f) }, Plain("Can " + brand, brands[brand], 0.65f, 0.5f), position, seed, turn);
        }

        static void Pizza(Transform parent, Vector3 position, int count, int seed)
        {
            Transform stack = Group("Pizza boxes", parent, position, (Random(seed, 3) - 0.5f) * 30f);
            for (int i = 0; i < count; i++)
            {
                float turn = (Random(seed, 5 + i) - 0.5f) * 26f;
                Put("Box", stack, Box(new Vector3(0.36f, 0.042f, 0.36f), 0.006f, seed + i, 0.5f), cardboard, new Vector3(0f, i * 0.045f, 0f), new Vector3(0f, turn, 0f));
                if (i == count - 1) Put("Lid", stack, Sheet(0.35f, 0.35f, 0f, Whole), Picture("PizzaBox"), new Vector3(0f, count * 0.045f + 0.006f, 0f), new Vector3(90f, turn, 0f));
            }
        }

        // One of the eight covers in Records.png.
        static void Sleeve(Transform parent, int cover, Vector3 position, Vector3 turn) =>
            Put("Record sleeve", parent, Sheet(0.3f, 0.3f, 0f, new Rect(cover % 4 * 0.25f, cover < 4 ? 0.5f : 0f, 0.25f, 0.5f)), Picture("Records"), position, turn);

        static void Turn(string name, Transform parent, Vector2[] outline, Material material, Vector3 position, int seed, Vector3 turn = default) =>
            Put(name, parent, Turned(outline, 16, 0.03f, seed), material, position, turn);

        static Vector2[] Cup(float radius, float height) => new[]
        {
            new Vector2(0f, 0.002f), new Vector2(radius * 0.75f, 0f), new Vector2(radius, height), new Vector2(radius * 0.9f, height), new Vector2(radius * 0.85f, height * 0.8f), new Vector2(0f, height * 0.8f),
        };

        static Vector3[] Loops(Vector3 from, Vector3 to, float radius, int turns)
        {
            var points = new Vector3[40];
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / (points.Length - 1f), angle = t * turns * 2f * Mathf.PI, wide = radius * Mathf.Sin(t * Mathf.PI);
                points[i] = Vector3.Lerp(from, to, t) + new Vector3(Mathf.Cos(angle) * wide * 1.4f, 0.01f * (i % 3), -Mathf.Sin(angle) * wide - wide * 0.8f);
            }
            return points;
        }
    }
}
