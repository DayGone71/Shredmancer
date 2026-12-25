using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Shredmancer.Tab
{
    // A kind of thing that's saved as small JSON files, one each, named after what's in them.
    //   In the Unity editor: Assets/StreamingAssets/<name>, so your work ships with the game.
    //   In the finished game: the player's own save folder. What shipped can still be opened.
    public class SaveFolder
    {
        readonly string name;

        public SaveFolder(string name) => this.name = name;

        string Shipped => Path.Combine(Application.streamingAssetsPath, name);
        string Player => Path.Combine(Application.persistentDataPath, name);
        string Main => Application.isEditor ? Shipped : Player;

        // All names, A to Z.
        public List<string> List()
        {
            var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string folder in new[] { Player, Shipped })
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string file in Directory.GetFiles(folder, "*.json"))
                    names.Add(Path.GetFileNameWithoutExtension(file));
            }
            return new List<string>(names);
        }

        public bool Exists(string file) => Find(file) != null;

        public T Read<T>(string file) where T : class
        {
            string path = Find(file) ?? throw new FileNotFoundException("the file is gone");
            T content;
            try
            {
                content = JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (ArgumentException)
            {
                throw new FormatException("the file is damaged");
            }
            return content ?? throw new FormatException("the file is empty");
        }

        public void Write(string file, object content) => Write(Main, file, content);

        // content is written under the new name, and the old file is gone. Don't use a name that's taken.
        // Something that shipped with the finished game stays as it is, next to your renamed copy.
        public void Rename(string from, string to, object content)
        {
            string old = PathIn(Main, from), path = PathIn(Main, to);
            if (!File.Exists(old))
            {
                Write(to, content);
                return;
            }
            Write(from, content);
            Move(old, path);
            // Unity keeps a .meta file next to everything in Assets.
            if (!File.Exists(old + ".meta")) return;
            if (File.Exists(path + ".meta") && !SameFile(old, path)) File.Delete(old + ".meta"); // left behind by a deleted file
            else Move(old + ".meta", path + ".meta");
        }

        static bool SameFile(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase); // on Windows

        // Goes through a temporary name, because Windows sees "Riff" and "riff" as the same file.
        static void Move(string from, string to)
        {
            if (!SameFile(from, to))
            {
                File.Move(from, to);
                return;
            }
            File.Move(from, from + ".tmp");
            File.Move(from + ".tmp", to);
        }

        // Safety copies are kept out of the project's Assets folder.
        public void WriteRecovery(string file, object content) => Write(Player, file, content);
        public void DeleteRecovery(string file) => File.Delete(PathIn(Player, file));

        static string PathIn(string folder, string file) => Path.Combine(folder, file + ".json");

        string Find(string file)
        {
            foreach (string folder in new[] { Main, Player, Shipped })
                if (File.Exists(PathIn(folder, file))) return PathIn(folder, file);
            return null;
        }

        // Writes a temporary file first, so a crash halfway can't ruin what's already on disk.
        static void Write(string folder, string file, object content)
        {
            Directory.CreateDirectory(folder);
            string path = PathIn(folder, file);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(content, true));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }
}
