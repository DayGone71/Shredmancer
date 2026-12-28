using System;
using UnityEngine;

namespace Shredmancer.Gear
{
    // Builds a guitar or a bass from a preset.
    public static class GuitarBuilder
    {
        public class Materials
        {
            public Material body, neck, fretboard, metal, accent, dark;
        }

        const float BodyFront = 0.0225f;
        const float FretboardFront = 0.037f;

        // keepMesh gets every new mesh and returns the one to use, so the editor can save them as files.
        public static GuitarModel Build(GuitarPreset preset, Materials look, Func<Mesh, Mesh> keepMesh)
        {
            Transform root = new GameObject(preset.name).transform;
            var guitar = root.gameObject.AddComponent<GuitarModel>();
            guitar.guitarName = preset.name;
            guitar.frets = preset.frets;
            guitar.strings = new Transform[preset.strings];
            guitar.scaleLength = preset.scaleLength;
            guitar.bridgeX = preset.bridgeX;
            guitar.spacingAtNut = preset.spacingAtNut;
            guitar.spacingAtBridge = preset.spacingAtBridge;
            guitar.strapHorn = new Vector3(preset.strapHorn.x, preset.strapHorn.y, 0f);
            guitar.strapTail = new Vector3(preset.strapTail.x, preset.strapTail.y, 0f);

            void Plank(string part, Vector2[] outline, float back, float front, Material material, float x = 0f) =>
                GearParts.FromMesh(keepMesh(GearMeshes.Plank(preset.name + " " + part, outline, back, front)), root, material, new Vector3(x, 0f, 0f));

            Plank("Body", preset.roundBody ? GearMeshes.Smooth(preset.body) : preset.body, preset.bodyBack, BodyFront, look.body);

            float nut = guitar.NutX;
            float boardEnd = guitar.FretX(preset.frets) + 0.012f;
            Plank("Fretboard", NeckOutline(guitar, nut, boardEnd), 0.027f, FretboardFront, look.fretboard);
            Plank("Neck", NeckOutline(guitar, nut, preset.neckEnd), 0.001f, 0.027f, look.neck);
            Plank("Headstock", preset.headstock, 0.002f, 0.022f, preset.bareHeadstock ? look.neck : look.body, nut);

            BuildFrets(root, guitar, look, nut);
            BuildHardware(root, guitar, preset, look, boardEnd);
            BuildStrings(root, guitar, preset, look, nut);
            return guitar;
        }

        static float HalfWidth(GuitarModel guitar, float x) => guitar.StringY(guitar.StringCount - 1, x, guitar.StringCount) + 0.007f;

        static Vector2[] NeckOutline(GuitarModel guitar, float from, float to) => new[]
        {
            new Vector2(from, -HalfWidth(guitar, from)), new Vector2(to, -HalfWidth(guitar, to)),
            new Vector2(to, HalfWidth(guitar, to)), new Vector2(from, HalfWidth(guitar, from)),
        };

        static void BuildFrets(Transform root, GuitarModel guitar, Materials look, float nut)
        {
            GearParts.Shape(PrimitiveType.Cube, "Nut", root, look.accent, new Vector3(nut, 0f, 0.032f),
                new Vector3(0.006f, HalfWidth(guitar, nut) * 2f, 0.022f));
            for (int fret = 1; fret <= guitar.frets; fret++)
            {
                float x = guitar.FretX(fret);
                GearParts.Shape(PrimitiveType.Cube, "Fret " + fret, root, look.metal, new Vector3(x, 0f, FretboardFront),
                    new Vector3(0.0028f, HalfWidth(guitar, x) * 2f, 0.005f));

                int inOctave = fret % 12;
                if (inOctave != 0 && inOctave != 3 && inOctave != 5 && inOctave != 7 && inOctave != 9) continue;
                float middle = (guitar.FretX(fret - 1) + x) * 0.5f;
                for (int dot = 0; dot < (inOctave == 0 ? 2 : 1); dot++)
                {
                    float y = inOctave == 0 ? (dot * 2 - 1) * 0.014f : 0f;
                    GearParts.Rod("Dot", root, look.metal, new Vector3(middle, y, 0.036f), new Vector3(middle, y, 0.0378f), 0.0045f);
                }
            }
        }

        static void BuildHardware(Transform root, GuitarModel guitar, GuitarPreset preset, Materials look, float boardEnd)
        {
            float bridge = guitar.bridgeX;
            GearParts.Shape(PrimitiveType.Cube, "Bridge", root, look.metal, new Vector3(bridge + 0.008f, 0f, 0.031f), new Vector3(0.028f, 0.085f, 0.02f));

            float first = boardEnd + 0.022f, last = bridge - 0.03f;
            for (int i = 0; i < preset.pickups; i++)
            {
                float x = Mathf.Lerp(first, last, (float)i / (preset.pickups - 1));
                float width = preset.pickups == 3 ? 0.019f : 0.036f; // skinny single coils or fat humbuckers
                GearParts.Shape(PrimitiveType.Cube, "Pickup", root, look.accent, new Vector3(x, 0f, 0.028f), new Vector3(width, 0.08f, 0.016f));
                for (int s = 0; s < guitar.StringCount; s++)
                {
                    float y = guitar.StringY(s, x, guitar.StringCount);
                    GearParts.Rod("Pole", root, look.metal, new Vector3(x, y, 0.034f), new Vector3(x, y, 0.0375f), 0.003f);
                }
            }

            if (preset.acoustic)
            {
                Vector3 hole = new Vector3(boardEnd + 0.055f, 0f, BodyFront);
                GearParts.Rod("Rosette", root, look.accent, hole, hole + Vector3.forward * 0.001f, 0.062f);
                GearParts.Rod("Sound hole", root, look.dark, hole, hole + Vector3.forward * 0.002f, 0.05f);
                GearParts.Shape(PrimitiveType.Cube, "Bridge plate", root, look.accent, new Vector3(bridge + 0.012f, 0f, BodyFront), new Vector3(0.036f, 0.16f, 0.01f));
            }

            for (int i = 0; i < 2 && !preset.acoustic; i++)
            {
                var foot = new Vector3(0.115f + i * 0.045f, -0.085f - i * 0.02f, BodyFront);
                if (preset.threeAndThree) foot = new Vector3(0.14f + i * 0.05f, -0.075f - i * 0.03f, BodyFront);
                GearParts.Rod("Knob", root, look.dark, foot, foot + Vector3.forward * 0.018f, 0.012f);
            }
            GearParts.Rod("Strap button", root, look.metal, new Vector3(preset.strapHorn.x, preset.strapHorn.y, -0.012f),
                new Vector3(preset.strapHorn.x, preset.strapHorn.y, 0.03f), 0.007f);
        }

        static void BuildStrings(Transform root, GuitarModel guitar, GuitarPreset preset, Materials look, float nut)
        {
            for (int s = 0; s < guitar.StringCount; s++)
            {
                float radius = (0.0007f + s * 0.00016f) * preset.stringThickness; // low strings are thicker
                Vector3 atNut = new Vector3(nut, guitar.StringY(s, nut, guitar.StringCount), 0.044f);
                var atBridge = new Vector3(guitar.bridgeX, guitar.StringY(s, guitar.bridgeX, guitar.StringCount), GuitarModel.StringHeight);
                guitar.strings[s] = GearParts.Rod("String " + (s + 1), root, look.metal, atNut, atBridge, radius);

                Vector3 post = Tuner(s, preset.strings, preset.threeAndThree, out Vector3 outward);
                post.x += nut;
                GearParts.Rod("String to tuner", root, look.metal, atNut, post + Vector3.forward * 0.012f, radius);
                GearParts.Rod("Post", root, look.metal, post, post + Vector3.forward * 0.016f, 0.005f);
                Vector3 tuner = post + outward * 0.044f - Vector3.forward * 0.01f;
                GearParts.Rod("Tuner shaft", root, look.metal, post - Vector3.forward * 0.01f, tuner, 0.003f);
                GearParts.Shape(PrimitiveType.Cube, "Tuner", root, look.accent, tuner, new Vector3(0.013f, 0.018f, 0.008f));
            }
        }

        // Where a string is wound up, measured from the nut. The low E has the closest tuner.
        static Vector3 Tuner(int s, int strings, bool threeAndThree, out Vector3 outward)
        {
            if (!threeAndThree)
            {
                outward = Vector3.up;
                float along = 0.035f + (strings - 1 - s) * 0.024f;
                return new Vector3(-along, 0.026f + along * 0.08f, 0.022f);
            }
            bool upper = s >= strings / 2;
            int place = upper ? strings - 1 - s : s;
            outward = upper ? Vector3.up : Vector3.down;
            return new Vector3(-0.045f - place * 0.032f, outward.y * (0.034f - place * 0.009f), 0.022f);
        }
    }
}
