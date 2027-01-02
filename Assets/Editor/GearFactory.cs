using System.IO;
using Shredmancer.Characters;
using Shredmancer.Gear;
using UnityEditor;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Makes the guitars, the bass, the drums, the mic, the starter amp and the guitarists for a scene, with their materials.
    // Call these from any scene setup script.
    public static class GearFactory
    {
        const string Root = "Assets/Gear/";
        const string Generated = Root + "Generated/";

        // The middle of the body is at the origin, the face looks along +Z and the neck points along -X.
        public static GuitarModel Guitar(GuitarPreset preset) => GuitarBuilder.Build(preset, new GuitarBuilder.Materials
        {
            body = Textured(preset.name + " Body", 0f, 0.65f),
            neck = Plain("Guitar Neck", new Color(0.55f, 0.36f, 0.19f), 0f, 0.35f),
            fretboard = Textured("Fretboard", 0f, 0.25f),
            metal = Plain("Guitar Metal", new Color(0.78f, 0.78f, 0.80f), 0.7f, 0.65f),
            accent = Plain(preset.name + " Accent", preset.accent, 0f, 0.4f),
            dark = Plain("Gear Black", new Color(0.03f, 0.03f, 0.035f), 0f, 0.45f),
        }, SavedMesh);

        // The middle of its underside is at the origin and the front faces +Z.
        public static AmpModel StarterAmp() => AmpBuilder.BuildStarter(new AmpBuilder.Materials
        {
            cabinet = Textured("Amp Tolex", 0f, 0.3f),
            grille = Textured("Starter Amp Grille", 0f, 0.05f),
            panel = Textured("Starter Amp Panel", 0.3f, 0.5f),
            metal = Plain("Guitar Metal", new Color(0.78f, 0.78f, 0.80f), 0.7f, 0.65f),
            dark = Plain("Gear Black", new Color(0.03f, 0.03f, 0.035f), 0f, 0.45f),
            pointer = Plain("Knob Pointer", new Color(0.95f, 0.93f, 0.88f), 0f, 0.2f),
            glow = Glowing("Power Light", new Color(1f, 0.12f, 0.08f), new Color(1.6f, 0.08f, 0.04f)),
        }, SavedMesh);

        // Gives a finished character fingers, a pick and a strap. Then call Hold and Follow on the result.
        public static Guitarist Guitarist(WindmillBody character) => GuitaristBuilder.Build(character,
            Plain("Guitar Strap", new Color(0.16f, 0.13f, 0.12f), 0f, 0.3f),
            Plain("Guitar Pick", new Color(0.95f, 0.75f, 0.2f), 0f, 0.6f));

        // The middle of its floor space is at the origin and the bass drums face +Z.
        public static DrumKitModel DrumKit() => DrumKitBuilder.Build(new DrumKitBuilder.Materials
        {
            shell = Textured("Drum Shell", 0f, 0.55f),
            hoop = Plain("Drum Hoop", new Color(0.30f, 0.025f, 0.03f), 0f, 0.6f),
            metal = Plain("Guitar Metal", new Color(0.78f, 0.78f, 0.80f), 0.7f, 0.65f),
            dark = Plain("Gear Black", new Color(0.03f, 0.03f, 0.035f), 0f, 0.45f),
            cymbal = Textured("Cymbal", 0.55f, 0.6f),
            head = Textured("Drum Head", 0f, 0.3f),
            kickHeads = new[] { Textured("Kick Head Left", 0f, 0.35f), Textured("Kick Head Right", 0f, 0.35f) },
            bone = Plain("Drum Bone", new Color(0.83f, 0.77f, 0.62f), 0f, 0.3f),
            wax = Plain("Candle Wax", new Color(0.82f, 0.74f, 0.58f), 0f, 0.5f),
            flame = Glowing("Candle Flame", new Color(1f, 0.75f, 0.3f), new Color(2f, 1.05f, 0.3f)),
            bucket = Textured("Blood Bucket", 0f, 0.4f),
            lid = Plain("Bucket Lid", new Color(0.52f, 0.05f, 0.05f), 0f, 0.4f),
        }, SavedMesh);

        // A kit without candles, bones or blood, in the same size. For practice rooms.
        public static DrumKitModel PlainDrumKit()
        {
            Material metal = Plain("Guitar Metal", new Color(0.78f, 0.78f, 0.80f), 0.7f, 0.65f), dark = Plain("Gear Black", new Color(0.03f, 0.03f, 0.035f), 0f, 0.45f);
            Material head = Textured("Drum Head", 0f, 0.3f);
            DrumKitModel kit = DrumKitBuilder.Build(new DrumKitBuilder.Materials
            {
                shell = Plain("Plain Drum Shell", new Color(0.10f, 0.24f, 0.36f), 0.25f, 0.6f),
                hoop = metal, metal = metal, dark = dark, head = head, bone = head,
                cymbal = Textured("Cymbal", 0.55f, 0.6f),
                kickHeads = new[] { head, head },
            }, SavedMesh, true);
            kit.name = "Plain Drum Kit";
            return kit;
        }

        // Its middle is at the origin and the tip points up.
        public static Transform DrumStick(Transform parent)
        {
            Transform stick = new GameObject("Drum Stick").transform;
            stick.SetParent(parent, false);
            Material wood = Plain("Drum Stick", new Color(0.78f, 0.60f, 0.38f), 0f, 0.35f);
            GearParts.Rod("Stick", stick, wood, Vector3.down * 0.20f, Vector3.up * 0.13f, 0.0095f);
            GearParts.Rod("Stick neck", stick, wood, Vector3.up * 0.13f, Vector3.up * 0.19f, 0.006f);
            GearParts.Shape(PrimitiveType.Sphere, "Stick tip", stick, wood, Vector3.up * 0.194f, new Vector3(0.018f, 0.026f, 0.018f));
            return stick;
        }

        // For a singer whose mouth is at this height. The foot is at the origin and the mic points along -Z.
        public static MicStandModel MicStand(float mouthHeight) => MicStandBuilder.Build(mouthHeight, new MicStandBuilder.Materials
        {
            fork = Plain("Mic Fork", new Color(0.72f, 0.60f, 0.36f), 0.7f, 0.6f),
            dark = Plain("Gear Black", new Color(0.03f, 0.03f, 0.035f), 0f, 0.45f),
            metal = Plain("Guitar Metal", new Color(0.78f, 0.78f, 0.80f), 0.7f, 0.65f),
            grille = Textured("Mic Grille", 0.5f, 0.5f),
            band = Plain("Mic Tape", new Color(0.62f, 0.02f, 0.05f), 0f, 0.3f),
        }, SavedMesh);

        static Material Plain(string name, Color color, float metallic, float smoothness)
        {
            Directory.CreateDirectory(Generated);
            string path = Generated + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        // Uses the picture with the same name in Assets/Gear.
        static Material Textured(string name, float metallic, float smoothness)
        {
            Material material = Plain(name, Color.white, metallic, smoothness);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + name + ".png");
            if (material.mainTexture == null) Debug.LogWarning("[Gear] There's no picture at " + Root + name + ".png");
            return material;
        }

        static Material Glowing(string name, Color color, Color glow)
        {
            Material material = Plain(name, color, 0f, 0.8f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", glow);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return material;
        }

        // Keeps one file per mesh and refreshes what's in it, so scenes that use it stay connected.
        static Mesh SavedMesh(Mesh mesh)
        {
            Directory.CreateDirectory(Generated);
            string path = Generated + mesh.name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, saved);
            return saved;
        }
    }
}
