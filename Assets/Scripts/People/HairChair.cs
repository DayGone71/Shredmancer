using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Characters
{
    // The barber's chair: puts scissors, clippers and gel under the mouse and lets them loose on whoever sits in it.
    public class HairChair : MonoBehaviour
    {
        public enum Tool { Turn, Scissors, Clippers, Gel }

        public static readonly string[] RegionNames = { "Head", "Front", "Top", "Sides", "Back", "Beard" };
        public static readonly string[] ToolNames = { "Turn", "Scissors", "Clippers", "Gel" };
        public static readonly string[] Hints =
        {
            "Drag to turn. Hold Grow until it's long enough.",
            "Drag a line across the hair. Right mouse turns.",
            "Drag over the hair to shave it. Right mouse turns.",
            "Rub it in and the hair stands up. Right mouse turns.",
        };

        public Tool tool = Tool.Scissors;
        public HairRegion region = HairRegion.Head;
        public float growPerSecond = 0.12f; // metres
        public float toolSize = 42f;        // pixels on a screen 1080 high

        const int MostUndos = 30, Rate = 44100;
        static readonly Color LineColour = new Color(0.95f, 0.90f, 0.80f, 0.9f);

        Camera view;
        RectTransform screen;
        Hairdo hair;
        HairStyle style;
        HairClippings floor;
        RectTransform line, ring;
        AudioSource sound;
        AudioClip snip, buzz;
        Vector2 from;
        bool drawing, rubbing;
        float buzzing;
        readonly List<(float[] lengths, float[] gel)> undo = new List<(float[], float[])>();

        public void Open(Camera camera, Transform canvas)
        {
            view = camera;
            screen = (RectTransform)canvas;
            line = Mark("Cutting line");
            line.gameObject.AddComponent<Image>().color = LineColour;
            line.GetComponent<Image>().raycastTarget = false;
            ring = Mark("Tool");
            var circle = ring.gameObject.AddComponent<RawImage>();
            circle.texture = Circle();
            circle.color = LineColour;
            circle.raycastTarget = false;

            floor = new GameObject("Cut hair", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<HairClippings>();
            floor.Use(PersonParts.Loaded.cloth);
            sound = gameObject.AddComponent<AudioSource>();
            snip = Snip();
            buzz = Buzz();
        }

        void OnDestroy()
        {
            if (ring != null) Destroy(ring.GetComponent<RawImage>().texture);
            Destroy(snip);
            Destroy(buzz);
            if (floor != null) Destroy(floor.gameObject);
        }

        // The hair of a new body. The recipe keeps the style, so that's the one to cut.
        public void Sit(Hairdo newHair, HairStyle recipe)
        {
            hair = newHair;
            style = recipe;
            hair.Follow(recipe);
        }

        // Somebody else sits down.
        public void Forget()
        {
            undo.Clear();
            Sweep();
        }

        public void Sweep() => floor.Sweep();

        public void Regrow()
        {
            if (hair != null) hair.Regrow();
        }

        // ---------- Buttons ----------

        public void Grow(float seconds, bool started)
        {
            if (hair == null) return;
            if (started) Remember();
            style.Grow(region, growPerSecond * seconds);
            // Asking for hair where none can grow means wanting a line for it.
            bool beard = region == HairRegion.Beard;
            if (beard && style.beardLine == HairLines.NoBeard || !beard && style.line == HairLines.None)
            {
                if (beard) style.beardLine = HairLines.FullBeard;
                else style.line = HairLines.Full;
                hair.Regrow();
            }
            else hair.Refresh();
        }

        public void BuzzAll()
        {
            if (hair == null) return;
            Remember();
            style.Buzz(region);
            hair.Refresh();
            sound.PlayOneShot(buzz, 0.5f);
        }

        public void Wash()
        {
            if (hair == null) return;
            Remember();
            style.Wash(region);
            hair.Refresh();
        }

        void Remember()
        {
            if (undo.Count == MostUndos) undo.RemoveAt(0);
            undo.Add(((float[])style.lengths.Clone(), (float[])style.gel.Clone()));
        }

        public void Undo()
        {
            if (hair == null || undo.Count == 0) return;
            (style.lengths, style.gel) = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            hair.Refresh();
        }

        // ---------- Tools ----------

        // Every frame. inHand is false on the other steps, or when you're only turning the head.
        public void Work(Mouse mouse, bool inHand, bool overPanel)
        {
            Vector2 at = mouse.position.ReadValue();
            bool round = inHand && tool != Tool.Scissors && !overPanel;
            ring.gameObject.SetActive(round);
            float radius = toolSize * Screen.height / 1080f;
            if (round) Place(ring, at, Vector2.one * (radius * 2f), 0f);
            if (!inHand || hair == null)
            {
                drawing = rubbing = false;
                line.gameObject.SetActive(false);
                return;
            }

            if (tool == Tool.Scissors) Scissors(mouse, at, overPanel);
            else Rub(mouse, at, radius, overPanel);
        }

        void Scissors(Mouse mouse, Vector2 at, bool overPanel)
        {
            rubbing = false;
            if (mouse.leftButton.wasPressedThisFrame && !overPanel)
            {
                drawing = true;
                from = at;
            }
            Vector2 across = at - from;
            line.gameObject.SetActive(drawing);
            if (!drawing) return;
            Place(line, (from + at) * 0.5f, new Vector2(across.magnitude, 3f * Screen.height / 1080f), Mathf.Atan2(across.y, across.x) * Mathf.Rad2Deg);
            if (mouse.leftButton.isPressed) return;

            drawing = false;
            line.gameObject.SetActive(false);
            if (across.magnitude < 6f) return;
            Remember();
            if (HairTools.Cut(hair, region, view, from, at, floor) == 0)
            {
                undo.RemoveAt(undo.Count - 1);
                return;
            }
            hair.Refresh();
            sound.pitch = Random.Range(0.92f, 1.1f);
            sound.PlayOneShot(snip);
        }

        void Rub(Mouse mouse, Vector2 at, float radius, bool overPanel)
        {
            drawing = false;
            line.gameObject.SetActive(false);
            if (mouse.leftButton.wasPressedThisFrame && !overPanel)
            {
                rubbing = true;
                Remember();
            }
            if (!mouse.leftButton.isPressed) rubbing = false;
            if (!rubbing) return;

            if (tool == Tool.Gel)
            {
                if (HairTools.Gel(hair, region, view, at, radius * 1.5f, Time.deltaTime * 1.4f)) hair.Refresh();
                return;
            }
            if (Time.time >= buzzing)
            {
                buzzing = Time.time + buzz.length * 0.95f;
                sound.pitch = 1f;
                sound.PlayOneShot(buzz, 0.35f);
            }
            if (HairTools.Buzz(hair, region, view, at, radius, floor) > 0) hair.Refresh();
        }

        // ---------- Drawing over the screen ----------

        RectTransform Mark(string label)
        {
            var mark = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
            mark.SetParent(screen, false);
            mark.anchorMin = mark.anchorMax = Vector2.zero;
            mark.gameObject.SetActive(false);
            return mark;
        }

        void Place(RectTransform mark, Vector2 middle, Vector2 size, float degrees)
        {
            float scale = screen.localScale.x; // the canvas is stretched to fit the screen
            mark.anchoredPosition = middle / scale;
            mark.sizeDelta = size / scale;
            mark.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        static Texture2D Circle()
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float far = new Vector2(i % size - size / 2f + 0.5f, i / size - size / 2f + 0.5f).magnitude;
                pixels[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(2.2f - Mathf.Abs(far - size / 2f + 3f)));
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Tool circle", wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        // ---------- Sounds, made from scratch ----------

        // Two blades sliding shut: a short scrape that ends in a click.
        static AudioClip Snip()
        {
            const float seconds = 0.16f, shut = 0.085f;
            var samples = new float[(int)(seconds * Rate)];
            var random = new System.Random(7);
            float slow = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate, noise = (float)random.NextDouble() * 2f - 1f;
                slow += (noise - slow) * 0.35f;
                float scrape = t < shut ? (noise - slow) * 0.35f * Mathf.Sin(Mathf.PI * t / shut) : 0f;
                float after = t - shut;
                float click = after < 0f ? 0f : Mathf.Exp(-after * 90f) * (0.5f * Mathf.Sin(2f * Mathf.PI * 3900f * after) + 0.3f * Mathf.Sin(2f * Mathf.PI * 6100f * after) + 0.2f * noise);
                samples[i] = 0.6f * (scrape + click);
            }
            return Clip("Snip", samples);
        }

        static AudioClip Buzz()
        {
            const float seconds = 0.3f;
            var samples = new float[(int)(seconds * Rate)];
            var random = new System.Random(3);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate, saw = Mathf.Repeat(t * 118f, 1f) * 2f - 1f;
                float fade = Mathf.Clamp01(t * 60f) * Mathf.Clamp01((seconds - t) * 60f);
                samples[i] = fade * (0.28f * saw + 0.10f * Mathf.Sin(2f * Mathf.PI * 236f * t) + 0.05f * ((float)random.NextDouble() * 2f - 1f));
            }
            return Clip("Clippers", samples);
        }

        static AudioClip Clip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
