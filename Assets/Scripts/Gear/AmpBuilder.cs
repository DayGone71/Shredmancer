using System;
using Shredmancer.Tab;
using UnityEngine;

namespace Shredmancer.Gear
{
    // Builds the player's first amp: a small, cheap practice combo with everything on 10.
    public static class AmpBuilder
    {
        public class Materials
        {
            public Material cabinet, grille, panel, metal, dark, pointer, glow;
        }

        const float Width = 0.46f, Height = 0.42f, Depth = 0.25f;
        const float PanelHeight = 0.075f;

        public static AmpModel BuildStarter(Materials look, Func<Mesh, Mesh> keepMesh)
        {
            Transform root = new GameObject("Starter Amp").transform;
            var amp = root.gameObject.AddComponent<AmpModel>();

            const float feet = 0.02f;
            float front = Depth * 0.5f;
            GearParts.Shape(PrimitiveType.Cube, "Cabinet", root, look.cabinet, new Vector3(0f, feet + Height * 0.5f, 0f), new Vector3(Width, Height, Depth));

            // The frame around the front, then the grille cloth and the control panel inside it.
            const float rim = 0.02f;
            float inside = Width - rim * 2f;
            float panelY = feet + Height - rim - PanelHeight * 0.5f;
            float grilleHeight = Height - rim * 3f - PanelHeight;
            foreach (float y in new[] { feet + rim * 0.5f, feet + rim * 1.5f + grilleHeight, feet + Height - rim * 0.5f })
                GearParts.Shape(PrimitiveType.Cube, "Frame", root, look.cabinet, new Vector3(0f, y, front), new Vector3(Width, rim, 0.03f));
            for (int side = -1; side <= 1; side += 2)
                GearParts.Shape(PrimitiveType.Cube, "Frame", root, look.cabinet, new Vector3(side * (Width - rim) * 0.5f, feet + Height * 0.5f, front), new Vector3(rim, Height, 0.03f));

            GearParts.FromMesh(keepMesh(Plate("Starter Amp Grille", inside, grilleHeight)), root, look.grille, new Vector3(0f, feet + rim + grilleHeight * 0.5f, front));
            GearParts.FromMesh(keepMesh(Plate("Starter Amp Panel", inside, PanelHeight)), root, look.panel, new Vector3(0f, panelY, front));

            // The panel picture has its dials in the same places: five in a row, left to right from the front.
            amp.knobs = new Transform[5];
            for (int i = 0; i < amp.knobs.Length; i++)
            {
                Transform knob = amp.knobs[i] = new GameObject("Knob " + (i + 1)).transform;
                knob.SetParent(root, false);
                knob.localPosition = new Vector3(inside * (0.5f - KnobPlace(i)), panelY + PanelHeight * 0.08f, front + 0.004f);
                GearParts.Rod("Cap", knob, look.dark, Vector3.zero, Vector3.forward * 0.02f, 0.015f);
                GearParts.Shape(PrimitiveType.Cube, "Pointer", knob, look.pointer, new Vector3(0f, 0.008f, 0.0205f), new Vector3(0.004f, 0.013f, 0.002f));
            }

            var lamp = new Vector3(inside * (0.5f - 0.93f), panelY + PanelHeight * 0.08f, front + 0.005f);
            GearParts.Shape(PrimitiveType.Sphere, "Power light", root, look.dark, lamp, Vector3.one * 0.018f);
            amp.powerGlow = GearParts.Shape(PrimitiveType.Sphere, "Power light glow", root, look.glow, lamp, Vector3.one * 0.02f).gameObject;

            BuildExtras(root, look, feet);
            amp.SetKnobs(new AmpSettings());
            return amp;
        }

        static float KnobPlace(int i) => 0.12f + i * 0.17f;

        static Mesh Plate(string name, float width, float height) => GearMeshes.Plank(name, new[]
        {
            new Vector2(-width * 0.5f, -height * 0.5f), new Vector2(width * 0.5f, -height * 0.5f),
            new Vector2(width * 0.5f, height * 0.5f), new Vector2(-width * 0.5f, height * 0.5f),
        }, 0f, 0.004f);

        static void BuildExtras(Transform root, Materials look, float feet)
        {
            float top = feet + Height;
            GearParts.Shape(PrimitiveType.Cube, "Handle", root, look.dark, new Vector3(0f, top + 0.024f, 0f), new Vector3(0.2f, 0.012f, 0.03f));
            for (int x = -1; x <= 1; x += 2)
            {
                GearParts.Shape(PrimitiveType.Cube, "Handle end", root, look.metal, new Vector3(x * 0.1f, top + 0.012f, 0f), new Vector3(0.025f, 0.026f, 0.034f));
                for (int z = -1; z <= 1; z += 2)
                {
                    GearParts.Rod("Foot", root, look.dark, new Vector3(x * 0.18f, 0f, z * 0.085f), new Vector3(x * 0.18f, feet, z * 0.085f), 0.018f);
                    for (int y = 0; y <= 1; y++)
                        GearParts.Shape(PrimitiveType.Sphere, "Corner", root, look.metal,
                            new Vector3(x * (Width * 0.5f - 0.012f), feet + 0.012f + y * (Height - 0.024f), z * (Depth * 0.5f - 0.010f) + (z > 0 ? 0.013f : 0f)), Vector3.one * 0.045f);
                }
            }
        }
    }
}
