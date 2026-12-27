using Shredmancer.Gear;
using UnityEngine;
using static Shredmancer.EditorTools.MusicStoreKit;
using static Shredmancer.EditorTools.Jubilation;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.StoreGoods;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // Everything that stands or hangs in the shop, the front room of Jubilation. Unlike the flat, nearly all of it is straight:
    // whoever tidies up here has opinions.
    public static class MusicStoreProps
    {
        static readonly Vector3 Counter = new Vector3(3.7f, 0f, -3.05f), Goods = new Vector3(1.75f, 0f, 0.7f), Boxes = new Vector3(-2.45f, 0f, 1.7f);
        static readonly Vector3 Desk = new Vector3(1.95f, 0f, 3.6f), Shirts = new Vector3(3.5f, 0f, 4.95f), Shelves = new Vector3(East, 0f, 2.2f);
        const float BoardX = -3.52f;

        const float HookHeight = 2.12f, HookGap = 0.78f;

        static Material dark, pale, black, steel, brass, white;

        // Six hooks for six strings, low E first.
        public static float HookZ(int hook) => -3.55f + hook * HookGap;

        public static void Build(Transform things)
        {
            dark = Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
            pale = Surface("Pale Wood", "WoodPale", Color.white, 0.15f);
            black = Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
            steel = Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f);
            brass = Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f);
            white = Surface("White Enamel", "Enamel", new Color(0.86f, 0.84f, 0.76f), 0.45f);

            BuildGuitars(Group("Guitar wall", things, new Vector3(-East, 0f, 0f), 90f));
            BuildAmps(Group("Amps", things, new Vector3(-East + 0.2f, 0f, 2.6f), 90f));
            BuildTryOut(things);
            BuildCounter(Group("Counter", things, Counter, -90f));
            BuildCounterWall(things);
            BuildFront(things);
            BuildWantedBoard(things);
            BuildShelves(things);
            BuildDesk(things);
            BuildShirts(things);
            MusicStoreRooms.DoorPlate(things, "Door_Lobby", new Vector3(0f, 2.46f, North - 0.012f), 0f);

            HangingSign("Sign_Guitars", things, new Vector3(-3.6f, 2.72f, -1.6f), -90f, Height);
            HangingSign("Sign_Amps", things, new Vector3(-4.0f, 2.72f, 3.9f), -45f, Height);
            HangingSign("Sign_Everything", things, new Vector3(Goods.x, 2.72f, Goods.z - 0.4f), 0f, Height);
            HangingSign("Sign_Strings", things, new Vector3(4.6f, 2.76f, -3.05f), 90f, Height);

            BuildLights(things);
        }

        // Seen from both sides, on two chains.
        public static void HangingSign(string picture, Transform things, Vector3 place, float turn, float ceiling)
        {
            Transform sign = Group(picture, things, place, turn);
            Put("Board", sign, Box(new Vector3(1.14f, 0.36f, 0.03f), 0f, 910, 0.8f), Surface("Dark Wood", "WoodDark", Color.white, 0.3f), new Vector3(0f, -0.18f, 0f));
            Pin(picture, sign, 1.12f, 0.336f, new Vector3(0f, 0f, -0.018f), 0f);
            Pin(picture, sign, 1.12f, 0.336f, new Vector3(0f, 0f, 0.018f), 180f);
            foreach (float x in new[] { -0.45f, 0.45f }) Bar("Chain", sign, Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f), new Vector3(x, 0.17f, 0f), new Vector3(x, ceiling - place.y, 0f), 0.006f);
        }

        // The wall's own +Z points into the room, and its -X runs towards Mike.
        static void BuildGuitars(Transform wall)
        {
            float middle = -(HookZ(0) + HookZ(5)) / 2f, width = HookGap * 5f + 0.7f;
            Put("Rail", wall, Box(new Vector3(width, 0.12f, 0.035f), 0f, 920, 0.8f), dark, new Vector3(middle, HookHeight - 0.05f, 0.018f));
            Put("Rail", wall, Box(new Vector3(width, 0.09f, 0.03f), 0f, 921, 0.8f), dark, new Vector3(middle, 1.05f, 0.015f));

            GuitarPreset[] stock = { null, GuitarPresets.Bass, GuitarPresets.All[0], GuitarPresets.All[1], GuitarPresets.All[2], GuitarPresets.All[0] };
            for (int i = 0; i < stock.Length; i++)
            {
                float x = -HookZ(i);
                foreach (float side in new[] { -0.028f, 0.028f })
                    Bar("Hook", wall, stock[i] == null ? brass : steel, new Vector3(x + side, HookHeight, 0.03f), new Vector3(x + side, HookHeight + 0.015f, 0.12f), 0.007f);
                // Each plate shows its own sixth of the picture.
                Put("Plate", wall, Sheet(0.13f, 0.1f, 0f, new Rect(i / 6f, 0f, 1f / 6f, 1f)), StorePrint("Plates", 0.6f), new Vector3(x, 1.095f, 0.034f), new Vector3(0f, 180f, 0f));
                if (stock[i] == null) continue;

                GuitarModel guitar = GearFactory.Guitar(stock[i]);
                Transform hung = Still(guitar, wall);
                hung.localPosition = new Vector3(x, HookHeight + guitar.NutX, 0.075f); // the nut is just under the hook
                hung.localRotation = Quaternion.Euler(0f, 0f, -90f); // neck up
                Object.DestroyImmediate(guitar);
                Pin("Tag_Ask", wall, 0.08f, 0.112f, new Vector3(x + 0.05f, HookHeight - 0.2f, 0.135f), 180f, 5f);
            }
        }

        // Three, two, one. It's not a stairway.
        static void BuildAmps(Transform amps)
        {
            for (int column = 0; column < 3; column++)
            {
                float x = (1 - column) * 0.5f;
                for (int row = 0; row <= column; row++)
                {
                    AmpModel amp = GearFactory.StarterAmp();
                    Still(amp, amps).localPosition = new Vector3(x, row * 0.445f, 0f);
                    Object.DestroyImmediate(amp);
                }
                float tall = (column + 1) * 0.445f;
                Block("Block", amps, new Vector3(x, tall / 2f, 0f), new Vector3(0.5f, tall, 0.4f));
            }
            Pin("Sign_NoStairway", amps, 0.88f, 0.66f, new Vector3(0f, 1.95f, -0.185f), 180f, -1.5f);
            Pin("Tag_Ten", amps, 0.16f, 0.114f, new Vector3(0.1f, 0.66f, 0.155f), 180f, 4f);
        }

        // Faces the room. Whoever serves stands behind it.
        static void BuildCounter(Transform counter)
        {
            Put("Front", counter, Box(new Vector3(2.4f, 0.9f, 0.5f), 0.004f, 930, 0.9f), dark, Vector3.zero, default, true);
            for (int i = 0; i < 5; i++)
                Put("Panel", counter, Box(new Vector3(0.4f, 0.66f, 0.02f), 0.002f, 931 + i, 0.7f), pale, new Vector3((i - 2) * 0.46f, 0.12f, 0.25f));
            Put("Top", counter, Box(new Vector3(2.52f, 0.05f, 0.62f), 0.004f, 936, 1f), dark, new Vector3(0f, 0.9f, 0f), default, true);
            Pin("Sign_Break", counter, 0.5f, 0.25f, new Vector3(0f, 0.48f, 0.265f), 180f, 1f);

            // The till, at the far end from the scales.
            Transform till = Group("Till", counter, new Vector3(0.32f, 0.95f, -0.08f), 180f);
            Put("Drawer", till, Box(new Vector3(0.4f, 0.12f, 0.36f), 0.004f, 940, 0.5f), steel, Vector3.zero);
            Put("Body", till, Box(new Vector3(0.36f, 0.2f, 0.24f), 0.01f, 941, 0.5f), black, new Vector3(0f, 0.12f, 0.05f));
            Put("Window", till, Box(new Vector3(0.24f, 0.09f, 0.05f), 0.003f, 942, 0.5f), white, new Vector3(0f, 0.32f, 0.08f));
            for (int i = 0; i < 12; i++)
                Put("Key", till, Cushion(new Vector3(0.035f, 0.02f, 0.035f), 1.5f, 0f, 1, 0.5f), i == 11 ? brass : white, new Vector3(-0.09f + i % 4 * 0.06f, 0.14f + i / 4 * 0.055f, -0.08f));

            Transform bell = Group("Bell", counter, new Vector3(0f, 0.95f, 0.05f));
            Put("Foot", bell, Turned(new[] { new Vector2(0.05f, 0f), new Vector2(0.05f, 0.012f), new Vector2(0f, 0.012f) }, 16, 0f, 1), black, Vector3.zero);
            Put("Bell", bell, Turned(new[] { new Vector2(0.048f, 0.016f), new Vector2(0.044f, 0.035f), new Vector2(0.028f, 0.055f), new Vector2(0.008f, 0.062f), new Vector2(0.008f, 0.075f), new Vector2(0f, 0.076f) }, 16, 0f, 1), brass, Vector3.zero);

            // Nothing goes through it yet.
            Transform card = Group("Card", counter, new Vector3(0.32f, 0.95f, 0.2f));
            card.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            Put("Back", card, Box(new Vector3(0.27f, 0.185f, 0.006f), 0f, 943, 0.5f), pale, Vector3.zero);
            Pin("Sign_BuySoon", card, 0.26f, 0.173f, new Vector3(0f, 0.093f, 0.0075f), 180f);

            BuildScales(Group("Scales", counter, new Vector3(-0.75f, 0.95f, 0f), 8f));

            Transform metronome = Group("Metronome", counter, new Vector3(0.65f, 0.95f, 0.12f), 45f);
            Put("Case", metronome, Turned(new[] { new Vector2(0.085f, 0f), new Vector2(0.085f, 0.02f), new Vector2(0.075f, 0.022f), new Vector2(0.032f, 0.22f), new Vector2(0f, 0.235f) }, 4, 0f, 1), dark, Vector3.zero);
            Transform face = Group("Face", metronome, Vector3.zero, -45f);
            Bar("Needle", face, steel, new Vector3(0f, 0.035f, 0.064f), new Vector3(0f, 0.21f, 0.034f), 0.003f);
            Put("Weight", face, Box(new Vector3(0.022f, 0.018f, 0.01f), 0f, 1, 0.5f), brass, new Vector3(0f, 0.145f, 0.05f));
        }

        // A grey feather against a guitar pick.
        static void BuildScales(Transform scales)
        {
            Put("Foot", scales, Turned(new[] { new Vector2(0.085f, 0f), new Vector2(0.08f, 0.02f), new Vector2(0.02f, 0.035f), new Vector2(0.011f, 0.06f), new Vector2(0.011f, 0.36f), new Vector2(0.02f, 0.375f), new Vector2(0f, 0.395f) }, 16, 0f, 1), brass, Vector3.zero);
            Bar("Beam", scales, brass, new Vector3(-0.17f, 0.35f, 0f), new Vector3(0.17f, 0.35f, 0f), 0.006f);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform pan = Group("Pan", scales, new Vector3(side * 0.17f, 0.12f, 0f));
                for (int i = 0; i < 3; i++)
                    Bar("Thread", pan, steel, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.01f, 0.07f), new Vector3(0f, 0.23f, 0f), 0.0015f);
                Put("Dish", pan, Turned(new[] { new Vector2(0f, -0.012f), new Vector2(0.045f, -0.008f), new Vector2(0.075f, 0.01f), new Vector2(0.07f, 0.01f), new Vector2(0.042f, -0.003f), new Vector2(0f, -0.006f) }, 18, 0f, 1), brass, Vector3.zero);
                if (side < 0) Put("Feather", pan, Cushion(new Vector3(0.034f, 0.008f, 0.13f), 1.2f, 0.1f, 945, 0.3f), Plain("Pigeon", new Color(0.36f, 0.38f, 0.45f), 0.25f), new Vector3(0f, 0.006f, 0f), new Vector3(-10f, 35f, 0f));
                else Put("Pick", pan, Turned(new[] { new Vector2(0.022f, 0f), new Vector2(0.022f, 0.003f), new Vector2(0f, 0.003f) }, 3, 0f, 1), Plain("Guitar Pick Orange", new Color(0.90f, 0.42f, 0.06f), 0.6f), Vector3.zero);
            }
        }

        static void BuildCounterWall(Transform things)
        {
            Put("Rack", things, Box(new Vector3(0.08f, 1.5f, 1.2f), 0f, 950, 0.8f), dark, new Vector3(East - 0.04f, 0.95f, Counter.z));
            Pin("StringRack", things, 1.1f, 1.375f, new Vector3(East - 0.084f, 1.7f, Counter.z), 90f);
            Hang("Poster_IronProphet", things, 0.78f, 1.1f, new Vector3(East - 0.01f, 1.85f, -4.4f), 90f);
            Hang("Poster_FourfoldFury", things, 0.78f, 1.1f, new Vector3(East - 0.01f, 1.85f, -1.72f), 90f);
        }

        // The door, the back of the shop window, and what hangs beside them.
        static void BuildFront(Transform things)
        {
            Transform door = Group("Door", things, new Vector3(DoorX, 0f, Street));
            Put("Door", door, Sheet(0.96f, 2.1f, 0f, Whole), Surface("Store Door", "Door", new Color(0.5f, 0.38f, 0.25f), 0.35f), new Vector3(0f, 1.05f, 0.03f), new Vector3(0f, 180f, 0f));
            foreach (float side in new[] { -0.53f, 0.53f }) Put("Frame", door, Box(new Vector3(0.11f, 2.2f, 0.08f), 0f, 970, 0.6f), dark, new Vector3(side, 0f, 0.03f));
            Put("Frame", door, Box(new Vector3(1.17f, 0.12f, 0.08f), 0f, 971, 0.6f), dark, new Vector3(0f, 2.1f, 0.03f));
            Put("Knob", door, Turned(new[] { new Vector2(0.012f, 0f), new Vector2(0.012f, 0.03f), new Vector2(0.03f, 0.045f), new Vector2(0.026f, 0.07f), new Vector2(0f, 0.075f) }, 12, 0f, 1), brass, new Vector3(0.38f, 1f, 0.03f), new Vector3(90f, 0f, 0f));
            Bar("Bell spring", door, steel, new Vector3(0.3f, 2.3f, 0f), new Vector3(0.3f, 2.34f, 0.16f), 0.006f);
            Put("Door bell", door, Turned(new[] { new Vector2(0.05f, 0f), new Vector2(0.035f, 0.05f), new Vector2(0.012f, 0.075f), new Vector2(0f, 0.08f) }, 14, 0f, 1), brass, new Vector3(0.3f, 2.25f, 0.16f));
            // Read from inside the room, looking at the door.
            Put("Mat", door, Box(new Vector3(1.0f, 0.014f, 0.62f), 0.003f, 972, 0.5f), black, new Vector3(0f, 0f, 0.95f));
            Put("Dragon", door, Sheet(0.98f, 0.572f, 0f, Whole), StorePrint("Doormat", 0.03f), new Vector3(0f, 0.018f, 0.95f), new Vector3(90f, 180f, 0f));

            Pin("Flyer_Lessons", things, 0.42f, 0.56f, new Vector3(-0.95f, 1.55f, Street + 0.012f), 180f, 0f, 0.02f);

            // The street sees the velvet from the other side.
            Transform window = Group("Shop window", things, new Vector3(1.3f, 0f, Street));
            Curtain("Curtain", window, VenueKit.Painted("Velvet", new Color(0.55f, 0.10f, 0.12f), 0.1f, "Store Curtain"), new Vector3(0f, 2.5f, 0.1f), 3.7f, 2.05f, 980);
            Bar("Rod", window, brass, new Vector3(-2f, 2.54f, 0.13f), new Vector3(2f, 2.54f, 0.13f), 0.018f);
            Put("Sill", window, Box(new Vector3(3.9f, 0.4f, 0.34f), 0f, 981, 0.8f), dark, new Vector3(0f, 0f, 0.17f), default, true);
        }


        // Sit down, turn it up, find out.
        static void BuildTryOut(Transform things)
        {
            Amp(things, new Vector3(-4.75f, 0f, 5.4f), 150f, true);
            Amp(things, new Vector3(-3.0f, 0f, 5.6f), 190f, true);
            Stool(things, new Vector3(-3.75f, 0f, 4.35f), 20f);
            OnStand(things, GuitarPresets.All[0], new Vector3(-3.9f, 0f, 5.55f), 175f);
            Put("Rug", things, Box(new Vector3(2.3f, 0.012f, 1.7f), 0f, 990, 0.9f), Surface("Try-out Rug", "Carpet", new Color(0.50f, 0.42f, 0.26f), 0.05f), new Vector3(-3.8f, 0f, 4.7f));
            CableCoil(Group("Cable", things, new Vector3(-4.35f, 0.012f, 4.75f)), 3, true);
        }

        // Right beside the way out. You have to try not to see it.
        static void BuildWantedBoard(Transform things)
        {
            Transform board = Group("Musicians wanted", things, new Vector3(BoardX, 0f, Street), 0f);
            Put("Frame", board, Box(new Vector3(1.36f, 1.66f, 0.04f), 0f, 995, 0.8f), dark, new Vector3(0f, 0.87f, 0.02f));
            Pin("Board_Wanted", board, 1.24f, 1.55f, new Vector3(0f, 1.70f, 0.043f), 180f);
            // Its own picture light, on two arms.
            foreach (float x in new[] { -0.35f, 0.35f }) Bar("Arm", board, brass, new Vector3(x, 2.56f, 0.02f), new Vector3(x, 2.70f, 0.36f), 0.008f);
            Bar("Shade", board, brass, new Vector3(-0.5f, 2.70f, 0.36f), new Vector3(0.5f, 2.70f, 0.36f), 0.035f);
            NoShadow(Put("Tube", board, Box(new Vector3(0.94f, 0.012f, 0.03f), 0f, 1, 0.5f), Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f)), new Vector3(0f, 2.660f, 0.355f)));
            Spotlight("Board light", board, new Vector3(0f, 2.72f, 0.95f), new Vector3(0f, 1.6f, 0f), new Color(1f, 0.90f, 0.70f), 2.3f, 4.5f, 95f);
        }

        // Two shelves in the middle of the floor and three boards on the wall. Everything on them is one line to change.
        static void BuildShelves(Transform things)
        {
            Storage rest = ShelfFactory.Standing(things, Goods, 90f, 2.4f);
            // Rows 0 to 2 are the side the counter sees, from the bottom up. Rows 3 to 5 are the side by the lane.
            rest.Fill(0, 13, (at, i) => Box(at, Boxed.Cable, 20 + i));
            rest.Fill(1, 13, (at, i) => Box(at, i < 7 ? Boxed.Mic : Boxed.Slide, 40 + i));
            rest.Fill(2, 13, (at, i) => { if (i % 3 == 0) Tuner(at, i); else if (i % 3 == 1) EBow(at, i); else Capo(at, i); });
            rest.Fill(3, 9, (at, i) => CableCoil(at, i, true));
            rest.Fill(4, 12, (at, i) => Box(at, i < 4 ? Boxed.Tuner : i < 8 ? Boxed.EBow : Boxed.Capo, 60 + i));
            rest.Fill(5, 14, (at, i) => Pedal(at, i));

            Storage strings = ShelfFactory.Standing(things, Boxes, 90f, 2.2f);
            strings.Fill(0, 11, (at, i) => Box(at, Boxed.Strap, 80 + i));
            strings.Fill(1, 12, (at, i) => Box(at, Boxed.Strings, 100 + i));
            strings.Fill(2, 13, (at, i) => Pedal(at, i + 3));
            strings.Fill(3, 12, (at, i) => Box(at, Boxed.Cable, 120 + i));
            strings.Fill(4, 12, (at, i) => Box(at, i < 6 ? Boxed.Strings : Boxed.Strap, 140 + i));
            strings.Fill(5, 11, (at, i) => { if (i % 2 == 0) PickBag(at, i); else Capo(at, i); });

            Storage wall = ShelfFactory.Wall(things, Shelves, -90f, 3.2f, 0.75f, 4);
            wall.Fill(0, 7, (at, i) => CableCoil(at, i + 1, true));
            wall.Fill(1, 16, (at, i) => Box(at, (Boxed)(i / 2), 160 + i, 1));
            wall.Fill(2, 18, (at, i) => Pedal(at, i * 3));
            wall.Fill(3, 3, (at, i) => WhistleCup(at, i), 0f, 0.4f);
            wall.Fill(3, 6, (at, i) => Box(at, Boxed.Mic, 180 + i, 1), 0.45f, 1f);

            // More cables, on hooks under the lowest board.
            for (int i = 0; i < 6; i++)
            {
                Transform hook = Group("Hook", things, new Vector3(East - 0.03f, 0.62f, Shelves.z - 1.35f + i * 0.54f), -90f);
                Bar("Peg", hook, steel, new Vector3(0f, 0f, -0.03f), new Vector3(0f, 0.01f, 0.05f), 0.006f);
                CableCoil(hook, i, false);
            }
        }

        static void BuildDesk(Transform things)
        {
            Storage desk = ShelfFactory.Table(things, Desk, 0f, new Vector3(1.5f, 0.82f, 0.7f), true);
            desk.Fill(0, 2, (at, i) => WhammyJar(at, i), 0f, 0.36f);
            desk.Fill(0, 1, (at, i) => WhistleCup(at, 5), 0.38f, 0.5f);
            // A tray of pick bags, thrown in.
            Transform tray = Group("Tray", desk.root, new Vector3(-0.38f, 0.82f, 0f));
            Put("Bottom", tray, Box(new Vector3(0.58f, 0.012f, 0.48f), 0f, 1, 0.6f), dark, Vector3.zero);
            foreach (float side in new[] { -1f, 1f })
            {
                Put("Side", tray, Box(new Vector3(0.015f, 0.06f, 0.48f), 0f, 1, 0.6f), dark, new Vector3(side * 0.29f, 0f, 0f));
                Put("Side", tray, Box(new Vector3(0.58f, 0.06f, 0.015f), 0f, 1, 0.6f), dark, new Vector3(0f, 0f, side * 0.24f));
            }
            for (int i = 0; i < 12; i++)
                PickBag(Group("Bag", tray, new Vector3(-0.2f + i % 4 * 0.13f, 0.012f + 0.012f * (i % 2), -0.14f + i / 4 * 0.14f), Random(71, i) * 90f), i);
        }

        static void BuildShirts(Transform things)
        {
            Storage rail = ShelfFactory.Rail(things, Shirts, 0f, 1.7f);
            rail.Fill(0, 15, (at, i) => HangingShirt(at, i / 5, (Random(72, i) - 0.5f) * 14f));
            string[] shown = { "Shirt_Jubilation", "Shirt_Again", "Shirt_LowE" };
            for (int i = 0; i < 3; i++) ShownShirt(things, shown[i], new Vector3(Shirts.x - 0.95f + i * 0.95f, 2.2f, North - 0.03f), 0f);
        }

        static void BuildLights(Transform things)
        {
            HangingLamp(things, new Vector3(-2.6f, 2.5f, -2.0f), Height, 2.1f, true, 9f);
            HangingLamp(things, new Vector3(2.9f, 2.45f, -2.4f), Height, 1.8f, false, 9f);
            HangingLamp(things, new Vector3(-2.9f, 2.5f, 3.6f), Height, 1.8f, false, 9f);
            HangingLamp(things, new Vector3(3.2f, 2.5f, 2.9f), Height, 1.8f, false, 9f);
            // What the club across the street sends through the curtain.
            Flicker(Lamp("Neon through the curtain", things, new Vector3(1.2f, 1.5f, Street + 0.7f), new Color(1f, 0.28f, 0.16f), 1.1f, 3.5f), null, 0.1f, 7f, 0.15f);
        }

        public static void BuildSpots(Transform spots)
        {
            Read(spots, new Vector3(BoardX, 1.7f, Street + 0.15f), new Vector3(1.3f, 1.7f, 0.5f), "read who's looking for a band", "Everybody on it plays guitar. The board doesn't work yet. Coming soon.");
            Read(spots, new Vector3(-East + 0.2f, 1.5f, HookZ(0)), new Vector3(0.6f, 1.6f, 0.7f), "look at the empty hook", "Five guitars, hung with a ruler. The sixth hook is empty, and polished.");
            Read(spots, new Vector3(-East + 0.2f, 2.0f, 2.6f), new Vector3(0.6f, 0.8f, 0.9f), "read the sign", "No stairway. The real one is behind you, and it's allowed.");
            Read(spots, new Vector3(-3.9f, 0.8f, 5.3f), new Vector3(0.6f, 1.2f, 0.6f), "try the guitar", "It's in tune. Somebody here can't sleep otherwise.");
            Read(spots, new Vector3(East - 0.2f, 1.75f, Counter.z), new Vector3(0.5f, 1.4f, 1.1f), "look for strings", "Every low E is gone. Everybody breaks the same string first.");
            Read(spots, Counter + new Vector3(0f, 1.15f, -0.75f), new Vector3(0.6f, 0.5f, 0.5f), "look at the scales", "A feather on one side, a guitar pick on the other. It's level.");
            Read(spots, Counter + new Vector3(-0.1f, 1.0f, 0f), new Vector3(0.36f, 0.16f, 0.3f), "ring the bell", "Sammie looks at the bell. Then at you. Then rings it back.");
            Read(spots, Counter + new Vector3(0f, 1.15f, 0.65f), new Vector3(0.5f, 0.5f, 0.4f), "wind the metronome", "Already wound. It's waiting for you, not the other way around.");
            Read(spots, new Vector3(DoorX, 0.1f, Street + 0.95f), new Vector3(1.1f, 0.3f, 0.7f), "look at the doormat", "A dragon, worn flat. Everybody wipes their boots on it.");
            Read(spots, new Vector3(-0.95f, 1.5f, Street + 0.1f), new Vector3(0.6f, 0.8f, 0.5f), "read the flyer", "One strip is torn off. The rest have been waiting a while.");
            Read(spots, Goods + new Vector3(-0.3f, 1.2f, 0f), new Vector3(0.4f, 0.5f, 2.3f), "look at the pedals", "GRIND, SWARM, CAVE. One is just called NO. It works.");
            Read(spots, Goods + new Vector3(0.3f, 1.2f, 0f), new Vector3(0.4f, 0.5f, 2.3f), "look at the gadgets", "Tuners, E-bows, capos. All the things that make you feel like you've practised.");
            Read(spots, Boxes + new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 1.1f, 2.1f), "look along the shelf", "Straps on the bottom, strings in the middle, noise on top.");
            Read(spots, new Vector3(East - 0.2f, 1.4f, Shelves.z), new Vector3(0.5f, 1.7f, 3.2f), "look at the wall", "Four shelves of things that will be in your pocket when you need them. No, they won't.");
            Read(spots, Desk + new Vector3(0.4f, 1.0f, 0f), new Vector3(0.7f, 0.4f, 0.7f), "look in the jars", "Whammy bars, like candy sticks. Nobody has ever kept one longer than a week.");
            Read(spots, Desk + new Vector3(-0.4f, 0.95f, 0f), new Vector3(0.7f, 0.3f, 0.7f), "look at the pick bags", "Twelve picks to a bag. By Sunday it's one, and it's under the fridge.");
            Read(spots, Shirts + new Vector3(0f, 1.3f, 0.4f), new Vector3(2.8f, 2.6f, 1.4f), "look at the shirts", "Store shirts. One size: Mike's.");
        }
    }
}
