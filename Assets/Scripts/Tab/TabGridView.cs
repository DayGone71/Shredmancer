using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Tab
{
    // Draws a Riff as a tab grid. Display only: it never edits the riff.
    // Put this on an empty RectTransform (anchors middle-center) under a Canvas.
    [RequireComponent(typeof(RectTransform))]
    public class TabGridView : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] float cellWidth = 40f;
        [SerializeField] float cellHeight = 36f;
        [SerializeField] float labelWidth = 44f;
        [SerializeField] float measureGap = 14f;
        [SerializeField] float fontSize = 22f;
        [SerializeField] float restHeight = 46f;
        [Tooltip("Longer riffs continue on a new row, like sheet music.")]
        [SerializeField, Min(1)] int measuresPerRow = 2;
        [SerializeField] float rowGap = 30f;
        [Tooltip("Bigger grids are shrunk to this size.")]
        [SerializeField] Vector2 largestSize = new Vector2(1360f, 462f);
        [Tooltip("How far the grid can reach below its middle before it moves up, to stay clear of the text there.")]
        [SerializeField] float roomBelow = 156f;

        [Header("Colors")]
        [SerializeField] Color stringLineColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] Color barLineColor = new Color(1f, 1f, 1f, 0.8f);
        [SerializeField] Color beatTintA = new Color(1f, 1f, 1f, 0.02f);
        [SerializeField] Color beatTintB = new Color(1f, 1f, 1f, 0.07f);
        [SerializeField] Color cursorColor = new Color(1f, 0.55f, 0.1f, 0.65f);
        [SerializeField] Color fretTextColor = Color.white;
        [SerializeField] Color linkTextColor = new Color(0.65f, 0.65f, 0.65f);
        [SerializeField] Color brokenLinkTextColor = new Color(1f, 0.3f, 0.3f);
        [SerializeField] Color restColor = new Color(0.8f, 0.8f, 0.8f, 0.75f);
        [SerializeField] Color playheadColor = new Color(0.8f, 0.1f, 0.1f, 0.4f);
        [SerializeField] Color labelColor = new Color(1f, 1f, 1f, 0.7f);

        const int MostOnOnePage = 4;      // measures. Longer riffs show two rows at a time.
        const int RowsOnPage = 2;
        const float SlightlyTooWide = 1.15f; // two measures still share a row when that shrinks them only this much
        const float RhythmHeight = 36f;   // the stems and beams under a row
        const float MarksAbove = 18f;     // measure numbers and palm mutes
        static readonly Color WrongColor = new Color(1f, 0.25f, 0.2f); // a measure that doesn't add up
        const float StemHeight = 20f, BeamHeight = 3f, BeamGap = 5f;

        class Row
        {
            public int first, count; // measures
            public float width;
        }

        // What's drawn is used again for the next page, because making it takes longer than changing it.
        class Cell
        {
            public Image back;
            public TMP_Text text;
            public TabCellView view;
        }

        readonly List<Row> rows = new List<Row>();
        readonly List<Cell> cells = new List<Cell>();
        readonly List<SixteenthRestGraphic> rests = new List<SixteenthRestGraphic>();
        readonly List<Image> lines = new List<Image>(), marks = new List<Image>();
        readonly List<TMP_Text> labels = new List<TMP_Text>();
        int usedCells, usedRests, usedLines, usedMarks, usedLabels;
        RectTransform lineLayer, cellLayer, markLayer;
        Image playhead;

        Riff riff;
        Action<int, int> clicked;
        float[] lefts, widths;     // of every step
        int[] rowOf;               // of every measure
        int page, playing = -1, cursorString, cursorStep;
        int rowsOnPage;
        float rowPitch;            // distance from one row's top to the next
        Vector2 startPosition;     // where the grid was placed in the scene
        bool startPositionKnown;

        public int PageCount => (rows.Count + rowsOnPage - 1) / rowsOnPage;

        // The measures you can see now.
        public int FirstShown => rows[page * rowsOnPage].first;
        public int LastShown
        {
            get
            {
                Row last = rows[Mathf.Min(rows.Count, (page + 1) * rowsOnPage) - 1];
                return last.first + last.count - 1;
            }
        }

        // Call this for every riff with other steps than the one before.
        public void Build(Riff newRiff, Action<int, int> onCellClicked)
        {
            riff = newRiff;
            clicked = onCellClicked;
            if (lineLayer == null) MakeLayers();
            rowPitch = riff.StringCount * cellHeight + RhythmHeight + rowGap;
            page = 0;
            playing = -1;
            playhead.enabled = false;
            cursorStep = Mathf.Min(cursorStep, riff.StepCount - 1);

            MeasureSteps();
            ChooseRows();

            var gridRect = (RectTransform)transform;
            if (!startPositionKnown) startPosition = gridRect.anchoredPosition;
            startPositionKnown = true;
            Vector2 size = SizeOf(rows, rowsOnPage);
            float scale = ScaleFor(size);
            gridRect.anchoredPosition = startPosition + new Vector2(0f, Mathf.Max(0f, size.y * scale * 0.5f - roomBelow));
            gridRect.sizeDelta = size;
            gridRect.localScale = new Vector3(scale, scale, 1f);
        }

        // Highlights the step being played, and turns the page for it. Pass -1 to hide it.
        public void ShowPlayhead(int step)
        {
            playing = step < riff.StepCount ? step : -1;
            playhead.enabled = playing >= 0;
            TurnTo(playing >= 0 ? playing : cursorStep);
            if (playing < 0) return;
            playhead.rectTransform.anchoredPosition = new Vector2(lefts[playing], TopOf(playing));
            playhead.rectTransform.sizeDelta = new Vector2(widths[playing], riff.StringCount * cellHeight);
        }

        // After every edit that left the steps alone, and when the cursor moves.
        public void Refresh(Riff sameRiff, int newCursorString, int newCursorStep)
        {
            riff = sameRiff;
            cursorString = newCursorString;
            cursorStep = newCursorStep;
            page = PageOf(playing >= 0 ? playing : cursorStep);
            DrawPage();
        }

        void TurnTo(int step)
        {
            if (PageOf(step) == page) return;
            page = PageOf(step);
            DrawPage();
        }

        // The step right above or below this one in the next row, or -1 if there's no row.
        public int StepInRow(int step, int rowChange)
        {
            int row = rowOf[riff.MeasureOf(step)] + rowChange;
            if (row < 0 || row >= rows.Count) return -1;
            int first = riff.FirstStepOf(rows[row].first), end = riff.FirstStepOf(rows[row].first + rows[row].count), closest = first;
            for (int i = first; i < end; i++)
                if (Mathf.Abs(lefts[i] - lefts[step]) < Mathf.Abs(lefts[closest] - lefts[step])) closest = i;
            return closest;
        }

        // ---------- Layout ----------

        // Long notes get more room, but not as much as they last, like in sheet music. A 16th is one cell.
        float WidthOf(int step)
        {
            float sixteenths = riff.LengthOf(step) / (float)Ticks.Sixteenth;
            return sixteenths >= 1f ? cellWidth * Mathf.Pow(sixteenths, 0.7f) : cellWidth * Mathf.Max(0.65f, Mathf.Sqrt(sixteenths));
        }

        void MeasureSteps()
        {
            lefts = new float[riff.StepCount];
            widths = new float[riff.StepCount];
            for (int step = 0; step < riff.StepCount; step++) widths[step] = WidthOf(step);
        }

        void ChooseRows()
        {
            int most = Mathf.Min(measuresPerRow, riff.measures);
            if (riff.measures <= MostOnOnePage)
            {
                // Long measures and tall drum parts don't always fit the usual way, so use whatever can be drawn biggest.
                List<Row> best = null;
                for (int perRow = most; perRow >= 1; perRow--)
                {
                    List<Row> tried = RowsOf(perRow, float.MaxValue);
                    if (best == null || ScaleFor(SizeOf(tried, tried.Count)) > ScaleFor(SizeOf(best, best.Count))) best = tried;
                }
                Use(best, best.Count);
            }
            else Use(RowsOf(most, largestSize.x * SlightlyTooWide), RowsOnPage);
        }

        void Use(List<Row> chosen, int onPage)
        {
            rows.Clear();
            rows.AddRange(chosen);
            rowsOnPage = onPage;
            rowOf = new int[riff.measures];
            for (int r = 0; r < rows.Count; r++)
            {
                float x = labelWidth;
                for (int m = rows[r].first; m < rows[r].first + rows[r].count; m++)
                {
                    rowOf[m] = r;
                    for (int step = riff.FirstStepOf(m); step < riff.FirstStepOf(m + 1); step++)
                    {
                        lefts[step] = x;
                        x += widths[step];
                    }
                    x += measureGap;
                }
            }
        }

        List<Row> RowsOf(int perRow, float widest)
        {
            var made = new List<Row>();
            for (int m = 0; m < riff.measures; m++)
            {
                float width = measureGap;
                for (int step = riff.FirstStepOf(m); step < riff.FirstStepOf(m + 1); step++) width += widths[step];
                Row last = made.Count == 0 ? null : made[made.Count - 1];
                if (last == null || last.count == perRow || last.width + width > widest) made.Add(last = new Row { first = m, width = labelWidth - measureGap * 0.5f });
                last.count++;
                last.width += width;
            }
            return made;
        }

        Vector2 SizeOf(List<Row> some, int onPage)
        {
            float width = 0f;
            foreach (Row row in some) width = Mathf.Max(width, row.width);
            return new Vector2(width, Mathf.Min(onPage, some.Count) * rowPitch - rowGap);
        }

        float ScaleFor(Vector2 size) => Mathf.Min(1f, largestSize.x / size.x, largestSize.y / (size.y + MarksAbove));

        int PageOf(int step) => rowOf[riff.MeasureOf(step)] / rowsOnPage;

        // Top of the row a step is in.
        float TopOf(int step) => -(rowOf[riff.MeasureOf(step)] % rowsOnPage) * rowPitch;

        // ---------- Drawing ----------

        void DrawPage()
        {
            usedCells = usedRests = usedLines = usedMarks = usedLabels = 0;
            for (int r = page * rowsOnPage; r < Mathf.Min(rows.Count, (page + 1) * rowsOnPage); r++)
            {
                DrawLines(rows[r], -(r % rowsOnPage) * rowPitch);
                int first = riff.FirstStepOf(rows[r].first), end = riff.FirstStepOf(rows[r].first + rows[r].count);
                for (int step = first; step < end; step++) DrawStep(step);
                DrawRhythm(first, end);
                for (int m = rows[r].first; m < rows[r].first + rows[r].count; m++)
                    if (riff.TooLong(m) != 0) DrawWrong(m);
            }
            for (int i = usedCells; i < cells.Count; i++) cells[i].back.gameObject.SetActive(false);
            Hide(rests, usedRests);
            Hide(lines, usedLines);
            Hide(marks, usedMarks);
            Hide(labels, usedLabels);
        }

        static void Hide<T>(List<T> things, int from) where T : Component
        {
            for (int i = from; i < things.Count; i++) things[i].gameObject.SetActive(false);
        }

        // A red frame, and what's wrong under it.
        void DrawWrong(int measure)
        {
            const float Edge = 3f, LabelWidth = 300f;
            int first = riff.FirstStepOf(measure), last = riff.FirstStepOf(measure + 1) - 1;
            float left = lefts[first] - measureGap * 0.5f + 1f, width = lefts[last] + widths[last] + measureGap * 0.5f - 1f - left;
            float top = TopOf(first) + 1f, height = riff.StringCount * cellHeight + 2f;
            Color tint = WrongColor;
            tint.a = 0.13f;
            Mark(left, top, width, height, tint);
            Mark(left, top, width, Edge, WrongColor);
            Mark(left, top - height + Edge, width, Edge, WrongColor);
            Mark(left, top, Edge, height, WrongColor);
            Mark(left + width - Edge, top, Edge, height, WrongColor);
            float middle = Mathf.Max(left + width * 0.5f, LabelWidth * 0.5f);
            Label(NoteLength.DescribeTooLong(riff.TooLong(measure)), middle - LabelWidth * 0.5f, top - height - RhythmHeight + 4f, LabelWidth, 24f, 16f, WrongColor);
        }

        void DrawStep(int step)
        {
            float top = TopOf(step);
            bool evenBeat = ((int)riff.BeatInMeasure(step) + riff.MeasureOf(step) * riff.beatsPerMeasure) % 2 == 0;
            for (int s = 0; s < riff.StringCount; s++)
            {
                Cell cell = NextCell();
                Place(cell.back.rectTransform, lefts[step], top - s * cellHeight, widths[step], cellHeight);
                Place(cell.text.rectTransform, 0f, 0f, widths[step], cellHeight);
                cell.view.stringIndex = s;
                cell.view.step = step;
                cell.view.clicked = clicked;
                cell.back.color = s == cursorString && step == cursorStep ? cursorColor : evenBeat ? beatTintA : beatTintB;

                TabCell content = riff.Get(s, step);
                cell.text.text = content.type == CellType.Rest ? "" : content.type == CellType.Link ? "L" : riff.instrument == Instruments.Drums ? "x" : content.fret.ToString();
                cell.text.color = content.type == CellType.Fret ? fretTextColor : riff.IsLinkValid(s, step) ? linkTextColor : brokenLinkTextColor;
                cell.text.fontSize = Mathf.Min(fontSize, widths[step] * 0.72f);
            }

            if (!riff.IsRestColumn(step)) return;
            if (usedRests == rests.Count)
            {
                rests.Add(NewRect("Rest", markLayer).gameObject.AddComponent<SixteenthRestGraphic>());
                rests[usedRests].color = restColor;
                rests[usedRests].raycastTarget = false;
            }
            SixteenthRestGraphic rest = rests[usedRests++];
            rest.gameObject.SetActive(true);
            NoteLength.TryFrom(riff.LengthOf(step), out NoteLength length);
            rest.Show(length.value);
            Place(rest.rectTransform, lefts[step], top - (riff.StringCount * cellHeight - restHeight) * 0.5f, widths[step], restHeight);
            if (length.dots > 0) Mark(lefts[step] + widths[step] * 0.5f + 12f, top - riff.StringCount * cellHeight * 0.5f - 4f, 4f, 4f, restColor);
        }

        // Stems and beams below the tab, like Guitar Pro has them, and the palm mutes above it.
        void DrawRhythm(int first, int end)
        {
            float top = TopOf(first), stemTop = top - riff.StringCount * cellHeight - 2f, stemEnd = stemTop - StemHeight;
            bool wasMuted = false;
            int before = 0; // beams that reach this step from the one before it
            for (int step = first; step < end; step++)
            {
                bool muted = IsPalmMuted(step);
                if (muted) Label(wasMuted ? "-" : "PM", lefts[step] - 10f, top + 17f, widths[step] + 20f, 18f, 13f, labelColor);
                wasMuted = muted;
                RhythmEdit.FindGroup(riff, step, out int groupFirst, out int groupEnd);
                NoteLength.TryFrom(riff.LengthOf(step), out NoteLength length);
                if (groupEnd - groupFirst > 1 && step == groupFirst)
                {
                    NoteLength inGroup = length;
                    for (int i = step; i < groupEnd && !inGroup.IsTuplet; i++) NoteLength.TryFrom(riff.LengthOf(i), out inGroup);
                    float left = lefts[step], right = lefts[groupEnd - 1] + widths[groupEnd - 1];
                    if (inGroup.IsTuplet) Label(inGroup.count.ToString(), (left + right) * 0.5f - 20f, stemEnd + 2f, 40f, 20f, 14f, labelColor);
                }
                if (riff.IsRestColumn(step) || length.value == 1)
                {
                    before = 0;
                    continue;
                }

                bool held = riff.FirstNoteOn(step) < 0;
                Color color = held ? linkTextColor : fretTextColor;
                color.a = held ? 0.35f : 0.75f;
                float x = lefts[step] + widths[step] * 0.5f, stem = length.value == 2 ? StemHeight * 0.5f : StemHeight;
                Mark(x - 1f, stemEnd + stem, 2f, stem, color);
                if (length.dots > 0) Mark(x + 5f, stemEnd + 6f, 4f, 4f, color);

                int beams = BeamsOf(length), next = 0;
                if (step + 1 < end && !riff.IsRestColumn(step + 1) && (long)riff.BeatInMeasure(step) == (long)riff.BeatInMeasure(step + 1) && riff.MeasureOf(step) == riff.MeasureOf(step + 1))
                {
                    NoteLength.TryFrom(riff.LengthOf(step + 1), out NoteLength after);
                    next = Mathf.Min(beams, BeamsOf(after));
                }
                for (int i = 0; i < beams; i++)
                {
                    float y = stemEnd + BeamHeight + i * BeamGap;
                    if (i < next) Mark(x, y, lefts[step + 1] + widths[step + 1] * 0.5f - x, BeamHeight, color);
                    else if (i >= before) Mark(before > 0 && next == 0 ? x - 8f : x, y, 8f, BeamHeight, color);
                }
                before = next;
            }
        }

        bool IsPalmMuted(int step)
        {
            for (int s = 0; s < riff.StringCount; s++)
                if (riff.Get(s, step).type == CellType.Fret && riff.Get(s, step).palmMuted) return true;
            return false;
        }

        static int BeamsOf(NoteLength length)
        {
            int beams = 0;
            for (int value = length.value; value > 4; value /= 2) beams++;
            return beams;
        }

        // String lines, labels and bar lines.
        void DrawLines(Row row, float top)
        {
            float lineStart = labelWidth - measureGap * 0.5f;
            for (int s = 0; s < riff.StringCount; s++)
            {
                Line(lineStart, top - (s + 0.5f) * cellHeight + 1f, row.width - lineStart, 2f, stringLineColor);
                Label(Instruments.LineLabel(riff.instrument, riff.tuning[s]), 0f, top - s * cellHeight, labelWidth - measureGap, cellHeight, fontSize, labelColor);
            }
            float barHeight = (riff.StringCount - 1) * cellHeight + 2f;
            for (int m = row.first; m <= row.first + row.count; m++)
            {
                bool last = m == row.first + row.count;
                float x = last ? row.width : lefts[riff.FirstStepOf(m)] - measureGap * 0.5f;
                Line(x - 1f, top - 0.5f * cellHeight + 1f, 2f, barHeight, barLineColor);
                if (!last && riff.measures > MostOnOnePage) Label((m + 1).ToString(), x - 30f, top + 17f, 28f, 18f, 13f, labelColor);
            }
        }

        // ---------- ----------

        void MakeLayers()
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
            lineLayer = NewLayer("Lines");
            cellLayer = NewLayer("Cells");
            markLayer = NewLayer("Marks");
            playhead = NewImage("Playhead", transform, false);
            playhead.color = playheadColor;
            playhead.enabled = false;
        }

        RectTransform NewLayer(string name)
        {
            RectTransform layer = NewRect(name, transform);
            Place(layer, 0f, 0f, 0f, 0f);
            return layer;
        }

        Cell NextCell()
        {
            if (usedCells == cells.Count)
            {
                Image back = NewImage("Cell", cellLayer, true);
                cells.Add(new Cell { back = back, view = back.gameObject.AddComponent<TabCellView>(), text = NewText(back.rectTransform) });
            }
            Cell cell = cells[usedCells++];
            cell.back.gameObject.SetActive(true);
            return cell;
        }

        void Line(float x, float y, float w, float h, Color color) => DrawBox(lines, ref usedLines, lineLayer, x, y, w, h, color);
        void Mark(float x, float y, float w, float h, Color color) => DrawBox(marks, ref usedMarks, markLayer, x, y, w, h, color);

        static void DrawBox(List<Image> images, ref int used, Transform layer, float x, float y, float w, float h, Color color)
        {
            if (used == images.Count) images.Add(NewImage("Box", layer, false));
            Image image = images[used++];
            image.gameObject.SetActive(true);
            image.color = color;
            Place(image.rectTransform, x, y, w, h);
        }

        void Label(string text, float x, float y, float w, float h, float size, Color color)
        {
            if (usedLabels == labels.Count) labels.Add(NewText(markLayer));
            TMP_Text label = labels[usedLabels++];
            label.gameObject.SetActive(true);
            label.text = text;
            label.fontSize = size;
            label.color = color;
            Place(label.rectTransform, x, y, w, h);
        }

        static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f); // top-left
            return rect;
        }

        static Image NewImage(string name, Transform parent, bool clickable)
        {
            Image image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.raycastTarget = clickable;
            return image;
        }

        static TMP_Text NewText(Transform parent)
        {
            TextMeshProUGUI text = NewRect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
    }
}
