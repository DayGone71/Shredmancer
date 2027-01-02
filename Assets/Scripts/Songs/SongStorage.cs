using System;
using System.Collections.Generic;
using Shredmancer.Tab;

namespace Shredmancer.Songs
{
    // Saves songs as JSON files, one per song, in the Songs folder (see SaveFolder for where that is).
    public static class SongStorage
    {
        public const string RecoveryName = "Last unsaved song";

        static readonly SaveFolder Folder = new SaveFolder("Songs");

        public static List<string> List() => Folder.List();
        public static bool Exists(string name) => Folder.Exists(name);

        // A song has its riffs in its file, so with an imported one in it, it's private too. See SaveFolder.
        public static void Save(Song song, string name) => Folder.Write(name, SongFile.FromSong(song, name), HasImported(song));
        public static bool HasImported(Song song) => song.BlocksInUse().Exists(block => song.GetBlock(block.instrument, block.name).imported);

        public static void SaveRecovery(Song song) => Folder.WriteRecovery(RecoveryName, SongFile.FromSong(song, RecoveryName));
        public static void DeleteRecovery() => Folder.DeleteRecovery(RecoveryName);

        public static Song LoadAsSaved(string name) => Folder.Read<SongFile>(name).ToSong();

        // As it's saved, or null if the file is damaged.
        public static Song TryLoadAsSaved(string name)
        {
            try
            {
                return LoadAsSaved(name);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Writes a changed song back where it came from.
        public static void SaveBack(Song song, string name)
        {
            if (name == RecoveryName) SaveRecovery(song);
            else Save(song, name);
        }

        // The song with the newest version of every riff in it.
        // keptOld lists the riffs that changed too much to fit, which stay as they were in the song.
        public static Song Load(string name, List<string> keptOld)
        {
            Song song = LoadAsSaved(name);
            UseLatestRiffs(song, keptOld);
            return song;
        }

        // Riffs that were edited since they were put in the song change along with it.
        // Those are also marked as outdated in the song.
        public static void UseLatestRiffs(Song song, List<string> keptOld)
        {
            song.ClearOutdated();
            foreach ((string instrument, string name) in song.BlocksInUse())
            {
                if (!SongPartStorage.Exists(name, instrument)) continue;
                Riff latest;
                try
                {
                    latest = SongPartStorage.Load(name, instrument);
                }
                catch (Exception)
                {
                    continue; // the file is damaged, but the song has its own copy
                }

                Riff old = song.GetBlock(instrument, name);
                string problem = WhyItDoesNotFit(latest, old);
                if (problem == "") song.SetBlock(name, latest);
                else
                {
                    keptOld.Add(name);
                    song.MarkOutdated(instrument, name, problem);
                }
            }
        }

        // Empty if the new version can take the place of the old one everywhere in a song.
        // Otherwise what's different about it, like "2 measures instead of 4".
        public static string WhyItDoesNotFit(Riff latest, Riff old)
        {
            if (latest.beatsPerMeasure != old.beatsPerMeasure) return $"in {latest.beatsPerMeasure}/4 instead of {old.beatsPerMeasure}/4";
            if (latest.stepsPerBeat != old.stepsPerBeat) return "divided into other steps";
            return latest.measures < old.measures ? $"{latest.measures} measure{(latest.measures == 1 ? "" : "s")} instead of {old.measures}" : "";
        }

        // ---------- Before a riff is saved over its old version ----------

        // The songs that play the saved version now, but can't use the changed one. problem says why.
        // openSong is the one in the Composer, which may not be saved yet.
        public static List<string> SongsLeftBehind(Riff changed, string name, Song openSong, string openSongName, out string problem)
        {
            var left = new List<string>();
            Riff saved = TryLoadRiff(name, changed.instrument);
            problem = "";
            foreach (string songName in List()) Check(TryLoadAsSaved(songName), songName, ref problem);
            Check(openSong, openSongName == "" ? "Your open song" : openSongName, ref problem);
            return left;

            void Check(Song song, string songName, ref string why)
            {
                if (song == null || !song.Plays(changed.instrument, name) || left.Contains(songName)) return;
                Riff old = song.GetBlock(changed.instrument, name);
                if (saved != null && WhyItDoesNotFit(saved, old) != "") return; // it was left behind before
                string difference = WhyItDoesNotFit(changed, old);
                if (difference == "") return;
                why = difference;
                left.Add(songName);
            }
        }

        // Puts the version that's saved now in the songs that will be left behind, so that's the one they keep.
        // Their own copy can be older, from the last time the song was saved.
        public static void KeepSavedVersion(Riff changed, string name, Song openSong)
        {
            string instrument = changed.instrument;
            Riff saved = TryLoadRiff(name, instrument);
            if (saved == null) return;
            foreach (string songName in List())
            {
                Song song = TryLoadAsSaved(songName);
                if (song != null && Keep(song)) SaveBack(song, songName);
            }
            if (openSong != null) Keep(openSong);

            bool Keep(Song song)
            {
                if (!song.Plays(instrument, name)) return false;
                Riff old = song.GetBlock(instrument, name);
                if (WhyItDoesNotFit(changed, old) == "" || WhyItDoesNotFit(saved, old) != "") return false;
                song.SetBlock(name, saved);
                return true;
            }
        }

        static Riff TryLoadRiff(string name, string instrument)
        {
            try
            {
                return SongPartStorage.Exists(name, instrument) ? SongPartStorage.Load(name, instrument) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
