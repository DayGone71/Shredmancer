using System.Collections.Generic;
using System.IO;
using Shredmancer.Characters;
using Shredmancer.Pit;
using Shredmancer.Room;
using Shredmancer.Venue;
using UnityEditor;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Puts the mosh pit in the club. The people themselves are made when you press Play, so the
    // scene stays small and it's a different crowd every time.
    // Call this after the band is on stage: the crowd borrows some of its meshes and materials.
    public static class PitSetup
    {
        const string Borrowed = "Assets/Characters/Generated/";
        const string Folder = "Assets/Pit/";

        // Everything about the pit and the crowd is on one object. This shows it in the Inspector.
        [MenuItem("Shredmancer/Crowd Settings")]
        static void ShowSettings()
        {
            var pit = Object.FindFirstObjectByType<MoshPit>();
            if (pit == null)
            {
                EditorUtility.DisplayDialog("Crowd Settings", "Open one of the club scenes first (Assets/Scenes/Venue or BigVenue).", "OK");
                return;
            }
            Selection.activeGameObject = pit.gameObject;
            EditorGUIUtility.PingObject(pit.gameObject);
        }

        // Where the crowd goes in a club that isn't the Lion's Den.
        public class Floor
        {
            public Rect area;           // free floor, seen from above: X and Z, in metres
            public Vector3 middle;      // of the pit
            public float radius = 1.8f; // of the pit
            public Vector3 stage;       // what people look at
            public int crowdSize = 10;
            public int hangingAround = 5;
            public Rect hall;           // everything they can walk on
            public CrowdSpot[] spots;   // see HangOuts
        }

        // The Lion's Den.
        static Floor LionsDen()
        {
            var places = new HangOuts();
            places.Bar(new Vector3(VenueSetup.Side, 0f, VenueProps.BarZ));
            places.Wall(new Vector3(-VenueSetup.Side, 0f, 2.2f), 90f);
            places.Wall(new Vector3(-VenueSetup.Side, 0f, 0.6f), 90f);
            places.Wall(new Vector3(VenueSetup.Side, 0f, 0.4f), -90f);
            places.Wall(new Vector3(-2.6f, 0f, VenueSetup.Front), 180f);
            places.Friends(CrowdMove.Chat, new Vector3(-4.3f, 0f, 6.3f), 3, 20f);
            places.Friends(CrowdMove.Smoke, new Vector3(5.4f, 0f, 6.7f), 2, 60f);
            return new Floor
            {
                area = new Rect(-5.1f, -0.3f, 9f, 5.2f), middle = new Vector3(-0.4f, 0f, 2.3f), stage = new Vector3(0f, 0f, -2f),
                hall = new Rect(-VenueSetup.Side, -0.5f, VenueSetup.Side * 2f, VenueSetup.Front + 0.5f), spots = places.Done,
            };
        }

        // Collects the places where people can hang around.
        public class HangOuts
        {
            readonly List<CrowdSpot> spots = new List<CrowdSpot>();
            int groups;
            public CrowdSpot[] Done => spots.ToArray();

            // Their back against it. facing: away from the wall, in degrees.
            public void Wall(Vector3 place, float facing) => Add(CrowdMove.LeanOnWall, place, facing);

            // For the bar in VenueProps: between the stools, and one past them. Bar Guy gets the last place of the last bar.
            // turn: like the bar itself, -90 against the wall on the +X side and 90 against the one on the -X side.
            public void Bar(Vector3 bar, float turn = -90f)
            {
                const float edge = 1.69f; // of the counter, from the wall
                foreach (float along in new[] { -1.01f, -0.03f, 0.95f, 1.86f }) Add(CrowdMove.HangAtBar, bar + Quaternion.Euler(0f, turn, 0f) * new Vector3(along, 0f, edge), turn + 180f);
            }

            // A few people in a circle, looking at each other. For chatting or for smoking.
            public void Friends(CrowdMove move, Vector3 middle, int count, float turn)
            {
                groups++;
                for (int i = 0; i < count; i++)
                {
                    float facing = turn + 360f * i / count + 7f * Mathf.Sin(groups * 3f + i * 5f);
                    Add(move, middle - Quaternion.Euler(0f, facing, 0f) * Vector3.forward * (count == 2 ? 0.52f : 0.62f), facing);
                }
            }

            void Add(CrowdMove move, Vector3 place, float facing) => spots.Add(new CrowdSpot { move = move, place = place, facing = facing, group = groups });
        }

        public static MoshPit Place(Transform venue, BandShow band, RoomPlayer player, Floor floor = null)
        {
            var pitObject = new GameObject("Mosh Pit");
            pitObject.transform.SetParent(venue, false);
            PersonFactory.Refresh();
            var cast = pitObject.AddComponent<PeopleCast>();
            var clones = pitObject.AddComponent<MetalheadCast>();
            FillCast(clones);
            cast.spare = clones;
            pitObject.AddComponent<PitSounds>();
            var pit = pitObject.AddComponent<MoshPit>();
            pit.band = band;
            pit.cast = cast;
            pit.stillMaterial = CharacterFactory.CutAway(CharacterFactory.Plain("Still Crowd", Color.white, 0f, 0.2f));
            floor ??= LionsDen();
            pit.area = floor.area;
            pit.middle = floor.middle;
            pit.radius = floor.radius;
            pit.stage = floor.stage;
            pit.crowdSize = floor.crowdSize;
            pit.hangingAround = floor.hangingAround;
            pit.hall = floor.hall;
            pit.spots = floor.spots;
            ThingsToHold(pit);
            pitObject.AddComponent<CrowdKeys>();

            // Just enough light to see who's coming.
            PracticeRoomKit.Lamp("Pit light", pitObject.transform, pit.middle + new Vector3(0f, 3.6f, 0.6f), new Color(1f, 0.62f, 0.45f), 1.5f, 7f);

            var you = player.gameObject.AddComponent<PitPlayer>();
            you.leftArm = Arm("Left arm", player.eyes);
            you.rightArm = Arm("Right arm", player.eyes);
            pit.player = you;
            return pit;
        }

        static void ThingsToHold(MoshPit pit)
        {
            pit.cupMesh = PracticeRoomMeshes.Turned(new[]
            {
                new Vector2(0f, -0.045f), new Vector2(0.030f, -0.045f), new Vector2(0.040f, 0.085f), new Vector2(0.036f, 0.085f), new Vector2(0.034f, 0.07f), new Vector2(0f, 0.07f),
            }, 10, 0f, 870);
            pit.cigaretteMesh = PracticeRoomMeshes.Turned(new[]
            {
                new Vector2(0f, -0.02f), new Vector2(0.006f, -0.02f), new Vector2(0.006f, 0.09f), new Vector2(0f, 0.09f),
            }, 6, 0f, 871);
            pit.cup = CharacterFactory.Plain("Crowd Cup", new Color(0.75f, 0.50f, 0.16f), 0f, 0.6f); // clear plastic, with beer in it
            pit.cigarette = CharacterFactory.Plain("Crowd Cigarette", new Color(0.92f, 0.88f, 0.80f), 0f, 0.1f);

            // The stage's smoke, but a mouthful of it.
            pit.puffs = WindmillSceneSetup.BuildSmoke(pit.transform, Vector3.zero, CharacterFactory.Glow("Smoke", "Assets/Stage/SmokePuff.png", false));
            ParticleSystem.MainModule main = pit.puffs.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.38f);
            main.startColor = new Color(0.55f, 0.55f, 0.6f, 0.4f);
            main.maxParticles = 150;
        }

        static void FillCast(MetalheadCast cast)
        {
            cast.head = Face();
            cast.skin = CharacterFactory.Plain("Pit Skin", new Color(0.76f, 0.55f, 0.42f), 0f, 0.25f);
            cast.trousers = Borrow<Material>("Black Denim.mat");
            cast.metal = Borrow<Material>("Spikes and Bullets.mat");
            cast.boots = Borrow<Material>("Black Boots.mat");
            cast.mouth = Borrow<Material>("Mouth Layer.mat");
            cast.mouths = Borrow<MouthSet>("Chad Mouths.asset");
            cast.headMesh = Borrow<Mesh>("Head.asset");
            cast.mouthMesh = Borrow<Mesh>("Mouth Patch.asset");
            // Washed-out blacks and a few brave colours, so you can tell people apart.
            Color[] colors =
            {
                new Color(0.10f, 0.10f, 0.11f), new Color(0.28f, 0.06f, 0.07f), new Color(0.20f, 0.20f, 0.22f),
                new Color(0.17f, 0.20f, 0.12f), new Color(0.12f, 0.13f, 0.22f), new Color(0.42f, 0.40f, 0.38f), new Color(0.22f, 0.12f, 0.24f),
            };
            cast.shirts = new Material[colors.Length];
            for (int i = 0; i < colors.Length; i++)
                cast.shirts[i] = CharacterFactory.Plain("Pit Shirt " + (i + 1), colors[i], 0f, 0.1f);
        }

        static Material Face()
        {
            const string path = Folder + "Metalhead Face.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(Folder);
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Metalhead_BaseColor.png");
            material.SetFloat("_Glossiness", 0.2f);
            return material;
        }

        static T Borrow<T>(string file) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Borrowed + file);
            if (asset == null) Debug.LogError("[Pit] Missing " + Borrowed + file + ". Is the band built before the pit?");
            return asset;
        }

        // Your own arms, as you see them: a fist, a forearm, and a wristband. The hand is at the origin, the elbow below it.
        static Transform Arm(string name, Transform eyes)
        {
            Transform arm = new GameObject(name).transform;
            arm.SetParent(eyes, false);
            arm.localPosition = new Vector3(name == "Left arm" ? -0.24f : 0.24f, -0.75f, 0.25f);
            Material skin = Borrow<Material>("Chad Skin.mat"); // you look like Chad for now
            Part(PrimitiveType.Sphere, "Fist", arm, skin, new Vector3(0f, 0.03f, 0f), new Vector3(0.105f, 0.12f, 0.11f)); // PitPlayer wants the fist first
            Part(PrimitiveType.Capsule, "Forearm", arm, skin, new Vector3(0f, -0.21f, 0f), new Vector3(0.09f, 0.24f, 0.09f));
            Part(PrimitiveType.Cylinder, "Wristband", arm, Borrow<Material>("Black Boots.mat"), new Vector3(0f, -0.10f, 0f), new Vector3(0.105f, 0.04f, 0.105f));
            return arm;
        }

        static void Part(PrimitiveType shape, string name, Transform arm, Material material, Vector3 position, Vector3 scale)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(arm, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
