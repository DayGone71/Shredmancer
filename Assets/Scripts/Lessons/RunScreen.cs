using Shredmancer.Controls;
using Shredmancer.Playing;
using Shredmancer.Songs;
using Shredmancer.Windmill;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shredmancer.Lessons
{
    // What you see while you play in a lesson or at home: the notes, and the keys under them. The top of the
    // screen stays free, because that's where the teacher is.
    public class RunScreen
    {
        const float Margin = 60f, Width = 1800f, KeysTop = 800f; // the keyboard's lowest rows end just above the bottom

        readonly GameObject canvas;
        readonly RectTransform feedPlace;
        readonly NoteFeed feed;
        readonly TMP_Text title, about, verdict, why, countIn;
        PlayPiece piece;
        float verdictLeft;
        int next = -1;

        public KeyboardPicture Keys { get; }
        public System.Func<int, int> Fretted { set => feed.Fretted = value; }

        public RunScreen(Transform parent)
        {
            canvas = new GameObject("Run Screen", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(parent, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 6;
            MusicScreens.FitCanvas(canvas.GetComponent<CanvasScaler>());
            RectTransform root = Draw.NewScreen("Screen", canvas.transform);

            feedPlace = Draw.NewRect("Feed Place", root, Margin, 0f, Width, NoteFeed.Height);
            feed = new NoteFeed(feedPlace, 0f, 0f, Width);
            Draw.NewImage("Keys Back", root, Margin, KeysTop + 100f, 1200f, 176f, new Color(0.03f, 0.02f, 0.03f, 0.75f));
            Keys = new KeyboardPicture(root, Margin + 20f, KeysTop);

            Image plate = Draw.NewImage("Title Back", root, Margin, 24f, 640f, 92f, new Color(0.03f, 0.02f, 0.03f, 0.75f));
            title = Draw.ShrinkToFit(Draw.NewText("Title", plate.transform, 20f, 6f, 600f, 46f, 34f, TextAlignmentOptions.Left), 18f);
            title.color = Draw.Orange;
            about = Draw.ShrinkToFit(Draw.NewText("About", plate.transform, 20f, 52f, 600f, 30f, 22f, TextAlignmentOptions.Left), 12f);
            about.color = Draw.Bone;

            verdict = Draw.NewText("Verdict", root, 1300f, 912f, 560f, 60f, 46f, TextAlignmentOptions.Center);
            why = Draw.NewText("Why", root, 1300f, 972f, 560f, 32f, 21f, TextAlignmentOptions.Center);
            why.color = Draw.Bone;
            countIn = Draw.NewText("Count In", root, 760f, 200f, 400f, 220f, 180f, TextAlignmentOptions.Center);
            countIn.color = Draw.Orange;
            canvas.SetActive(false);
        }

        public void Open(PlayPiece newPiece, PlayLevel level, string text, RunKind kind)
        {
            piece = newPiece;
            canvas.SetActive(true);
            title.text = text;
            about.text = kind == RunKind.Watch ? "Watch the keys. Hands off.     Esc: stop"
                       : kind == RunKind.Together ? "Both of you. Hold the letter, strum with Down. Empty box: just strum.     Esc: stop"
                       : "Just you. Hold the letter, strum with Down. Empty box: just strum.     Esc: stop";
            if (level == PlayLevel.Expert) about.text = about.text.Replace("strum with Down", "pick at the end of the row");
            feed.Load(piece);
            feed.HideSpareLanes();
            feed.Show(-1.0);
            // Rows this level doesn't use leave room, so the notes sit right above the highest row it does.
            float rowsTop = KeysTop + (FretKeys.Rows - FretKeys.RowsFor(level)) * 53f;
            feedPlace.anchoredPosition = new Vector2(Margin, -(rowsTop - 14f - feed.ShownHeight));
            Keys.SetLevel(level);
            Keys.LetGo();
            next = -1;
            verdict.text = why.text = countIn.text = "";
            ShowNext(0);
        }

        public void Close() => canvas.SetActive(false);

        public void Follow(double now, int nextStrum)
        {
            PieceMeasure first = piece.measures[0];
            int beatsLeft = Mathf.CeilToInt((float)(-now * first.beats / (first.steps * first.secondsPerStep)));
            countIn.text = beatsLeft > 0 ? Mathf.Min(beatsLeft, Metronome.CountInBeats).ToString() : "";
            feed.Show(now);
            ShowNext(nextStrum);
            verdictLeft -= Time.deltaTime;
            verdict.alpha = why.alpha = Mathf.Clamp01(verdictLeft * 3f);
        }

        void ShowNext(int index)
        {
            index = Mathf.Min(index, piece.strums.Count - 1);
            if (index == next) return;
            next = index;
            Keys.SetNext(piece.strums[index]);
            Keys.SetHand(piece.strums[index].hand);
        }

        public void Watched(int index) => feed.Mark(index, Hit.Locked);

        public void Mark(Hit hit, int index, string reason)
        {
            feed.Mark(index, hit);
            verdict.text = hit == Hit.WrongKey ? "FUMBLED" : hit.ToString().ToUpperInvariant();
            verdict.color = hit == Hit.Locked ? new Color(1f, 0.80f, 0.32f) : hit == Hit.Steady ? Draw.Bone : hit == Hit.Early || hit == Hit.Late ? Draw.Orange : new Color(0.85f, 0.14f, 0.12f);
            Explain(reason);
        }

        public void Explain(string text)
        {
            why.text = text;
            verdictLeft = 1.2f;
        }
    }
}
