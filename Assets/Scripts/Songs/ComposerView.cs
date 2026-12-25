using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Tab;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Shredmancer.Controls.Draw;

namespace Shredmancer.Songs
{
    // Draws a song as a timeline: a row per instrument, a column per measure, sections along the top.
    // Display only: it never edits the song. Everything is made from code, on a 1920 x 1080 canvas.
    public class ComposerView : MonoBehaviour, IPointerClickHandler
    {
        const float Left = 40f, LabelWidth = 200f, Top = 104f, ViewWidth = 1640f;
        const float SectionHeight = 62f, NumberHeight = 26f, RowHeight = 88f, RowGap = 6f;
        const float BeatWidth = 18f; // measures are as wide as they are long
        const float HeaderHeight = SectionHeight + NumberHeight;

        static readonly Color Lines = new Color(1f, 1f, 1f, 0.12f);
        static readonly Color SectionLines = new Color(1f, 1f, 1f, 0.45f);
        static readonly Color RowColor = new Color(1f, 1f, 1f, 0.035f);
        static readonly Color CursorColor = new Color(1f, 0.55f, 0.1f, 0.35f);
        static readonly Color PlayheadColor = new Color(1f, 0.25f, 0.2f, 0.95f);
        static readonly Color TrialColor = new Color(0.62f, 0.33f, 0.05f);
        static readonly Color OutdatedColor = new Color(0.72f, 0.06f, 0.05f);

        static readonly Dictionary<string, Color> SectionColors = new Dictionary<string, Color>
        {
            { "Intro", new Color(0.25f, 0.27f, 0.36f) }, { "Riff", new Color(0.42f, 0.22f, 0.14f) },
            { SectionKinds.Verse, new Color(0.20f, 0.31f, 0.26f) }, { "Pre-chorus", new Color(0.38f, 0.30f, 0.12f) },
            { "Chorus", new Color(0.47f, 0.14f, 0.14f) }, { "Bridge", new Color(0.18f, 0.28f, 0.40f) },
            { "Breakdown", new Color(0.32f, 0.12f, 0.33f) }, { "Solo", new Color(0.48f, 0.36f, 0.10f) },
            { "Fill", new Color(0.30f, 0.30f, 0.30f) }, { "Interlude", new Color(0.16f, 0.33f, 0.36f) },
            { "Outro", new Color(0.26f, 0.21f, 0.30f) }
        };

        RectTransform content;            // everything that scrolls
        RectTransform cursor, playhead;
        TMP_Text title, notice, status, detail;
        KeyButton[] rowButtons = new KeyButton[0]; // the names of the rows, which mute them
        readonly List<GameObject> drawn = new List<GameObject>();
        float[] measureX = new float[1];  // left edge of every measure, and the end of the last one
        float scroll;
        Action<int, int> onClicked;       // track, measure
        Action<int> onMute;               // track

        // For the buttons and everything else below the timeline. It moves along when the timeline gets taller.
        public RectTransform Below { get; private set; }
        public const float BelowHeight = 468f;

        public static ComposerView Create(Transform canvas, Action<int, int> clicked, Action<int> mute)
        {
            RectTransform root = NewScreen("Composer", canvas);
            var view = root.gameObject.AddComponent<ComposerView>();
            view.onClicked = clicked;
            view.onMute = mute;
            view.BuildFixedParts(root);
            return view;
        }

        void BuildFixedParts(RectTransform root)
        {
            title = ShrinkToFit(NewText("Title", root, MusicScreens.TitleX, 10f, MusicScreens.TitleWidth, 40f, 30f, TextAlignmentOptions.Left), 16f);
            status = NewText("Status", root, Left, 62f, 1840f, 34f, 20f, TextAlignmentOptions.Left);
            status.color = new Color(1f, 1f, 1f, 0.75f);

            RectTransform viewport = NewRect("Timeline", root, Left + LabelWidth, Top, ViewWidth, 10f);
            var background = viewport.gameObject.AddComponent<Image>(); // also catches the clicks
            background.color = new Color(0f, 0f, 0f, 0.35f);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = NewRect("Content", viewport, 0f, 0f, 10f, 10f);
            cursor = NewImage("Cursor", content, 0f, 0f, 10f, RowHeight, CursorColor).rectTransform;
            playhead = NewImage("Playhead", content, 0f, SectionHeight, 3f, 10f, PlayheadColor).rectTransform;

            Below = NewRect("Below", root, 0f, 0f, 1920f, BelowHeight);
            notice = ShrinkToFit(NewText("Notice", Below, Left, 0f, 1840f, 30f, 22f, TextAlignmentOptions.Left), 14f);
            notice.color = Orange;
            detail = ShrinkToFit(NewText("Block", Below, Left, 44f, 800f, BelowHeight - 44f, 18f, TextAlignmentOptions.TopLeft), 10f);
        }

        public void SetTitle(string text) => title.text = text;
        public void SetNotice(string text) => notice.text = text;
        public void SetStatus(string text) => status.text = text;
        public void SetDetail(string text) => detail.text = text;
        public void ShowDetail(bool visible) => detail.gameObject.SetActive(visible);

        // ---------- The song ----------

        // trial is the drum part a drummer is only trying out, or null. It's drawn so you can't miss it.
        public void Show(Song song, Func<int, bool> isMuted, string trial)
        {
            foreach (GameObject item in drawn) Destroy(item);
            drawn.Clear();

            float height = HeaderHeight + song.tracks.Count * (RowHeight + RowGap);
            measureX = new float[song.MeasureCount + 1];
            int measure = 0;
            foreach (SongSection section in song.sections)
                for (int m = 0; m < section.Measures; m++, measure++)
                    measureX[measure + 1] = measureX[measure] + section.beatsPerMeasure * BeatWidth;

            ((RectTransform)content.parent).sizeDelta = new Vector2(ViewWidth, height);
            content.sizeDelta = new Vector2(measureX[measure], height);
            playhead.sizeDelta = new Vector2(3f, height - SectionHeight);
            Below.anchoredPosition = new Vector2(0f, -(Top + height + 12f));

            for (int t = 0; t < song.tracks.Count; t++)
                Keep(NewImage("Row", content, 0f, RowTop(t), measureX[measure], RowHeight, RowColor));
            int first = 0;
            foreach (SongSection section in song.sections)
            {
                DrawSection(song, section, first, trial);
                first += section.Measures;
            }
            Keep(NewImage("End", content, measureX[measure] - 3f, 0f, 3f, height, SectionLines));

            cursor.SetAsLastSibling();
            playhead.SetAsLastSibling();
            ShowLabels(song, isMuted);
        }

        public void ShowLabels(Song song, Func<int, bool> isMuted)
        {
            if (rowButtons.Length != song.tracks.Count)
            {
                foreach (KeyButton button in rowButtons) Destroy(button.gameObject);
                rowButtons = new KeyButton[song.tracks.Count];
                for (int t = 0; t < rowButtons.Length; t++)
                {
                    int track = t;
                    rowButtons[t] = KeyButton.Create(transform, Left, Top + RowTop(t) + 2f, LabelWidth - 8f, RowHeight - 4f, (t + 1).ToString(), "", () => onMute(track));
                }
            }
            for (int t = 0; t < rowButtons.Length; t++)
            {
                bool muted = isMuted(t);
                rowButtons[t].SetLabel($"{song.tracks[t].name}\n<size=80%><color=#999999>{(muted ? "muted" : "playing")}</color></size>");
                rowButtons[t].SetUsable(!muted);
            }
        }

        // The number keys pick one of the drummer's ideas while there are some.
        public void SetMuteKeysWork(int from)
        {
            for (int t = 0; t < rowButtons.Length; t++) rowButtons[t].SetKeyWorks(t >= from);
        }

        void DrawSection(Song song, SongSection section, int first, string trial)
        {
            float x = measureX[first], width = measureX[first + section.Measures] - x;
            if (!SectionColors.TryGetValue(section.kind, out Color color)) color = RowColor;
            Keep(NewImage("Section", content, x + 1f, 0f, width - 2f, SectionHeight - 4f, color));
            TMP_Text name = NewText("Section Name", content, x + 10f, 2f, width - 14f, SectionHeight - 8f, 20f, TextAlignmentOptions.Left);
            name.text = $"{section.kind}\n<size=75%>{section.beatsPerMeasure}/4   {section.tempo} bpm</size>";
            Keep(name);

            float gridHeight = content.sizeDelta.y - SectionHeight;
            for (int m = 0; m < section.Measures; m++)
            {
                float left = measureX[first + m];
                Keep(NewImage("Bar Line", content, left - 1f, SectionHeight, m == 0 ? 3f : 2f, gridHeight, m == 0 ? SectionLines : Lines));
                TMP_Text number = NewText("Number", content, left + 6f, SectionHeight, 60f, NumberHeight, 14f, TextAlignmentOptions.Left);
                number.text = (first + m + 1).ToString();
                number.color = Faint;
                Keep(number);
            }

            for (int t = 0; t < song.tracks.Count; t++)
                for (int m = 0; m < section.Measures;)
                    m = DrawBlock(song, song.tracks[t].instrument, section.bars[t], m, first, t, trial);
        }

        // Draws the block that starts here, as wide as it plays on. Returns the first measure after it.
        int DrawBlock(Song song, string instrument, List<SongBar> row, int start, int first, int t, string trial)
        {
            SongBar bar = row[start];
            int end = start + 1;
            if (bar.IsEmpty) return end;
            while (end < row.Count && row[end].Continues(row[end - 1])) end++;

            float x = measureX[first + start] + 2f, width = measureX[first + end] - 2f - x;
            bool onTrial = instrument == Instruments.Drums && bar.block == trial;
            bool isOutdated = song.WhyOutdated(instrument, bar.block) != null;
            Color color = onTrial ? TrialColor : isOutdated ? OutdatedColor : Color.HSVToRGB(HueOf(bar.block), instrument == Instruments.Drums ? 0.25f : 0.55f, 0.42f);
            Keep(NewImage("Block", content, x, RowTop(t) + 2f, width, RowHeight - 4f, color));
            TMP_Text name = NewText("Block Name", content, x + 7f, RowTop(t) + 6f, width - 12f, RowHeight - 12f, 16f, TextAlignmentOptions.TopLeft);
            name.textWrappingMode = TextWrappingModes.Normal;
            name.text = (onTrial ? "<b>TRYING OUT</b>\n" : isOutdated ? "<b>OLD VERSION</b>\n" : "") + bar.block + (bar.bar > 0 ? $"\n<size=80%>from measure {bar.bar + 1}</size>" : "");
            Keep(name);
            return end;
        }

        // The same block has the same color everywhere, so repeats are easy to spot.
        static float HueOf(string block)
        {
            uint hash = 2166136261;
            foreach (char c in block) hash = (hash ^ c) * 16777619;
            return hash % 1000 / 1000f;
        }

        // ---------- Cursor, playhead, scrolling ----------

        public void ShowCursor(int track, int measure)
        {
            cursor.anchoredPosition = new Vector2(measureX[measure], -RowTop(track));
            cursor.sizeDelta = new Vector2(measureX[measure + 1] - measureX[measure], RowHeight);
        }

        // Where the music is: a measure, and how far through it (0 to 1). Pass -1 to hide it.
        public void ShowPlayhead(int measure, float through)
        {
            bool visible = measure >= 0 && measure < measureX.Length - 1;
            if (playhead.gameObject.activeSelf != visible) playhead.gameObject.SetActive(visible);
            if (visible) playhead.anchoredPosition = new Vector2(Mathf.Lerp(measureX[measure], measureX[measure + 1], through), -SectionHeight);
        }

        // Turns the page when this measure isn't completely on the screen.
        public void ScrollTo(int measure)
        {
            float start = measureX[measure], end = measureX[measure + 1];
            if (end > scroll + ViewWidth) scroll = start - ViewWidth * 0.1f;
            else if (start < scroll) scroll = end - ViewWidth * 0.9f;
            scroll = Mathf.Clamp(scroll, 0f, Mathf.Max(0f, measureX[measureX.Length - 1] - ViewWidth));
            content.anchoredPosition = new Vector2(-scroll, 0f);
        }

        public void OnPointerClick(PointerEventData click)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(content, click.position, click.pressEventCamera, out Vector2 point)) return;
            if (point.x < 0f || point.x >= measureX[measureX.Length - 1]) return;
            int measure = 0;
            while (point.x >= measureX[measure + 1]) measure++;
            int track = Mathf.FloorToInt((-point.y - HeaderHeight) / (RowHeight + RowGap));
            if (track < rowButtons.Length) onClicked(track, measure); // -1 = the section names along the top
        }

        static float RowTop(int track) => HeaderHeight + track * (RowHeight + RowGap) + RowGap;

        void Keep(Component item) => drawn.Add(item.gameObject);
    }
}
