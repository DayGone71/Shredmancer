using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;

namespace Shredmancer.EditorTools
{
    // Adds the menu item  Shredmancer > Scenes > Create Practice Room Scene.
    // This file has the room itself: walls, window, door, lights and the marked spots.
    // The furniture is in PracticeRoomProps.
    public static class PracticeRoomSetup
    {
        const string ScenePath = "Assets/Scenes/PracticeRoom.unity";

        // Metres. The middle of the floor is at 0, 0, 0 and the window wall is at +Z.
        public const float East = 3.2f, North = 2.6f, Height = 2.7f;
        const float WindowLeft = -0.45f, WindowRight = 0.65f, WindowBottom = 0.95f, WindowTop = 2.2f;

        [MenuItem("Shredmancer/Scenes/Create Practice Room Scene")]
        static void CreateScene()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Still playing", "Press Play again to stop, then run this menu item.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Replace the practice room scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Build();
            RoomGameplaySetup.AddTo(scene); // the player, Vargoth and the things you press E on

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) return;
            RoomGameplaySetup.ConnectScenes();
            Debug.Log("[Practice Room] Scene saved to " + ScenePath + ". Press Play and click in the Game view.");
        }

        // The whole room under one object, without a camera, player or characters.
        public static Transform Build()
        {
            Transform room = new GameObject("Practice Room").transform;
            BuildSpots(room);
            BuildShell(room);
            BuildWindow(room);
            BuildLights(room);
            PracticeRoomProps.Build(room);
            return room;
        }

        // Places the game looks up by name. +Z is the way that thing faces.
        static void BuildSpots(Transform room)
        {
            Transform spots = Group("Spots", room, Vector3.zero);
            Group("Player Start", spots, new Vector3(-1.45f, 0f, -1.35f), 45f);
            Group("Guitar Spot", spots, PracticeRoomProps.Guitar, 145f);
            Group("Amp Spot", spots, PracticeRoomProps.Amp, 172f);
            Group("Vargoth Spot", spots, PracticeRoomProps.Vargoth, 180f);
            Group("Duel Spot", spots, PracticeRoomProps.Challenger, 180f);
            Transform view = Group("Duel Camera", spots, new Vector3(0.5f, 1.35f, -2.4f), 0f); // both duellists, with the window wall behind them
            view.localRotation = Quaternion.Euler(4f, 0f, 0f);
            Group("Door Spot", spots, new Vector3(PracticeRoomProps.DoorX, 0f, -North + 0.5f), 0f);
        }

        static void BuildShell(Transform room)
        {
            Transform shell = Group("Walls", room, Vector3.zero);
            var whole = new Rect(0f, 0f, 1f, 1f);

            Solid(Put("Floor", shell, Sheet(East * 2f, North * 2f, 0f, whole), Surface("Carpet", "Carpet", Color.white, 0.05f), Vector3.zero, new Vector3(90f, 0f, 0f)));
            Solid(Put("Ceiling", shell, Sheet(East * 2f, North * 2f, 0f, whole), Surface("Ceiling", "Ceiling", Color.white, 0.05f), new Vector3(0f, Height, 0f), new Vector3(-90f, 0f, 0f)));

            float middle = Height / 2f;
            Solid(Put("East wall", shell, Sheet(North * 2f, Height, 0f, whole), Surface("Wall East", "WallEast", Color.white, 0.12f), new Vector3(East, middle, 0f), new Vector3(0f, 90f, 0f)));
            Solid(Put("South wall", shell, Sheet(East * 2f, Height, 0f, whole), Surface("Wall South", "WallSouth", Color.white, 0.12f), new Vector3(0f, middle, -North), new Vector3(0f, 180f, 0f)));
            Solid(Put("West wall", shell, Sheet(North * 2f, Height, 0f, whole), Surface("Wall West", "WallWest", Color.white, 0.12f), new Vector3(-East, middle, 0f), new Vector3(0f, -90f, 0f)));

            // The north wall is four pieces around the window.
            Material north = Surface("Wall North", "WallNorth", Color.white, 0.12f);
            NorthPiece(shell, north, -East, WindowLeft, 0f, Height);
            NorthPiece(shell, north, WindowRight, East, 0f, Height);
            NorthPiece(shell, north, WindowLeft, WindowRight, 0f, WindowBottom);
            NorthPiece(shell, north, WindowLeft, WindowRight, WindowTop, Height);

            Block("Floor block", shell, new Vector3(0f, -0.25f, 0f), new Vector3(7f, 0.5f, 6f));
            Block("Ceiling block", shell, new Vector3(0f, Height + 0.25f, 0f), new Vector3(7f, 0.5f, 6f));
            Block("East block", shell, new Vector3(East + 0.25f, middle, 0f), new Vector3(0.5f, Height, 6f));
            Block("West block", shell, new Vector3(-East - 0.25f, middle, 0f), new Vector3(0.5f, Height, 6f));
            Block("North block", shell, new Vector3(0f, middle, North + 0.25f), new Vector3(7f, Height, 0.5f));
            Block("South block", shell, new Vector3(0f, middle, -North - 0.25f), new Vector3(7f, Height, 0.5f));

            Material skirting = Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
            Put("Skirting", shell, Box(new Vector3(East * 2f, 0.11f, 0.03f), 0.006f, 1, 0.6f), skirting, new Vector3(0f, 0f, North - 0.012f));
            Put("Skirting", shell, Box(new Vector3(North * 2f, 0.11f, 0.03f), 0.006f, 2, 0.6f), skirting, new Vector3(East - 0.012f, 0f, 0f), new Vector3(0f, 90f, 0f));
            Put("Skirting", shell, Box(new Vector3(North * 2f, 0.11f, 0.03f), 0.006f, 3, 0.6f), skirting, new Vector3(-East + 0.012f, 0f, 0f), new Vector3(0f, 90f, 0f));
            Put("Skirting", shell, Box(new Vector3(4.55f, 0.11f, 0.03f), 0.006f, 4, 0.6f), skirting, new Vector3(-0.92f, 0f, -North + 0.012f));
            Put("Skirting", shell, Box(new Vector3(0.8f, 0.11f, 0.03f), 0.006f, 5, 0.6f), skirting, new Vector3(2.8f, 0f, -North + 0.012f));
        }

        static void NorthPiece(Transform shell, Material wall, float left, float right, float bottom, float top)
        {
            var image = new Rect((left + East) / (East * 2f), bottom / Height, (right - left) / (East * 2f), (top - bottom) / Height);
            Solid(Put("North wall", shell, Sheet(right - left, top - bottom, 0f, image), wall, new Vector3((left + right) / 2f, (bottom + top) / 2f, North)));
        }

        // Walls are only drawn from the inside, but they still have to stop light from outside.
        static void Solid(Transform wall) => wall.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;

        static void BuildWindow(Transform room)
        {
            Transform window = Group("Window", room, new Vector3((WindowLeft + WindowRight) / 2f, 0f, North));
            float width = WindowRight - WindowLeft, tall = WindowTop - WindowBottom;
            Material frame = Surface("Chipped Paint", "Enamel", new Color(0.62f, 0.58f, 0.5f), 0.3f);

            Put("Sill", window, Box(new Vector3(width + 0.2f, 0.045f, 0.24f), 0.008f, 11, 0.7f), frame, new Vector3(0f, WindowBottom - 0.04f, 0.02f));
            Put("Top", window, Box(new Vector3(width + 0.12f, 0.08f, 0.14f), 0.008f, 12, 0.7f), frame, new Vector3(0f, WindowTop - 0.03f, 0.03f));
            for (int side = -1; side <= 1; side += 2)
                Put("Side", window, Box(new Vector3(0.08f, tall, 0.14f), 0.008f, 14 + side, 0.7f), frame, new Vector3(side * width / 2f, WindowBottom, 0.03f));
            Put("Bar", window, Box(new Vector3(0.045f, tall, 0.05f), 0.006f, 16, 0.7f), frame, new Vector3(0.02f, WindowBottom, 0.06f));
            Put("Bar", window, Box(new Vector3(width, 0.05f, 0.05f), 0.006f, 17, 0.7f), frame, new Vector3(0f, WindowBottom + tall * 0.52f, 0.05f), new Vector3(0f, 0f, 0.6f));

            // Blinds that gave up on one side.
            Material blind = Surface("Blinds", "Enamel", new Color(0.72f, 0.66f, 0.52f), 0.25f);
            for (int i = 0; i < 9; i++)
                Put("Blind", window, Box(new Vector3(width - 0.04f, 0.006f, 0.05f), 0.004f, 20 + i, 0.7f), blind,
                    new Vector3(0f, WindowTop - 0.06f - i * 0.035f, -0.055f), new Vector3(28f, 0f, -i * 1.1f));

            // Across the street: the laundromat.
            Transform outside = Group("Outside", window, new Vector3(0f, 0f, 3.4f));
            Transform street = Put("Street", outside, Sheet(8f, 6f, 0f, new Rect(0f, 0f, 1f, 1f)), Glowing("Street At Night", "Night", Color.white), new Vector3(-0.9f, 1.6f, 0f));
            Transform sign = Put("Neon Sign", outside, Sheet(1.6f, 0.8f, 0f, new Rect(0f, 0f, 1f, 1f)), Glowing("Neon Sign", "NeonSign", Color.white * 1.15f), new Vector3(-0.22f, 1.5f, -0.05f), new Vector3(0f, 0f, -1.5f));
            NoShadow(street);
            NoShadow(sign);

            Group("Window Smoke", window, new Vector3(0f, WindowBottom + 0.04f, 0.02f), 180f); // rolls in over the sill

            // The sign's light falls in through the window.
            Light neon = Lamp("Window Light", outside, new Vector3(0.2f, 2.75f, -1.1f), new Color(1f, 0.22f, 0.62f), 5.5f, 9f, true);
            neon.type = LightType.Spot;
            neon.spotAngle = 74f;
            neon.transform.LookAt(room.TransformPoint(new Vector3(0f, 0.2f, 0.9f)));
            Flicker(neon, sign, 0.08f, 9f, 0.3f);
        }

        static void BuildLights(Transform room)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.215f, 0.26f);
            RenderSettings.reflectionIntensity = 0.25f;

            // One bare bulb on a cord.
            Transform bulb = Group("Bare bulb", room, new Vector3(-0.55f, 2.12f, 0.1f));
            Put("Cord", bulb, Cable(new[] { new Vector3(0.03f, Height - 2.12f, 0f), new Vector3(0.015f, 0.4f, 0.01f), new Vector3(0f, 0.13f, 0f) }, 0.006f), Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f), Vector3.zero);
            Transform socket = Put("Socket", bulb, Turned(new[] { new Vector2(0.024f, 0.06f), new Vector2(0.024f, 0.12f), new Vector2(0.008f, 0.14f) }, 10, 0f, 1), Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f), Vector3.zero);
            Transform glass = Put("Glass", bulb, Turned(new[] { new Vector2(0f, -0.05f), new Vector2(0.026f, -0.043f), new Vector2(0.04f, -0.015f), new Vector2(0.038f, 0.012f), new Vector2(0.02f, 0.06f) }, 14, 0.02f, 2), Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f)), Vector3.zero);
            NoShadow(socket);
            NoShadow(glass);
            Lamp("Bulb light", bulb, new Vector3(0f, -0.02f, 0f), new Color(1f, 0.76f, 0.48f), 2.4f, 8.5f, true);
        }
    }
}
