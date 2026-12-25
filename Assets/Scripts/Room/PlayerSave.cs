using System;
using System.IO;
using UnityEngine;

namespace Shredmancer.Room
{
    // What the player owns and has done, kept between sessions in one small JSON file.
    // To start over, delete player.json (its folder is Application.persistentDataPath).
    [Serializable]
    public class PlayerSave
    {
        public int cash;
        public int rep;
        public int duelsWon, duelsLost;
        public string lastRiff = ""; // reopened at the guitar, and picked first for a duel

        static PlayerSave current;

        public static PlayerSave Current => current ??= Load();

        static string FilePath => Path.Combine(Application.persistentDataPath, "player.json");

        static PlayerSave Load()
        {
            if (!File.Exists(FilePath)) return new PlayerSave();
            try
            {
                PlayerSave save = JsonUtility.FromJson<PlayerSave>(File.ReadAllText(FilePath));
                if (save != null) return save;
            }
            catch (ArgumentException) { } // not JSON
            catch (IOException e)
            {
                Debug.LogWarning("[Room] Couldn't read the save file: " + e.Message);
                return new PlayerSave();
            }

            // Keep the damaged file, because the next Save would write over it.
            string damaged = FilePath + ".damaged";
            File.Copy(FilePath, damaged, true);
            Debug.LogWarning("[Room] The save file is damaged, so you start fresh. The old one is at " + damaged);
            return new PlayerSave();
        }

        public void RememberRiff(string name)
        {
            if (string.IsNullOrEmpty(name) || lastRiff == name) return;
            lastRiff = name;
            Save();
        }

        // Writes a temporary file first, so a crash halfway can't ruin the save already on disk.
        public void Save()
        {
            try
            {
                string temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(this, true));
                if (File.Exists(FilePath)) File.Replace(temporary, FilePath, null);
                else File.Move(temporary, FilePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Room] Couldn't save your progress: " + e.Message);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ReadAgainOnPlay() => current = null;
    }
}
