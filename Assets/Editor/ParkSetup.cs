using System.Collections.Generic;
using System.IO;
using Shredmancer.Characters;
using Shredmancer.Gear;
using Shredmancer.Hustle;
using Shredmancer.Outdoors;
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
    // Adds the menu item  Shredmancer > Scenes > Create Park Scene. Its plan is in Scripts/Outdoors/ParkMap, and who
    // comes there and when is in Scripts/Outdoors too: the people are made when the scene opens.
    public static class ParkSetup
    {
        const string ScenePath = "Assets/Scenes/Park.unity";

        [MenuItem("Shredmancer/Scenes/Create Park Scene")]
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
                !EditorUtility.DisplayDialog("Replace the park scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Park.Build();
            RoomGameplaySetup.BuildPlayer(GameObject.Find("Player Start").transform, RoomGameplaySetup.BuildHud())
                .eyes.GetComponent<Camera>().clearFlags = CameraClearFlags.Skybox;

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Park] Scene saved to " + ScenePath + ".");
        }
    }

    // Everything in the park except the player and the people. All of it stands on ParkMap: change the plan there.
    public static class Park
    {
        const float CellSize = 32f; // the park is glued together in squares, so what's behind you isn't drawn

        static readonly PictureFolder Pictures = new PictureFolder("Assets/Park/");
        static readonly Dictionary<Vector2Int, Transform> cells = new Dictionary<Vector2Int, Transform>();
        static Transform land;

        static Material Dark => Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
        static Material Planks => Surface("Bridge Wood", "WoodPale", new Color(0.72f, 0.62f, 0.52f), 0.12f);
        static Material Iron => Plain("Park Iron", new Color(0.13f, 0.14f, 0.15f), 0.45f, 0.5f);
        static Material Stone => Surface("Park Stone", "Concrete", new Color(0.70f, 0.66f, 0.62f), 0.12f);
        static Material Brass => Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f);
        public static Material Gravel => HouseKit.Paint("Gravel", 0.06f, new Color(1.25f, 1.12f, 0.95f), "Park Gravel");
        static Material Bark => Surface("Bark", "WoodDark", new Color(0.72f, 0.66f, 0.66f), 0.05f);
        static Material Birch => Surface("Birch", "Enamel", new Color(0.72f, 0.70f, 0.64f), 0.1f);

        public static void Build()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.30f, 0.42f);
            RenderSettings.reflectionIntensity = 0.25f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.07f, 0.045f, 0.09f);
            RenderSettings.fogDensity = 0.0075f; // thinner than on the street, because you should see the other side

            cells.Clear();
            Transform all = new GameObject("The Park").transform;
            Transform spots = Group("Spots", all, Vector3.zero);
            land = Group("Land", all, Vector3.zero);
            Transform alive = Group("What moves", all, Vector3.zero);
            BuildSky(Group("Sky", all, Vector3.zero));

            BuildGround();
            BuildPaths();
            BuildTrees();
            BuildGrass();
            BuildFence();
            BuildLamps();
            BuildBenches(spots);
            BuildWayIn(spots);
            BuildStone(spots, alive);
            BuildPond(alive);
            BuildBridge(spots);
            BuildBuskersCorner(spots, alive);

            Group("Player Start", spots, new Vector3(-ParkMap.Gate + 3f, 0f, 0f), 90f);
            PersonFactory.Refresh(); // for the people who are made when the scene opens
            Customers.PutInPark(all, spots);
            Group("Under The Trees", spots, Open(new Vector3(-13f, 0f, 33f))); // where a few of them stand and talk
            BuildFrisbee(alive);
            var people = new GameObject("People").AddComponent<ParkPeople>();
            people.transform.SetParent(all, false);

            foreach (Transform cell in cells.Values) SceneMerger.Merge(cell);
        }

        static Transform elsewhere;

        // The same trees, for what you see of the park from the street.
        public static void TreesAt(Transform parent, params Vector3[] feet)
        {
            elsewhere = parent;
            for (int i = 0; i < feet.Length; i++)
                if (i % 3 == 2) Pine(feet[i], 6000 + i);
                else Tree(feet[i], 6000 + i);
            elsewhere = null;
        }

        // The square of land that this place is in. Everything in it is in world metres.
        static Transform Cell(float x, float z)
        {
            if (elsewhere != null) return elsewhere;
            var key = new Vector2Int(Mathf.FloorToInt(x / CellSize), Mathf.FloorToInt(z / CellSize));
            if (!cells.TryGetValue(key, out Transform cell)) cells[key] = cell = Group($"Land {key.x} {key.y}", land, Vector3.zero);
            return cell;
        }

        static void BuildSky(Transform sky)
        {
            RenderSettings.skybox = HouseKit.NightSky();
            Light moon = Lamp("Moonlight", sky, new Vector3(-10f, 20f, 5f), new Color(0.55f, 0.6f, 1f), 0.5f, 10f); // SkyOverTime looks for this name
            moon.type = LightType.Directional;
            moon.transform.localRotation = Quaternion.Euler(52f, 118f, 0f);
        }

        // ---------- The ground ----------

        static void BuildGround()
        {
            Material grass = HouseKit.Paint("Grass", 0.04f, new Color(1.02f, 1.08f, 0.92f), "Park Grass");
            const float Step = 1.6f;
            const int Squares = 20; // in one cell
            for (int cellX = -3; cellX < 3; cellX++)
            for (int cellZ = -4; cellZ < 4; cellZ++)
            {
                var shape = new Shape();
                for (int r = 0; r <= Squares; r++)
                for (int c = 0; c <= Squares; c++)
                {
                    float x = cellX * CellSize + c * Step, z = cellZ * CellSize + r * Step;
                    shape.Point(new Vector3(x, ParkMap.Ground(x, z), z), new Vector2(x, z) / 3f);
                }
                shape.Grid(Squares, Squares, 0);
                Mesh mesh = shape.ToMesh("Ground");
                Transform ground = Put("Ground", Cell(cellX * CellSize + 1f, cellZ * CellSize + 1f), mesh, grass, Vector3.zero);
                ground.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        static void BuildPaths()
        {
            foreach (bool trees in new[] { true, false })
            {
                const int Pieces = 24; // of the round path
                for (int piece = 0; piece < Pieces; piece++)
                {
                    var shape = new Shape();
                    const int Steps = 8;
                    float from = piece * 360f / Pieces;
                    for (int i = 0; i <= Steps; i++)
                    {
                        float degrees = from + i * 360f / Pieces / Steps, metres = degrees * Mathf.Deg2Rad * ParkMap.Radius;
                        for (int edge = 0; edge < 2; edge++)
                        {
                            float wobble = 0.16f * Mathf.Sin(metres * 0.9f + edge * 2f) + 0.1f * Mathf.Sin(metres * 2.3f + edge);
                            Vector3 p = ParkMap.OnPath(trees, degrees, (edge == 0 ? -1f : 1f) * (ParkMap.PathHalf + wobble));
                            shape.Point(new Vector3(p.x, trees ? 0.03f : 0.022f, p.z), new Vector2(edge * ParkMap.PathHalf * 2f / 2.4f, metres / 2.4f));
                        }
                    }
                    if (trees) shape.Grid(1, Steps, 0);
                    else Flip(shape, Steps);
                    Vector3 middle = ParkMap.OnPath(trees, from + 180f / Pieces);
                    if (!trees && Mathf.Abs(middle.x) < ParkMap.BridgeHalf - 4f && middle.z < ParkMap.Water.z) continue; // the bridge
                    NoShadow(Put("Path", Cell(middle.x, middle.z), shape.ToMesh("Path"), Gravel, Vector3.zero));
                }
            }

            // From the gate to where they cross, and on to the stone.
            Straight(-ParkMap.Gate - 0.4f, -ParkMap.Tip + 0.6f, 1.7f);
            Straight(-ParkMap.Tip, -ParkMap.Plaza + 0.3f, 0.75f);
            Straight(ParkMap.Plaza - 0.3f, ParkMap.Tip, 0.75f);

            void Straight(float from, float to, float half) =>
                NoShadow(Put("Path", Cell((from + to) / 2f, 1f), Sheet(to - from, half * 2f, 0f, VenueSetup.Tiles(to - from, half * 2f, 2.4f)), Gravel, new Vector3((from + to) / 2f, 0.015f, 0f), new Vector3(90f, 0f, 0f)));
        }

        // The pond's path runs the other way around, so its squares have to be laid the other way too.
        static void Flip(Shape shape, int steps) => shape.GridBack(1, steps, 0);

        // ---------- Trees and grass ----------

        static readonly List<Vector3> trunks = new List<Vector3>();

        static void BuildTrees()
        {
            trunks.Clear();
            int made = 0;
            for (int i = 0; i < 1500 && made < 78; i++) // the wood in the northern ring
            {
                float angle = Random(1200, i) * 2f * Mathf.PI, r = (ParkMap.Radius - 3f) * Mathf.Sqrt(Random(1201, i));
                float x = Mathf.Cos(angle) * r, z = ParkMap.Apart + Mathf.Sin(angle) * r;
                if (ParkMap.FromPond(x, z) < ParkMap.Radius + 3f) continue; // that's the clearing with the stone
                if (new Vector2(x - ParkMap.Meadow.x, z - ParkMap.Meadow.z).magnitude < ParkMap.MeadowRadius + 1f) continue;
                if (Grow(x, z, 3.9f, i)) made++;
            }
            made = 0;
            for (int i = 0; i < 1500 && made < 74; i++) // on the grass between the paths and the fence, and a few by the pond
            {
                float x = Mathf.Lerp(-55f, 55f, Random(1203, i)), z = Mathf.Lerp(-73f, 73f, Random(1204, i));
                float fence = ParkMap.FromFence(x, z);
                if (fence > -2f || ParkMap.FromPaths(x, z) < 3.2f || ParkMap.FromShore(x, z) < 2.5f) continue;
                if (ParkMap.FromTrees(x, z) < ParkMap.Radius && ParkMap.FromPond(x, z) < ParkMap.Radius) continue;
                if (ParkMap.FromTrees(x, z) < ParkMap.Radius || Mathf.Abs(z) < 5f && x < -30f) continue;
                if (ParkMap.FromPond(x, z) < ParkMap.Radius && Random(1205, i) > 0.35f) continue;
                if (Grow(x, z, 5.5f, 2000 + i)) made++;
            }
            for (int i = 0; i < 170; i++) // past the fence: a dark edge, and then the city
            {
                float degrees = i * 360f / 170f + 3f * Random(1206, i);
                bool north = degrees < 180f;
                Vector3 way = new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), 0f, Mathf.Sin(degrees * Mathf.Deg2Rad));
                Vector3 place = (north ? ParkMap.Trees : ParkMap.Pond) + way * (ParkMap.Radius + ParkMap.Verge + 4f + 9f * Random(1207, i));
                if (place.x < -40f && Mathf.Abs(place.z) < 11f) continue;
                Pine(place, 5000 + i);
            }
        }

        static bool Grow(float x, float z, float apart, int seed)
        {
            foreach (Vector3 trunk in trunks)
                if ((trunk - new Vector3(x, 0f, z)).sqrMagnitude < apart * apart) return false;
            trunks.Add(new Vector3(x, 0f, z));
            Tree(new Vector3(x, ParkMap.Ground(x, z) - 0.05f, z), seed);
            return true;
        }

        static void Tree(Vector3 foot, int seed)
        {
            Transform cell = Cell(foot.x, foot.z);
            float kind = Random(1210, seed), size = 0.8f + 0.55f * Random(1211, seed);
            bool birch = kind > 0.78f, gold = kind > 0.62f;
            float tall = (birch ? 6.4f : 5f) * size, thick = (birch ? 0.13f : 0.24f) * size, crown = (birch ? 1.5f : 2.5f) * size;
            Vector3 lean = new Vector3(Random(1212, seed) - 0.5f, 0f, Random(1213, seed) - 0.5f) * 0.9f;
            Material bark = birch ? Birch : Bark;
            Vector3 top = foot + Vector3.up * tall * 0.8f + lean, fork = Vector3.Lerp(foot, top, 0.48f);
            Put("Trunk", cell, Trunk(new[] { foot, foot + Vector3.up * 0.35f, fork, top }, new[] { thick * 1.7f, thick * 1.1f, thick * 0.85f, thick * 0.3f }), bark, Vector3.zero);
            Block("Trunk block", cell, foot + Vector3.up * 1.2f, new Vector3(thick * 1.9f, 2.6f, thick * 1.9f));

            var middle = foot + Vector3.up * tall * 0.86f + lean * 0.9f;
            var shape = new Shape();
            var normals = new List<Vector3>();
            int branches = birch ? 3 : 5;
            for (int b = 0; b < branches; b++)
            {
                float around = (b + Random(1214, seed * 7 + b)) * 2f * Mathf.PI / branches;
                Vector3 end = middle + new Vector3(Mathf.Cos(around) * crown * 0.75f, crown * (Random(1215, seed * 7 + b) * 0.7f - 0.35f), Mathf.Sin(around) * crown * 0.75f);
                Put("Branch", cell, Trunk(new[] { fork, Vector3.Lerp(fork, end, 0.5f) + Vector3.up * 0.25f, end }, new[] { thick * 0.5f, thick * 0.35f, thick * 0.12f }), bark, Vector3.zero);
            }
            int puffs = birch ? 17 : 24;
            for (int i = 0; i < puffs; i++) // spread over a ball, so it's full from every side
            {
                float up = 1f - 2f * (i + 0.5f) / puffs, around = i * 2.39996f + seed, wide = Mathf.Sqrt(1f - up * up), deep = 0.6f + 0.4f * Random(1216, seed + i * 31);
                var way = new Vector3(Mathf.Cos(around) * wide, up * (birch ? 1.35f : 0.72f), Mathf.Sin(around) * wide);
                Leaves(shape, normals, middle + way * crown * deep, middle + Vector3.down * crown * 0.5f, crown * (0.75f + 0.35f * Random(1217, seed + i * 17)), seed * 40 + i);
            }
            Mesh mesh = shape.ToMesh("Leaves");
            mesh.normals = normals.ToArray(); // away from the middle, so the whole crown is lit like one round thing
            Put("Leaves", cell, mesh, Pictures.Cutout(gold ? "ParkLeavesGold" : "ParkLeaves"), Vector3.zero);
        }

        // One picture of leaves, seen from both sides.
        static void Leaves(Shape shape, List<Vector3> normals, Vector3 at, Vector3 from, float size, int seed)
        {
            Quaternion turn = Quaternion.Euler(50f * (Random(1220, seed) - 0.5f), 360f * Random(1221, seed), 360f * Random(1222, seed));
            Vector3 right = turn * Vector3.right * size * 0.5f, up = turn * Vector3.up * size * 0.5f, outwards = (at - from).normalized;
            for (int side = 0; side < 2; side++)
            {
                shape.Quad(at - right - up, at - right + up, at + right + up, at + right - up, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                for (int i = 0; i < 4; i++) normals.Add(outwards);
                right = -right;
            }
        }

        static void Pine(Vector3 foot, int seed)
        {
            foot.y = ParkMap.Ground(foot.x, foot.z) - 0.1f;
            Transform cell = Cell(foot.x, foot.z);
            float tall = 7f + 5f * Random(1230, seed);
            NoShadow(Put("Trunk", cell, Trunk(new[] { foot, foot + Vector3.up * tall }, new[] { 0.22f, 0.04f }), Bark, Vector3.zero));
            var shape = new Shape();
            var normals = new List<Vector3>();
            for (int i = 0; i < 15; i++)
            {
                float high = 0.16f + 0.8f * i / 14f, wide = (1.05f - high) * tall * 0.3f, around = i * 2.4f + seed;
                Leaves(shape, normals, foot + new Vector3(Mathf.Cos(around) * wide * 0.6f, high * tall, Mathf.Sin(around) * wide * 0.6f), foot + Vector3.up * tall * 0.3f, 1.4f + wide * 1.7f, seed * 20 + i);
            }
            Mesh mesh = shape.ToMesh("Needles");
            mesh.normals = normals.ToArray();
            NoShadow(Put("Needles", cell, mesh, Pictures.Cutout("ParkPine"), Vector3.zero));
        }

        // Round and thinner towards the end, along the points.
        static Mesh Trunk(Vector3[] points, float[] thick)
        {
            const int Sides = 7;
            var shape = new Shape();
            for (int p = 0; p < points.Length; p++)
            {
                Vector3 along = (points[Mathf.Min(p + 1, points.Length - 1)] - points[Mathf.Max(p - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, over = Vector3.Cross(side, along);
                for (int s = 0; s <= Sides; s++)
                {
                    float angle = s * 2f * Mathf.PI / Sides;
                    shape.Point(points[p] + (side * Mathf.Cos(angle) + over * Mathf.Sin(angle)) * thick[p], new Vector2(s * 0.12f, points[p].y * 0.5f));
                }
            }
            shape.Grid(Sides, points.Length - 1, 0);
            return shape.ToMesh("Trunk");
        }

        static void BuildGrass()
        {
            var tufts = new Dictionary<Transform, Shape>();
            for (int i = 0; i < 4200; i++)
            {
                float x = Mathf.Lerp(-54f, 54f, Random(1240, i)), z = Mathf.Lerp(-74f, 74f, Random(1241, i));
                float path = ParkMap.FromPaths(x, z), fence = ParkMap.FromFence(x, z), shore = ParkMap.FromShore(x, z);
                if (fence > 6f || path < 1.7f || shore < 0.3f || Mathf.Abs(z) < 1f && Mathf.Abs(x) < ParkMap.Tip) continue;
                if (new Vector2(x, z).magnitude < ParkMap.Plaza + 0.4f) continue;
                bool mown = path > 3.5f && fence < -2f && ParkMap.FromTrees(x, z) < ParkMap.Radius && ParkMap.FromPond(x, z) < ParkMap.Radius;
                if (mown && i % 5 != 0) continue;
                if (new Vector2(x - ParkMap.Meadow.x, z - ParkMap.Meadow.z).magnitude < ParkMap.MeadowRadius && i % 7 != 0) continue;
                float high = (mown ? 0.12f : 0.2f) + (fence > -1f || shore < 1.5f ? 0.6f : 0.24f) * Random(1242, i);
                Transform cell = Cell(x, z);
                if (!tufts.TryGetValue(cell, out Shape shape)) tufts[cell] = shape = new Shape();
                Crossed(shape, new Vector3(x, ParkMap.Ground(x, z) - 0.03f, z), high, high * 0.75f, Random(1243, i) * 180f, Random(1244, i) < 0.5f ? 0f : 0.35f, 0.65f);
            }
            foreach (var cell in tufts) NoShadow(Put("Tufts", cell.Key, cell.Value.ToMesh("Tufts"), HouseKit.Cutout("GrassBlades"), Vector3.zero));

            var reeds = new Dictionary<Transform, Shape>();
            for (int i = 0; i < 150; i++)
            {
                float angle = Random(1250, i / 6) * 2f * Mathf.PI + 0.16f * (i % 6), r = ParkMap.Shore(angle) - 0.1f - 0.9f * Random(1251, i);
                float x = ParkMap.Water.x + Mathf.Cos(angle) * r, z = ParkMap.Water.z + Mathf.Sin(angle) * r;
                if (z < -50f && Mathf.Abs(ParkMap.FromPond(x, z) - ParkMap.Radius) < 4f) continue; // not in front of the bridge
                Transform cell = Cell(x, z);
                if (!reeds.TryGetValue(cell, out Shape shape)) reeds[cell] = shape = new Shape();
                float high = 1.1f + 0.8f * Random(1252, i);
                Crossed(shape, new Vector3(x, ParkMap.WaterLevel - 0.35f, z), high, high * 0.45f, Random(1253, i) * 180f, 0f, 1f);
            }
            foreach (var cell in reeds) NoShadow(Put("Reeds", cell.Key, cell.Value.ToMesh("Reeds"), Pictures.Cutout("ParkReeds"), Vector3.zero));
        }

        // Two crossed pictures, each seen from both sides.
        static void Crossed(Shape shape, Vector3 foot, float high, float half, float turn, float from, float part)
        {
            for (int side = 0; side < 4; side++)
            {
                Vector3 along = Quaternion.Euler(0f, turn + side * 90f, 0f) * Vector3.right * half;
                shape.Quad(foot - along, foot - along + Vector3.up * high, foot + along + Vector3.up * high, foot + along,
                    new Vector2(from, 0f), new Vector2(from, 1f), new Vector2(from + part, 1f), new Vector2(from + part, 0f));
            }
        }

        // ---------- The fence, lamps and benches ----------

        static void BuildFence()
        {
            Material bars = Pictures.Cutout("ParkFence");
            float r = ParkMap.Radius + ParkMap.Verge, start = -Mathf.Asin(ParkMap.Apart / r) * Mathf.Rad2Deg, all = 180f - 2f * start;
            foreach (float side in new[] { 1f, -1f })
            {
                const int Pieces = 104;
                Vector3 last = Corner(0);
                for (int i = 1; i <= Pieces; i++)
                {
                    Vector3 next = Corner(i), middle = (last + next) / 2f, along = (next - last).normalized;
                    float wide = (next - last).magnitude;
                    bool gate = middle.x < -40f && Mathf.Abs(middle.z) < 2.1f;
                    if (!gate)
                    {
                        Transform cell = Cell(middle.x, middle.z);
                        Transform piece = Group("Fence", cell, middle + Vector3.up * ParkMap.Ground(middle.x, middle.z));
                        piece.localRotation = Quaternion.LookRotation(new Vector3(-along.z, 0f, along.x));
                        var image = new Rect(0f, 0f, Mathf.Round(wide), 1f);
                        Put("Bars", piece, Sheet(wide, 2.1f, 0f, image), bars, new Vector3(0f, 1.0f, 0f));
                        Put("Bars", piece, Sheet(wide, 2.1f, 0f, image), bars, new Vector3(0f, 1.0f, 0f), new Vector3(0f, 180f, 0f));
                        Block("Fence block", piece, new Vector3(0f, 2f, 0f), new Vector3(wide + 0.1f, 5f, 0.3f));
                        if (i % 4 == 0) Put("Post", piece, Box(new Vector3(0.16f, 2.25f, 0.16f), 0.006f, 1260 + i, 0.6f), Iron, new Vector3(wide / 2f, -0.1f, 0f));
                    }
                    last = next;
                }

                Vector3 Corner(int i)
                {
                    float angle = (start + all * i / Pieces) * Mathf.Deg2Rad;
                    return new Vector3(Mathf.Cos(angle) * r, 0f, side * (ParkMap.Apart + Mathf.Sin(angle) * r));
                }
            }
        }

        static void BuildLamps()
        {
            int n = 0;
            foreach (bool trees in new[] { true, false })
                foreach (float degrees in new[] { -15f, 14f, 46f, 75f, 107f, 136f, 166f, 195f, 240f, 300f })
                {
                    float at = trees ? degrees : degrees + 4f;
                    Lamppost(ParkMap.OnPath(trees, at, n % 2 == 0 && at > -10f && at < 190f ? 2f : -2f), 1300 + n++);
                }
            Lamppost(new Vector3(-ParkMap.Gate + 4f, 0f, 2.5f), 1330);
        }

        static void Lamppost(Vector3 foot, int seed)
        {
            foot.y = ParkMap.OnBridge(foot.x, foot.z) ? foot.y : ParkMap.Ground(foot.x, foot.z);
            if (ParkMap.FromShore(foot.x, foot.z) < 0.6f && foot.z > -55f) return;
            Transform lamp = Group("Park lamp", Cell(foot.x, foot.z), foot, 360f * Random(seed, 1));
            Put("Post", lamp, Turned(new[] { new Vector2(0.14f, 0f), new Vector2(0.12f, 0.25f), new Vector2(0.055f, 0.4f), new Vector2(0.045f, 2.75f), new Vector2(0.11f, 2.85f), new Vector2(0.04f, 2.9f) }, 8, 0.02f, seed), Iron, Vector3.zero);
            Block("Lamp block", lamp, new Vector3(0f, 1.3f, 0f), new Vector3(0.2f, 2.6f, 0.2f));
            NoShadow(Put("Globe", lamp, Cushion(new Vector3(0.3f, 0.34f, 0.3f), 1.3f, 0.01f, seed, 0.5f), Glowing("Park Lamp Glow", null, new Color(1f, 0.80f, 0.50f)), new Vector3(0f, 2.9f, 0f)));
            Put("Hat", lamp, Turned(new[] { new Vector2(0.2f, 0f), new Vector2(0.05f, 0.12f), new Vector2(0f, 0.2f) }, 8, 0f, seed), Iron, new Vector3(0f, 3.2f, 0f));
            Lamp("Park lamp light", lamp, new Vector3(0f, 3.0f, 0f), new Color(1f, 0.74f, 0.44f), 1.9f, 12f);
        }

        // The markers are for whoever sits down there. Their +Z is the way they look.
        static void BuildBenches(Transform spots)
        {
            int n = 0;
            foreach (float degrees in new[] { 5f, 35f, 62f, 118f, 150f, 176f, 225f, 315f }) Seat(true, degrees);
            foreach (float degrees in new[] { 20f, 50f, 133f, 160f, 232f, 308f }) Seat(false, degrees);

            void Seat(bool trees, float degrees)
            {
                bool inside = degrees > 190f; // along the clearing they look at the stone
                Vector3 place = ParkMap.OnPath(trees, degrees, inside ? 2.3f : 2.3f), middle = trees ? ParkMap.Trees : ParkMap.Pond;
                Vector3 way = (middle - place).normalized;
                if (inside) { place = ParkMap.OnPath(trees, degrees, -2.3f); way = -place.normalized; }
                way.y = 0f;
                place.y = ParkMap.Ground(place.x, place.z);
                float turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                Transform bench = Group("Bench", Cell(place.x, place.z), place, turn);
                for (int i = 0; i < 3; i++) Put("Plank", bench, Box(new Vector3(1.7f, 0.04f, 0.13f), 0.008f, 1340 + i, 0.7f), Planks, new Vector3(0f, 0.43f, -0.16f + i * 0.155f));
                for (int i = 0; i < 2; i++) Put("Back", bench, Box(new Vector3(1.7f, 0.13f, 0.035f), 0.008f, 1345 + i, 0.7f), Planks, new Vector3(0f, 0.6f + i * 0.19f, -0.27f - i * 0.04f), new Vector3(-12f, 0f, 0f));
                foreach (float x in new[] { -0.68f, 0.68f })
                {
                    Put("Leg", bench, Box(new Vector3(0.05f, 0.43f, 0.42f), 0.004f, 1350, 0.5f), Iron, new Vector3(x, 0f, -0.02f));
                    Put("Back leg", bench, Box(new Vector3(0.05f, 0.56f, 0.04f), 0.003f, 1351, 0.5f), Iron, new Vector3(x, 0.4f, -0.24f), new Vector3(-12f, 0f, 0f));
                }
                Block("Bench block", bench, new Vector3(0f, 0.4f, -0.08f), new Vector3(1.75f, 0.85f, 0.5f));
                Group("Bench " + n, spots, place + Quaternion.Euler(0f, turn, 0f) * new Vector3(n % 2 == 0 ? 0.38f : -0.4f, 0f, 0f), turn);
                if (n % 3 == 1) Bin(place + Quaternion.Euler(0f, turn, 0f) * new Vector3(1.35f, 0f, 0f), 1360 + n);
                n++;
            }
        }

        static void Bin(Vector3 place, int seed)
        {
            Transform bin = Group("Bin", Cell(place.x, place.z), place, 40f * Random(seed, 1));
            Put("Can", bin, Turned(new[] { new Vector2(0.2f, 0f), new Vector2(0.25f, 0.75f), new Vector2(0.27f, 0.78f), new Vector2(0.22f, 0.79f), new Vector2(0.17f, 0.3f), new Vector2(0f, 0.3f) }, 12, 0.03f, seed), Surface("Park Bin", "Enamel", new Color(0.20f, 0.33f, 0.24f), 0.3f), Vector3.zero);
            Put("Rubbish", bin, Cushion(new Vector3(0.4f, 0.24f, 0.38f), 1.5f, 0.3f, seed, 0.3f), Surface("Street Paint", "Enamel", new Color(0.66f, 0.64f, 0.58f), 0.15f), new Vector3(0f, 0.62f, 0f));
            Block("Bin block", bin, new Vector3(0f, 0.4f, 0f), new Vector3(0.45f, 0.8f, 0.45f));
        }

        // ---------- The way in ----------

        static void BuildWayIn(Transform spots)
        {
            float x = -ParkMap.Gate;
            Transform way = Group("Way in", Cell(x, 1f), new Vector3(x, 0f, 0f), 90f); // +Z goes into the park
            ParkGate.Build(way);

            // What you see of the street from here.
            foreach (float side in new[] { -1f, 1f })
                Put("Dark building", way, Box(new Vector3(12f, side > 0f ? 9f : 7.5f, 7f), 0f, 1370, 2.4f), Painted("Brick", side > 0f ? new Color(0.62f, 0.50f, 0.50f) : new Color(0.50f, 0.46f, 0.52f), 0.1f, side > 0f ? "Park Brick" : "Park Brick Two"), new Vector3(side * 10.2f, -0.2f, -9f));
            Put("Road", way, Sheet(8.4f, 14f, 0f, VenueSetup.Tiles(8.4f, 14f, 3.2f)), Surface("Park Road", "Concrete", new Color(0.30f, 0.28f, 0.31f), 0.3f), new Vector3(0f, 0.012f, -7.2f), new Vector3(90f, 0f, 0f));
            Block("Way out block", way, new Vector3(0f, 2f, -0.9f), new Vector3(5f, 5f, 0.4f));
            Group("Entrance", spots, new Vector3(x + 0.1f, 0f, 0f), 90f);

            // The map, on two posts, facing whoever comes in.
            Transform board = Group("Map", Cell(x, 1f), new Vector3(x + 6.2f, 0f, 2.75f), 62f);
            foreach (float side in new[] { -0.72f, 0.72f }) Put("Post", board, Box(new Vector3(0.09f, 2.05f, 0.09f), 0.006f, 1372, 0.7f), Dark, new Vector3(side, 0f, 0.04f));
            Put("Back", board, Box(new Vector3(1.4f, 1.08f, 0.04f), 0.004f, 1373, 0.7f), Dark, new Vector3(0f, 0.86f, 0.03f));
            Put("Roof", board, Box(new Vector3(1.7f, 0.05f, 0.4f), 0.01f, 1374, 0.7f), Dark, new Vector3(0f, 2.02f, 0f), new Vector3(14f, 0f, 0f));
            Pictures.Pin("ParkMap", board, 1.32f, 0.99f, new Vector3(0f, 1.4f, 0.004f), 0f);
            Block("Map block", board, new Vector3(0f, 1f, 0.03f), new Vector3(1.6f, 2f, 0.2f));

            Transform rules = Group("Rules", Cell(x, -1f), new Vector3(x + 5.6f, 0f, -2.5f), 118f);
            Put("Post", rules, Box(new Vector3(0.07f, 1.95f, 0.07f), 0.004f, 1375, 0.7f), Iron, new Vector3(0f, 0f, 0.04f));
            Pictures.Pin("ParkRules", rules, 0.62f, 0.775f, new Vector3(0f, 1.5f, -0.004f), 0f, 2f);
            Put("Back", rules, Box(new Vector3(0.62f, 0.775f, 0.01f), 0f, 1376, 0.7f), Iron, new Vector3(0f, 1.1125f, 0.005f), new Vector3(0f, 0f, 2f));

            // On the trunk of the tree that's nearest to the clearing.
            Vector3 trunk = Nearest(new Vector3(-9f, 0f, 27f));
            Vector3 look = (trunk - Vector3.zero).normalized;
            Pictures.Pin("ParkLost", Cell(trunk.x, trunk.z), 0.27f, 0.36f, new Vector3(trunk.x, ParkMap.Ground(trunk.x, trunk.z) + 1.5f, trunk.z) - look * 0.42f, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, -5f, 0.03f);
            var hello = Group("Hacky Tree", spots, Nearest(new Vector3(21f, 0f, 25f))); // somebody leans on this one
            Vector3 toMeadow = (ParkMap.Meadow - hello.position).normalized;
            hello.rotation = Quaternion.LookRotation(new Vector3(toMeadow.x, 0f, toMeadow.z));
            hello.position = ParkMap.Feet(hello.position) + hello.forward * 0.42f;
        }

        // Around here, with as much room as there is between the trees.
        static Vector3 Open(Vector3 around)
        {
            Vector3 best = around;
            float most = 0f;
            for (int i = 0; i < 80; i++)
            {
                Vector3 place = around + new Vector3(Random(1595, i) - 0.5f, 0f, Random(1596, i) - 0.5f) * 14f;
                float room = (Nearest(place) - place).sqrMagnitude;
                if (room <= most || ParkMap.FromPaths(place.x, place.z) < 4f) continue;
                best = place;
                most = room;
            }
            return best;
        }

        // It was a splash cymbal. Look at the crack.
        static void BuildFrisbee(Transform alive)
        {
            Transform frisbee = Group("Frisbee", alive, ParkMap.Meadow + Vector3.up);
            Put("Cymbal", frisbee, Turned(new[] { new Vector2(0.15f, 0f), new Vector2(0.09f, 0.012f), new Vector2(0.035f, 0.016f), new Vector2(0.025f, 0.034f), new Vector2(0f, 0.038f) }, 18, 0f, 1597), Brass, Vector3.zero).gameObject.isStatic = false;
            Put("Underside", frisbee, Turned(new[] { new Vector2(0f, 0.002f), new Vector2(0.15f, 0f) }, 18, 0f, 1598), Brass, Vector3.zero).gameObject.isStatic = false;
            Put("Crack", frisbee, Box(new Vector3(0.075f, 0.004f, 0.007f), 0f, 1599, 0.5f), Dark, new Vector3(0.11f, 0.006f, 0f), new Vector3(0f, 12f, 0f)).gameObject.isStatic = false;
        }

        static Vector3 Nearest(Vector3 place)
        {
            Vector3 best = trunks[0];
            foreach (Vector3 trunk in trunks)
                if ((trunk - place).sqrMagnitude < (best - place).sqrMagnitude) best = trunk;
            return best;
        }

        // ---------- The stone ----------

        static void BuildStone(Transform spots, Transform alive)
        {
            Transform cell = Cell(1f, 1f);
            var paving = new Shape();
            const int Around = 48;
            for (int ring = 0; ring <= 1; ring++)
            for (int i = 0; i <= Around; i++)
            {
                float angle = i * 2f * Mathf.PI / Around, r = ring * (ParkMap.Plaza + 0.12f * Mathf.Sin(angle * 9f));
                var p = new Vector3(Mathf.Cos(angle) * r, 0.045f, Mathf.Sin(angle) * r);
                paving.Point(p, new Vector2(p.x, p.z) / 2.4f);
            }
            paving.GridBack(Around, 1, 0);
            NoShadow(Put("Paving", cell, paving.ToMesh("Paving"), Pictures.Paint("ParkPaving", 0.18f), Vector3.zero));

            Transform stone = Group("Obelisk", cell, Vector3.zero, 0f);
            for (int i = 0; i < 3; i++) Put("Step", stone, Box(new Vector3(4.2f - i * 0.75f, 0.2f, 4.2f - i * 0.75f), 0.012f, 1380 + i, 1.1f), Stone, new Vector3(0f, 0.04f + i * 0.2f, 0f), default, true);
            for (int side = 0; side < 4; side++) // the side towards the pond has the sign on it, faint
                Put("Stone", stone, Needle(), Pictures.Paint(side == 0 ? "ParkObeliskSign" : "ParkObelisk", 0.28f), new Vector3(0f, StoneFoot, 0f), new Vector3(0f, side * 90f, 0f));
            Block("Stone block", stone, new Vector3(0f, 3f, 0f), new Vector3(1.9f, 6f, 1.9f));

            // Where its shadow falls, hour by hour. The sun really goes there, see SkyOverTime.
            for (int hour = 8; hour <= 18; hour++)
            {
                Vector3 sun = Shredmancer.Days.SkyOverTime.WayToSun(hour);
                Vector3 way = -new Vector3(sun.x, 0f, sun.z).normalized;
                float reach = Mathf.Min(7.2f, 13f * new Vector2(sun.x, sun.z).magnitude / sun.y - 0.4f);
                bool noon = hour == 12;
                Transform mark = Group("Hour " + hour, cell, way * reach + Vector3.up * 0.04f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                Put("Hour stone", mark, Box(new Vector3(noon ? 0.62f : 0.4f, 0.09f, noon ? 0.62f : 0.5f), 0.012f, 1390 + hour, 0.8f), Stone, Vector3.zero);
                int notches = hour > 12 ? hour - 12 : hour;
                for (int i = 0; i < notches; i++) // as many brass nails as hours
                    Put("Nail", mark, Turned(new[] { new Vector2(0.02f, 0f), new Vector2(0.014f, 0.012f), new Vector2(0f, 0.014f) }, 6, 0f, 1), Brass, new Vector3((i % 4 - 1.5f) * 0.08f, 0.09f, 0.12f - i / 4 * 0.11f));
            }

            // Stand on this one at midnight and look up: the moon sits right on the tip. The dark stone has no nails in it.
            Vector3 moon = Shredmancer.Days.SkyOverTime.WayToMoon(0f);
            Vector3 toMoon = new Vector3(moon.x, 0f, moon.z).normalized;
            float away = (StoneFoot + Tip - 1.62f - 0.13f) / moon.y * new Vector2(moon.x, moon.z).magnitude; // from eyes to tip
            Put("Midnight stone", cell, Box(new Vector3(0.7f, 0.09f, 0.7f), 0.012f, 1412, 0.8f), Plain("Midnight Stone", new Color(0.05f, 0.05f, 0.065f), 0.75f), -toMoon * away + Vector3.up * 0.04f, new Vector3(0f, Mathf.Atan2(toMoon.x, toMoon.z) * Mathf.Rad2Deg, 0f));
            Group("Midnight Spot", spots, -toMoon * away, Mathf.Atan2(toMoon.x, toMoon.z) * Mathf.Rad2Deg);

            // Its shadow at night, which goes to the moon instead of away from it. See StoneShade.
            Transform shade = Put("Shade", alive, Shade(), Pictures.Shade("ParkShade"), new Vector3(0f, 0.062f, 0f));
            NoShadow(shade);
            shade.gameObject.isStatic = false;
            shade.gameObject.AddComponent<StoneShade>();
        }

        const float StoneFoot = 0.64f, Tip = 12.9f; // Tip is measured from StoneFoot

        // One of its four sides, seen from -Z, with a piece of the point.
        static Mesh Needle()
        {
            const float Bottom = 0.95f, Top = 0.62f, High = 11.2f;
            var shape = new Shape();
            Vector3 a = new Vector3(-Bottom, 0f, -Bottom), b = new Vector3(-Top, High, -Top), c = new Vector3(Top, High, -Top), d = new Vector3(Bottom, 0f, -Bottom);
            const int Rows = 8;
            for (int r = 0; r <= Rows; r++)
            {
                float t = (float)r / Rows, in_ = 0.16f * t;
                shape.Point(Vector3.Lerp(a, b, t), new Vector2(in_, t * 0.9f));
                shape.Point(Vector3.Lerp(d, c, t), new Vector2(1f - in_, t * 0.9f));
            }
            shape.Grid(1, Rows, 0);
            shape.Quad(b, Vector3.up * Tip, Vector3.up * Tip, c, new Vector2(0.1f, 0.9f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.9f, 0.9f));
            return shape.ToMesh("Obelisk");
        }

        // Lies on the ground and points along +Z, a bit wider at the end.
        static Mesh Shade()
        {
            var shape = new Shape();
            shape.Quad(new Vector3(-0.95f, 0f, 1.0f), new Vector3(-1.35f, 0f, 15f), new Vector3(1.35f, 0f, 15f), new Vector3(0.95f, 0f, 1.0f), new Vector2(0f, 0.98f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.98f));
            return shape.ToMesh("Shade");
        }

        // ---------- The pond ----------

        static void BuildPond(Transform alive)
        {
            var shape = new Shape();
            const int Around = 72;
            for (int ring = 0; ring <= 6; ring++)
            for (int i = 0; i <= Around; i++)
            {
                float angle = i * 2f * Mathf.PI / Around, r = (ParkMap.Shore(angle) + 0.4f) * ring / 6f;
                float x = ParkMap.Water.x + Mathf.Cos(angle) * r, z = ParkMap.Water.z + Mathf.Sin(angle) * r;
                shape.Point(new Vector3(x, ParkMap.WaterLevel, z), new Vector2(x, z) / 5f);
            }
            shape.GridBack(Around, 6, 0);
            Transform water = Put("Water", alive, shape.ToMesh("Water"), Pictures.Paint("ParkWater", 0.93f), Vector3.zero);
            NoShadow(water);
            water.gameObject.isStatic = false;
            water.gameObject.AddComponent<ParkWater>();

            const int Blocks = 220; // nobody swims
            for (int i = 0; i < Blocks; i++)
            {
                Vector3 a = Edge(i), b = Edge(i + 1), middle = (a + b) / 2f;
                if (Mathf.Abs(ParkMap.FromPond(middle.x, middle.z) - ParkMap.Radius) < ParkMap.DeckHalf + 0.42f && middle.z < ParkMap.Water.z) continue; // the bridge goes in there
                Transform edge = Group("Shore", Cell(middle.x, middle.z), middle);
                edge.localRotation = Quaternion.LookRotation(b - a);
                Block("Shore block", edge, new Vector3(0f, 0.9f, 0f), new Vector3(0.3f, 2.4f, (b - a).magnitude + 0.1f));
                if (i % 2 == 0 && Random(1400, i) > 0.45f)
                    Put("Stone", edge, Cushion(new Vector3(0.4f + 0.5f * Random(1401, i), 0.25f + 0.2f * Random(1402, i), 0.5f + 0.5f * Random(1403, i)), 1.6f, 0.12f, 1404 + i, 0.8f), Stone, new Vector3(0.1f, -0.32f, 0f), new Vector3(0f, 90f * Random(1405, i), 0f));
            }

            Vector3 Edge(int i)
            {
                float angle = i * 2f * Mathf.PI / Blocks, r = ParkMap.Shore(angle) + 0.1f;
                return new Vector3(ParkMap.Water.x + Mathf.Cos(angle) * r, 0f, ParkMap.Water.z + Mathf.Sin(angle) * r);
            }

            for (int i = 0; i < 26; i++)
            {
                float angle = 2.3f + 1.5f * (Random(1410, i) - 0.5f) + (i % 2) * 3.6f, r = ParkMap.Shore(angle) * (0.55f + 0.35f * Random(1411, i)), wide = 0.35f + 0.4f * Random(1412, i);
                float x = ParkMap.Water.x + Mathf.Cos(angle) * r, z = ParkMap.Water.z + Mathf.Sin(angle) * r;
                NoShadow(Put("Lily pad", Cell(x, z), Sheet(wide, wide, 0f, Whole), Pictures.Cutout("ParkLily"), new Vector3(x, ParkMap.WaterLevel + 0.012f + 0.002f * (i % 4), z), new Vector3(90f, 360f * Random(1413, i), 0f)));
            }

            var ducks = Group("Ducks", alive, Vector3.zero).gameObject.AddComponent<Ducks>();
            for (int i = 0; i < 6; i++) Duck(ducks.transform, i);
        }

        static void Duck(Transform ducks, int i)
        {
            bool drake = i % 2 == 0;
            Transform duck = Group("Duck", ducks, ParkMap.Water + new Vector3(i * 1.2f - 3f, ParkMap.WaterLevel, 4f + i % 3));
            duck.localScale = Vector3.one * (i == 5 ? 0.6f : 1f);
            Material body = Surface(drake ? "Drake" : "Duck", "WoodPale", drake ? new Color(0.72f, 0.70f, 0.66f) : new Color(0.62f, 0.45f, 0.28f), 0.15f);
            Material head = drake ? Plain("Drake Head", new Color(0.05f, 0.27f, 0.16f), 0.6f) : body;
            Put("Body", duck, Cushion(new Vector3(0.2f, 0.17f, 0.42f), 1.3f, 0.02f, 1420 + i, 0.4f), body, new Vector3(0f, -0.05f, 0f));
            Put("Tail", duck, Box(new Vector3(0.08f, 0.03f, 0.12f), 0.004f, 1421, 0.4f), body, new Vector3(0f, 0.08f, -0.2f), new Vector3(35f, 0f, 0f));
            Put("Neck", duck, Cable(new[] { new Vector3(0f, 0.04f, 0.13f), new Vector3(0f, 0.17f, 0.18f) }, 0.035f), head, Vector3.zero);
            Put("Head", duck, Cushion(new Vector3(0.1f, 0.1f, 0.13f), 1.2f, 0.01f, 1422, 0.4f), head, new Vector3(0f, 0.15f, 0.2f));
            Put("Beak", duck, Box(new Vector3(0.05f, 0.02f, 0.07f), 0.002f, 1423, 0.4f), Plain("Duck Beak", new Color(0.86f, 0.56f, 0.12f), 0.4f), new Vector3(0f, 0.175f, 0.295f));
            foreach (Transform part in duck) part.gameObject.isStatic = false;
        }

        // ---------- The bridge ----------

        // On the bridge's path. across: metres to the outside.
        static Vector3 OnDeck(float along, float across)
        {
            float angle = along / ParkMap.Radius, r = ParkMap.Radius + across;
            return new Vector3(Mathf.Sin(angle) * r, ParkMap.Deck(along), -ParkMap.Apart - Mathf.Cos(angle) * r);
        }

        static void BuildBridge(Transform spots)
        {
            const float Half = ParkMap.BridgeHalf, Wide = ParkMap.DeckHalf;
            Transform bridge = Group("Bridge", Cell(0f, -60f), Vector3.zero);
            int planks = Mathf.RoundToInt(Half * 2f / 0.27f);
            for (int i = 0; i < planks; i++)
            {
                float along = Mathf.Lerp(-Half, Half, (i + 0.5f) / planks);
                Vector3 at = OnDeck(along, 0f), slope = OnDeck(along + 0.1f, 0f) - OnDeck(along - 0.1f, 0f);
                Transform plank = Group("Plank", bridge, at);
                plank.localRotation = Quaternion.LookRotation(-slope, Vector3.up);
                Put("Plank", plank, Box(new Vector3(Wide * 2f + 0.16f * Random(1430, i), 0.05f, 0.25f), 0.008f, 1431 + i, 0.9f), Planks, new Vector3(0f, -0.05f, 0f), new Vector3(0f, 1.6f * (Random(1432, i) - 0.5f), 0f));
            }
            int bay = Mathf.CeilToInt(ParkMap.BayRadius / 0.27f);
            for (int i = 0; i < bay; i++) // the round part
            {
                float z = (i + 0.5f) * 0.27f, half = Mathf.Sqrt(Mathf.Max(0.01f, ParkMap.BayRadius * ParkMap.BayRadius - z * z));
                Put("Bay plank", bridge, Box(new Vector3(half * 2f, 0.05f, 0.255f), 0.008f, 1500 + i, 0.9f), Planks, new Vector3(0f, ParkMap.Deck(0f) - 0.055f, ParkMap.BayZ - z));
            }

            // What you walk on: smooth, under the planks' tops.
            var floor = new Shape();
            const int Steps = 60;
            for (int i = 0; i <= Steps; i++)
            {
                float along = Mathf.Lerp(-Half - 0.3f, Half + 0.3f, (float)i / Steps);
                floor.Point(OnDeck(along, -Wide - 0.15f), Vector2.zero);
                floor.Point(OnDeck(along, Wide + 0.15f), Vector2.zero);
            }
            floor.Grid(1, Steps, 0); // seen from above: from its back side you'd fall straight through
            Walkable("Deck", floor);
            var round = new Shape();
            const int Around = 20;
            for (int ring = 0; ring <= 1; ring++)
            for (int i = 0; i <= Around; i++)
            {
                float angle = Mathf.PI * i / Around, r = ring * (ParkMap.BayRadius + 0.1f);
                round.Point(new Vector3(Mathf.Cos(angle) * r, ParkMap.Deck(0f), ParkMap.BayZ + 0.3f - Mathf.Sin(angle) * r), Vector2.zero);
            }
            round.Grid(Around, 1, 0);
            Walkable("Bay", round);

            void Walkable(string name, Shape shape)
            {
                var thing = new GameObject(name);
                thing.transform.SetParent(bridge, false);
                thing.AddComponent<MeshCollider>().sharedMesh = shape.ToMesh(name);
            }

            // The railings. On the outside there's the opening to the round part.
            float open = Mathf.Asin(ParkMap.BayRadius / (ParkMap.Radius + Wide)) * ParkMap.Radius;
            Rail(Along(-Half, Half, -Wide), 16);
            Rail(Along(-Half, -open, Wide), 7);
            Rail(Along(open, Half, Wide), 7);
            Rail(t => new Vector3(-Mathf.Cos(Mathf.PI * t) * ParkMap.BayRadius, ParkMap.Deck(0f), ParkMap.BayZ - Mathf.Sin(Mathf.PI * t) * ParkMap.BayRadius), 9);

            System.Func<float, Vector3> Along(float from, float to, float across) => t => OnDeck(Mathf.Lerp(from, to, t), across);

            void Rail(System.Func<float, Vector3> place, int parts)
            {
                for (int i = 0; i <= parts; i++)
                {
                    Vector3 at = place((float)i / parts);
                    Put("Post", bridge, Box(new Vector3(0.11f, 1.08f, 0.11f), 0.008f, 1520 + i, 0.8f), Dark, at);
                    Put("Pile", bridge, Box(new Vector3(0.16f, at.y + 1.3f, 0.16f), 0.01f, 1540 + i, 0.8f), Dark, new Vector3(at.x, -1.35f, at.z));
                    if (i == parts) break;
                    Vector3 next = place((i + 1f) / parts);
                    foreach (float y in new[] { 0.5f, 1.02f }) Bar("Rail", bridge, Dark, at + Vector3.up * y, next + Vector3.up * y, y > 1f ? 0.05f : 0.032f);
                    Bar("Beam", bridge, Dark, at + Vector3.down * 0.14f, next + Vector3.down * 0.14f, 0.09f);
                    Transform block = Group("Rail block", bridge, (at + next) / 2f);
                    block.localRotation = Quaternion.LookRotation(new Vector3(next.x - at.x, 0f, next.z - at.z));
                    Block("Rail block", block, new Vector3(0f, 0.9f, 0f), new Vector3(0.12f, 2.4f, (next - at).magnitude + 0.1f));
                }
            }

            foreach (float end in new[] { -1f, 1f })
            foreach (float side in new[] { -1f, 1f }) // stone at both ends, which also closes the gap to the shore
            {
                Vector3 at = OnDeck(end * (Half + 0.1f), side * (Wide + 0.42f));
                at.y = -0.1f;
                Transform pillar = Group("Pillar", bridge, at, end * -24f);
                Put("Pillar", pillar, Box(new Vector3(0.7f, 1.25f, 0.7f), 0.02f, 1560, 0.9f), Stone, Vector3.zero, default, true);
                Put("Pillar top", pillar, Box(new Vector3(0.84f, 0.12f, 0.84f), 0.015f, 1561, 0.9f), Stone, new Vector3(0f, 1.25f, 0f));
            }
        }

        // ---------- Where the busker plays ----------

        // The markers are what Busker and BuskSpot look for.
        static void BuildBuskersCorner(Transform spots, Transform alive)
        {
            float floor = ParkMap.Deck(0f), z = ParkMap.BayZ - 1.55f;
            Transform bridge = Cell(0f, -60f);
            Group("Busker Spot", spots, new Vector3(0f, floor, z), 0f);
            Group("Bridge Start", spots, new Vector3(-2.4f, floor, z + 5.2f), 155f); // for the notepad
            StoreGoods.Stool(bridge, new Vector3(-1.25f, floor, z - 0.75f), 20f);

            // An acoustic on its stand. It's a thing of its own, because it gets picked up.
            Transform stand = Group("Busker Stand", spots, new Vector3(1.35f, floor, z - 0.55f), 168f);
            foreach (float side in new[] { -1f, 1f })
            {
                Bar("Leg", stand, Iron, new Vector3(0f, 0.34f, 0.05f), new Vector3(side * 0.2f, 0.01f, -0.14f), 0.011f).gameObject.isStatic = false;
                Bar("Arm", stand, Iron, new Vector3(0f, 0.3f, 0.04f), new Vector3(side * 0.12f, 0.27f, -0.08f), 0.011f).gameObject.isStatic = false;
            }
            Bar("Pole", stand, Iron, new Vector3(0f, 0.01f, 0.19f), new Vector3(0f, 0.72f, 0.03f), 0.011f).gameObject.isStatic = false;
            GuitarModel guitar = GearFactory.Guitar(GuitarPresets.Acoustic);
            guitar.transform.SetParent(alive, false);
            guitar.name = "Busker Guitar";
            Transform rest = Group("Guitar Rest", stand, new Vector3(0f, 0.56f, -0.045f)); // neck up, leaning back
            rest.localRotation = Quaternion.Euler(8f, 0f, 0f) * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(0f, 0f, -90f);
            guitar.transform.SetPositionAndRotation(rest.position, rest.rotation);

            // The open case, for coins.
            Transform box = Group("Busker Case", spots, new Vector3(0f, floor, z + 1.35f), 90f);
            Material leather = Surface("Guitar Case", "Cloth", new Color(0.35f, 0.26f, 0.22f), 0.35f), plush = Surface("Case Plush", "Cloth", new Color(0.60f, 0.12f, 0.16f), 0.05f);
            Tray(box, leather, plush, Vector3.zero, 0f);
            Tray(box, leather, plush, new Vector3(0.25f, 0.13f, 0f), 1f);
            Pictures.Pin("ParkTips", box, 0.42f, 0.21f, new Vector3(-0.1f, 0.2f, -0.32f), 90f, 4f).gameObject.isStatic = false;
            Material[] money = { Brass, Plain("Coin", new Color(0.72f, 0.72f, 0.74f), 0.6f, 0.7f) };
            for (int i = 0; i < 5; i++) // five smooth stones. You never know
                Put("Stone", box, Cushion(new Vector3(0.05f, 0.032f, 0.06f), 1.1f, 0.05f, 1585 + i, 0.4f), Stone, new Vector3(-0.13f + 0.012f * (i % 2), 0.03f, 0.3f + i * 0.045f)).gameObject.isStatic = false;
            for (int i = 0; i < 12; i++)
                Put("Coin", box, Turned(new[] { new Vector2(0.014f, 0f), new Vector2(0.014f, 0.004f), new Vector2(0f, 0.004f) }, 9, 0f, 1), money[i % 2], new Vector3(0.24f * (Random(1580, i) - 0.5f), 0.032f, 0.75f * (Random(1581, i) - 0.5f))).gameObject.isStatic = false;
            Block("Case block", box, new Vector3(0.08f, 0.15f, 0f), new Vector3(0.6f, 0.3f, 1.12f));

            WindmillBody leo = CharacterFactory.LeoPitt();
            leo.transform.SetParent(alive, false);
            leo.transform.SetPositionAndRotation(new Vector3(0f, floor, z), Quaternion.identity);
            leo.GetComponentInChildren<HairLocks>().Restart(); // the hair was made at the old position
            var busker = new GameObject("Busker").AddComponent<Busker>();
            busker.transform.SetParent(alive, false);
            busker.body = leo;
            busker.guitar = guitar;
            busker.strap = Plain("Guitar Strap", new Color(0.16f, 0.13f, 0.12f), 0.3f);
            busker.pick = Plain("Guitar Pick", new Color(0.95f, 0.75f, 0.2f), 0.6f);
            var spot = VenueSetup.Spot<BuskSpot>(spots, "Busk", stand.position + Vector3.up * 0.6f, new Vector3(0.8f, 1.3f, 0.8f));
            spot.busker = busker;
        }

        // Half of the case. lid 1 = standing open behind the other half.
        static void Tray(Transform box, Material leather, Material plush, Vector3 place, float lid)
        {
            Transform tray = Group("Half", box, place);
            if (lid > 0f) tray.localRotation = Quaternion.Euler(0f, 0f, 78f);
            Put("Bottom", tray, Box(new Vector3(0.42f, 0.025f, 1.08f), 0.004f, 1570, 0.5f), leather, Vector3.zero).gameObject.isStatic = false;
            Put("Plush", tray, Sheet(0.38f, 1.04f, 0f, Whole), plush, new Vector3(0f, 0.028f, 0f), new Vector3(90f, 0f, 0f)).gameObject.isStatic = false;
            foreach (float side in new[] { -1f, 1f })
            {
                Put("Side", tray, Box(new Vector3(0.02f, 0.12f, 1.08f), 0.003f, 1571, 0.5f), leather, new Vector3(side * 0.205f, 0f, 0f)).gameObject.isStatic = false;
                Put("End", tray, Box(new Vector3(0.42f, 0.12f, 0.02f), 0.003f, 1572, 0.5f), leather, new Vector3(0f, 0f, side * 0.535f)).gameObject.isStatic = false;
            }
        }
    }

    // Two stone posts and an iron arch with two rings in it. It stands at both sides: in the park, and at the end of the street.
    public static class ParkGate
    {
        public const float Half = 1.9f; // from the middle to a post

        // +Z goes into the park.
        public static void Build(Transform at)
        {
            Material stone = Surface("Park Stone", "Concrete", new Color(0.70f, 0.66f, 0.62f), 0.12f);
            Material iron = Plain("Park Iron", new Color(0.13f, 0.14f, 0.15f), 0.45f, 0.5f), brass = Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f);
            Transform gate = Group("Park gate", at, Vector3.zero);
            foreach (float side in new[] { -1f, 1f })
            {
                Put("Post", gate, Box(new Vector3(0.62f, 2.5f, 0.62f), 0.025f, 1590, 0.9f), stone, new Vector3(side * (Half + 0.31f), 0f, 0f), default, true);
                Put("Post top", gate, Box(new Vector3(0.78f, 0.14f, 0.78f), 0.015f, 1591, 0.9f), stone, new Vector3(side * (Half + 0.31f), 2.5f, 0f));
                Put("Ball", gate, Cushion(new Vector3(0.42f, 0.42f, 0.42f), 1f, 0.02f, 1592, 0.8f), stone, new Vector3(side * (Half + 0.31f), 2.62f, 0f));
                // The gates stand open, and grass grows through them.
                Transform wing = Group("Wing", gate, new Vector3(side * (Half - 0.02f), 0.06f, 0.2f), side * -76f);
                for (int i = 0; i <= 9; i++) Bar("Bar", wing, iron, new Vector3(side * -i * 0.19f, 0f, 0f), new Vector3(side * -i * 0.19f, 1.65f + 0.35f * Mathf.Sin(i / 9f * Mathf.PI * 0.5f), 0f), 0.016f);
                foreach (float y in new[] { 0.15f, 1.5f }) Bar("Bar", wing, iron, new Vector3(0f, y, 0f), new Vector3(side * -1.71f, y, 0f), 0.022f);
                Block("Wing block", wing, new Vector3(side * -0.86f, 1f, 0f), new Vector3(1.75f, 2f, 0.1f));
            }
            foreach (float r in new[] { 2.05f, 2.3f })
            {
                var arch = new Vector3[17];
                for (int i = 0; i < arch.Length; i++)
                {
                    float angle = Mathf.PI * i / (arch.Length - 1f);
                    arch[i] = new Vector3(Mathf.Cos(angle) * r, 2.6f + Mathf.Sin(angle) * (r - 0.75f), 0f);
                }
                Put("Arch", gate, Cable(arch, 0.03f), iron, Vector3.zero);
            }
            foreach (float side in new[] { -0.21f, 0.21f })
            {
                var ring = new Vector3[25];
                for (int i = 0; i < ring.Length; i++)
                {
                    float angle = 2f * Mathf.PI * i / (ring.Length - 1f);
                    ring[i] = new Vector3(side + Mathf.Cos(angle) * 0.42f, 3.45f + Mathf.Sin(angle) * 0.42f, 0f);
                }
                Put("Ring", gate, Cable(ring, 0.028f), brass, Vector3.zero);
            }
        }
    }
}
