using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Shredmancer.Tab
{
    // Saves riffs as small JSON files, one per riff, named after the riff.
    //   In the Unity editor: Assets/StreamingAssets/SongParts, so your riffs ship with the game.
    //   In the finished game: the player's own save folder. The shipped riffs can still be opened.
    public static class SongPartStorage
    {
        public const string RecoveryName = "Last unsaved riff";
        public const int MaxNameLength = 40;

        static string ShippedFolder => Path.Combine(Application.streamingAssetsPath, "SongParts");
        static string PlayerFolder => Path.Combine(Application.persistentDataPath, "SongParts");
        static string SaveFolder => Application.isEditor ? ShippedFolder : PlayerFolder;

        public static bool IsAllowedInName(char c) => char.IsLetterOrDigit(c) || " -_'!&,()".IndexOf(c) >= 0;

        // All riff names, A to Z.
        public static List<string> List()
        {
            var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string folder in new[] { PlayerFolder, ShippedFolder })
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string file in Directory.GetFiles(folder, "*.json"))
                    names.Add(Path.GetFileNameWithoutExtension(file));
            }
            return new List<string>(names);
        }

        // Every saved riff with the details the riff list shows.
        public static List<RiffInfo> ListDetails()
        {
            var details = new List<RiffInfo>();
            foreach (string name in List())
            {
                var info = new RiffInfo { name = name };
                try
                {
                    Riff riff = Load(name);
                    info.genre = riff.genre;
                    info.measures = riff.measures;
                    info.tempo = riff.tempo;
                }
                catch (Exception)
                {
                    info.damaged = true; // opening it says what's wrong
                }
                details.Add(info);
            }
            return details;
        }

        public static bool Exists(string name) => Find(name) != null;

        public static void Save(Riff riff, string name) => Write(riff, name, SaveFolder);

        public static Riff Load(string name)
        {
            string path = Find(name) ?? throw new FileNotFoundException("the file is gone");
            SongPart part;
            try
            {
                part = JsonUtility.FromJson<SongPart>(File.ReadAllText(path));
            }
            catch (ArgumentException)
            {
                throw new FormatException("it isn't a riff file");
            }
            if (part == null) throw new FormatException("the file is empty");
            return part.ToRiff();
        }

        // A safety copy, kept out of the project's Assets folder.
        public static void SaveRecovery(Riff riff) => Write(riff, RecoveryName, PlayerFolder);

        public static void DeleteRecovery() => File.Delete(PathIn(PlayerFolder, RecoveryName));

        static string PathIn(string folder, string name) => Path.Combine(folder, name + ".json");

        static string Find(string name)
        {
            string saved = PathIn(SaveFolder, name);
            if (File.Exists(saved)) return saved;
            foreach (string folder in new[] { PlayerFolder, ShippedFolder })
                if (File.Exists(PathIn(folder, name))) return PathIn(folder, name);
            return null;
        }

        // Writes a temporary file first, so a crash halfway can't ruin the riff already on disk.
        static void Write(Riff riff, string name, string folder)
        {
            Directory.CreateDirectory(folder);
            string path = PathIn(folder, name);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(SongPart.FromRiff(riff, name), true));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }
}
