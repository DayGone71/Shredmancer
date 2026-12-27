using Shredmancer.Characters;
using Shredmancer.Gear;
using Shredmancer.Store;
using Shredmancer.Windmill;
using UnityEngine;
using UnityEngine.Rendering;
using static Shredmancer.EditorTools.Jubilation;
using static Shredmancer.EditorTools.MusicStoreKit;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.StoreGoods;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // Everything behind and around the shop: the lobby, the hall, the four rooms, the workshop and the basement.
    public static class MusicStoreRooms
    {
        static Material Dark => Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
        static Material Pale => Surface("Pale Wood", "WoodPale", Color.white, 0.15f);
        static Material Black => Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
        static Material Steel => Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f);
        static Material Brass => Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f);
        static Material White => Surface("White Enamel", "Enamel", new Color(0.86f, 0.84f, 0.76f), 0.45f);

        // turn as with Pin: 0 = seen from -Z, 180 = from +Z, 90 = on a wall towards +X, -90 = towards -X.
        public static void DoorPlate(Transform look, string picture, Vector3 middle, float turn)
        {
            Transform plate = Group(picture, look, middle, turn);
            Put("Board", plate, Box(new Vector3(0.96f, 0.30f, 0.02f), 0f, 910, 0.8f), Dark, new Vector3(0f, -0.15f, 0.002f));
            Pin(picture, plate, 0.94f, 0.282f, new Vector3(0f, 0f, -0.0095f), 0f);
        }

        static void Rug(Transform look, string name, Color colour, Vector3 place, float wide, float deep) =>
            Put("Rug", look, Box(new Vector3(wide, 0.012f, deep), 0f, 990, 0.9f), Surface(name, "Cloth", colour, 0.05f), place);

        // A sign on a wooden easel: the room is here, what happens in it isn't yet.
        static void Easel(Transform look, string picture, Vector3 place, float turn)
        {
            Transform easel = Group("Easel", look, place, turn);
            foreach (float side in new[] { -1f, 1f }) Bar("Leg", easel, Pale, new Vector3(side * 0.34f, 0.01f, 0.16f), new Vector3(side * 0.10f, 1.75f, -0.10f), 0.017f);
            Bar("Leg", easel, Pale, new Vector3(0f, 0.01f, -0.45f), new Vector3(0f, 1.68f, -0.11f), 0.017f);
            Put("Ledge", easel, Box(new Vector3(0.86f, 0.03f, 0.09f), 0f, 1, 0.6f), Pale, new Vector3(0f, 0.86f, 0.06f));
            Transform board = Group("Board", easel, new Vector3(0f, 0.89f, 0.075f));
            board.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Put("Back", board, Box(new Vector3(0.90f, 0.68f, 0.014f), 0f, 1, 0.6f), Dark, Vector3.zero);
            Pin(picture, board, 0.86f, 0.645f, new Vector3(0f, 0.34f, 0.0085f), 180f);
            Block("Easel block", easel, new Vector3(0f, 0.8f, -0.1f), new Vector3(0.7f, 1.6f, 0.5f));
        }

        // ---------- Lobby ----------

        public static void BuildLobby(Transform look)
        {
            Rug(look, "Lobby Rug", new Color(0.24f, 0.27f, 0.15f), new Vector3(0f, 0f, 8.45f), 2.0f, 3.2f);
            // He has stood here so long that you can see it.
            Transform prints = Group("Mike's place", look, MikePlace, 38f);
            NoShadow(Put("Footprints", prints, Sheet(0.62f, 0.62f, 0f, Whole), StoreStencil("Footprints"), new Vector3(0f, 0.005f, 0f), new Vector3(90f, 0f, 0f)));

            Bench(look, new Vector3(-3.15f, 0f, 8.4f), 90f, 2.0f);
            Pin("Poster_Genesis", look, 0.80f, 1.10f, new Vector3(-LobbySide + 0.012f, 1.85f, 8.4f), -90f, 0f, 0.01f);
            Hang("Poster_Skyforge", look, 0.72f, 1.02f, new Vector3(LobbySide - 0.01f, 1.8f, 7.2f), 90f);
            Put("Clock", look, Sheet(0.40f, 0.40f, 0f, Whole), StoreStencil("Clock"), new Vector3(1.9f, 2.3f, LobbyNorth - 0.02f), Vector3.zero);
            DoorPlate(look, "Door_Lobby", new Vector3(0f, 2.46f, LobbyNorth - 0.012f), 0f);

            // An amp nobody told to leave, and a broom that gets used.
            Amp(look, new Vector3(3.1f, 0f, 9.9f), 225f, true);
            Bar("Broom", look, Pale, new Vector3(-3.05f, 0.16f, 10.3f), new Vector3(-3.3f, 1.5f, 10.62f), 0.013f);
            Put("Bristles", look, Box(new Vector3(0.34f, 0.17f, 0.07f), 0.01f, 992, 0.3f), Surface("Bristles", "Cloth", new Color(0.72f, 0.58f, 0.28f), 0.05f), new Vector3(-3.05f, 0f, 10.3f));

            HangingLamp(look, new Vector3(0.4f, 2.55f, 8.4f), Height, 1.7f, true);
            Lamp("Corner light", look, new Vector3(-2.2f, 2.4f, 7.3f), new Color(1f, 0.80f, 0.54f), 0.6f, 5f);
        }

        static void Bench(Transform look, Vector3 place, float turn, float width)
        {
            Transform bench = Group("Waiting bench", look, place, turn);
            Put("Seat", bench, Box(new Vector3(width, 0.05f, 0.42f), 0f, 1, 0.8f), Pale, new Vector3(0f, 0.42f, 0f));
            Put("Back", bench, Box(new Vector3(width, 0.22f, 0.03f), 0f, 1, 0.8f), Pale, new Vector3(0f, 0.68f, -0.2f));
            foreach (float side in new[] { -1f, 1f })
            {
                Put("Leg", bench, Box(new Vector3(0.05f, 0.42f, 0.38f), 0f, 1, 0.8f), Dark, new Vector3(side * (width / 2f - 0.15f), 0f, 0f));
                Put("Post", bench, Box(new Vector3(0.05f, 0.9f, 0.03f), 0f, 1, 0.8f), Dark, new Vector3(side * (width / 2f - 0.15f), 0f, -0.225f));
            }
            Block("Bench block", bench, new Vector3(0f, 0.3f, 0f), new Vector3(width, 0.6f, 0.45f));
        }

        // ---------- Hall ----------

        public static void BuildHall(Transform look)
        {
            Put("Runner", look, Box(new Vector3(1.1f, 0.012f, 9.6f), 0f, 990, 0.9f), Surface("Lesson Rug", "Cloth", new Color(0.36f, 0.09f, 0.08f), 0.05f), new Vector3(0f, 0f, 16f));
            DoorPlate(look, "Door_Guitar", new Vector3(-HallSide + 0.012f, 2.46f, FirstDoor), -90f);
            DoorPlate(look, "Door_Bass", new Vector3(HallSide - 0.012f, 2.46f, FirstDoor), 90f);
            DoorPlate(look, "Door_Vocals", new Vector3(-HallSide + 0.012f, 2.46f, SecondDoor), -90f);
            DoorPlate(look, "Door_Spare", new Vector3(HallSide - 0.012f, 2.46f, SecondDoor), 90f);
            Pin("Sign_Jubilation", look, 1.7f, 0.531f, new Vector3(0f, 1.9f, HallNorth - 0.012f), 0f);
            Hang("Poster_IronProphet", look, 0.72f, 1.02f, new Vector3(-HallSide + 0.01f, 1.75f, 16f), -90f);
            Hang("Poster_Bonglords", look, 0.72f, 1.02f, new Vector3(HallSide - 0.01f, 1.75f, 16f), 90f);
            HangingLamp(look, new Vector3(0f, 2.7f, 13.4f), Height, 1.2f, false, 6f);
            HangingLamp(look, new Vector3(0f, 2.7f, 18.5f), Height, 1.2f, false, 6f);
        }

        // ---------- The four rooms ----------

        // Where Mike teaches. Two guitars, two amps, two stools, one opinion.
        public static void BuildGuitars(Transform look)
        {
            float x = LessonPlace.x, north = 15.9f;
            Rug(look, "Lesson Rug", new Color(0.36f, 0.09f, 0.08f), new Vector3(x, 0f, LessonPlace.z + 0.1f), 2.6f, 1.9f);
            NoShadow(Put("Footprints", look, Sheet(0.62f, 0.62f, 0f, Whole), StoreStencil("Footprints"), new Vector3(x, 0.005f, 13.25f), new Vector3(90f, 0f, 0f)));
            Board("Board_Rules", look, 1.5f, 1.025f, new Vector3(x - 1.6f, 1.85f, north));
            Board("Board_Owed", look, 0.95f, 0.882f, new Vector3(x + 1.6f, 1.85f, north));
            MusicStoreProps.HangingSign("Sign_Destiny", look, new Vector3(x, 2.72f, 12.2f), 0f, Height);

            Amp(look, new Vector3(x + 1.05f, 0f, 15.35f), 192f, true);
            Amp(look, new Vector3(x - 1.05f, 0f, 15.35f), 168f, true);
            Stool(look, new Vector3(x - 1.45f, 0f, 14.1f), 45f);
            Stool(look, new Vector3(-6.3f, 0f, 11.9f), 10f);
            OnStand(look, GuitarPresets.All[0], new Vector3(-7.0f, 0f, 12.6f), 90f);
            OnStand(look, GuitarPresets.All[1], new Vector3(-7.0f, 0f, 13.6f), 90f);

            // The lesson has the best light in the building.
            Transform lesson = HangingLamp(look, new Vector3(x, 2.85f, 13.4f), Height, 0f);
            Spotlight("Lesson light", lesson, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -2f, 1.25f), new Color(1f, 0.86f, 0.62f), 1.9f, 8f, 105f, true);
            Lamp("Board light", look, new Vector3(x, 2.5f, 15.0f), new Color(1f, 0.80f, 0.55f), 1f, 5.5f);
            Lamp("Door light", look, new Vector3(-3.2f, 2.5f, 12.2f), new Color(1f, 0.80f, 0.55f), 1.1f, 5.5f);
        }

        public static void BuildBasses(Transform look)
        {
            Rug(look, "Bass Rug", new Color(0.12f, 0.17f, 0.26f), new Vector3(5.0f, 0f, 13.4f), 2.6f, 3.0f);
            Stack(look, new Vector3(7.12f, 0f, 12.5f), -90f, 1000);
            Stack(look, new Vector3(7.12f, 0f, 14.3f), -90f, 1003);
            OnStand(look, GuitarPresets.Bass, new Vector3(6.4f, 0f, 11.35f), -20f);
            OnStand(look, GuitarPresets.Bass, new Vector3(6.4f, 0f, 15.45f), 200f);
            Stool(look, new Vector3(5.3f, 0f, 12.6f), 0f);
            Stool(look, new Vector3(5.3f, 0f, 14.2f), 30f);
            MusicStand(look, new Vector3(4.3f, 0f, 13.4f), 90f);
            Easel(look, "Sign_BassSoon", new Vector3(3.4f, 0f, 15.1f), 205f);
            Hang("Poster_FourfoldFury", look, 0.78f, 1.1f, new Vector3(3.6f, 1.75f, HallSouth + 0.01f), 180f);
            HangingLamp(look, new Vector3(4.4f, 2.55f, 13.4f), Height, 1.6f, true);
        }

        // Egg cartons up to the ceiling, so the neighbours only hear the good notes.
        public static void BuildVocals(Transform look)
        {
            Material foam = Surface("Vocal Foam", "EggCarton", new Color(0.36f, 0.35f, 0.40f), 0.05f);
            const float bottom = 0.55f, high = 2.2f;
            Put("Foam", look, Sheet(5.4f, high, 0f, VenueSetup.Tiles(5.4f, high, 1.1f)), foam, new Vector3(-4.4f, bottom + high / 2f, HallNorth - 0.02f));
            Put("Foam", look, Sheet(4.3f, high, 0f, VenueSetup.Tiles(4.3f, high, 1.1f)), foam, new Vector3(-RoomOut + 0.02f, bottom + high / 2f, 18.55f), new Vector3(0f, -90f, 0f));

            Rug(look, "Vocal Rug", new Color(0.30f, 0.13f, 0.28f), new Vector3(-5.2f, 0f, 18.6f), 2.6f, 2.8f);
            foreach (float z in new[] { 17.8f, 19.4f })
            {
                MicStandModel stand = GearFactory.MicStand(1.5f);
                Transform mic = Still(stand, look);
                mic.localPosition = new Vector3(-5.6f, 0f, z);
                mic.localRotation = Quaternion.Euler(0f, 90f, 0f);
                Object.DestroyImmediate(stand);
                Block("Mic block", look, new Vector3(-5.6f, 0.75f, z), new Vector3(0.2f, 1.5f, 0.2f));
            }
            // One speaker, one glass of water.
            Transform monitor = Group("Speaker", look, new Vector3(-6.95f, 0f, 20.5f), 130f);
            Put("Box", monitor, Box(new Vector3(0.6f, 1.0f, 0.5f), 0f, 1010, 0.6f), Surface("Stack Tolex", "Cloth", new Color(0.13f, 0.12f, 0.13f), 0.35f), Vector3.zero);
            Put("Front", monitor, Sheet(0.56f, 0.96f, 0f, Whole), Print("PaBox", 0.05f), new Vector3(0f, 0.5f, 0.252f), new Vector3(0f, 180f, 0f));
            Block("Speaker block", monitor, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 1f, 0.5f));
            Stool(look, new Vector3(-6.7f, 0f, 18.6f), 0f);
            Put("Water", look, Turned(new[] { new Vector2(0.03f, 0f), new Vector2(0.036f, 0.12f), new Vector2(0.03f, 0.10f), new Vector2(0f, 0.10f) }, 12, 0f, 1), Plain("Jar Glass", new Color(0.50f, 0.58f, 0.55f), 0.9f), new Vector3(-6.7f, 0.57f, 18.6f));
            Easel(look, "Sign_VocalsSoon", new Vector3(-3.6f, 0f, 20.2f), 160f);
            HangingLamp(look, new Vector3(-4.4f, 2.55f, 18.5f), Height, 1.6f, true);
        }

        // Nobody knows yet. Two stools, two empty stands, and it isn't going to be drums.
        public static void BuildSpare(Transform look)
        {
            foreach (float z in new[] { 17.7f, 19.4f })
            {
                Stool(look, new Vector3(5.4f, 0f, z), z * 30f);
                MusicStand(look, new Vector3(4.6f, 0f, z), 90f);
            }
            Easel(look, "Sign_SpareSoon", new Vector3(6.4f, 0f, 18.55f), -90f);
            // Something under a sheet. It's probably chairs.
            Material sheet = Surface("Dust Sheet", "Cloth", new Color(0.72f, 0.69f, 0.62f), 0.03f);
            Put("Dust sheet", look, Cushion(new Vector3(1.5f, 1.15f, 0.95f), 3f, 0.12f, 1020, 0.9f), sheet, new Vector3(6.5f, 0f, 20.35f), new Vector3(0f, 8f, 0f), true);
            Put("Dust sheet", look, Cushion(new Vector3(0.8f, 0.7f, 0.8f), 2.6f, 0.12f, 1021, 0.9f), sheet, new Vector3(5.2f, 0f, 20.5f), new Vector3(0f, -12f, 0f), true);
            for (int i = 0; i < 3; i++)
                Put("Paint tin", look, Turned(new[] { new Vector2(0.085f, 0f), new Vector2(0.085f, 0.18f), new Vector2(0.075f, 0.18f), new Vector2(0.075f, 0.165f), new Vector2(0f, 0.165f) }, 16, 0f, 1), i == 1 ? Surface("Olive Shade", "Enamel", new Color(0.30f, 0.33f, 0.17f), 0.5f) : Steel, new Vector3(2.0f + i * 0.24f, 0f, 20.7f - i % 2 * 0.15f));
            BareBulb(look, new Vector3(4.4f, 2.5f, 18.55f), Height, new Color(1f, 0.82f, 0.58f), 1.6f, 7.5f, true);
        }

        // A chalkboard on the teaching wall.
        static void Board(string picture, Transform things, float width, float height, Vector3 middle)
        {
            Put("Frame", things, Box(new Vector3(width + 0.1f, height + 0.1f, 0.03f), 0f, 995, 0.8f), Dark, middle + new Vector3(0f, -height / 2f - 0.05f, -0.015f));
            Pin(picture, things, width, height, middle + new Vector3(0f, 0f, -0.033f), 0f);
            Put("Ledge", things, Box(new Vector3(width + 0.1f, 0.02f, 0.09f), 0f, 996, 0.8f), Dark, middle + new Vector3(0f, -height / 2f - 0.05f, -0.07f));
            Put("Chalk", things, Box(new Vector3(0.07f, 0.012f, 0.012f), 0f, 997, 0.5f), White, middle + new Vector3(width * 0.2f, -height / 2f - 0.03f, -0.08f));
        }

        // ---------- Upstairs ----------

        static readonly Vector3 BigTable = new Vector3(1.6f, 0f, 2.6f), DocsBench = new Vector3(4.2f, 0f, -0.62f);

        // The point of this room is the table.
        public static void BuildWorkshop(Transform look)
        {
            Storage table = ShelfFactory.Table(look, BigTable, 0f, new Vector3(3.2f, 0.92f, 1.3f));
            Transform top = Group("On the table", table.root, new Vector3(0f, 0.92f, 0f));
            Put("Mat", top, Box(new Vector3(1.5f, 0.01f, 0.72f), 0f, 1, 0.6f), Surface("Olive Cloth", "Cloth", new Color(0.30f, 0.33f, 0.18f), 0.05f), new Vector3(-0.35f, 0f, 0f));
            GuitarModel guitar = GearFactory.Guitar(GuitarPresets.All[2]);
            Transform patient = Still(guitar, top);
            patient.localPosition = new Vector3(-0.05f, 0.05f, 0f);
            patient.localRotation = Quaternion.Euler(-90f, 0f, 0f); // on its back
            Object.DestroyImmediate(guitar);
            // What came out of the last one: two pickups, a neck plate, a coffee.
            for (int i = 0; i < 3; i++) Put("Pickup", top, Box(new Vector3(0.09f, 0.02f, 0.04f), 0f, 1, 0.4f), i == 1 ? White : Black, new Vector3(0.75f + i * 0.13f, 0f, 0.25f - i * 0.05f), new Vector3(0f, i * 25f, 0f));
            Put("Plate", top, Box(new Vector3(0.07f, 0.004f, 0.05f), 0f, 1, 0.4f), Steel, new Vector3(0.8f, 0f, -0.1f), new Vector3(0f, 12f, 0f));
            Put("Mug", top, Turned(new[] { new Vector2(0.036f, 0f), new Vector2(0.04f, 0.09f), new Vector2(0.035f, 0.09f), new Vector2(0.034f, 0.07f), new Vector2(0f, 0.07f) }, 14, 0f, 1), White, new Vector3(1.35f, 0f, -0.4f));
            CableCoil(Group("Cable", top, new Vector3(1.2f, 0f, 0.3f)), 0, true);
            for (int i = 0; i < 4; i++)
                Bar("Screwdriver", top, i % 2 == 0 ? Brass : Steel, new Vector3(0.62f + i * 0.05f, 0.008f, -0.45f), new Vector3(0.64f + i * 0.05f, 0.008f, -0.27f), 0.006f);
            Block("Mat block", top, new Vector3(-0.3f, 0.05f, 0f), new Vector3(1.4f, 0.1f, 0.6f));

            // Tools on the far wall.
            const float pegWidth = 3.4f, pegHeight = 1.25f;
            Transform pegs = Group("Tool wall", look, new Vector3(BigTable.x, 1.62f, North), 180f);
            Put("Pegboard", pegs, Sheet(pegWidth, pegHeight, 0f, VenueSetup.Tiles(pegWidth, pegHeight, 0.5f)), StorePrint("PegBoard", 0.15f), new Vector3(0f, 0f, 0.02f), new Vector3(0f, 180f, 0f));
            foreach (float side in new[] { -1f, 1f }) Put("Edge", pegs, Box(new Vector3(pegWidth + 0.08f, 0.04f, 0.04f), 0f, 1, 0.8f), Dark, new Vector3(0f, side * pegHeight / 2f - 0.02f, 0.02f));
            for (int i = 0; i < 8; i++) Spanner(pegs, new Vector3(-1.5f + i * 0.13f, 0.45f, 0.035f), 0.16f + i * 0.02f);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.32f + i * 0.13f;
                Bar("Blade", pegs, Steel, new Vector3(x, 0.10f, 0.04f), new Vector3(x, 0.30f, 0.04f), 0.005f);
                Bar("Handle", pegs, i % 2 == 0 ? Plain("Tool Red", new Color(0.62f, 0.10f, 0.08f), 0.5f) : Plain("Tool Yellow", new Color(0.80f, 0.60f, 0.12f), 0.5f), new Vector3(x, 0.30f, 0.04f), new Vector3(x, 0.42f, 0.04f), 0.014f);
            }
            for (int i = 0; i < 3; i++) CableCoil(Group("Cable", pegs, new Vector3(-1.4f + i * 0.28f, -0.10f, 0.035f)), i, false);
            Saw(pegs, new Vector3(0.9f, 0.32f, 0.04f));
            Saw(pegs, new Vector3(0.9f, 0.02f, 0.04f));
            GuitarModel unfinished = GearFactory.Guitar(GuitarPresets.All[1]);
            Transform hanging = Still(unfinished, look);
            hanging.localPosition = new Vector3(WorkshopWestWall, 2.35f + unfinished.NutX, 1.2f);
            hanging.localRotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, -90f);
            Object.DestroyImmediate(unfinished);

            Storage parts = ShelfFactory.Wall(look, new Vector3(-1.5f, 0f, 3.6f), 90f, 2.4f, 0.9f, 3);
            parts.Fill(0, 6, (at, i) => Box(at, Boxed.Strings, 200 + i));
            parts.Fill(1, 6, (at, i) => PickBag(at, i));
            parts.Fill(2, 7, (at, i) => Pedal(at, i * 5));

            BuildBench(Group("Repair bench", look, DocsBench, 0f));
            Easel(look, "Sign_WorkshopSoon", new Vector3(4.6f, 0f, 3.1f), 15f);
            Pin("Sign_Break", look, 0.6f, 0.3f, new Vector3(0.4f, 1.8f, -0.988f), 180f, -1f);

            foreach (float side in new[] { -0.8f, 0.8f }) HangingLamp(look, new Vector3(BigTable.x + side, 2.1f, BigTable.z), WorkshopHeight, 1.05f, side > 0f);
            Lamp("Bench light", look, new Vector3(3.6f, 2.4f, 0.8f), new Color(1f, 0.82f, 0.6f), 0.7f, 4.5f);
        }

        const float WorkshopWestWall = -1.42f;

        static void Spanner(Transform wall, Vector3 top, float length)
        {
            Bar("Spanner", wall, Steel, top, top + Vector3.down * length, 0.007f);
            foreach (float end in new[] { 0f, 1f }) Put("Jaw", wall, Cushion(new Vector3(0.034f, 0.034f, 0.012f), 1.5f, 0f, 1, 0.4f), Steel, top + Vector3.down * (length * end + 0.017f));
        }

        static void Saw(Transform wall, Vector3 place)
        {
            Put("Blade", wall, Box(new Vector3(0.42f, 0.09f, 0.004f), 0f, 1, 0.4f), Steel, place);
            Put("Handle", wall, Cushion(new Vector3(0.12f, 0.13f, 0.03f), 2.5f, 0f, 1, 0.4f), Dark, place + new Vector3(-0.26f, -0.02f, 0f));
        }

        // Back from Doc.
        public static void BuildBench(Transform bench)
        {
            Put("Top", bench, Box(new Vector3(1.4f, 0.06f, 0.62f), 0.005f, 960, 0.8f), Pale, new Vector3(0f, 0.82f, 0f));
            foreach (float x in new[] { -0.62f, 0.62f })
            foreach (float z in new[] { -0.24f, 0.24f })
                Put("Leg", bench, Box(new Vector3(0.07f, 0.82f, 0.07f), 0.003f, 961, 0.6f), Dark, new Vector3(x, 0f, z));
            Put("Shelf", bench, Box(new Vector3(1.3f, 0.03f, 0.54f), 0.004f, 962, 0.8f), Pale, new Vector3(0f, 0.25f, 0f));
            Block("Block", bench, new Vector3(0f, 0.44f, 0f), new Vector3(1.4f, 0.88f, 0.62f));
            Put("Cloth", bench, Box(new Vector3(1.25f, 0.012f, 0.42f), 0.004f, 963, 0.6f), Surface("Olive Cloth", "Cloth", new Color(0.30f, 0.33f, 0.18f), 0.05f), new Vector3(0f, 0.88f, 0f));

            GuitarModel guitar = GearFactory.Guitar(GuitarPresets.All[0]);
            Transform patient = Still(guitar, bench);
            patient.localPosition = new Vector3(0.28f, 0.92f, 0f);
            patient.localRotation = Quaternion.Euler(-90f, 0f, 0f); // on its back
            Object.DestroyImmediate(guitar);
            Lay("Tag_Doc", bench, 0.12f, 0.18f, new Vector3(-0.42f, 0.899f, 0.13f), 170f);

            // Polish, a brush, and the boots they're for.
            Put("Polish", bench, Turned(new[] { new Vector2(0.045f, 0f), new Vector2(0.045f, 0.025f), new Vector2(0f, 0.027f) }, 16, 0f, 1), Black, new Vector3(-0.4f, 0.28f, 0.1f));
            Put("Brush", bench, Box(new Vector3(0.17f, 0.045f, 0.055f), 0.004f, 965, 0.5f), Dark, new Vector3(-0.18f, 0.28f, 0.1f));
            Material leather = Plain("Shined Boots", new Color(0.03f, 0.03f, 0.035f), 0.92f, 0.1f);
            for (int i = 0; i < 2; i++)
            {
                Transform boot = Group("Boot", bench, new Vector3(0.24f + i * 0.13f, 0.28f, 0.02f));
                Put("Shaft", boot, Cushion(new Vector3(0.1f, 0.27f, 0.12f), 3f, 0.01f, 966, 0.5f), leather, new Vector3(0f, 0.03f, -0.07f));
                Put("Foot", boot, Cushion(new Vector3(0.105f, 0.11f, 0.29f), 2.2f, 0.01f, 967, 0.5f), leather, new Vector3(0f, 0.01f, 0.02f));
                Put("Sole", boot, Box(new Vector3(0.095f, 0.02f, 0.27f), 0f, 968, 0.5f), Black, new Vector3(0f, 0f, 0.01f));
            }
            Put("Clock", bench, Sheet(0.36f, 0.36f, 0f, Whole), StoreStencil("Clock"), new Vector3(0f, 2.25f, -0.385f), new Vector3(0f, 180f, 0f));
        }


        // ---------- Downstairs ----------

        static readonly Vector3 Desks = new Vector3(0f, 0f, 1.35f), LukesChair = new Vector3(2.6f, 0f, 2.3f);
        const float DeskTop = 0.93f, StageEdge = -1.75f;

        // The stage end is at -Z, because the beams of a StageShow always reach towards +Z. The desks look at it.
        public static void BuildBasement(Transform look, Transform spots)
        {
            // A wall for the hair people: 1536 x 1024.
            Pin("WindmillWall", look, 4.5f, 3.0f, new Vector3(0f, 1.6f, Street + 0.015f), 180f);
            Put("Stage", look, Sheet(6.4f, StageEdge - Street, 0f, VenueSetup.Tiles(6.4f, StageEdge - Street, 1.6f)), VenueKit.Painted("Deck", new Color(0.7f, 0.66f, 0.66f), 0.3f, "Basement Deck"), new Vector3(0f, 0.006f, (Street + StageEdge) / 2f), new Vector3(90f, 0f, 0f));
            Put("Tape", look, Box(new Vector3(6.4f, 0.008f, 0.05f), 0f, 1, 0.6f), Plain("Stage Tape", new Color(0.82f, 0.68f, 0.14f), 0.3f), new Vector3(0f, 0f, StageEdge));

            AvRig rig = BuildRig(look);
            foreach (float side in new[] { -1f, 1f })
            {
                Transform pa = Group("PA", look, new Vector3(side * 3.9f, 0f, -4.2f), -side * 24f);
                for (int i = 0; i < 2; i++)
                {
                    Put("Box", pa, Box(new Vector3(0.8f, 1.05f, 0.6f), 0f, 1030 + i, 0.6f), Surface("Stack Tolex", "Cloth", new Color(0.13f, 0.12f, 0.13f), 0.35f), new Vector3(0f, i * 1.06f, 0f));
                    Put("Front", pa, Sheet(0.76f, 1.0f, 0f, Whole), Print("PaBox", 0.05f), new Vector3(0f, i * 1.06f + 0.525f, 0.302f), new Vector3(0f, 180f, 0f));
                }
                Block("PA block", pa, new Vector3(0f, 1.05f, 0f), new Vector3(0.8f, 2.1f, 0.6f));
            }

            // From behind the desks: sound on the left, lights on the right.
            Put("Table", look, Box(new Vector3(3.2f, 0.05f, 0.85f), 0f, 640, 0.9f), Dark, Desks + Vector3.up * (DeskTop - 0.05f), default, true);
            Put("Front panel", look, Box(new Vector3(3.1f, DeskTop - 0.06f, 0.05f), 0f, 641, 0.9f), Dark, Desks + new Vector3(0f, 0f, -0.36f), default, true);
            foreach (float side in new[] { -1f, 1f }) Put("Side panel", look, Box(new Vector3(0.05f, DeskTop - 0.06f, 0.74f), 0f, 643, 0.9f), Dark, Desks + new Vector3(side * 1.55f, 0f, 0f), default, true);
            Desk(look, "MixingDesk", 0.75f, 1.35f);
            Desk(look, "LightDesk", -0.85f, 0.95f);
            Transform note = Group("Note", look, Desks + new Vector3(-0.12f, DeskTop + 0.004f, 0.22f), 6f);
            Put("Note_Faders", note, Sheet(0.2f, 0.133f, 0f, Whole), StorePrint("Note_Faders"), Vector3.zero, new Vector3(90f, 180f, 0f));

            // Luke's corner. He was just here.
            Chair(look, LukesChair, 215f);
            Pin("Sign_Luke", look, 0.60f, 0.75f, new Vector3(3.0f, 1.65f, North - 0.012f), 0f, 1.5f);
            Storage cables = ShelfFactory.Wall(look, new Vector3(-East, 0f, 3.6f), 90f, 2.6f, 0.7f, 4);
            cables.Fill(0, 6, (at, i) => CableCoil(at, i, true));
            cables.Fill(1, 6, (at, i) => Box(at, Boxed.Mic, 220 + i));
            cables.Fill(2, 6, (at, i) => CableCoil(at, i + 2, true));
            cables.Fill(3, 5, (at, i) => Box(at, Boxed.Cable, 230 + i));
            for (int i = 0; i < 3; i++) Case(look, new Vector3(-4.7f + i * 0.15f, i * 0.42f, -0.4f), 6f * i);
            Case(look, new Vector3(4.75f, 0f, 0.4f), 82f);
            Rug(look, "Luke's Rug", new Color(0.16f, 0.13f, 0.24f), new Vector3(0.9f, 0f, 2.7f), 3.6f, 1.5f);
            Hang("Poster_IronProphet", look, 0.78f, 1.1f, new Vector3(-East + 0.01f, 1.8f, 0.6f), -90f);

            // The rig dims these two when the show starts.
            rig.roomLights = new[]
            {
                HangingLamp(look, new Vector3(-0.2f, 2.5f, 2.6f), Height, 2.1f, false, 9f).GetComponentInChildren<Light>(),
                HangingLamp(look, new Vector3(-3.4f, 2.5f, 0.6f), Height, 1.8f, false, 9f).GetComponentInChildren<Light>(),
                HangingLamp(look, new Vector3(3.6f, 2.5f, 3.6f), Height, 1.8f, false, 9f).GetComponentInChildren<Light>(),
            };

            Control(spots, rig, AvSpot.Control.Look, new Vector3(-1.08f, 0f, 0f), 0.42f);
            Control(spots, rig, AvSpot.Control.Lights, new Vector3(-0.62f, 0f, 0f), 0.42f);
            Control(spots, rig, AvSpot.Control.Smoke, new Vector3(0.38f, 0f, 0f), 0.6f);
            Control(spots, rig, AvSpot.Control.Sound, new Vector3(1.08f, 0f, 0f), 0.66f);

            Vector3 down = Vector3.down * Storey;
            var wall = VenueSetup.Spot<WindmillWall>(spots, "Windmill Wall", down + new Vector3(0f, 1.3f, -4.3f), new Vector3(3.6f, 2.4f, 1.4f));
            wall.prompt = "windmill at the wall";
            Group("Windmill Place", spots, down + new Vector3(0f, 0f, -3.15f));
            Transform camera = Group("Windmill Camera", spots, down + new Vector3(0f, 1.45f, 0.7f), 180f);
            camera.localRotation = Quaternion.Euler(5f, 180f, 0f);
        }

        static void Control(Transform spots, AvRig rig, AvSpot.Control what, Vector3 along, float width)
        {
            var spot = VenueSetup.Spot<AvSpot>(spots, "Desk " + what, Desks + along + Vector3.up * (DeskTop + 0.1f - Storey), new Vector3(width, 0.3f, 0.7f));
            spot.rig = rig;
            spot.control = what;
        }

        // Tipped towards whoever stands behind it, at +Z.
        static void Desk(Transform look, string picture, float x, float width)
        {
            Transform desk = Group(picture, look, Desks + new Vector3(x, DeskTop + 0.045f, 0f));
            desk.localRotation = Quaternion.Euler(9f, 0f, 0f);
            Put("Body", desk, Box(new Vector3(width, 0.09f, 0.6f), 0f, 645, 0.6f), Black, Vector3.zero);
            Put("Face", desk, Sheet(width - 0.05f, 0.55f, 0f, Whole), Print(picture, 0.35f), new Vector3(0f, 0.095f, 0f), new Vector3(90f, 180f, 0f));
        }

        static void Chair(Transform look, Vector3 place, float turn)
        {
            Transform chair = Group("Luke's chair", look, place, turn);
            Material cloth = Surface("Office Cloth", "Cloth", new Color(0.18f, 0.19f, 0.24f), 0.05f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 foot = Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.06f, 0.27f);
                Bar("Foot", chair, Black, new Vector3(0f, 0.10f, 0f), foot, 0.016f);
                Put("Wheel", chair, Cushion(Vector3.one * 0.055f, 1f, 0f, 1, 1f), Black, new Vector3(foot.x, 0f, foot.z));
            }
            Bar("Column", chair, Steel, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.45f, 0f), 0.025f);
            Put("Seat", chair, Cushion(new Vector3(0.48f, 0.10f, 0.46f), 3f, 0.03f, 1040, 0.6f), cloth, new Vector3(0f, 0.44f, 0f));
            Bar("Spine", chair, Black, new Vector3(0f, 0.46f, -0.2f), new Vector3(0f, 0.85f, -0.27f), 0.018f);
            Put("Back", chair, Cushion(new Vector3(0.44f, 0.5f, 0.09f), 3f, 0.03f, 1041, 0.6f), cloth, new Vector3(0f, 0.62f, -0.25f), new Vector3(-8f, 0f, 0f));
            Block("Chair block", chair, new Vector3(0f, 0.5f, -0.05f), new Vector3(0.5f, 1f, 0.5f));
        }

        // A flight case, painted Black, with steel corners.
        static void Case(Transform look, Vector3 place, float turn)
        {
            Transform box = Group("Case", look, place, turn);
            Put("Box", box, Box(new Vector3(0.9f, 0.41f, 0.55f), 0f, 1050, 0.6f), Plain("Case Black", new Color(0.09f, 0.09f, 0.10f), 0.35f), Vector3.zero, default, true);
            foreach (float x in new[] { -0.44f, 0.44f })
            foreach (float z in new[] { -0.265f, 0.265f }) Put("Corner", box, Box(new Vector3(0.035f, 0.415f, 0.035f), 0f, 1, 0.4f), Steel, new Vector3(x, 0f, z));
            Put("Edge", box, Box(new Vector3(0.905f, 0.02f, 0.555f), 0f, 1, 0.4f), Steel, new Vector3(0f, 0.27f, 0f));
        }

        // ---------- The rig ----------

        // Two smoke machines, two washes and ten beams on a truss, run by the same StageShow as the windmill stage.
        static AvRig BuildRig(Transform look)
        {
            const float trussY = 2.88f, trussZ = -4.35f;
            Transform root = Group("AV Rig", look, Vector3.zero);
            foreach (float y in new[] { 0f, 0.14f }) Bar("Truss", root, Steel, new Vector3(-3.1f, trussY + y, trussZ), new Vector3(3.1f, trussY + y, trussZ), 0.022f);
            for (int i = 0; i < 24; i++)
                Bar("Strut", root, Steel, new Vector3(-3.0f + i * 0.25f, trussY + (i % 2) * 0.14f, trussZ), new Vector3(-2.75f + i * 0.25f, trussY + (i + 1) % 2 * 0.14f, trussZ), 0.009f);
            foreach (float x in new[] { -2.6f, 0f, 2.6f }) Bar("Hanger", root, Steel, new Vector3(x, trussY + 0.14f, trussZ), new Vector3(x, Height, trussZ), 0.01f);

            var stage = root.gameObject.AddComponent<StageShow>();
            stage.beamLength = 3.5f;
            stage.washIntensity = 3.6f;
            Material smoke = CharacterFactory.Glow("Smoke", "Assets/Stage/SmokePuff.png", false), beam = CharacterFactory.Glow("Light Beam", "Assets/Stage/LightBeam.png", true);
            stage.sides = new StageShow.Side[2];
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -1.45f : 1.45f;
                var side = new StageShow.Side { smoke = new ParticleSystem[1], beams = new LineRenderer[5] };
                Vector3 machine = new Vector3(x * 1.35f, 0f, -4.55f);
                Put("Smoke machine", root, Box(new Vector3(0.28f, 0.2f, 0.36f), 0f, 1060, 0.5f), Black, machine, default, true);
                Put("Nozzle", root, Turned(new[] { new Vector2(0.03f, 0f), new Vector2(0.022f, 0.05f), new Vector2(0f, 0.05f) }, 10, 0f, 1), Steel, machine + Vector3.up * 0.2f);
                side.smoke[0] = WindmillSceneSetup.BuildSmoke(root, machine + Vector3.up * 0.26f, smoke);
                for (int i = 0; i < 5; i++)
                {
                    var from = new Vector3(x + (i - 2) * 0.5f, trussY - 0.12f, trussZ + 0.05f);
                    Put("Lamp head", root, Turned(new[] { new Vector2(0.05f, 0f), new Vector2(0.07f, 0.02f), new Vector2(0.06f, 0.15f), new Vector2(0f, 0.16f) }, 12, 0f, 1), Black, from + new Vector3(0f, 0.02f, -0.05f), new Vector3(-40f, 0f, 0f));
                    side.beams[i] = Beam(root, from, beam);
                }
                side.wash = Spotlight("Wash light", root, new Vector3(x, 2.75f, -2.2f), new Vector3(x * 0.6f, 0.9f, -4.6f), Color.white, 0f, 8f, 80f);
                stage.sides[s] = side;
            }
            stage.leftLight = Spotlight("Left light", root, new Vector3(-3.4f, 2.8f, -1.4f), new Vector3(-0.3f, 1f, -4.2f), Color.white, 1.3f, 9f, 75f);
            stage.rightLight = Spotlight("Right light", root, new Vector3(3.4f, 2.8f, -1.4f), new Vector3(0.3f, 1f, -4.2f), Color.white, 1.3f, 9f, 75f);
            stage.keyLight = Spotlight("Key light", root, new Vector3(0f, 2.9f, -0.6f), new Vector3(0f, 1.1f, -3.8f), new Color(1f, 0.90f, 0.78f), 1.1f, 8f, 80f, true);

            var rig = root.gameObject.AddComponent<AvRig>();
            rig.stage = stage;
            return rig;
        }

        // The light you see in the air. StageShow aims it and switches it on.
        static LineRenderer Beam(Transform root, Vector3 place, Material material)
        {
            var beam = new GameObject("Light beam").AddComponent<LineRenderer>();
            beam.transform.SetParent(root, false);
            beam.transform.localPosition = place;
            beam.sharedMaterial = material;
            beam.positionCount = 24;
            for (int i = 0; i < beam.positionCount; i++) beam.SetPosition(i, beam.transform.position);
            beam.startWidth = 0.07f;
            beam.endWidth = 0.65f;
            beam.shadowCastingMode = ShadowCastingMode.Off;
            beam.receiveShadows = false;
            beam.enabled = false;
            return beam;
        }

        // ---------- What there is to read ----------

        public static void BuildSpots(Transform spots)
        {
            Vector3 up = Vector3.up * Storey, down = Vector3.down * Storey;
            Read(spots, new Vector3(-LobbySide + 0.15f, 1.85f, 8.4f), new Vector3(0.5f, 1.2f, 0.9f), "read the verse", "Genesis 4:21. \"He was the father of all who play the lyre and pipe.\" Somebody underlined \"all\".");
            Read(spots, new Vector3(-3.15f, 0.5f, 8.4f), new Vector3(0.6f, 0.4f, 2f), "sit down", "You think about it. Mike looks at the bench. You stay standing.");
            Read(spots, new Vector3(1.9f, 2.3f, LobbyNorth - 0.1f), new Vector3(0.6f, 0.6f, 0.4f), "look at the clock", "Six o'clock sharp. It's always six o'clock sharp in here.");
            Read(spots, new Vector3(-3.3f, 1.75f, 15.75f), new Vector3(1.1f, 1f, 0.5f), "read the board", "The last line is you. You haven't done anything yet.");
            Read(spots, new Vector3(-6.5f, 1.8f, 15.75f), new Vector3(1.6f, 1.1f, 0.5f), "read the rules", "Four rules. Two of them are the same rule.");
            Read(spots, new Vector3(3.4f, 1.2f, 15.1f), new Vector3(0.9f, 1f, 0.7f), "read the sign", "Bass lessons, coming soon. The basses are ready. They're always ready.");
            Read(spots, new Vector3(-3.6f, 1.2f, 20.2f), new Vector3(0.9f, 1f, 0.7f), "read the sign", "Vocals, coming soon. Until then, scream at your own place.");
            Read(spots, new Vector3(6.4f, 1.2f, 18.55f), new Vector3(0.7f, 1f, 0.9f), "read the sign", "Nobody has decided what this room is. Only what it isn't.");
            Read(spots, new Vector3(6.5f, 0.7f, 20.3f), new Vector3(1.6f, 1f, 1f), "look under the sheet", "Chairs. You knew it was chairs.");
            Read(spots, up + BigTable + new Vector3(0f, 1.0f, 0f), new Vector3(3f, 0.4f, 1.2f), "look at the table", "Setups, repairs, swaps. The patient has no name yet, but it has a scar.");
            Read(spots, up + new Vector3(BigTable.x, 1.62f, North - 0.15f), new Vector3(3.4f, 1.3f, 0.4f), "look at the tools", "Everything hangs in its own outline. Nothing has ever been borrowed.");
            Read(spots, up + new Vector3(4.6f, 1.2f, 3.1f), new Vector3(0.8f, 1f, 0.8f), "read the sign", "The workshop opens later. The table is here first, because it wouldn't fit after.");
            Read(spots, up + DocsBench + new Vector3(0f, 1f, 0f), new Vector3(1.4f, 0.5f, 0.8f), "read the tag", "Fixed. Again. It looks like the same guitar as last time.");
            Read(spots, down + Desks + new Vector3(-0.12f, DeskTop + 0.05f, 0.26f), new Vector3(0.26f, 0.14f, 0.24f), "read Luke's note", "\"One hand each. You have two. Pick.\"");
            Read(spots, down + LukesChair + new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 0.9f, 0.6f), "look at the chair", "Still warm. Luke was here a minute ago.");
            Read(spots, down + new Vector3(3.0f, 1.65f, North - 0.1f), new Vector3(0.7f, 0.9f, 0.4f), "read the sign", "Touch everything that has a knob. Nothing without one. Signed, Luke.");
        }
    }
}
