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
            if (floor != null)
            {
                pit.area = floor.area;
                pit.middle = floor.middle;
                pit.radius = floor.radius;
                pit.stage = floor.stage;
                pit.crowdSize = floor.crowdSize;
            }

            // Just enough light to see who's coming.
            PracticeRoomKit.Lamp("Pit light", pitObject.transform, pit.middle + new Vector3(0f, 3.6f, 0.6f), new Color(1f, 0.62f, 0.45f), 1.5f, 7f);

            var you = player.gameObject.AddComponent<PitPlayer>();
            you.leftArm = Arm("Left arm", player.eyes);
            you.rightArm = Arm("Right arm", player.eyes);
            pit.player = you;
            return pit;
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
