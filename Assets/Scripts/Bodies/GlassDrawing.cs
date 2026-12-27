using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Bodies
{
    // What's been drawn on the mirror. It's part of player.json, so it's back at the next breath.
    [Serializable]
    public class GlassMarks
    {
        public int across, up;                       // the grid it was drawn on
        public List<int> circles = new List<int>(); // boxes, counted from the bottom left, row by row
        public List<int> lines = new List<int>();   // from one box to another: the lower one * 1000 + the higher one
    }

    // Drawing in the fog on a mirror with a finger. Under it lies a grid of boxes that never shows: everything snaps to it.
    //   Click           a circle in that box, or takes it away again
    //   Hold and drag   lines, from box to box
    //   Right button    rubs out what's under it
    public class GlassDrawing : MonoBehaviour
    {
        public const int Across = 3, Up = 4; // square boxes, with the size of the glass
        const float CircleSize = 0.42f;       // of a box
        const float CatchesAt = 0.42f;        // how close to the middle of a box a line has to come to catch on it, so it can go diagonally
        const float RubsOut = 40f;            // how close to a line

        const float Thick = 13f;

        // A drawing from when the grid had other boxes doesn't fit any more, so then the glass is clean.
        static GlassMarks Marks
        {
            get
            {
                BodyState body = PlayerBody.State;
                if (body.glass == null || body.glass.across != Across || body.glass.up != Up) body.glass = new GlassMarks { across = Across, up = Up };
                return body.glass;
            }
        }

        RectTransform glass;
        Texture2D ring, stroke;
        readonly Dictionary<int, RawImage> circles = new Dictionary<int, RawImage>(), lines = new Dictionary<int, RawImage>();
        RawImage finger;            // the line you're drawing, up to where you are now
        int from = -1;              // the last box it caught on. -1: not drawing
        bool dragged, changed, check; // check: there's something new to compare with the shape
        GlassMarks shape;
        Vector2 last;

        float Box => glass.rect.width / Across;

        public static GlassDrawing Create(RectTransform glass)
        {
            var drawing = glass.gameObject.AddComponent<GlassDrawing>();
            drawing.glass = glass;
            drawing.ring = Resources.Load<Texture2D>("Body/Ring");
            drawing.stroke = Resources.Load<Texture2D>("Body/Stroke");
            drawing.finger = drawing.Mark("Finger", drawing.stroke);
            drawing.finger.enabled = false;
            foreach (int box in Marks.circles) drawing.ShowCircle(box);
            foreach (int line in Marks.lines) drawing.ShowLine(line);
            return drawing;
        }

        void OnDestroy()
        {
            if (changed) Room.PlayerSave.Current.Save();
        }

        // MirrorScreen calls this every frame that there's fog to draw in.
        public void Draw(Mouse mouse)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(glass, mouse.position.ReadValue(), null, out Vector2 at);
            int box = BoxAt(at);
            if (mouse.rightButton.isPressed)
            {
                LetGo();
                if (box >= 0) RubOut(at, box);
                return;
            }
            if (mouse.leftButton.wasPressedThisFrame && box >= 0)
            {
                from = box;
                dragged = false;
                last = at;
            }
            if (from < 0) return;

            // In small steps, because a quick hand skips boxes between two frames.
            int steps = Mathf.CeilToInt((at - last).magnitude / (Box * 0.2f));
            for (int i = 1; i <= steps; i++)
            {
                Vector2 way = Vector2.Lerp(last, at, i / (float)steps);
                int passing = BoxAt(way);
                if (passing >= 0 && passing != from && (way - Middle(passing)).magnitude < Box * CatchesAt) LineTo(passing);
            }
            last = at;

            if (!mouse.leftButton.isPressed)
            {
                if (box >= 0 && box != from) LineTo(box);
                else if (!dragged && box == from) Circle(box);
                LetGo();
                return;
            }
            finger.enabled = dragged || box != from;
            if (finger.enabled) Lay(finger, Middle(from), at, Marks.circles.Contains(from), false);
        }

        // Whether the shape that calls somebody is on the glass, and the finger is off it.
        public bool IsTheShape
        {
            get
            {
                if (!check || from >= 0) return false;
                check = false;
                return MirrorShape.Fits(Marks, shape ??= MirrorShape.Load());
            }
        }

        public void WipeAll()
        {
            foreach (RawImage mark in circles.Values) Destroy(mark.gameObject);
            foreach (RawImage mark in lines.Values) Destroy(mark.gameObject);
            circles.Clear();
            lines.Clear();
            Marks.circles.Clear();
            Marks.lines.Clear();
            changed = true;
        }

        public void LetGo()
        {
            from = -1;
            finger.enabled = false;
        }

        // ---------- The boxes ----------

        int BoxAt(Vector2 at)
        {
            int x = Mathf.FloorToInt((at.x - glass.rect.xMin) / Box), y = Mathf.FloorToInt((at.y - glass.rect.yMin) / Box);
            return x < 0 || y < 0 || x >= Across || y >= Up ? -1 : y * Across + x;
        }

        Vector2 Middle(int box) => new Vector2(glass.rect.xMin + (box % Across + 0.5f) * Box, glass.rect.yMin + (box / Across + 0.5f) * Box);

        // ---------- Changing the drawing ----------

        void Circle(int box)
        {
            if (Marks.circles.Remove(box)) Drop(circles, box);
            else
            {
                Marks.circles.Add(box);
                ShowCircle(box);
            }
            Changed();
        }

        void LineTo(int box)
        {
            int line = Mathf.Min(from, box) * 1000 + Mathf.Max(from, box);
            from = box;
            dragged = true;
            if (Marks.lines.Contains(line)) return;
            Marks.lines.Add(line);
            ShowLine(line);
            changed = check = true;
        }

        void RubOut(Vector2 at, int box)
        {
            bool some = Marks.circles.Remove(box);
            if (some) Drop(circles, box);
            for (int i = Marks.lines.Count - 1; i >= 0; i--)
            {
                int line = Marks.lines[i];
                Vector2 a = Middle(line / 1000), way = Middle(line % 1000) - a;
                float along = Mathf.Clamp01(Vector2.Dot(at - a, way) / way.sqrMagnitude);
                if ((a + way * along - at).magnitude > RubsOut) continue;
                Marks.lines.RemoveAt(i);
                Drop(lines, line);
                some = true;
            }
            if (some) Changed();
        }

        // Lines stop at the edge of a circle, so they follow when one comes or goes.
        void Changed()
        {
            changed = check = true;
            foreach (KeyValuePair<int, RawImage> line in lines) Lay(line.Key, line.Value);
        }

        // ---------- Showing it ----------

        void ShowCircle(int box)
        {
            RawImage circle = circles[box] = Mark("Circle", ring);
            MirrorScreen.Pin(circle.rectTransform, Middle(box), Vector2.one * Box * CircleSize);
            circle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, box * 77f); // no two look the same
        }

        void ShowLine(int line) => Lay(line, lines[line] = Mark("Line", stroke));

        void Lay(int line, RawImage image)
            => Lay(image, Middle(line / 1000), Middle(line % 1000), Marks.circles.Contains(line / 1000), Marks.circles.Contains(line % 1000));

        void Lay(RawImage image, Vector2 a, Vector2 b, bool circleAtA, bool circleAtB)
        {
            Vector2 way = (b - a).normalized;
            float rim = Box * CircleSize * 0.46f;
            a += way * (circleAtA ? rim : -7f); // without a circle it runs on a little, into the next line
            b -= way * (circleAtB ? rim : -7f);
            float length = Mathf.Max(1f, Vector2.Dot(b - a, way));
            MirrorScreen.Pin(image.rectTransform, (a + b) * 0.5f, new Vector2(length, Thick));
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        }

        RawImage Mark(string name, Texture2D texture)
        {
            RawImage mark = MirrorScreen.Picture(name, glass, texture);
            mark.color = MirrorScreen.Finger;
            return mark;
        }

        static void Drop(Dictionary<int, RawImage> shown, int key)
        {
            Destroy(shown[key].gameObject);
            shown.Remove(key);
        }
    }
}
