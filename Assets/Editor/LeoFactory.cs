using Shredmancer.Characters;
using UnityEditor;
using UnityEngine;

namespace Shredmancer.EditorTools
{
    // Leo Pitt, who plays on the bridge in the park until somebody asks him to sing somewhere else.
    // His words are in StreamingAssets/Talk/Leo.txt, his hours in Scripts/Outdoors/ParkRules.
    public static partial class CharacterFactory
    {
        // He sleeps outside and carries himself like he owns it. Mouth 5 is the singer, mouth 7 the other singer.
        public static WindmillBody LeoPitt()
        {
            var shape = new BodyShape(height: 1.07f, torso: 0.98f, shoulders: 1.10f, waist: 0.88f, arms: 0.95f, legs: 0.92f, legLength: 1.05f, neck: 0.95f);
            Material skin = Plain("Leo Skin", new Color(0.737f, 0.518f, 0.361f), 0f, 0.25f);
            Material shirt = Printed("Leo Shirt", "LeoPitt/Shirt.png", 0.08f), robe = Printed("Leo Robe", "LeoPitt/Robe.png", 0.22f);
            Material sleeve = Printed("Leo Robe Sleeve", "LeoPitt/RobeSleeve.png", 0.22f);
            Material bronze = Plain("Leo Bronze", new Color(0.80f, 0.55f, 0.24f), 0.7f, 0.65f);
            WindmillBody leo = MetalheadBuilder.Build(new MetalheadLook
            {
                name = "Leo Pitt",
                head = Face("Leo Open Face", "LeoPitt/LeoPitt_NoMouth_BaseColor.png", "LeoPitt/LeoPitt_NoMouth_Normal.png", 0.25f),
                eyes = new EyeLook(EyeFamily.Round, new Color(0.40f, 0.50f, 0.22f)),
                eyeMesh = SavedMesh("Eye Patch", CharacterMeshes.EyePatch()),
                eye = EyeLayer(),
                irisSize = 28f,
                eyeOffset = new Vector2(0f, 0f),
                mouths = Mouths("Leo", "Rest", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Growl"),
                mouthMesh = SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch()),
                mouth = MouthLayer(),
                clothes = shirt,
                torso = shirt,
                skin = skin,
                trousers = Printed("Leo Jeans", "People/Trousers Ripped Denim.png", 0.08f),
                metal = bronze,
                boots = Plain("Leo Boots", new Color(0.23f, 0.15f, 0.09f), 0f, 0.15f),
                headMesh = SavedMesh("Head", CharacterMeshes.Head()),
                spikeMesh = SavedMesh("Spike", CharacterMeshes.Spike()),
                shape = shape,
                hairLength = 0.78f,
                standingLean = -1f, // chin up
                bareArms = true,
                noBelt = true,
            });
            Dress(leo, SavedMesh("Leo Shirt", PersonClothes.Top(leo, -0.07f, 0.012f, 0.7f, 0f)), shirt);
            Add(SavedMesh("Leo Robe", PersonClothes.Top(leo, -0.15f, 0.036f, 1f, 0.22f)), "Robe", leo.hips, robe, Vector3.zero, Vector3.one);
            foreach (WindmillBody.Limb arm in leo.arms)
            {
                arm.thickness += 0.014f; // wide sleeves
                arm.upper.GetComponent<Renderer>().sharedMaterial = arm.lower.GetComponent<Renderer>().sharedMaterial = sleeve;
            }

            var locks = leo.GetComponentInChildren<HairLocks>();
            locks.dreads = true;
            locks.lockCount = 32;
            locks.rootWidth = 0.056f;
            locks.swing = 0.975f; // they're heavy
            locks.Restart();

            // What he has for a crown: a bronze string, wound around three times, with the tuning pegs still on it.
            Transform crown = MetalheadBuilder.Pivot("Crown", leo.neck.Find("Head"), new Vector3(0f, 0.27f, -0.01f));
            crown.localRotation = Quaternion.Euler(-9f, 0f, 3f);
            for (int i = 0; i < 3; i++)
            {
                var around = new Vector3[41];
                for (int k = 0; k < around.Length; k++)
                {
                    float angle = k * 2f * Mathf.PI / (around.Length - 1);
                    around[k] = new Vector3(Mathf.Cos(angle) * 0.465f, (i - 1) * 0.022f + 0.02f * Mathf.Sin(angle * 2f + i * 2f), Mathf.Sin(angle) * 0.465f);
                }
                Add(SavedMesh("Leo Crown " + i, PracticeRoomMeshes.Cable(around, 0.011f)), "String", crown, bronze, Vector3.zero, Vector3.one);
            }
            for (int i = -2; i <= 2; i++)
            {
                Transform peg = MetalheadBuilder.Pivot("Peg", crown, Quaternion.Euler(0f, i * 27f, 0f) * new Vector3(0f, 0.03f, 0.475f));
                peg.localRotation = Quaternion.Euler(0f, i * 27f, i * -5f);
                float high = i == 0 ? 0.13f : 0.10f;
                Add(Primitive(PrimitiveType.Cylinder), "Post", peg, bronze, new Vector3(0f, high * 0.5f, 0f), new Vector3(0.022f, high * 0.5f, 0.022f));
                Add(Primitive(PrimitiveType.Sphere), "Button", peg, bronze, new Vector3(0f, high + 0.02f, 0f), new Vector3(0.07f, 0.06f, 0.028f));
            }

            // The beard is painted on, and grows as well.
            var beard = new HairStyle { line = HairLines.None, beardLine = HairLines.FullBeard, beardType = HairType.Wavy, roots = new Color(0.20f, 0.115f, 0.075f), tips = new Color(0.46f, 0.28f, 0.15f) };
            beard.SetBeard(0.055f, 0f);
            var grow = leo.gameObject.AddComponent<GrowHair>();
            grow.body = leo;
            grow.style = beard;
            leo.Pose(0f, 0f, 0f);
            return leo;
        }
    }
}
