using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;

namespace Shredmancer.EditorTools
{
    // Materials from the pictures in Assets/Venue, and a few parts the club uses a lot.
    // Placing things and most shapes come from the practice room's kit.
    public static class VenueKit
    {
        const string Textures = "Assets/Venue/";
        const string Materials = Textures + "Materials/";

        public static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);

        // A painted surface with bumps: name_BaseColor.png and name_Normal.png.
        public static Material Painted(string texture, Color tint, float smoothness, string name = null)
        {
            Material material = Saved(name ?? texture, tint, smoothness);
            material.mainTexture = Load(texture + "_BaseColor.png", false);
            material.SetTexture("_BumpMap", Load(texture + "_Normal.png", true));
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        // A flat picture: posters, signs, notes, speaker fronts.
        public static Material Print(string texture, float smoothness = 0.12f)
        {
            Material material = Saved(texture, Color.white, smoothness);
            material.mainTexture = Load(texture + ".png", false);
            return material;
        }

        // A picture with see-through parts.
        public static Material Stencil(string texture)
        {
            Material material = Print(texture);
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.SetFloat("_Mode", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            return material;
        }

        // A picture that shines by itself.
        public static Material Lit(string texture, Color glow)
        {
            Material material = Saved(texture, Color.black, 0.3f);
            material.SetTexture("_EmissionMap", Load(texture + ".png", false));
            material.SetColor("_EmissionColor", glow);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return material;
        }

        // A picture that hangs flat. turn: 180 = seen from +Z, 90 = on the +X wall, -90 = on the -X wall, 0 = seen from -Z.
        public static Transform Hang(string texture, Transform parent, float width, float height, Vector3 position, float turn, float tilt = 0f, float curl = 0.01f) =>
            Put(texture, parent, Sheet(width, height, curl, Whole), Print(texture), position, new Vector3(0f, turn, tilt));

        // A picture that lies face up. turn 180 = you read it looking towards -Z.
        public static Transform Lay(string texture, Transform parent, float width, float height, Vector3 position, float turn) =>
            Put(texture, parent, Sheet(width, height, 0f, Whole), Print(texture), position, new Vector3(90f, turn, 0f));

        public static Light Spotlight(string name, Transform parent, Vector3 position, Vector3 target, Color color, float brightness, float range, float angle, bool shadows = false)
        {
            Light light = Lamp(name, parent, position, color, brightness, range, shadows);
            light.type = LightType.Spot;
            light.spotAngle = angle;
            light.transform.localRotation = Quaternion.LookRotation(target - position);
            return light;
        }

        // A straight round bar.
        public static Transform Bar(string name, Transform parent, Material material, Vector3 from, Vector3 to, float radius) =>
            Put(name, parent, Cable(new[] { from, to }, radius), material, Vector3.zero);

        // Heavy folds of cloth, hanging down from the position along the parent's X.
        public static void Curtain(string name, Transform parent, Material cloth, Vector3 top, float width, float height, int seed)
        {
            Transform curtain = Group(name, parent, top);
            int folds = Mathf.RoundToInt(width / 0.17f);
            for (int i = 0; i < folds; i++)
                Put("Fold", curtain, Cushion(new Vector3(0.24f, height * (1f - 0.02f * Random(seed, i)), 0.16f + 0.08f * Random(seed + 1, i)), 4f, 0.05f, seed + i, 0.9f), cloth,
                    new Vector3((i + 0.5f) * width / folds - width / 2f, -height, 0.05f * (i % 2)));
        }

        static Material Saved(string name, Color color, float smoothness)
        {
            Directory.CreateDirectory(Materials);
            string path = Materials + name + ".mat";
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

        static Texture2D Load(string file, bool isNormalMap)
        {
            string path = Textures + file;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Venue] Missing texture: " + path);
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
