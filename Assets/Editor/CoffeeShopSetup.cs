using System.IO;
using Shredmancer.Characters;
using Shredmancer.Drinks;
using Shredmancer.Gear;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static Shredmancer.EditorTools.BuildingKit;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // Adds the menu item  Shredmancer > Scenes > Create Coffee Shop Scene. A first pass: one room under your flat, with
    // a counter, three tables and a corner for the open mic. Its front on the street is CoffeeShop.BuildFront, called by
    // StreetSetup. Who serves and what it costs is in Scripts/Drinks/DrinkRules, who sits there in CoffeeGuests.
    public static class CoffeeShopSetup
    {
        const string ScenePath = "Assets/Scenes/CoffeeShop.unity";

        [MenuItem("Shredmancer/Scenes/Create Coffee Shop Scene")]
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
                !EditorUtility.DisplayDialog("Replace the coffee shop scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CoffeeShop.Build();
            RoomGameplaySetup.BuildPlayer(GameObject.Find("Player Start").transform, RoomGameplaySetup.BuildHud());

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Coffee Shop] Scene saved to " + ScenePath + ".");
        }
    }

    // The plan, in metres. The street is at -Z, the counter along the +X wall, the open mic at the back on the left.
    public static class CoffeeShop
    {
        const float Side = 3.3f, Back = 8.5f, Height = 3f, DoorX = 1.9f, SeatTop = 0.46f, TableTop = 0.74f;
        static readonly Vector3 Counter = new Vector3(2.1f, 0f, 4.2f);

        static readonly PictureFolder Coffee = new PictureFolder("Assets/Coffee/");

        static Material Dark => Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
        static Material Teal => Surface("Coffee Teal", "Enamel", new Color(0.13f, 0.30f, 0.28f), 0.3f);
        static Material Black => Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
        static Material Chrome => Plain("Coffee Chrome", new Color(0.72f, 0.72f, 0.74f), 0.75f, 0.7f);
        static Material Brass => Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f);
        static Material China => Plain("Coffee China", new Color(0.86f, 0.82f, 0.74f), 0.6f);
        static Material Glass => Plain("Jar Glass", new Color(0.50f, 0.58f, 0.55f), 0.9f);

        // Everything except the player.
        public static void Build()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.32f, 0.29f);
            RenderSettings.reflectionIntensity = 0.3f;

            Transform shop = new GameObject("Coffee Shop").transform;
            Transform spots = Group("Spots", shop, Vector3.zero);
            Transform room = Group("Room", shop, Vector3.zero);
            BuildShell(room);
            BuildWindow(room);
            Transform counter = Group("Coffee Counter", shop, Counter, -90f); // OrderSpot looks for it by this name
            BuildCounter(counter);
            DrinkRules.Counter order = System.Array.Find(DrinkRules.Counters, c => c.id == "coffee");
            WindmillBody lizzy = CharacterFactory.LizzySparks();
            lizzy.transform.SetParent(shop, false);
            lizzy.transform.SetPositionAndRotation(counter.TransformPoint(order.stands), counter.rotation);
            BuildCounterWall(room);
            BuildOpenMic(room);
            BuildWalls(room);
            BuildLights(room);
            Transform[] seats = BuildTables(room, spots);

            PersonFactory.Refresh(); // for the people who are made when the scene opens
            var guests = new GameObject("Guests").AddComponent<CoffeeGuests>();
            guests.transform.SetParent(shop, false);
            guests.seats = seats;

            Group("Entrance", spots, new Vector3(DoorX, 0f, 0.3f));
            Group("Player Start", spots, new Vector3(DoorX - 0.4f, 0f, 1.4f), -8f);
            BuildSpots(spots);
            SceneMerger.Merge(room);
            SceneMerger.Merge(counter);
        }

        static void BuildShell(Transform room)
        {
            Transform shell = Group("Walls", room, Vector3.zero);
            Material wall = Coffee.Paint("CoffeeWall", 0.2f);
            var middle = new Vector3(0f, 0f, Back / 2f);
            Slab("Floor", shell, -Side, Side, 0f, Back, 0f, Coffee.Paint("CoffeeFloor", 0.55f), 2f, true);
            Slab("Ceiling", shell, -Side, Side, 0f, Back, Height, Surface("Coffee Ceiling", "Ceiling", new Color(0.62f, 0.55f, 0.46f), 0.05f), 3f, false);
            Wall(shell, new Vector3(-Side, 0f, 0f), new Vector3(Side, 0f, 0f), middle, Height, wall, Height, true, new Gap(WindowX, WindowWide, WindowTop, WindowBottom));
            Wall(shell, new Vector3(-Side, 0f, Back), new Vector3(Side, 0f, Back), middle, Height, wall, Height, true);
            Wall(shell, new Vector3(Side, 0f, 0f), new Vector3(Side, 0f, Back), middle, Height, wall, Height, true);
            Wall(shell, new Vector3(-Side, 0f, 0f), new Vector3(-Side, 0f, Back), middle, Height, wall, Height, true);
            for (int i = 0; i < 4; i++)
                Put("Beam", shell, Box(new Vector3(Side * 2f, 0.18f, 0.14f), 0.01f, 1100 + i, 0.9f), Dark, new Vector3(0f, Height - 0.18f, 1.2f + i * 2.05f));

            Door(room, new Vector3(DoorX, 0f, 0f), 0f, new Color(0.35f, 0.62f, 0.58f), "Coffee Door Paint");
            Put("Mat", room, Box(new Vector3(0.95f, 0.014f, 0.6f), 0.003f, 1110, 0.5f), Black, new Vector3(DoorX, 0f, 0.6f));
            Door(room, new Vector3(1.0f, 0f, Back), 180f, new Color(0.52f, 0.40f, 0.30f), "Coffee Restroom Door");
        }

        // Seen from inside. turn 0 = in the wall to the street.
        static void Door(Transform room, Vector3 place, float turn, Color tint, string material)
        {
            Transform door = Group("Door", room, place, turn);
            Put("Door", door, Sheet(0.96f, 2.1f, 0f, Whole), Surface(material, "Door", tint, 0.35f), new Vector3(0f, 1.05f, 0.03f), new Vector3(0f, 180f, 0f));
            foreach (float side in new[] { -0.53f, 0.53f }) Put("Frame", door, Box(new Vector3(0.11f, 2.2f, 0.08f), 0f, 1112, 0.6f), Dark, new Vector3(side, 0f, 0.03f));
            Put("Frame", door, Box(new Vector3(1.17f, 0.12f, 0.08f), 0f, 1113, 0.6f), Dark, new Vector3(0f, 2.1f, 0.03f));
            Put("Knob", door, Turned(new[] { new Vector2(0.012f, 0f), new Vector2(0.012f, 0.03f), new Vector2(0.03f, 0.045f), new Vector2(0.026f, 0.07f), new Vector2(0f, 0.075f) }, 12, 0f, 1), Brass, new Vector3(0.38f, 1f, 0.03f), new Vector3(90f, 0f, 0f));
        }

        // ---------- The window, and the laundromat across the street ----------

        const float WindowX = -1.35f, WindowWide = 2.6f, WindowTop = 2.35f, WindowBottom = 0.8f;

        static void BuildWindow(Transform room)
        {
            Transform window = Group("Window", room, new Vector3(WindowX, 0f, 0f));
            float tall = WindowTop - WindowBottom;
            Put("Sill", window, Box(new Vector3(WindowWide + 0.2f, 0.05f, 0.34f), 0.004f, 1120, 0.7f), Dark, new Vector3(0f, WindowBottom - 0.04f, 0.06f));
            Put("Top", window, Box(new Vector3(WindowWide + 0.2f, 0.1f, 0.16f), 0.004f, 1121, 0.7f), Dark, new Vector3(0f, WindowTop - 0.02f, 0f));
            foreach (float x in new[] { -WindowWide / 2f, 0f, WindowWide / 2f })
                Put("Post", window, Box(new Vector3(x == 0f ? 0.05f : 0.09f, tall, 0.12f), 0.004f, 1122, 0.7f), Dark, new Vector3(x, WindowBottom, 0f));
            // A plant that gets by on what people leave in their cups.
            Transform pot = Group("Plant", window, new Vector3(0.95f, WindowBottom + 0.01f, 0.1f));
            Put("Pot", pot, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.06f, 0f), new Vector2(0.08f, 0.13f), new Vector2(0.07f, 0.13f), new Vector2(0f, 0.11f) }, 14, 0.02f, 1125), Plain("Terracotta", new Color(0.55f, 0.27f, 0.17f), 0.15f), Vector3.zero);
            Material leaf = Plain("Coffee Leaf", new Color(0.19f, 0.30f, 0.12f), 0.3f);
            for (int i = 0; i < 7; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 51f, 0f) * new Vector3(0.10f + 0.05f * Random(1126, i), 0f, 0f), top = way + Vector3.up * (0.30f + 0.12f * Random(1127, i));
                Put("Leaf", pot, Cable(new[] { new Vector3(0f, 0.1f, 0f), way * 0.3f + Vector3.up * 0.28f, top, top + way * 0.7f + Vector3.down * 0.08f }, 0.011f), leaf, Vector3.zero);
            }

            // SkyOverTime knows this material by its name, and turns it into day.
            NoShadow(Put("Street", window, Sheet(9f, 6.75f, 0f, Whole), Glowing("Street At Night", "Night", Color.white), new Vector3(0.6f, 2.1f, -3.2f), new Vector3(0f, 180f, 0f)));
            Flicker(Lamp("Neon through the window", window, new Vector3(-0.2f, 1.7f, 0.5f), new Color(1f, 0.32f, 0.66f), 0.9f, 3.2f), null, 0.08f, 9f, 0.3f);
        }

        // ---------- The counter ----------

        // Made facing +Z, where the customers are. Whoever serves stands at -Z.
        static void BuildCounter(Transform counter)
        {
            Put("Front", counter, Box(new Vector3(3f, 0.98f, 0.48f), 0.004f, 1130, 0.9f), Dark, Vector3.zero, default, true);
            for (int i = 0; i < 6; i++)
                Put("Panel", counter, Box(new Vector3(0.44f, 0.7f, 0.02f), 0.002f, 1131 + i, 0.7f), Teal, new Vector3((i - 2.5f) * 0.49f, 0.14f, 0.24f));
            Put("Top", counter, Box(new Vector3(3.1f, 0.05f, 0.6f), 0.003f, 1137, 1f), Surface("Pale Wood", "WoodPale", Color.white, 0.15f), new Vector3(0f, 0.98f, 0.02f), default, true);
            // Only for whoever works here.
            foreach (float end in new[] { -1f, 1f }) Block("Behind the counter", counter, new Vector3(end * 1.5f, 1f, -0.7f), new Vector3(0.08f, 2f, 1f));
            const float top = 1.03f;

            // The espresso machine. It was a church organ, says the plate.
            Transform machine = Group("Espresso machine", counter, new Vector3(1.0f, top, -0.02f));
            Put("Base", machine, Box(new Vector3(0.72f, 0.07f, 0.44f), 0.003f, 1140, 0.6f), Black, Vector3.zero);
            Put("Back", machine, Box(new Vector3(0.68f, 0.30f, 0.20f), 0.003f, 1141, 0.6f), Chrome, new Vector3(0f, 0.07f, 0.1f));
            Put("Head", machine, Box(new Vector3(0.72f, 0.14f, 0.42f), 0.003f, 1142, 0.6f), Chrome, new Vector3(0f, 0.36f, 0f));
            Put("Band", machine, Box(new Vector3(0.73f, 0.045f, 0.43f), 0.002f, 1143, 0.6f), Plain("Coffee Red", new Color(0.50f, 0.07f, 0.06f), 0.5f), new Vector3(0f, 0.405f, 0f));
            foreach (float x in new[] { -0.17f, 0.17f })
            {
                Put("Group", machine, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.036f, 0f), new Vector2(0.036f, 0.06f), new Vector2(0f, 0.06f) }, 14, 0f, 1), Chrome, new Vector3(x, 0.30f, -0.12f));
                Bar("Handle", machine, Black, new Vector3(x, 0.32f, -0.14f), new Vector3(x + 0.02f, 0.30f, -0.30f), 0.014f);
                Bar("Lever", machine, Brass, new Vector3(x, 0.50f, -0.06f), new Vector3(x, 0.78f, 0.04f), 0.011f);
                Put("Knob", machine, Cushion(Vector3.one * 0.05f, 1f, 0f, 1, 1f), Black, new Vector3(x, 0.76f, 0.045f));
            }
            Bar("Steam", machine, Chrome, new Vector3(-0.32f, 0.36f, -0.15f), new Vector3(-0.36f, 0.12f, -0.21f), 0.008f);
            for (int i = 0; i < 5; i++) Cup(machine, new Vector3(-0.26f + i * 0.13f, 0.50f, 0.13f), 0.8f, i * 70f);
            for (int i = 0; i < 4; i++) // organ pipes, for the steam
                Bar("Pipe", machine, Brass, new Vector3(-0.12f + i * 0.08f, 0.50f, 0.03f), new Vector3(-0.12f + i * 0.08f, 0.74f + 0.07f * i, 0.03f), 0.016f);

            // Yesterday's, under glass.
            Transform cake = Group("Cake", counter, new Vector3(-1.05f, top, 0.04f));
            Put("Stand", cake, Turned(new[] { new Vector2(0.08f, 0f), new Vector2(0.03f, 0.03f), new Vector2(0.03f, 0.09f), new Vector2(0.19f, 0.10f), new Vector2(0.19f, 0.115f), new Vector2(0f, 0.115f) }, 22, 0f, 1), China, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = Quaternion.Euler(0f, 20f + i * 90f, 0f) * new Vector3(0.09f, 0.115f, 0f);
                Put("Muffin", cake, Turned(new[] { new Vector2(0.028f, 0f), new Vector2(0.038f, 0.045f), new Vector2(0.048f, 0.055f), new Vector2(0.036f, 0.085f), new Vector2(0f, 0.095f) }, 12, 0.1f, 1150 + i), Plain(i == 2 ? "Burnt Muffin" : "Muffin", i == 2 ? new Color(0.10f, 0.07f, 0.06f) : new Color(0.50f, 0.30f, 0.14f), 0.15f), at);
            }

            Transform till = Group("Till", counter, new Vector3(-0.55f, top, -0.06f), 180f);
            Put("Drawer", till, Box(new Vector3(0.34f, 0.1f, 0.32f), 0.003f, 1155, 0.5f), Black, Vector3.zero);
            Put("Body", till, Box(new Vector3(0.30f, 0.15f, 0.2f), 0.008f, 1156, 0.5f), Teal, new Vector3(0f, 0.1f, 0.04f));
            for (int i = 0; i < 9; i++)
                Put("Key", till, Cushion(new Vector3(0.034f, 0.02f, 0.034f), 1.5f, 0f, 1, 0.5f), China, new Vector3(-0.05f + i % 3 * 0.05f, 0.13f + i / 3 * 0.04f, -0.065f));

            // Tips go in the jar on the left. Guitar picks go in the one on the right. It's the fuller one.
            for (int j = 0; j < 2; j++)
            {
                Transform jar = Group("Jar", counter, new Vector3(0.30f + j * 0.16f, top, 0.16f));
                Put("Glass", jar, Turned(new[] { new Vector2(0.05f, 0f), new Vector2(0.052f, 0.12f), new Vector2(0.045f, 0.12f), new Vector2(0.043f, 0.03f + 0.05f * j), new Vector2(0f, 0.03f + 0.05f * j) }, 16, 0f, 1), Glass, Vector3.zero);
                for (int i = 0; i < 3 + j * 7; i++)
                    Put(j == 0 ? "Coin" : "Pick", jar, Turned(new[] { new Vector2(0.016f, 0f), new Vector2(0.016f, 0.003f), new Vector2(0f, 0.003f) }, j == 0 ? 10 : 3, 0f, 1), j == 0 ? Brass : Plain(i % 2 == 0 ? "Guitar Pick Orange" : "Guitar Pick Black", i % 2 == 0 ? new Color(0.90f, 0.42f, 0.06f) : new Color(0.07f, 0.07f, 0.08f), 0.6f),
                        new Vector3(0.03f * (Random(1160 + j, i) - 0.5f), 0.032f + 0.05f * j + 0.006f * i, 0.03f * (Random(1162 + j, i) - 0.5f)), new Vector3(20f * Random(1164, i), 360f * Random(1165, i), 12f));
            }
            Cup(counter, new Vector3(-0.2f, top, 0.18f), 1f, 40f);
        }

        // Steps down to the foot of the parent: a cup on its saucer.
        static void Cup(Transform parent, Vector3 place, float size, float turn, bool full = false)
        {
            Transform cup = Group("Cup", parent, place, turn);
            cup.localScale = Vector3.one * size;
            Put("Saucer", cup, Turned(new[] { new Vector2(0.03f, 0f), new Vector2(0.066f, 0.012f), new Vector2(0.062f, 0.014f), new Vector2(0f, 0.006f) }, 16, 0f, 1), China, Vector3.zero);
            Put("Cup", cup, Turned(new[] { new Vector2(0.022f, 0.008f), new Vector2(0.038f, 0.03f), new Vector2(0.042f, 0.075f), new Vector2(0.038f, 0.075f), new Vector2(0.034f, 0.03f), new Vector2(0f, 0.018f) }, 16, 0f, 1), China, Vector3.zero);
            Put("Ear", cup, Cable(new[] { new Vector3(0.038f, 0.064f, 0f), new Vector3(0.066f, 0.058f, 0f), new Vector3(0.062f, 0.034f, 0f), new Vector3(0.036f, 0.03f, 0f) }, 0.005f), China, Vector3.zero);
            if (full) Put("Coffee", cup, Turned(new[] { new Vector2(0.0375f, 0f), new Vector2(0f, 0f) }, 16, 0f, 1), Plain("Coffee", new Color(0.09f, 0.045f, 0.025f), 0.85f), new Vector3(0f, 0.062f, 0f));
        }

        static void BuildCounterWall(Transform room)
        {
            Storage shelves = ShelfFactory.Wall(room, new Vector3(Side, 0f, Counter.z), -90f, 2.6f, 1.42f, 2, 0.36f, 0.2f);
            shelves.Fill(0, 9, (at, i) => Cup(at, Vector3.zero, 1f, 360f * Random(1170, i)), 0f, 0.55f);
            shelves.Fill(0, 4, (at, i) => Bag(at, i), 0.6f, 1f);
            shelves.Fill(1, 10, (at, i) => { if (i % 3 == 2) Cup(at, Vector3.zero, 1.15f, 50f * i); else Bag(at, i + 4); });
            Coffee.Pin("Board_Coffee", room, 1.3f, 0.76f, new Vector3(Side - 0.02f, 2.5f, Counter.z - 1.0f), 90f, 1f);
        }

        // Beans. All the same beans.
        static void Bag(Transform at, int seed)
        {
            Color[] colours = { new Color(0.30f, 0.19f, 0.12f), new Color(0.45f, 0.10f, 0.08f), new Color(0.14f, 0.15f, 0.17f) };
            Put("Bag", at, Cushion(new Vector3(0.12f, 0.20f, 0.08f), 3f, 0.06f, 1180 + seed, 0.4f), Plain("Coffee Bag " + seed % 3, colours[seed % 3], 0.35f), Vector3.zero, new Vector3(0f, 20f * (Random(1181, seed) - 0.5f), 0f));
            Put("Label", at, Box(new Vector3(0.07f, 0.06f, 0.004f), 0f, 1, 0.5f), China, new Vector3(0f, 0.06f, 0.04f));
        }

        // ---------- Tables ----------

        // Gives back the seats, for whoever comes in.
        static Transform[] BuildTables(Transform room, Transform spots)
        {
            Table(room, new Vector3(-1.95f, 0f, 1.35f), 0);
            Table(room, new Vector3(-2.3f, 0f, 4.05f), 1);
            Table(room, new Vector3(-0.45f, 0f, 5.55f), 2);
            return new[]
            {
                Chair(room, spots, new Vector3(-2.7f, 0f, 1.35f), 90f, 0),
                Chair(room, spots, new Vector3(-1.2f, 0f, 1.35f), -90f, 1),
                Chair(room, spots, new Vector3(-2.3f, 0f, 3.3f), 0f, 2),
                Chair(room, spots, new Vector3(-2.3f, 0f, 4.8f), 180f, 3),
                Chair(room, spots, new Vector3(-0.45f, 0f, 4.8f), 0f, 4), // the best one, for an open mic
            };
        }

        static void Table(Transform room, Vector3 place, int seed)
        {
            Transform table = Group("Table", room, place, 25f * seed);
            Put("Leg", table, Turned(new[] { new Vector2(0.2f, 0f), new Vector2(0.19f, 0.025f), new Vector2(0.04f, 0.06f), new Vector2(0.03f, TableTop - 0.04f), new Vector2(0f, TableTop - 0.04f) }, 16, 0.01f, 1190 + seed), Black, Vector3.zero);
            Put("Top", table, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.34f, 0f), new Vector2(0.35f, 0.02f), new Vector2(0.34f, 0.04f), new Vector2(0f, 0.04f) }, 28, 0.004f, 1193 + seed), Dark, new Vector3(0f, TableTop - 0.04f, 0f), new Vector3(0f, 0f, seed == 1 ? 1.2f : 0f)); // this one wobbles
            Block("Table block", table, new Vector3(0f, TableTop / 2f, 0f), new Vector3(0.5f, TableTop, 0.5f));
            Cup(table, new Vector3(0.14f, TableTop, 0.12f), 1f, 100f * seed, true);
            if (seed != 2) Cup(table, new Vector3(-0.15f, TableTop, -0.10f), 1f, 40f + 100f * seed, seed == 0);
            if (seed == 1) // somebody left their lyrics
            {
                Put("Lyric book", table, Box(new Vector3(0.15f, 0.018f, 0.21f), 0f, 1196, 0.5f), Black, new Vector3(0.02f, TableTop, 0.02f), new Vector3(0f, 32f, 0f));
                Bar("Pencil", table, Brass, new Vector3(-0.02f, TableTop + 0.022f, 0.08f), new Vector3(0.09f, TableTop + 0.022f, -0.04f), 0.004f);
            }
        }

        // turn: the way whoever sits there looks.
        static Transform Chair(Transform room, Transform spots, Vector3 place, float turn, int seed)
        {
            Transform chair = Group("Chair", room, place, turn + 9f * (Random(1200, seed) - 0.5f));
            Put("Seat", chair, Turned(new[] { new Vector2(0f, SeatTop - 0.035f), new Vector2(0.2f, SeatTop - 0.035f), new Vector2(0.21f, SeatTop - 0.01f), new Vector2(0.19f, SeatTop), new Vector2(0f, SeatTop - 0.008f) }, 18, 0.01f, 1201 + seed), Dark, Vector3.zero);
            foreach (float x in new[] { -0.15f, 0.15f })
            {
                Bar("Leg", chair, Dark, new Vector3(x * 1.15f, 0f, 0.17f), new Vector3(x, SeatTop - 0.03f, 0.13f), 0.015f);
                Bar("Leg", chair, Dark, new Vector3(x * 1.15f, 0f, -0.21f), new Vector3(x, SeatTop - 0.03f, -0.15f), 0.015f);
            }
            Put("Back", chair, Cable(new[] { new Vector3(-0.17f, SeatTop - 0.03f, -0.15f), new Vector3(-0.18f, 0.78f, -0.22f), new Vector3(-0.09f, 0.90f, -0.24f), new Vector3(0.09f, 0.90f, -0.24f), new Vector3(0.18f, 0.78f, -0.22f), new Vector3(0.17f, SeatTop - 0.03f, -0.15f) }, 0.014f), Dark, Vector3.zero);
            Bar("Slat", chair, Dark, new Vector3(-0.17f, 0.68f, -0.205f), new Vector3(0.17f, 0.68f, -0.205f), 0.012f);
            Block("Chair block", chair, new Vector3(0f, 0.45f, -0.03f), new Vector3(0.38f, 0.9f, 0.38f));
            return Group("Seat " + seed, spots, place + Vector3.up * SeatTop, turn);
        }

        // ---------- The open mic, which doesn't have a night yet ----------

        static void BuildOpenMic(Transform room)
        {
            const float deep = 1.55f, wide = 2.9f, up = 0.15f;
            var middle = new Vector3(-Side + wide / 2f, 0f, Back - deep / 2f);
            Put("Stage", room, Box(new Vector3(wide, up, deep), 0.002f, 1210, 0.8f), Surface("Pale Wood", "WoodPale", Color.white, 0.15f), middle, default, true);
            Put("Edge", room, Box(new Vector3(wide + 0.02f, 0.05f, 0.03f), 0f, 1211, 0.8f), Black, middle + new Vector3(0f, up - 0.045f, -deep / 2f));
            Put("Rug", room, Box(new Vector3(1.7f, 0.012f, 1.1f), 0f, 1212, 0.9f), Surface("Coffee Rug", "Carpet", new Color(0.45f, 0.16f, 0.14f), 0.05f), middle + new Vector3(0f, up, 0f), new Vector3(0f, 4f, 0f));
            MicStandModel stand = GearFactory.MicStand(1.45f);
            Transform mic = StoreGoods.Still(stand, room);
            mic.localPosition = middle + new Vector3(0.05f, up, -0.2f);
            mic.localRotation = Quaternion.Euler(0f, 180f, 0f); // whoever sings looks at the room
            Object.DestroyImmediate(stand);
            StoreGoods.Stool(room, middle + new Vector3(0.05f, up, 0.32f), 15f);
            StoreGoods.Amp(room, new Vector3(-Side + 0.5f, up, Back - 0.45f), 155f, false);
            Coffee.Pin("Board_OpenMic", room, 0.78f, 1.08f, new Vector3(middle.x + 0.55f, 1.62f, Back - 0.02f), 0f, -1.5f);

            // The lamp that's always on, for nobody.
            Spotlight("Open mic light", room, new Vector3(middle.x + 0.1f, Height - 0.3f, Back - 2.6f), middle + new Vector3(0f, 0.9f, 0.2f), new Color(1f, 0.78f, 0.48f), 3.2f, 5f, 48f, true);
            Material bulb = Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f));
            const int bulbs = 9;
            var wire = new Vector3[bulbs + 2];
            for (int i = 0; i < wire.Length; i++)
            {
                float share = i / (bulbs + 1f);
                wire[i] = new Vector3(Mathf.Lerp(-Side + 0.05f, -Side + wide + 0.3f, share), 2.62f - 0.5f * Mathf.Sin(share * Mathf.PI) * 0.55f, Back - 0.08f);
                if (i > 0 && i <= bulbs && i != 6) NoShadow(Put("Bulb", room, Cushion(Vector3.one * 0.055f, 1f, 0f, 1, 1f), bulb, wire[i] + Vector3.down * 0.065f));
            }
            Put("Wire", room, Cable(wire, 0.005f), Black, Vector3.zero);
        }

        static void BuildWalls(Transform room)
        {
            Transform neon = Put("Neon cup", room, Sheet(0.85f, 0.85f, 0f, Whole), Coffee.Lit("Neon_Cup", 1.1f), new Vector3(2.35f, 1.95f, Back - 0.03f));
            NoShadow(neon);
            Put("Neon box", room, Box(new Vector3(0.9f, 0.9f, 0.02f), 0.003f, 1220, 0.8f), Black, new Vector3(2.35f, 1.5f, Back - 0.012f));
            Flicker(Lamp("Neon light", room, new Vector3(2.2f, 1.9f, Back - 0.6f), new Color(1f, 0.55f, 0.22f), 1.1f, 3.5f), neon, 0.06f, 8f, 0.1f);
            Coffee.Pin("Note_Restroom", room, 0.36f, 0.24f, new Vector3(1.0f, 1.5f, Back - 0.045f), 0f, 2f);
            Coffee.Pin("Note_LostFound", room, 0.36f, 0.48f, new Vector3(-Side + 0.02f, 1.55f, 2.6f), -90f, 2f, 0.02f);
            Coffee.Pin("Flyer_Singer", room, 0.42f, 0.56f, new Vector3(0.55f, 1.6f, 0.02f), 180f, -3f, 0.02f);
            Hang("Poster_SlowEnd", room, 0.72f, 1.02f, new Vector3(-Side + 0.02f, 1.75f, 4.05f), -90f, 1f);
            Hang("Poster_VelvetVenom", room, 0.72f, 1.02f, new Vector3(-Side + 0.02f, 1.7f, 5.5f), -90f, -1.5f);
        }

        static void BuildLights(Transform room)
        {
            Jubilation.HangingLamp(room, new Vector3(-1.95f, 2.05f, 1.5f), Height, 1.6f, true, 6.5f);
            Jubilation.HangingLamp(room, new Vector3(-1.6f, 2.1f, 4.6f), Height, 1.5f, false, 6.5f);
            Jubilation.HangingLamp(room, new Vector3(1.75f, 2.2f, 3.3f), Height, 1.5f, false, 6f);
            Jubilation.HangingLamp(room, new Vector3(1.75f, 2.2f, 5.1f), Height, 1.3f, false, 6f);
        }

        // CLAUDE WROTE THESE: all of them are placeholders
        static void BuildSpots(Transform spots)
        {
            Jubilation.Read(spots, new Vector3(1.75f, 1.35f, 5.2f), new Vector3(0.5f, 0.7f, 0.8f), "look at the machine", "It used to be a church organ. On a good morning it still does the last chord.");
            Jubilation.Read(spots, new Vector3(1.85f, 1.2f, 3.15f), new Vector3(0.5f, 0.4f, 0.5f), "look at the muffins", "Three muffins and a warning.");
            Jubilation.Read(spots, new Vector3(1.86f, 1.1f, 4.58f), new Vector3(0.3f, 0.3f, 0.36f), "look in the jars", "One for tips, one for guitar picks. The picks are winning.");
            Jubilation.Read(spots, new Vector3(-1.85f, 1.2f, Back - 0.95f), new Vector3(0.7f, 1.6f, 0.4f), "tap the microphone", "It's on. It's always on. Somewhere behind the counter, somebody stops humming.");
            Jubilation.Read(spots, new Vector3(-1.3f, 1.62f, Back - 0.1f), new Vector3(0.8f, 1.1f, 0.3f), "read the board", "Open mic, every blank. The chalk is brand new.");
            Jubilation.Read(spots, new Vector3(1.0f, 1.2f, Back - 0.1f), new Vector3(1.0f, 2.0f, 0.4f), "try the restroom", "Occupied. There are pigeons in there, by the sound of it.");
            Jubilation.Read(spots, new Vector3(-Side + 0.1f, 1.55f, 2.6f), new Vector3(0.3f, 0.6f, 0.5f), "read the note", "Lost: one lyric book. Found: one lyric book. Nobody has put it together.");
            Jubilation.Read(spots, new Vector3(-2.3f, 0.85f, 4.05f), new Vector3(0.45f, 0.35f, 0.45f), "open the book", "Page one: \"I am fine.\" The rest is crossed out so hard it goes through.");
            Jubilation.Read(spots, new Vector3(0.55f, 1.6f, 0.1f), new Vector3(0.5f, 0.7f, 0.4f), "read the flyer", "Band seeks singer. All the strips are still on it.");
            Jubilation.Read(spots, new Vector3(-0.4f, 1.05f, 0.12f), new Vector3(0.4f, 0.55f, 0.4f), "water the plant", "You give it what's left in a cup. It's wide awake.");
        }

        // ---------- The front, on the street ----------

        // Part of the building you live in: to the left of your own door, as you look at it. The wall is at z = 0 and faces -Z.
        // Gives back where the door is.
        public static Vector3 BuildFront(Transform home)
        {
            const float left = -5.85f, right = -1.45f, door = -2.2f, window = -4.25f;
            float middle = (left + right) / 2f, wide = right - left;
            Put("Coffee front", home, Box(new Vector3(wide, 3.02f, 0.03f), 0.003f, 1230, 1.2f), Teal, new Vector3(middle, 0f, -0.02f));
            foreach (float x in new[] { left, right }) Put("Coffee post", home, Box(new Vector3(0.14f, 3.05f, 0.12f), 0.006f, 1231, 0.8f), Dark, new Vector3(x, 0f, -0.05f));
            NoShadow(Put("Coffee window", home, Sheet(2.45f, 1.63f, 0f, Whole), Coffee.Lit("CoffeeWindow", 0.95f), new Vector3(window, 1.5f, -0.05f)));
            foreach (float y in new[] { 0.62f, 2.3f }) Put("Coffee window frame", home, Box(new Vector3(2.65f, 0.1f, 0.2f), 0.008f, 1232, 0.7f), Dark, new Vector3(window, y, -0.09f));
            foreach (float x in new[] { -1.28f, 0f, 1.28f }) Put("Coffee window frame", home, Box(new Vector3(x == 0f ? 0.05f : 0.1f, 1.7f, 0.12f), 0.006f, 1234, 0.7f), Dark, new Vector3(window + x, 0.68f, -0.07f));
            Put("Coffee sign box", home, Box(new Vector3(3.5f, 0.62f, 0.14f), 0.006f, 1236, 0.8f), Black, new Vector3(middle, 2.46f, -0.13f));
            NoShadow(Put("Coffee sign", home, Sheet(3.2f, 0.56f, 0f, Whole), Coffee.Lit("Sign_Coffee", 1.05f), new Vector3(middle, 2.77f, -0.215f)));

            Transform board = Group("Coffee board", home, new Vector3(-3.05f, 0f, -0.95f));
            board.localRotation = Quaternion.Euler(12f, -12f, 0f);
            Put("Frame", board, Box(new Vector3(0.62f, 0.86f, 0.03f), 0.006f, 1238, 0.6f), Dark, Vector3.zero, default, true);
            Coffee.Pin("Board_Outside", board, 0.55f, 0.73f, new Vector3(0f, 0.44f, -0.022f), 0f);
            Lamp("Shop light", home, new Vector3(-3.6f, 2.1f, -1.2f), new Color(1f, 0.72f, 0.40f), 1.3f, 4.5f); // SkyOverTime dims it by day
            return new Vector3(door, 0f, 0f);
        }
    }
}
