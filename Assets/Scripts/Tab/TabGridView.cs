using System;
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
        [Tooltip("How far the grid moves up for each extra row, to stay clear of the text below.")]
        [SerializeField] float extraRowShift = 75f;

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

        Image[] cellBackgrounds;
        TMP_Text[] cellTexts;
        SixteenthRestGraphic[] rests; // one per step
        Image playhead;
        int stepCount;
        int stepsPerMeasure;
        float rowPitch;            // distance from one row's top to the next
        Vector2 startPosition;     // where the grid was placed in the scene
        bool startPositionKnown;

        public int StepsPerRow => measuresPerRow * stepsPerMeasure;

        public void Build(Riff riff, Action<int, int> onCellClicked)
        {
            foreach (Transform child in transform) Destroy(child.gameObject);

            int strings = riff.StringCount;
            int spm = riff.StepsPerMeasure;
            stepCount = riff.StepCount;
            stepsPerMeasure = spm;
            cellBackgrounds = new Image[strings * stepCount];
            cellTexts = new TMP_Text[strings * stepCount];

            rowPitch = strings * cellHeight + rowGap;
            int rows = (stepCount + StepsPerRow - 1) / StepsPerRow;

            var gridRect = (RectTransform)transform;
            if (!startPositionKnown) startPosition = gridRect.anchoredPosition;
            startPositionKnown = true;
            gridRect.anchoredPosition = startPosition + new Vector2(0f, (rows - 1) * extraRowShift);
            gridRect.sizeDelta = new Vector2(LineEnd(Mathf.Min(measuresPerRow, riff.measures)), rows * rowPitch - rowGap);

            for (int row = 0; row < rows; row++)
                BuildRowLines(riff, row, Mathf.Min(measuresPerRow, riff.measures - row * measuresPerRow));

            // Cells
            for (int s = 0; s < strings; s++)
            {
                for (int step = 0; step < stepCount; step++)
                {
                    int i = s * stepCount + step;
                    Image bg = CreateImage($"Cell {s + 1}-{step + 1}", ColumnX(step), RowY(step) - s * cellHeight,
                                           cellWidth, cellHeight, Color.clear, true);

                    TabCellView cellView = bg.gameObject.AddComponent<TabCellView>();
                    cellView.stringIndex = s;
                    cellView.step = step;
                    cellView.clicked = onCellClicked;

                    cellBackgrounds[i] = bg;
                    cellTexts[i] = CreateText("Text", 0f, 0f, cellWidth, cellHeight, bg.rectTransform);
                }
            }

            // One rest symbol per step, centered vertically, shown when every string is silent
            rests = new SixteenthRestGraphic[stepCount];
            float restTop = -(strings * cellHeight - restHeight) * 0.5f;
            for (int step = 0; step < stepCount; step++)
            {
                RectTransform rect = CreateRect("Rest " + (step + 1), ColumnX(step), RowY(step) + restTop, cellWidth, restHeight, transform);
                rests[step] = rect.gameObject.AddComponent<SixteenthRestGraphic>();
                rests[step].color = restColor;
                rests[step].raycastTarget = false;
            }

            playhead = CreateImage("Playhead", 0f, 0f, cellWidth, strings * cellHeight, playheadColor, false);
            playhead.enabled = false;
        }

        // Highlights the column being played. Pass -1 to hide it.
        public void ShowPlayhead(int step)
        {
            playhead.enabled = step >= 0;
            if (step >= 0) playhead.rectTransform.anchoredPosition = new Vector2(ColumnX(step), RowY(step));
        }

        public void Refresh(Riff riff, int cursorString, int cursorStep)
        {
            for (int step = 0; step < stepCount; step++) rests[step].enabled = riff.IsRestColumn(step);

            for (int s = 0; s < riff.StringCount; s++)
            {
                for (int step = 0; step < stepCount; step++)
                {
                    int i = s * stepCount + step;
                    TabCell cell = riff.Get(s, step);
                    TMP_Text text = cellTexts[i];

                    switch (cell.type)
                    {
                        case CellType.Fret:
                            text.text = cell.fret.ToString();
                            text.color = fretTextColor;
                            break;
                        case CellType.Link:
                            text.text = "L";
                            text.color = riff.IsLinkValid(s, step) ? linkTextColor : brokenLinkTextColor;
                            break;
                        default:
                            text.text = "";
                            break;
                    }

                    bool isCursor = s == cursorString && step == cursorStep;
                    bool evenBeat = (step / riff.stepsPerBeat) % 2 == 0;
                    cellBackgrounds[i].color = isCursor ? cursorColor : (evenBeat ? beatTintA : beatTintB);
                }
            }
        }

        // String lines, labels and bar lines. Made before the cells, so the cells draw on top.
        void BuildRowLines(Riff riff, int row, int measuresInRow)
        {
            int strings = riff.StringCount;
            float top = -row * rowPitch;
            float lineStart = LineEnd(0);

            for (int s = 0; s < strings; s++)
            {
                float y = top - (s + 0.5f) * cellHeight + 1f;
                CreateImage("String " + (s + 1), lineStart, y, LineEnd(measuresInRow) - lineStart, 2f, stringLineColor, false);

                TMP_Text label = CreateText("Label " + (s + 1), 0f, top - s * cellHeight, labelWidth - measureGap, cellHeight, transform);
                label.text = Riff.NoteName(riff.tuning[s], false);
                label.color = labelColor;
            }

            float barHeight = (strings - 1) * cellHeight + 2f;
            for (int m = 0; m <= measuresInRow; m++)
                CreateImage("Bar " + m, LineEnd(m) - 1f, top - 0.5f * cellHeight + 1f, 2f, barHeight, barLineColor, false);
        }

        // Where the bar line after this many measures sits, centered in the gap between measures.
        float LineEnd(int measureCount) =>
            labelWidth + measureCount * (stepsPerMeasure * cellWidth + measureGap) - measureGap * 0.5f;

        // Left edge of a step's column, with an extra gap before each new measure.
        float ColumnX(int step)
        {
            int column = step % StepsPerRow;
            return labelWidth + column * cellWidth + (column / stepsPerMeasure) * measureGap;
        }

        // Top of the row a step is in.
        float RowY(int step) => -(step / StepsPerRow) * rowPitch;

        RectTransform CreateRect(string name, float x, float y, float w, float h, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f); // top-left
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        Image CreateImage(string name, float x, float y, float w, float h, Color color, bool clickable)
        {
            Image img = CreateRect(name, x, y, w, h, transform).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = clickable;
            return img;
        }

        TMP_Text CreateText(string name, float x, float y, float w, float h, Transform parent)
        {
            TextMeshProUGUI tmp = CreateRect(name, x, y, w, h, parent).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.text = "";
            return tmp;
        }
    }
}
