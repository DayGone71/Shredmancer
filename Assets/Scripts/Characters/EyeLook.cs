using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shredmancer.Characters
{
    // The bloodlines. Each one has its own pupil, and any of them can have any colour.
    // Add new ones at the end: saved characters go by the number.
    public enum EyeFamily
    {
        Round,   // nearly everyone
        Serpent, // the line of Cain
        Goat,    // the Night's Maw
        Ember,   // the priests: a fire around the pupil
        Halo,    // the Watchers
        Lion,    // gold, with a tiny pupil
    }

    // One character's eyes. The picture is painted here, so there are no image files to make for a new colour.
    [Serializable]
    public struct EyeLook
    {
        const int Size = 192;

        public EyeFamily family;
        public Color iris, white;

        static readonly Dictionary<EyeLook, Texture2D> painted = new Dictionary<EyeLook, Texture2D>();

        public EyeLook(EyeFamily family, Color iris) : this(family, iris, new Color(0.91f, 0.88f, 0.85f)) { }

        public EyeLook(EyeFamily family, Color iris, Color white)
        {
            this.family = family;
            this.iris = iris;
            this.white = white;
        }

        // Everyone with the same eyes shares one picture. The iris fills the middle half of it.
        public Texture2D Picture()
        {
            if (painted.TryGetValue(this, out Texture2D picture) && picture != null) return picture;

            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                pixels[y * Size + x] = Paint((x + 0.5f) / Size * 4f - 2f, (y + 0.5f) / Size * 4f - 2f);

            picture = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                name = family + " eye",
                wrapMode = TextureWrapMode.Clamp, // the white of the eye goes on past the edge
                hideFlags = HideFlags.DontSave,
            };
            picture.SetPixels(pixels);
            picture.Apply(true, true);
            painted[this] = picture;
            return picture;
        }

        static readonly Dictionary<(EyeLook, Color, float), Texture2D> lidded = new Dictionary<(EyeLook, Color, float), Texture2D>();

        // The same eyes with the lids coming down. closed: 0 to 1. Smaller, because there's less to see.
        public Texture2D PictureWithLids(Color skin, float closed)
        {
            const int size = 64;
            if (lidded.TryGetValue((this, skin, closed), out Texture2D picture) && picture != null) return picture;

            Color lash = new Color(0.10f, 0.06f, 0.06f), lid = Color.Lerp(skin, Color.black, 0.10f);
            lid.a = 1f;
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % size + 0.5f) / size * 4f - 2f, y = (i / size + 0.5f) / size * 4f - 2f;
                float above = y - Mathf.Lerp(1.4f, -0.75f, closed) - 0.12f * x * x;
                Color under = closed >= 1f ? lid : Paint(x, y);
                pixels[i] = Color.Lerp(Color.Lerp(under, lid, Inside(above)), lash, Inside(0.11f - Mathf.Abs(above), 0.08f));
            }
            picture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Eyelids", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            picture.SetPixels(pixels);
            picture.Apply(true, true);
            lidded[(this, skin, closed)] = picture;
            return picture;
        }

        // The iris is a circle with a radius of 1 around (0, 0), and y points up.
        Color Paint(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            Color color = Color.Lerp(white, new Color(0.72f, 0.45f, 0.40f), 0.3f * Inside(Mathf.Abs(x) - 1.8f, 0.6f)); // pinker at the corners
            color = Color.Lerp(color, Iris(x, y, r), Inside(1f - r));
            color = Color.Lerp(color, new Color(0.03f, 0.02f, 0.03f), Inside(Pupil(x, y, r)));
            float glint = Mathf.Sqrt((x - 0.36f) * (x - 0.36f) + (y - 0.42f) * (y - 0.42f));
            return Color.Lerp(color, Color.white, Inside(0.17f - glint));
        }

        Color Iris(float x, float y, float r)
        {
            // Spokes, some of them brighter than others.
            float spoke = (Mathf.Atan2(y, x) / (2f * Mathf.PI) + 0.5f) * 36f;
            float middle = Mathf.Abs(spoke - Mathf.Floor(spoke) - 0.5f) * 2f;
            float strength = Mathf.Repeat(Mathf.Floor(spoke) % 36f * 0.618f, 1f);
            Color light = Color.Lerp(iris, Color.white, 0.38f), dark = Color.Lerp(iris, Color.black, 0.65f);
            Color color = Color.Lerp(iris, light, Inside(0.55f - middle, 0.3f) * (family == EyeFamily.Goat ? 0f : 0.35f + 0.65f * strength));

            switch (family)
            {
                case EyeFamily.Ember:
                    color = Color.Lerp(Color.Lerp(iris, Color.black, 0.45f), new Color(0.95f, 0.68f, 0.22f), Inside(0.52f + 0.18f * strength - r, 0.45f));
                    break;
                case EyeFamily.Halo:
                    color = Color.Lerp(color, new Color(0.96f, 0.95f, 0.86f), Inside(0.07f - Mathf.Abs(r - 0.56f)));
                    break;
                case EyeFamily.Lion:
                    color = Color.Lerp(color, new Color(1f, 0.90f, 0.58f), Inside(0.38f - r, 0.12f));
                    break;
            }
            return Color.Lerp(dark, color, Inside((family == EyeFamily.Goat ? 0.82f : 0.90f) - r));
        }

        // How far inside the pupil a point is. Below zero is outside.
        float Pupil(float x, float y, float r)
        {
            switch (family)
            {
                case EyeFamily.Serpent: return 0.24f * (1f - Mathf.Sqrt(x * x / (0.24f * 0.24f) + y * y / (0.72f * 0.72f)));
                case EyeFamily.Goat: return 0.25f * (1f - Mathf.Sqrt(x * x / (0.70f * 0.70f) + y * y / (0.25f * 0.25f)));
                case EyeFamily.Lion: return 0.22f - r;
                default: return 0.40f - r;
            }
        }

        // 0 outside, 1 inside, with a soft edge in between.
        static float Inside(float distance, float softness = 0.05f) => Mathf.Clamp01(distance / softness + 0.5f);
    }
}
