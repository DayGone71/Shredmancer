using System;
using System.Collections.Generic;
using System.Linq;
using Shredmancer.Controls;
using Shredmancer.Music;
using Shredmancer.Room;
using Shredmancer.Tab;
using Shredmancer.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Shredmancer.Songs
{
    // The Composer: combines riffs, bass lines and drum parts into a song.
    // Owns the song and the cursor, turns key presses into edits, and tells the view and the player.
    // The keys and their buttons are in BuildButtons; the ones that are also in the tab editor do the same there.
    // MusicScreens makes this and switches between it and the tab editor.
    public class ComposerController : MonoBehaviour
    {
        [Tooltip("The knobs of every amp in the song. Changes are heard the next time a song is opened.")]
        public AmpSettings amp = new AmpSettings();

        const string WriteNew = "Write a new one...";
        const string NoName = "untitled";
        const int TempoChange = 5;
        const int UndoSteps = 100;

        static readonly Key[] DigitKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };

        class Snapshot { public Song song; public int track, measure; }

        Song song;
        string songName = "";
        bool unsaved, isRecovered;
        int track, measure; // the cursor
        string notice = "";
        readonly Dictionary<string, string> lastPlaced = new Dictionary<string, string>(); // per instrument
        readonly List<Snapshot> undo = new List<Snapshot>();

        SongPlayer player;
        SongPartPanel panel;
        ComposerView view;
        DrummerVisit visit;   // not null while a drummer is offering parts
        DrummerVisit asideVisit; // the last one you walked away from, so you can go back to it
        SongLoop loopBeforeVisit;
        int shownMeasure = -1, shownStep = -1; // of the playhead, -1 when stopped

        MusicScreens screens;
        DrummerPanel drummerPanel;
        readonly List<KeyButton> buttons = new List<KeyButton>();
        readonly List<KeyButton> sharedKeys = new List<KeyButton>(); // buttons whose key belongs to the drummer while he's here
        KeyButton playButton, loopButton, placeButton, changeButton, kindButton, meterButton, undoButton, renameButton;
        TMP_Text tempoText, lengthText, visitHint;

        public Song CurrentSong => song;
        public string SongName => songName;

        SongSection Section => song.sections[song.SectionAt(measure, out _)];
        int SectionIndex => song.SectionAt(measure, out _);

        void Start()
        {
            screens = MusicScreens.Current;
            if (screens == null)
            {
                // This is the old Composer scene. The Composer lives in the tab editor's scene now.
                MusicScreens.StartWith(Places.Songs);
                SceneManager.LoadScene(Places.MusicScene);
                return;
            }

            player = new GameObject("Song Sound", typeof(AudioSource)).AddComponent<SongPlayer>();
            view = ComposerView.Create(transform, OnClicked, ToggleMute);
            BuildButtons();
            panel = SongPartPanel.Create(transform); // after the view, so it's on top

            if (ComposerSession.Song == null) ShowSong(Song.CreateNew(), "");
            else TakeBackSong();
        }

        // ---------- The buttons ----------

        void BuildButtons()
        {
            const float Right = 852f, Wide = 1028f, Half = 508f;
            Transform root = view.transform, below = view.Below;

            MusicScreens.AddSwitch(root, buttons, Places.Songs, Own(() => screens.Show(Places.Riffs)));
            MusicScreens.AddFileButton(root, buttons, 0, Key.N, "New", Own(() => IfOkToLeave(() => ShowSong(Song.CreateNew(), ""))));
            Shared(MusicScreens.AddFileButton(root, buttons, 1, Key.F, "Open", Own(() => IfOkToLeave(() => panel.AskFromList("SONGS", SongStorage.List(), songName, OpenSong)))));
            Shared(MusicScreens.AddFileButton(root, buttons, 2, Key.S, "Save", Own(() => panel.AskName(songName, SaveSong, "song", SongStorage.Exists))));
            undoButton = MusicScreens.AddFileButton(root, buttons, 3, Key.U, "Undo", UndoOrTakeBack);

            float y = 44f;
            var play = new ButtonGroup(below, buttons, Right, y, Wide, 4, 1, "PLAY");
            play.SetTitle("PLAY", "click an instrument's name, or press its number, to mute it");
            playButton = play.Add(Key.Space, "Space", "", PlayOrStop);
            loopButton = play.Add(Key.O, "O", "", Own(NextLoop));

            y += ButtonGroup.HeightFor(1) + 12f;
            var here = new ButtonGroup(below, buttons, Right, y, Half, 2, 4, "THIS MEASURE");
            here.SetTitle("THIS MEASURE", "arrows or click: move");
            placeButton = Shared(here.Add(Key.Enter, "Enter", "", Own(AskForBlock), Key.NumpadEnter));
            changeButton = here.Add(Key.E, "E", "", Own(ChangeBlock));
            here.Add(Key.R, "R", "Repeat to the end", Own(() => Edit(Repeat)));
            here.Add(Key.Delete, "Del", "Clear", Own(ClearMeasure), Key.Backspace);
            here.Add(Key.B, "B", "Bass follows guitar", Own(BassFollowsGuitar));
            Shared(here.Add(Key.V, "V", "Ask Vargoth for drums", AskDrummer));

            renameButton = here.Add(Key.F2, "F2", "Rename the block", Own(RenameBlock));

            var section = new ButtonGroup(below, buttons, Right + Wide - Half, y, Half, 2, 4, "THIS SECTION");
            section.SetTitle("THIS SECTION", "Page Up and Page Down: move");
            kindButton = Shared(section.Add(Key.K, "K", "", Own(() => panel.AskFromList("SECTION", SectionKinds.All.ToList(), Section.kind, kind => Edit(() => { Section.kind = kind; return true; })))));
            meterButton = section.Add(Key.T, "T", "", Own(AskForMeter));
            tempoText = section.AddDial(Key.Minus, "-", Key.Equals, "=", Own(by => ChangeTempo(by * TempoChange)), Key.NumpadMinus, Key.NumpadPlus);
            lengthText = section.AddDial(Key.LeftBracket, "[", Key.RightBracket, "]", Own(ChangeLength));
            section.Add(Key.I, "I", "Insert a new one", Own(() => panel.AskFromList("NEW SECTION", SectionKinds.All.ToList(), SectionKinds.Verse, InsertSection)));
            section.Add(Key.D, "D", "Duplicate", Own(DuplicateSection));
            section.AddDial(Key.Comma, ",", Key.Period, ".", Own(MoveSection)).text = "Move it";
            section.Add(Key.X, "X", "Remove", Own(RemoveSection));

            visitHint = Draw.NewText("Hint", below, Right, y + ButtonGroup.HeightFor(4) + 8f, Wide, 56f, 19f, TextAlignmentOptions.TopLeft);
            visitHint.color = Draw.Orange;
            visitHint.text = "All of these still work. Use one and Vargoth steps aside, without changing your song.\nV brings him back where you left off.";

            drummerPanel = new DrummerPanel(below, 40f, 44f, ComposerView.BelowHeight - 44f, new DrummerPanel.Actions
            {
                select = index => { visit.Select(index); TryOffer(); },
                change = layer => Suggest(visit.Change(layer), "There's nothing else he can play there."),
                keep = layer => { visit.ToggleKept(layer); DrawTexts(); },
                busier = more => Suggest(visit.ChangeBusyness(more), more ? "He only has two hands and two feet." : "It doesn't get any calmer than this."),
                moreIdeas = () => Suggest(visit.AskForMore(), "He has nothing more to say about this riff."),
                takeBack = UndoOrTakeBack,
                accept = KeepOffer,
                sendAway = () => EndVisit("")
            });
        }

        KeyButton Shared(KeyButton button)
        {
            sharedKeys.Add(button);
            return button;
        }

        // For everything you do to your own song: if a drummer is here, he steps aside first.
        Action Own(Action action) => () =>
        {
            bool wasHere = StepAside();
            action();
            if (wasHere && notice == "") Say(AsideNotice);
        };

        Action<int> Own(Action<int> action) => by => Own(() => action(by))();

        void ShowSong(Song newSong, string name)
        {
            song = newSong;
            songName = name;
            unsaved = isRecovered = false;
            track = measure = 0;
            notice = "";
            undo.Clear();
            asideVisit = null;
            player.Load(song, amp);
            DrawSong();
        }

        // ---------- To the tab editor and back ----------

        // The song you were working on before you went somewhere else in the game.
        void TakeBackSong()
        {
            ShowSong(ComposerSession.Song, ComposerSession.SongName);
            unsaved = ComposerSession.Unsaved;
            isRecovered = ComposerSession.IsRecovered;
            track = ComposerSession.Track;
            measure = ComposerSession.Measure;
            Shown();
        }

        // MusicScreens calls this when the Composer is back on the screen.
        public void Shown()
        {
            if (song == null) return; // it hasn't started yet
            MusicScreens.BlockRequest request = screens.Request;
            SongStorage.UseLatestRiffs(song, new List<string>());
            notice = "";

            if (request?.savedAs != null)
            {
                unsaved = true;
                // A new block, or one saved under another name, goes where you asked for it.
                if (request.savedAs != request.name && request.measure < song.MeasureCount)
                {
                    track = request.track;
                    measure = request.measure;
                    PlaceBlock(request.savedAs);
                }
            }
            if (request != null && !screens.HasUnsavedRiff) screens.ForgetRequest();
            else if (request != null)
            {
                bool wasSaved = request.savedAs != null;
                if (wasSaved) request.name = request.savedAs; // it's in the song now
                request.savedAs = null;
                // That a saved version doesn't fit is more urgent.
                if (!wasSaved || OutdatedNotice() == "") notice = $"{(screens.RiffName == "" ? "Your new riff" : $"\"{screens.RiffName}\"")} has unsaved changes, so your song doesn't have them yet. Tab takes you back to it.";
            }
            player.Change(song);
            DrawSong();
        }

        // And this just before it goes off the screen.
        public void Hide()
        {
            if (StepAside()) notice = AsideNotice;
            player.Stop();
        }

        // Stays on the screen until every block is up to date or has a name of its own.
        string OutdatedNotice()
        {
            List<string> names = song.BlocksInUse().Where(block => song.WhyOutdated(block.instrument, block.name) != null).Select(block => block.name).ToList();
            return names.Count == 0 ? "" : $"<color=#FF5040>The new version of {string.Join(" and ", names)} doesn't fit, so this song still plays the old one. Go to a red block to fix it.</color>";
        }

        // Before going somewhere else in the game.
        public void KeepSong()
        {
            if (song == null) return; // you haven't been here
            StepAside(); // a part you were only listening to isn't kept
            ComposerSession.Song = song;
            ComposerSession.SongName = songName;
            ComposerSession.Unsaved = unsaved;
            ComposerSession.IsRecovered = isRecovered || (unsaved && !song.IsEmpty); // leaving makes a safety copy
            ComposerSession.Track = track;
            ComposerSession.Measure = measure;
        }

        void OpenInTabEditor(string instrument, string name, Riff riff)
        {
            var request = new MusicScreens.BlockRequest { instrument = instrument, name = name, riff = riff, track = track, measure = measure };
            if (!screens.WouldLoseRiff(request)) screens.Ask(request);
            else panel.Confirm($"{(screens.RiffName == "" ? "The riff you were writing" : $"\"{screens.RiffName}\"")} in the tab editor has unsaved changes.\nOpen this instead and lose them?", () => screens.Ask(request));
        }

        void WriteNewBlock()
        {
            string instrument = song.tracks[track].instrument;
            var empty = new Riff(Instruments.TuningFor(instrument), 2) { instrument = instrument, tempo = Section.tempo, ampOn = instrument == Instruments.Guitar };
            OpenInTabEditor(instrument, "", empty.WithMeter(Section.beatsPerMeasure));
        }

        void ChangeBlock()
        {
            SongBar bar = song.BarAt(track, measure);
            if (bar.IsEmpty)
            {
                WriteNewBlock();
                return;
            }
            string instrument = song.tracks[track].instrument;
            OpenInTabEditor(instrument, bar.block, song.GetBlock(instrument, bar.block));
        }

        // ---------- Naming blocks ----------

        public string SuggestName(string instrument, string current) =>
            song == null || songName == "" ? null : PartNames.Suggest(songName, Section.kind, instrument, song, current);

        void RenameBlock()
        {
            SongBar bar = song.BarAt(track, measure);
            if (bar.IsEmpty) Say("There's no block here to rename.");
            else if (IsOutdated(bar)) AskToKeepOldVersion(song.tracks[track].instrument, bar.block);
            else screens.AskToRename(panel, song.tracks[track].instrument, bar.block, Say);
        }

        bool IsOutdated(SongBar bar) => song.WhyOutdated(song.tracks[track].instrument, bar.block) != null;

        // The song's old version becomes a part of its own, next to the changed riff.
        void AskToKeepOldVersion(string instrument, string name)
        {
            panel.AskNewName("", to =>
            {
                Riff old = song.GetBlock(instrument, name);
                try
                {
                    SongPartStorage.Save(old, to);
                }
                catch (Exception e)
                {
                    Say($"Couldn't save \"{to}\": {e.Message}");
                    return;
                }
                Edit(() =>
                {
                    song.RenameBlock(instrument, name, to);
                    song.SetBlock(to, old); // no longer an old version of something else
                    notice = $"The old version is now a part of its own, \"{to}\". \"{name}\" is the new one.";
                    return true;
                });
            }, "old version", to => PartRenamer.IsTaken(instrument, to, song), SuggestName(instrument, ""));
        }

        // Also in what Undo goes back to, so it can't bring back a name that's gone.
        public void PartsRenamed(List<PartRenamer.Change> changes)
        {
            if (song == null) return; // you haven't been here
            PartRenamer.Apply(changes, song);
            foreach (Snapshot snapshot in undo) PartRenamer.Apply(changes, snapshot.song);
            if (asideVisit != null) PartRenamer.Apply(changes, asideVisit.original);
            foreach (PartRenamer.Change change in changes)
            {
                if (lastPlaced.TryGetValue(change.instrument, out string last) && last == change.from) lastPlaced[change.instrument] = change.to;
                if (change.instrument == Instruments.Guitar) asideVisit?.RiffRenamed(change.from, change.to);
            }
            if (!gameObject.activeSelf) return; // it's all drawn again when you come back
            player.Change(song);
            DrawSong();
        }

        // ---------- Blocks ----------

        void AskForBlock()
        {
            string instrument = song.tracks[track].instrument;
            // Start on the block that's here, or the one you used last.
            string current = song.BarAt(track, measure).block;
            if (current == null && !lastPlaced.TryGetValue(instrument, out current))
                current = SongPartStorage.List(instrument).FirstOrDefault() ?? "";
            panel.AskWhichRiff(current, choice =>
            {
                if (choice == WriteNew) WriteNewBlock();
                else PlaceBlock(choice);
            }, WriteNew, instrument, Section.IsEmpty ? 0 : Section.beatsPerMeasure);
        }

        void PlaceBlock(string name)
        {
            Riff riff;
            try
            {
                riff = SongPartStorage.Load(name, song.tracks[track].instrument);
            }
            catch (Exception e)
            {
                Say($"Couldn't open \"{name}\": {e.Message}");
                return;
            }

            Edit(() =>
            {
                // If this is a new version that doesn't fit where the song plays the old one, the two can't share a name.
                Riff old = song.Plays(riff.instrument, name) ? song.GetBlock(riff.instrument, name) : null;
                string oldName = null;
                if (old != null && SongStorage.WhyItDoesNotFit(riff, old) != "")
                {
                    oldName = PartNames.ForOldVersion(name, riff.instrument, song);
                    song.RenameBlock(riff.instrument, name, oldName);
                }

                string problem = song.Place(track, measure, name, riff);
                lastPlaced[riff.instrument] = name;
                if (problem != "")
                {
                    if (oldName != null) song.RenameBlock(riff.instrument, oldName, name);
                    notice = problem;
                    return false;
                }
                if (oldName != null && song.Plays(riff.instrument, oldName))
                {
                    song.SetBlock(oldName, old); // no longer marked
                    notice = $"This is the new version. The rest of the song still plays the old one, now called \"{oldName}\".";
                }
                return true;
            });
        }

        // Fills the empty bass measures of this section with the guitar's lowest notes.
        void BassFollowsGuitar()
        {
            int bass = song.tracks.FindIndex(item => item.instrument == Instruments.Bass);
            if (bass < 0) return;
            // The rhythm guitar comes last, and it's the one a bass player listens to.
            var guitars = Enumerable.Range(0, song.tracks.Count).Where(t => song.tracks[t].instrument == Instruments.Guitar).Reverse().ToArray();

            Edit(() =>
            {
                SongSection section = Section;
                bool changed = false;
                for (int m = 0; m < section.Measures; m++)
                {
                    if (!section.bars[bass][m].IsEmpty) continue;
                    int guitar = Array.FindIndex(guitars, t => !section.bars[t][m].IsEmpty);
                    if (guitar < 0) continue;
                    SongBar source = section.bars[guitars[guitar]][m];
                    string name = BassPartFor(source.block, section);
                    if (name == null) return changed; // the notice says why
                    section.bars[bass][m] = new SongBar { block = name, bar = source.bar };
                    changed = true;
                }
                if (!changed) notice = "There's no guitar here for the bass to follow, or the bass is already playing.";
                return changed;
            });
        }

        // The bass part that goes with a guitar riff. It's saved like any other, so you can rewrite it.
        string BassPartFor(string guitarBlock, SongSection section)
        {
            const string Ending = BassLine.NameEnding;
            string name = guitarBlock.Substring(0, Mathf.Min(guitarBlock.Length, SongPartStorage.MaxNameLength - Ending.Length)) + Ending;
            Riff guitar = song.GetBlock(Instruments.Guitar, guitarBlock);
            if (Fits(song.GetBlock(Instruments.Bass, name), guitar)) return name;
            try
            {
                if (SongPartStorage.Exists(name, Instruments.Bass)) // don't write over your own version
                {
                    Riff saved = SongPartStorage.Load(name, Instruments.Bass);
                    Riff inSong = song.Plays(Instruments.Bass, name) ? song.GetBlock(Instruments.Bass, name) : null;
                    if (!Fits(saved, guitar) || (inSong != null && SongStorage.WhyItDoesNotFit(saved, inSong) != ""))
                    {
                        notice = $"\"{name}\" is there already, but it doesn't fit the riff.";
                        return null;
                    }
                    song.SetBlock(name, saved);
                    return name;
                }
                Riff line = BassLine.Follow(guitar);
                SongPartStorage.Save(line, name);
                song.SetBlock(name, line);
                return name;
            }
            catch (Exception e)
            {
                notice = $"Couldn't make \"{name}\": {e.Message}";
                return null;
            }
        }

        static bool Fits(Riff bass, Riff guitar) =>
            bass != null && bass.beatsPerMeasure == guitar.beatsPerMeasure && bass.measures >= guitar.measures;

        // ---------- A drummer's ideas ----------

        // While the drummer is here, the song on screen is a trial version: every part you listen to is
        // written into a copy, and only the one you keep becomes an edit.
        // Anything you do to the song itself makes him step aside. Nothing is lost: ask again and he carries on.
        void AskDrummer()
        {
            if (visit != null)
            {
                Suggest(visit.AskForMore(), "He has nothing more to say about this riff.");
                return;
            }
            visit = DrummerVisit.Start(song, measure, Bandmate.Vargoth, asideVisit, out string problem);
            if (visit == null)
            {
                Say(problem);
                return;
            }
            asideVisit = null;
            loopBeforeVisit = player.Loop;
            player.Loop = SongLoop.Section;
            TryOffer();
            player.Play(visit.measure);
        }

        const string AsideNotice = "Vargoth stepped aside and took his part with him. V brings him back where you left off.";

        // Returns false if he wasn't here. The music keeps going, with your own drums.
        bool StepAside()
        {
            if (visit == null) return false;
            asideVisit = visit;
            BackToOwnSong();
            return true;
        }

        void TryOffer()
        {
            song = visit.WithPart(visit.TrialName());
            notice = "";
            player.SetMuted(song.tracks.FindIndex(item => item.instrument == Instruments.Drums), false); // you asked to hear him
            player.Change(song);
            DrawSong();
        }

        void Suggest(bool done, string otherwise)
        {
            if (done) TryOffer();
            else Say(otherwise);
        }

        void KeepOffer()
        {
            DrummerVisit kept = visit;
            string name;
            try
            {
                name = SaveNewDrumPart(kept.PartAsRiff(), kept.PartName());
            }
            catch (Exception e)
            {
                Say($"Couldn't save the part: {e.Message}");
                return;
            }
            EndVisit("");
            Edit(() =>
            {
                song = kept.WithPart(name);
                lastPlaced[Instruments.Drums] = name;
                notice = $"Kept as \"{name}\". Press E on it to change it.";
                return true;
            });
        }

        // Never writes over a part that's there already. If it's the very same part, that one is used.
        string SaveNewDrumPart(Riff part, string wanted)
        {
            string name = wanted, tab = part.ToAsciiTab();
            for (int number = 2; SongPartStorage.Exists(name, Instruments.Drums) || visit.original.GetBlock(Instruments.Drums, name) != null; number++)
            {
                if (IsSamePart(name, tab)) return name;
                name = $"{wanted} {number}";
            }
            SongPartStorage.Save(part, name);
            return name;
        }

        static bool IsSamePart(string name, string tab)
        {
            try
            {
                return SongPartStorage.Exists(name, Instruments.Drums) && SongPartStorage.Load(name, Instruments.Drums).ToAsciiTab() == tab;
            }
            catch (Exception)
            {
                return false; // a damaged file: leave it alone and use another name
            }
        }

        void EndVisit(string message)
        {
            player.Stop();
            notice = message;
            BackToOwnSong();
        }

        void BackToOwnSong()
        {
            song = visit.original;
            visit = null;
            player.Loop = loopBeforeVisit;
            player.Change(song);
            DrawSong();
        }

        // ---------- Sections ----------

        void InsertSection(string kind)
        {
            Edit(() =>
            {
                int index = SectionIndex;
                song.sections.Insert(index + 1, new SongSection(song.tracks.Count, Song.NewSectionMeasures)
                {
                    kind = kind, tempo = Section.tempo, beatsPerMeasure = Section.beatsPerMeasure
                });
                measure = song.FirstMeasureOf(index + 1);
                return true;
            });
        }

        void DuplicateSection()
        {
            Edit(() =>
            {
                int index = SectionIndex;
                song.sections.Insert(index + 1, song.sections[index].Copy());
                measure = song.FirstMeasureOf(index + 1);
                return true;
            });
        }

        void RemoveSection()
        {
            Edit(() =>
            {
                if (song.sections.Count == 1)
                {
                    notice = "A song needs at least one section.";
                    return false;
                }
                int index = SectionIndex;
                song.sections.RemoveAt(index);
                measure = song.FirstMeasureOf(Mathf.Min(index, song.sections.Count - 1));
                return true;
            });
        }

        void MoveSection(int by)
        {
            Edit(() =>
            {
                int index = song.SectionAt(measure, out int inside), target = index + by;
                if (target < 0 || target >= song.sections.Count) return false;
                SongSection section = song.sections[index];
                song.sections.RemoveAt(index);
                song.sections.Insert(target, section);
                measure = song.FirstMeasureOf(target) + inside;
                return true;
            });
        }

        void ChangeLength(int by)
        {
            Edit(() =>
            {
                int index = song.SectionAt(measure, out int inside);
                int count = song.sections[index].Measures + by;
                if (count < 1 || count > Song.MaxMeasuresInSection) return false;
                song.sections[index].SetMeasures(count);
                measure = song.FirstMeasureOf(index) + Mathf.Min(inside, count - 1);
                return true;
            });
        }

        void ChangeTempo(int by)
        {
            int tempo = Mathf.Clamp(Section.tempo + by, Riff.MinTempo, Riff.MaxTempo);
            if (tempo != Section.tempo) Edit(() => { Section.tempo = tempo; return true; });
        }

        void AskForMeter()
        {
            List<string> choices = Riff.Meters.Select(beats => beats + "/4").ToList();
            panel.AskFromList("TIME SIGNATURE", choices, Section.beatsPerMeasure + "/4", choice =>
            {
                int beats = Riff.Meters[choices.IndexOf(choice)];
                if (beats == Section.beatsPerMeasure) return;
                if (Section.IsEmpty) SetMeter(beats);
                else panel.Confirm($"The blocks in this section are in {Section.beatsPerMeasure}/4, so they don't fit {choice}.\nClear the section and change it?", () => SetMeter(beats));
            });
        }

        void SetMeter(int beats)
        {
            Edit(() =>
            {
                SongSection old = Section;
                song.sections[SectionIndex] = new SongSection(song.tracks.Count, old.Measures) { kind = old.kind, tempo = old.tempo, beatsPerMeasure = beats };
                return true;
            });
        }

        // ---------- Editing and undo ----------

        // Makes a change that can be undone. The change returns false if it did nothing after all.
        void Edit(Func<bool> change)
        {
            var before = new Snapshot { song = song.Copy(), track = track, measure = measure };
            notice = "";
            if (change())
            {
                undo.Add(before);
                if (undo.Count > UndoSteps) undo.RemoveAt(0);
                SongChanged();
            }
            else DrawTexts();
        }

        void UndoOrTakeBack()
        {
            if (visit != null) Suggest(visit.TakeBack(), "Nothing to take back.");
            else Undo();
        }

        void Undo()
        {
            if (undo.Count == 0)
            {
                Say("Nothing to undo.");
                return;
            }
            Snapshot last = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            song = last.song;
            SongStorage.UseLatestRiffs(song, new List<string>()); // you may have changed a riff since then
            track = last.track;
            measure = last.measure;
            notice = "";
            SongChanged();
        }

        void SongChanged()
        {
            unsaved = true;
            player.Change(song);
            DrawSong();
        }

        // ---------- Saving and opening ----------

        void SaveSong(string name)
        {
            try
            {
                SongStorage.Save(song, name);
                if (isRecovered) SongStorage.DeleteRecovery();
                songName = name;
                unsaved = isRecovered = false;
                notice = SongStorage.HasImported(song) ? "Saved on this computer only, because there's an imported riff in it." : "Saved.";
            }
            catch (Exception e)
            {
                notice = $"Couldn't save \"{name}\": {e.Message}";
                Debug.LogWarning("[Composer] " + notice);
            }
            DrawTexts();
        }

        void OpenSong(string name)
        {
            Song loaded;
            try
            {
                loaded = SongStorage.Load(name, new List<string>());
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Composer] Couldn't open \"{name}\": {e.Message}");
                Say($"Couldn't open \"{name}\": {e.Message}");
                return;
            }
            bool recovered = name == SongStorage.RecoveryName;
            ShowSong(loaded, recovered ? "" : name);
            unsaved = isRecovered = recovered;
            notice = recovered ? "Recovered. Save it under a name to keep it." : "";
            DrawTexts();
        }

        void IfOkToLeave(Action action)
        {
            if (unsaved && !song.IsEmpty) panel.Confirm("This song has unsaved changes. Leave it without saving?", action);
            else action();
        }

        // Leaving Play mode (or quitting) with unsaved work keeps a safety copy, and so does going to the tab editor.
        void OnDisable()
        {
            if (visit != null) song = visit.original; // a part you were only listening to isn't kept
            if (song == null || !unsaved || song.IsEmpty) return;
            try
            {
                SongStorage.SaveRecovery(song);
                isRecovered = true; // saving the song deletes the copy
                Debug.Log($"[Composer] Unsaved song kept. Press F in the Composer and open \"{SongStorage.RecoveryName}\".");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Composer] Couldn't keep the unsaved song: " + e.Message);
            }
        }

        // ---------- Keys ----------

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

            // The drummer's keys come first while he's here. Everything else goes to your song as usual.
            if (visit != null)
            {
                if (KeyButton.HandleKeys(kb, drummerPanel.buttons)) return;
                int by = kb.upArrowKey.wasPressedThisFrame ? -1 : kb.downArrowKey.wasPressedThisFrame ? 1 : 0;
                if (by != 0)
                {
                    visit.Move(by);
                    TryOffer();
                    return;
                }
            }
            else
            {
                if (kb.leftArrowKey.wasPressedThisFrame) MoveCursor(track, measure - 1);
                if (kb.rightArrowKey.wasPressedThisFrame) MoveCursor(track, measure + 1);
                if (kb.upArrowKey.wasPressedThisFrame) MoveCursor(track - 1, measure);
                if (kb.downArrowKey.wasPressedThisFrame) MoveCursor(track + 1, measure);
            }

            if (kb.homeKey.wasPressedThisFrame) Own(() => MoveCursor(track, 0))();
            if (kb.endKey.wasPressedThisFrame) Own(() => MoveCursor(track, song.MeasureCount - 1))();
            if (kb.pageUpKey.wasPressedThisFrame) Own(() => JumpToSection(-1))();
            if (kb.pageDownKey.wasPressedThisFrame) Own(() => JumpToSection(1))();
            for (int t = 0; t < DigitKeys.Length && t < song.tracks.Count; t++)
                if (kb[DigitKeys[t]].wasPressedThisFrame) ToggleMute(t);

            if (KeyButton.HandleKeys(kb, buttons)) return;
            if (kb.escapeKey.wasPressedThisFrame && RoomVisit.IsAway) screens.BackToRoom();
        }

        void ToggleMute(int t)
        {
            player.SetMuted(t, !player.IsMuted(t));
            view.ShowLabels(song, player.IsMuted);
        }

        void NextLoop()
        {
            player.Loop = player.Loop == SongLoop.Song ? SongLoop.Off : player.Loop + 1;
            DrawTexts();
        }

        bool Repeat()
        {
            if (song.Repeat(track, measure)) return true;
            notice = "Nothing to repeat here, or no empty measures left in this section.";
            return false;
        }

        void ClearMeasure()
        {
            if (!song.BarAt(track, measure).IsEmpty) Edit(() => { song.Clear(track, measure); return true; });
        }

        void PlayOrStop()
        {
            if (player.IsPlaying) player.Stop();
            else player.Play(visit == null ? measure : visit.measure);
            UpdatePlayhead();
            DrawTexts();
        }

        void MoveCursor(int newTrack, int newMeasure)
        {
            track = Mathf.Clamp(newTrack, 0, song.tracks.Count - 1);
            measure = Mathf.Clamp(newMeasure, 0, song.MeasureCount - 1);
            notice = "";
            DrawCursor();
        }

        void JumpToSection(int by)
        {
            int index = Mathf.Clamp(SectionIndex + by, 0, song.sections.Count - 1);
            MoveCursor(track, song.FirstMeasureOf(index));
        }

        void OnClicked(int clickedTrack, int clickedMeasure) =>
            Own(() => MoveCursor(clickedTrack < 0 ? track : clickedTrack, clickedMeasure))();

        // ---------- Drawing ----------

        void Say(string text)
        {
            notice = text;
            DrawTexts();
        }

        void DrawSong()
        {
            view.Show(song, player.IsMuted, visit?.TrialName());
            shownMeasure = shownStep = -2; // so the playhead is drawn again
            UpdatePlayhead();
            DrawCursor();
        }

        void DrawCursor()
        {
            view.ShowCursor(track, measure);
            view.ScrollTo(measure);
            DrawTexts();
        }

        void UpdatePlayhead()
        {
            bool playing = player.IsPlaying;
            int playedMeasure = playing ? player.CurrentMeasure : -1, step = playing ? player.CurrentStep : -1;
            if (playedMeasure == shownMeasure && step == shownStep) return;

            bool newMeasure = playedMeasure != shownMeasure;
            shownMeasure = playedMeasure;
            shownStep = step;
            bool inSong = playing && playedMeasure < player.Timeline.measures.Length; // it may just have been made shorter
            view.ShowPlayhead(inSong ? playedMeasure : -1, inSong ? player.Timeline.measures[playedMeasure].ShareOf(step) : 0f);
            if (!newMeasure) return;
            if (inSong) view.ScrollTo(playedMeasure);
            DrawTexts();
        }

        void DrawTexts()
        {
            SongTimeline timeline = player.Timeline;
            view.SetTitle((songName == "" ? NoName : songName) + (unsaved ? " (unsaved)" : ""));
            view.SetNotice(notice == "" ? OutdatedNotice() : notice);

            bool playing = player.IsPlaying && player.CurrentMeasure < timeline.measures.Length;
            int at = playing ? player.CurrentMeasure : measure;
            TimelineSection section = timeline.sections[timeline.measures[at].section];
            view.SetStatus($"{(playing ? "Playing" : "Stopped")}     {Clock(timeline.measures[at].seconds)} / {Clock(timeline.length)}     " +
                           $"Measure {at + 1} of {timeline.measures.Length}     {section.kind}, {section.measures} measures of {section.beatsPerMeasure}/4 at {section.tempo} bpm" +
                           $"{(section.genre == Genres.None ? "" : ", " + section.genre)}");
            view.SetDetail(DescribeBlock());
            DrawButtons();
        }

        void DrawButtons()
        {
            bool isHere = visit != null, empty = song.BarAt(track, measure).IsEmpty;
            playButton.SetLabel(player.IsPlaying ? "Stop" : "Play from here");
            loopButton.SetLabel("Loop: " + (player.Loop == SongLoop.Off ? "off" : player.Loop == SongLoop.Section ? "this section" : "whole song"));
            loopButton.SetOn(player.Loop != SongLoop.Off);
            placeButton.SetLabel(empty ? "Put a block here" : "Swap the block");
            changeButton.SetLabel(empty ? "Write a new one" : "Change its tab");
            kindButton.SetLabel(Section.kind);
            meterButton.SetLabel($"Time: {Section.beatsPerMeasure}/4");
            tempoText.text = $"{Section.tempo} bpm";
            lengthText.text = $"{Section.Measures} measure{(Section.Measures == 1 ? "" : "s")}";
            renameButton.SetUsable(!empty);
            renameButton.SetLabel(IsOutdated(song.BarAt(track, measure)) ? "Keep the old version" : "Rename the block");
            undoButton.SetUsable(isHere ? visit.CanTakeBack : undo.Count > 0);

            foreach (KeyButton button in sharedKeys) button.SetKeyWorks(!isHere);
            view.SetMuteKeysWork(isHere ? visit.Count : 0);
            view.ShowDetail(!isHere);
            visitHint.gameObject.SetActive(isHere);
            drummerPanel.Show(visit);
        }

        static string Clock(double seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

        // What's under the cursor, with its tab.
        string DescribeBlock()
        {
            SongTrack row = song.tracks[track];
            SongBar bar = song.BarAt(track, measure);
            if (bar.IsEmpty) return $"{row.name}, measure {measure + 1}: silent\n\n<color=#999999>Press Enter to put a block here.</color>";
            Riff riff = song.GetBlock(row.instrument, bar.block);
            int page = bar.bar / 4 * 4; // a long riff doesn't fit
            string tempo = riff.tempo == Section.tempo ? "" : $", written at {riff.tempo} bpm";
            string why = song.WhyOutdated(row.instrument, bar.block);
            string warning = why == null ? "" : $"<color=#FF5040>OLD VERSION. The new one is {why}.</color>\n" +
                             "Enter: put the new one here (another time signature needs a section of its own).\nF2: keep the old one, under a name of its own.\n\n";
            return $"{row.name}, measure {measure + 1}: {bar.block}, measure {bar.bar + 1} of {riff.measures}{tempo}\n\n" + warning +
                   $"<mspace=0.6em>{riff.ToAsciiTab(2, page, page + 3)}</mspace>";
        }
    }
}
