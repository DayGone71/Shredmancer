using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Paints a head texture by stacking see-through pictures on a skin colour. The eyes are left as
    // holes, because the eyeballs are a layer of their own. It's a lot of pixels, so every processor core
    // paints some of the rows.
    public static class PersonFace
    {
        // Every picture covers this window of the 2048 x 1024 head texture (counted from the bottom left).
        const int WindowX = 512, WindowY = 56, WindowWidth = 1024, WindowHeight = 768;

        static readonly Dictionary<Texture2D, Color32[]> read = new Dictionary<Texture2D, Color32[]>();

        // small = half the size, for crowds.
        public static Texture2D Paint(PersonRecipe recipe, PersonParts parts, bool small)
        {
            int step = small ? 2 : 1, width = 2048 / step, height = 1024 / step;
            var pixels = new Color32[width * height];

            // Skin all over. The grain picture is 1024 x 512.
            Color32[] grain = Pixels(parts.skinGrain);
            var tones = new Color32[256];
            for (int i = 0; i < 256; i++) tones[i] = recipe.skin * (i / 225f);
            Parallel.For(0, height, y =>
            {
                for (int x = 0; x < width; x++)
                {
                    Color32 tone = tones[grain[y * step / 2 * 1024 + x * step / 2].r];
                    tone.a = 255;
                    pixels[y * width + x] = tone;
                }
            });

            var white = new Color32(255, 255, 255, 255);
            Lay(parts.noses[recipe.nose].picture, white);
            Color hair = recipe.hair.roots;
            Lay(parts.brows[recipe.brows].picture, Color.Lerp(hair, new Color(0.25f, 0.18f, 0.14f), 0.25f) * 1.25f);
            if (recipe.paint >= 0) Lay(parts.paints[recipe.paint].picture, white);
            Cut(parts.eyes[recipe.eyes].picture);
            Lay(parts.eyes[recipe.eyes].lines, white);

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { name = recipe.name + " face", anisoLevel = 4 };
            texture.SetPixels32(pixels);
            texture.Apply(true, true); // the graphics card has it now, so the copy in memory can go
            return texture;

            void Lay(Texture2D picture, Color32 tint)
            {
                Color32[] layer = Pixels(picture);
                Parallel.For(0, WindowHeight / step, y =>
                {
                    int from = y * step * WindowWidth, to = (y + WindowY / step) * width + WindowX / step;
                    for (int x = 0; x < WindowWidth / step; x++)
                    {
                        Color32 ink = layer[from + x * step];
                        if (ink.a == 0) continue;
                        Color32 under = pixels[to + x];
                        int a = ink.a, rest = 255 - a;
                        under.r = (byte)((ink.r * tint.r / 255 * a + under.r * rest) / 255);
                        under.g = (byte)((ink.g * tint.g / 255 * a + under.g * rest) / 255);
                        under.b = (byte)((ink.b * tint.b / 255 * a + under.b * rest) / 255);
                        if (a > under.a) under.a = ink.a;
                        pixels[to + x] = under;
                    }
                });
            }

            void Cut(Texture2D opening)
            {
                Color32[] layer = Pixels(opening);
                Parallel.For(0, WindowHeight / step, y =>
                {
                    for (int x = 0; x < WindowWidth / step; x++)
                    {
                        byte hole = layer[y * step * WindowWidth + x * step].a;
                        if (hole > 0) pixels[(y + WindowY / step) * width + WindowX / step + x].a = (byte)(255 - hole);
                    }
                });
            }
        }

        // The strands picture in someone's own colours, from the tips (bottom) to the roots (top).
        public static Texture2D PaintHair(HairStyle style, PersonParts parts)
        {
            const int size = 256, step = 2;
            Color32[] strands = Pixels(parts.hairStrands);
            var pixels = new Color32[size / step * (size / step)];
            int i = 0;
            for (int y = 0; y < size; y += step)
            {
                Color colour = Color.Lerp(style.tips, style.roots, Mathf.SmoothStep(0f, 1f, (y / (float)size - 0.15f) / 0.6f));
                for (int x = 0; x < size; x += step)
                {
                    float light = strands[y * size + x].r / 255f;
                    Color strand = colour * Mathf.Lerp(0.5f, 1.25f, light) + Color.white * (0.045f * light);
                    strand.a = 1f;
                    pixels[i++] = strand;
                }
            }
            var texture = new Texture2D(size / step, size / step, TextureFormat.RGBA32, true) { name = "Hair colours", wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        static Color32[] Pixels(Texture2D picture)
        {
            if (!read.TryGetValue(picture, out Color32[] pixels)) read[picture] = pixels = picture.GetPixels32();
            return pixels;
        }
    }
}
