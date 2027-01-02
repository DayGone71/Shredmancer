using System;
using System.Collections.Generic;
using Shredmancer.Controls;
using Shredmancer.Songs;
using Shredmancer.Tab;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shredmancer.Playing
{
    // Writing the keys of a riff yourself. It starts with the automatic chart, and remembers both (see ChartBook).
    // The practice screen opens it, for the riff or the song that's on. A chart belongs to a riff, so
    // changing it changes every song that plays that riff.
    //   Letters          the keys for this note. On Easy it's one key, on the others one for each row.
    //   F7               open: an empty box, you only strum. Again moves it to the other row. On the other levels
    //                    the first key of a row does that.
    //   Left, Right      to the next note      Up, Down   to the next measure      or click a note
    //   Delete           no key: the note comes along with the key before it
    //   Enter            back to the automatic key
    //   Space   listen          - =   how fast          F6   snare on every key
    //   [ ]     other riff      F2    level             F3, F4   undo, redo        F5   all automatic
    //   Esc     save, and back to playing
    public class ChartEditor : MonoBehaviour, IBeforeLeaving
    {
        const int SpeedChange = 10, Slowest = 30, Fastest = 150; // percent
        const float FirstRepeat = 0.35f, NextRepeat = 0.07f;     // seconds, for holding an arrow key
        const double StartDelay = 0.1;

        // One riff you can write keys for.
        class Part
        {
            public string name;
            public Riff riff;
        }

        class Memory
        {
            public string[] automatic, yours;
            public int cursor;
        }

        static readonly Key[][] FretKeyCodes = Array.ConvertAll(FretKeys.Names, row => Array.ConvertAll(row.ToCharArray(),
            name => (Key)Enum.Parse(typeof(Key), char.IsDigit(name) ? "Digit" + name : name.ToString())));

        readonly List<KeyButton> buttons = new List<KeyButton>();
        readonly List<Part> parts = new List<Part>();
        readonly List<Memory> undo = new List<Memory>(), redo = new List<Memory>();
        ChartSheet sheet;
        TMP_Text title, about, noteText, message, speedText, partText;
        KeyButton levelButton, listenButton, tickButton, undoButton, redoButton, resetButton, openButton;
        TabPlayer guitar, ticks;
        AmpSettings amp;
        Action<PlayLevel> closed;

        int part;
        PlayLevel level;
        ChartBook.Entry entry;
        int cursor;           // a step with a note, or -1 if the riff is empty
        int speed = 100;
        bool unsaved, tickOn = true;
        Riff beat;            // the ticks, while you're listening
        int openedFrame = -1; // the key that opened this isn't meant for a note
        Key repeating = Key.None;
        float repeatIn;

        Riff riff => parts[part].riff;
        string Name => parts[part].name;

        // It's on a canvas of its own, and hidden until you open it.
        public static ChartEditor Create(AmpSettings amp)
        {
            var canvasObject = new GameObject("Chart Editor", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            MusicScreens.FitCanvas(canvasObject.GetComponent<CanvasScaler>());
            var editor = canvasObject.AddComponent<ChartEditor>();
            editor.amp = amp;
            editor.BuildScreen();
            canvasObject.SetActive(false);
            return editor;
        }

        // ---------- Opening and closing ----------

        // closed is called when you go back, with the level you were on.
        public void OpenRiff(string name, Riff written, PlayLevel startLevel, Action<PlayLevel> closed)
        {
            parts.Clear();
            parts.Add(new Part { name = name, riff = written });
            Open(startLevel, closed);
        }

        // Every riff that guitar plays, in the order they come up. The one in fromSection is first on the screen.
        public void OpenSong(Song song, int track, int fromSection, PlayLevel startLevel, Action<PlayLevel> closed)
        {
            parts.Clear();
            string instrument = song.tracks[track].instrument;
            int first = -1;
            for (int s = 0; s < song.sections.Count; s++)
                foreach (SongBar bar in song.sections[s].bars[track])
                {
                    if (bar.IsEmpty) continue;
                    int index = parts.FindIndex(known => known.name == bar.block);
                    if (index < 0)
                    {
                        index = parts.Count;
                        parts.Add(new Part { name = bar.block, riff = song.GetBlock(instrument, bar.block) });
                    }
                    if (first < 0 && s >= fromSection) first = index;
                }
            Open(startLevel, closed, Mathf.Max(0, first));
        }

        void Open(PlayLevel startLevel, Action<PlayLevel> whenClosed, int firstPart = 0)
        {
            closed = whenClosed;
            level = startLevel;
            part = firstPart;
            gameObject.SetActive(true);
            openedFrame = Time.frameCount;
            if (guitar == null)
            {
                guitar = NewPlayer("Chart Guitar");
                ticks = NewPlayer("Chart Ticks");
            }
            Load();
        }

        TabPlayer NewPlayer(string name)
        {
            var player = new GameObject(name, typeof(AudioSource)).AddComponent<TabPlayer>();
            player.SetAmp(amp);
            return player;
        }

        void Close()
        {
            StopListening();
            if (!Save()) return; // it says why
            gameObject.SetActive(false);
            closed(level);
        }

        // The menu (F1) goes somewhere else.
        public void BeforeLeaving(Action leave)
        {
            StopListening();
            if (Save()) leave();
        }

        void Load()
        {
            StopListening();
            entry = ChartBook.Open(Name, riff, level, out string problem);
            undo.Clear();
            redo.Clear();
            unsaved = false;
            cursor = -1;
            sheet.Load(riff);
            Step(1);
            message.text = problem != "" ? $"Couldn't read your saved keys, so these are the automatic ones: {problem}. Saving replaces that file."
                         : entry.outdated.Count > 0 ? $"The riff has changed since you wrote these keys, so measure {string.Join(", ", entry.outdated.ConvertAll(m => (m + 1).ToString()))} is automatic again."
                         : entry.IsChanged ? "These are your saved keys." : "This is the automatic chart. Change what you like.";
            ShowAll();
        }

        // Returns false if it couldn't be written.
        bool Save()
        {
            if (!unsaved) return true;
            try
            {
                ChartBook.Save(Name, riff, level, entry);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Charts] Couldn't save the keys of \"{Name}\": {e.Message}");
                message.text = $"Couldn't save: {e.Message}";
                return false;
            }
            unsaved = false;
            return true;
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (GameMenu.IsOpen) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && Time.frameCount != openedFrame) ReadKeys(kb);
            if (!gameObject.activeSelf) return;
            bool listening = guitar.IsPlaying;
            sheet.ShowPlaying(listening ? guitar.CurrentStep : -1);
            listenButton.SetOn(listening);
        }

        void ReadKeys(Keyboard kb)
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (KeyButton.HandleKeys(kb, buttons)) return;
            if (Repeats(kb, Key.LeftArrow)) Step(-1);
            if (Repeats(kb, Key.RightArrow)) Step(1);
            if (Repeats(kb, Key.UpArrow)) StepMeasure(-1);
            if (Repeats(kb, Key.DownArrow)) StepMeasure(1);

            for (int row = 0; row < FretKeys.RowsFor(level); row++)
                for (int column = 0; column < FretKeys.ColumnsFor(level, row); column++)
                    if (kb[FretKeyCodes[row][column]].wasPressedThisFrame) Press(FretKeys.Names[row][column]);
        }

        // True when it's pressed, and again and again while it's held.
        bool Repeats(Keyboard kb, Key key)
        {
            if (kb[key].wasPressedThisFrame)
            {
                repeating = key;
                repeatIn = FirstRepeat;
                return true;
            }
            if (repeating != key) return false;
            if (!kb[key].isPressed)
            {
                repeating = Key.None;
                return false;
            }
            repeatIn -= Time.unscaledDeltaTime;
            if (repeatIn > 0f) return false;
            repeatIn = NextRepeat;
            return true;
        }

        // ---------- Moving ----------

        void Step(int by)
        {
            for (int step = cursor + by; step >= 0 && step < riff.StepCount; step += by)
                if (entry.yours[step] != ChartKeys.NoNote)
                {
                    GoTo(step);
                    return;
                }
        }

        // To the first note at or after the same place in another measure.
        void StepMeasure(int by)
        {
            if (cursor < 0) return;
            long tick = riff.StartOf(cursor) + by * riff.TicksPerMeasure;
            if (tick < 0 || tick >= riff.TickCount) return;
            int wanted = riff.StepAt(tick);
            if (riff.StartOf(wanted) < tick) wanted++;
            while (wanted < riff.StepCount && entry.yours[wanted] == ChartKeys.NoNote) wanted++;
            if (wanted < riff.StepCount) GoTo(wanted);
        }

        void GoTo(int step)
        {
            cursor = step;
            sheet.SetCursor(cursor);
            ShowNote();
        }

        void Clicked(int step)
        {
            // The nearest note, since they're easier to hit that way.
            for (int away = 0; away < 4; away++)
                foreach (int there in new[] { step - away, step + away })
                    if (there >= 0 && there < riff.StepCount && entry.yours[there] != ChartKeys.NoNote)
                    {
                        GoTo(there);
                        return;
                    }
        }

        // ---------- Changing ----------

        void Press(char name)
        {
            if (cursor >= 0) Change(ChartKeys.Toggle(entry.yours[cursor], name, level));
        }

        void TakeAway()
        {
            if (cursor >= 0) Change(ChartKeys.Covered);
        }

        void MakeOpen()
        {
            if (cursor >= 0 && level == PlayLevel.Easy) Change(ChartKeys.ToggleOpen(entry.yours[cursor]));
        }

        void BackToAutomatic()
        {
            if (cursor >= 0) Change(entry.automatic[cursor]);
        }

        void Change(string keys)
        {
            if (entry.yours[cursor] == keys) return;
            Remember();
            entry.yours[cursor] = keys;
            Changed();
        }

        void AllAutomatic()
        {
            StopListening();
            string[] newest = ChartKeys.Of(ChartBook.Automatic(Name, riff, level));
            Remember();
            entry.automatic = newest;
            entry.yours = (string[])newest.Clone();
            Changed();
            message.text = "Everything is automatic again. F3 brings your keys back.";
        }

        Memory Now() => new Memory { automatic = (string[])entry.automatic.Clone(), yours = (string[])entry.yours.Clone(), cursor = cursor };

        void Remember()
        {
            undo.Add(Now());
            redo.Clear();
        }

        void GoBack(List<Memory> from, List<Memory> to)
        {
            if (from.Count == 0) return;
            to.Add(Now());
            Memory memory = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            entry.automatic = memory.automatic;
            entry.yours = memory.yours;
            cursor = memory.cursor;
            Changed();
        }

        void Changed()
        {
            unsaved = true;
            message.text = "";
            PutTicks();
            ShowAll();
        }

        // ---------- Listening ----------

        void Listen()
        {
            if (guitar.IsPlaying) StopListening();
            else if (cursor >= 0) StartListening(riff.MeasureOf(cursor));
        }

        // The whole riff, round and round, with a snare hit wherever there's a key to play.
        void StartListening(int fromMeasure)
        {
            int tempo = Mathf.Max(1, Mathf.RoundToInt(riff.tempo * speed / 100f));
            Riff atSpeed = riff.WithMeasures(riff.measures);
            atSpeed.tempo = tempo;
            guitar.Load(atSpeed);
            guitar.Loop = true;

            var starts = new long[riff.StepCount];
            for (int step = 0; step < starts.Length; step++) starts[step] = riff.StartOf(step);
            beat = new Riff(Instruments.TuningFor(Instruments.Drums), riff.measures, Riff.DefaultMaxFret, riff.beatsPerMeasure, starts)
            {
                instrument = Instruments.Drums, ampOn = false, tempo = tempo
            };
            PutTicks();
            ticks.Load(beat);
            ticks.Loop = true;

            double start = AudioSettings.dspTime + StartDelay;
            guitar.PlayAt(start, riff.FirstStepOf(fromMeasure));
            ticks.PlayAt(start, riff.FirstStepOf(fromMeasure));
        }

        // The sound reads this riff while it plays, so changes can be heard right away.
        void PutTicks()
        {
            if (beat == null || beat.StepCount != riff.StepCount) return;
            int snare = Array.IndexOf(beat.tuning, Instruments.Snare);
            for (int step = 0; step < riff.StepCount; step++)
                if (tickOn && ChartKeys.IsKey(entry.yours[step])) beat.SetFret(snare, step, 0);
                else beat.SetRest(snare, step);
        }

        void StopListening()
        {
            if (guitar == null || !guitar.IsPlaying) return;
            guitar.Stop();
            ticks.Stop();
        }

        void TurnSpeed(int by)
        {
            speed = Mathf.Clamp(speed + by * SpeedChange, Slowest, Fastest);
            if (guitar.IsPlaying) StartListening(riff.MeasureOf(Mathf.Min(guitar.CurrentStep, riff.StepCount - 1)));
            ShowSettings();
        }

        // ---------- What to work on ----------

        void NextPart(int by)
        {
            if (parts.Count < 2 || !Save()) return;
            part = (part + by + parts.Count) % parts.Count;
            Load();
        }

        void NextLevel()
        {
            if (!Save()) return;
            level = (PlayLevel)(((int)level + 1) % 4);
            Load();
        }

        // ---------- What it looks like ----------

        void ShowAll()
        {
            sheet.Show(entry.automatic, entry.yours, level);
            sheet.SetCursor(cursor);
            ShowNote();
            ShowSettings();
        }

        void ShowSettings()
        {
            title.text = Name;
            int notes = 0, keys = 0, changes = 0;
            for (int i = 0; i < entry.yours.Length; i++)
            {
                if (entry.yours[i] != ChartKeys.NoNote) notes++;
                if (ChartKeys.IsKey(entry.yours[i])) keys++;
                if (entry.yours[i] != entry.automatic[i]) changes++;
            }
            about.text = $"{level}, {riff.tempo} bpm: {keys} keys for {notes} notes, {(changes == 0 ? "all automatic" : $"<color=#FF8C1A>{changes} changed by you</color>")}";
            levelButton.SetLabel(level.ToString());
            tickButton.SetLabel(tickOn ? "Snare on" : "Snare off");
            speedText.text = $"Speed {speed}%";
            partText.text = parts.Count < 2 ? "Only riff" : $"Riff {part + 1} of {parts.Count}";
            undoButton.SetUsable(undo.Count > 0);
            redoButton.SetUsable(redo.Count > 0);
            openButton.SetUsable(level == PlayLevel.Easy);
            resetButton.SetUsable(entry.IsChanged);
        }

        void ShowNote()
        {
            if (cursor < 0)
            {
                noteText.text = "There are no notes in this riff.";
                return;
            }
            string keys = entry.yours[cursor], automatic = entry.automatic[cursor], what;
            if (ChartKeys.IsKey(keys))
            {
                int covered = 0;
                for (int i = cursor + 1; i < ChartKeys.EndOf(entry.yours, cursor); i++)
                    if (entry.yours[i] == ChartKeys.Covered) covered++;
                what = $"{(Array.TrueForAll(keys.ToCharArray(), key => ChartKeys.IsOpen(key, level)) ? "open, just strum" : "hold " + ChartKeys.InWords(keys, level))}{(covered == 0 ? "" : covered == 1 ? ", and the next note comes along" : $", and the next {covered} notes come along")}";
            }
            else
            {
                int by = ChartKeys.CoveredBy(entry.yours, cursor);
                what = by >= 0 ? $"no key, it comes along with the {ChartKeys.InWords(entry.yours[by], level)} before it"
                               : "no key, and none before it, so it's silent the first time around";
            }
            string place = ChartKeys.PlaceName(riff, cursor);
            string before = keys == automatic ? "" : $"     <color=#FF8C1A>automatic: {(ChartKeys.IsKey(automatic) ? ChartKeys.InWords(automatic, level) : "no key")}</color>";
            noteText.text = $"{char.ToUpperInvariant(place[0])}{place.Substring(1)}     {ChartKeys.NotesAt(riff, cursor)}     {what}{before}";
        }

        void BuildScreen()
        {
            RectTransform root = Draw.NewScreen("Screen", transform);
            title = Draw.ShrinkToFit(Draw.NewText("Title", root, 60f, 14f, 440f, 50f, 38f, TextAlignmentOptions.Left), 20f);
            title.color = Draw.Orange;
            about = Draw.ShrinkToFit(Draw.NewText("About", root, 60f, 64f, 440f, 30f, 20f, TextAlignmentOptions.Left), 12f);
            about.color = Draw.Bone;

            var chart = new ButtonGroup(root, buttons, 520f, 14f, 660f, 3, 1, "CHART");
            chart.Add(Key.Escape, "Esc", "Save, play it", Close).SetOn(true);
            levelButton = chart.Add(Key.F2, "F2", "", NextLevel);
            partText = chart.AddDial(Key.LeftBracket, "[", Key.RightBracket, "]", NextPart);
            var listen = new ButtonGroup(root, buttons, 1190f, 14f, 670f, 3, 1, "LISTEN");
            listenButton = listen.Add(Key.Space, "Space", "Listen", Listen);
            tickButton = listen.Add(Key.F6, "F6", "", () => { tickOn = !tickOn; PutTicks(); ShowSettings(); });
            speedText = listen.AddDial(Key.Minus, "-", Key.Equals, "=", TurnSpeed, Key.NumpadMinus, Key.NumpadPlus);

            sheet = new ChartSheet(root, 60f, 112f, 1800f, Clicked);

            const float Bottom = 112f + ChartSheet.Height + 6f;
            noteText = Draw.ShrinkToFit(Draw.NewText("Note", root, 60f, Bottom, 1800f, 32f, 24f, TextAlignmentOptions.Left), 14f);
            noteText.color = Draw.Bone;
            message = Draw.ShrinkToFit(Draw.NewText("Message", root, 1000f, Bottom + 46f, 860f, 60f, 20f, TextAlignmentOptions.Left), 12f);
            message.color = Draw.Orange;
            var change = new ButtonGroup(root, buttons, 60f, Bottom + 36f, 920f, 6, 1, "THIS NOTE AND THE WHOLE CHART");
            change.Add(Key.Delete, "Del", "No key", TakeAway, Key.Backspace);
            openButton = change.Add(Key.F7, "F7", "Open", MakeOpen);
            change.Add(Key.Enter, "Enter", "Automatic", BackToAutomatic, Key.NumpadEnter);
            undoButton = change.Add(Key.F3, "F3", "Undo", () => GoBack(undo, redo));
            redoButton = change.Add(Key.F4, "F4", "Redo", () => GoBack(redo, undo));
            resetButton = change.Add(Key.F5, "F5", "Start over", AllAutomatic);

            TMP_Text help = Draw.NewText("Help", root, 60f, 1048f, 1800f, 26f, 18f, TextAlignmentOptions.Left);
            help.color = Draw.Faint;
            help.text = "Arrows or a click: choose a note     Letters: set its key     Empty box: open, just strum     A bar shows which notes come along with a key     Small letters underneath: the automatic chart     F1: menu";
        }
    }
}
