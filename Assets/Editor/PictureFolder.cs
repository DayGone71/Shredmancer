using System.IO;
using UnityEditor;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Materials from the pictures in one folder. A new place gets its own:
    //   static readonly PictureFolder Coffee = new PictureFolder("Assets/Coffee/");
    //   Coffee.Paint("CoffeeWall", 0.15f)
    public class PictureFolder
    {
        readonly string folder;

        public PictureFolder(string folder) => this.folder = folder;

        // A painted surface with bumps: name_BaseColor.png and name_Normal.png.
        public Material Paint(string texture, float smoothness)
        {
            Material material = Saved(texture, Color.white, smoothness);
            material.mainTexture = Load(texture + "_BaseColor.png", false);
            material.SetTexture("_BumpMap", Load(texture + "_Normal.png", true));
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        // Signs, notes, boards.
        public Material Print(string texture, float smoothness = 0.12f)
        {
            Material material = Saved(texture, Color.white, smoothness);
            material.mainTexture = Load(texture + ".png", false);
            return material;
        }

        // A picture that shines by itself.
        public Material Lit(string texture, float glow)
        {
            Material material = Saved(texture, Color.black, 0.3f);
            material.SetTexture("_EmissionMap", Load(texture + ".png", false));
            material.SetColor("_EmissionColor", Color.white * glow);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return material;
        }

        // turn: 0 = seen from -Z, 180 = seen from +Z, 90 = on the +X wall, -90 = on the -X wall.
        public Transform Pin(string texture, Transform parent, float width, float height, Vector3 position, float turn, float tilt = 0f, float curl = 0f) =>
            PracticeRoomKit.Put(texture, parent, PracticeRoomMeshes.Sheet(width, height, curl, VenueKit.Whole), Print(texture), position, new Vector3(0f, turn, tilt));

        Material Saved(string name, Color color, float smoothness)
        {
            Directory.CreateDirectory(folder + "Materials");
            string path = folder + "Materials/" + name + ".mat";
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

        Texture2D Load(string file, bool isNormalMap)
        {
            string path = folder + file;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Pictures] Missing picture: " + path);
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
