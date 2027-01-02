using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Shredmancer.Tab
{
    // Cuts one guitar of a Guitar Pro tab into riffs, and keeps count of everything the game can't hold.
    //
    // A new riff starts at every section name, double bar line, tempo change and time signature change.
    // In between, the music is cut into 4 measures, and then 2 or 1 for what's left. If 4 measures are the same
    // 2 twice, they become a riff of 2. Riffs that come back later in the song are kept once.
    public class TabImport
    {
        public class Piece
        {
            public string name;
            public Riff riff;
        }

        const double Exact = 0.001; // of a 16th
        const int StepsPerBeat = 4;

        readonly GuitarProFile file;
        readonly GuitarProFile.Track track;
        readonly SortedDictionary<string, int> plain = new SortedDictionary<string, int>();
        int repeated, barsInOddTime, barsWithTempoChange;
        int moved, tooFast, dead, grace, tooHigh, pickedAgain;

        public readonly List<Piece> pieces = new List<Piece>();

        public TabImport(GuitarProFile file, GuitarProFile.Track track, string fileName)
        {
            this.file = file;
            this.track = track;
            var known = new HashSet<string>();
            var sections = new List<string>(); // for each piece, the section it's from
            string section = "";

            int bar = 0;
            while (bar < file.bars.Count)
            {
                int end = bar + 1;
                while (end < file.bars.Count && !file.bars[end].startsSection && IsSameTime(file.bars[bar], file.bars[end])) end++;
                if (file.bars[bar].startsSection) section = file.bars[bar].sectionName;
                int before = pieces.Count;
                CutRun(bar, end, known);
                for (int i = before; i < pieces.Count; i++) sections.Add(section);
                bar = end;
            }
            NamePieces(fileName, sections);
        }

        static bool IsSameTime(GuitarProFile.Bar a, GuitarProFile.Bar b) => a.beats == b.beats && a.beatUnit == b.beatUnit && Math.Abs(a.tempo - b.tempo) < 0.01;

        // ---------- Cutting ----------

        void CutRun(int first, int end, HashSet<string> known)
        {
            while (first < end && track.bars[first].Count == 0) first++; // silence before and after isn't part of a riff
            while (end > first && track.bars[end - 1].Count == 0) end--;
            if (first == end) return;
            for (int i = first; i < end; i++)
                if (file.bars[i].tempoChangesInside) barsWithTempoChange++;

            // The game counts in quarter notes, so 6/8 becomes 3/4, but 7/8 doesn't fit.
            GuitarProFile.Bar time = file.bars[first];
            int beats = time.beats * 4 / time.beatUnit;
            if (time.beats * 4 % time.beatUnit != 0 || Array.IndexOf(Riff.Meters, beats) < 0)
            {
                barsInOddTime += end - first;
                return;
            }

            while (first < end)
            {
                int left = end - first, count = left >= 4 ? 4 : left >= 2 ? 2 : 1;
                Write(first, count, beats, known);
                first += count;
            }
        }

        void Write(int first, int count, int beats, HashSet<string> known)
        {
            var tally = new Tally();
            Riff riff = MakeRiff(first, count, beats, tally);
            if (count == 4 && HalvesMatch(riff))
            {
                tally = new Tally();
                riff = MakeRiff(first, 2, beats, tally);
            }
            if (riff.HasNotes() && !known.Add(Describe(riff)))
            {
                repeated++;
                return;
            }

            // Only what's missing from the riffs you get is counted, not again for every time they come back.
            moved += tally.moved;
            tooFast += tally.tooFast;
            dead += tally.dead;
            grace += tally.grace;
            tooHigh += tally.tooHigh;
            pickedAgain += tally.pickedAgain;
            foreach (string technique in tally.techniques) plain[technique] = plain.TryGetValue(technique, out int so) ? so + 1 : 1;
            if (riff.HasNotes()) pieces.Add(new Piece { riff = riff });
        }

        static bool HalvesMatch(Riff riff)
        {
            int half = riff.StepCount / 2;
            for (int s = 0; s < riff.StringCount; s++)
                for (int step = 0; step < half; step++)
                {
                    TabCell a = riff.Get(s, step), b = riff.Get(s, step + half);
                    if (a.type != b.type || a.fret != b.fret) return false;
                }
            return true;
        }

        static string Describe(Riff riff)
        {
            SongPart part = SongPart.FromRiff(riff, "");
            return $"{part.tempo} {part.beatsPerMeasure} {string.Join(" ", part.tuning)}\n{string.Join("\n", part.strings)}";
        }

        // ---------- Writing the notes on the grid of 16ths ----------

        class Tally
        {
            public int moved, tooFast, dead, grace, tooHigh, pickedAgain;
            public readonly List<string> techniques = new List<string>();
        }

        class Placed
        {
            public GuitarProFile.Note note;
            public double start, end; // in 16ths from the start of the riff
            public int s, step;
        }

        Riff MakeRiff(int first, int count, int beats, Tally tally)
        {
            var riff = new Riff(track.tuning.Reverse().ToArray(), count) // the game has the thinnest string first
            {
                tempo = Math.Max(Riff.MinTempo, Math.Min(Riff.MaxTempo, (int)Math.Round(file.bars[first].tempo))),
                ampOn = !track.isClean, stepsPerBeat = StepsPerBeat, beatsPerMeasure = beats, imported = true
            };
            riff.cells = new TabCell[riff.StringCount * riff.StepCount];

            var picked = new List<Placed>();
            var tied = new List<Placed>();
            for (int i = 0; i < count; i++)
                foreach (GuitarProFile.Note note in track.bars[first + i])
                {
                    if (note.isGrace) tally.grace++;
                    else if (note.isDead) tally.dead++;
                    else if (note.fret > Riff.DefaultMaxFret) tally.tooHigh++;
                    else if (note.line >= 0 && note.line < riff.StringCount && note.fret >= 0)
                    {
                        double start = i * riff.StepsPerMeasure + note.start;
                        (note.isTied ? tied : picked).Add(new Placed { note = note, start = start, end = start + note.length, s = riff.StringCount - 1 - note.line });
                    }
                }

            foreach (Placed note in PlaceOnGrid(picked, riff.StepCount, tally))
            {
                riff.SetFret(note.s, note.step, note.note.fret);
                tally.techniques.AddRange(note.note.techniques);
            }
            foreach (Placed note in picked.Where(note => note.step >= 0).OrderBy(note => note.step)) Hold(riff, note.s, note.step + 1, note.end);

            foreach (Placed note in tied.OrderBy(note => note.start))
            {
                int step = (int)Math.Round(note.start, MidpointRounding.AwayFromZero);
                if (step >= riff.StepCount || riff.Get(note.s, step).type == CellType.Fret) continue;
                bool rings = step > 0 && riff.Get(note.s, step - 1).type != CellType.Rest && riff.Get(note.s, riff.FindNoteBefore(note.s, step)).fret == note.note.fret;
                if (!rings)
                {
                    riff.SetFret(note.s, step, note.note.fret); // what it was held from is in the riff before this one
                    tally.pickedAgain++;
                }
                Hold(riff, note.s, rings ? step : step + 1, note.end);
            }
            return riff;
        }

        // Notes between the 16ths (triplets, 32nds) go to the nearest one, if nothing else starts there.
        // The ones closest to where they belong go first. Returns what fits; the others get step -1.
        static List<Placed> PlaceOnGrid(List<Placed> notes, int stepCount, Tally tally)
        {
            var taken = new HashSet<int>();
            var placed = new List<Placed>();
            var chords = notes.GroupBy(note => Math.Round(note.start, 3))
                              .Select(chord => (start: chord.Key, step: (int)Math.Round(chord.Key, MidpointRounding.AwayFromZero), notes: chord.ToList()))
                              .OrderBy(chord => Math.Round(Math.Abs(chord.start - chord.step), 3)).ThenBy(chord => chord.start);
            foreach (var chord in chords)
            {
                bool fits = chord.step < stepCount && taken.Add(chord.step);
                bool isMoved = Math.Abs(chord.start - chord.step) > Exact;
                foreach (Placed note in chord.notes) note.step = fits ? chord.step : -1;
                if (!fits) tally.tooFast += chord.notes.Count;
                else
                {
                    placed.AddRange(chord.notes);
                    if (isMoved) tally.moved += chord.notes.Count;
                }
            }
            return placed;
        }

        // Keeps a string ringing up to the end of a note, or up to the next one.
        static void Hold(Riff riff, int s, int from, double end)
        {
            int until = Math.Min(riff.StepCount, (int)Math.Round(end, MidpointRounding.AwayFromZero));
            for (int step = from; step < until && riff.Get(s, step).type != CellType.Fret; step++) riff.SetLink(s, step);
        }

        // ---------- Names ----------

        // "On Your Tail G1 03", or "On Your Tail G1 Verse 1" if the sections have names.
        void NamePieces(string fileName, List<string> sections)
        {
            string title = Clean(file.title) != "" ? Clean(file.title) : Clean(fileName) != "" ? Clean(fileName) : "Tab";
            List<GuitarProFile.Track> guitars = file.tracks.FindAll(other => other.IsGuitar);
            string guitar = guitars.Count > 1 ? $" G{guitars.IndexOf(track) + 1}" : "";
            int digits = Math.Max(2, pieces.Count.ToString().Length);
            var counts = new Dictionary<string, int>();
            var endings = new List<string>();
            for (int i = 0; i < pieces.Count; i++)
            {
                string section = Shorten(Clean(sections[i]), 14);
                counts.TryGetValue(section, out int number);
                counts[section] = ++number;
                endings.Add(section == "" ? " " + number.ToString("D" + digits) : $" {section} {number}");
            }

            // Importing a tab again doesn't touch riffs that were changed since. It gives the new ones another name.
            for (int copy = 1; ; copy++)
            {
                string again = copy == 1 ? "" : $" ({copy})";
                int room = SongPartStorage.MaxNameLength - guitar.Length - again.Length - (endings.Count == 0 ? 0 : endings.Max(ending => ending.Length));
                for (int i = 0; i < pieces.Count; i++) pieces[i].name = Shorten(title, room) + again + guitar + endings[i];
                if (pieces.All(piece => !SongPartStorage.Exists(piece.name) || IsSaved(piece))) return;
            }
        }

        static bool IsSaved(Piece piece)
        {
            try
            {
                return Describe(SongPartStorage.Load(piece.name)) == Describe(piece.riff);
            }
            catch (Exception)
            {
                return false;
            }
        }

        static string Clean(string name) => string.Join(" ", new string(name.Select(c => SongPartStorage.IsAllowedInName(c) ? c : ' ').ToArray()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        static string Shorten(string name, int length) => name.Length > length ? name.Substring(0, length).TrimEnd() : name;

        public void Save()
        {
            foreach (Piece piece in pieces)
                if (!SongPartStorage.Exists(piece.name) || !IsSaved(piece)) SongPartStorage.Save(piece.riff, piece.name);
        }

        // ---------- What to tell the player ----------

        // For choosing a guitar: "1. Electric Guitar   B F# B E G# C#   66 bars, up to fret 12"
        public static string DescribeTrack(int number, GuitarProFile.Track track)
        {
            int highest = track.bars.SelectMany(bar => bar).Select(note => note.fret).DefaultIfEmpty(0).Max();
            return $"{number}. {track.name.Replace('<', ' ')}   {string.Join(" ", track.tuning.Select(pitch => Riff.NoteName(pitch, false)))}   {track.BarsPlayed} bars, up to fret {highest}";
        }

        public string Report()
        {
            var text = new StringBuilder();
            text.AppendLine(Count(pieces.Count, "riff") + ": " + pieces[0].name + (pieces.Count == 1 ? "" : " to " + pieces[pieces.Count - 1].name));
            if (repeated > 0) text.AppendLine($"{Count(repeated, "part")} of the song came back later, and {(repeated == 1 ? "is" : "are")} only here once.");

            var left = new List<string>();
            if (barsInOddTime > 0) left.Add($"{Count(barsInOddTime, "bar")} in a time signature the game doesn't have");
            if (tooFast > 0) left.Add($"{Count(tooFast, "note")} too fast for a grid of 16ths");
            if (dead > 0) left.Add($"{Count(dead, "dead note")} (x)");
            if (grace > 0) left.Add(Count(grace, "grace note"));
            if (tooHigh > 0) left.Add($"{Count(tooHigh, "note")} above fret {Riff.DefaultMaxFret}");
            Append(text, "LEFT OUT", left);

            var changed = new List<string>();
            if (moved > 0) changed.Add($"{Count(moved, "note")} moved to the nearest 16th (triplets and such)");
            if (pickedAgain > 0) changed.Add($"{Count(pickedAgain, "note")} that {(pickedAgain == 1 ? "rings" : "ring")} across the cut between two riffs: picked again where the next riff starts");
            if (barsWithTempoChange > 0) changed.Add($"{Count(barsWithTempoChange, "bar")} with a tempo change halfway, which now comes a bar later");
            Append(text, "CHANGED", changed);

            Append(text, "PLAYED AS PLAIN NOTES", plain.Count == 0 ? new List<string>() : new List<string> { string.Join(", ", plain.OrderByDescending(technique => technique.Value).Select(technique => $"{technique.Key} ({technique.Value})")) });
            return text.ToString().TrimEnd();
        }

        static void Append(StringBuilder text, string heading, List<string> lines)
        {
            if (lines.Count > 0) text.Append($"\n<color=#FF8C1A>{heading}</color>\n   {string.Join("\n   ", lines)}\n");
        }

        static string Count(int count, string thing) => $"{count} {thing}{(count == 1 ? "" : "s")}";
    }
}
