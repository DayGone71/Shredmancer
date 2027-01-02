using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Songs;
using Shredmancer.Tab;
using Shredmancer.Windmill;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Playing
{
    // Playing a riff or a guitar of a whole song yourself. The left hand holds the frets on the letters (see
    // FretKeys for what each level uses), the right hand picks. GuitarHands has all the keys of the guitar.
    //
    //   Space   start        F       riff          S   song          D   level       Page Up, Page Down   read on
    //   Esc     stop         P       which guitar  [ ] where to start in the song
    //   - =     speed        M       click         R   turn the feed round             T   key test
    //                                              N   what the notes look like (see NoteLook)
    // Tab swaps the two kinds of coloured moving notes while you play, to compare them.
    //   E       write the keys yourself (see ChartEditor)
    // Those only work while you're not playing, since nearly every key is part of the guitar. The speed also
    // works while you play: it starts again from the top. On Expert that's only on the keypad's - and +.
    public class GuitarGame : MonoBehaviour
    {
        const int SpeedChange = 10, Slowest = 30, Fastest = 150; // percent
        const float FeedTop = 106f, KeysTop = 752f;

        [SerializeField] Metronome metronome;
        [SerializeField] AmpSettings amp = new AmpSettings();
        [SerializeField] string firstRiff = "Black Gate";

        readonly List<KeyButton> buttons = new List<KeyButton>(), speedButtons = new List<KeyButton>();
        GuitarHands hands;
        SongPlayer band; // the rest of the song
        SongPartPanel listPanel;
        ChartEditor chartEditor;
        NoteFeed feed;
        TabSheet tab;
        KeyboardPicture picture;
        TMP_Text title, about, verdict, why, stats, message, countIn;
        GameObject messagePlate;
        RectTransform feedPlace, tabPlace;
        bool tabShown;
        KeyButton levelButton, partButton, clickButton, flipButton, lookButton, testButton;
        TMP_Text speedText, fromText;

        string playingName = "";
        Riff riff;               // one of these two is null
        Song song;
        SongTimeline songTimes;  // at the speed you're playing
        int track, fromSection;  // which guitar of the song, and where to start
        PlayLevel level = PlayLevel.Easy;
        int speed = 100;         // percent of how it was written

        PlayPiece piece;
        int shownHand = -1, shownNext = -1;
        bool testing;

        bool Playing => hands.Playing;

        void Awake()
        {
            BuildScreen();
            hands = new GuitarHands(metronome, new GameObject("Guitar", typeof(AudioSource)).AddComponent<StrumPlayer>());
            hands.FretMoved += (row, column, down) => picture.HoldFret(row, column, down);
            feed.Fretted = hands.Fretted;
            hands.OtherMoved += (key, down) => picture.HoldOther(key, down);
            hands.Judged += StrumJudged;
            hands.HarmonicDone += text => why.text = text;
            band = new GameObject("Band", typeof(AudioSource)).AddComponent<SongPlayer>();
        }

        void Start()
        {
            List<string> riffs = SongPartStorage.List();
            if (riffs.Count == 0) Say("<size=60%>There are no riffs yet. Write one first: F1, then Riffs.");
            else ChooseRiff(riffs.Contains(firstRiff) ? firstRiff : riffs[0]);
        }

        void OnEnable() => hands.Enable();

        void OnDisable() => hands.Disable();

        void OnDestroy() => hands.Dispose();

        bool Is(PlayLevel wanted) => level == wanted;

        // ---------- What a strum does ----------

        void StrumJudged(Hit hit, int index, string reason)
        {
            feed.Mark(index, hit);
            verdict.text = hit == Hit.WrongKey ? "FUMBLED" : hit.ToString().ToUpperInvariant();
            verdict.color = hit == Hit.Locked ? new Color(1f, 0.80f, 0.32f) : hit == Hit.Steady ? Draw.Bone : hit == Hit.Early || hit == Hit.Late ? Draw.Orange : new Color(0.75f, 0.10f, 0.10f);
            why.text = reason;
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (GameMenu.IsOpen)
            {
                if (Playing) StopPlaying("<size=60%>Stopped. SPACE to go again");
                return;
            }
            if (tabShown != TabSheet.Wanted) PlaceTab();
            ReadMenuKeys();
            if (piece == null) return;

            double now = Playing ? metronome.Now : -1.0;
            if (Playing)
            {
                hands.Advance(now);
                PieceMeasure first = piece.measures[0];
                int beatsLeft = Mathf.CeilToInt((float)(-now * first.beats / (first.steps * first.secondsPerStep)));
                countIn.text = beatsLeft > 0 ? Mathf.Min(beatsLeft, Metronome.CountInBeats).ToString() : "";
                tab.Follow(Math.Max(0.0, now));
                ShowStats();
                if (hands.Judge.Finished && now > piece.length) Finish();
            }
            ShowHand();
            feed.Show(now);
        }

        void ShowHand()
        {
            if (piece.strums.Count == 0) return;
            int next = Playing ? Mathf.Min(hands.Judge.Next, piece.strums.Count - 1) : 0;
            if (next == shownNext) return;
            shownNext = next;
            Strum strum = piece.strums[next];
            picture.SetNext(strum);
            if (strum.hand == shownHand) return;
            shownHand = strum.hand;
            picture.SetHand(shownHand);
        }

        void ReadMenuKeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (listPanel.IsOpen)
            {
                listPanel.HandleKeys(kb);
                return;
            }
            if (testing)
            {
                if (kb.escapeKey.wasPressedThisFrame) SetTesting(false);
                return;
            }
            if (Playing)
            {
                if (kb.tabKey.wasPressedThisFrame) SwapColours();
                if (kb.escapeKey.wasPressedThisFrame) StopPlaying("<size=60%>Stopped. SPACE to go again");
                else if (!Is(PlayLevel.Expert)) KeyButton.HandleKeys(kb, speedButtons);
                else if (kb.numpadMinusKey.wasPressedThisFrame) TurnSpeed(-1);
                else if (kb.numpadPlusKey.wasPressedThisFrame) TurnSpeed(1);
                return;
            }
            if (KeyButton.HandleKeys(kb, buttons) || KeyButton.HandleKeys(kb, speedButtons)) return;
            if (kb.pageUpKey.wasPressedThisFrame) tab.Browse(-1);
            if (kb.pageDownKey.wasPressedThisFrame) tab.Browse(1);
        }

        // ---------- A round ----------

        // Clicking a button while you play does nothing: stop first.
        Action WhenIdle(Action action) => () =>
        {
            if (!Playing && !testing && !listPanel.IsOpen) action();
        };

        void StartPlaying()
        {
            if (piece == null || piece.strums.Count == 0) return;
            LoadPiece();
            hands.Begin(piece, amp);
            verdict.text = why.text = "";
            Say("");

            PieceMeasure first = piece.measures[0];
            float bpm = (float)(60.0 * first.beats / (first.steps * first.secondsPerStep));
            if (song == null)
            {
                PieceMeasure last = piece.measures[piece.measures.Count - 1];
                hands.StartsAt(metronome.Begin(bpm, 1, (last.firstStep + last.steps) / riff.stepsPerBeat, true));
                return;
            }
            double start = metronome.Begin(bpm, 1, 0, true); // only the count-in: a song has drums
            hands.StartsAt(start);
            band.PlayAt(start, songTimes.sections[fromSection].firstMeasure);
        }

        void StopPlaying(string text)
        {
            metronome.Silence();
            hands.Stop();
            if (song != null) band.Stop();
            verdict.text = why.text = countIn.text = "";
            Say(text);
            shownNext = -1;
            tab.Browse(0);
        }

        void Finish()
        {
            StrumJudge you = hands.Judge;
            int squeals = hands.Harmonics;
            string rank = WindmillRank.Name(you.LockedShare, you.Steadiness, you.AllLocked);
            string atSpeed = speed == 100 ? "" : $" at {speed}% speed";
            string harmonicsPulled = squeals == 0 ? "" : squeals == 1 ? ", 1 harmonic" : $", {squeals} harmonics";
            string advice = speed < 100 && you.Steadiness >= 0.85f ? "That's solid. Turn the speed up a notch." : you.Steadiness < 0.5f && speed > Slowest ? "Try it slower first." : "";
            StopPlaying($"Rank {rank}{atSpeed}\n<size=45%>{WindmillHud.Percent(you.Steadiness)} steady, {WindmillHud.Percent(you.LockedShare)} locked, best streak {you.BestStreak}{harmonicsPulled}\n{advice}   SPACE to go again");
        }

        // ---------- What to play ----------

        void AskForRiff() => listPanel.AskWhichRiff(riff == null ? "" : playingName, ChooseRiff);

        void AskForSong() => listPanel.AskFromList("SONGS", SongStorage.List(), song == null ? "" : playingName, ChooseSong);

        void ChooseRiff(string name) => Open(name, () =>
        {
            Riff loaded = SongPartStorage.Load(name);
            song = null;
            riff = loaded;
        });

        void ChooseSong(string name) => Open(name, () =>
        {
            Song loaded = SongStorage.Load(name, new List<string>());
            List<int> guitars = loaded.TracksPlaying(Instruments.Guitar);
            if (guitars.Count == 0) throw new FormatException("there's no guitar in it yet");
            song = loaded;
            riff = null;
            track = guitars[0];
            fromSection = 0;
        });

        void Open(string name, Action load)
        {
            try
            {
                load();
            }
            catch (Exception e) // the file is damaged or gone, so keep what we had
            {
                Debug.LogWarning($"[Guitar] Couldn't open \"{name}\": {e.Message}");
                Say($"<size=50%>Couldn't open \"{name}\": {e.Message}");
                return;
            }
            playingName = name;
            speed = 100;
            Changed();
        }

        // Writing the keys yourself. It's there instead of this screen, until you come back to play them.
        void EditChart()
        {
            if (piece == null) return;
            if (chartEditor == null) chartEditor = ChartEditor.Create(amp);
            gameObject.SetActive(false);
            if (song != null) chartEditor.OpenSong(song, track, fromSection, level, BackFromEditor);
            else chartEditor.OpenRiff(playingName, riff, level, BackFromEditor);
        }

        void BackFromEditor(PlayLevel wanted)
        {
            gameObject.SetActive(true);
            SetLevel(wanted);
        }

        void NextPart()
        {
            if (song == null) return;
            List<int> guitars = song.TracksPlaying(Instruments.Guitar);
            track = guitars[(guitars.IndexOf(track) + 1) % guitars.Count];
            Changed();
        }

        void TurnFrom(int by)
        {
            if (song == null) return;
            fromSection = (fromSection + by + song.sections.Count) % song.sections.Count;
            Changed();
        }

        void TurnSpeed(int by)
        {
            if (piece == null || testing || listPanel.IsOpen) return;
            int wanted = Mathf.Clamp(speed + by * SpeedChange, Slowest, Fastest);
            if (wanted == speed) return;
            bool wasPlaying = Playing;
            if (wasPlaying) StopPlaying("");
            speed = wanted;
            Changed();
            if (wasPlaying) StartPlaying(); // from the top, with a new count-in
        }

        void SwapColours()
        {
            if (NoteLooks.Current == NoteLook.Still) return;
            NoteLooks.Current = NoteLooks.Current == NoteLook.FromHand ? NoteLook.FromLast : NoteLook.FromHand;
            feed.Recolour();
            tab.Recolour();
            shownNext = -1; // the keyboard too
            ShowSettings();
        }

        void SetLevel(PlayLevel wanted)
        {
            level = wanted;
            hands.SetLevel(level);
            picture.LetGo();
            Changed();
        }

        void Changed()
        {
            LoadPiece();
            Say(piece == null ? "" : piece.strums.Count == 0 ? "<size=60%>There's nothing to play here" : "<size=70%>SPACE to play");
            stats.text = "";
            ShowSettings();
        }

        void LoadPiece()
        {
            if (song != null)
            {
                Song atSpeed = song.Copy();
                foreach (SongSection section in atSpeed.sections) section.tempo = Mathf.Max(1, Mathf.RoundToInt(section.tempo * speed / 100f));
                band.Load(atSpeed, amp);
                for (int t = 0; t < atSpeed.tracks.Count; t++) band.SetMuted(t, t == track); // that one is you
                songTimes = band.Timeline;
                piece = PlayPiece.FromSong(song, songTimes, track, level, fromSection);
            }
            else if (riff != null) piece = PlayPiece.FromRiff(riff, level, speed / 100.0, playingName);
            else return;
            feed.Load(piece);
            tab.Load(piece);
            shownNext = shownHand = -1;
        }

        // Turns the other keys off, so you can press everything and see what arrives.
        void SetTesting(bool on)
        {
            testing = on;
            picture.ForgetMost();
            Say("<size=50%>KEY TEST: hold the biggest grips you can think of.\nEvery key should light up. ESC when you're done");
            if (!on) Changed();
            ShowSettings();
        }

        // ---------- What it looks like ----------

        // Over the feed. Empty takes it away.
        void Say(string text)
        {
            message.text = text;
            messagePlate.SetActive(text != "");
        }

        void ShowSettings()
        {
            title.text = playingName;
            int written = song != null ? song.sections[fromSection].tempo : riff != null ? riff.tempo : 0;
            string now = $"{Mathf.RoundToInt(written * speed / 100f)} bpm{(speed == 100 ? "" : $" (written at {written})")}";
            about.text = song == null ? $"Riff, {now}" : $"{song.tracks[track].name}, from {PlayPiece.SectionName(songTimes, fromSection)}, {now}";
            speedText.text = $"Speed {speed}%";
            speedText.color = speed == 100 ? Draw.Bone : Draw.Orange;
            levelButton.SetLabel(level.ToString());
            partButton.SetLabel(song == null ? "Which guitar" : song.tracks[track].name);
            partButton.SetUsable(song != null);
            fromText.text = song == null ? "From" : $"From {fromSection + 1} of {song.sections.Count}";
            fromText.color = song == null ? Draw.Faint : Draw.Bone;
            clickButton.SetLabel(metronome.ClickOn ? "Click on" : "Click off");
            flipButton.SetLabel(feed.Flipped ? "Right to left" : "Left to right");
            lookButton.SetLabel(NoteLooks.Name);
            testButton.SetOn(testing);
            picture.SetLevel(level);
        }

        void ShowStats()
        {
            stats.text = $"{WindmillRank.Name(hands.Judge.LockedShare, hands.Judge.Steadiness, hands.Judge.AllLocked)}\n<size=45%>{WindmillHud.Percent(hands.Judge.Steadiness)} steady, {WindmillHud.Percent(hands.Judge.LockedShare)} locked\n" +
                         $"Streak {hands.Judge.Streak}\nYou sit {Math.Abs(hands.Judge.Habit) * 1000.0:0} ms {(hands.Judge.Habit < 0 ? "ahead of" : "behind")} the click";
        }

        // Without tablature the notes are in the middle of the room it leaves.
        void PlaceTab()
        {
            tabShown = TabSheet.Wanted;
            tabPlace.gameObject.SetActive(tabShown);
            feedPlace.anchoredPosition = new Vector2(0f, tabShown ? 0f : -(KeysTop - FeedTop - NoteFeed.Height) * 0.5f);
        }

        void BuildScreen()
        {
            RectTransform root = Draw.NewScreen("Screen", transform);
            title = Draw.ShrinkToFit(Draw.NewText("Title", root, 60f, 14f, 400f, 50f, 38f, TextAlignmentOptions.Left), 20f);
            title.color = Draw.Orange;
            about = Draw.ShrinkToFit(Draw.NewText("About", root, 60f, 66f, 400f, 30f, 20f, TextAlignmentOptions.Left), 12f);
            about.color = Draw.Bone;

            var play = new ButtonGroup(root, buttons, 480f, 14f, 1090f, 6, 1, "PLAY");
            play.Add(Key.Space, "Space", "Play", WhenIdle(StartPlaying)).SetOn(true);
            play.Add(Key.F, "F", "Riff", WhenIdle(AskForRiff));
            play.Add(Key.S, "S", "Song", WhenIdle(AskForSong));
            levelButton = play.Add(Key.D, "D", "", WhenIdle(() => SetLevel((PlayLevel)(((int)level + 1) % 4))));
            partButton = play.Add(Key.P, "P", "", WhenIdle(NextPart));
            fromText = Draw.ShrinkToFit(play.AddDial(Key.LeftBracket, "[", Key.RightBracket, "]", by => WhenIdle(() => TurnFrom(by))()), 11f);
            var practice = new ButtonGroup(root, speedButtons, 1580f, 14f, 280f, 1, 1, "PRACTICE SPEED");
            speedText = practice.AddDial(Key.Minus, "-", Key.Equals, "=", TurnSpeed, Key.NumpadMinus, Key.NumpadPlus);
            speedText.fontSize = 24f;

            tabPlace = Draw.NewRect("Tab Place", root, 0f, 0f, 1920f, 1080f);
            feedPlace = Draw.NewRect("Feed Place", root, 0f, 0f, 1920f, 1080f);
            feed = new NoteFeed(feedPlace, 60f, FeedTop, 1800f);
            float feedMiddle = FeedTop + NoteFeed.Height * 0.5f;
            messagePlate = Draw.NewImage("Message Plate", feedPlace, 460f, feedMiddle - 80f, 1000f, 160f, new Color(0.05f, 0.04f, 0.05f, 0.88f)).gameObject;
            message = Draw.NewText("Message", messagePlate.transform, 10f, 0f, 980f, 160f, 60f, TextAlignmentOptions.Center);
            message.color = Draw.Bone;
            countIn = Draw.NewText("Count In", feedPlace, 1590f, feedMiddle - 70f, 270f, 140f, 110f, TextAlignmentOptions.Center);
            countIn.color = Draw.Orange;

            tab = new TabSheet(tabPlace, 60f, FeedTop + NoteFeed.Height + 8f, 1800f);
            picture = new KeyboardPicture(root, 80f, KeysTop);
            PlaceTab();

            const float Right = 1130f;
            verdict = Draw.NewText("Verdict", root, Right, 752f, 380f, 54f, 42f, TextAlignmentOptions.Left);
            why = Draw.NewText("Why", root, Right, 806f, 400f, 32f, 21f, TextAlignmentOptions.Left);
            why.color = Draw.Bone;
            stats = Draw.NewText("Stats", root, 1540f, 748f, 320f, 170f, 50f, TextAlignmentOptions.TopLeft);
            stats.color = Draw.Bone;
            var settings = new ButtonGroup(root, buttons, Right, 936f, 730f, 5, 1, "CHART AND SETTINGS");
            settings.Add(Key.E, "E", "Edit chart", WhenIdle(EditChart));
            clickButton = settings.Add(Key.M, "M", "", WhenIdle(() => { metronome.ClickOn = !metronome.ClickOn; ShowSettings(); }));
            flipButton = settings.Add(Key.R, "R", "", WhenIdle(() => { feed.Flipped = !feed.Flipped; Changed(); }));
            lookButton = settings.Add(Key.N, "N", "", WhenIdle(() => { NoteLooks.Next(); Changed(); }));
            testButton = settings.Add(Key.T, "T", "Key test", WhenIdle(() => SetTesting(true)));

            TMP_Text help = Draw.NewText("Help", root, 60f, 1042f, 1800f, 28f, 18f, TextAlignmentOptions.Left);
            help.color = Draw.Faint;
            help.text = "Esc: stop     Hold the letters, strum when a note is in the box     Empty note: just strum     Tab: swap moving colors     Harmonics: hold the harmonic key, strum, let go of both together     F1: menu";

            listPanel = SongPartPanel.Create(transform);
        }
    }
}
