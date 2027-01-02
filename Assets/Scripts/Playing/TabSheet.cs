using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Tab;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Playing
{
    // The tab, to read before you play and while you do. There are two lines of it. While you play one line, the
    // other already shows what comes after it, so you can always read ahead.
    // Under the strings are the keys, one row of letters for each row of the keyboard.
    public class TabSheet
    {
        const string Setting = "Tablature";
        static bool? wanted;

        // Whether tablature is on screen while you play. Off, until you turn it on in the menu (F1). Remembered.
        public static bool Wanted
        {
            get => wanted ?? (wanted = PlayerPrefs.GetInt(Setting, 0) == 1).Value;
            set
            {
                wanted = value;
                PlayerPrefs.SetInt(Setting, value ? 1 : 0);
            }
        }

        public const float Height = 2f * LineHeight;

        const float LineHeight = 166f, StringGap = 16f, FirstString = 30f, LabelWidth = 36f;
        const int MostSteps = 64; // on one line

        class Page
        {
            public int first, count, steps; // measures of the sheet
        }

        class Line
        {
            public RectTransform rect;
            public Image cursor;
            public readonly List<Image> strings = new List<Image>(), bars = new List<Image>();
            public readonly List<TMP_Text> texts = new List<TMP_Text>();
            public int usedTexts, usedBars;
            public int page = -1;
        }

        readonly Line[] lines = new Line[2];
        readonly TMP_Text pageText;
        readonly float width;
        readonly List<Page> pages = new List<Page>();
        PlayPiece piece;
        int browsing; // the page on top while you're not playing

        public TabSheet(Transform parent, float x, float y, float width)
        {
            this.width = width;
            RectTransform root = Draw.NewRect("Tab", parent, x, y, width, Height);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = new Line { rect = Draw.NewImage("Tab Line", root, 0f, i * LineHeight, width, LineHeight - 6f, new Color(1f, 1f, 1f, 0.03f)).rectTransform };
                line.cursor = Draw.NewImage("Cursor", line.rect, 0f, 20f, 3f, LineHeight - 32f, Draw.Orange);
                lines[i] = line;
            }
            pageText = Draw.NewText("Page", root, width - 500f, 2f, 490f, 20f, 16f, TextAlignmentOptions.Right);
            pageText.color = Draw.Faint;
        }

        public void Load(PlayPiece newPiece)
        {
            piece = newPiece;
            pages.Clear();
            Page page = null;
            for (int m = 0; m < piece.sheetMeasures; m++)
            {
                int steps = RoomFor(piece.measures[m]);
                if (page == null || page.steps + steps > MostSteps) pages.Add(page = new Page { first = m });
                page.count++;
                page.steps += steps;
            }
            foreach (Line line in lines) line.page = -1;
            browsing = 0;
            Browse(0);
        }

        // The colours mean something else now. The next Follow draws them again.
        public void Recolour()
        {
            foreach (Line line in lines) line.page = -1;
        }

        // Turns the page while you're not playing.
        public void Browse(int by)
        {
            if (piece == null) return;
            browsing = Mathf.Clamp(browsing + by, 0, Mathf.Max(0, pages.Count - 2));
            for (int i = 0; i < lines.Length; i++)
            {
                Fill(lines[i], browsing + i);
                lines[i].cursor.gameObject.SetActive(false);
            }
            pageText.text = pages.Count <= 2 ? "" : $"Page Up and Page Down: read on   ({browsing + 1} to {browsing + 2} of {pages.Count})";
        }

        // While you play.
        public void Follow(double now)
        {
            pageText.text = "";
            PieceMeasure measure = piece.MeasureAt(now);
            int current = pages.FindIndex(page => measure.sheet < page.first + page.count);
            int next = current + 1;
            if (next == pages.Count) next = pages.Count > 1 && piece.measures.Count > piece.sheetMeasures ? 0 : -1; // the riff goes round
            // A page stays on its own line, and only the other line changes.
            int slot = lines[0].page == current ? 0 : lines[1].page == current ? 1 : current % 2;
            Fill(lines[slot], current);
            Fill(lines[1 - slot], next);
            lines[1 - slot].cursor.gameObject.SetActive(false);

            Page shown = pages[current];
            double step = (now - measure.seconds) / measure.Length * RoomFor(measure);
            for (int m = shown.first; m < measure.sheet; m++) step += RoomFor(piece.measures[m]);
            lines[slot].cursor.gameObject.SetActive(true);
            lines[slot].cursor.rectTransform.anchoredPosition = new Vector2(PlaceOf(shown, step), -20f);
        }

        // How much of a line a measure needs, in 16ths. With shorter notes in it, it's wider.
        static int RoomFor(PieceMeasure measure)
        {
            int usual = measure.beats * 4;
            if (measure.riff == null) return usual;
            long shortest = Ticks.Sixteenth;
            int first = measure.riff.FirstStepOf(measure.bar);
            for (int i = 0; i < measure.steps; i++) shortest = Math.Min(shortest, measure.riff.LengthOf(first + i));
            return (int)Math.Min(usual * 3, Math.Ceiling(usual * (Ticks.Sixteenth / (double)shortest)));
        }

        float PlaceOf(Page page, double step) => LabelWidth + 16f + (float)(step / Math.Max(page.steps, 32)) * (width - LabelWidth - 22f);

        void Fill(Line line, int index)
        {
            if (line.page == index && index >= 0) return;
            line.page = index;
            line.usedTexts = line.usedBars = 0;
            bool exists = index >= 0 && index < pages.Count;
            line.rect.gameObject.SetActive(exists);
            if (exists) DrawPage(line, pages[index]);
            for (int i = line.usedTexts; i < line.texts.Count; i++) line.texts[i].gameObject.SetActive(false);
            for (int i = line.usedBars; i < line.bars.Count; i++) line.bars[i].gameObject.SetActive(false);
        }

        void DrawPage(Line line, Page page)
        {
            int count = piece.tuning.Length;
            float end = PlaceOf(page, page.steps) - 8f;
            for (int s = 0; s < count; s++)
            {
                if (s == line.strings.Count) line.strings.Add(Draw.NewImage("String", line.rect, LabelWidth, 0f, 10f, 1f, new Color(1f, 1f, 1f, 0.22f)));
                line.strings[s].rectTransform.anchoredPosition = new Vector2(LabelWidth, -StringY(s));
                line.strings[s].rectTransform.sizeDelta = new Vector2(end - LabelWidth, 1f);
                Write(line, Riff.NoteName(piece.tuning[s], false), 18f, StringY(s), 15f, Draw.Faint);
            }
            for (int s = 0; s < line.strings.Count; s++) line.strings[s].gameObject.SetActive(s < count);

            int step = 0;
            for (int m = page.first; m < page.first + page.count; m++)
            {
                PieceMeasure measure = piece.measures[m];
                float left = PlaceOf(page, step) - 13f;
                Bar(line, left, count);
                TMP_Text number = Write(line, measure.heading == null ? (m + 1).ToString() : $"{m + 1}   <color=#FF8C1A>{measure.heading}</color>", left + 204f, 11f, 15f, Draw.Faint, 400f);
                number.alignment = TextAlignmentOptions.Left;
                if (measure.riff != null) WriteNotes(line, page, measure, step);
                step += RoomFor(measure);
            }
            Bar(line, end, count);
            WriteKeys(line, page, StringY(count - 1) + 20f);
        }

        void WriteNotes(Line line, Page page, PieceMeasure measure, int pageStep)
        {
            Riff riff = measure.riff;
            double unit = RoomFor(measure) / (double)measure.beats;
            for (int s = 0; s < riff.StringCount; s++)
                for (int i = 0; i < measure.steps; i++)
                {
                    TabCell cell = riff.Get(s, riff.FirstStepOf(measure.bar) + i);
                    if (cell.type == CellType.Fret) Write(line, cell.fret.ToString(), PlaceOf(page, pageStep + PlayPiece.BeatIn(measure, i) * unit), StringY(s), 18f, Draw.Bone);
                }
        }

        void WriteKeys(Line line, Page page, float top)
        {
            int rows = 1;
            PieceMeasure final = piece.measures[page.first + page.count - 1];
            int from = piece.measures[page.first].firstStep, until = final.firstStep + final.steps;
            foreach (Strum strum in piece.strums)
                if (strum.step >= from && strum.step < until) rows = Mathf.Max(rows, strum.presses.Length);
            float gap = rows <= 2 ? 19f : 38f / rows;
            foreach (Strum strum in piece.strums)
            {
                if (strum.step < from) continue;
                if (strum.step >= until) break;
                PieceMeasure measure = piece.MeasureOf(strum.step);
                double place = PlayPiece.BeatIn(measure, strum.step - measure.firstStep) / measure.beats * RoomFor(measure);
                for (int m = page.first; piece.measures[m] != measure; m++) place += RoomFor(piece.measures[m]);
                for (int i = 0; i < strum.presses.Length; i++) // the lowest row at the bottom
                {
                    Press press = strum.presses[i];
                    Write(line, press.open ? "o" : FretKeys.Names[press.row][press.column].ToString(), PlaceOf(page, place), top + (rows - 1 - i) * gap, rows <= 2 ? 18f : 38f / rows, Color.Lerp(NoteLooks.ColorOf(press, strum), Color.white, 0.2f));
                }
            }
        }

        static float StringY(int s) => FirstString + s * StringGap;

        void Bar(Line line, float x, int strings)
        {
            if (line.usedBars == line.bars.Count) line.bars.Add(Draw.NewImage("Bar", line.rect, 0f, FirstString, 2f, 10f, new Color(1f, 1f, 1f, 0.35f)));
            Image bar = line.bars[line.usedBars++];
            bar.gameObject.SetActive(true);
            bar.rectTransform.anchoredPosition = new Vector2(x, -FirstString);
            bar.rectTransform.sizeDelta = new Vector2(2f, (strings - 1) * StringGap);
        }

        // x and y are the middle of the text.
        TMP_Text Write(Line line, string text, float x, float y, float size, Color color, float room = 40f)
        {
            if (line.usedTexts == line.texts.Count) line.texts.Add(Draw.NewText("Text", line.rect, 0f, 0f, 40f, 24f, 18f, TextAlignmentOptions.Center));
            TMP_Text label = line.texts[line.usedTexts++];
            label.gameObject.SetActive(true);
            label.rectTransform.anchoredPosition = new Vector2(x - room * 0.5f, -(y - 12f));
            label.rectTransform.sizeDelta = new Vector2(room, 24f);
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = size;
            label.color = color;
            label.text = text;
            return label;
        }
    }
}
