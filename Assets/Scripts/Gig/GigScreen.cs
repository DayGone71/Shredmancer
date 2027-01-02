using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Playing;
using Shredmancer.Songs;
using Shredmancer.Windmill;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Gig
{
    public enum TabView { Both, KeysOnly, TabOnly }

    // Everything on the glass between you and the crowd: the see-through tab at the bottom, how you're doing at the
    // top, and what to choose before you start.
    public class GigScreen
    {
        const float Width = 1800f, Margin = 60f, Bottom = 1062f;
        const float TabScale = 0.8f, SeeThrough = 0.82f, WordsHeight = 60f;

        readonly GameObject canvas, plate;
        readonly List<KeyButton> buttons = new List<KeyButton>();
        readonly RectTransform feedPlace, tabPlace;
        readonly Image tabBack, roomBar;
        readonly NoteFeed feed;
        readonly TabSheet tab;
        readonly KeyButton level, guitar, view, hands, click;
        readonly GameObject choices, room;
        readonly TMP_Text title, message, verdict, why, stats, countIn, roomText, words;
        PlayPiece piece;
        TabView wantedView;
        bool tabAllowed; // see TabSheet.Wanted
        float verdictLeft;

        // What the buttons do. They only work while Choosing.
        public GigScreen(Transform parent, System.Action play, System.Action nextLevel, System.Action nextGuitar, System.Action nextView, System.Action switchHands, System.Action switchClick = null)
        {
            canvas = new GameObject("Gig Screen", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(parent, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 10;
            MusicScreens.FitCanvas(canvas.GetComponent<CanvasScaler>());
            RectTransform root = Draw.NewScreen("Screen", canvas.transform);

            tabPlace = Draw.NewRect("Tab Place", root, Margin, 0f, Width, TabSheet.Height * TabScale);
            tabPlace.gameObject.AddComponent<CanvasGroup>().alpha = SeeThrough;
            tabBack = Draw.NewImage("Tab Back", tabPlace, 0f, 0f, Width, TabSheet.Height * TabScale - 4f, new Color(0.03f, 0.02f, 0.03f, 0.55f));
            RectTransform smaller = Draw.NewRect("Smaller", tabPlace, 0f, 0f, Width / TabScale, TabSheet.Height);
            smaller.localScale = Vector3.one * TabScale;
            tab = new TabSheet(smaller, 0f, 0f, Width / TabScale);
            feedPlace = Draw.NewRect("Feed Place", root, Margin, 0f, Width, NoteFeed.Height);
            feedPlace.gameObject.AddComponent<CanvasGroup>().alpha = SeeThrough;
            feed = new NoteFeed(feedPlace, 0f, 0f, Width);

            countIn = Draw.NewText("Count In", root, 760f, 300f, 400f, 220f, 180f, TextAlignmentOptions.Center);
            countIn.color = Draw.Orange;
            verdict = Draw.NewText("Verdict", root, 660f, 24f, 600f, 60f, 46f, TextAlignmentOptions.Center);
            why = Draw.NewText("Why", root, 660f, 84f, 600f, 32f, 21f, TextAlignmentOptions.Center);
            why.color = Draw.Bone;
            stats = Draw.NewText("Stats", root, Margin, 24f, 520f, 120f, 54f, TextAlignmentOptions.TopLeft);
            stats.color = Draw.Bone;

            room = Draw.NewRect("Room", root, 1460f, 24f, 400f, 60f).gameObject;
            roomText = Draw.NewText("Room Text", room.transform, 0f, 0f, 400f, 30f, 22f, TextAlignmentOptions.Right);
            roomText.color = Draw.Bone;
            Draw.NewImage("Room Back", room.transform, 0f, 36f, 400f, 12f, new Color(0f, 0f, 0f, 0.55f));
            roomBar = Draw.NewImage("Room Bar", room.transform, 0f, 36f, 400f, 12f, Draw.Orange);

            words = Draw.ShrinkToFit(Draw.NewText("Words", root, Margin, 0f, Width, WordsHeight, 44f, TextAlignmentOptions.Center), 24f);
            words.color = Draw.Bone;

            plate = Draw.NewImage("Plate", root, 410f, 80f, 1100f, 420f, new Color(0.05f, 0.04f, 0.05f, 0.86f)).gameObject;
            title = Draw.ShrinkToFit(Draw.NewText("Title", plate.transform, 30f, 14f, 1040f, 80f, 60f, TextAlignmentOptions.Center), 24f);
            title.color = Draw.Orange;
            message = Draw.NewText("Message", plate.transform, 30f, 100f, 1040f, 214f, 28f, TextAlignmentOptions.Center);
            message.color = Draw.Bone;
            choices = Draw.NewRect("Choices", plate.transform, 0f, 324f, 1100f, 80f).gameObject;
            var group = new ButtonGroup(choices.transform, buttons, 30f, 0f, 1040f, switchClick == null ? 5 : 6, 1, "BEFORE YOU GO ON");
            group.Add(Key.Space, "Space", "Play", play).SetOn(true);
            level = group.Add(Key.D, "D", "", nextLevel);
            guitar = group.Add(Key.P, "P", "", nextGuitar);
            view = group.Add(Key.T, "T", "", nextView);
            hands = group.Add(Key.A, "A", "", switchHands);
            if (switchClick != null) click = group.Add(Key.M, "M", "", switchClick);
            canvas.SetActive(false);
        }

        // Which key you're fretting on a row, see NoteFeed.
        public System.Func<int, int> Fretted { set => feed.Fretted = value; }

        public void Open() => canvas.SetActive(true);
        public void Close() => canvas.SetActive(false);

        public void HandleKeys(Keyboard kb)
        {
            if (piece != null && tabAllowed != TabSheet.Wanted) Arrange();
            KeyButton.HandleKeys(kb, buttons);
        }

        // ---------- Before and after ----------

        public void Ask(string name, string text)
        {
            plate.SetActive(true);
            title.text = name;
            message.text = text;
            verdict.text = why.text = countIn.text = stats.text = words.text = "";
            room.SetActive(false);
        }

        public void ShowChoices(PlayLevel playLevel, string guitarName, bool moreGuitars, TabView tabView, bool byThemselves)
        {
            level.SetLabel(playLevel.ToString());
            guitar.SetLabel(guitarName);
            guitar.SetUsable(moreGuitars);
            wantedView = tabView;
            ShowView();
            hands.SetLabel(byThemselves ? "Autopilot" : "By hand");
            hands.SetOn(byThemselves);
        }

        // Only where there's a metronome.
        public void ShowClick(bool on, bool usable)
        {
            click.SetLabel(on ? "Metronome" : "No click");
            click.SetOn(on);
            click.SetUsable(usable);
        }

        public void Load(PlayPiece newPiece, TabView tabView)
        {
            piece = newPiece;
            feed.Load(piece);
            feed.HideSpareLanes();
            tab.Load(piece);
            feed.Show(-1.0);
            wantedView = tabView;
            Arrange();
        }

        // Without tablature there's nothing to choose. It's turned on in the menu.
        void ShowView()
        {
            view.SetLabel(!TabSheet.Wanted ? "No tab" : wantedView == TabView.Both ? "Keys and tab" : wantedView == TabView.KeysOnly ? "Keys only" : "Tab only");
            view.SetUsable(TabSheet.Wanted);
        }

        void Arrange()
        {
            tabAllowed = TabSheet.Wanted;
            ShowView();
            bool showFeed = !tabAllowed || wantedView != TabView.TabOnly, showTab = tabAllowed && wantedView != TabView.KeysOnly;
            feedPlace.gameObject.SetActive(showFeed);
            tabPlace.gameObject.SetActive(showTab);
            float y = Bottom;
            if (showFeed) feedPlace.anchoredPosition = new Vector2(Margin, -(y -= feed.ShownHeight));
            if (showTab) tabPlace.anchoredPosition = new Vector2(Margin, -(y -= TabSheet.Height * TabScale + (showFeed ? 6f : 0f)));
            words.rectTransform.anchoredPosition = new Vector2(Margin, -(y - WordsHeight - 10f));
        }

        // ---------- While you play ----------

        public void Begin(bool hasCrowd)
        {
            plate.SetActive(false);
            verdict.text = why.text = "";
            room.SetActive(hasCrowd);
        }

        public void Follow(double now)
        {
            if (tabAllowed != TabSheet.Wanted) Arrange();
            PieceMeasure first = piece.measures[0];
            int beatsLeft = Mathf.CeilToInt((float)(-now / first.secondsPerBeat));
            countIn.text = beatsLeft > 0 ? Mathf.Min(beatsLeft, Metronome.CountInBeats).ToString() : "";
            if (tabPlace.gameObject.activeSelf) tab.Follow(System.Math.Max(0.0, System.Math.Min(now, piece.length - 0.001)));
            if (feedPlace.gameObject.activeSelf) feed.Show(now);

            verdictLeft -= Time.deltaTime;
            verdict.alpha = why.alpha = Mathf.Clamp01(verdictLeft * 3f);
        }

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

        // What the singer sings, above the tab.
        public void ShowWords(string line)
        {
            if (words.text != line) words.text = line;
        }

        public void ShowStats(StrumJudge you) =>
            stats.text = you == null ? "<size=45%>Autopilot" : $"{WindmillRank.Name(you.LockedShare, you.Steadiness, you.AllLocked)}\n<size=45%>Streak {you.Streak}";

        public void ShowRoom(float howMuch, string who = "THE ROOM")
        {
            roomText.text = who + "   " + WindmillHud.Percent(howMuch);
            roomBar.rectTransform.sizeDelta = new Vector2(400f * Mathf.Clamp01(howMuch), 12f);
        }
    }
}
