using System;
using System.Collections.Generic;

namespace Shredmancer.Tab
{
    // What the riff list shows about a saved riff.
    public class RiffInfo
    {
        public string name;
        public string genre = Genres.None;
        public int measures;
        public int beatsPerMeasure = 4;
        public int tempo;
        public bool damaged; // the file can't be read
    }

    public enum RiffSort { Measures, Name, Tempo }
    public enum TempoRange { Any, Slow, Medium, Fast }

    // Sorts and filters the riff list. The filters combine: Death Metal + 4 measures + slow.
    public class RiffListFilter
    {
        const int SlowUpTo = 100;
        const int MediumUpTo = 150;

        public RiffSort sort = RiffSort.Measures;
        public TempoRange tempo = TempoRange.Any;
        public int measures;  // 0 = any
        public string genre;  // null = any, Genres.None = riffs without a genre

        public bool IsFiltering => tempo != TempoRange.Any || measures != 0 || genre != null;

        public void Clear()
        {
            tempo = TempoRange.Any;
            measures = 0;
            genre = null;
        }

        public List<RiffInfo> Apply(List<RiffInfo> riffs)
        {
            List<RiffInfo> result = riffs.FindAll(Matches);
            result.Sort(Compare);
            return result;
        }

        bool Matches(RiffInfo riff)
        {
            if (riff.damaged) return !IsFiltering;
            return (measures == 0 || riff.measures == measures)
                   && (genre == null || riff.genre == genre)
                   && (tempo == TempoRange.Any || RangeOf(riff.tempo) == tempo);
        }

        int Compare(RiffInfo a, RiffInfo b)
        {
            if (a.damaged != b.damaged) return a.damaged ? 1 : -1; // unreadable files last
            int order = sort == RiffSort.Measures ? a.measures.CompareTo(b.measures)
                      : sort == RiffSort.Tempo ? a.tempo.CompareTo(b.tempo)
                      : 0;
            return order != 0 ? order : string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
        }

        static TempoRange RangeOf(int bpm) =>
            bpm <= SlowUpTo ? TempoRange.Slow : bpm <= MediumUpTo ? TempoRange.Medium : TempoRange.Fast;

        public static string Describe(TempoRange range)
        {
            switch (range)
            {
                case TempoRange.Slow: return $"slow (up to {SlowUpTo})";
                case TempoRange.Medium: return $"medium ({SlowUpTo + 1}-{MediumUpTo})";
                case TempoRange.Fast: return $"fast (over {MediumUpTo})";
                default: return "any";
            }
        }

        // These step to the next choice, offering only values that some riff has.

        public void NextSort() => sort = (RiffSort)(((int)sort + 1) % 3);

        public void NextTempo() => tempo = (TempoRange)(((int)tempo + 1) % 4);

        public void NextMeasures(List<RiffInfo> riffs)
        {
            var counts = new SortedSet<int>();
            foreach (RiffInfo riff in riffs) if (!riff.damaged) counts.Add(riff.measures);
            foreach (int count in counts)
            {
                if (count <= measures) continue;
                measures = count;
                return;
            }
            measures = 0;
        }

        public void NextGenre(List<RiffInfo> riffs)
        {
            var used = new SortedSet<string>(StringComparer.Ordinal);
            foreach (RiffInfo riff in riffs) if (!riff.damaged) used.Add(riff.genre);
            foreach (string name in used)
            {
                if (genre != null && string.CompareOrdinal(name, genre) <= 0) continue;
                genre = name;
                return;
            }
            genre = null;
        }
    }
}
