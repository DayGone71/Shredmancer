using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Shredmancer.Tab
{
    // Cuts one guitar of a Guitar Pro tab into riffs, and keeps count of everything the game can't hold.
    //
    // A new riff starts at every section name, double bar line, tempo change and time signature change, and otherwise
    // only when it gets too long. A riff that's the same few measures over and over is written once. One that comes back
    // later in the song is kept once too. If it comes back with another ending, that's a variation: "03" and "03b".
    public class TabImport
    {
        public class Piece
        {
            public string name;
            public Riff riff;
            public string section;
            public Piece original; // for a variation
        }

        const double SameShare = 0.5; // of its measures, for a variation

        readonly GuitarProFile file;
        readonly GuitarProFile.Track track;
        readonly SortedDictionary<string, int> plain = new SortedDictionary<string, int>();
        int repeated, barsInOddTime, barsWithTempoChange;
        int dead, grace, tooHigh, pickedAgain;

        public readonly List<Piece> pieces = new List<Piece>();

        public TabImport(GuitarProFile file, GuitarProFile.Track track, string fileName)
        {
            this.file = file;
            this.track = track;
            var known = new HashSet<string>();
            string section = "";

            int bar = 0;
            while (bar < file.bars.Count)
            {
                int end = bar + 1;
                while (end < file.bars.Count && !file.bars[end].startsSection && IsSameTime(file.bars[bar], file.bars[end])) end++;
                if (file.bars[bar].startsSection) section = file.bars[bar].sectionName;
                CutRun(bar, end, section, known);
                bar = end;
            }
            NamePieces(fileName);
        }

        static bool IsSameTime(GuitarProFile.Bar a, GuitarProFile.Bar b) => a.beats == b.beats && a.beatUnit == b.beatUnit && Math.Abs(a.tempo - b.tempo) < 0.01;

        // ---------- Cutting ----------

        void CutRun(int first, int end, string section, HashSet<string> known)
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
                int count = Math.Min(end - first, Riff.MaxMeasures);
                Write(first, count, beats, section, known);
                first += count;
            }
        }

        void Write(int first, int count, int beats, string section, HashSet<string> known)
        {
            var tally = new Tally();
            Riff riff = MakeRiff(first, ShortestRound(first, count), beats, tally);
            if (!riff.HasNotes()) return;
            if (!known.Add(Describe(riff)))
            {
                repeated++;
                return;
            }

            // Only what's missing from the riffs you get is counted, not again for every time they come back.
            dead += tally.dead;
            grace += tally.grace;
            tooHigh += tally.tooHigh;
            pickedAgain += tally.pickedAgain;
            foreach (string technique in tally.techniques) plain[technique] = plain.TryGetValue(technique, out int so) ? so + 1 : 1;
            var piece = new Piece { riff = riff, section = section };
            piece.original = pieces.Find(other => other.original == null && other.section == section && IsVariation(riff, other.riff));
            pieces.Add(piece);
        }

        // 8 measures that are the same 2 four times become 2. Never just 1.
        int ShortestRound(int first, int count)
        {
            string[] bars = Enumerable.Range(first, count).Select(DescribeBar).ToArray();
            for (int round = 2; round <= count / 2; round++)
                if (count % round == 0 && Enumerable.Range(round, count - round).All(i => bars[i] == bars[i - round])) return round;
            return count;
        }

        string DescribeBar(int bar) => string.Join(" ", track.bars[bar].OrderBy(note => note.start).ThenBy(note => note.line)
            .Select(note => $"{ToTicks(note.start)}+{ToTicks(note.length)}:{note.line}/{note.fret}{(note.isTied ? "t" : "")}{(note.isDead ? "x" : "")}{(note.isGrace ? "g" : "")}{(note.isPalmMuted ? "m" : "")}"));

        // Starts the same and is mostly the same, like the same riff with another ending.
        static bool IsVariation(Riff riff, Riff of)
        {
            if (riff.beatsPerMeasure != of.beatsPerMeasure || riff.tempo != of.tempo || !riff.tuning.SequenceEqual(of.tuning)) return false;
            int both = Math.Min(riff.measures, of.measures), same = 0;
            for (int m = 0; m < both; m++)
                if (IsSameMeasure(riff, of, m)) same++;
            return IsSameMeasure(riff, of, 0) && same >= both * SameShare;
        }

        static bool IsSameMeasure(Riff a, Riff b, int measure)
        {
            int first = a.FirstStepOf(measure), other = b.FirstStepOf(measure), count = a.StepsIn(measure);
            if (count != b.StepsIn(measure)) return false;
            for (int i = 0; i < count; i++)
            {
                if (a.LengthOf(first + i) != b.LengthOf(other + i)) return false;
                for (int s = 0; s < a.StringCount; s++)
                    if (!a.Get(s, first + i).IsSameNote(b.Get(s, other + i))) return false;
            }
            return true;
        }

        static string Describe(Riff riff)
        {
            SongPart part = SongPart.FromRiff(riff, "");
            return $"{part.tempo} {part.beatsPerMeasure} {string.Join(" ", part.tuning)}\n{part.rhythm}\n{string.Join("\n", part.strings)}";
        }

        // ---------- Writing the notes ----------

        class Tally
        {
            public int dead, grace, tooHigh, pickedAgain;
            public readonly List<string> techniques = new List<string>();
        }

        class Placed
        {
            public GuitarProFile.Note note;
            public long start, end; // in ticks from the start of the riff
            public int s;
        }

        static long ToTicks(double sixteenths) => (long)Math.Round(sixteenths * Ticks.Sixteenth);

        Riff MakeRiff(int first, int count, int beats, Tally tally)
        {
            long measure = beats * Ticks.PerBeat;
            int strings = track.tuning.Length;
            var notes = new List<Placed>();
            for (int i = 0; i < count; i++)
                foreach (GuitarProFile.Note note in track.bars[first + i])
                {
                    if (note.isGrace) tally.grace++;
                    else if (note.isDead) tally.dead++;
                    else if (note.fret > Riff.DefaultMaxFret) tally.tooHigh++;
                    else if (note.line >= 0 && note.line < strings && note.fret >= 0)
                    {
                        long start = i * measure + ToTicks(note.start), end = Math.Min(count * measure, i * measure + ToTicks(note.start + note.length));
                        if (start < end) notes.Add(new Placed { note = note, start = start, end = end, s = strings - 1 - note.line });
                    }
                }

            var riff = new Riff(track.tuning.Reverse().ToArray(), count, Riff.DefaultMaxFret, beats, StepsFor(notes, count, measure)) // the game has the thinnest string first
            {
                tempo = Math.Max(Riff.MinTempo, Math.Min(Riff.MaxTempo, (int)Math.Round(file.bars[first].tempo))), ampOn = !track.isClean, imported = true
            };
            foreach (Placed note in notes.OrderBy(note => note.start))
            {
                int step = riff.StepAt(note.start);
                if (riff.Get(note.s, step).type == CellType.Fret) continue; // two voices on one string
                int before = riff.FindNoteBefore(note.s, step);
                bool rings = note.note.isTied && step > 0 && riff.Get(note.s, step - 1).type != CellType.Rest && riff.Get(note.s, before).fret == note.note.fret;
                if (rings) riff.SetLink(note.s, step);
                else
                {
                    riff.SetFret(note.s, step, note.note.fret, note.note.isPalmMuted);
                    if (note.note.isTied) tally.pickedAgain++; // what it was held from is in the riff before this one
                    else tally.techniques.AddRange(note.note.techniques);
                }
                for (int i = step + 1; i < riff.StepCount && riff.StartOf(i) < note.end; i++) riff.SetLink(note.s, i);
            }
            return riff;
        }

        // A step wherever a note starts or ends. What's in between is cut up until every piece of it can be written as one note.
        static List<long> StepsFor(List<Placed> notes, int count, long measure)
        {
            var edges = new SortedSet<long>();
            for (int m = 0; m <= count; m++) edges.Add(m * measure);
            foreach (Placed note in notes)
            {
                edges.Add(note.start);
                edges.Add(note.end);
            }
            var steps = new List<long>();
            long from = -1;
            foreach (long edge in edges)
            {
                while (from >= 0 && from < edge)
                {
                    steps.Add(from);
                    long length = edge - from, toBeat = Ticks.PerBeat - from % Ticks.PerBeat;
                    if (!NoteLength.TryFrom(length, out _))
                    {
                        if (toBeat < length) length = toBeat;
                        else if (Ticks.IsPlain(from) && NoteLength.LongestIn(length, out NoteLength longest)) length = longest.Length;
                    }
                    from += length;
                }
                from = edge;
            }
            return steps;
        }

        // ---------- Names ----------

        // "Song G1 03", or "Song G1 Verse 1" if the sections have names. Variations get a letter after that.
        void NamePieces(string fileName)
        {
            string title = Clean(file.title) != "" ? Clean(file.title) : Clean(fileName) != "" ? Clean(fileName) : "Tab";
            List<GuitarProFile.Track> guitars = file.tracks.FindAll(other => other.IsGuitar);
            string guitar = guitars.Count > 1 ? $" G{guitars.IndexOf(track) + 1}" : "";
            int digits = Math.Max(2, pieces.Count.ToString().Length);
            var counts = new Dictionary<string, int>();
            var variations = new Dictionary<Piece, int>();
            var endings = new List<string>();
            foreach (Piece piece in pieces)
            {
                if (piece.original != null)
                {
                    variations.TryGetValue(piece.original, out int so);
                    variations[piece.original] = ++so;
                    endings.Add(endings[pieces.IndexOf(piece.original)] + (so < 26 ? ((char)('a' + so)).ToString() : $"-{so + 1}"));
                    continue;
                }
                string section = Shorten(Clean(piece.section), 14);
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
            int variations = pieces.Count(piece => piece.original != null);
            text.AppendLine(Count(pieces.Count - variations, "riff") + (variations == 0 ? "" : $" and {Count(variations, "variation")}") + ": " + pieces[0].name + (pieces.Count == 1 ? "" : " to " + pieces[pieces.Count - 1].name));
            if (repeated > 0) text.AppendLine($"{Count(repeated, "part")} of the song came back later, and {(repeated == 1 ? "is" : "are")} only here once.");

            var left = new List<string>();
            if (barsInOddTime > 0) left.Add($"{Count(barsInOddTime, "bar")} in a time signature the game doesn't have");
            if (dead > 0) left.Add($"{Count(dead, "dead note")} (x)");
            if (grace > 0) left.Add(Count(grace, "grace note"));
            if (tooHigh > 0) left.Add($"{Count(tooHigh, "note")} above fret {Riff.DefaultMaxFret}");
            Append(text, "LEFT OUT", left);

            var changed = new List<string>();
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
