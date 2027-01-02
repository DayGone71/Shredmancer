using System;
using System.Collections.Generic;
using System.Globalization;
using Shredmancer.Tab;
using UnityEngine;

namespace Shredmancer.Playing
{
    // Knows which keys go with a riff: the ones you wrote in the chart editor, or else the automatic ones.
    // There's a file for each riff and level, in StreamingAssets/Charts/<level>. See SaveFolder for the finished game.
    public static class ChartBook
    {
        // A riff's keys, together with the automatic ones they started from.
        public class Entry
        {
            public string[] automatic, yours;
            public readonly List<int> outdated = new List<int>(); // measures that went back to automatic, because the riff changed there
            public bool IsChanged => !Same(automatic, yours);
        }

        public const string LessonCharts = "Mike's lesson, "; // what their names start with

        static readonly Dictionary<PlayLevel, SaveFolder> Folders = new Dictionary<PlayLevel, SaveFolder>
        {
            { PlayLevel.Easy, new SaveFolder("Charts/Easy") }, { PlayLevel.Normal, new SaveFolder("Charts/Normal") },
            { PlayLevel.Hard, new SaveFolder("Charts/Hard") }, { PlayLevel.Expert, new SaveFolder("Charts/Expert") }
        };

        // The chart to play. Without a name it's always the automatic one.
        public static KeyChart For(string name, Riff riff, PlayLevel level)
        {
            KeyChart chart = Automatic(name, riff, level);
            if (string.IsNullOrEmpty(name) || !Folders[level].Exists(name)) return chart;
            Entry entry = Open(name, riff, level, chart, out _);
            if (entry.IsChanged) ChartKeys.Apply(entry.yours, chart);
            return chart;
        }

        // What there is to edit. problem is empty, or why the saved keys couldn't be read.
        public static Entry Open(string name, Riff riff, PlayLevel level, out string problem) => Open(name, riff, level, Automatic(name, riff, level), out problem);

        // Mike says "Hold Z" for the thickest string, so his lessons have keys where other riffs have empty boxes.
        public static KeyChart Automatic(string name, Riff riff, PlayLevel level) =>
            new KeyChart(riff, level, string.IsNullOrEmpty(name) || !name.StartsWith(LessonCharts, StringComparison.Ordinal));

        static Entry Open(string name, Riff riff, PlayLevel level, KeyChart chart, out string problem)
        {
            problem = "";
            string[] now = ChartKeys.Of(chart);
            var entry = new Entry { automatic = now, yours = (string[])now.Clone() };
            if (!Folders[level].Exists(name)) return entry;
            try
            {
                SavedChart saved = Folders[level].Read<SavedChart>(name);
                if (saved.version > SavedChart.CurrentVersion) throw new FormatException("it was made by a newer version of the game");
                string[] automatic = ChartKeys.FromLine(saved.automatic), yours = ChartKeys.FromLine(saved.yours);
                if (Same(automatic, yours)) return entry; // nothing was changed, so it may as well be the newest automatic one
                Merge(saved, automatic, yours, riff, level, entry);
            }
            catch (Exception e)
            {
                problem = e.Message;
                Debug.LogWarning($"[Charts] Couldn't read the {level} chart of \"{name}\", so it's automatic: {e.Message}");
                entry = new Entry { automatic = now, yours = (string[])now.Clone() };
            }
            return entry;
        }

        // Measure by measure, so changing one measure of a riff doesn't throw away your keys for the others.
        static void Merge(SavedChart saved, string[] automatic, string[] yours, Riff riff, PlayLevel level, Entry entry)
        {
            Riff old = saved.ToRiff();
            int length = old.StepCount;
            if (automatic.Length != length || yours.Length != length ) throw new FormatException("the lines of keys don't have the right length");
            bool sameShape = old.beatsPerMeasure == riff.beatsPerMeasure && Same(old.tuning, riff.tuning);

            for (int measure = 0; measure < riff.measures; measure++)
            {
                // A measure before this one can have more or fewer steps now.
                int first = riff.FirstStepOf(measure), count = riff.StepsIn(measure);
                int then = measure < old.measures ? old.FirstStepOf(measure) : 0, countThen = measure < old.measures ? old.StepsIn(measure) : 0;
                bool fits = sameShape && count == countThen;
                for (int i = 0; i < count && fits; i++)
                {
                    fits = riff.LengthOf(first + i) == old.LengthOf(then + i);
                    for (int s = 0; s < riff.StringCount && fits; s++) fits = riff.Get(s, first + i).IsSameNote(old.Get(s, then + i));
                    fits = fits && WorksFor(yours[then + i], entry.automatic[first + i], level) && WorksFor(automatic[then + i], entry.automatic[first + i], level);
                }
                if (!fits)
                {
                    bool wasChanged = false;
                    for (int step = then; step < then + countThen; step++) wasChanged |= automatic[step] != yours[step];
                    if (wasChanged) entry.outdated.Add(measure);
                    continue;
                }
                Array.Copy(automatic, then, entry.automatic, first, count);
                Array.Copy(yours, then, entry.yours, first, count);
            }
        }

        // The file can be edited by hand, and a level can get other keys in a later version.
        static bool WorksFor(string keys, string known, PlayLevel level)
        {
            if ((keys == ChartKeys.NoNote) != (known == ChartKeys.NoNote)) return false;
            if (!ChartKeys.IsKey(keys)) return true;
            int rowBefore = -1;
            foreach (char key in keys)
            {
                if (!ChartKeys.Find(key, level, out int row, out _) || row <= rowBefore) return false;
                rowBefore = row;
            }
            return level != PlayLevel.Easy || keys.Length == 1;
        }

        public static void Save(string name, Riff riff, PlayLevel level, Entry entry)
        {
            SongPart part = SongPart.FromRiff(riff, name);
            Folders[level].Write(name, new SavedChart
            {
                version = part.version == SongPart.CurrentVersion ? SavedChart.CurrentVersion : SavedChart.PlainVersion,
                riff = name,
                level = level.ToString(),
                imported = riff.imported,
                saved = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                tempo = riff.tempo,
                stepsPerBeat = part.stepsPerBeat,
                beatsPerMeasure = riff.beatsPerMeasure,
                measures = riff.measures,
                rhythm = part.rhythm,
                automatic = ChartKeys.ToLine(entry.automatic, riff),
                yours = ChartKeys.ToLine(entry.yours, riff),
                changes = ChartKeys.Describe(entry.automatic, entry.yours, riff),
                tuning = part.tuning,
                tab = part.strings
            }, riff.imported);
        }

        public static bool Exists(string name, PlayLevel level) => Folders[level].Exists(name);

        // For when a riff gets another name. A chart that's in the way belonged to a riff that's gone.
        public static void Rename(string from, string to)
        {
            foreach (SaveFolder folder in Folders.Values)
            {
                if (!folder.Exists(from)) continue;
                var chart = folder.Read<SavedChart>(from);
                chart.riff = to;
                if (folder.Exists(to) && !string.Equals(from, to, StringComparison.OrdinalIgnoreCase)) folder.Write(to, chart, chart.imported);
                else folder.Rename(from, to, chart);
            }
        }

        static bool Same<T>(T[] a, T[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (!a[i].Equals(b[i])) return false;
            return true;
        }
    }
}
