using System.IO;
using System.Linq;
using Shredmancer.Characters;
using UnityEditor;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Fills the box of parts that random people and the character creator use.
    // A new shirt, jacket, nose or face paint: put its picture in Assets/Characters/People and add a line here.
    public static class PersonFactory
    {
        const string Pictures = "Assets/Characters/People/";
        const string Folder = "Assets/Characters/Resources/";

        [MenuItem("Shredmancer/Refresh Person Parts")]
        static void RefreshFromMenu() => Refresh();

        public static PersonParts Refresh()
        {
            Directory.CreateDirectory(Folder);
            string path = Folder + PersonParts.Place + ".asset";
            var parts = AssetDatabase.LoadAssetAtPath<PersonParts>(path);
            if (parts == null)
            {
                parts = ScriptableObject.CreateInstance<PersonParts>();
                AssetDatabase.CreateAsset(parts, path);
            }

            parts.skinGrain = Readable("Skin Grain");
            parts.hairStrands = Readable("Hair Strands");
            parts.eyes = new[] { "Plain", "Wide", "Sleepy", "Narrow", "Lashes", "Droopy" }
                .Select(name => new PersonParts.Choice { name = name, picture = Readable($"Eyes {name} White"), lines = Readable($"Eyes {name} Lines") }).ToArray();
            parts.brows = Faces("Brows", "Straight", "Angry", "Arched", "Bushy", "Worried", "Unibrow");
            parts.noses = Faces("Nose", "Small", "Long", "Wide", "Broken", "Bulb", "Old");
            parts.paints = Faces("Paint", "Freckles", "Smoky", "Tears", "War", "Scar", "Nosebleed", "Corpse", "Frost");
            parts.mouthNames = new[] { "Thin", "Full", "Gap" };
            parts.mouths = parts.mouthNames.Select(name => CharacterFactory.Mouths("Crowd " + name, "Rest", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Scream")).ToArray();

            Color black = new Color(0.12f, 0.11f, 0.13f);
            parts.shirts = new[]
            {
                Cloth("Shirt", "Plain Black", new Color(0.14f, 0.13f, 0.15f)), Cloth("Shirt", "Iron Prophet", black), Cloth("Shirt", "Bonglords", black),
                Cloth("Shirt", "Fourfold Fury", new Color(0.36f, 0.07f, 0.08f)), Cloth("Shirt", "Skyforge", new Color(0.11f, 0.16f, 0.30f)),
                Cloth("Shirt", "Slow End", new Color(0.24f, 0.19f, 0.16f)), Cloth("Shirt", "Velvet Venom", new Color(0.11f, 0.05f, 0.09f)),
                Cloth("Shirt", "Goat", black), Cloth("Shirt", "Unreadable", black), Cloth("Shirt", "Ohm", new Color(0.13f, 0.23f, 0.17f)),
                Cloth("Shirt", "Plain White", new Color(0.77f, 0.74f, 0.70f)), Cloth("Shirt", "Security", new Color(0.84f, 0.69f, 0.14f)),
            };
            parts.jackets = new[]
            {
                Cloth("Jacket", "Battle Denim", Color.white), Cloth("Jacket", "Battle Black", Color.white),
                Cloth("Jacket", "Leather", new Color(0.12f, 0.11f, 0.12f), true), Cloth("Jacket", "Flannel", new Color(0.32f, 0.07f, 0.07f), true),
            };
            parts.trousers = new[] { "Black Denim", "Blue Denim", "Ripped Denim", "Camo", "Striped", "Leopard" }.Select(name => Cloth("Trousers", name, Color.white)).ToArray();
            parts.skirt = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Characters/RavahNamah/Skirt.png");

            parts.head = CharacterFactory.SavedMesh("Head", CharacterMeshes.Head());
            parts.mouthPatch = CharacterFactory.SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch());
            parts.eyePatch = CharacterFactory.SavedMesh("Eye Patch", CharacterMeshes.EyePatch());
            parts.spike = CharacterFactory.SavedMesh("Spike", CharacterMeshes.Spike());
            parts.ring = CharacterFactory.SavedMesh("Ring", OutfitMeshes.Ring());
            parts.cloth = CharacterFactory.Plain("Person Cloth", Color.white, 0f, 0.15f);
            parts.cloth.enableInstancing = true;
            parts.faceCutout = CharacterFactory.CutAway(CharacterFactory.Plain("Person Face", Color.white, 0f, 0.25f));
            parts.mouth = CharacterFactory.MouthLayer();
            parts.eye = CharacterFactory.EyeLayer();
            parts.metal = CharacterFactory.Plain("Spikes and Bullets", new Color(0.78f, 0.66f, 0.40f), 0.75f, 0.6f);

            EditorUtility.SetDirty(parts);
            AssetDatabase.SaveAssets();
            return parts;
        }

        static PersonParts.Choice[] Faces(string kind, params string[] names) =>
            names.Select(name => new PersonParts.Choice { name = name, picture = Readable(kind + " " + name) }).ToArray();

        static PersonParts.Choice Cloth(string kind, string name, Color plain, bool sleeves = false) => new PersonParts.Choice
        {
            name = name,
            picture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Pictures}{kind} {name}.png"),
            plain = plain,
            sleeves = sleeves,
        };

        // The game mixes these itself, so it has to be able to read every pixel exactly as painted.
        static Texture2D Readable(string name)
        {
            string path = Pictures + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer.isReadable || importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None ||
                importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.isReadable = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
