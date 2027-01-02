using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Windmill;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Playing
{
    // The notes, and the boxes that say when to play them: strum when a note is inside its box. There's a box for each
    // row, and it shows the key you're fretting there, which is the rightmost one you hold. An empty one means you hold
    // nothing. An open note is an empty box too: it needs no key, only the strum.
    // There's a lane for each row of the keyboard, in the same order as the
    // keyboard has them, and a colour for each finger: the first key of every row is red, the next one orange...
    // It reads like tab, from left to right, or the other way round when it's flipped.
    //
    // Letters that move blur, so the notes stand still and the boxes move over them. New notes appear where it has
    // been. The other two looks (see NoteLook) have notes that move, only as fast as the closest two of them need,
    // and colours that count keys. They also have your hand next to the boxes: a frame around the four keys it
    // covers, which slides to the next place before you need it there.
    public class NoteFeed
    {
        public const float Height = HandHeight + FretKeys.Rows * 64f;
        const float HandHeight = 30f, Slowest = 220f, Fastest = 560f; // pixels, and pixels per second
        const float StillMargin = 60f;   // around the notes when they stand still
        const double StillKeep = 0.4;    // then a note is gone this long after the line passes it
        const float TailHeight = 14f;
        const float LetterRoom = 1.3f;   // a line of text is about 1.15 times as high as its size
        const float HandWidth = 340f, HandLineAt = 410f, MostKeyPitch = 56f; // the hand next to the line
        const double SlideSeconds = 0.25, WarnSeconds = 1.5;
        static readonly float[] LaneHeights = { 0f, 100f, 100f, 85f, 64f }; // with that many rows

        static readonly Color[] KeyColors =
        {
            new Color(0.93f, 0.33f, 0.27f), new Color(0.98f, 0.60f, 0.18f), new Color(0.45f, 0.80f, 0.35f), new Color(0.36f, 0.70f, 0.98f), new Color(0.76f, 0.55f, 0.98f),
            new Color(0.98f, 0.56f, 0.76f), new Color(0.25f, 0.82f, 0.76f), new Color(0.78f, 0.66f, 0.50f), new Color(0.68f, 0.76f, 0.88f), new Color(0.80f, 0.86f, 0.32f)
        };
        public static Color KeyColor(int column) => KeyColors[column];

        public const float OpenEdge = 6f; // how thick the edge of an open note is
        public static readonly Color Empty = new Color(0.06f, 0.05f, 0.06f); // ...and what's inside
        const float FrameEdge = 5f;

        static readonly Color Gold = new Color(1f, 0.80f, 0.32f), Steel = new Color(0.86f, 0.83f, 0.76f), Rust = new Color(0.58f, 0.32f, 0.16f), Blood = new Color(0.35f, 0.05f, 0.06f);

        class NoteBox
        {
            public Image box, tail, inside; // inside is only there for an open note
            public TMP_Text key;
        }

        // Where a row is played, with the key you're fretting in it.
        class FretBox
        {
            public RectTransform frame;
            public Image[] sides;
            public Image fill;
            public TMP_Text key;
            public int shows = -2;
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
        readonly FretBox[] fretBoxes = new FretBox[FretKeys.Rows];
        readonly Image[] lanes = new Image[FretKeys.Rows];
        readonly List<Image> beatLines = new List<Image>();
        readonly Dictionary<int, StrumView> shown = new Dictionary<int, StrumView>();
        readonly Stack<StrumView> spare = new Stack<StrumView>();
        readonly List<int> gone = new List<int>();
        readonly float width;

        readonly Image handPlate;
        readonly RectTransform handFrame, nextFrame;
        readonly TMP_Text[,] handKeys = new TMP_Text[FretKeys.Rows, FretKeys.MostColumns];
        float keyPitch;
        int handShows = -1; // for which strum the hand's keys are coloured

        PlayPiece piece;
        List<Strum> strums;
        double[] times;
        Hit?[] results;
        double longest; // of all the notes, in seconds
        int rows;
        float laneHeight, noteWidth, noteHeight, speed;
        double stillSpan; // how much music fits on the screen when the notes stand still, 0 when they move
        bool flipped;
        float flash;

        public NoteFeed(Transform parent, float x, float y, float width)
        {
            this.width = width;
            root = Draw.NewImage("Feed", parent, x, y, width, Height, new Color(0f, 0f, 0f, 0.35f)).rectTransform;
            root.gameObject.AddComponent<RectMask2D>();
            for (int row = 0; row < FretKeys.Rows; row++)
                lanes[row] = Draw.NewImage("Lane", root, 0f, 0f, width, 10f, new Color(1f, 1f, 1f, 0.04f));
            moving = Draw.NewRect("Notes", root, 0f, 0f, width, Height);
            handPlate = Draw.NewImage("Hand", root, 0f, 0f, HandWidth, Height, new Color(0.06f, 0.05f, 0.06f, 1f));
            for (int row = 0; row < FretKeys.Rows; row++)
                for (int column = 0; column < FretKeys.Names[row].Length; column++)
                {
                    handKeys[row, column] = Draw.NewText("Key", handPlate.transform, 0f, 0f, 40f, 40f, 28f, TextAlignmentOptions.Center);
                    handKeys[row, column].text = FretKeys.Names[row][column].ToString();
                }
            nextFrame = NewFrame(handPlate.transform, new Color(1f, 1f, 1f, 0.4f), 2f);
            handFrame = NewFrame(handPlate.transform, Draw.Orange, 5f);
            for (int row = 0; row < FretKeys.Rows; row++) fretBoxes[row] = NewFretBox();
        }

        // Which key you're fretting on a row, or -1.
        public Func<int, int> Fretted { private get; set; } = row => -1;

        FretBox NewFretBox()
        {
            var box = new FretBox { fill = Draw.NewImage("Fret Box", root, 0f, 0f, 10f, 10f, Color.white) };
            box.key = Draw.NewText("Key", box.fill.transform, 0f, 0f, 10f, 10f, 30f, TextAlignmentOptions.Center);
            box.key.color = Draw.Ink;
            box.frame = NewFrame(root, Draw.Bone, FrameEdge);
            box.sides = box.frame.GetComponentsInChildren<Image>();
            return box;
        }

        // Four bars around nothing. Its size comes later.
        static RectTransform NewFrame(Transform parent, Color color, float thick)
        {
            RectTransform frame = Draw.NewRect("Frame", parent, 0f, 0f, 10f, 10f);
            for (int side = 0; side < 4; side++)
            {
                RectTransform bar = Draw.NewImage("Side", frame, 0f, 0f, thick, thick, color).rectTransform;
                bool upright = side < 2;
                float end = side % 2;
                bar.anchorMin = upright ? new Vector2(end, 0f) : new Vector2(0f, end);
                bar.anchorMax = upright ? new Vector2(end, 1f) : new Vector2(1f, end);
                bar.pivot = new Vector2(0.5f, 0.5f);
                bar.anchoredPosition = Vector2.zero;
                bar.sizeDelta = new Vector2(thick, thick);
            }
            return frame;
        }

        // Without the lanes this level doesn't use, for when there's something to see behind it.
        public float ShownHeight => HandHeight + rows * laneHeight;
        public void HideSpareLanes() => root.sizeDelta = new Vector2(width, ShownHeight);

        public bool Flipped
        {
            get => flipped;
            set => flipped = value; // counts from the next Load, like Still
        }

        public void Load(PlayPiece newPiece)
        {
            Recolour();
            piece = newPiece;
            strums = piece.strums;
            times = piece.times;
            results = new Hit?[strums.Count];
            rows = FretKeys.RowsFor(piece.level);
            longest = 0.0;
            foreach (Strum strum in strums) longest = Math.Max(longest, piece.LengthOf(strum));
            ChooseSize();
            LayOutHand();
            for (int row = 0; row < FretKeys.Rows; row++)
            {
                lanes[row].gameObject.SetActive(row < rows);
                lanes[row].rectTransform.anchoredPosition = new Vector2(0f, -LaneTop(row));
                lanes[row].rectTransform.sizeDelta = new Vector2(width, laneHeight - 4f);
            }
            for (int row = 0; row < FretKeys.Rows; row++)
            {
                FretBox box = fretBoxes[row];
                box.frame.gameObject.SetActive(row < rows);
                box.fill.gameObject.SetActive(false);
                box.shows = -2;
                box.frame.sizeDelta = new Vector2(noteWidth + FrameEdge, noteHeight + FrameEdge); // the edge goes right around a note
                box.fill.rectTransform.sizeDelta = new Vector2(noteWidth, noteHeight);
                FitLetter(box.key);
            }
        }

        // Text that's taller than its own rect isn't drawn at all, so this one is taller than the note it's in.
        void FitLetter(TMP_Text key)
        {
            key.fontSize = Mathf.Min(noteHeight * 0.85f, noteWidth * 0.95f);
            float room = key.fontSize * LetterRoom;
            key.rectTransform.anchoredPosition = new Vector2(0f, (room - noteHeight) * 0.5f);
            key.rectTransform.sizeDelta = new Vector2(noteWidth, room);
        }

        float NoteTop(int row) => LaneTop(row) + (laneHeight - 4f - noteHeight) * 0.5f;

        void ShowFretBoxes(double now)
        {
            float x = Place(now, now) - noteWidth * 0.5f;
            int next = Array.BinarySearch(times, now);
            if (next < 0) next = ~next;
            Strum strum = strums.Count == 0 ? null : strums[Math.Min(next, strums.Count - 1)];
            for (int row = 0; row < rows; row++)
            {
                FretBox box = fretBoxes[row];
                float top = NoteTop(row);
                box.frame.anchoredPosition = new Vector2(x - FrameEdge * 0.5f, -(top - FrameEdge * 0.5f));
                box.fill.rectTransform.anchoredPosition = new Vector2(x, -top);
                foreach (Image side in box.sides) side.color = Color.Lerp(Draw.Bone, Gold, flash);

                int column = Fretted(row);
                if (column >= 0) box.fill.color = strum == null ? KeyColor(column) : NoteLooks.ColorOf(column, strum);
                if (column == box.shows) continue;
                box.shows = column;
                box.fill.gameObject.SetActive(column >= 0);
                if (column >= 0) box.key.text = FretKeys.Names[row][column].ToString();
            }
        }

        // Big notes that move slowly, as far as the closest two leave room for it.
        void ChooseSize()
        {
            laneHeight = LaneHeights[rows];
            noteHeight = laneHeight - 8f;
            double closest = double.MaxValue;
            for (int i = 1; i < times.Length; i++) closest = Math.Min(closest, times[i] - times[i - 1]);
            speed = Mathf.Clamp((float)(laneHeight / closest), Slowest, Fastest);
            noteWidth = Mathf.Clamp((float)(closest * speed) - 4f, 40f, laneHeight - 8f);

            stillSpan = 0.0;
            if (NoteLooks.Current != NoteLook.Still) return;
            // Whole measures, so every beat keeps its place on the screen.
            double measure = piece.measures[0].steps * piece.measures[0].secondsPerStep, fits = (width - 2f * StillMargin) / speed;
            stillSpan = Math.Max(1.0, Math.Floor(fits / measure)) * measure;
            speed = (float)((width - 2f * StillMargin) / stillSpan);
        }

        // The colours mean something else now. The next Show draws the notes again.
        public void Recolour()
        {
            foreach (StrumView view in shown.Values) Free(view);
            shown.Clear();
            handShows = -1;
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

            bool still = stillSpan > 0.0;
            double keep = still ? StillKeep : (HandLineAt - HandWidth + noteWidth) / speed; // until it's under the hand
            double ahead = still ? stillSpan - keep - noteWidth / speed : (width - HandLineAt + noteWidth) / speed;
            ShowFretBoxes(now);
            gone.Clear();
            foreach (int index in shown.Keys)
                if (EndOf(index) < now - keep || times[index] > now + ahead) gone.Add(index);
            foreach (int index in gone)
            {
                Free(shown[index]);
                shown.Remove(index);
            }

            int first = Array.BinarySearch(times, now - keep - longest);
            if (first < 0) first = ~first;
            for (int i = first; i < times.Length && times[i] <= now + ahead; i++)
            {
                if (EndOf(i) < now - keep) continue;
                if (!shown.TryGetValue(i, out StrumView view)) shown[i] = view = Fill(i);
                view.rect.anchoredPosition = new Vector2(Place(times[i], now), 0f);
                if (still) Consume(view, i, now);
            }
            ShowBeats(now, keep, ahead);
            if (!still) ShowHand(now);
        }

        // ---------- Your hand, next to the line ----------

        // Every row of keys in its own lane, with the frame for your hand around them.
        void LayOutHand()
        {
            bool counts = NoteLooks.Current != NoteLook.Still;
            handPlate.gameObject.SetActive(counts);
            if (!counts) return;
            handShows = -1;
            handPlate.rectTransform.anchoredPosition = new Vector2(flipped ? width - HandWidth : 0f, 0f);
            handPlate.rectTransform.sizeDelta = new Vector2(HandWidth, ShownHeight);

            int most = 0;
            for (int row = 0; row < rows; row++) most = Math.Max(most, FretKeys.ColumnsFor(piece.level, row));
            keyPitch = Mathf.Min(MostKeyPitch, (HandWidth - 20f) / most);
            for (int row = 0; row < FretKeys.Rows; row++)
                for (int column = 0; column < FretKeys.Names[row].Length; column++)
                {
                    TMP_Text key = handKeys[row, column];
                    bool used = row < rows && column < FretKeys.ColumnsFor(piece.level, row);
                    key.gameObject.SetActive(used);
                    if (!used) continue;
                    key.rectTransform.anchoredPosition = new Vector2(10f + column * keyPitch, -LaneTop(row));
                    key.rectTransform.sizeDelta = new Vector2(keyPitch, laneHeight - 4f);
                    key.fontSize = keyPitch * 0.8f;
                }
            foreach (RectTransform frame in new[] { handFrame, nextFrame })
                frame.sizeDelta = new Vector2(Math.Min(NoteLooks.HandKeys, most) * keyPitch - 2f, rows * laneHeight - 8f);
        }

        void ShowHand(double now)
        {
            if (strums.Count == 0) return;
            int next = Array.BinarySearch(times, now);
            if (next < 0) next = ~next;
            next = Math.Min(next, strums.Count - 1);

            // It moves right after the last strum in the old place, so it's there in time for the next one.
            float at = strums[next].handAt;
            if (next > 0 && strums[next - 1].handAt != strums[next].handAt)
            {
                double room = Math.Min(SlideSeconds, (times[next] - times[next - 1]) * 0.6);
                float done = Mathf.Clamp01((float)((now - times[next - 1]) / room));
                at = Mathf.Lerp(strums[next - 1].handAt, strums[next].handAt, done * done * (3f - 2f * done));
            }
            handFrame.anchoredPosition = FramePlace(at);

            int move = next;
            while (move < strums.Count && strums[move].handAt == strums[next].handAt && times[move] < now + WarnSeconds) move++;
            bool warns = move < strums.Count && strums[move].handAt != strums[next].handAt && times[move] < now + WarnSeconds;
            nextFrame.gameObject.SetActive(warns);
            if (warns) nextFrame.anchoredPosition = FramePlace(strums[move].handAt);

            if (handShows == next) return;
            handShows = next;
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < FretKeys.ColumnsFor(piece.level, row); column++)
                {
                    Color color = NoteLooks.ColorOf(column, strums[next]);
                    bool reachable = NoteLooks.Covers(column, strums[next]) || (strums[next].hasOpen && column == 0);
                    color.a = reachable ? 1f : 0.3f;
                    handKeys[row, column].color = color;
                }
        }

        Vector2 FramePlace(float column) => new Vector2(11f + column * keyPitch, -(HandHeight + 2f));

        // ---------- ----------

        // When its trail ends.
        double EndOf(int index) => times[index] + piece.LengthOf(strums[index]);

        // Where on the screen a moment is, when it's now.
        float Place(double time, double now)
        {
            float x = stillSpan > 0.0 ? StillMargin + (float)(time - Math.Floor(time / stillSpan) * stillSpan) * speed : HandLineAt + (float)(time - now) * speed;
            return flipped ? width - x : x;
        }

        // When the notes stand still, the line eats the trail, and the note is gone soon after.
        void Consume(StrumView view, int index, double now)
        {
            float eaten = Mathf.Max(0f, (float)(now - times[index]) * speed), tail = TailOf(strums[index]);
            bool passed = now > times[index] + StillKeep;
            view.stem.gameObject.SetActive(!passed && strums[index].presses.Length > 1);
            for (int i = 0; i < strums[index].presses.Length; i++)
            {
                view.notes[i].box.gameObject.SetActive(!passed);
                view.notes[i].tail.gameObject.SetActive(tail > eaten);
                SetTail(view.notes[i], eaten, tail);
            }
        }

        void SetTail(NoteBox note, float from, float to)
        {
            RectTransform tail = note.tail.rectTransform;
            tail.anchoredPosition = new Vector2(flipped ? -to : from, tail.anchoredPosition.y);
            tail.sizeDelta = new Vector2(Mathf.Max(0f, to - from), TailHeight);
        }

        // Short notes have none.
        float TailOf(Strum strum) => (float)(piece.LengthOf(strum) * (strum.lengthSteps - 1) / strum.lengthSteps) * speed;

        // The bottom row of the keyboard is the bottom lane.
        float LaneTop(int row) => HandHeight + (rows - 1 - row) * laneHeight;

        void ShowBeats(double now, double keep, double ahead)
        {
            int used = 0;
            for (int m = piece.measures.IndexOf(piece.MeasureAt(now - keep)); m < piece.measures.Count && piece.measures[m].seconds <= now + ahead; m++)
                for (int beat = 0; beat < piece.measures[m].beats; beat++)
                {
                    double time = piece.measures[m].seconds + beat * piece.measures[m].steps * piece.measures[m].secondsPerStep / piece.measures[m].beats;
                    if (time >= now - keep && time <= now + ahead) ShowBeat(used++, Place(time, now), beat == 0);
                }
            for (; used < beatLines.Count; used++) beatLines[used].gameObject.SetActive(false);
        }

        void ShowBeat(int used, float x, bool first)
        {
            if (used == beatLines.Count)
            {
                beatLines.Add(Draw.NewImage("Beat", root, 0f, HandHeight, 2f, 10f, Color.white));
                beatLines[used].rectTransform.SetSiblingIndex(FretKeys.Rows); // behind the notes
            }
            Image image = beatLines[used];
            image.gameObject.SetActive(true);
            image.rectTransform.anchoredPosition = new Vector2(x, -HandHeight);
            image.rectTransform.sizeDelta = new Vector2(2f, rows * laneHeight);
            image.color = new Color(1f, 1f, 1f, first ? 0.35f : 0.1f);
        }

        // ---------- One strum ----------

        StrumView Fill(int index)
        {
            StrumView view = spare.Count > 0 ? spare.Pop() : Make();
            view.rect.gameObject.SetActive(true);
            Strum strum = strums[index];
            float tail = TailOf(strum);
            bool counts = NoteLooks.Current != NoteLook.Still;

            for (int i = 0; i < view.notes.Length; i++)
            {
                NoteBox note = view.notes[i];
                bool used = i < strum.presses.Length;
                note.box.gameObject.SetActive(used);
                note.tail.gameObject.SetActive(used && tail > 0f);
                if (!used) continue;
                Press press = strum.presses[i];
                float top = NoteTop(press.row);
                note.box.rectTransform.anchoredPosition = new Vector2(-noteWidth * 0.5f, -top);
                note.box.rectTransform.sizeDelta = new Vector2(noteWidth, noteHeight);
                note.tail.rectTransform.anchoredPosition = new Vector2(0f, -(top + (noteHeight - TailHeight) * 0.5f));
                SetTail(note, 0f, tail);
                note.key.text = press.open ? "" : FretKeys.Names[press.row][press.column].ToString();
                FitLetter(note.key);
                note.inside.gameObject.SetActive(press.open);
                note.inside.rectTransform.sizeDelta = new Vector2(noteWidth - 2f * OpenEdge, noteHeight - 2f * OpenEdge);
            }

            view.stem.gameObject.SetActive(strum.presses.Length > 1);
            if (strum.presses.Length > 1)
            {
                float top = LaneTop(strum.presses[strum.presses.Length - 1].row) + laneHeight * 0.5f, bottom = LaneTop(strum.LowestRow) + laneHeight * 0.5f;
                view.stem.rectTransform.anchoredPosition = new Vector2(-4f, -top);
                view.stem.rectTransform.sizeDelta = new Vector2(8f, bottom - top);
            }

            int slides = index > 0 ? strum.handAt - strums[index - 1].handAt : 0; // the hand next to the line
            bool moves = counts ? slides != 0 : strum.handMoved && index > 0;
            view.hand.gameObject.SetActive(moves);
            view.handLine.gameObject.SetActive(moves);
            if (moves)
            {
                view.hand.text = !counts ? $"HAND TO FRET {strum.hand}" : $"HAND {Math.Abs(slides)} {(slides > 0 ? "RIGHT" : "LEFT")}";
                view.handLine.rectTransform.anchoredPosition = new Vector2(-noteWidth * 0.5f - 6f, 0f);
                view.handLine.rectTransform.sizeDelta = new Vector2(3f, HandHeight + rows * laneHeight);
                view.hand.rectTransform.anchoredPosition = new Vector2(-noteWidth * 0.5f + 4f, -2f);
            }
            Colour(view, index);
            return view;
        }

        void Colour(StrumView view, int index)
        {
            Strum strum = strums[index];
            for (int i = 0; i < strum.presses.Length; i++)
            {
                Color color = NoteLooks.ColorOf(strum.presses[i], strum);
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
            view.handLine = Draw.NewImage("Hand Line", view.rect, 0f, 0f, 3f, 10f, Draw.Orange);
            view.hand = Draw.NewText("Hand", view.rect, 0f, 2f, 240f, HandHeight - 4f, 20f, TextAlignmentOptions.Left);
            view.hand.color = Draw.Orange;
            for (int i = 0; i < view.notes.Length; i++) // the tails first, so they're behind
                view.notes[i] = new NoteBox { tail = Draw.NewImage("Tail", view.rect, 0f, 0f, 10f, TailHeight, Color.white) };
            view.stem = Draw.NewImage("Stem", view.rect, 0f, 0f, 8f, 10f, new Color(0.86f, 0.83f, 0.76f, 0.7f));
            foreach (NoteBox note in view.notes)
            {
                note.box = Draw.NewImage("Note", view.rect, 0f, 0f, 10f, 10f, Color.white);
                note.inside = Draw.NewImage("Inside", note.box.transform, OpenEdge, OpenEdge, 10f, 10f, Empty);
                note.key = Draw.NewText("Key", note.box.transform, 0f, 1f, 10f, 10f, 30f, TextAlignmentOptions.Center);
                note.key.color = Draw.Ink;
            }
            return view;
        }

        void Free(StrumView view)
        {
            view.rect.gameObject.SetActive(false);
            spare.Push(view);
        }
    }

    public enum NoteLook
    {
        Still,    // the notes stand still, and every finger has its colour
        FromHand, // the notes move, and the colour says how far a key is from where your hand sits
        FromLast  // the notes move, and the colour says how far a key is from the last one you played
    }

    // What the colours of the notes mean, in the feed, in the tab and on the keyboard. dDd is trying out both
    // kinds of moving notes: know the colour, and you know how many keys away it is.
    //
    // Your hand covers four keys next to each other, one for each finger, on all the rows. The open strings (the
    // first key of a row) don't need a finger, like on a real guitar. On Easy only the empty boxes are open.
    public static class NoteLooks
    {
        public const int HandKeys = 4;
        const string Setting = "Note look";
        const int Count = 3;

        public static readonly Color Open = new Color(0.90f, 0.87f, 0.80f);

        // Remembered, and the same everywhere. It counts from the next NoteFeed.Load.
        public static NoteLook Current
        {
            get => (NoteLook)Mathf.Clamp(PlayerPrefs.GetInt(Setting, 0), 0, Count - 1);
            set => PlayerPrefs.SetInt(Setting, (int)value);
        }

        public static void Next() => Current = (NoteLook)(((int)Current + 1) % Count);

        public static string Name => Current == NoteLook.Still ? "Notes stay" : Current == NoteLook.FromHand ? "By hand" : "By last note";

        // The colour of a key when this strum is the next one.
        public static Color ColorOf(int column, Strum strum)
        {
            switch (Current)
            {
                case NoteLook.FromHand:
                    int finger = FingerFor(column, strum);
                    return finger < 0 ? Open : NoteFeed.KeyColor(finger);
                case NoteLook.FromLast:
                    int away = strum.keyBefore < 0 ? 0 : Math.Abs(column - strum.keyBefore);
                    return away == 0 ? Open : NoteFeed.KeyColor(away - 1);
                default:
                    return NoteFeed.KeyColor(column);
            }
        }

        public static Color ColorOf(Press press, Strum strum) => press.open ? Open : ColorOf(press.column, strum);

        // 0 is the first finger, -1 is an open string. A key the hand doesn't cover gets the nearest colour that's left over.
        static int FingerFor(int column, Strum strum)
        {
            if (strum.hasOpen && column == 0) return -1;
            int finger = column - strum.handAt;
            return finger >= 0 ? finger : HandKeys - 1 - finger;
        }

        public static bool Covers(int column, Strum strum) => column >= strum.handAt && column < strum.handAt + HandKeys;

        // Finds out where the hand sits for every strum. It stays where it is for as long as it can, and then
        // moves no further than it has to.
        public static void PlaceHand(List<Strum> strums, PlayLevel level)
        {
            bool hasOpen = level != PlayLevel.Easy;
            int first = hasOpen ? 1 : 0, at = -1;
            for (int i = 0; i < strums.Count; i++)
            {
                strums[i].hasOpen = hasOpen;
                strums[i].keyBefore = i == 0 ? -1 : !hasOpen && strums[i - 1].presses[0].open ? strums[i - 1].keyBefore : strums[i - 1].presses[0].column;
            }

            for (int i = 0; i < strums.Count;)
            {
                // As many strums as four keys can cover.
                int lowest = int.MaxValue, highest = -1, end = i;
                for (; end < strums.Count; end++)
                {
                    int low = lowest, high = highest;
                    foreach (Press press in strums[end].presses)
                    {
                        if (press.open || press.column < first) continue;
                        low = Math.Min(low, press.column);
                        high = Math.Max(high, press.column);
                    }
                    if (end > i && high - low >= HandKeys) break;
                    lowest = low;
                    highest = high;
                }

                if (highest < 0) at = Math.Max(at, first); // nothing but open strings
                else
                {
                    int leftmost = Math.Max(first, Math.Min(lowest, highest - HandKeys + 1));
                    at = at < 0 ? lowest : Math.Max(leftmost, Math.Min(at, lowest));
                }
                for (; i < end; i++) strums[i].handAt = at;
            }
        }
    }
}
