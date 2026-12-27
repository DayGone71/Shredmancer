using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Shredmancer.Bodies
{
    // What's in the skill tree, from a text file you can edit by hand: StreamingAssets/SkillTree.txt. It's read again
    // every time you look, so you can fill it in while the game runs. How it's written is explained in the file.
    // For now it's only names: learning a skill comes with the mindfulness class.
    public static class SkillTree
    {
        public class Skill { public string name = "", about = ""; }

        public class Branch
        {
            public string name = "";
            public readonly List<Skill> skills = new List<Skill>(); // from the trunk to the tip
        }

        public static List<Branch> Load()
        {
            var branches = new List<Branch>();
            string path = Path.Combine(Application.streamingAssetsPath, "SkillTree.txt");
            try
            {
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line == "" || line.StartsWith("#")) continue;
                    if (line.StartsWith("=="))
                    {
                        branches.Add(new Branch { name = line.Trim('=', ' ') });
                        continue;
                    }
                    if (branches.Count == 0) branches.Add(new Branch());
                    int colon = line.IndexOf(':');
                    branches[branches.Count - 1].skills.Add(colon < 0 ? new Skill { name = line }
                        : new Skill { name = line.Substring(0, colon).Trim(), about = line.Substring(colon + 1).Trim() });
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[Body] Couldn't read {path}: {e.Message}");
            }
            return branches;
        }
    }
}
