using System.IO;
using Shredmancer.Gear;
using Shredmancer.Room;
using Shredmancer.Venue;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // Adds the menu item  Shredmancer > Scenes > Create Street Scene.
    // 28th Street at night: the road, the row of fronts on both sides, and their signs and doors. Where every building
    // stands is in CityMap, the streets north of here are in CityStreets, and the buildings there are in CityPieces.
    // The doors themselves work through Scripts/World; this only makes their markers.
    // At the -X end the street stops at Uncle Jay's gate. His house, yard and field are in UncleJaysHouse.
    public static class StreetSetup
    {
        const string ScenePath = "Assets/Scenes/Street.unity", Pictures = "Assets/Street/";

        // Metres. The street runs along X, and the laundromat is at +Z, across from your front door.
        public const float Curb = 3.2f, Front = 5.6f, Step = 0.12f;
        public const float HomeX = 2f; // the middle of your building
        const float End = 17.5f, Far = 31f;
        public const float West = -19.5f; // where the road ends, at the gate

        static Material dark, steel, black, frame, white;
        internal static Material Steel => steel;
        internal static Material Black => black;

        [MenuItem("Shredmancer/Scenes/Create Street Scene")]
        static void CreateScene()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Still playing", "Press Play again to stop, then run this menu item.", "OK");
                return;
            }
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("Text package missing",
                    "Run Window > TextMeshPro > Import TMP Essential Resources first, then this menu item again.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Replace the street scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Build();
            RoomPlayer player = RoomGameplaySetup.BuildPlayer(GameObject.Find("Player Start").transform, RoomGameplaySetup.BuildHud());
            player.eyes.GetComponent<Camera>().clearFlags = CameraClearFlags.Skybox;

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Street] Scene saved to " + ScenePath + ".");
        }

        // Everything except the player.
        public static void Build()
        {
            dark = Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
            steel = Plain("Street Steel", new Color(0.34f, 0.35f, 0.38f), 0.5f, 0.6f);
            black = Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
            frame = Surface("Street Frame", "Enamel", new Color(0.24f, 0.22f, 0.25f), 0.3f);
            white = Surface("Street Paint", "Enamel", new Color(0.66f, 0.64f, 0.58f), 0.15f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.30f, 0.42f);
            RenderSettings.reflectionIntensity = 0.25f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.07f, 0.045f, 0.09f);
            RenderSettings.fogDensity = 0.018f;

            Transform all = new GameObject("The Street").transform;
            Transform spots = Group("Spots", all, Vector3.zero);
            Transform street = Group("Block", all, Vector3.zero); // what's hidden while you're in the back of the house
            Transform ground = Group("Ground", street, Vector3.zero);
            BuildGround(ground);
            BuildSky(Group("Sky", all, Vector3.zero)); // not part of the block, because the yard needs the moon too

            Transform things = Group("On the pavement", street, Vector3.zero);
            BuildPavement(things, spots);
            BuildEnds(Group("Ends", street, Vector3.zero));
            foreach (Transform part in new[] { ground, things }) SceneMerger.Merge(part);

            Group("Player Start", spots, new Vector3(HomeX, Step, -Front + 1.3f), 0f);
            PersonFactory.Refresh(); // for the hair, and for people who are made when the scene opens
            Customers.PutOnStreet(street, spots);

            Transform city = Group("City", all, Vector3.zero); // north of here. It's always drawn: you can see it from Jay's yard
            CityMap.Build(street, city, spots);
            Customers.PutSammie(street, spots); // her place is in the storage yard
            Customers.PutRecruits(street, spots);
            Customers.PutVargothAtWork(city, spots);
            CityStreets.Build(city, spots);

            UncleJaysHouse.Build(Group("Uncle Jay's house", all, Vector3.zero), street, spots);
        }

        // ---------- The ground and the sky ----------

        static void BuildGround(Transform ground)
        {
            const float Long = Far - West, Middle = (Far + West) / 2f;
            Put("Road", ground, Sheet(Long, Curb * 2f, 0f, VenueSetup.Tiles(Long, Curb * 2f, 3.2f)), Painted("Asphalt", Color.white, 0.42f), new Vector3(Middle, 0f, 0f), new Vector3(90f, 0f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                float wide = Front - Curb;
                float z = side * (Curb + wide / 2f);
                if (side < 0) Strip(West, Far);
                else // Bethel Avenue comes out here
                {
                    Strip(West, CityStreets.BethelWest);
                    Strip(CityStreets.BethelEast, Far);
                }

                void Strip(float west, float east)
                {
                    CityStreets.Pave(ground, west, east, z - wide / 2f, z + wide / 2f);
                    CityStreets.KerbX(ground, west, east, side * (Curb + 0.05f), 40);
                }
                Put("Kerb", ground, Box(new Vector3(0.16f, Step + 0.015f, wide), 0.01f, 39, 0.8f), Surface("Kerb", "Concrete", new Color(0.62f, 0.58f, 0.62f), 0.2f), new Vector3(West + 0.08f, 0f, side * (Curb + wide / 2f))); // where the pavement stops
            }
            Block("Road block", ground, new Vector3(Middle, -0.25f, 0f), new Vector3(Long, 0.5f, Curb * 2f));

            for (int i = 0; i < 12; i++)
                Put("Line", ground, Sheet(1.7f, 0.11f, 0f, Whole), white, new Vector3(-15.8f + i * 3.1f, 0.006f, 0.05f * Random(50, i)), new Vector3(90f, 1.5f * (Random(51, i) - 0.5f), 0f));
            for (int i = 0; i < 7; i++) // from your door to the laundromat
                Put("Crossing", ground, Sheet(1.9f, 0.42f, 0f, Whole), white, new Vector3(HomeX, 0.008f, -2.7f + i * 0.9f), new Vector3(90f, 2f * (Random(52, i) - 0.5f), 0f));
            Put("Manhole", ground, Turned(new[] { new Vector2(0.36f, 0f), new Vector2(0.36f, 0.012f), new Vector2(0.3f, 0.018f), new Vector2(0f, 0.018f) }, 22, 0.01f, 60), steel, new Vector3(4.3f, 0f, -1.4f));
        }

        static void BuildSky(Transform sky)
        {
            RenderSettings.skybox = HouseKit.NightSky(); // stars, the moon, and the city all around except where the field is
            NoShadow(Put("East", sky, Sheet(54f, 14f, 0f, new Rect(0f, 0f, 1f, 1f)), Lit("Skyline", Color.white * 0.75f), new Vector3(Far, 5f, 0f), new Vector3(0f, 90f, 0f)));

            Light moon = Lamp("Moonlight", sky, new Vector3(-10f, 20f, 5f), new Color(0.55f, 0.6f, 1f), 0.45f, 10f);
            moon.type = LightType.Directional;
            moon.transform.localRotation = Quaternion.Euler(52f, 118f, 0f);
        }

        // ---------- Buildings ----------

        // A block with a front at z = 0. Its windows start one floor up.
        static void Walls(Transform building, float width, float height, Color tint, int seed, int windows, int floors, int lit, bool back = false)
        {
            const float deep = 8f, tile = 2.4f;
            Material brick = VenueKit.Painted("Brick", tint, 0.16f, "Street Brick " + building.name.Replace("'", ""));
            float middle = height / 2f - Step;
            VenueSetup.Closed(Put("Front", building, Sheet(width, height, 0f, VenueSetup.Tiles(width, height, tile)), brick, new Vector3(0f, middle, 0f)));
            Put("Left side", building, Sheet(deep, height, 0f, VenueSetup.Tiles(deep, height, tile)), brick, new Vector3(-width / 2f, middle, deep / 2f), new Vector3(0f, 90f, 0f));
            Put("Right side", building, Sheet(deep, height, 0f, VenueSetup.Tiles(deep, height, tile)), brick, new Vector3(width / 2f, middle, deep / 2f), new Vector3(0f, -90f, 0f));
            if (back) VenueSetup.Closed(Put("Back", building, Sheet(width, height, 0f, VenueSetup.Tiles(width, height, tile)), brick, new Vector3(0f, middle, deep), new Vector3(0f, 180f, 0f)));
            Block("Building block", building, new Vector3(0f, middle, deep / 2f), new Vector3(width, height, deep));
            Material stone = Surface("Cornice", "Concrete", new Color(0.40f, 0.36f, 0.42f), 0.15f);
            Put("Cornice", building, Box(new Vector3(width + 0.02f, 0.3f, 0.5f), 0.03f, seed + 1, 0.9f), stone, new Vector3(0f, height - 0.35f, 0.05f));
            Put("Ledge", building, Box(new Vector3(width, 0.16f, 0.26f), 0.015f, seed + 2, 0.9f), stone, new Vector3(0f, 3.15f, -0.02f));

            float gap = width / windows;
            for (int floor = 0; floor < floors; floor++)
            for (int i = 0; i < windows; i++)
            {
                int n = floor * windows + i;
                // Bit n of "lit" says whether somebody is home.
                int picture = (lit >> n & 1) == 0 ? 3 : (n + seed) % 3;
                Window(building, new Vector3((i + 0.5f) * gap - width / 2f, 3.75f + floor * 2.7f, 0f), picture, seed + 10 + n);
            }
        }

        internal static void Window(Transform building, Vector3 place, int picture, int seed)
        {
            Transform window = Group("Window", building, place);
            window.localRotation = Quaternion.Euler(0f, 0f, 1.6f * (Random(seed, 1) - 0.5f));
            NoShadow(Put("Glass", window, Sheet(1.05f, 1.55f, 0f, Whole), Lit("Window_" + picture, Color.white * (picture == 3 ? 0.8f : 0.95f)), new Vector3(0f, 0.8f, -0.02f)));
            Put("Sill", window, Box(new Vector3(1.3f, 0.09f, 0.24f), 0.01f, seed, 0.7f), frame, new Vector3(0f, -0.07f, -0.08f));
            Put("Lintel", window, Box(new Vector3(1.25f, 0.13f, 0.12f), 0.01f, seed + 1, 0.7f), frame, new Vector3(0f, 1.57f, -0.04f));
        }

        // A door in a front. The marker is for the game: its +Z points out into the street.
        internal static Transform Door(Transform building, float x, Color tint, string material, int seed, float width = 1f)
        {
            Transform door = Group("Door", building, new Vector3(x, 0f, 0f), 180f);
            Put("Door", door, Sheet(0.96f * width, 2.1f, 0f, Whole), Surface(material, "Door", tint, 0.35f), new Vector3(0f, 1.05f, 0.06f), new Vector3(0f, 180f, 0f));
            for (int side = -1; side <= 1; side += 2)
                Put("Frame", door, Box(new Vector3(0.11f, 2.2f, 0.13f), 0.008f, seed + 1 + side, 0.6f), dark, new Vector3(side * (0.48f * width + 0.05f), 0f, 0.03f));
            Put("Frame", door, Box(new Vector3(0.96f * width + 0.22f, 0.12f, 0.13f), 0.008f, seed + 3, 0.6f), dark, new Vector3(0f, 2.1f, 0.03f));
            Put("Doorstep", door, Box(new Vector3(0.96f * width + 0.3f, 0.05f, 0.4f), 0.01f, seed + 4, 0.8f), Surface("Cornice", "Concrete", new Color(0.40f, 0.36f, 0.42f), 0.15f), new Vector3(0f, 0f, 0.18f));
            Put("Knob", door, Turned(new[] { new Vector2(0.012f, 0f), new Vector2(0.012f, 0.03f), new Vector2(0.03f, 0.045f), new Vector2(0.026f, 0.07f), new Vector2(0f, 0.075f) }, 10, 0f, 1), Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f), new Vector3(-0.38f * width, 1f, 0.06f), new Vector3(90f, 0f, 0f));
            return door;
        }

        internal static void Marker(Transform spots, string name, Transform door)
        {
            Transform marker = Group(name, spots, Vector3.zero);
            marker.SetPositionAndRotation(door.position + door.forward * 0.3f, door.rotation);
        }

        internal static void Read(Transform spots, Transform on, Vector3 local, Vector3 size, string prompt, string line)
        {
            Vector3 turned = Quaternion.Euler(0f, Mathf.Round(on.eulerAngles.y / 90f) * 90f, 0f) * size; // the box is always along X and Z
            var spot = VenueSetup.Spot<ReadSpot>(spots, prompt, on.TransformPoint(local), new Vector3(Mathf.Abs(turned.x), size.y, Mathf.Abs(turned.z)));
            spot.prompt = prompt;
            spot.line = line;
        }

        static readonly Vector3 DoorBox = new Vector3(1.1f, 2.1f, 0.9f), NoteBox = new Vector3(0.6f, 0.7f, 0.5f);

        // Earth, mind, heaven: washing machines, a bookshop nobody mentions, and somebody living on the roof.
        public static void BuildLaundry(Transform laundry, Transform spots)
        {
            const float Height = 8.6f;
            Walls(laundry, 13f, Height, new Color(1.25f, 1.12f, 1.2f), 100, 3, 2, 0b010010, true);

            Put("Window", laundry, Sheet(5.6f, 2.1f, 0f, Whole), Lit("LaundryWindow", Color.white * 0.85f), new Vector3(-2.6f, 1.5f, -0.03f));
            Put("Window sill", laundry, Box(new Vector3(5.9f, 0.12f, 0.3f), 0.012f, 120, 0.7f), frame, new Vector3(-2.6f, 0.34f, -0.08f));
            Transform door = Door(laundry, 1.35f, new Color(0.55f, 0.85f, 0.85f), "Laundry Door", 124);
            Note("Note_Laundry", laundry, 0.42f, 0.56f, new Vector3(2.45f, 1.5f, -0.02f), 2f);
            Read(spots, laundry, new Vector3(1.35f, 1.1f, -0.2f), DoorBox, "try the laundromat", "Locked, but every machine is running. Somebody upstairs turns a page.");
            Read(spots, laundry, new Vector3(2.45f, 1.5f, -0.1f), NoteBox, "read the note", "All three socks are the same sock.");
            Lamp("Light from the machines", laundry, new Vector3(-2.6f, 1.7f, -1.3f), new Color(0.62f, 0.95f, 0.95f), 1.3f, 6f);

            // The same sign you see from your window.
            Transform sign = Put("Neon Sign", laundry, Sheet(3.4f, 1.7f, 0f, Whole), Glowing("Neon Sign", "NeonSign", Color.white * 1.15f), new Vector3(0f, 4.75f, -0.28f), new Vector3(0f, 0f, -1.5f));
            NoShadow(sign);
            Bar("Sign arm", laundry, steel, new Vector3(-1.5f, 5.45f, 0f), new Vector3(-1.5f, 5.45f, -0.27f), 0.025f);
            Bar("Sign arm", laundry, steel, new Vector3(1.5f, 5.4f, 0f), new Vector3(1.5f, 5.4f, -0.27f), 0.025f);
            Flicker(Lamp("Neon light", laundry, new Vector3(0f, 4.4f, -1.6f), new Color(1f, 0.32f, 0.72f), 1.9f, 9f), sign, 0.08f, 9f, 0.3f);

            // The ladder goes all the way up.
            const float x = 5.2f;
            foreach (float side in new[] { -0.24f, 0.24f }) Bar("Rail", laundry, steel, new Vector3(x + side, 0f, -0.42f), new Vector3(x + side, Height + 0.7f, -0.12f), 0.028f);
            for (int i = 0; i < 28; i++)
            {
                float up = (i + 1f) / 29f;
                var rung = new Vector3(x, (Height + 0.7f) * up, Mathf.Lerp(-0.42f, -0.12f, up));
                Bar("Rung", laundry, steel, rung + Vector3.left * 0.24f, rung + new Vector3(0.24f, 0.02f * (Random(130, i) - 0.5f), 0f), 0.016f);
            }
            Read(spots, laundry, new Vector3(x, 1.2f, -0.4f), new Vector3(0.8f, 2f, 0.7f), "climb the ladder", "The first rung is warm. Something on the roof coos. Not tonight.");

            // The roof, as seen from below.
            Transform roof = Group("Roof", laundry, new Vector3(2.7f, Height - Step, 1.6f), -6f);
            Put("Shanty", roof, Box(new Vector3(2.5f, 1.65f, 1.8f), 0.05f, 150, 0.9f), Surface("Shanty", "WoodPale", new Color(0.7f, 0.62f, 0.55f), 0.1f), Vector3.zero);
            Put("Tin roof", roof, Box(new Vector3(2.9f, 0.06f, 2.3f), 0.05f, 151, 0.8f), Surface("Tin", "Enamel", new Color(0.45f, 0.42f, 0.46f), 0.4f, 0.3f), new Vector3(0f, 1.68f, 0f), new Vector3(-7f, 0f, 4f));
            NoShadow(Put("Light", roof, Sheet(0.6f, 0.8f, 0f, Whole), Lit("Window_0", Color.white), new Vector3(-0.4f, 1f, -0.98f)));
            for (int i = 0; i < 6; i++)
                Pigeon(laundry, new Vector3(-4.9f + i * 1.15f + 0.6f * Random(152, i), Height - 0.05f, -0.05f), 360f * Random(153, i), i);
        }

        static void Pigeon(Transform parent, Vector3 place, float turn, int seed)
        {
            Transform pigeon = Group("Pigeon", parent, place, turn);
            Material feathers = Plain("Pigeon", new Color(0.36f, 0.38f, 0.45f), 0.25f);
            Put("Body", pigeon, Cushion(new Vector3(0.14f, 0.15f, 0.27f), 1f, 0.05f, 160 + seed, 0.3f), feathers, new Vector3(0f, 0.03f, 0f), new Vector3(-14f, 0f, 0f));
            Put("Head", pigeon, Cushion(Vector3.one * 0.085f, 1f, 0.03f, 170 + seed, 0.3f), feathers, new Vector3(0f, 0.17f, 0.11f));
            Put("Beak", pigeon, Cushion(new Vector3(0.02f, 0.02f, 0.05f), 1f, 0f, 1, 0.3f), Plain("Beak", new Color(0.75f, 0.55f, 0.3f), 0.3f), new Vector3(0f, 0.195f, 0.165f));
        }

        public static void BuildHall(Transform hall, Transform spots)
        {
            Walls(hall, 14f, 10.4f, new Color(1.2f, 1.0f, 0.92f), 300, 5, 2, 0, true);
            Transform door = Door(hall, 0f, new Color(0.7f, 0.32f, 0.3f), "Hall Door", 320, 1.9f);
            Marker(spots, "Hall Door", door);

            // A marquee, with a front and two sides.
            Transform marquee = Group("Marquee", hall, new Vector3(0f, 2.75f, 0f));
            Put("Box", marquee, Box(new Vector3(5.6f, 1.85f, 1.3f), 0.01f, 330, 0.9f), Surface("Marquee Box", "Enamel", new Color(0.42f, 0.07f, 0.08f), 0.35f), new Vector3(0f, 0f, -0.65f));
            NoShadow(Put("Letters", marquee, Sheet(5.2f, 1.62f, 0f, Whole), Lit("Marquee", Color.white * 0.8f), new Vector3(0f, 0.93f, -1.32f)));
            Material bulb = Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f));
            for (int i = 0; i < 19; i++)
                if (Random(331, i) > 0.2f) NoShadow(Put("Bulb", marquee, Cushion(Vector3.one * 0.08f, 1f, 0f, 1, 1f), bulb, new Vector3(-2.7f + i * 0.3f, -0.07f, -1.25f)));
            Lamp("Marquee light", hall, new Vector3(0f, 2.4f, -1.5f), new Color(1f, 0.80f, 0.52f), 2.0f, 9f);

            Hang("Poster_Skyforge", hall, 0.78f, 1.1f, new Vector3(-1.9f, 1.55f, -0.015f), 0f, -2f, 0.04f);
            Hang("Poster_IronProphet", hall, 0.78f, 1.1f, new Vector3(1.95f, 1.6f, -0.015f), 0f, 3f, 0.04f);
            // A red thread tied to the door handle. It goes in.
            Material thread = Plain("Red Thread", new Color(0.7f, 0.05f, 0.07f), 0.1f);
            Put("Thread", hall, Cable(new[] { new Vector3(0.72f, 1.02f, -0.14f), new Vector3(0.8f, 0.5f, -0.2f), new Vector3(1.0f, 0.03f, -0.5f), new Vector3(2.4f, 0.015f, -0.9f), new Vector3(4.6f, 0.015f, -0.7f) }, 0.008f), thread, Vector3.zero);
            Read(spots, hall, new Vector3(2.4f, 0.2f, -0.9f), new Vector3(1.2f, 0.5f, 0.6f), "pull the thread", "It's tied to the door. Whoever held the other end let go.");
        }

        public static void BuildHome(Transform home, Transform spots)
        {
            Walls(home, 12f, 9.4f, new Color(1.15f, 1.15f, 1.3f), 400, 5, 2, 0b1000100100, true);
            Transform door = Door(home, 0f, Color.white, "Door", 420);
            Marker(spots, "Home Door", door);
            Put("Canopy", home, Box(new Vector3(1.9f, 0.08f, 0.95f), 0.02f, 425, 0.8f), Surface("Tin", "Enamel", new Color(0.45f, 0.42f, 0.46f), 0.4f, 0.3f), new Vector3(0f, 2.5f, -0.45f), new Vector3(-7f, 0f, 1f));
            NoShadow(Put("Bulb", home, Cushion(Vector3.one * 0.1f, 1f, 0f, 1, 1f), Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f)), new Vector3(0f, 2.33f, -0.35f)));
            Lamp("Door light", home, new Vector3(0f, 2.2f, -0.7f), new Color(1f, 0.76f, 0.48f), 1.3f, 5f);

            // The Coffee Shop was here until it got a building of its own.
            Shutter(home, -3.65f, 3.2f, 440);
            Hang("Poster_SlowEnd", home, 0.78f, 1.1f, new Vector3(-4.3f, 1.4f, -0.1f), 0f, -3f, 0.03f);
            Hang("Poster_Bonglords", home, 0.78f, 1.1f, new Vector3(-3.3f, 1.45f, -0.1f), 0f, 4f, 0.03f);

            for (int i = 0; i < 6; i++)
                Put("Mailbox", home, Box(new Vector3(0.3f, 0.22f, 0.12f), 0.006f, 430 + i, 0.5f), steel, new Vector3(1.15f + i % 3 * 0.33f, 1.1f + i / 3 * 0.26f, -0.06f), new Vector3(0f, 0f, i == 4 ? 5f : 0f));
            Read(spots, home, new Vector3(1.48f, 1.35f, -0.1f), new Vector3(1.1f, 0.7f, 0.5f), "check the mail", "Rent. Power. Rent again. Under it, a grey feather.");
        }

        public static void BuildStore(Transform store, Transform spots)
        {
            Walls(store, 13f, 6.6f, new Color(1.1f, 1.08f, 0.92f), 500, 4, 1, 0b0001, true);
            Transform door = Door(store, -2.2f, new Color(0.5f, 0.38f, 0.25f), "Store Door", 520);
            Marker(spots, "Store Door", door);
            NoShadow(Put("Sign", store, Sheet(4.6f, 1.44f, 0f, Whole), Lit("Sign_MusicStore", Color.white * 0.95f), new Vector3(0.4f, 3.25f, -0.2f), new Vector3(0f, 0f, 0.7f)));
            Note("Note_Store", store, 0.48f, 0.32f, new Vector3(-2.2f, 1.55f, -0.08f), -3f);

            // The shop window.
            Put("Display", store, Box(new Vector3(3.6f, 1.9f, 0.06f), 0f, 530, 0.8f), VenueKit.Painted("Velvet", new Color(0.6f, 0.3f, 0.35f), 0.1f, "Display Cloth"), new Vector3(1.2f, 0.5f, -0.03f));
            foreach (float y in new[] { 0.4f, 2.4f }) Put("Window frame", store, Box(new Vector3(3.9f, 0.12f, 0.42f), 0.012f, 532, 0.7f), dark, new Vector3(1.2f, y, -0.2f), default, true);
            foreach (float x in new[] { -0.7f, 3.1f }) Put("Window frame", store, Box(new Vector3(0.12f, 2.1f, 0.42f), 0.012f, 534, 0.7f), dark, new Vector3(x, 0.4f, -0.2f));
            for (int i = 0; i < 3; i++)
            {
                GuitarModel guitar = GearFactory.Guitar(GuitarPresets.All[i % GuitarPresets.All.Length]);
                guitar.transform.SetParent(store, false);
                guitar.transform.localPosition = new Vector3(0.1f + i * 1.1f, 0.99f, -0.2f);
                guitar.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(0f, 0f, -90f); // neck up
            }
            Lamp("Shop light", store, new Vector3(1.0f, 2.6f, -1.3f), new Color(1f, 0.80f, 0.45f), 1.4f, 5f);
        }

        // Animal Kingdom was here before it got its own lot. Kept free for the Barbershop.
        public static void BuildEmptyShop(Transform shop, Transform spots)
        {
            Walls(shop, 12f, 4.4f, new Color(1.25f, 0.85f, 0.78f), 600, 1, 0, 0, true);
            for (int i = 0; i < 2; i++) Shutter(shop, 1.4f + i * 2.9f, 2.6f, 610 + i * 4);
            Door(shop, -1.3f, new Color(0.5f, 0.42f, 0.40f), "Empty Shop Door", 620);
            Put("For lease", shop, Sheet(1.1f, 0.77f, 0.01f, Whole), Print("Sign_ForLease"), new Vector3(2.85f, 1.55f, -0.13f), new Vector3(0f, 0f, 2f));
            Put("Where the sign was", shop, Sheet(6f, 1.88f, 0f, Whole), Plain("Sign Ghost", new Color(0.13f, 0.09f, 0.09f), 0.05f), new Vector3(0.4f, 3.3f, -0.012f));
            Read(spots, shop, new Vector3(-1.3f, 1.1f, -0.2f), DoorBox, "try the door", "Empty. The floor inside is still greasy."); // CLAUDE WROTE THIS: a placeholder
        }

        // A shop window that's shut.
        static void Shutter(Transform building, float x, float wide, int seed)
        {
            Material tin = Surface("Shutter", "Enamel", new Color(0.36f, 0.36f, 0.40f), 0.3f, 0.2f);
            for (int i = 0; i < 9; i++) Put("Slat", building, Box(new Vector3(wide, 0.19f, 0.07f), 0.006f, seed + i % 3, 0.9f), tin, new Vector3(x, 0.55f + i * 0.2f, -0.04f), new Vector3(7f, 0f, 0f));
            Put("Shutter box", building, Box(new Vector3(wide + 0.2f, 0.3f, 0.26f), 0.01f, seed + 3, 0.9f), frame, new Vector3(x, 2.35f, -0.1f));
        }

        // ---------- Between the buildings and the road ----------

        static void BuildPavement(Transform things, Transform spots)
        {
            Streetlight(things, new Vector3(-6.6f, Step, -Curb - 0.45f), 1f, 700);
            Streetlight(things, new Vector3(7f, Step, Curb + 0.45f), -1f, 710);
            StreetSign(things, "Sign_28th", new Vector3(7f, 2.75f, Curb + 0.45f), 0f);

            // The bus stop. One line, and it comes when it comes.
            var stop = new Vector3(-4.6f, Step, -Curb - 0.4f);
            Bar("Pole", things, steel, stop, stop + Vector3.up * 2.4f, 0.03f);
            Put("Timetable back", things, Box(new Vector3(0.46f, 0.6f, 0.02f), 0.003f, 720, 0.6f), steel, stop + new Vector3(0f, 1.25f, -0.045f));
            Note("Timetable", things, 0.42f, 0.56f, stop + new Vector3(0f, 1.55f, -0.06f), 0f);
            Read(spots, things, stop + new Vector3(0f, 1.5f, 0f), new Vector3(0.7f, 1f, 0.5f), "read the timetable", "There's only one bus on it. It has no return.");
            var bench = new Vector3(-3.1f, Step, -Curb - 0.55f);
            for (int i = 0; i < 3; i++) Put("Plank", things, Box(new Vector3(1.7f, 0.04f, 0.12f), 0.008f, 730 + i, 0.7f), dark, bench + new Vector3(0f, 0.43f, -0.15f + i * 0.15f), default, i == 1);
            foreach (float x in new[] { -0.65f, 0.65f }) Put("Leg", things, Box(new Vector3(0.07f, 0.43f, 0.42f), 0.006f, 735, 0.5f), steel, bench + Vector3.right * x);

            // Cups with crowns on them end up everywhere.
            Material cup = Plain("Plastic Cup", new Color(0.70f, 0.10f, 0.09f), 0.5f);
            for (int i = 0; i < 9; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Put("Cup", things, Turned(new[] { new Vector2(0f, 0.004f), new Vector2(0.03f, 0f), new Vector2(0.042f, 0.11f), new Vector2(0.038f, 0.11f), new Vector2(0.03f, 0.02f), new Vector2(0f, 0.02f) }, 10, 0.05f, 740 + i), cup,
                    new Vector3(-14f + 28f * Random(741, i), 0.04f, side * (Curb - 0.25f - 0.3f * Random(742, i))), new Vector3(90f, 360f * Random(743, i), 0f));
            }
        }

        // reach: which way over the road the arm goes.
        internal static void Streetlight(Transform things, Vector3 foot, float reach, int seed, float turn = 0f, bool shadows = true)
        {
            Transform light = Group("Streetlight", things, foot, turn);
            Put("Post", light, Turned(new[] { new Vector2(0.13f, 0f), new Vector2(0.12f, 0.3f), new Vector2(0.06f, 0.45f), new Vector2(0.045f, 5f), new Vector2(0f, 5.02f) }, 10, 0.02f, seed), steel, Vector3.zero, default, true);
            var head = new Vector3(0f, 5.15f, reach * 1.3f);
            Put("Arm", light, Cable(new[] { new Vector3(0f, 4.9f, 0f), new Vector3(0f, 5.2f, reach * 0.5f), head }, 0.035f), steel, Vector3.zero);
            NoShadow(Put("Lamp", light, Cushion(new Vector3(0.24f, 0.12f, 0.5f), 2f, 0.02f, seed + 1, 0.5f), Glowing("Streetlight Glow", null, new Color(1f, 0.74f, 0.42f)), head + new Vector3(0f, -0.12f, 0f)));
            Light glow = Spotlight("Streetlight glow", light, head + Vector3.down * 0.2f, new Vector3(0f, 0f, reach * 0.9f), new Color(1f, 0.70f, 0.40f), 4.2f, 14f, 132f, shadows);
            glow.shadowStrength = 0.75f;
        }

        // Two-sided, on a post.
        internal static void StreetSign(Transform things, string picture, Vector3 place, float turn)
        {
            Transform sign = Group(picture, things, place, turn);
            Put("Front", sign, Sheet(0.9f, 0.225f, 0f, Whole), Print(picture), new Vector3(0.5f, 0f, -0.012f));
            Put("Back", sign, Sheet(0.9f, 0.225f, 0f, Whole), Print(picture), new Vector3(0.5f, 0f, 0.012f), new Vector3(0f, 180f, 0f));
        }

        // The rest of the city isn't open yet. The other way it's the park, one day.
        static void BuildEnds(Transform ends)
        {
            Material shadow = Plain("Street End", new Color(0.035f, 0.03f, 0.045f), 0.05f);
            Block("End block", ends, new Vector3(End + 0.5f, 2f, 0f), new Vector3(1f, 6f, Front * 2f + 2f));
            for (int z = -1; z <= 1; z += 2)
                Put("Dark building", ends, Box(new Vector3(11f, z > 0 ? 9f : 7f, 8f), 0f, 800, 3f), shadow, new Vector3(End + 8.5f, 0f, z * (Front + 4f)));
            // The way into the park, and what you see of it from here.
            Transform way = Group("Park Gate", ends, new Vector3(End - 0.25f, 0f, 0f), -90f); // +Z comes back into the street
            ParkGate.Build(Group("Gate", way, Vector3.zero, 180f));
            Transform park = Group("Park", ends, Vector3.zero);
            Put("Path", park, Sheet(4f, 15f, 0f, VenueSetup.Tiles(4f, 15f, 2f)), Park.Gravel, new Vector3(End + 7.4f, 0.02f, 0f), new Vector3(90f, 90f, 0f));
            Put("Grass", park, Sheet(12f, 15f, 0f, VenueSetup.Tiles(12f, 15f, 3f)), HouseKit.Paint("Grass", 0.04f, new Color(1.02f, 1.08f, 0.92f), "Park Grass"), new Vector3(End + 7.4f, 0.015f, 0f), new Vector3(90f, 90f, 0f));
            Park.TreesAt(park, new Vector3(20.2f, 0f, -4.1f), new Vector3(21.4f, 0f, 3.7f), new Vector3(24.6f, 0f, -3.3f), new Vector3(25.5f, 0f, 4.2f), new Vector3(28.6f, 0f, -1.2f), new Vector3(29.4f, 0f, 2.2f), new Vector3(28.8f, 0f, -4.4f));
            for (int side = -1; side <= 1; side += 2) // railings from the gate to the houses
            {
                const float From = ParkGate.Half + 0.62f;
                for (float z = From + 0.12f; z < Front + 0.1f; z += 0.19f) Put("Railing", park, Box(new Vector3(0.025f, 1.75f, 0.025f), 0f, 830, 0.5f), steel, new Vector3(End - 0.25f, 0f, side * z));
                foreach (float y in new[] { 0.2f, 1.55f }) Put("Rail", park, Box(new Vector3(0.03f, 0.045f, Front - From), 0f, 831, 0.5f), steel, new Vector3(End - 0.25f, y, side * (From + Front) / 2f));
            }
            SceneMerger.Merge(park);
        }

        // ---------- Pictures from Assets/Street ----------

        internal static void Note(string picture, Transform parent, float width, float height, Vector3 place, float tilt) =>
            Put(picture, parent, Sheet(width, height, 0.02f, Whole), Print(picture), place, new Vector3(0f, 0f, tilt));

        internal static Material Painted(string texture, Color tint, float smoothness)
        {
            Material material = Saved(texture, tint, smoothness);
            material.mainTexture = Picture(texture + "_BaseColor.png", false);
            material.SetTexture("_BumpMap", Picture(texture + "_Normal.png", true));
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        internal static Material Print(string texture)
        {
            Material material = Saved(texture, Color.white, 0.12f);
            material.mainTexture = Picture(texture + ".png", false);
            return material;
        }

        internal static Material Lit(string texture, Color glow)
        {
            Material material = Saved(texture, Color.black, 0.3f);
            material.SetTexture("_EmissionMap", Picture(texture + ".png", false));
            material.SetColor("_EmissionColor", glow);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return material;
        }

        static Material Saved(string name, Color color, float smoothness)
        {
            Directory.CreateDirectory(Pictures + "Materials");
            string path = Pictures + "Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", 0f);
            return material;
        }

        static Texture2D Picture(string file, bool isNormalMap)
        {
            string path = Pictures + file;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Street] Missing picture: " + path);
                return null;
            }
            if (isNormalMap && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
