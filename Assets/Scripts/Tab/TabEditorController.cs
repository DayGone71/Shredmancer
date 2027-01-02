using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Gear;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Tab
{
    // Owns the riff and the cursor, turns key presses into edits,
    // and tells the grid and the readout to redraw.
    //
    // Keys (Guitar Pro style):
    //   Arrows      move the cursor
    //   0-9         type a fret (1 then 2 quickly = 12, up to the guitar's last fret)
    //   Delete/Bksp clear this cell (rest on this string)
    //   All the other keys have a button, see BuildButtons.
    //   Esc         back to your song, or to the place you came from
    //
    // The Composer is the other screen in this scene. MusicScreens switches between the two.
    public class TabEditorController : MonoBehaviour
    {
        [SerializeField] TabGridView gridView;
        [SerializeField] TMP_Text readout;
        [Tooltip("The guitarist next to the tab. The editor also works without one.")]
        [SerializeField] TabStage stage;
        [SerializeField, Min(1)] int measures = 2;
        [Tooltip("How many frets there are when no guitarist is on stage. Otherwise their guitar decides.")]
        [SerializeField, Range(12, 36)] int fretCount = Riff.DefaultMaxFret;
        [SerializeField, Range(Riff.MinTempo, Riff.MaxTempo)] int tempo = 120;
        [Tooltip("The amp's knobs. You can turn these while a riff is playing.")]
        [SerializeField] AmpSettings amp = new AmpSettings();
        [Tooltip("Seconds within which a second digit combines with the first (1 then 2 = fret 12), like Guitar Pro.")]
        [SerializeField] float twoDigitWindow = 0.6f;

        static readonly Key[] DigitKeys =
        {
            Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };
        static readonly Key[] NumpadKeys =
        {
            Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9
        };

        const int TempoChange = 5;
        const int MostUndos = 100;
        const string NoGenre = "No genre";
        static readonly Color WrongColor = new Color(1f, 0.35f, 0.3f);

        Riff riff;
        TabPlayer player;
        SongPartPanel panel;
        MusicScreens screens;
        readonly List<KeyButton> buttons = new List<KeyButton>();
        ButtonGroup cellGroup, rhythmGroup;
        KeyButton playButton, loopButton, genreButton, measuresButton, meterButton, instrumentButton, ampButton;
        KeyButton guitarButton, playerButton, viewButton, linkButton, renameButton;
        KeyButton dottedButton, tripletButton, tupletButton, palmButton, undoButton, redoButton;
        TMP_Text title, noticeText, tempoText, rhythmText;
        string riffName = "";   // empty until it has been saved
        bool unsaved;
        bool isRecovered;       // this riff came from the safety copy
        string notice = "";
        Riff setAside;          // the longer version, kept after switching to fewer measures
        int shownPlayStep = -1;  // -1 when stopped
        int cursorString;
        int cursorStep;

        NoteLength rhythm = NoteLength.Sixteenth; // what new notes get
        bool palmMuted;                           // the same

        class Memory { public Riff riff, setAside; public int cursorString, cursorStep; }
        readonly List<Memory> undo = new List<Memory>(), redo = new List<Memory>();

        int pendingDigit = -1;   // first digit of a possible two-digit fret
        float pendingDigitTime;

        public Riff CurrentRiff => riff;

        void Start()
        {
            player = gameObject.AddComponent<TabPlayer>();
            ApplyAmpKnobs();
            BuildButtons();
            panel = SongPartPanel.Create(transform);
            ShowRiff(NewRiff(Instruments.Guitar), "");
            screens = MusicScreens.Create(this, amp);

            // Carry on with the riff you had last time you picked up the guitar.
            string last = PlayerSave.Current.lastRiff;
            if (RoomVisit.IsAway && SongPartStorage.Exists(last)) OpenRiff(last);
        }

        // ---------- The buttons ----------

        void BuildButtons()
        {
            const float Left = 40f, Wide = 1350f, Gap = 12f, Top = 580f;

            // The canvas and the readout come from the scene; the rest is made here.
            if (TryGetComponent(out CanvasScaler scaler)) MusicScreens.FitCanvas(scaler);
            Transform oldHelp = transform.Find("Controls");
            if (oldHelp != null) oldHelp.gameObject.SetActive(false);

            RectTransform root = Draw.NewScreen("Tab Editor", transform);
            MusicScreens.AddSwitch(root, buttons, Places.Riffs, () => screens.Show(Places.Songs));
            title = Draw.ShrinkToFit(Draw.NewText("Title", root, MusicScreens.TitleX, 10f, MusicScreens.TitleWidth, 40f, 30f, TextAlignmentOptions.Left), 16f);
            MusicScreens.AddFileButton(root, buttons, 0, Key.N, "New", () => IfOkToLeave(() => ShowRiff(NewRiff(riff.instrument), "")));
            MusicScreens.AddFileButton(root, buttons, 1, Key.F, "Open", () => IfOkToLeave(() => panel.AskWhichRiff(riffName, name => OpenRiff(name, riff.instrument), null, riff.instrument)));
            MusicScreens.AddFileButton(root, buttons, 2, Key.S, "Save", AskToSave);
            MusicScreens.AddFileButton(root, buttons, 3, Key.P, "Import", () => IfOkToLeave(ImportTab));
            noticeText = Draw.ShrinkToFit(Draw.NewText("Notice", root, Left, Top - 40f, Wide, 32f, 22f, TextAlignmentOptions.Left), 14f);
            noticeText.color = Draw.Orange;

            const float Width = (Wide - 3f * Gap) / 4f, Next = Width + Gap;
            const int Rows = 3;
            var play = new ButtonGroup(root, buttons, Left, Top, Width, 2, Rows, "PLAY");
            playButton = play.Add(Key.Space, "Space", "", PlayOrStop);
            loopButton = play.Add(Key.O, "O", "", () => { player.Loop = !player.Loop; Redraw(); });
            tempoText = play.AddDial(Key.Minus, "-", Key.Equals, "=", by => ChangeTempo(by * TempoChange), Key.NumpadMinus, Key.NumpadPlus);
            play.Add(Key.Home, "Home", "To start", () => { MoveCursor(0, -cursorStep); Redraw(); });

            rhythmGroup = new ButtonGroup(root, buttons, Left + Next, Top, Width, 2, Rows, "RHYTHM");
            rhythmText = rhythmGroup.AddDial(Key.LeftBracket, "[", Key.RightBracket, "]", ChangeValue);
            dottedButton = rhythmGroup.Add(Key.Period, ".", "Dotted", () => SetRhythm(new NoteLength(Rhythm.value, Rhythm.dots == 0 ? 1 : 0, Rhythm.count, Rhythm.inTimeOf)), Key.NumpadPeriod);
            tripletButton = rhythmGroup.Add(Key.Slash, "/", "Triplet", () => SetTuplet(IsTriplet ? (1, 1) : (3, 2)), Key.NumpadDivide);
            tupletButton = rhythmGroup.Add(Key.Y, "Y", "Other group", AskForTuplet);
            rhythmGroup.Add(Key.Insert, "Ins", "Add a step", AddStep);
            rhythmGroup.Add(Key.X, "X", "Remove step", RemoveStep);

            cellGroup = new ButtonGroup(root, buttons, Left + 2f * Next, Top, Width, 2, Rows, "THIS STEP");
            linkButton = cellGroup.Add(Key.L, "L", "Hold note", Link);
            palmButton = cellGroup.Add(Key.H, "H", "Palm mute", SwitchPalmMute);
            cellGroup.Add(Key.Delete, "Del", "Clear", ClearCell, Key.Backspace);
            cellGroup.Add(Key.R, "R", "Rest them all", RestColumn);
            undoButton = cellGroup.Add(Key.F3, "F3", "Undo", () => GoBack(undo, redo));
            redoButton = cellGroup.Add(Key.F4, "F4", "Redo", () => GoBack(redo, undo));

            var about = new ButtonGroup(root, buttons, Left + 3f * Next, Top, Width, 2, Rows, "THIS RIFF");
            instrumentButton = about.Add(Key.B, "B", "", NextInstrument);
            genreButton = about.Add(Key.G, "G", "", AskForGenre);
            ampButton = about.Add(Key.A, "A", "", SwitchAmp);
            measuresButton = about.Add(Key.M, "M", "", AskForMeasures);
            meterButton = about.Add(Key.T, "T", "", AskForMeter);
            renameButton = about.Add(Key.F2, "F2", "Rename", AskForNewName);

            if (stage != null)
            {
                var picture = new ButtonGroup(root, buttons, 1416f, Top + 100f, 480f, 1, 3, "WHO'S PLAYING"); // under the picture
                playerButton = picture.Add(Key.C, "C", "", () => { stage.NextGuitarist(cursorStep); Redraw(); });
                guitarButton = picture.Add(Key.I, "I", "", AskWhichGuitar);
                viewButton = picture.Add(Key.Z, "Z", "Watch their hands", stage.ToggleCloseUp);
            }

            if (readout == null) return;
            var place = (RectTransform)readout.transform;
            place.SetParent(root, false);
            place.anchorMin = place.anchorMax = place.pivot = new Vector2(0f, 1f);
            place.anchoredPosition = new Vector2(Left, -(Top + ButtonGroup.HeightFor(Rows) + 14f));
            place.sizeDelta = new Vector2(Wide, 1080f - Top - ButtonGroup.HeightFor(Rows) - 30f);
            Draw.ShrinkToFit(readout, 9f);
        }

        void DrawButtons()
        {
            bool isDrums = riff.instrument == Instruments.Drums;
            title.text = (riffName == "" ? "untitled" : riffName) + (unsaved ? " (unsaved)" : "");
            bool showWrong = notice == "" && !riff.IsComplete;
            noticeText.text = showWrong ? DescribeWrong() : notice;
            noticeText.color = showWrong ? WrongColor : Draw.Orange;
            playButton.SetLabel(player.IsPlaying ? "Stop" : "Play");
            loopButton.SetLabel(player.Loop ? "Loop: on" : "Loop: off");
            loopButton.SetOn(player.Loop);
            tempoText.text = $"{riff.tempo} bpm";
            cellGroup.SetTitle("THIS STEP", isDrums ? "any number: hit" : $"0 to {riff.maxFret}: fret");
            linkButton.SetUsable(!isDrums);
            bool onNote = !riff.IsRestColumn(cursorStep);
            NoteLength now = Rhythm;
            rhythmGroup.SetTitle("RHYTHM", onNote ? "of this step" : "for new notes");
            rhythmText.text = now.value == 1 ? "whole" : now.value == 2 ? "half" : now.value == 4 ? "quarter" : now.value == 32 ? "32nd" : now.value + "th";
            dottedButton.SetOn(now.dots > 0);
            tripletButton.SetOn(IsTriplet);
            tupletButton.SetOn(now.IsTuplet && !IsTriplet);
            tupletButton.SetLabel(now.IsTuplet && !IsTriplet ? $"{now.count} in {now.inTimeOf}" : "Other group");
            palmButton.SetUsable(!isDrums);
            palmButton.SetOn(!isDrums && PalmMuteHere);
            undoButton.SetUsable(undo.Count > 0);
            redoButton.SetUsable(redo.Count > 0);
            instrumentButton.SetLabel(riff.instrument);
            genreButton.SetLabel(riff.genre == Genres.None ? "No genre" : riff.genre);
            ampButton.SetLabel(player.AmpOn ? "Amp: on" : "Amp: off");
            ampButton.SetOn(player.AmpOn);
            measuresButton.SetLabel($"{riff.measures} measure{(riff.measures == 1 ? "" : "s")}");
            meterButton.SetLabel($"Time: {riff.beatsPerMeasure}/4");
            renameButton.SetUsable(riffName != "");
            if (stage == null) return;
            playerButton.SetLabel(stage.Current.name);
            guitarButton.SetLabel($"{stage.Guitar.guitarName}, {stage.Guitar.frets} frets");
            guitarButton.SetUsable(!isDrums);
        }

        void PlayOrStop()
        {
            if (player.IsPlaying) player.Stop();
            else player.Play(cursorStep);
            UpdatePlayhead();
        }

        void Link()
        {
            pendingDigit = -1;
            if (riff.FindNoteBefore(cursorString, cursorStep) >= 0)
            {
                Remember();
                riff.SetLink(cursorString, cursorStep);
                Edited("Link");
            }
            else notice = "There's no earlier note on this string to hold.";
            Redraw();
        }

        void ClearCell()
        {
            pendingDigit = -1;
            Remember();
            riff.SetRest(cursorString, cursorStep);
            Edited("Cleared");
            Redraw();
        }

        void RestColumn()
        {
            pendingDigit = -1;
            Remember();
            riff.SetRestColumn(cursorStep);
            Edited("Rest (whole column)");
            Redraw();
        }

        // ---------- Rhythm ----------

        // On a step that has something, the keys change that. On a rest they only choose what new notes get.
        NoteLength Rhythm => !riff.IsRestColumn(cursorStep) && NoteLength.TryFrom(riff.LengthOf(cursorStep), out NoteLength here) ? here : rhythm;
        bool IsTriplet => Rhythm.IsTuplet && Rhythm.count * 2 == Rhythm.inTimeOf * 3;

        void ChangeValue(int by)
        {
            int value = by > 0 ? Rhythm.value * 2 : Rhythm.value / 2;
            SetRhythm(new NoteLength(Mathf.Clamp(value, 1, NoteLength.Shortest), Rhythm.dots, Rhythm.count, Rhythm.inTimeOf));
        }

        void SetTuplet((int count, int inTimeOf) tuplet) => SetRhythm(new NoteLength(Rhythm.value, Rhythm.dots, tuplet.count, tuplet.inTimeOf));

        void AskForTuplet()
        {
            const string None = "No group";
            var choices = new List<string> { None };
            foreach ((int count, int inTimeOf) in NoteLength.Tuplets) choices.Add($"{count} in the time of {inTimeOf}");
            NoteLength now = Rhythm;
            string current = now.IsTuplet ? $"{now.count} in the time of {now.inTimeOf}" : None;
            panel.AskFromList("GROUP", choices, current, choice => SetTuplet(choice == None ? (1, 1) : NoteLength.Tuplets[choices.IndexOf(choice) - 1]));
        }

        void SetRhythm(NoteLength wanted)
        {
            pendingDigit = -1;
            notice = "";
            if (!riff.IsRestColumn(cursorStep) && wanted.Length != riff.LengthOf(cursorStep))
            {
                Remember();
                UseEdited(RhythmEdit.SetLength(riff, cursorStep, wanted));
                Edited($"Now {wanted}");
            }
            rhythm = wanted;
            Redraw();
        }

        // An empty one behind the cursor, as long as the rhythm says, to fill a measure that's too short.
        void AddStep()
        {
            pendingDigit = -1;
            Remember();
            rhythm = Rhythm;
            UseEdited(RhythmEdit.AddStep(riff, cursorStep, rhythm));
            cursorStep++;
            Edited("New step");
            Redraw();
        }

        void RemoveStep()
        {
            pendingDigit = -1;
            Riff without = RhythmEdit.RemoveStep(riff, cursorStep);
            if (without == null)
            {
                Say("This is the only step in the measure. Give it another rhythm instead.");
                return;
            }
            Remember();
            UseEdited(without);
            cursorStep = Mathf.Min(cursorStep, riff.StepCount - 1);
            Edited("Step removed");
            Redraw();
        }

        // Which measures don't add up, for the line above the buttons.
        string DescribeWrong()
        {
            var wrong = new List<int>();
            for (int m = 0; m < riff.measures; m++)
                if (riff.TooLong(m) != 0) wrong.Add(m);
            if (wrong.Count == 1) return $"Measure {wrong[0] + 1} is {NoteLength.DescribeTooLong(riff.TooLong(wrong[0]))} for {riff.beatsPerMeasure}/4.";
            return $"Measures {string.Join(", ", wrong.ConvertAll(m => (m + 1).ToString()))} don't add up to {riff.beatsPerMeasure}/4.";
        }

        // ---------- Palm mutes ----------

        bool PalmMuteHere
        {
            get
            {
                int s = riff.FirstNoteOn(cursorStep);
                return s < 0 ? palmMuted : riff.Get(s, cursorStep).palmMuted;
            }
        }

        void SwitchPalmMute()
        {
            if (riff.instrument == Instruments.Drums) return;
            pendingDigit = -1;
            palmMuted = !PalmMuteHere;
            if (riff.FirstNoteOn(cursorStep) >= 0)
            {
                Remember();
                for (int s = 0; s < riff.StringCount; s++)
                    if (riff.Get(s, cursorStep).type == CellType.Fret) riff.SetFret(s, cursorStep, riff.Get(s, cursorStep).fret, palmMuted);
                Edited(palmMuted ? "Palm mute" : "No palm mute");
            }
            Redraw();
        }

        // ---------- Undo ----------

        Memory Now() => new Memory { riff = riff.Copy(), setAside = setAside, cursorString = cursorString, cursorStep = cursorStep };

        void Remember()
        {
            undo.Add(Now());
            if (undo.Count > MostUndos) undo.RemoveAt(0);
            redo.Clear();
        }

        void GoBack(List<Memory> from, List<Memory> to)
        {
            if (from.Count == 0) return;
            to.Add(Now());
            Memory memory = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            // Only the notes and the measures. What the riff is called, its tempo and its tone stay as they are now.
            Riff back = memory.riff;
            back.tempo = riff.tempo;
            back.genre = riff.genre;
            back.ampOn = riff.ampOn;
            back.maxFret = riff.maxFret;
            setAside = memory.setAside;
            cursorString = memory.cursorString;
            cursorStep = memory.cursorStep;
            pendingDigit = -1;
            UseEdited(back);
            unsaved = true;
            notice = "";
            Redraw();
        }

        // Shows a new version of the riff you're working on. If it's playing, it goes on playing.
        void UseEdited(Riff edited)
        {
            if (edited == riff) return;
            riff = edited;
            player.Change(riff);
            shownPlayStep = -1;
            gridView.Build(riff, OnCellClicked);
            if (stage != null) stage.Show(ShownOnStage(), player);
        }

        void NextInstrument()
        {
            int next = (Array.IndexOf(Instruments.All, riff.instrument) + 1) % Instruments.All.Length;
            IfOkToLeave(() => ShowRiff(NewRiff(Instruments.All[next]), ""));
        }

        void AskForGenre()
        {
            var choices = new List<string> { NoGenre };
            choices.AddRange(Genres.All);
            panel.AskFromList("GENRE", choices, riff.genre, SetGenre);
        }

        void SwitchAmp()
        {
            riff.ampOn = !riff.ampOn;
            player.AmpOn = riff.ampOn;
            unsaved = true;
            Redraw();
        }

        // ---------- The Composer ----------

        public string RiffName => riffName;
        public bool HasUnsavedWork => (unsaved && riff.HasNotes()) || HasNotesSetAside();
        public bool IsWorkingOn(string instrument, string name) => name != "" && riff.instrument == instrument && riffName == name;

        // The riff to start with the next time you pick up the guitar.
        public void RememberRiff()
        {
            if (riff.instrument == Instruments.Guitar) RoomVisit.RememberRiff(riffName);
        }

        // MusicScreens calls these when it switches. Your riff stays as it is.
        public void Hide()
        {
            player.Stop();
            UpdatePlayhead();
            gameObject.SetActive(false);
            if (stage != null) stage.SetVisible(false);
        }

        public void Shown()
        {
            gameObject.SetActive(true);
            if (stage != null) stage.SetVisible(true);
            LoadIntoViews(); // also starts the sound again
        }

        // Opens the block the Composer asked for. The song's own copy is used if there's no saved one.
        public void OpenForSong(MusicScreens.BlockRequest request)
        {
            if (!HasUnsavedWork || !IsWorkingOn(request.instrument, request.name)) OpenBlock(request);
            if (notice == "") notice = "Save it (S), then press Esc or Tab to go back to your song.";
            Redraw();
        }

        void OpenBlock(MusicScreens.BlockRequest request)
        {
            if (request.name != "" && SongPartStorage.Exists(request.name, request.instrument))
            {
                OpenRiff(request.name, request.instrument);
                return;
            }
            Riff copy = request.riff.WithMeasures(request.riff.measures);
            string guitarNotice = PickUpGuitarFor(copy);
            ShowRiff(copy, request.name);
            unsaved = request.name != "";
            notice = guitarNotice;
        }

        // ---------- Showing a riff ----------

        Riff NewRiff(string instrument)
        {
            bool sameAsBefore = riff != null && riff.instrument == instrument;
            int frets = instrument == Instruments.Drums ? 1 : stage != null ? stage.Guitar.frets : fretCount;
            return new Riff(Instruments.TuningFor(instrument), measures, frets)
            {
                instrument = instrument, tempo = tempo, ampOn = sameAsBefore ? riff.ampOn : instrument == Instruments.Guitar
            };
        }

        void ShowRiff(Riff newRiff, string name)
        {
            riff = newRiff;
            riffName = name;
            unsaved = false;
            isRecovered = false;
            setAside = null;
            undo.Clear();
            redo.Clear();
            notice = "";
            cursorString = cursorStep = 0;
            LoadIntoViews();
        }

        void LoadIntoViews()
        {
            pendingDigit = -1;
            shownPlayStep = -1;
            player.Load(riff);
            gridView.Build(riff, OnCellClicked);
            if (stage != null) stage.Show(ShownOnStage(), player);
            Redraw();
        }

        // Nobody on stage plays the drums, so the guitarist waits while you write for them.
        Riff ShownOnStage()
        {
            if (riff.instrument != Instruments.Drums) return riff;
            var starts = new long[riff.StepCount];
            for (int step = 0; step < starts.Length; step++) starts[step] = riff.StartOf(step);
            return new Riff(Riff.EStandard, riff.measures, Riff.DefaultMaxFret, riff.beatsPerMeasure, starts, riff.BarStarts) { tempo = riff.tempo, genre = riff.genre, ampOn = false };
        }

        // A riff can have any number of measures, up to Riff.MaxMeasures.
        void AskForMeasures()
        {
            var choices = new List<string>();
            for (int count = 1; count <= Mathf.Max(Riff.MaxMeasures, riff.measures); count++) choices.Add($"{count} measure{(count == 1 ? "" : "s")}");
            panel.AskFromList("HOW LONG?", choices, choices[riff.measures - 1], choice => SetMeasures(choices.IndexOf(choice) + 1));
        }

        // Measures that get cut off are kept until the riff is closed,
        // so switching back brings them back.
        void SetMeasures(int next)
        {
            if (next == riff.measures) return;
            Remember();
            long place = riff.StartOf(cursorStep);
            Riff complete = CompleteRiff();
            riff = riff.WithMeasures(next, complete);
            setAside = complete.measures > next ? complete : null;
            cursorStep = riff.StepAt(place);
            unsaved = true;
            notice = HasNotesSetAside() ? "The later measures are set aside. Make it longer again (M) to bring them back." : "";
            LoadIntoViews();
        }

        void AskForMeter()
        {
            List<string> choices = new List<int>(Riff.Meters).ConvertAll(beats => beats + "/4");
            panel.AskFromList("TIME SIGNATURE", choices, riff.beatsPerMeasure + "/4", choice =>
            {
                int beats = Riff.Meters[choices.IndexOf(choice)];
                Riff complete = CompleteRiff();
                int lost = complete.NoteCount() - complete.WithMeter(beats).NoteCount();
                if (lost > 0) panel.Confirm($"In {choice}, {lost} note{(lost == 1 ? "" : "s")} at the end of the measures won't fit. Remove them?", () => SetMeter(beats));
                else SetMeter(beats);
            });
        }

        void SetMeter(int beats)
        {
            if (beats == riff.beatsPerMeasure) return;
            Remember();
            riff = riff.WithMeter(beats);
            setAside = setAside?.WithMeter(beats);
            cursorStep = Mathf.Min(cursorStep, riff.StepCount - 1);
            unsaved = true;
            notice = "";
            LoadIntoViews();
        }

        // The riff including any measures that were set aside.
        Riff CompleteRiff() => setAside == null ? riff : riff.WithMeasures(setAside.measures, setAside);

        bool HasNotesSetAside()
        {
            if (setAside == null) return false;
            for (int s = 0; s < setAside.StringCount; s++)
                for (int step = setAside.FirstStepOf(Mathf.Min(riff.measures, setAside.measures)); step < setAside.StepCount; step++)
                    if (setAside.Get(s, step).type == CellType.Fret) return true;
            return false;
        }

        // ---------- Saving and opening ----------

        // A new part for a song already has a name filled in.
        void AskToSave()
        {
            bool isNewForSong = riffName == "" && screens.Request?.instrument == riff.instrument;
            string suggestion = screens.SuggestName(riff.instrument, riffName);
            panel.AskName(riffName, SaveIfItFits, "riff", name => SongPartStorage.Exists(name, riff.instrument), suggestion, isNewForSong);
            if (isNewForSong && suggestion == null) panel.ShowHint("Give your song a name (S in the Composer), and new parts will be named after it.");
        }

        // ---------- Importing a Guitar Pro tab ----------

        // Pick a file, pick a guitar, see what you get, and then it's in the riff list.
        void ImportTab()
        {
            player.Stop();
            UpdatePlayhead();
            string path = null;
            try
            {
                path = TabFilePicker.Ask();
                if (path == null) return;
                GuitarProFile file = GuitarProFile.Open(path);
                List<GuitarProFile.Track> guitars = file.tracks.FindAll(track => track.IsGuitar && track.BarsPlayed > 0);
                if (guitars.Count == 0) throw new FormatException("there's no guitar in it");
                List<string> choices = guitars.ConvertAll(track => TabImport.DescribeTrack(file.tracks.IndexOf(track) + 1, track));
                panel.AskFromList("WHICH GUITAR?", choices, choices[0], choice => ShowImport(file, guitars[choices.IndexOf(choice)], path));
            }
            catch (Exception e)
            {
                ImportFailed(path, e);
            }
        }

        void ShowImport(GuitarProFile file, GuitarProFile.Track guitar, string path)
        {
            try
            {
                var import = new TabImport(file, guitar, System.IO.Path.GetFileNameWithoutExtension(path));
                if (import.pieces.Count == 0) throw new FormatException("nothing this guitar plays fits in the game yet");
                panel.Confirm(import.Report() + "\n\nAdd these riffs? They stay on this computer.", () => AddImport(import, path));
            }
            catch (Exception e)
            {
                ImportFailed(path, e);
            }
        }

        void AddImport(TabImport import, string path)
        {
            try
            {
                import.Save();
            }
            catch (Exception e)
            {
                ImportFailed(path, e);
                return;
            }
            OpenRiff(import.pieces[0].name);
            Say($"{import.pieces.Count} riff{(import.pieces.Count == 1 ? "" : "s")} imported. This is the first. Press F for the others." + (notice == "" ? "" : " " + notice));
        }

        void ImportFailed(string path, Exception e)
        {
            ReportProblem($"Couldn't import {(path == null ? "a tab" : System.IO.Path.GetFileName(path))}: {e.Message}.");
            Redraw();
        }

        void AskForNewName()
        {
            if (riffName == "") Say("Save it first (S). You can name it then.");
            else screens.AskToRename(panel, riff.instrument, riffName, Say);
        }

        public void PartsRenamed(List<PartRenamer.Change> changes)
        {
            PartRenamer.Change mine = changes.Find(change => IsWorkingOn(change.instrument, change.from));
            if (mine != null) riffName = mine.to;
        }

        void Say(string text)
        {
            notice = text;
            Redraw();
        }

        // Asks first if songs would have to stay with the old version.
        void SaveIfItFits(string name)
        {
            List<string> songs = screens.SongsLeftBehind(riff, name, out string problem);
            if (songs.Count == 0)
            {
                SaveRiff(name);
                return;
            }
            bool one = songs.Count == 1;
            panel.Confirm($"<color=#FF5040>\"{name}\" won't fit {(one ? "a song that plays" : "the songs that play")} it: {string.Join(", ", songs)}.</color>\n\n" +
                          $"It's now {problem}. {(one ? "That song keeps" : "Those songs keep")} the old version, marked red in the Composer.\n\n" +
                          "Save it anyway? To keep both versions, cancel and save this one under another name.", () =>
            {
                try
                {
                    screens.KeepSavedVersion(riff, name);
                }
                catch (Exception e)
                {
                    ReportProblem($"Nothing was saved, because a song couldn't be updated: {e.Message}");
                    Redraw();
                    return;
                }
                SaveRiff(name);
            });
        }

        void SaveRiff(string name)
        {
            try
            {
                SongPartStorage.Save(riff, name);
                if (isRecovered) SongPartStorage.DeleteRecovery(riff.instrument);
                if (screens.Request?.instrument == riff.instrument) screens.Request.savedAs = name;
                riffName = name;
                unsaved = false;
                isRecovered = false;
                notice = riff.IsComplete ? "Saved." : $"Saved as it is. {DescribeWrong()} Songs and games cut it off or fill it with silence until you fix it.";
            }
            catch (Exception e)
            {
                ReportProblem($"Couldn't save \"{name}\": {e.Message}");
            }
            Redraw();
        }

        void OpenRiff(string name, string instrument = Instruments.Guitar)
        {
            Riff loaded;
            try
            {
                loaded = SongPartStorage.LoadAsWritten(name, instrument);
            }
            catch (Exception e)
            {
                ReportProblem($"Couldn't open \"{name}\": {e.Message}");
                Redraw();
                return;
            }

            bool recovered = name == SongPartStorage.RecoveryName;
            string guitarNotice = PickUpGuitarFor(loaded);
            ShowRiff(loaded, recovered ? "" : name);
            isRecovered = unsaved = recovered;
            notice = recovered ? "Recovered. Save it under a name to keep it." : guitarNotice;
            Redraw();
        }

        // ---------- Guitars ----------

        // A riff opens on the guitar you're holding, unless it goes higher than that guitar can.
        string PickUpGuitarFor(Riff loaded)
        {
            if (stage == null || loaded.instrument == Instruments.Drums) return "";
            int highest = HighestFret(loaded);
            int index = stage.GuitarWithFrets(highest);
            if (index < 0) return $"No guitar here has the {highest} frets this riff needs.";

            bool switched = index != stage.guitarIndex;
            if (switched) stage.ChooseGuitar(index);
            loaded.maxFret = stage.Guitar.frets;
            return switched ? $"This riff goes up to fret {highest}, so you've picked up the {stage.Guitar.guitarName}." : "";
        }

        void AskWhichGuitar()
        {
            if (riff.instrument == Instruments.Drums) return;
            var choices = new List<string>();
            foreach (GuitarModel guitar in stage.guitars) choices.Add($"{guitar.guitarName} ({guitar.frets} frets)");
            panel.AskFromList("GUITAR", choices, choices[stage.guitarIndex], choice => SetGuitar(choices.IndexOf(choice)));
        }

        void SetGuitar(int index)
        {
            GuitarModel guitar = stage.guitars[index];
            int highest = Mathf.Max(HighestFret(riff), setAside == null ? 0 : HighestFret(setAside));
            if (highest > guitar.frets)
                notice = $"The {guitar.guitarName} has {guitar.frets} frets, but this riff goes up to {highest}.";
            else
            {
                stage.ChooseGuitar(index);
                riff.maxFret = guitar.frets;
                if (setAside != null) setAside.maxFret = guitar.frets;
                pendingDigit = -1;
                notice = "";
            }
            Redraw();
        }

        static int HighestFret(Riff riff)
        {
            int highest = 0;
            foreach (TabCell cell in riff.cells)
                if (cell.type == CellType.Fret) highest = Mathf.Max(highest, cell.fret);
            return highest;
        }

        void SetGenre(string choice)
        {
            riff.genre = choice == NoGenre ? Genres.None : choice;
            unsaved = true;
            notice = "";
            Redraw();
        }

        void ReportProblem(string problem)
        {
            notice = problem;
            Debug.LogWarning("[Tab] " + problem);
        }

        // Runs the action straight away, or asks first if there's something to lose.
        public void IfOkToLeave(Action action)
        {
            if (unsaved && riff.HasNotes()) panel.Confirm("This riff has unsaved changes. Leave it without saving?", action);
            else if (HasNotesSetAside()) panel.Confirm("The measures you set aside aren't saved. Leave without them?", action);
            else action();
        }

        // Leaving Play mode (or quitting) with unsaved work keeps a safety copy, and so does going to the Composer.
        void OnDisable()
        {
            if (riff == null) return;
            Riff complete = CompleteRiff();
            if (!complete.HasNotes() || !(unsaved || HasNotesSetAside())) return;
            try
            {
                SongPartStorage.SaveRecovery(complete);
                isRecovered = true; // saving the riff deletes the copy
                Debug.Log($"[Tab] Unsaved riff kept. {(riff.instrument == Instruments.Guitar ? "Press F" : $"Switch to {riff.instrument} (B), press F")} in the tab editor and open \"{SongPartStorage.RecoveryName}\".");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Tab] Couldn't keep the unsaved riff: " + e.Message);
            }
        }

        // Unity calls this when a value changes in the Inspector.
        void OnValidate()
        {
            if (player != null) ApplyAmpKnobs();
        }

        void ApplyAmpKnobs()
        {
            player.SetAmp(amp);
            if (stage != null) stage.SetAmp(amp); // the knobs on the amp turn too
        }

        void Update()
        {
            UpdatePlayhead();

            Keyboard kb = Keyboard.current;
            if (kb == null || GameMenu.IsOpen || MusicScreens.JustSwitched) return;

            if (panel.IsOpen)
            {
                panel.HandleKeys(kb);
                return;
            }

            bool changed = false;

            if (kb.leftArrowKey.wasPressedThisFrame)  changed |= MoveCursor(0, -1);
            if (kb.rightArrowKey.wasPressedThisFrame) changed |= MoveCursor(0, 1);
            if (kb.upArrowKey.wasPressedThisFrame)    changed |= MoveCursor(-1, 0);
            if (kb.downArrowKey.wasPressedThisFrame)  changed |= MoveCursor(1, 0);

            for (int d = 0; d <= 9; d++)
            {
                if (kb[DigitKeys[d]].wasPressedThisFrame || kb[NumpadKeys[d]].wasPressedThisFrame)
                {
                    TypeDigit(d);
                    changed = true;
                }
            }
            if (changed) Redraw();

            if (KeyButton.HandleKeys(kb, buttons) || !kb.escapeKey.wasPressedThisFrame) return;
            if (screens.Request != null) screens.Show(Places.Songs);
            else if (RoomVisit.IsAway) screens.BackToRoom();
        }

        void UpdatePlayhead()
        {
            int step = player.IsPlaying ? player.CurrentStep : -1;
            if (step == shownPlayStep) return;

            bool startedOrStopped = step < 0 || shownPlayStep < 0;
            shownPlayStep = step;
            gridView.ShowPlayhead(step);
            if (startedOrStopped) UpdateReadout();
        }

        void ChangeTempo(int change)
        {
            riff.tempo = Mathf.Clamp(riff.tempo + change, Riff.MinTempo, Riff.MaxTempo);
            unsaved = true;
            Redraw();
        }

        bool MoveCursor(int dString, int dStep)
        {
            int s = cursorString + dString;
            int step = cursorStep + dStep;

            // Moving off the top or bottom of a row goes to the row above or below, if there is one.
            int rowChange = s < 0 ? -1 : s >= riff.StringCount ? 1 : 0;
            int stepInNextRow = rowChange == 0 ? -1 : gridView.StepInRow(cursorStep, rowChange);
            if (stepInNextRow >= 0)
            {
                s = rowChange < 0 ? riff.StringCount - 1 : 0;
                step = stepInNextRow;
            }

            s = Mathf.Clamp(s, 0, riff.StringCount - 1);
            step = Mathf.Clamp(step, 0, riff.StepCount - 1);
            if (s == cursorString && step == cursorStep) return false;

            cursorString = s;
            cursorStep = step;
            pendingDigit = -1;
            return true;
        }

        void OnCellClicked(int s, int step)
        {
            cursorString = s;
            cursorStep = step;
            pendingDigit = -1;
            Redraw();
        }

        void TypeDigit(int digit)
        {
            if (riff.instrument == Instruments.Drums)
            {
                PutNote(0, "Hit");
                return;
            }

            int fret = digit;
            bool combine = pendingDigit >= 0
                           && Time.unscaledTime - pendingDigitTime <= twoDigitWindow
                           && pendingDigit * 10 + digit <= riff.maxFret;

            if (combine)
            {
                fret = pendingDigit * 10 + digit;
                pendingDigit = -1;
            }
            else
            {
                // 1 or 2 could be the start of a two-digit fret, so wait briefly for a second digit
                pendingDigit = (digit > 0 && digit * 10 <= riff.maxFret) ? digit : -1;
                pendingDigitTime = Time.unscaledTime;
            }

            PutNote(fret, $"Fret {fret}", combine);
        }

        // The second digit of a fret belongs to the same edit as the first.
        void PutNote(int fret, string action, bool sameEdit = false)
        {
            if (!sameEdit) Remember();
            RhythmEdit.Result result = RhythmEdit.AddNote(riff, cursorString, cursorStep, fret, palmMuted && riff.instrument != Instruments.Drums, rhythm);
            UseEdited(result.riff);
            Edited(action);
            notice = result.note;
        }

        void Redraw()
        {
            gridView.Refresh(riff, cursorString, cursorStep);
            if (stage != null) stage.RiffChanged(cursorStep);
            UpdateReadout();
        }

        void UpdateReadout()
        {
            if (readout != null) readout.text = BuildReadout();
            DrawButtons();
        }

        string BuildReadout()
        {
            int measure = riff.MeasureOf(cursorStep);
            string beat = (1.0 + riff.BeatInMeasure(cursorStep)).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            string pages = gridView.PageCount < 2 ? "" : $"     showing {gridView.FirstShown + 1} to {gridView.LastShown + 1} of {riff.measures}";

            string line = riff.instrument == Instruments.Drums ? Instruments.DrumName(riff.tuning[cursorString])
                                                               : $"String {cursorString + 1} ({Riff.NoteName(riff.tuning[cursorString])})";
            return $"Measure {measure + 1}, beat {beat}, {NoteLength.Describe(riff.LengthOf(cursorStep))}     {line}     {DescribeCell(cursorString, cursorStep)}{pages}\n\n" +
                   $"<mspace=0.6em>{riff.ToAsciiTab(2, gridView.FirstShown, gridView.LastShown)}</mspace>";
        }

        string DescribeCell(int s, int step)
        {
            TabCell cell = riff.Get(s, step);
            switch (cell.type)
            {
                case CellType.Fret:
                    if (riff.instrument == Instruments.Drums) return "Hit";
                    return $"Fret {cell.fret} = {Riff.NoteName(riff.GetPitch(s, cell.fret))}, " +
                           $"lasts: {NoteLength.Describe(riff.GetDuration(s, step))}{(cell.palmMuted ? ", palm muted" : "")}";
                case CellType.Link:
                    return riff.IsLinkValid(s, step)
                        ? "Link (holds the note before it)"
                        : "Link (broken: no note before it, counts as a rest)";
                default:
                    return "Rest";
            }
        }

        void Edited(string action)
        {
            unsaved = true;
            notice = "";
            Debug.Log($"[Tab] {action} at string {cursorString + 1}, step {cursorStep + 1}\n{riff.ToAsciiTab(2, riff.MeasureOf(cursorStep), riff.MeasureOf(cursorStep))}");
        }
    }
}
