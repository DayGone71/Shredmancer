using System.IO;
using Shredmancer.RoomLook;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shredmancer.EditorTools
{
    // The tools the practice room is built with: materials, and ways to put things in place.
    public static class PracticeRoomKit
    {
        const string Textures = "Assets/Room/";
        const string Materials = Textures + "Materials/";

        // An empty object that holds the parts of one piece of furniture.
        public static Transform Group(string name, Transform parent, Vector3 position, float turn = 0f)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            group.localRotation = Quaternion.Euler(0f, turn, 0f);
            return group;
        }

        // solid = the player bumps into it.
        public static Transform Put(string name, Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 turn = default, bool solid = false)
        {
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            thing.GetComponent<MeshRenderer>().sharedMaterial = material;
            thing.transform.SetParent(parent, false);
            thing.transform.localPosition = position;
            thing.transform.localRotation = Quaternion.Euler(turn);
            thing.isStatic = true; // nothing here moves, so Unity can draw it in big batches
            if (solid) thing.AddComponent<BoxCollider>(); // sizes itself to the mesh
            return thing.transform;
        }

        // An invisible block. The position is its middle.
        public static void Block(string name, Transform parent, Vector3 position, Vector3 size)
        {
            var block = new GameObject(name).AddComponent<BoxCollider>();
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.size = size;
        }

        // shadows: the light is worth the cost of casting them.
        public static Light Lamp(string name, Transform parent, Vector3 position, Color color, float brightness, float range, bool shadows = false)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = brightness;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.85f;
            light.renderMode = LightRenderMode.ForcePixel;
            return light;
        }

        public static LightFlicker Flicker(Light light, Transform glow, float waver, float speed, float dropouts = 0f)
        {
            var flicker = light.gameObject.AddComponent<LightFlicker>();
            flicker.waver = waver;
            flicker.speed = speed;
            flicker.dropouts = dropouts;
            if (glow == null) return flicker;
            flicker.glow = glow.GetComponent<Renderer>();
            glow.gameObject.isStatic = false; // batched objects can't change colour one by one
            return flicker;
        }

        public static void NoShadow(Transform thing) =>
            thing.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // One of the painted surfaces in Assets/Room, tinted.
        public static Material Surface(string name, string texture, Color tint, float smoothness, float metallic = 0f)
        {
            Material material = Saved(name);
            material.color = tint;
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.mainTexture = Load(texture + "_BaseColor.png", false);
            material.SetTexture("_BumpMap", Load(texture + "_Normal.png", true));
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        public static Material Plain(string name, Color color, float smoothness, float metallic = 0f)
        {
            Material material = Saved(name);
            material.color = color;
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            return material;
        }

        // Posters, bills, record sleeves.
        public static Material Picture(string texture, float smoothness = 0.15f)
        {
            Material material = Plain(texture, Color.white, smoothness);
            material.mainTexture = Load(texture + ".png", false);
            return material;
        }

        // Shines by itself. texture can be empty.
        public static Material Glowing(string name, string texture, Color glow)
        {
            Material material = Plain(name, Color.black, 0.3f);
            if (texture != null) material.SetTexture("_EmissionMap", Load(texture + ".png", false));
            material.SetColor("_EmissionColor", glow);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return material;
        }

        // Has holes where the picture is see-through.
        public static Material CutOut(string texture)
        {
            Material material = Picture(texture, 0.25f);
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.SetFloat("_Mode", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            return material;
        }

        static Texture2D Load(string file, bool isNormalMap)
        {
            string path = Textures + file;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Practice Room] Missing texture: " + path);
                return null;
            }
            if (isNormalMap && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Reuses the material if it's already there.
        static Material Saved(string name)
        {
            Directory.CreateDirectory(Materials);
            string path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
