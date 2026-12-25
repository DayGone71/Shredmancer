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
    // FretKeys for what each level uses), the right hand picks.
    //   Up to Hard, Up and Down strum. Right held is a pinch harmonic, Left a natural one. The keypad's 0 is
    //            the palm mute.
    //   Expert   Every row has its own natural, strum and pinch key at the end (see FretKeys), Right Ctrl is
    //            the other stroke for alternate picking. Home and End are both the palm mute.
    // A harmonic sounds when you let go of both its keys together.
    //
    //   Space   start        F       riff          S   song          D   level       Page Up, Page Down   read on
    //   Esc     stop         P       which guitar  [ ] where to start in the song
    //   - =     speed        M       click         R   turn the feed round             T   key test
    // Those only work while you're not playing, since nearly every key is part of the guitar. The speed also
    // works while you play: it starts again from the top. On Expert that's only on the keypad's - and +.
    public class GuitarGame : MonoBehaviour
    {
        const int SpeedChange = 10, Slowest = 30, Fastest = 150; // percent
        const double DeadSeconds = 0.05;

        [SerializeField] Metronome metronome;
        [SerializeField] AmpSettings amp = new AmpSettings();
        [SerializeField] string firstRiff = "Black Gate";

        readonly List<InputAction> keys = new List<InputAction>();
        readonly List<KeyButton> buttons = new List<KeyButton>(), speedButtons = new List<KeyButton>();
        readonly HarmonicRelease harmonics = new HarmonicRelease();
        readonly bool[] naturalHeld = new bool[FretKeys.Rows], pinchHeld = new bool[FretKeys.Rows];

        StrumPlayer guitar;
        SongPlayer band; // the rest of the song
        SongPartPanel listPanel;
        NoteFeed feed;
        TabSheet tab;
        KeyboardPicture picture;
        TMP_Text title, about, verdict, why, stats, message, countIn;
        GameObject messagePlate;
        KeyButton levelButton, partButton, clickButton, flipButton, testButton;
        TMP_Text speedText, fromText;

        string playingName = "";
        Riff riff;               // one of these two is null
        Song song;
        SongTimeline songTimes;  // at the speed you're playing
        int track, fromSection;  // which guitar of the song, and where to start
        PlayLevel level = PlayLevel.Easy;
        int speed = 100;         // percent of how it was written

        PlayPiece piece;
        StrumJudge judge;        // null when you're not playing
        double startDspTime;
        int palms;               // how many palm mute keys are down
        int squeals, shownHand = -1, shownNext = -1;
        bool testing;

        bool Playing => judge != null;

        void Awake()
        {
            BuildScreen();
            guitar = new GameObject("Guitar", typeof(AudioSource)).AddComponent<StrumPlayer>();
            band = new GameObject("Band", typeof(AudioSource)).AddComponent<SongPlayer>();
            harmonics.Done += HarmonicDone;
            ListenToKeys();
        }

        void Start()
        {
            List<string> riffs = SongPartStorage.List();
            if (riffs.Count == 0) Say("<size=60%>There are no riffs yet. Write one first: F1, then Riffs.");
            else ChooseRiff(riffs.Contains(firstRiff) ? firstRiff : riffs[0]);
        }

        void OnEnable()
        {
            foreach (InputAction key in keys) key.Enable();
        }

        void OnDisable()
        {
            foreach (InputAction key in keys) key.Disable();
        }

        void OnDestroy()
        {
            foreach (InputAction key in keys) key.Dispose();
        }

        // ---------- The keys of the guitar ----------

        // Input actions carry the exact moment of each press, not just which frame it was in.
        void ListenToKeys()
        {
            for (int row = 0; row < FretKeys.Rows; row++)
                for (int column = 0; column < FretKeys.Names[row].Length; column++)
                {
                    int r = row, c = column;
                    Listen(char.ToLowerInvariant(FretKeys.Names[row][column]).ToString(), (down, time) => Fret(r, c, down, time));
                }

            for (int row = 0; row < FretKeys.Rows; row++)
            {
                int r = row;
                Listen(FretKeys.NaturalPaths[row], (down, time) => { if (Is(PlayLevel.Expert)) HoldHarmonic(Harmonic.Natural, r, "natural" + r, down, time); });
                Listen(FretKeys.PinchPaths[row], (down, time) => { if (Is(PlayLevel.Expert)) HoldHarmonic(Harmonic.Pinch, r, "pinch" + r, down, time); });
                Listen(FretKeys.StrumPaths[row], (down, time) => { if (Is(PlayLevel.Expert)) Pick(r, false, "strum" + r, down, time); });
            }
            Listen("rightCtrl", (down, time) => { if (Is(PlayLevel.Expert)) Pick(StrumJudge.AnyRow, true, "alternate", down, time); });

            Listen("upArrow", (down, time) => { if (!Is(PlayLevel.Expert)) Pick(StrumJudge.AnyRow, false, "up", down, time); });
            Listen("downArrow", (down, time) => { if (!Is(PlayLevel.Expert)) Pick(StrumJudge.AnyRow, false, "down", down, time); });
            Listen("leftArrow", (down, time) => { if (!Is(PlayLevel.Expert)) HoldHarmonic(Harmonic.Natural, 0, "natural", down, time); });
            Listen("rightArrow", (down, time) => { if (!Is(PlayLevel.Expert)) HoldHarmonic(Harmonic.Pinch, 0, "pinch", down, time); });

            Listen("numpad0", (down, time) => { if (!Is(PlayLevel.Expert)) Palm("keypad0", down); });
            Listen("home", (down, time) => { if (Is(PlayLevel.Expert)) Palm("home", down); });
            Listen("end", (down, time) => { if (Is(PlayLevel.Expert)) Palm("end", down); });
        }

        bool Is(PlayLevel wanted) => level == wanted;

        void Listen(string key, Action<bool, double> changed)
        {
            var action = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/" + key);
            action.performed += press => changed(true, press.time);
            action.canceled += release => changed(false, release.time);
            keys.Add(action);
        }

        void Fret(int row, int column, bool down, double time)
        {
            if (column >= FretKeys.ColumnsFor(level, row)) return; // not used on this level
            picture.HoldFret(row, column, down);
            judge?.SetFret(row, column, down, metronome.TimeOf(time));
        }

        void Palm(string key, bool down)
        {
            palms = Mathf.Max(0, palms + (down ? 1 : -1));
            picture.HoldOther(key, down);
        }

        void HoldHarmonic(Harmonic kind, int row, string key, bool down, double time)
        {
            (kind == Harmonic.Pinch ? pinchHeld : naturalHeld)[row] = down;
            picture.HoldOther(key, down);
            if (!down && Playing) harmonics.HarmonicReleased(kind, row, metronome.TimeOf(time));
        }

        void Pick(int row, bool isUp, string key, bool down, double time)
        {
            picture.HoldOther(key, down);
            if (!Playing) return;
            double now = metronome.TimeOf(time);
            if (down)
            {
                harmonics.Cancel(); // picking again ends the one before
                judge.Pick(row, isUp, now);
            }
            else harmonics.PickReleased(Is(PlayLevel.Expert) ? row : 0, now);
        }

        // ---------- What a strum does ----------

        void StrumJudged(Hit hit, int index, string reason)
        {
            feed.Mark(index, hit);
            verdict.text = hit == Hit.WrongKey ? "FUMBLED" : hit.ToString().ToUpperInvariant();
            verdict.color = hit == Hit.Locked ? new Color(1f, 0.80f, 0.32f) : hit == Hit.Steady ? Draw.Bone : hit == Hit.Early || hit == Hit.Late ? Draw.Orange : new Color(0.75f, 0.10f, 0.10f);
            why.text = reason;
            if (hit == Hit.Missed) return; // silence is how you hear it

            if (hit == Hit.WrongKey)
            {
                Strum closest = piece.strums[index >= 0 ? index : Mathf.Min(judge.Next, piece.strums.Count - 1)];
                guitar.Play(0.0, DeadSeconds, closest.strings, closest.pitches, Touch.Dead);
                return;
            }

            Strum strum = piece.strums[index];
            guitar.AmpOn = piece.MeasureOf(strum.step).amp;
            int row = Is(PlayLevel.Expert) ? strum.LowestRow : 0;
            Harmonic harmonic = pinchHeld[row] ? Harmonic.Pinch : naturalHeld[row] ? Harmonic.Natural : Harmonic.None;
            if (harmonic != Harmonic.None) harmonics.Begin(harmonic, row, index);
            Touch touch = palms > 0 ? Touch.Palm : Touch.Open;
            // A little early still sounds right on the beat. Late sounds right away.
            Sound(strum, harmonic != Harmonic.None ? Touch.Choked : touch);
            foreach (Moment extra in strum.extras) Sound(extra, touch); // the fast notes this level leaves out
        }

        void Sound(Moment moment, Touch touch) =>
            guitar.Play(startDspTime + piece.TimeOf(moment.step), piece.LengthOf(moment), moment.strings, moment.pitches, touch);

        void HarmonicDone(Harmonic kind, int index, double time, bool worked)
        {
            if (!Playing) return;
            string name = kind == Harmonic.Pinch ? "PINCH HARMONIC" : "NATURAL HARMONIC";
            why.text = worked ? name : "let go of both keys together";
            if (!worked) return;
            squeals++;

            Strum strum = piece.strums[index];
            var pitches = new int[strum.pitches.Length];
            for (int i = 0; i < pitches.Length; i++) pitches[i] = HarmonicPitch(kind, strum.strings[i], strum.pitches[i]);
            double left = piece.times[index] + piece.LengthOf(strum) - time;
            guitar.Play(0.0, Math.Max(0.5, left), strum.strings, pitches, Touch.Harmonic); // the next strum stops it
        }

        // Where a natural harmonic lives on a real string. Anywhere else it's an octave up, so it still sounds good.
        int HarmonicPitch(Harmonic kind, int s, int pitch)
        {
            if (kind == Harmonic.Pinch) return pitch + 24;
            int open = piece.tuning[s];
            switch (pitch - open)
            {
                case 12: return open + 12;
                case 7: return open + 19;
                case 5: return open + 24;
                default: return pitch + 12;
            }
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (GameMenu.IsOpen)
            {
                if (Playing) StopPlaying("<size=60%>Stopped. SPACE to go again");
                return;
            }
            ReadMenuKeys();
            if (piece == null) return;

            double now = Playing ? metronome.Now : -1.0;
            if (Playing)
            {
                judge.Advance(now);
                harmonics.Advance(now);
                PieceMeasure first = piece.measures[0];
                int beatsLeft = Mathf.CeilToInt((float)(-now * first.beats / (first.steps * first.secondsPerStep)));
                countIn.text = beatsLeft > 0 ? Mathf.Min(beatsLeft, Metronome.CountInBeats).ToString() : "";
                tab.Follow(Math.Max(0.0, now));
                ShowStats();
                if (judge.Finished && now > piece.length) Finish();
            }
            ShowHand();
            feed.Show(now);
        }

        void ShowHand()
        {
            if (piece.strums.Count == 0) return;
            int next = Playing ? Mathf.Min(judge.Next, piece.strums.Count - 1) : 0;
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
            judge = new StrumJudge(piece.strums, piece.times, level);
            judge.Judged += StrumJudged;
            // Whatever is already held counts.
            for (int row = 0; row < FretKeys.RowsFor(level); row++)
                for (int column = 0; column < FretKeys.ColumnsFor(level, row); column++)
                    if (keys[KeyIndex(row, column)].IsPressed()) judge.SetFret(row, column, true, double.NegativeInfinity);
            harmonics.Cancel();
            squeals = 0;
            verdict.text = why.text = "";
            Say("");
            guitar.Load(piece.tuning.Length, amp);

            PieceMeasure first = piece.measures[0];
            float bpm = (float)(60.0 * first.beats / (first.steps * first.secondsPerStep));
            if (song == null)
            {
                PieceMeasure last = piece.measures[piece.measures.Count - 1];
                startDspTime = metronome.Begin(bpm, 1, (last.firstStep + last.steps) / riff.stepsPerBeat, true);
                return;
            }
            startDspTime = metronome.Begin(bpm, 1, 0, true); // only the count-in: a song has drums
            band.PlayAt(startDspTime, songTimes.sections[fromSection].firstMeasure);
        }

        // The frets are the first keys in the list, row by row.
        static int KeyIndex(int row, int column)
        {
            for (int below = 0; below < row; below++) column += FretKeys.Names[below].Length;
            return column;
        }

        void StopPlaying(string text)
        {
            metronome.Silence();
            guitar.Stop();
            if (song != null) band.Stop();
            judge = null;
            harmonics.Cancel();
            verdict.text = why.text = countIn.text = "";
            Say(text);
            shownNext = -1;
            tab.Browse(0);
        }

        void Finish()
        {
            StrumJudge you = judge;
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
            List<int> guitars = GuitarsOf(loaded);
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

        // The guitars that play something, the one that plays most first.
        static List<int> GuitarsOf(Song song)
        {
            var guitars = new List<int>();
            var bars = new int[song.tracks.Count];
            for (int t = 0; t < bars.Length; t++)
            {
                if (song.tracks[t].instrument != Instruments.Guitar) continue;
                foreach (SongSection section in song.sections) bars[t] += section.bars[t].FindAll(bar => !bar.IsEmpty).Count;
                if (bars[t] > 0) guitars.Add(t);
            }
            guitars.Sort((a, b) => bars[a] != bars[b] ? bars[b].CompareTo(bars[a]) : a.CompareTo(b));
            return guitars;
        }

        void NextPart()
        {
            if (song == null) return;
            List<int> guitars = GuitarsOf(song);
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

        void SetLevel(PlayLevel wanted)
        {
            level = wanted;
            // The keys mean something else now, so forget the ones that are down.
            palms = 0;
            Array.Clear(naturalHeld, 0, naturalHeld.Length);
            Array.Clear(pinchHeld, 0, pinchHeld.Length);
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
            else if (riff != null) piece = PlayPiece.FromRiff(riff, level, speed / 100.0);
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
            testButton.SetOn(testing);
            picture.SetLevel(level);
        }

        void ShowStats()
        {
            stats.text = $"{WindmillRank.Name(judge.LockedShare, judge.Steadiness, judge.AllLocked)}\n<size=45%>{WindmillHud.Percent(judge.Steadiness)} steady, {WindmillHud.Percent(judge.LockedShare)} locked\n" +
                         $"Streak {judge.Streak}\nYou sit {Math.Abs(judge.Habit) * 1000.0:0} ms {(judge.Habit < 0 ? "ahead of" : "behind")} the click";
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

            feed = new NoteFeed(root, 60f, 106f, 1800f);
            float feedMiddle = 106f + NoteFeed.Height * 0.5f;
            messagePlate = Draw.NewImage("Message Plate", root, 460f, feedMiddle - 80f, 1000f, 160f, new Color(0.05f, 0.04f, 0.05f, 0.88f)).gameObject;
            message = Draw.NewText("Message", messagePlate.transform, 10f, 0f, 980f, 160f, 60f, TextAlignmentOptions.Center);
            message.color = Draw.Bone;
            countIn = Draw.NewText("Count In", root, 60f, feedMiddle - 70f, 270f, 140f, 110f, TextAlignmentOptions.Center);
            countIn.color = Draw.Orange;

            tab = new TabSheet(root, 60f, 106f + NoteFeed.Height + 8f, 1800f);
            picture = new KeyboardPicture(root, 80f, 752f);

            const float Right = 1130f;
            verdict = Draw.NewText("Verdict", root, Right, 752f, 380f, 54f, 42f, TextAlignmentOptions.Left);
            why = Draw.NewText("Why", root, Right, 806f, 400f, 32f, 21f, TextAlignmentOptions.Left);
            why.color = Draw.Bone;
            stats = Draw.NewText("Stats", root, 1540f, 748f, 320f, 170f, 50f, TextAlignmentOptions.TopLeft);
            stats.color = Draw.Bone;
            var settings = new ButtonGroup(root, buttons, Right, 936f, 730f, 3, 1, "SETTINGS");
            clickButton = settings.Add(Key.M, "M", "", WhenIdle(() => { metronome.ClickOn = !metronome.ClickOn; ShowSettings(); }));
            flipButton = settings.Add(Key.R, "R", "", WhenIdle(() => { feed.Flipped = !feed.Flipped; Changed(); }));
            testButton = settings.Add(Key.T, "T", "Key test", WhenIdle(() => SetTesting(true)));

            TMP_Text help = Draw.NewText("Help", root, 60f, 1042f, 1800f, 28f, 18f, TextAlignmentOptions.Left);
            help.color = Draw.Faint;
            help.text = "Esc: stop     Hold the letters, strum on the line     Harmonics: hold the harmonic key, strum, then let go of both together     F1: menu";

            listPanel = SongPartPanel.Create(transform);
        }
    }
}
