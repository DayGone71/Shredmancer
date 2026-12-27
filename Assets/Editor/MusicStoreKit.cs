using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;

namespace Shredmancer.EditorTools
{
    // Materials from the pictures in Assets/Store. Placing things and most shapes come from the practice room's kit.
    public static class MusicStoreKit
    {
        const string Pictures = "Assets/Store/", Materials = Pictures + "Materials/";

        // A painted surface with bumps: name_BaseColor.png and name_Normal.png.
        public static Material StorePaint(string texture, float smoothness)
        {
            Material material = Saved(texture, smoothness);
            material.mainTexture = Load(texture + "_BaseColor.png", false);
            material.SetTexture("_BumpMap", Load(texture + "_Normal.png", true));
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        // Signs, notes, boards.
        public static Material StorePrint(string texture, float smoothness = 0.12f)
        {
            Material material = Saved(texture, smoothness);
            material.mainTexture = Load(texture + ".png", false);
            return material;
        }

        // A picture with see-through parts.
        public static Material StoreStencil(string texture)
        {
            Material material = StorePrint(texture);
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.SetFloat("_Mode", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            return material;
        }

        // turn: 0 = seen from -Z, 180 = seen from +Z, 90 = on the +X wall, -90 = on the -X wall.
        public static Transform Pin(string texture, Transform parent, float width, float height, Vector3 position, float turn, float tilt = 0f, float curl = 0f) =>
            Put(texture, parent, Sheet(width, height, curl, VenueKit.Whole), StorePrint(texture), position, new Vector3(0f, turn, tilt));

        static Material Saved(string name, float smoothness)
        {
            Directory.CreateDirectory(Materials);
            string path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = Color.white;
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", 0f);
            return material;
        }

        static Texture2D Load(string file, bool isNormalMap)
        {
            string path = Pictures + file;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Music Store] Missing picture: " + path);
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
