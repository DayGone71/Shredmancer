using System.Collections.Generic;
using System.IO;
using Shredmancer.Pit;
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
    // Adds the menu item  Shredmancer > Scenes > Create Big Venue Scene.
    // A plain hall more than four times the size of The Lion's Den, with most of the floor left to the crowd.
    // The stage, the band, the bar and the desks are the club's own, so changes to those show up in both.
    //
    // To keep it fast with a lot of people in it: the scenery is glued together (SceneMerger), and the
    // stage lights only shine on the stage. The crowd gets the house lights and one light from the show.
    public static class BigVenueSetup
    {
        const string ScenePath = "Assets/Scenes/BigVenue.unity";

        // Metres. The stage stands exactly where it does in the club, so the band faces +Z.
        const float Side = 13f, Back = VenueSetup.Back, Front = 24f, Height = 6.4f;
        const float DeskZ = 17f, BarZ = 8f, SecondBarZ = 14.1f, MerchZ = 8f, EntranceX = 6f;

        const int Frames = 4;
        const float FirstFrame = -2.4f, FrameGap = 6.6f; // these miss the bar, the merch and the door

        const int StageLayer = 8; // for the stage and the band. It doesn't need a name.

        // How far these moved, compared to the club.
        static readonly Vector3 Desks = new Vector3(0f, 0f, DeskZ - VenueProps.DeskZ);
        static readonly Vector3 Bar = new Vector3(Side - VenueSetup.Side, 0f, BarZ - VenueProps.BarZ);
        static readonly Vector3 Door = new Vector3(VenueSetup.Side - Side, 0f, 0f);

        [MenuItem("Shredmancer/Scenes/Create Big Venue Scene")]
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
                !EditorUtility.DisplayDialog("Replace the big venue scene?",
                    ScenePath + " already exists. Replacing it loses any changes you made to it.",
                    "Replace", "Cancel")) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Build();

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.Log("[Big Venue] Scene saved to " + ScenePath + ". Press Play and click in the Game view. The house light switches are beside the bar and at the sound table.");
        }

        public static void Build()
        {
            Transform venue = new GameObject("The Big Venue").transform;
            BuildShell(venue);
            StageShow show = VenueStage.Build(venue, Height);
            BuildSpeakers(show.transform);

            VenueProps.Prepare();
            Transform props = Group("Props", venue, Vector3.zero);
            VenueProps.BuildBar(Group("Bar", props, new Vector3(Side, 0f, BarZ), -90f), "NeonMaze", "Permit_Maze");
            VenueProps.BuildBar(Group("Second bar", props, new Vector3(-Side, 0f, SecondBarZ), 90f), "NeonMaze", "Permit_Again", 60);
            VenueProps.BuildDesks(Group("Sound and light", props, Desks));
            VenueProps.BuildMerch(Group("Merch table", props, new Vector3(-Side + 0.55f, 0f, MerchZ), 90f));
            VenueProps.BuildBackstageDoor(Group("Backstage door", props, new Vector3(-Side, 0f, VenueProps.BackstageDoorZ), 90f));
            VenueProps.BuildEntrance(Group("Entrance", props, new Vector3(EntranceX, 0f, Front), 180f));
            BuildPosters(Group("Posters", props, Vector3.zero));
            foreach (Light light in props.GetComponentsInChildren<Light>()) light.range = Mathf.Min(light.range, 5f); // they only have to light their own corner

            HouseLights house = BuildHouseLights(venue);

            var bandObject = new GameObject("Band Show", typeof(AudioSource));
            var metronome = bandObject.AddComponent<Metronome>();
            var band = bandObject.AddComponent<BandShow>();
            band.show = show;
            band.metronome = metronome;
            band.houseLights = new Light[0]; // only the switches do that here
            VenueBand.Place(venue, band);
            bandObject.AddComponent<MergeBodies>().people = new[]
            {
                band.guitarists[0].transform, band.guitarists[1].transform, band.guitarists[2].transform, band.drummer.transform, band.singer.transform,
            };

            Light spill = Spotlight("Light from the show", venue, new Vector3(0f, 5.6f, -0.4f), new Vector3(0f, 0f, 8f), Color.white, 13f, 24f, 116f);
            var colours = spill.gameObject.AddComponent<ShowSpill>();
            colours.band = band;
            colours.show = show;

            Transform start = Group("Player Start", venue, new Vector3(3f, 0f, 22f), 188f);
            RoomPlayer player = RoomGameplaySetup.BuildPlayer(start, RoomGameplaySetup.BuildHud());

            VenueSetup.BuildSpots(venue, band, Desks, Bar, Door);
            var tips = VenueSetup.Spot<ReadSpot>(venue, "Second dipping cup", new Vector3(-Side + 1.54f, 1.2f, SecondBarZ - 0.05f), new Vector3(0.35f, 0.4f, 0.35f));
            tips.prompt = "tip this bar too";
            tips.line = "Another dipping cup. Or the same one. You could have sworn you came from the other side.";
            PitSetup.Place(venue, band, player, new PitSetup.Floor
            {
                area = new Rect(-9f, 0.6f, 18f, 14f), middle = new Vector3(0f, 0f, 5.5f), radius = 2.5f, stage = new Vector3(0f, 0f, -2f), crowdSize = 120,
                hangingAround = 26, hall = new Rect(-Side, -0.5f, Side * 2f, Front + 0.5f), spots = HangOuts(),
            });
            Transform switches = Group("House light switches", venue, Vector3.zero);
            Switch(switches, house, new Vector3(Side - 0.03f, 1.4f, BarZ - 2.75f), -90f, false);
            Switch(switches, house, new Vector3(2.3f, 1.2f, DeskZ), 0f, true);

            foreach (Transform part in props) SceneMerger.Merge(part);
            foreach (Transform part in switches) SceneMerger.Merge(part);
            SceneMerger.Merge(show.transform);
            SplitTheLight(venue, show.transform, venue.Find("Band"), venue.Find("Stage wall"));
        }

        // Where people go when they've had enough of the band for a moment.
        static CrowdSpot[] HangOuts()
        {
            var places = new PitSetup.HangOuts();
            places.Bar(new Vector3(-Side, 0f, SecondBarZ), 90f);
            places.Bar(new Vector3(Side, 0f, BarZ));
            foreach (float z in new[] { 1.3f, 2.7f, 5.6f, 20.2f }) places.Wall(new Vector3(-Side, 0f, z), 90f); // between the frames
            foreach (float z in new[] { 1.6f, 3.1f, 12.7f, 14.9f, 19.6f }) places.Wall(new Vector3(Side, 0f, z), -90f);
            foreach (float x in new[] { -8.5f, -4.6f, 1.2f }) places.Wall(new Vector3(x, 0f, Front), 180f);
            places.Friends(CrowdMove.Chat, new Vector3(-6.2f, 0f, 17.6f), 3, 40f);
            places.Friends(CrowdMove.Chat, new Vector3(-10.6f, 0f, 21.4f), 2, 110f);
            places.Friends(CrowdMove.Chat, new Vector3(6.4f, 0f, 17.2f), 3, 200f);
            places.Friends(CrowdMove.Chat, new Vector3(11f, 0f, 16.6f), 2, 15f);
            places.Friends(CrowdMove.Chat, new Vector3(-11f, 0f, 11.3f), 3, 80f);
            places.Friends(CrowdMove.Smoke, new Vector3(9.4f, 0f, 22.2f), 3, 160f); // by the door, which is nearly outside
            places.Friends(CrowdMove.Smoke, new Vector3(11.6f, 0f, 20.9f), 2, 70f);
            return places.Done;
        }

        // The stage lights shine on the stage and the band, and all the others on everything else.
        static void SplitTheLight(Transform venue, params Transform[] onStage)
        {
            foreach (Transform part in onStage) SceneMerger.SetLayer(part, StageLayer);
            foreach (Light light in venue.GetComponentsInChildren<Light>())
                light.cullingMask = light.gameObject.layer == StageLayer ? 1 << StageLayer : ~(1 << StageLayer);
        }

        static void BuildShell(Transform venue)
        {
            Transform shell = Group("Building", venue, Vector3.zero);
            Material brick = Painted("Brick", Color.white, 0.18f);
            Material floor = Surface("Big Venue Floor", "Concrete", new Color(0.48f, 0.44f, 0.45f), 0.3f);
            Material ceiling = Surface("Venue Ceiling", "Concrete", new Color(0.22f, 0.20f, 0.23f), 0.05f);
            float width = Side * 2f, depth = Front - Back, middle = (Front + Back) / 2f, half = Height / 2f;
            Rect longWall = VenueSetup.Tiles(depth, Height, 2.4f), shortWall = VenueSetup.Tiles(width, Height, 2.4f);

            VenueSetup.Closed(Put("Floor", shell, Sheet(width, depth, 0f, VenueSetup.Tiles(width, depth, 3.4f)), floor, new Vector3(0f, 0f, middle), new Vector3(90f, 0f, 0f)));
            VenueSetup.Closed(Put("Ceiling", shell, Sheet(width, depth, 0f, VenueSetup.Tiles(width, depth, 3f)), ceiling, new Vector3(0f, Height, middle), new Vector3(-90f, 0f, 0f)));
            VenueSetup.Closed(Put("Left wall", shell, Sheet(depth, Height, 0f, longWall), brick, new Vector3(Side, half, middle), new Vector3(0f, 90f, 0f)));
            VenueSetup.Closed(Put("Right wall", shell, Sheet(depth, Height, 0f, longWall), brick, new Vector3(-Side, half, middle), new Vector3(0f, -90f, 0f)));
            VenueSetup.Closed(Put("Entrance wall", shell, Sheet(width, Height, 0f, shortWall), brick, new Vector3(0f, half, Front)));
            VenueSetup.Closed(Put("Stage wall", venue, Sheet(width, Height, 0f, shortWall), brick, new Vector3(0f, half, Back), new Vector3(0f, 180f, 0f)));

            Block("Floor block", shell, new Vector3(0f, -0.25f, middle), new Vector3(width + 1f, 0.5f, depth + 1f));
            Block("Left block", shell, new Vector3(Side + 0.25f, half, middle), new Vector3(0.5f, Height, depth));
            Block("Right block", shell, new Vector3(-Side - 0.25f, half, middle), new Vector3(0.5f, Height, depth));
            Block("Stage block", shell, new Vector3(0f, half, Back - 0.25f), new Vector3(width, Height, 0.5f));
            Block("Entrance block", shell, new Vector3(0f, half, Front + 0.25f), new Vector3(width, Height, 0.5f));

            // One steel frame after another, and nothing standing in the middle.
            Transform frames = Group("Frames", shell, Vector3.zero);
            Material steel = Surface("Hall Steel", "Enamel", new Color(0.20f, 0.19f, 0.22f), 0.35f, 0.3f);
            for (int i = 0; i < Frames; i++)
            {
                float z = FirstFrame + i * FrameGap;
                Put("Beam", frames, Box(new Vector3(width, 0.34f, 0.22f), 0.01f, 800 + i, 0.9f), steel, new Vector3(0f, Height - 0.34f, z));
                for (int side = -1; side <= 1; side += 2)
                    Put("Post", frames, Box(new Vector3(0.22f, Height, 0.26f), 0.006f, 810 + i * 2 + side, 0.9f), steel, new Vector3(side * (Side - 0.11f), 0f, z), default, true);
            }
            SceneMerger.Merge(frames);
        }

        // The club's towers still stand beside the stage. These bigger ones fill the hall.
        static void BuildSpeakers(Transform stage)
        {
            Material box = Surface("Speaker Box", "Cloth", new Color(0.08f, 0.08f, 0.09f), 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform tower = Group("Big speakers", stage, new Vector3(side * 6.7f, 0f, -0.75f), -side * 6f);
                for (int i = 0; i < 3; i++)
                {
                    Transform part = Group("Speaker", tower, new Vector3(0f, i * 1.25f, 0f), side * (i - 1) * 1.2f);
                    Put("Box", part, Box(new Vector3(1.5f, 1.23f, 0.9f), 0.008f, 830 + i * 2 + side, 0.7f), box, Vector3.zero, default, true);
                    Put("Grille", part, Sheet(1.4f, 1.13f, 0f, Whole), Print("PaBox", 0.3f), new Vector3(0f, 0.615f, 0.462f), new Vector3(0f, 180f, 0f));
                }
            }
        }

        static void BuildPosters(Transform walls)
        {
            string[] bands = { "IronProphet", "VelvetVenom", "SlowEnd", "FourfoldFury", "Bonglords", "Skyforge" };
            for (int i = 0; i < 12; i++) // away from the bar, the merch and the frames
            {
                float z = i < 5 ? 0.2f + i * 0.86f : 12.2f + (i - 5) * 0.86f;
                if (Mathf.Abs(z - FirstFrame - Mathf.Round((z - FirstFrame) / FrameGap) * FrameGap) < 0.55f) continue;
                if (i < 5) VenueProps.Poster(walls, bands[i % 6], new Vector3(-Side + 0.015f, 1.65f + 0.12f * Random(97, i), z), -90f, i + 40);
                if (i >= 5) VenueProps.Poster(walls, bands[(i + 2) % 6], new Vector3(Side - 0.015f, 1.65f + 0.12f * Random(98, i), z), 90f, i + 60);
            }
        }

        static HouseLights BuildHouseLights(Transform venue)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight; // costs nothing, however many people there are
            RenderSettings.reflectionIntensity = 0.2f;

            Transform lights = Group("House lights", venue, Vector3.zero);
            Material shade = Surface("Lamp Shade", "Enamel", new Color(0.14f, 0.22f, 0.18f), 0.5f);
            Material black = Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
            Material bulb = Glowing("House Bulb Glow", null, new Color(1f, 0.86f, 0.58f));
            Transform fittings = Group("Fittings", lights, Vector3.zero), bulbs = Group("Bulbs", lights, Vector3.zero);
            var lamps = new List<Light>();
            for (int row = 0; row < 2; row++)
            for (int side = -1; side <= 1; side += 2)
            {
                var place = new Vector3(side * 6.2f, 5.2f, row == 0 ? 5.4f : 16f);
                Bar("Cord", fittings, black, place + Vector3.up * 0.3f, new Vector3(place.x, Height, place.z), 0.012f);
                NoShadow(Put("Shade", fittings, Turned(new[] { new Vector2(0.42f, 0f), new Vector2(0.34f, 0.14f), new Vector2(0.10f, 0.28f), new Vector2(0.06f, 0.4f), new Vector2(0f, 0.4f) }, 22, 0.02f, 840), shade, place));
                NoShadow(Put("Bulb", bulbs, Cushion(Vector3.one * 0.2f, 1f, 0f, 1, 1f), bulb, place + Vector3.down * 0.05f));
                lamps.Add(Lamp("House lamp", lights, place + Vector3.down * 0.25f, new Color(1f, 0.72f, 0.46f), 6.5f, 15f));
            }
            SceneMerger.Merge(fittings);
            SceneMerger.Merge(bulbs);

            var house = lights.gameObject.AddComponent<HouseLights>();
            house.lamps = lamps.ToArray();
            house.bulbs = bulbs.GetComponentInChildren<MeshRenderer>();
            house.Apply();
            return house;
        }

        // Built facing +Z: a box with a big lever, a sign, and a red light so you can find it in the dark.
        static void Switch(Transform parent, HouseLights house, Vector3 position, float turn, bool onPost)
        {
            Transform box = Group("House light switch", parent, position, turn);
            Material steel = Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f), black = Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
            Put("Box", box, Box(new Vector3(0.24f, 0.32f, 0.09f), 0.004f, 850, 0.5f), Surface("Switch Box", "Enamel", new Color(0.55f, 0.12f, 0.08f), 0.4f), new Vector3(0f, -0.16f, 0.045f));
            Put("Slot", box, Box(new Vector3(0.05f, 0.17f, 0.006f), 0f, 851, 0.5f), black, new Vector3(0f, -0.10f, 0.092f));
            Hang("Sign_House", box, 0.34f, 0.12f, new Vector3(0f, 0.24f, 0.05f), 180f, 2f, 0f);
            NoShadow(Put("Pilot light", box, Cushion(Vector3.one * 0.026f, 1f, 0f, 1, 1f), Glowing("Amp Jewel", null, new Color(1f, 0.10f, 0.06f)), new Vector3(0.08f, 0.09f, 0.092f)));
            if (onPost)
            {
                Put("Post", box, Box(new Vector3(0.09f, position.y + 0.3f, 0.05f), 0.003f, 852, 0.6f), black, new Vector3(0f, -position.y, -0.027f), default, true);
                Put("Foot", box, Box(new Vector3(0.36f, 0.03f, 0.36f), 0.003f, 853, 0.6f), black, new Vector3(0f, -position.y, 0f));
            }

            Transform lever = Group("Lever", box, new Vector3(0f, -0.015f, 0.09f));
            foreach (Transform part in new[]
            {
                Bar("Rod", lever, steel, Vector3.zero, new Vector3(0f, 0f, 0.11f), 0.009f),
                Put("Knob", lever, Cushion(Vector3.one * 0.045f, 1f, 0f, 1, 1f), black, new Vector3(0f, -0.022f, 0.12f)),
            }) part.gameObject.isStatic = false; // it moves

            var spot = box.gameObject.AddComponent<HouseLightSwitch>();
            spot.house = house;
            spot.lever = lever;
            spot.boxCentre = Vector3.zero;
            spot.boxSize = new Vector3(0.6f, 0.8f, 0.6f);
        }
    }
}
