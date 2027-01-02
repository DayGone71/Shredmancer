using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Tab;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Shredmancer.Playing
{
    // The tab with its keys written big underneath, for the chart editor. It shows two lines, and turns to the
    // ones with the cursor or the music in them.
    // Every key has a bar that runs on to the last note that comes along with it.
    public class ChartSheet
    {
        public const float Height = 2f * LineHeight;

        const float LineHeight = 408f, LabelWidth = 36f, FirstString = 38f, StringGap = 23f;
        const float KeysHeight = 172f, KeyWidth = 40f;
        const int BeatsOnLine = 8; // a longer measure gets a line of its own
        const float LeastRoom = 26f; // for the shortest note. With very short ones, a measure takes a few lines.

        class Line
        {
            public RectTransform rect;
            public Image cursor, playing;
            public readonly List<Image> images = new List<Image>();
            public readonly List<TMP_Text> texts = new List<TMP_Text>();
            public int usedImages, usedTexts;
        }

        readonly Line[] lines = new Line[2];
        readonly float width;
        Riff riff;
        string[] automatic, yours;
        PlayLevel level;
        int beatsPerLine = BeatsOnLine;
        int page; // two lines each
        int cursor = -1;
        bool isPlaying; // then it follows the music

        public ChartSheet(Transform parent, float x, float y, float width, Action<int> clicked)
        {
            this.width = width;
            for (int i = 0; i < lines.Length; i++)
            {
                int index = i;
                Image back = Draw.NewImage("Chart Line", parent, x, y + i * LineHeight, width, LineHeight - 8f, new Color(1f, 1f, 1f, 0.035f));
                back.raycastTarget = true;
                back.gameObject.AddComponent<ClickArea>().clicked = place => ClickedAt(index, place, clicked);
                lines[i] = new Line
                {
                    rect = back.rectTransform,
                    cursor = Draw.NewImage("Cursor", back.transform, 0f, 26f, 48f, LineHeight - 40f, new Color(1f, 0.55f, 0.1f, 0.22f)),
                    playing = Draw.NewImage("Playing", back.transform, 0f, 26f, 4f, LineHeight - 40f, Draw.Orange)
                };
                lines[i].cursor.gameObject.SetActive(false);
                lines[i].playing.gameObject.SetActive(false);
            }
        }

        void ClickedAt(int line, float x, Action<int> clicked)
        {
            if (riff == null) return;
            int index = page * lines.Length + line, closest = -1;
            for (int step = FirstOn(index); step < FirstOn(index + 1); step++)
                if (closest < 0 || Mathf.Abs(PlaceOf(step) - x) < Mathf.Abs(PlaceOf(closest) - x)) closest = step;
            if (closest >= 0) clicked(closest);
        }

        public void Load(Riff newRiff)
        {
            riff = newRiff;
            long shortest = Ticks.Sixteenth;
            for (int step = 0; step < riff.StepCount; step++) shortest = Math.Min(shortest, riff.LengthOf(step));
            beatsPerLine = Mathf.Max(1, BeatsOnLine / riff.beatsPerMeasure) * riff.beatsPerMeasure;
            while (beatsPerLine > 1 && BeatWidth * Ticks.ToBeats(shortest) < LeastRoom && shortest < Ticks.Sixteenth)
                beatsPerLine = beatsPerLine > riff.beatsPerMeasure ? beatsPerLine - riff.beatsPerMeasure : NextLess(beatsPerLine);
            page = 0;
            cursor = -1;
            automatic = yours = null;
        }

        public void Show(string[] newAutomatic, string[] newYours, PlayLevel newLevel)
        {
            automatic = newAutomatic;
            yours = newYours;
            level = newLevel;
            DrawPage();
        }

        public void SetCursor(int step)
        {
            cursor = step;
            if (step >= 0 && !isPlaying) TurnTo(step);
            for (int i = 0; i < lines.Length; i++) Put(lines[i].cursor, i, step, -24f);
        }

        // -1 when nothing plays.
        public void ShowPlaying(int step)
        {
            isPlaying = step >= 0;
            if (isPlaying) TurnTo(step);
            else if (cursor >= 0) TurnTo(cursor);
            for (int i = 0; i < lines.Length; i++) Put(lines[i].playing, i, step, -2f);
        }

        // ---------- ----------

        // A measure is only ever cut into equal parts, so every line starts on a beat and every measure on a new line.
        int NextLess(int beats)
        {
            do beats--; while (beats > 1 && riff.beatsPerMeasure % beats != 0);
            return beats;
        }

        float BeatWidth => (width - LabelWidth - 50f) / (beatsPerLine < riff.beatsPerMeasure || HasShort ? beatsPerLine : Mathf.Max(BeatsOnLine, beatsPerLine));
        bool HasShort => beatsPerLine < BeatsOnLine && beatsPerLine == riff.beatsPerMeasure;

        int LineOf(int step) => (int)(riff.StartOf(step) / (beatsPerLine * Ticks.PerBeat));

        // The first step that starts on a line, or the end of the riff.
        int FirstOn(int line)
        {
            long tick = line * beatsPerLine * Ticks.PerBeat;
            if (tick >= riff.TickCount) return riff.StepCount;
            int step = riff.StepAt(tick);
            return riff.StartOf(step) < tick ? step + 1 : step;
        }

        // The middle of a step on its line.
        float PlaceOf(int step) => LabelWidth + 34f + BeatWidth * (float)Ticks.ToBeats(riff.StartOf(step) - LineOf(step) * beatsPerLine * Ticks.PerBeat);

        float PlaceAt(double beat) => LabelWidth + 34f + BeatWidth * (float)beat;

        float StepWidth => BeatWidth / 4f;

        void Put(Image image, int line, int step, float offset)
        {
            bool here = step >= 0 && step < riff.StepCount && LineOf(step) == page * lines.Length + line;
            image.gameObject.SetActive(here);
            if (here) image.rectTransform.anchoredPosition = new Vector2(PlaceOf(step) + offset, -26f);
        }

        void TurnTo(int step)
        {
            int wanted = LineOf(Mathf.Min(step, riff.StepCount - 1)) / lines.Length;
            if (wanted == page) return;
            page = wanted;
            if (yours == null) return;
            DrawPage();
            for (int i = 0; i < lines.Length; i++) Put(lines[i].cursor, i, cursor, -24f);
        }

        void DrawPage()
        {
            for (int i = 0; i < lines.Length; i++)
            {
                Line line = lines[i];
                line.usedImages = line.usedTexts = 0;
                int index = page * lines.Length + i, first = FirstOn(index);
                line.rect.gameObject.SetActive(first < riff.StepCount);
                if (first < riff.StepCount) DrawLine(line, index, first, FirstOn(index + 1));
                for (int n = line.usedImages; n < line.images.Count; n++) line.images[n].gameObject.SetActive(false);
                for (int n = line.usedTexts; n < line.texts.Count; n++) line.texts[n].gameObject.SetActive(false);
            }
        }

        void DrawLine(Line line, int index, int first, int end)
        {
            float stringsBottom = FirstString + (riff.StringCount - 1) * StringGap, keysTop = stringsBottom + 24f;
            double firstBeat = index * beatsPerLine, beats = Math.Min(beatsPerLine, Ticks.ToBeats(riff.TickCount) - firstBeat);
            float right = PlaceAt(beats) - StepWidth * 0.5f;
            for (int s = 0; s < riff.StringCount; s++)
            {
                Box(line, LabelWidth, FirstString + s * StringGap, right - LabelWidth, 1f, new Color(1f, 1f, 1f, 0.22f));
                Write(line, Riff.NoteName(riff.tuning[s], false), 18f, FirstString + s * StringGap, 16f, Draw.Faint);
            }

            for (int beat = 0; beat < beats; beat++)
            {
                float x = PlaceAt(beat);
                int fromStart = index * beatsPerLine + beat;
                bool newMeasure = fromStart % riff.beatsPerMeasure == 0;
                Box(line, x - StepWidth * 0.5f, FirstString, newMeasure ? 3f : 1f, keysTop + KeysHeight - FirstString, new Color(1f, 1f, 1f, newMeasure ? 0.4f : 0.13f));
                if (newMeasure) Write(line, (fromStart / riff.beatsPerMeasure + 1).ToString(), x, 14f, 17f, Draw.Faint);
            }

            int rows = FretKeys.RowsFor(level);
            float rowHeight = Mathf.Min(KeysHeight / rows, 64f);
            // A key from the line before can reach into this one.
            int before = first > 0 && !ChartKeys.IsKey(yours[first]) ? ChartKeys.CoveredBy(yours, first) : -1;
            if (before >= 0) DrawBar(line, before, first, first, end, keysTop, rows, rowHeight);
            for (int step = first; step < end; step++)
                if (ChartKeys.IsKey(yours[step])) DrawBar(line, step, step, first, end, keysTop, rows, rowHeight);

            for (int step = first; step < end; step++)
            {
                if (yours[step] == ChartKeys.NoNote) continue;
                float x = PlaceOf(step);
                if (ChartKeys.IsKey(yours[step])) DrawKeys(line, yours[step], x, keysTop, rows, rowHeight);
                bool changed = yours[step] != automatic[step];
                Write(line, !ChartKeys.IsKey(automatic[step]) ? "." : level == PlayLevel.Easy && ChartKeys.IsOpen(automatic[step][0], level) ? "open" : automatic[step], x, keysTop + KeysHeight + 16f, 19f, changed ? Draw.Orange : Draw.Faint);
            }

            for (int s = 0; s < riff.StringCount; s++)
                for (int step = first; step < end; step++)
                {
                    TabCell cell = riff.Get(s, step);
                    if (cell.type == CellType.Fret) Write(line, cell.fret.ToString(), PlaceOf(step), FirstString + s * StringGap, 23f, Draw.Bone);
                }
        }

        // From the key to the last note that comes along, as far as it's on this line.
        void DrawBar(Line line, int key, int from, int first, int end, float top, int rows, float rowHeight)
        {
            int last = -1, until = Mathf.Min(ChartKeys.EndOf(yours, key), end);
            for (int step = Mathf.Max(from, key + 1); step < until; step++)
                if (yours[step] == ChartKeys.Covered) last = step;
            if (last < 0) return;
            float left = key < first ? LabelWidth : PlaceOf(key), right = PlaceOf(last) + 9f;
            foreach (char name in yours[key])
            {
                ChartKeys.Find(name, level, out int row, out int column);
                float middle = MiddleOf(row, top, rows, rowHeight);
                Color color = ChartKeys.IsOpen(name, level) ? NoteLooks.Open : NoteFeed.KeyColor(column);
                color.a = 0.45f;
                Box(line, left, middle - 7f, right - left, 14f, color);
                color.a = 1f;
                for (int step = Mathf.Max(from, key + 1); step <= last; step++)
                    if (yours[step] == ChartKeys.Covered) Box(line, PlaceOf(step) - 5f, middle - 5f, 10f, 10f, color);
            }
        }

        void DrawKeys(Line line, string keys, float x, float top, int rows, float rowHeight)
        {
            float size = Mathf.Min(rowHeight - 4f, 52f);
            foreach (char name in keys)
            {
                ChartKeys.Find(name, level, out int row, out int column);
                float middle = MiddleOf(row, top, rows, rowHeight);
                bool open = ChartKeys.IsOpen(name, level);
                Box(line, x - KeyWidth * 0.5f, middle - size * 0.5f, KeyWidth, size, open ? NoteLooks.Open : NoteFeed.KeyColor(column));
                if (open)
                {
                    const float Edge = NoteFeed.OpenEdge;
                    Box(line, x - KeyWidth * 0.5f + Edge, middle - size * 0.5f + Edge, KeyWidth - 2f * Edge, size - 2f * Edge, NoteFeed.Empty);
                    continue;
                }
                Write(line, name.ToString(), x, middle, Mathf.Min(34f, size * 0.8f), Draw.Ink);
            }
        }

        // The bottom row of the keyboard is at the bottom.
        static float MiddleOf(int row, float top, int rows, float rowHeight) =>
            top + (KeysHeight - rows * rowHeight) * 0.5f + (rows - 1 - row + 0.5f) * rowHeight;

        // The cursor is behind the boxes, the texts are in front.
        Image Box(Line line, float x, float y, float boxWidth, float height, Color color)
        {
            if (line.usedImages == line.images.Count)
            {
                line.images.Add(Draw.NewImage("Box", line.rect, 0f, 0f, 1f, 1f, color));
                line.images[line.usedImages].rectTransform.SetSiblingIndex(line.usedImages + 1); // in front of the cursor
            }
            Image image = line.images[line.usedImages++];
            image.gameObject.SetActive(true);
            image.rectTransform.anchoredPosition = new Vector2(x, -y);
            image.rectTransform.sizeDelta = new Vector2(boxWidth, height);
            image.color = color;
            return image;
        }

        // x and y are the middle of the text.
        void Write(Line line, string text, float x, float y, float size, Color color)
        {
            const float Room = 64f, RoomHeight = 44f;
            if (line.usedTexts == line.texts.Count) line.texts.Add(Draw.NewText("Text", line.rect, 0f, 0f, Room, RoomHeight, 18f, TextAlignmentOptions.Center));
            TMP_Text label = line.texts[line.usedTexts++];
            label.gameObject.SetActive(true);
            label.rectTransform.anchoredPosition = new Vector2(x - Room * 0.5f, -(y - RoomHeight * 0.5f));
            label.fontSize = size;
            label.color = color;
            label.text = text;
        }
    }

    // Tells where it was clicked, counted from its left edge.
    public class ClickArea : MonoBehaviour, IPointerClickHandler
    {
        public Action<float> clicked;

        public void OnPointerClick(PointerEventData click)
        {
            if (GameMenu.IsOpen) return;
            var rect = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, click.position, click.pressEventCamera, out Vector2 place)) clicked(place.x);
        }
    }
}
