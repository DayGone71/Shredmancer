using System;
using System.Collections.Generic;
using Shredmancer.Playing;
using Shredmancer.Room;
using Shredmancer.Tab;

namespace Shredmancer.Songs
{
    // Gives a saved part another name, in its own file and in every song that plays it.
    // The bass and drum parts that were made for a riff and named after it get the new name too.
    public static class PartRenamer
    {
        public class Change { public string instrument, from, to; }

        public static bool IsTaken(string instrument, string name, Song openSong)
        {
            if (SongPartStorage.List(instrument).Exists(other => IsSame(other, name)) || IsUsedIn(openSong, instrument, name)) return true;
            foreach (string songName in SongStorage.List())
                if (IsUsedIn(SongStorage.TryLoadAsSaved(songName), instrument, name)) return true;
            return false;
        }

        static bool IsUsedIn(Song song, string instrument, string name) =>
            song != null && song.BlocksInUse().Exists(block => block.instrument == instrument && IsSame(block.name, name));

        // Returns everything that got a new name, the part itself first.
        // It throws, with nothing changed, if the part's file can't be renamed.
        // notUpdated lists the songs that couldn't be saved. They still play, with their own copy under the old name.
        public static List<Change> Rename(string instrument, string from, string to, Song openSong, List<string> notUpdated)
        {
            var changes = new List<Change>();
            RenameFile(new Change { instrument = instrument, from = from, to = to }, changes);
            foreach (Change made in MadeFor(instrument, from, to))
            {
                if (made.to.Length > SongPartStorage.MaxNameLength || IsTaken(made.instrument, made.to, openSong) && !IsSame(made.from, made.to)) continue;
                try
                {
                    RenameFile(made, changes);
                }
                catch (Exception)
                {
                    // It keeps its old name, and works as before.
                }
            }

            foreach (string songName in SongStorage.List())
            {
                Song song = SongStorage.TryLoadAsSaved(songName);
                if (song == null || !Apply(changes, song)) continue;
                try
                {
                    SongStorage.SaveBack(song, songName);
                }
                catch (Exception)
                {
                    notUpdated.Add(songName);
                }
            }

            foreach (Change change in changes)
            {
                if (change.instrument != Instruments.Guitar) continue;
                try
                {
                    ChartBook.Rename(change.from, change.to);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning($"[Charts] The keys of \"{change.from}\" kept the old name: {e.Message}");
                }
            }

            if (ComposerSession.Song != null) Apply(changes, ComposerSession.Song);
            foreach (Change change in changes)
                if (change.instrument == Instruments.Guitar && PlayerSave.Current.lastRiff == change.from) PlayerSave.Current.RememberRiff(change.to);
            return changes;
        }

        // Returns false if the song doesn't have any of them.
        public static bool Apply(List<Change> changes, Song song)
        {
            bool changed = false;
            foreach (Change change in changes) changed |= song.RenameBlock(change.instrument, change.from, change.to);
            return changed;
        }

        static void RenameFile(Change change, List<Change> changes)
        {
            // A part can also be in songs only, if its file was deleted.
            if (SongPartStorage.Exists(change.from, change.instrument)) SongPartStorage.Rename(change.from, change.to, change.instrument);
            changes.Add(change);
        }

        // "Black Gate bass" and "Black Gate, Night Rite" go along with "Black Gate".
        static List<Change> MadeFor(string instrument, string from, string to)
        {
            var made = new List<Change>();
            if (instrument != Instruments.Guitar) return made;
            foreach (string name in SongPartStorage.List(Instruments.Bass))
                if (name == from + BassLine.NameEnding) made.Add(new Change { instrument = Instruments.Bass, from = name, to = to + BassLine.NameEnding });
            foreach (string name in SongPartStorage.List(Instruments.Drums))
                if (name.StartsWith(from + DrummerVisit.NameSeparator, StringComparison.Ordinal))
                    made.Add(new Change { instrument = Instruments.Drums, from = name, to = to + name.Substring(from.Length) });
            return made;
        }

        static bool IsSame(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
