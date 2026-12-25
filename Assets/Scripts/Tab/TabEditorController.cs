using System;
using System.Collections.Generic;
using System.Text;
using Shredmancer.Gear;
using Shredmancer.Room;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Tab
{
    // Owns the riff and the cursor, turns key presses into edits,
    // and tells the grid and the readout to redraw.
    //
    // Keys (Guitar Pro style):
    //   Arrows      move the cursor
    //   0-9         type a fret (1 then 2 quickly = 12, up to the guitar's last fret)
    //   Delete/Bksp clear this cell (rest on this string)
    //   L           link: hold the last note on this string up to here
    //   R           rest the whole column (all strings on this step)
    //   Space       play from the cursor / stop
    //   Home        back to the first step
    //   - and =     tempo down / up (numpad - and + too)
    //   O           loop on / off
    //   A           amp on / off (off = clean guitar), saved with the riff
    //   S / F / N   save, open a saved riff, new riff
    //   G           choose the riff's genre
    //   M           switch between 2 and 4 measures
    //   I           choose a guitar, which sets how many frets there are
    //   C           change who is playing
    //   Z           switch between the cinematic view and a close-up of the fretboard
    //   Esc         back to the room, if you came from there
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
        static readonly int[] MeasurePresets = { 2, 4 };
        const string NoGenre = "No genre";

        Riff riff;
        TabPlayer player;
        SongPartPanel panel;
        string riffName = "";   // empty until it has been saved
        bool unsaved;
        bool isRecovered;       // this riff came from the safety copy
        string notice = "";
        Riff setAside;          // the longer version, kept after switching to fewer measures
        int shownPlayStep = -1;  // -1 when stopped
        int cursorString;
        int cursorStep;

        int pendingDigit = -1;   // first digit of a possible two-digit fret
        float pendingDigitTime;

        public Riff CurrentRiff => riff;

        void Start()
        {
            player = gameObject.AddComponent<TabPlayer>();
            ApplyAmpKnobs();
            panel = SongPartPanel.Create(gridView.GetComponentInParent<Canvas>().transform);
            ShowRiff(NewRiff(), "");

            // Carry on with the riff you had last time you picked up the guitar.
            string last = PlayerSave.Current.lastRiff;
            if (RoomVisit.IsAway && SongPartStorage.Exists(last)) OpenRiff(last);
        }

        void BackToRoom()
        {
            RoomVisit.RememberRiff(riffName);
            RoomVisit.ReturnToRoom();
        }

        Riff NewRiff() => new Riff(Riff.EStandard, measures, stage != null ? stage.Guitar.frets : fretCount) { tempo = tempo, ampOn = riff == null || riff.ampOn };

        void ShowRiff(Riff newRiff, string name)
        {
            riff = newRiff;
            riffName = name;
            unsaved = false;
            isRecovered = false;
            setAside = null;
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
            if (stage != null) stage.Show(riff, player);
            Redraw();
        }

        // Goes to the next preset length. Measures that get cut off are kept until the riff is closed,
        // so switching back brings them back.
        void SwitchMeasures()
        {
            int next = Array.Find(MeasurePresets, preset => preset > riff.measures);
            if (next == 0) next = MeasurePresets[0];

            Riff complete = CompleteRiff();
            riff = riff.WithMeasures(next, complete);
            setAside = complete.measures > next ? complete : null;
            cursorStep = Mathf.Min(cursorStep, riff.StepCount - 1);
            unsaved = true;
            notice = HasNotesSetAside() ? "The later measures are set aside. Press M to bring them back." : "";
            LoadIntoViews();
        }

        // The riff including any measures that were set aside.
        Riff CompleteRiff() => setAside == null ? riff : riff.WithMeasures(setAside.measures, setAside);

        bool HasNotesSetAside()
        {
            if (setAside == null) return false;
            for (int s = 0; s < setAside.StringCount; s++)
                for (int step = riff.StepCount; step < setAside.StepCount; step++)
                    if (setAside.Get(s, step).type == CellType.Fret) return true;
            return false;
        }

        // ---------- Saving and opening ----------

        void SaveRiff(string name)
        {
            try
            {
                SongPartStorage.Save(riff, name);
                if (isRecovered) SongPartStorage.DeleteRecovery();
                riffName = name;
                unsaved = false;
                isRecovered = false;
                notice = "Saved.";
            }
            catch (Exception e)
            {
                ReportProblem($"Couldn't save \"{name}\": {e.Message}");
            }
            Redraw();
        }

        void OpenRiff(string name)
        {
            Riff loaded;
            try
            {
                loaded = SongPartStorage.Load(name);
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
            if (stage == null) return "";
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
        void IfOkToLeave(Action action)
        {
            if (unsaved && riff.HasNotes()) panel.Confirm("This riff has unsaved changes. Leave it without saving?", action);
            else if (HasNotesSetAside()) panel.Confirm("The measures you set aside aren't saved. Leave without them?", action);
            else action();
        }

        // Leaving Play mode (or quitting) with unsaved work keeps a safety copy.
        void OnDisable()
        {
            if (riff == null) return;
            Riff complete = CompleteRiff();
            if (!complete.HasNotes() || !(unsaved || HasNotesSetAside())) return;
            try
            {
                SongPartStorage.SaveRecovery(complete);
                Debug.Log($"[Tab] Unsaved riff kept. Press F in the tab editor and open \"{SongPartStorage.RecoveryName}\".");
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
            if (kb == null) return;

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

            if (kb.deleteKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame)
            {
                pendingDigit = -1;
                riff.SetRest(cursorString, cursorStep);
                Edited("Cleared");
                changed = true;
            }

            if (kb.lKey.wasPressedThisFrame)
            {
                pendingDigit = -1;
                if (riff.SetLink(cursorString, cursorStep))
                {
                    Edited("Link");
                    changed = true;
                }
                else
                {
                    Debug.Log("[Tab] Can't link here: there's no earlier note on this string.");
                }
            }

            if (kb.rKey.wasPressedThisFrame)
            {
                pendingDigit = -1;
                riff.SetRestColumn(cursorStep);
                Edited("Rest (whole column)");
                changed = true;
            }

            if (kb.sKey.wasPressedThisFrame)
            {
                panel.AskName(riffName, SaveRiff);
                return;
            }

            if (kb.fKey.wasPressedThisFrame)
            {
                IfOkToLeave(() => panel.AskWhichRiff(riffName, OpenRiff));
                return;
            }

            if (kb.gKey.wasPressedThisFrame)
            {
                var choices = new List<string> { NoGenre };
                choices.AddRange(Genres.All);
                panel.AskFromList("GENRE", choices, riff.genre, SetGenre);
                return;
            }

            if (kb.mKey.wasPressedThisFrame)
            {
                SwitchMeasures();
                return;
            }

            if (kb.nKey.wasPressedThisFrame)
            {
                IfOkToLeave(() => ShowRiff(NewRiff(), ""));
                return;
            }

            if (stage != null)
            {
                if (kb.iKey.wasPressedThisFrame)
                {
                    AskWhichGuitar();
                    return;
                }
                if (kb.cKey.wasPressedThisFrame)
                {
                    stage.NextGuitarist(cursorStep);
                    changed = true;
                }
                if (kb.zKey.wasPressedThisFrame) stage.ToggleCloseUp();
            }

            if (kb.escapeKey.wasPressedThisFrame && RoomVisit.IsAway)
            {
                IfOkToLeave(BackToRoom);
                return;
            }

            if (kb.homeKey.wasPressedThisFrame) changed |= MoveCursor(0, -cursorStep);

            if (kb.spaceKey.wasPressedThisFrame)
            {
                if (player.IsPlaying) player.Stop();
                else player.Play(cursorStep);
                UpdatePlayhead();
            }

            if (kb.oKey.wasPressedThisFrame)
            {
                player.Loop = !player.Loop;
                changed = true;
            }

            if (kb.aKey.wasPressedThisFrame)
            {
                riff.ampOn = !riff.ampOn;
                player.AmpOn = riff.ampOn;
                unsaved = true;
                changed = true;
            }

            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) changed |= ChangeTempo(-TempoChange);
            if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) changed |= ChangeTempo(TempoChange);

            if (changed) Redraw();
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

        bool ChangeTempo(int change)
        {
            riff.tempo = Mathf.Clamp(riff.tempo + change, Riff.MinTempo, Riff.MaxTempo);
            unsaved = true;
            return true;
        }

        bool MoveCursor(int dString, int dStep)
        {
            int s = cursorString + dString;
            int step = cursorStep + dStep;

            // Moving off the top or bottom of a row goes to the row above or below, if there is one.
            int rowChange = s < 0 ? -1 : s >= riff.StringCount ? 1 : 0;
            int stepInNextRow = step + rowChange * gridView.StepsPerRow;
            if (rowChange != 0 && stepInNextRow >= 0 && stepInNextRow < riff.StepCount)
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

            riff.SetFret(cursorString, cursorStep, fret);
            Edited($"Fret {fret}");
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
        }

        string BuildReadout()
        {
            int spm = riff.StepsPerMeasure;
            int measure = cursorStep / spm + 1;
            int beat = cursorStep % spm / riff.stepsPerBeat + 1;
            int sixteenth = cursorStep % riff.stepsPerBeat + 1;

            var sb = new StringBuilder();
            sb.AppendLine($"Riff: {(riffName == "" ? "untitled" : riffName)}{(unsaved ? " (unsaved)" : "")}    " +
                          $"Save (S)    Open (F)    New (N)    Genre: {(riff.genre == Genres.None ? "none" : riff.genre)} (G)    Measures: {riff.measures} (M)    {notice}");
            sb.AppendLine($"{(player.IsPlaying ? "Playing" : "Stopped")} (Space)    Tempo {riff.tempo} (- and =)    " +
                          $"Loop {(player.Loop ? "on" : "off")} (O)    Amp {(player.AmpOn ? "on" : "off")} (A)    Home: back to start{(RoomVisit.IsAway ? "    Back to the room (Esc)" : "")}");
            sb.AppendLine($"String {cursorString + 1} ({Riff.NoteName(riff.tuning[cursorString])})    " +
                          $"Step {cursorStep + 1}/{riff.StepCount}    " +
                          $"Measure {measure}, beat {beat}, 16th {sixteenth}");
            sb.AppendLine($"Cell: {DescribeCell(cursorString, cursorStep)}" +
                          (stage != null ? $"    Guitar: {stage.Guitar.guitarName}, {riff.maxFret} frets (I)    Player: {stage.Current.name} (C)    View (Z)" : ""));
            sb.AppendLine();
            sb.Append("<mspace=0.6em>").Append(riff.ToAsciiTab()).Append("</mspace>");
            return sb.ToString();
        }

        string DescribeCell(int s, int step)
        {
            TabCell cell = riff.Get(s, step);
            switch (cell.type)
            {
                case CellType.Fret:
                    int steps = riff.GetDurationSteps(s, step);
                    return $"Fret {cell.fret} = {Riff.NoteName(riff.GetPitch(s, cell.fret))}, " +
                           $"lasts {steps} sixteenth{(steps == 1 ? "" : "s")}";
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
            Debug.Log($"[Tab] {action} at string {cursorString + 1}, step {cursorStep + 1}\n{riff.ToAsciiTab()}");
        }
    }
}
