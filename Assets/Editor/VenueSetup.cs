using System.Collections.Generic;
using System.IO;
using Shredmancer.Room;
using Shredmancer.Venue;
using Shredmancer.Windmill;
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
    // Adds the menu item  Shredmancer > Scenes > Create Venue Scene.
    // The Lion's Den: a small club with a stage for five. This file has the building, the light
    // and the things you press E on. The stage is in VenueStage, the rest in VenueProps, the band in VenueBand.
    public static class VenueSetup
    {
        const string ScenePath = "Assets/Scenes/Venue.unity";

        // Metres. The band faces +Z, and the stage starts at StageFront and runs back to the wall.
        public const float Side = 6.4f, Back = -6.6f, Front = 7.8f, Height = 4.8f;
        public const float StageSide = 4.4f, StageFront = -0.6f, StageHeight = 0.8f;

        [MenuItem("Shredmancer/Scenes/Create Venue Scene")]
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
                !EditorUtility.DisplayDialog("Replace the venue scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Build();

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Venue] Scene saved to " + ScenePath + ". Press Play and click in the Game view. The desks at the back and the set lists on the stage start the band.");
        }

        public static void Build()
        {
            Transform venue = new GameObject("The Lion's Den").transform;
            BuildShell(venue);
            StageShow show = VenueStage.Build(venue);
            VenueProps.Build(venue);
            Light[] house = BuildHouseLights(venue);

            var bandObject = new GameObject("Band Show", typeof(AudioSource));
            var metronome = bandObject.AddComponent<Metronome>();
            var band = bandObject.AddComponent<BandShow>();
            band.show = show;
            band.metronome = metronome;
            band.houseLights = house;
            VenueBand.Place(venue, band);

            Transform start = Group("Player Start", venue, new Vector3(2.2f, 0f, 6.6f), 192f);
            RoomPlayer player = RoomGameplaySetup.BuildPlayer(start, RoomGameplaySetup.BuildHud());
            PitSetup.Place(venue, band, player); // after the band, because the crowd borrows from it
            BuildSpots(venue, band);
        }

        static void BuildShell(Transform venue)
        {
            Transform shell = Group("Building", venue, Vector3.zero);
            Material brick = Painted("Brick", Color.white, 0.18f);
            Material ceiling = Surface("Venue Ceiling", "Concrete", new Color(0.22f, 0.20f, 0.23f), 0.05f);
            float depth = Front - Back, middle = (Front + Back) / 2f, half = Height / 2f;

            // The worn part of the floor is one big picture. Under and beside the stage it's plain.
            const float floorWidth = Side * 2f, floorDepth = Front - StageFront;
            Closed(Put("Pit floor", shell, Sheet(floorWidth, floorDepth, 0f, Whole), Painted("PitFloor", Color.white, 0.38f), new Vector3(0f, 0f, StageFront + floorDepth / 2f), new Vector3(90f, 180f, 0f)));
            Closed(Put("Floor beside the stage", shell, Sheet(floorWidth, StageFront - Back, 0f, Tiles(floorWidth, StageFront - Back, 2.5f)), Surface("Venue Side Floor", "Concrete", new Color(0.36f, 0.33f, 0.35f), 0.2f), new Vector3(0f, 0f, (StageFront + Back) / 2f), new Vector3(90f, 0f, 0f)));
            Closed(Put("Ceiling", shell, Sheet(floorWidth, depth, 0f, Tiles(floorWidth, depth, 3f)), ceiling, new Vector3(0f, Height, middle), new Vector3(-90f, 0f, 0f)));

            Closed(Put("Left wall", shell, Sheet(depth, Height, 0f, Tiles(depth, Height, 2.4f)), brick, new Vector3(Side, half, middle), new Vector3(0f, 90f, 0f)));
            Closed(Put("Right wall", shell, Sheet(depth, Height, 0f, Tiles(depth, Height, 2.4f)), brick, new Vector3(-Side, half, middle), new Vector3(0f, -90f, 0f)));
            Closed(Put("Stage wall", shell, Sheet(floorWidth, Height, 0f, Tiles(floorWidth, Height, 2.4f)), brick, new Vector3(0f, half, Back), new Vector3(0f, 180f, 0f)));
            Closed(Put("Entrance wall", shell, Sheet(floorWidth, Height, 0f, Tiles(floorWidth, Height, 2.4f)), brick, new Vector3(0f, half, Front)));

            Block("Floor block", shell, new Vector3(0f, -0.25f, middle), new Vector3(floorWidth + 1f, 0.5f, depth + 1f));
            Block("Left block", shell, new Vector3(Side + 0.25f, half, middle), new Vector3(0.5f, Height, depth));
            Block("Right block", shell, new Vector3(-Side - 0.25f, half, middle), new Vector3(0.5f, Height, depth));
            Block("Stage block", shell, new Vector3(0f, half, Back - 0.25f), new Vector3(floorWidth, Height, 0.5f));
            Block("Entrance block", shell, new Vector3(0f, half, Front + 0.25f), new Vector3(floorWidth, Height, 0.5f));

            // Beams and pipes that make it feel like a basement.
            Material wood = Surface("Venue Beam", "WoodDark", new Color(0.5f, 0.46f, 0.46f), 0.15f);
            for (int i = 0; i < 8; i++)
                Put("Beam", shell, Box(new Vector3(floorWidth, 0.24f, 0.16f), 0.02f, 400 + i, 0.9f), wood, new Vector3(0f, Height - 0.24f, Back + 1.2f + i * 1.75f));
            Material pipe = Surface("Venue Pipe", "Enamel", new Color(0.42f, 0.30f, 0.25f), 0.35f);
            Bar("Pipe", shell, pipe, new Vector3(5.7f, 4.35f, Back), new Vector3(5.7f, 4.35f, Front), 0.09f);
            Bar("Pipe", shell, pipe, new Vector3(5.42f, 4.42f, Back), new Vector3(5.42f, 4.42f, Front), 0.045f);
            Bar("Pipe", shell, pipe, new Vector3(-6.2f, 0f, 1.1f), new Vector3(-6.2f, Height, 1.1f), 0.07f);
        }

        // How many copies of a picture fit, when one covers "tile" metres.
        public static Rect Tiles(float width, float height, float tile) => new Rect(0f, 0f, width / tile, height / tile);

        // Only drawn from inside, but light from outside still has to stop there.
        public static void Closed(Transform wall) => wall.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;

        static Light[] BuildHouseLights(Transform venue)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.22f, 0.26f);
            RenderSettings.reflectionIntensity = 0.2f;

            Transform lights = Group("House lights", venue, Vector3.zero);
            Material shade = Surface("Lamp Shade", "Enamel", new Color(0.14f, 0.22f, 0.18f), 0.5f);
            Material black = Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
            Material bulb = Glowing("Bulb Glow", null, new Color(1f, 0.86f, 0.58f));
            var house = new List<Light>();
            foreach (Vector3 place in new[] { new Vector3(5.0f, 2.35f, 2.4f), new Vector3(5.0f, 2.35f, 4.6f), new Vector3(-4.9f, 2.45f, 3.9f), new Vector3(0f, 2.9f, 6.5f) })
            {
                Transform lamp = Group("Hanging lamp", lights, place);
                Bar("Cord", lamp, black, new Vector3(0f, 0.16f, 0f), new Vector3(0f, Height - place.y, 0f), 0.008f);
                NoShadow(Put("Shade", lamp, Turned(new[] { new Vector2(0.21f, 0f), new Vector2(0.17f, 0.07f), new Vector2(0.05f, 0.14f), new Vector2(0.03f, 0.2f), new Vector2(0f, 0.2f) }, 18, 0.03f, 410), shade, Vector3.zero));
                NoShadow(Put("Bulb", lamp, Cushion(Vector3.one * 0.09f, 1f, 0f, 1, 1f), bulb, new Vector3(0f, -0.02f, 0f)));
                house.Add(Lamp("Lamp light", lamp, new Vector3(0f, -0.12f, 0f), new Color(1f, 0.70f, 0.40f), 1.9f, 8f));
            }
            return house.ToArray();
        }

        // ---- things you press E on

        // The offsets are for a bigger building, where those things stand further away.
        public static void BuildSpots(Transform venue, BandShow band, Vector3 desks = default, Vector3 bar = default, Vector3 door = default)
        {
            Transform spots = Group("Spots", venue, Vector3.zero);

            var lightDesk = Spot<LightDeskSpot>(spots, "Light desk spot", VenueProps.LightDesk + desks, new Vector3(1f, 0.7f, 0.7f));
            lightDesk.band = band;
            var soundDesk = Spot<SongSpot>(spots, "Sound desk spot", VenueProps.SoundDesk + desks, new Vector3(1.4f, 0.7f, 0.7f));
            soundDesk.band = band;
            foreach (Vector3 place in VenueStage.SetLists)
                Spot<SongSpot>(spots, "Set list spot", place, new Vector3(0.9f, 0.5f, 0.9f)).band = band;

            Read(spots, "Trash can", VenueProps.BackstageTrash + door + Vector3.up * 0.3f, new Vector3(0.6f, 0.8f, 0.6f), "look in the trash can", "Empty. Clean, even. As if it's waiting for something.");
            Read(spots, "Reserved place", new Vector3(-Side + 0.1f, 1.4f, VenueProps.BackstageDoorZ + 1.02f) + door, new Vector3(0.4f, 0.5f, 0.6f), "read the plate", "Reserved, F. S. The bricks under it are worn smooth. Somebody leans here.");
            Read(spots, "Sandwich", VenueProps.Sandwich + desks, new Vector3(0.4f, 0.4f, 0.4f), "take the sandwich", "Don't. You want to hear yourself tonight.");
            Read(spots, "Lantern", VenueProps.Lantern + desks + Vector3.up * 0.15f, new Vector3(0.35f, 0.5f, 0.35f), "blow out the lantern", "It leans away from your breath and goes on burning.");
            Read(spots, "Ladder", VenueStage.LadderFoot + Vector3.up * 1.1f, new Vector3(0.7f, 1.6f, 0.7f), "climb the ladder", "You count twelve rungs. Something up there coos.");
            Read(spots, "Dipping cup", VenueProps.TipCup + bar, new Vector3(0.35f, 0.4f, 0.35f), "tip the bar", "It's a dipping cup from Animal Kingdom. You'd rather not.");
        }

        public static T Spot<T>(Transform parent, string name, Vector3 position, Vector3 size) where T : RoomSpot
        {
            var spot = Group(name, parent, position).gameObject.AddComponent<T>();
            spot.boxCentre = Vector3.zero;
            spot.boxSize = size;
            return spot;
        }

        static void Read(Transform parent, string name, Vector3 position, Vector3 size, string prompt, string line)
        {
            var spot = Spot<ReadSpot>(parent, name, position, size);
            spot.prompt = prompt;
            spot.line = line;
        }
    }
}
