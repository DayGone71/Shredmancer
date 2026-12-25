using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Turns a PersonRecipe into a body. Works while the game is running. The body is the same
    // WindmillBody the story characters have, so it can do everything they can.
    public static class PersonBuilder
    {
        // False until the parts exist: use the menu item Shredmancer > Scenes > Create Character Creator Scene once.
        public static bool Ready => PersonParts.Loaded != null;

        static readonly Dictionary<(Texture2D, Color, float), Material> shared = new Dictionary<(Texture2D, Color, float), Material>();

        // crowd = a smaller face picture and simpler hair, for when there are many of them.
        public static WindmillBody Build(PersonRecipe recipe, bool crowd = false)
        {
            PersonParts parts = PersonParts.Loaded;
            recipe = Safe(recipe, parts);
            BodyShape shape = recipe.Shape;
            PersonRecipe.Cut cut = recipe.WornCut;

            Material skin = Shared(parts, null, recipe.skin, 0.25f);
            PersonParts.Choice shirt = parts.shirts[recipe.shirt], bottoms = parts.trousers[recipe.trousers];
            Material sleeve = Shared(parts, null, shirt.plain, 0.12f);
            Material trousers = Shared(parts, bottoms.picture, Color.white, 0.15f);
            Material boots = Shared(parts, null, BootColour(recipe.shoes), recipe.shoes == PersonRecipe.Shoes.BlackBoots ? 0.55f : 0.3f);
            bool topless = cut == PersonRecipe.Cut.Shirtless;

            var made = new List<Object>();
            var face = Make(new Material(parts.faceCutout));
            face.mainTexture = Make(PersonFace.Paint(recipe, parts, crowd));

            var look = new MetalheadLook
            {
                name = recipe.name,
                head = face,
                headMesh = parts.head,
                spikeMesh = parts.spike,
                mouths = parts.mouths[recipe.mouth],
                mouthMesh = parts.mouthPatch,
                mouth = parts.mouth,
                eyes = new EyeLook { family = EyeFamily.Round, iris = recipe.eyeColour, white = new Color(0.92f, 0.90f, 0.87f) },
                eyeMesh = parts.eyePatch,
                eye = parts.eye,
                skin = skin,
                torso = skin, // tops are a layer of their own
                clothes = skin,
                trousers = trousers,
                metal = parts.metal,
                boots = boots,
                shape = shape,
                hairLength = 0f,
                bareArms = true,
                spikedGauntlets = recipe.gauntlets,
                noBelt = !recipe.bulletBelt,
                standingLean = Mathf.Lerp(5f, -3f, recipe.belly), // a big belly pulls the shoulders back
                outfit = new Outfit
                {
                    bust = skin,
                    heel = recipe.shoes == PersonRecipe.Shoes.Platforms ? 0.07f : 0f,
                    ringMesh = parts.ring,
                    metal = recipe.choker ? parts.metal : null,
                    standingFeet = Mathf.Max(0.17f, 0.10f + 0.075f * shape.torso * shape.hips),
                    wideFeet = 0.38f,
                },
            };
            if (recipe.legwear == PersonRecipe.Legwear.Skirt)
            {
                look.outfit.skirtMesh = Make(OutfitMeshes.Skirt(shape));
                look.outfit.skirt = Shared(parts, parts.skirt, Color.white, 0.2f);
            }

            WindmillBody body = MetalheadBuilder.Build(look);
            Transform root = body.transform, head = FindHead(body);
            var person = root.gameObject.AddComponent<Person>();
            person.recipe = recipe;
            foreach (Object thing in made) person.Own(thing);

            // Bare shins under shorts and short skirts' own leggings stay as they are.
            if (recipe.legwear == PersonRecipe.Legwear.Shorts)
                foreach (WindmillBody.Limb leg in body.legs) Paint(leg.lower, skin);

            DressTop(body, person, recipe, parts, cut, shirt, sleeve, topless);
            Jewellery(body, head, recipe, parts);
            Ears(head, skin);
            Hair(body, person, head, recipe, parts, crowd);
            person.Measure(body, head);
            if (crowd) DropHidden(body.hips);
            return body;

            T Make<T>(T thing) where T : Object
            {
                made.Add(thing);
                return thing;
            }
        }

        static void DressTop(WindmillBody body, Person person, PersonRecipe recipe, PersonParts parts, PersonRecipe.Cut cut,
                             PersonParts.Choice shirt, Material sleeve, bool topless)
        {
            // A T-shirt hangs, a crop top clings.
            bool crop = cut == PersonRecipe.Cut.CropTop, tucked = recipe.bulletBelt || recipe.legwear == PersonRecipe.Legwear.Skirt;
            float hem = crop ? 0.29f : tucked ? 0.03f : -0.09f;
            float loose = crop ? 0.1f : tucked ? 0.35f : 0.75f;
            if (!topless)
            {
                Mesh mesh = person.Own(PersonClothes.Top(body, hem, 0.012f, loose, 0f));
                MetalheadBuilder.MeshPart(mesh, "Shirt", body.hips, Shared(parts, shirt.picture, Color.white, 0.12f), Vector3.zero, Vector3.one);

                // Nobody sees what's under it.
                if (!crop)
                    foreach (Transform part in body.hips)
                        if (PersonClothes.IsBody(part.name)) part.GetComponent<Renderer>().enabled = false;
            }

            bool upper = cut == PersonRecipe.Cut.TShirt || cut == PersonRecipe.Cut.LongSleeves, lower = cut == PersonRecipe.Cut.LongSleeves;
            Material upperSleeve = sleeve, lowerSleeve = sleeve;
            if (recipe.jacket >= 0)
            {
                PersonParts.Choice jacket = parts.jackets[recipe.jacket];
                Mesh mesh = person.Own(PersonClothes.Top(body, 0.02f, topless ? 0.018f : 0.030f, 0.6f, Mathf.Lerp(0.17f, 0.30f, recipe.belly)));
                MetalheadBuilder.MeshPart(mesh, "Jacket", body.hips, Shared(parts, jacket.picture, Color.white, 0.25f), Vector3.zero, Vector3.one);
                if (jacket.sleeves)
                {
                    upper = lower = true;
                    upperSleeve = lowerSleeve = Shared(parts, null, jacket.plain, 0.25f);
                }
            }
            for (int i = 0; i < 2; i++)
            {
                if (upper) Paint(body.arms[i].upper, upperSleeve);
                if (lower) Paint(body.arms[i].lower, lowerSleeve);
            }
        }

        static void Jewellery(WindmillBody body, Transform head, PersonRecipe recipe, PersonParts parts)
        {
            float unit = head.localScale.x;
            for (int side = -1; side <= 1; side += 2)
            {
                if (recipe.earrings)
                    MetalheadBuilder.MeshPart(parts.ring, "Earring", head, parts.metal, new Vector3(side * 0.535f, -0.19f, 0f), Vector3.one * (0.045f / unit))
                        .localRotation = Quaternion.Euler(0f, side * 25f, 90f);

                WindmillBody.Limb arm = body.arms[side < 0 ? 0 : 1];
                if (recipe.bangles == 0) continue;
                Transform wrist = MetalheadBuilder.Pivot("Bangles", arm.lower, Vector3.zero);
                for (int i = 0; i < recipe.bangles; i++)
                {
                    float across = arm.thickness * 1.7f + 0.026f;
                    MetalheadBuilder.MeshPart(parts.ring, "Bangle", wrist, parts.metal, new Vector3(0f, 0.04f + i * 0.022f, 0f), new Vector3(across, 0.12f, across))
                        .localRotation = Quaternion.Euler(i * 7f - 8f, 0f, 6f - i * 5f);
                }
            }
            body.Pose(0f, 0f, 0f); // which also undoes the stretching of the bangles
        }

        static void Ears(Transform head, Material skin)
        {
            for (int side = -1; side <= 1; side += 2)
                MetalheadBuilder.Part(PrimitiveType.Sphere, "Ear", head, skin, new Vector3(side * 0.495f, -0.02f, 0f), new Vector3(0.075f, 0.21f, 0.14f))
                    .localRotation = Quaternion.Euler(0f, side * -20f, side * -6f);
        }

        static void Hair(WindmillBody body, Person person, Transform head, PersonRecipe recipe, PersonParts parts, bool crowd)
        {
            HairStyle style = recipe.hair;
            var colours = person.Own(new Material(parts.cloth));
            colours.mainTexture = person.Own(PersonFace.PaintHair(style, parts));
            colours.SetFloat("_Glossiness", Mathf.Lerp(0.42f, 0.15f, style.TypeOn(true).fluff));
            body.gameObject.AddComponent<Hairdo>().Build(body, head, style, colours, crowd);
        }

        // What's covered by a shirt is never drawn, so a crowd doesn't need to carry it around.
        // The transforms stay, because hair and poses still use them.
        static void DropHidden(Transform holder)
        {
            foreach (Transform part in holder)
            {
                var renderer = part.GetComponent<MeshRenderer>();
                if (renderer == null || renderer.enabled) continue;
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(part.GetComponent<MeshFilter>());
            }
        }

        static Transform FindHead(WindmillBody body) => body.neck.Find("Head");

        static void Paint(Transform part, Material material) => part.GetComponent<Renderer>().sharedMaterial = material;

        static Color BootColour(PersonRecipe.Shoes shoes) => shoes switch
        {
            PersonRecipe.Shoes.BrownBoots => new Color(0.30f, 0.17f, 0.09f),
            PersonRecipe.Shoes.WhiteTrainers => new Color(0.82f, 0.80f, 0.74f),
            PersonRecipe.Shoes.RedTrainers => new Color(0.55f, 0.07f, 0.07f),
            _ => new Color(0.07f, 0.065f, 0.08f),
        };

        // People in the same shirt share one material, which is cheaper to draw.
        static Material Shared(PersonParts parts, Texture2D picture, Color colour, float smoothness)
        {
            var key = (picture, colour, smoothness);
            if (shared.TryGetValue(key, out Material material) && material != null) return material;
            material = new Material(parts.cloth) { color = colour, mainTexture = picture, enableInstancing = true };
            material.SetFloat("_Glossiness", smoothness);
            return shared[key] = material;
        }

        // An older save can point at parts that no longer exist.
        static PersonRecipe Safe(PersonRecipe recipe, PersonParts parts)
        {
            recipe = recipe.Copy();
            recipe.eyes = Within(recipe.eyes, parts.eyes.Length, 0);
            recipe.brows = Within(recipe.brows, parts.brows.Length, 0);
            recipe.nose = Within(recipe.nose, parts.noses.Length, 0);
            recipe.mouth = Within(recipe.mouth, parts.mouths.Length, 0);
            recipe.paint = Within(recipe.paint, parts.paints.Length, -1);
            recipe.shirt = Within(recipe.shirt, parts.shirts.Length, 0);
            recipe.jacket = Within(recipe.jacket, parts.jackets.Length, -1);
            recipe.trousers = Within(recipe.trousers, parts.trousers.Length, 0);
            if (!recipe.hair.Fits && !recipe.hair.Modernise()) recipe.hair = new HairStyle();
            return recipe;

            int Within(int value, int count, int lowest) => Mathf.Clamp(value, lowest, count - 1);
        }
    }
}
