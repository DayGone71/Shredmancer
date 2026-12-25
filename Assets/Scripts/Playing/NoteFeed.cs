using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Windmill;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Playing
{
    // The notes coming towards the line. There's a lane for each row of the keyboard, in the same order as the
    // keyboard has them. It reads like tab, from left to right, or the other way round when it's flipped.
    public class NoteFeed
    {
        public const float Height = HandHeight + FretKeys.Rows * LaneHeight;
        const float LaneHeight = 64f, LineAt = 300f, Speed = 560f; // pixels, and pixels per second
        const float NoteWidth = 46f, NoteHeight = 56f, HandHeight = 30f;
        const double KeepSeconds = 0.5; // how long a note goes on past the line

        public static readonly Color[] RowColors =
        {
            new Color(0.80f, 0.27f, 0.13f), new Color(0.80f, 0.55f, 0.12f), new Color(0.45f, 0.58f, 0.24f), new Color(0.46f, 0.36f, 0.68f)
        };
        static readonly Color Gold = new Color(1f, 0.80f, 0.32f), Steel = new Color(0.86f, 0.83f, 0.76f), Rust = new Color(0.85f, 0.42f, 0.15f), Blood = new Color(0.35f, 0.05f, 0.06f);

        class NoteBox
        {
            public Image box, tail;
            public TMP_Text key, fret;
        }

        // Everything of one strum, used again for another one when it's off the screen.
        class StrumView
        {
            public RectTransform rect;
            public NoteBox[] notes;
            public Image stem, handLine;
            public TMP_Text hand;
        }

        readonly RectTransform root, moving;
        readonly Image line;
        readonly Image[] lanes = new Image[FretKeys.Rows];
        readonly List<Image> beatLines = new List<Image>();
        readonly Dictionary<int, StrumView> shown = new Dictionary<int, StrumView>();
        readonly Stack<StrumView> spare = new Stack<StrumView>();
        readonly List<int> gone = new List<int>();
        readonly float width;

        PlayPiece piece;
        List<Strum> strums;
        double[] times;
        Hit?[] results;
        int rows;
        bool flipped;
        float flash;

        public NoteFeed(Transform parent, float x, float y, float width)
        {
            this.width = width;
            root = Draw.NewImage("Feed", parent, x, y, width, Height, new Color(0f, 0f, 0f, 0.35f)).rectTransform;
            root.gameObject.AddComponent<RectMask2D>();
            for (int row = 0; row < FretKeys.Rows; row++)
                lanes[row] = Draw.NewImage("Lane", root, 0f, 0f, width, LaneHeight - 4f, new Color(1f, 1f, 1f, 0.04f));
            moving = Draw.NewRect("Notes", root, 0f, 0f, width, Height);
            line = Draw.NewImage("Line", root, LineAt - 3f, HandHeight, 6f, Height - HandHeight, Draw.Bone);
        }

        public bool Flipped
        {
            get => flipped;
            set
            {
                flipped = value;
                line.rectTransform.anchoredPosition = new Vector2(Place(0.0) - 3f, -HandHeight);
            }
        }

        public void Load(PlayPiece newPiece)
        {
            foreach (int index in shown.Keys) Free(shown[index]);
            shown.Clear();
            piece = newPiece;
            strums = piece.strums;
            times = piece.times;
            results = new Hit?[strums.Count];
            rows = FretKeys.RowsFor(piece.level);
            for (int row = 0; row < FretKeys.Rows; row++)
            {
                lanes[row].gameObject.SetActive(row < rows);
                lanes[row].rectTransform.anchoredPosition = new Vector2(0f, -LaneTop(row));
            }
            line.rectTransform.sizeDelta = new Vector2(6f, rows * LaneHeight);
        }

        public void Mark(int index, Hit hit)
        {
            if (hit != Hit.Missed && hit != Hit.WrongKey) flash = 1f;
            if (index < 0) return;
            results[index] = hit;
            if (shown.TryGetValue(index, out StrumView view)) Colour(view, index);
        }

        public void Show(double now)
        {
            if (strums == null) return;
            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * 7f);
            line.color = Color.Lerp(Draw.Bone, Gold, flash);

            double ahead = (width - LineAt + NoteWidth) / Speed;
            gone.Clear();
            foreach (int index in shown.Keys)
                if (times[index] < now - KeepSeconds || times[index] > now + ahead) gone.Add(index);
            foreach (int index in gone)
            {
                Free(shown[index]);
                shown.Remove(index);
            }

            int first = Array.BinarySearch(times, now - KeepSeconds);
            if (first < 0) first = ~first;
            for (int i = first; i < times.Length && times[i] <= now + ahead; i++)
            {
                if (!shown.TryGetValue(i, out StrumView view)) shown[i] = view = Fill(i);
                view.rect.anchoredPosition = new Vector2(Place(times[i] - now), 0f);
            }
            ShowBeats(now, ahead);
        }

        float Place(double secondsAhead) => flipped ? width - LineAt - (float)secondsAhead * Speed : LineAt + (float)secondsAhead * Speed;

        // The bottom row of the keyboard is the bottom lane.
        float LaneTop(int row) => HandHeight + (rows - 1 - row) * LaneHeight;

        void ShowBeats(double now, double ahead)
        {
            int used = 0;
            for (int m = piece.measures.IndexOf(piece.MeasureAt(now - KeepSeconds)); m < piece.measures.Count && piece.measures[m].seconds <= now + ahead; m++)
                for (int beat = 0; beat < piece.measures[m].beats; beat++)
                    ShowBeat(used++, piece.measures[m].seconds + beat * piece.measures[m].steps * piece.measures[m].secondsPerStep / piece.measures[m].beats - now, beat == 0);
            for (; used < beatLines.Count; used++) beatLines[used].gameObject.SetActive(false);
        }

        void ShowBeat(int used, double secondsAhead, bool first)
        {
            if (used == beatLines.Count)
            {
                beatLines.Add(Draw.NewImage("Beat", root, 0f, HandHeight, 2f, 10f, Color.white));
                beatLines[used].rectTransform.SetSiblingIndex(FretKeys.Rows); // behind the notes
            }
            Image image = beatLines[used];
            image.gameObject.SetActive(true);
            image.rectTransform.anchoredPosition = new Vector2(Place(secondsAhead), -HandHeight);
            image.rectTransform.sizeDelta = new Vector2(2f, rows * LaneHeight);
            image.color = new Color(1f, 1f, 1f, first ? 0.35f : 0.1f);
        }

        // ---------- One strum ----------

        StrumView Fill(int index)
        {
            StrumView view = spare.Count > 0 ? spare.Pop() : Make();
            view.rect.gameObject.SetActive(true);
            Strum strum = strums[index];
            float tail = (float)(piece.LengthOf(strum) * (strum.lengthSteps - 1) / strum.lengthSteps) * Speed;

            for (int i = 0; i < view.notes.Length; i++)
            {
                NoteBox note = view.notes[i];
                bool used = i < strum.presses.Length;
                note.box.gameObject.SetActive(used);
                note.tail.gameObject.SetActive(used && tail > 0f);
                if (!used) continue;
                Press press = strum.presses[i];
                float top = LaneTop(press.row) + (LaneHeight - 4f - NoteHeight) * 0.5f;
                note.box.rectTransform.anchoredPosition = new Vector2(-NoteWidth * 0.5f, -top);
                note.tail.rectTransform.anchoredPosition = new Vector2(flipped ? -tail : 0f, -(top + NoteHeight * 0.5f - 6f));
                note.tail.rectTransform.sizeDelta = new Vector2(tail, 12f);
                note.key.text = FretKeys.Names[press.row][press.column].ToString();
                note.fret.text = press.fret == 0 ? "open" : press.fret.ToString(); // on Easy the key isn't the fret, but it helps you learn it
            }

            view.stem.gameObject.SetActive(strum.presses.Length > 1);
            if (strum.presses.Length > 1)
            {
                float top = LaneTop(strum.presses[strum.presses.Length - 1].row) + LaneHeight * 0.5f, bottom = LaneTop(strum.LowestRow) + LaneHeight * 0.5f;
                view.stem.rectTransform.anchoredPosition = new Vector2(-4f, -top);
                view.stem.rectTransform.sizeDelta = new Vector2(8f, bottom - top);
            }

            bool moves = strum.handMoved && index > 0;
            view.hand.gameObject.SetActive(moves);
            view.handLine.gameObject.SetActive(moves);
            if (moves)
            {
                view.hand.text = $"HAND TO FRET {strum.hand}";
                view.handLine.rectTransform.sizeDelta = new Vector2(3f, HandHeight + rows * LaneHeight);
            }
            Colour(view, index);
            return view;
        }

        void Colour(StrumView view, int index)
        {
            Strum strum = strums[index];
            for (int i = 0; i < strum.presses.Length; i++)
            {
                Color color = RowColors[strum.presses[i].row];
                Hit? result = results[index];
                if (result != null)
                    color = result == Hit.Locked ? Gold : result == Hit.Steady ? Steel : result == Hit.Missed || result == Hit.WrongKey ? Blood : Rust;
                view.notes[i].box.color = color;
                color.a = 0.45f;
                view.notes[i].tail.color = color;
            }
        }

        StrumView Make()
        {
            var view = new StrumView { rect = Draw.NewRect("Strum", moving, 0f, 0f, 0f, 0f), notes = new NoteBox[FretKeys.Rows] };
            view.handLine = Draw.NewImage("Hand Line", view.rect, -NoteWidth * 0.5f - 6f, 0f, 3f, 10f, Draw.Orange);
            view.hand = Draw.NewText("Hand", view.rect, -NoteWidth * 0.5f + 4f, 2f, 240f, HandHeight - 4f, 20f, TextAlignmentOptions.Left);
            view.hand.color = Draw.Orange;
            for (int i = 0; i < view.notes.Length; i++) // the tails first, so they're behind
                view.notes[i] = new NoteBox { tail = Draw.NewImage("Tail", view.rect, 0f, 0f, 10f, 12f, Color.white) };
            view.stem = Draw.NewImage("Stem", view.rect, 0f, 0f, 8f, 10f, new Color(0.86f, 0.83f, 0.76f, 0.7f));
            foreach (NoteBox note in view.notes)
            {
                note.box = Draw.NewImage("Note", view.rect, 0f, 0f, NoteWidth, NoteHeight, Color.white);
                note.key = Draw.NewText("Key", note.box.transform, 0f, 1f, NoteWidth, 36f, 30f, TextAlignmentOptions.Center);
                note.key.color = Draw.Ink;
                note.fret = Draw.NewText("Fret", note.box.transform, 0f, 34f, NoteWidth, 20f, 16f, TextAlignmentOptions.Center);
                note.fret.color = Draw.Ink;
            }
            return view;
        }

        void Free(StrumView view)
        {
            view.rect.gameObject.SetActive(false);
            spare.Push(view);
        }
    }
}
