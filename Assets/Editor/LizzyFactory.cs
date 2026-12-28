using Shredmancer.Characters;
using UnityEditor;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Lizzy Sparks, who works at the Coffee Shop until somebody asks her to sing.
    // Her words are in StreamingAssets/Talk/Barista.txt, what she sells is in Scripts/Drinks/DrinkRules.
    public static partial class CharacterFactory
    {
        // The brightest person in town, and one of the shortest. Mouth 5 is her clean voice, mouth 7 is the other one.
        public static WindmillBody LizzySparks()
        {
            var shape = new BodyShape(height: 0.951f, torso: 0.84f, shoulders: 0.85f, waist: 0.74f, hips: 1.20f, arms: 0.76f, legs: 1.0f,
                glutes: 0.35f, bust: 0.42f, legLength: 1.08f, neck: 0.75f);
            Material skin = Plain("Lizzy Skin", new Color(0.925f, 0.745f, 0.643f), 0f, 0.3f);
            Material yellow = Printed("Lizzy Sleeve", "LizzySparks/Sleeve.png", 0.12f);
            Material gold = Plain("Lizzy Gold", new Color(0.95f, 0.74f, 0.28f), 0.7f, 0.8f);
            Material blue = Plain("Lizzy Clip", new Color(0.10f, 0.45f, 0.95f), 0.1f, 0.8f);
            Mesh ring = SavedMesh("Ring", OutfitMeshes.Ring());
            WindmillBody lizzy = MetalheadBuilder.Build(new MetalheadLook
            {
                name = "Lizzy Sparks",
                head = Face("Lizzy Open Face", "LizzySparks/LizzySparks_NoMouth_BaseColor.png", "LizzySparks/LizzySparks_NoMouth_Normal.png", 0.3f),
                eyes = new EyeLook(EyeFamily.Round, new Color(0.24f, 0.56f, 0.76f)),
                eyeMesh = SavedMesh("Eye Patch", CharacterMeshes.EyePatch()),
                eye = EyeLayer(),
                irisSize = 34f,
                eyeOffset = new Vector2(0f, -3f),
                mouths = Mouths("Lizzy", "Smile", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Growl"),
                mouthMesh = SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch()),
                mouth = MouthLayer(),
                clothes = yellow,
                torso = yellow,
                skin = skin,
                trousers = Printed("Lizzy Jeans", "People/Trousers Blue Denim.png", 0.12f),
                metal = gold,
                boots = Plain("Lizzy Trainers", new Color(0.84f, 0.26f, 0.18f), 0f, 0.4f),
                headMesh = SavedMesh("Head", CharacterMeshes.Head()),
                spikeMesh = SavedMesh("Spike", CharacterMeshes.Spike()),
                shape = shape,
                hairLength = 0f, // see GrowHair below
                standingLean = 0f,
                bareArms = true,
                noBelt = true,
                outfit = new Outfit
                {
                    bust = yellow,
                    ringMesh = ring,
                    metal = gold,
                    bangles = 1,
                    earrings = 0.05f,
                    standingFeet = 0.17f,
                    hipCock = 3f,
                },
            });

            Dress(lizzy, SavedMesh("Lizzy Shirt", PersonClothes.Top(lizzy, -0.06f, 0.012f, 0.4f, 0f)), Printed("Lizzy Shirt", "LizzySparks/Shirt.png", 0.12f));
            Material apron = CutAway(Printed("Lizzy Apron", "LizzySparks/Apron.png", 0.15f));
            Add(SavedMesh("Lizzy Apron", PersonClothes.Top(lizzy, -0.115f, 0.026f, 0.55f, 0f)), "Apron", lizzy.hips, apron, Vector3.zero, Vector3.one);
            foreach (WindmillBody.Limb arm in lizzy.arms) arm.upper.GetComponent<Renderer>().sharedMaterial = yellow;

            // A hair clip, shaped like the only thing it could be.
            Transform skull = lizzy.neck.Find("Head");
            Quaternion towards = Quaternion.Euler(-30f, 48f, 0f);
            Transform clip = MetalheadBuilder.Pivot("Lightning clip", skull, towards * new Vector3(0f, 0f, 0.60f));
            clip.localRotation = towards * Quaternion.Euler(0f, 0f, -14f);
            Bolt(new Vector3(0.010f, 0.072f, 0f), 42f, 0.17f);
            Bolt(Vector3.zero, 104f, 0.115f);
            Bolt(new Vector3(-0.010f, -0.072f, 0f), 42f, 0.17f);

            var hair = new HairStyle { line = HairLines.Full, type = HairType.Wavy, roots = new Color(0.74f, 0.37f, 0.13f), tips = new Color(1f, 0.83f, 0.42f) };
            hair.Set(null, 0.44f);
            hair.Set(d => d.z > 0.30f && d.y > 0.30f && Mathf.Abs(d.x) < 0.45f, 0.13f);
            var grow = lizzy.gameObject.AddComponent<GrowHair>();
            grow.body = lizzy;
            grow.style = hair;
            lizzy.Pose(0f, 0f, 0f);
            return lizzy;

            void Bolt(Vector3 at, float tilt, float length) =>
                Add(Primitive(PrimitiveType.Cube), "Bolt", clip, blue, at, new Vector3(0.038f, length, 0.03f)).localRotation = Quaternion.Euler(0f, 0f, -tilt);
        }
    }
}
