using System;
using UnityEngine;

namespace Shredmancer.Gear
{
    // Builds Ravah's mic stand: a dinner fork as tall as she is, like the one in her ear.
    public static class MicStandBuilder
    {
        public class Materials
        {
            public Material fork, dark, metal, grille, band;
        }

        // The mic ends up just below a mouth at this height.
        public static MicStandModel Build(float mouthHeight, Materials look, Func<Mesh, Mesh> keepMesh)
        {
            Transform root = new GameObject("Mic Stand").transform;
            var stand = root.gameObject.AddComponent<MicStandModel>();

            Mesh foot = keepMesh(GearMeshes.Lathe("Mic Stand Foot", new[]
            {
                new Vector2(0.17f, 0f), new Vector2(0.17f, 0.014f), new Vector2(0.17f, 0.014f), new Vector2(0.06f, 0.034f), new Vector2(0.016f, 0.075f), new Vector2(0f, 0.075f),
            }, false));
            GearParts.FromMesh(foot, root, look.dark, Vector3.zero);

            // The mic lies on the bridge between the tines, tilted up towards the mouth.
            Quaternion tilt = Quaternion.Euler(-62f, 0f, 0f); // its own Y runs from the cable to the grille
            Vector3 grille = new Vector3(0f, mouthHeight - 0.105f, -0.075f);
            Vector3 along = tilt * Vector3.up;
            Vector3 held = grille - along * 0.105f;

            float bridge = held.y - 0.022f;
            float neck = bridge - 0.17f;
            GearParts.Rod("Pole", root, look.fork, Vector3.up * 0.05f, new Vector3(0f, neck + 0.02f, 0f), 0.011f);
            GearParts.Rod("Pole sleeve", root, look.dark, Vector3.up * 0.07f, new Vector3(0f, neck * 0.55f, 0f), 0.016f);
            GearParts.Rod("Clutch", root, look.metal, new Vector3(0f, neck * 0.55f, 0f), new Vector3(0f, neck * 0.55f + 0.05f, 0f), 0.021f);
            GearParts.FromMesh(keepMesh(GearMeshes.Plank("Mic Fork", ForkOutline(), -0.006f, 0.006f)), root, look.fork, new Vector3(0f, neck, held.z));
            GearParts.Rod("Fork joint", root, look.fork, new Vector3(0f, neck + 0.02f, 0f), new Vector3(0f, neck + 0.02f, held.z), 0.012f);

            BuildMic(root, look, keepMesh, grille, tilt);
            BuildCable(root, look, grille - along * 0.21f, held.z);

            stand.mouth = new Vector3(0f, mouthHeight, -0.115f);
            stand.grip = new Vector3(0f, neck - 0.04f, 0f);
            return stand;
        }

        // Only the outer tines: the mic takes the place of the middle one.
        static Vector2[] ForkOutline() => new[]
        {
            new Vector2(-0.011f, 0f), new Vector2(0.011f, 0f), new Vector2(0.016f, 0.06f), new Vector2(0.050f, 0.10f), new Vector2(0.060f, 0.15f),
            new Vector2(0.060f, 0.27f), new Vector2(0.054f, 0.31f), new Vector2(0.046f, 0.27f), new Vector2(0.042f, 0.155f),
            new Vector2(-0.042f, 0.155f), new Vector2(-0.046f, 0.27f), new Vector2(-0.054f, 0.31f), new Vector2(-0.060f, 0.27f),
            new Vector2(-0.060f, 0.15f), new Vector2(-0.050f, 0.10f), new Vector2(-0.016f, 0.06f),
        };

        static void BuildMic(Transform root, Materials look, Func<Mesh, Mesh> keepMesh, Vector3 grille, Quaternion tilt)
        {
            Transform mic = new GameObject("Microphone").transform;
            mic.SetParent(root, false);
            mic.localPosition = grille;
            mic.localRotation = tilt;
            Mesh handle = keepMesh(GearMeshes.Lathe("Mic Handle", new[]
            {
                new Vector2(0f, -0.21f), new Vector2(0.011f, -0.21f), new Vector2(0.011f, -0.21f), new Vector2(0.013f, -0.19f),
                new Vector2(0.021f, -0.05f), new Vector2(0.027f, -0.022f),
            }, false, 20));
            GearParts.FromMesh(handle, mic, look.dark, Vector3.zero);
            GearParts.Shape(PrimitiveType.Sphere, "Grille", mic, look.grille, Vector3.zero, new Vector3(0.062f, 0.068f, 0.062f));
            GearParts.Rod("Grille band", mic, look.metal, Vector3.up * -0.006f, Vector3.up * 0.005f, 0.0325f);
            GearParts.Rod("Tape", mic, look.band, Vector3.up * -0.14f, Vector3.up * -0.12f, 0.0185f);
            GearParts.Shape(PrimitiveType.Cube, "Switch", mic, look.metal, new Vector3(0f, -0.075f, 0.0195f), new Vector3(0.008f, 0.018f, 0.006f));
        }

        // From the back of the mic it hangs down in a loop, winds around the pole and runs off to the crowd's side.
        static void BuildCable(Transform root, Materials look, Vector3 from, float forkZ)
        {
            const int hang = 9, winds = 40;
            Vector3 last = from;
            for (int i = 1; i <= hang + winds; i++)
            {
                Vector3 next;
                if (i <= hang)
                {
                    float t = (float)i / hang;
                    next = Vector3.Lerp(from, new Vector3(0f, from.y - 0.36f, 0.022f), t) + new Vector3(0f, -0.10f, 0.07f) * Mathf.Sin(t * Mathf.PI);
                }
                else
                {
                    float t = (float)(i - hang) / winds, angle = t * 5f * 2f * Mathf.PI;
                    next = new Vector3(Mathf.Sin(angle) * 0.022f, Mathf.Lerp(from.y - 0.36f, 0.10f, t), Mathf.Cos(angle) * 0.022f);
                }
                GearParts.Rod("Cable", root, look.dark, last, next, 0.0042f);
                last = next;
            }
            Vector3[] floor = { new Vector3(0.05f, 0.05f, 0.10f), new Vector3(0.12f, 0.006f, 0.19f), new Vector3(0.30f, 0.006f, 0.24f), new Vector3(0.52f, 0.006f, 0.16f), new Vector3(0.70f, 0.006f, 0.02f) };
            foreach (Vector3 next in floor)
            {
                GearParts.Rod("Cable", root, look.dark, last, next, 0.0042f);
                last = next;
            }
        }
    }
}
