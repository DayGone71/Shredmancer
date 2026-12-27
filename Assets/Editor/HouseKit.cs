using System.IO;
using Shredmancer.House;
using Shredmancer.Venue;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;

namespace Shredmancer.EditorTools
{
    // Materials from the pictures in Assets/House, and the parts a house needs that a shop doesn't:
    // doors that swing, windows you can see through, and things with words.
    public static class HouseKit
    {
        const string Pictures = "Assets/House/", Materials = Pictures + "Materials/";

        public static Material Dark => Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
        public static Material Pale => Surface("Pale Wood", "WoodPale", Color.white, 0.15f);
        public static Material Black => Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f);
        public static Material Steel => Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f);
        public static Material Brass => Plain("Brass", new Color(0.7f, 0.52f, 0.22f), 0.6f, 0.7f);
        public static Material White => Surface("White Enamel", "Enamel", new Color(0.86f, 0.84f, 0.76f), 0.45f);
        public static Material Trim => Surface("House Trim", "Enamel", new Color(0.72f, 0.70f, 0.62f), 0.2f);
        public static Material Fence => Surface("Fence Wood", "WoodPale", new Color(0.70f, 0.80f, 0.86f), 0.08f);

        // A painted surface with bumps: name_BaseColor.png and name_Normal.png.
        public static Material Paint(string texture, float smoothness, Color? tint = null, string name = null)
        {
            Material material = Saved(name ?? texture, "Standard");
            material.color = tint ?? Color.white;
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", 0f);
            material.mainTexture = Load(texture + "_BaseColor.png", false);
            material.SetTexture("_BumpMap", Load(texture + "_Normal.png", true));
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        public static Material Print(string texture)
        {
            Material material = Saved(texture, "Standard");
            material.color = Color.white;
            material.SetFloat("_Glossiness", 0.12f);
            material.SetFloat("_Metallic", 0f);
            material.mainTexture = Load(texture + ".png", false);
            return material;
        }

        // A picture with see-through parts: grass, leaves.
        public static Material Cutout(string texture)
        {
            Material material = Print(texture);
            material.SetFloat("_Glossiness", 0.02f);
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.SetFloat("_Mode", 1f);
            material.SetFloat("_Cutoff", 0.4f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            return material;
        }

        // The sky is behind everything and has no fog in it. The middle of the picture is +X.
        public static Material NightSky()
        {
            const string file = "NightSky.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(Pictures + file);
            if (importer != null && importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false; // otherwise there's a line where the left and right edge meet
                importer.maxTextureSize = 4096;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            Material material = Saved("Night Sky", "Skybox/Panoramic");
            material.SetTexture("_MainTex", Load(file, false));
            material.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f)); // as painted
            material.SetFloat("_Exposure", 1f);
            return material;
        }

        // Something so far away that it's as good as painted on the sky: no fog and no light on it.
        public static Material FarAway(string texture, Color tint)
        {
            Material material = Saved(texture, "Sprites/Default");
            material.mainTexture = Load(texture + ".png", false);
            material.color = tint;
            return material;
        }

        // turn: 0 = seen from -Z, 180 = seen from +Z, 90 = on the +X wall, -90 = on the -X wall.
        public static Transform Pin(string texture, Transform parent, float width, float height, Vector3 position, float turn, float tilt = 0f, float curl = 0f) =>
            Put(texture, parent, Sheet(width, height, curl, VenueKit.Whole), Print(texture), position, new Vector3(0f, turn, tilt));

        // A photo in a frame, on a wall.
        public static void Framed(string texture, Transform parent, float width, Vector3 position, float turn, float tilt = 0f)
        {
            float height = width * 0.75f;
            Transform frame = Group("Framed photo", parent, position);
            frame.localRotation = Quaternion.Euler(0f, turn, tilt);
            Put("Frame", frame, Box(new Vector3(width + 0.05f, height + 0.05f, 0.02f), 0.002f, 5, 0.5f), Dark, new Vector3(0f, -height / 2f - 0.025f, -0.01f));
            Put("Photo", frame, Sheet(width, height, 0f, VenueKit.Whole), Print(texture), new Vector3(0f, 0f, -0.0215f));
        }

        // The place is in world metres. The words are a part of StreamingAssets/Talk/House.txt.
        public static void Words(Transform spots, string part, string prompt, Vector3 place, Vector3 size)
        {
            var spot = VenueSetup.Spot<WordsSpot>(spots, "Words: " + part, place, size);
            spot.prompt = prompt;
            spot.part = part;
        }

        // A door in a doorway. The place is the middle of the threshold, along local X. swing: degrees, minus = towards local +Z.
        public static SwingDoor Door(Transform doors, string name, Vector3 place, float turn, float width, float height, float swing, Material paint)
        {
            Transform root = Group(name, doors, place, turn);
            Transform leaf = Group("Leaf", root, new Vector3(-width / 2f, 0f, 0f));
            var middle = new Vector3(width / 2f, height / 2f, 0f);
            Put("Core", leaf, Box(new Vector3(width - 0.02f, height - 0.02f, 0.036f), 0f, 3, 0.8f), Dark, new Vector3(width / 2f, 0.01f, 0f));
            Put("Front", leaf, Sheet(width - 0.02f, height - 0.02f, 0f, VenueKit.Whole), paint, middle + Vector3.back * 0.02f);
            Put("Back", leaf, Sheet(width - 0.02f, height - 0.02f, 0f, VenueKit.Whole), paint, middle + Vector3.forward * 0.02f, new Vector3(0f, 180f, 0f));
            foreach (float side in new[] { -1f, 1f })
                Put("Knob", leaf, Turned(new[] { new Vector2(0.012f, 0f), new Vector2(0.012f, 0.03f), new Vector2(0.03f, 0.045f), new Vector2(0.026f, 0.07f), new Vector2(0f, 0.075f) }, 12, 0f, 1), Brass, new Vector3(width - 0.09f, 1f, side * 0.018f), new Vector3(side * 90f, 0f, 0f));
            foreach (Transform part in leaf) part.gameObject.isStatic = false; // they move, so they can't be glued to the house

            Transform solid = Group("Door block", root, new Vector3(0f, height / 2f, 0f));
            var block = solid.gameObject.AddComponent<BoxCollider>();
            block.size = new Vector3(width, height, 0.08f);

            var door = root.gameObject.AddComponent<SwingDoor>();
            door.leaf = leaf;
            door.block = block;
            door.openAngle = swing;
            door.prompt = door.opens;
            bool alongX = Mathf.Abs(Mathf.Sin(turn * Mathf.Deg2Rad)) < 0.5f; // the box you look at doesn't turn along
            door.boxCentre = new Vector3(0f, height / 2f, 0f);
            door.boxSize = alongX ? new Vector3(width, height, 0.5f) : new Vector3(0.5f, height, width);
            return door;
        }

        // The wood in and around a window: as deep as the wall, with a cross in the middle. The place is on the floor line,
        // in the middle of the wall. Seen the same from both sides, because it is the same.
        public static void Window(Transform parent, Vector3 place, bool alongX, BuildingKit.Gap gap, float deep)
        {
            Transform window = Group("Window", parent, place, alongX ? 0f : 90f);
            float tall = gap.top - gap.bottom, wide = gap.width;
            foreach (float side in new[] { -1f, 1f })
            {
                Put("Side", window, Box(new Vector3(0.05f, tall + 0.1f, deep), 0f, 960, 0.6f), Trim, new Vector3(side * wide / 2f, gap.bottom - 0.05f, 0f));
                foreach (float face in new[] { -1f, 1f }) // the boards on the wall
                    Put("Board", window, Box(new Vector3(0.11f, tall + 0.2f, 0.025f), 0.004f, 961, 0.6f), Trim, new Vector3(side * (wide / 2f + 0.05f), gap.bottom - 0.1f, face * (deep / 2f + 0.01f)));
            }
            foreach (float face in new[] { -1f, 1f })
                Put("Head", window, Box(new Vector3(wide + 0.26f, 0.12f, 0.035f), 0.004f, 962, 0.6f), Trim, new Vector3(0f, gap.top, face * (deep / 2f + 0.012f)));
            Put("Top", window, Box(new Vector3(wide, 0.05f, deep), 0f, 963, 0.6f), Trim, new Vector3(0f, gap.top - 0.03f, 0f));
            Put("Sill", window, Box(new Vector3(wide + 0.24f, 0.05f, deep + 0.14f), 0.003f, 964, 0.6f), Trim, new Vector3(0f, gap.bottom - 0.04f, 0f));
            int panes = Mathf.Max(1, Mathf.RoundToInt(wide / 0.75f));
            for (int i = 1; i < panes; i++)
                Put("Bar", window, Box(new Vector3(0.045f, tall, 0.04f), 0f, 965, 0.6f), Trim, new Vector3((float)i / panes * wide - wide / 2f, gap.bottom, 0f));
            Put("Bar", window, Box(new Vector3(wide, 0.04f, 0.045f), 0f, 966, 0.6f), Trim, new Vector3(0f, gap.bottom + tall * 0.52f, 0f));
        }

        // Curtains pulled to the sides. The place is above the window, against the wall, and +Z points into the room.
        public static void Curtains(Transform parent, Vector3 place, float turn, float width, float height, Material cloth, int seed, float open = 0.6f)
        {
            Transform rail = Group("Curtains", parent, place, turn);
            VenueKit.Bar("Rail", rail, Brass, new Vector3(-width / 2f - 0.2f, 0f, 0.09f), new Vector3(width / 2f + 0.2f, 0f, 0.09f), 0.012f);
            float each = (width + 0.3f) * (1f - open) / 2f;
            foreach (float side in new[] { -1f, 1f })
                VenueKit.Curtain("Curtain", rail, cloth, new Vector3(side * ((width + 0.3f) / 2f - each / 2f), 0f, 0.09f), each, height, seed + (side > 0f ? 20 : 0));
        }

        static Material Saved(string name, string shader)
        {
            Directory.CreateDirectory(Materials);
            string path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Texture2D Load(string file, bool isNormalMap)
        {
            string path = Pictures + file;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[House] Missing picture: " + path);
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
