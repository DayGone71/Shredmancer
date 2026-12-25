using System.IO;
using Shredmancer.Characters;
using UnityEditor;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Sets up the textures, makes the materials, and builds the characters.
    public static class CharacterFactory
    {
        const string Root = "Assets/Characters/";
        const string Generated = Root + "Generated/";

        public static WindmillBody Vargoth() => MetalheadBuilder.Build(new MetalheadLook
        {
            name = "Vargoth Nocturne",
            head = Face("Vargoth Open Face", "Vargoth/Vargoth_NoMouth_BaseColor.png", "Vargoth/Vargoth_NoMouth_Normal.png", 0.2f),
            eyes = new EyeLook(EyeFamily.Goat, new Color(0.66f, 0.80f, 0.82f), new Color(0.78f, 0.74f, 0.68f)),
            eyeMesh = SavedMesh("Eye Patch", CharacterMeshes.EyePatch()),
            eye = EyeLayer(),
            irisSize = 23f,
            eyeOffset = new Vector2(0f, -14f),
            mouths = Mouths("Vargoth", "Rest", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Shriek"),
            mouthMesh = SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch()),
            mouth = MouthLayer(),
            clothes = Clothes(),
            skin = Plain("Vargoth Skin", new Color(0.82f, 0.79f, 0.74f), 0f, 0.2f),
            metal = Plain("Spikes and Bullets", new Color(0.78f, 0.66f, 0.40f), 0.75f, 0.6f),
            boots = Boots(),
            headMesh = SavedMesh("Head", CharacterMeshes.Head()),
            spikeMesh = SavedMesh("Spike", CharacterMeshes.Spike()),
            shape = new BodyShape(height: 1.122f, torso: 0.9f, shoulders: 0.9f, arms: 0.9f, legs: 0.9f),
            hairLength = 0.55f,
            spikedGauntlets = true,
            bareArms = true,
        });

        public static WindmillBody ChadLevi()
        {
            WindmillBody chad = MetalheadBuilder.Build(new MetalheadLook
            {
                name = "Chad Levi",
                shape = new BodyShape(height: 1.181f), // eye to eye with Ether and Ravah
                head = Face("Chad Open Face", "ChadLevi/ChadLevi_NoMouth_BaseColor.png", "ChadLevi/ChadLevi_NoMouth_Normal.png", 0.2f),
                eyes = new EyeLook(EyeFamily.Ember, new Color(0.72f, 0.42f, 0.07f), new Color(0.80f, 0.75f, 0.67f)),
                eyeMesh = SavedMesh("Eye Patch", CharacterMeshes.EyePatch()),
                eye = EyeLayer(),
                irisSize = 22f,
                eyeOffset = new Vector2(0f, -6f),
                mouths = Mouths("Chad", "Smirk", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Wail"),
                mouthMesh = SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch()),
                mouth = MouthLayer(),
                clothes = Clothes(),
                skin = Plain("Chad Skin", new Color(0.71f, 0.48f, 0.34f), 0f, 0.25f),
                metal = Plain("Spikes and Bullets", new Color(0.78f, 0.66f, 0.40f), 0.75f, 0.6f),
                boots = Boots(),
                headMesh = SavedMesh("Head", CharacterMeshes.Head()),
                spikeMesh = SavedMesh("Spike", CharacterMeshes.Spike()),
                hairLength = 0.45f,
                ring = Glowing("Blue Diamond", new Color(0.25f, 0.55f, 1f), new Color(0.03f, 0.16f, 0.6f)),
            });

            // Santi was modelled to hang on a default capsule, and the torso is one.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "ChadLevi/Santi_Light_Worn.obj");
            GameObject santi = Object.Instantiate(model, chad.GetComponentInChildren<HairLocks>().torso, false);
            santi.name = "Santi Necklace";
            Material silver = Santi();
            foreach (Renderer part in santi.GetComponentsInChildren<Renderer>()) part.sharedMaterial = silver;
            return chad;
        }

        // The teacher: a retired drill sergeant, and the only one who irons his clothes.
        public static WindmillBody MikeJubal()
        {
            // A very slight glow to his skin, because he's the one who teaches people music.
            var glow = new Color(0.17f, 0.13f, 0.07f);
            Material head = Face("Mike Open Face", "MikeJubal/MikeJubal_NoMouth_BaseColor.png", "MikeJubal/MikeJubal_NoMouth_Normal.png", 0.25f);
            head.SetTexture("_EmissionMap", Texture("MikeJubal/MikeJubal_Glow.png", TextureImporterType.Default, true)); // only the skin, not the hair
            head.SetColor("_EmissionColor", glow * 1.6f);
            head.EnableKeyword("_EMISSION");
            head.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;

            return MetalheadBuilder.Build(new MetalheadLook
            {
                name = "Mike Jubal",
                head = head,
                eyes = new EyeLook(EyeFamily.Serpent, new Color(0.27f, 0.39f, 0.52f), new Color(0.87f, 0.84f, 0.80f)),
                eyeMesh = SavedMesh("Eye Patch", CharacterMeshes.EyePatch()),
                eye = EyeLayer(),
                irisSize = 23f,
                eyeOffset = new Vector2(0f, -2f),
                mouths = Mouths("Mike", "Rest", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Bark"),
                mouthMesh = SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch()),
                mouth = MouthLayer(),
                clothes = Plain("Pressed Shirt", new Color(0.075f, 0.075f, 0.085f), 0f, 0.4f),
                trousers = Plain("Olive Fatigues", new Color(0.27f, 0.28f, 0.16f), 0f, 0.15f),
                skin = Glowing("Mike Skin", new Color(0.74f, 0.52f, 0.40f), glow * 0.7f, 0.25f),
                metal = Plain("Belt Buckle", new Color(0.80f, 0.70f, 0.42f), 0.7f, 0.8f),
                boots = Plain("Shined Boots", new Color(0.03f, 0.03f, 0.035f), 0.1f, 0.92f),
                headMesh = SavedMesh("Head", CharacterMeshes.Head()),
                spikeMesh = SavedMesh("Spike", CharacterMeshes.Spike()),
                flatTopMesh = SavedMesh("Flat-top", CharacterMeshes.FlatTop()),
                shape = new BodyShape(height: 1.06f, torso: 1.15f, shoulders: 1.4f, arms: 1.35f, legs: 1.15f),
                standingLean = 0f,
                bareArms = true,
                workClothes = true,
            });
        }

        // The two customers from the opening cutscene. Neither is a demon; they only dress like it.
        // Ether Adah: the reserved one, all ice and ornaments. Her ponytail is the devil's tail.
        public static WindmillBody EtherAdah()
        {
            var shape = new BodyShape(height: 1.04f, torso: 0.80f, shoulders: 0.82f, waist: 0.66f, hips: 1.22f, arms: 0.72f, legs: 1.0f,
                glutes: 0.35f, bust: 0.42f, legLength: 1.16f, neck: 0.72f);
            Material head = EtherHead();
            Material leather = Plain("Ether Leather", new Color(0.05f, 0.055f, 0.08f), 0f, 0.55f);
            Material silver = Plain("Ether Silver", new Color(0.80f, 0.82f, 0.88f), 0.7f, 0.8f);
            return MetalheadBuilder.Build(new MetalheadLook
            {
                name = "Ether Adah",
                head = head,
                eyes = new EyeLook(EyeFamily.Serpent, new Color(0.47f, 0.77f, 0.93f)),
                eyeMesh = SavedMesh("Eye Patch", CharacterMeshes.EyePatch()),
                eye = EyeLayer(),
                irisSize = 33f,
                eyeOffset = new Vector2(0f, -4f),
                mouths = EtherMouths(),
                mouthMesh = SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch()),
                mouth = MouthLayer(),
                clothes = leather,
                trousers = leather,
                torso = GoldenSkin(),
                skin = GoldenSkin(),
                metal = silver,
                boots = Plain("Ether Boots", new Color(0.10f, 0.15f, 0.26f), 0.1f, 0.8f),
                headMesh = SavedMesh("Head", CharacterMeshes.Head()),
                shape = shape,
                hairLength = 0f, // it's all tied up
                standingLean = -2f,
                bareArms = true,
                outfit = new Outfit
                {
                    garmentMesh = SavedMesh("Ether Garment", OutfitMeshes.Garment(shape, -0.02f, 0.735f)),
                    garment = Printed("Ether Starcloth", "EtherAdah/Starcloth.png", 0.45f),
                    bust = Printed("Ether Starcloth Bust", "EtherAdah/StarclothPlain.png", 0.45f),
                    wingsMesh = SavedMesh("Ether Wings", OutfitMeshes.Wings()),
                    wings = Printed("Ether Wing Collar", "EtherAdah/WingCollar.png", 0.5f),
                    gloves = leather,
                    shins = Plain("Ether Boots", new Color(0.10f, 0.15f, 0.26f), 0.1f, 0.8f),
                    heel = 0.085f,
                    stiletto = true,
                    ringMesh = SavedMesh("Ring", OutfitMeshes.Ring()),
                    metal = silver,
                    gem = Glowing("Ether Gem", new Color(0.60f, 0.85f, 1f), new Color(0.10f, 0.32f, 0.55f)),
                    bangles = 5,
                    earrings = 0.10f,
                    browGem = true,
                    lipRing = true,
                    invertedAnkh = true,
                    hair = head, // the hair is painted on the head texture
                    spadeMesh = SavedMesh("Spade", OutfitMeshes.Spade()),
                    ponytail = 0.95f,
                    frontStrands = 0.36f,
                    leftStrand = head,
                    rightStrand = RavahHead(),
                    hipCock = 4f,
                    handOnHip = true,
                },
            });
        }

        // Ravah Namah: the forward one, always hungry, and exactly as tall as Ether. Her horns are hair, and the cup on her
        // choker is an Animal Kingdom dipping cup.
        public static WindmillBody RavahNamah()
        {
            var shape = new BodyShape(height: 1.068f, torso: 0.79f, shoulders: 0.82f, waist: 0.68f, hips: 1.40f, arms: 0.80f, legs: 1.15f,
                glutes: 0.5f, bust: 0.55f, legLength: 1.12f, neck: 0.74f);
            Material head = RavahHead();
            Material skin = GoldenSkin();
            Material leggings = Printed("Ravah Leggings", "RavahNamah/Leggings.png", 0.2f);
            leggings.mainTextureScale = new Vector2(1f, 3f);
            Material gold = Plain("Ravah Gold", new Color(0.85f, 0.62f, 0.26f), 0.7f, 0.75f);
            return MetalheadBuilder.Build(new MetalheadLook
            {
                name = "Ravah Namah",
                head = head,
                eyes = new EyeLook(EyeFamily.Serpent, new Color(0.89f, 0.19f, 0.08f)),
                eyeMesh = SavedMesh("Eye Patch", CharacterMeshes.EyePatch()),
                eye = EyeLayer(),
                irisSize = 38f,
                eyeOffset = new Vector2(0f, 4f),
                mouths = Mouths("Ravah", "Grin", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Scream", "Hiss"),
                mouthMesh = SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch()),
                mouth = MouthLayer(),
                clothes = Plain("Ravah Velvet", new Color(0.33f, 0.02f, 0.055f), 0f, 0.3f),
                trousers = leggings,
                torso = skin,
                skin = skin,
                metal = Plain("Spikes and Bullets", new Color(0.78f, 0.66f, 0.40f), 0.75f, 0.6f),
                boots = Boots(),
                headMesh = SavedMesh("Head", CharacterMeshes.Head()),
                spikeMesh = SavedMesh("Spike", CharacterMeshes.Spike()),
                shape = shape,
                hairLength = 0.54f,
                standingLean = 2f,
                spikedGauntlets = true,
                bareArms = true,
                outfit = new Outfit
                {
                    garmentMesh = SavedMesh("Ravah Corset", OutfitMeshes.Garment(shape, -0.02f, 0.505f)),
                    garment = Printed("Ravah Corset", "RavahNamah/Corset.png", 0.3f),
                    bust = Plain("Ravah Velvet", new Color(0.33f, 0.02f, 0.055f), 0f, 0.3f),
                    skirtMesh = SavedMesh("Ravah Skirt", OutfitMeshes.Skirt(shape)),
                    skirt = Printed("Ravah Skirt", "RavahNamah/Skirt.png", 0.25f),
                    heel = 0.07f,
                    ringMesh = SavedMesh("Ring", OutfitMeshes.Ring()),
                    metal = gold,
                    gem = Glowing("Ravah Blood", new Color(0.55f, 0.01f, 0.02f), new Color(0.12f, 0f, 0f)),
                    cupPendant = true,
                    tridentEarring = true,
                    skulls = 7,
                    bone = Plain("Ravah Bone", new Color(0.86f, 0.80f, 0.66f), 0f, 0.35f),
                    sockets = Plain("Ravah Sockets", new Color(0.05f, 0.015f, 0.02f), 0f, 0.1f),
                    hair = head,
                    frontStrands = 0.42f,
                    leftStrand = EtherHead(),
                    hornMesh = SavedMesh("Hair Horn", OutfitMeshes.Horn()),
                    bangsMesh = SavedMesh("Fringe", OutfitMeshes.Bangs()),
                    standingFeet = 0.19f,
                    hipCock = -4f,
                },
            });
        }

        // The pictures are called "Ravah Grin.png" and so on, in the order of MouthShape.
        internal static MouthSet Mouths(string who, params string[] pictures)
        {
            Directory.CreateDirectory(Generated);
            string path = Generated + who + " Mouths.asset";
            var set = AssetDatabase.LoadAssetAtPath<MouthSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<MouthSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            set.pictures = new Texture2D[pictures.Length];
            for (int i = 0; i < pictures.Length; i++) set.pictures[i] = Cutout("Mouths/" + who + " " + pictures[i] + ".png");
            EditorUtility.SetDirty(set);
            return set;
        }

        static MouthSet EtherMouths()
        {
            MouthSet set = Mouths("Ether", "Smirk", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Scream", "Hiss");
            set.lipDrop = new[] { 0f, 0f, 3.7f, 4.9f, 15.5f, 2.8f, 27.4f, 7.7f }; // measured on the pictures
            set.chuckle = 1.6f;
            return set;
        }

        // Only the lips are drawn; the rest of the layer is cut away and takes no part in the lighting.
        internal static Material MouthLayer()
        {
            return CutAway(Plain("Mouth Layer", Color.white, 0f, 0.4f));
        }

        internal static Material EyeLayer() => Plain("Eye Layer", Color.white, 0f, 0.5f);

        // A head with holes where the eyes are open. The Eyes sit behind it.
        static Material Face(string name, string baseColor, string normal, float smoothness)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Root + baseColor);
            if (!importer.mipMapsPreserveCoverage)
            {
                importer.mipMapsPreserveCoverage = true; // or the eyes close from far away
                importer.SaveAndReimport();
            }
            return CutAway(Textured(name, baseColor, normal, smoothness));
        }

        // Leaves out every part of the picture that is see-through.
        internal static Material CutAway(Material material)
        {
            material.SetFloat("_Mode", 1f); // "Cutout" in the Inspector
            material.SetFloat("_Cutoff", 0.5f);
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = 2450;
            return material;
        }

        static Texture2D Cutout(string file)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Root + file);
            if (!importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.alphaIsTransparency = true; // keeps dark edges away
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipMapsPreserveCoverage = true; // or thin lines vanish from far away
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Root + file);
        }

        // Each of them wears one strand of the other's hair, like the dots in a yin and yang.
        static Material EtherHead() => Face("Ether Open Face", "EtherAdah/EtherAdah_NoMouth_BaseColor.png", "EtherAdah/EtherAdah_NoMouth_Normal.png", 0.35f);
        static Material RavahHead() => Face("Ravah Open Face", "RavahNamah/RavahNamah_BaseColor.png", "RavahNamah/RavahNamah_Normal.png", 0.3f);

        // Both women have the same skin. It matches the skin painted on their faces.
        static Material GoldenSkin() => Plain("Golden Skin", new Color(0.808f, 0.596f, 0.400f), 0f, 0.3f);

        static Material Printed(string name, string picture, float smoothness)
        {
            Material material = Plain(name, Color.white, 0f, smoothness);
            material.mainTexture = Texture(picture, TextureImporterType.Default, true);
            return material;
        }

        public static Material Plain(string name, Color color, float metallic, float smoothness)
        {
            Material material = SavedMaterial(name);
            material.color = color;
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        static Material Glowing(string name, Color color, Color glow, float smoothness = 0.95f)
        {
            Material material = Plain(name, color, 0f, smoothness);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", glow);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return material;
        }

        static Material Textured(string name, string baseColor, string normal, float smoothness)
        {
            Material material = Plain(name, Color.white, 0f, smoothness);
            material.mainTexture = Texture(baseColor, TextureImporterType.Default, true);
            material.SetTexture("_BumpMap", Texture(normal, TextureImporterType.NormalMap, false));
            material.EnableKeyword("_NORMALMAP");
            return material;
        }

        // See-through materials for smoke and light beams. Additive ones only ever brighten.
        public static Material Glow(string name, string texturePath, bool additive)
        {
            Material material = SavedMaterial(name, "Legacy Shaders/Particles/" + (additive ? "Additive" : "Alpha Blended"));
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            return material;
        }

        static Material Clothes()
        {
            Material denim = Textured("Black Denim", "Shared/BlackDenim_BaseColor.png", "Shared/BlackDenim_Normal.png", 0.25f);
            denim.mainTextureScale = new Vector2(2f, 2f);
            return denim;
        }

        static Material Boots() => Plain("Black Boots", new Color(0.07f, 0.065f, 0.08f), 0f, 0.55f);

        static Material Santi()
        {
            Material material = Plain("Santi", Color.white, 1f, 0.6f);
            material.mainTexture = Texture("ChadLevi/Santi_Light_BaseColor.png", TextureImporterType.Default, true);
            material.SetTexture("_MetallicGlossMap", Texture("ChadLevi/Santi_Light_MetallicSmoothness.png", TextureImporterType.Default, false));
            material.EnableKeyword("_METALLICGLOSSMAP");
            material.SetTexture("_EmissionMap", Texture("ChadLevi/Santi_Light_Emission.png", TextureImporterType.Default, true));
            material.SetColor("_EmissionColor", Color.white);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.EnableKeyword("_EMISSION");
            return material;
        }

        static Texture2D Texture(string file, TextureImporterType type, bool isColor)
        {
            string path = Root + file;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != type || importer.sRGBTexture != isColor)
            {
                importer.textureType = type;
                importer.sRGBTexture = isColor;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Reuses the material if it's already there, so scenes that use it stay connected.
        static Material SavedMaterial(string name, string shader = "Standard")
        {
            Directory.CreateDirectory(Generated);
            string path = Generated + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static Mesh SavedMesh(string name, Mesh mesh)
        {
            Directory.CreateDirectory(Generated);
            string path = Generated + name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            mesh.name = name;
            if (saved != null)
            {
                // Refresh it in place, so scenes that use it stay connected.
                EditorUtility.CopySerialized(mesh, saved);
                return saved;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
