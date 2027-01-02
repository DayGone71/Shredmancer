using System;
using System.Globalization;

namespace Shredmancer.Tab
{
    // Lengths and places in a riff are whole numbers of ticks. The number per beat can be divided by everything that
    // tabs use: 64ths with a dot, 128ths, and groups of 3, 5, 7, 9, 11 and 13 of them. So nothing is ever rounded.
    public static class Ticks
    {
        public const long PerBeat = 5765760; // 128 x 9 x 5 x 7 x 11 x 13
        public const long Sixteenth = PerBeat / 4;
        public const long Smallest = PerBeat / 32; // a 128th

        // True for everything you can write without a tuplet.
        public static bool IsPlain(long ticks) => ticks % Smallest == 0;

        public static double ToBeats(long ticks) => ticks / (double)PerBeat;
        public static long FromBeats(double beats) => (long)Math.Round(beats * PerBeat);
    }

    // How long a note is, the way it's written: an 8th, a dotted quarter, a 16th in a group of 5 in the time of 4.
    public struct NoteLength : IEquatable<NoteLength>
    {
        public const int Shortest = 64;
        const int ShortestKnown = 128; // tabs can have them, but the editor doesn't offer them
        const string Exact = "#";

        public int value;          // 4 = a quarter note
        public int dots;
        public int count, inTimeOf; // 3 in the time of 2. 1 and 1 when it's plain.

        public NoteLength(int value, int dots = 0, int count = 1, int inTimeOf = 1)
        {
            this.value = value;
            this.dots = dots;
            this.count = count;
            this.inTimeOf = inTimeOf;
        }

        // Every kind of group you can pick in the editor, the most common ones first.
        public static readonly (int count, int inTimeOf)[] Tuplets =
        {
            (3, 2), (5, 4), (6, 4), (7, 4), (7, 8), (9, 8), (10, 8), (11, 8), (12, 8), (13, 8), (2, 3), (4, 3), (8, 6)
        };

        public static NoteLength Sixteenth => new NoteLength(16);

        public bool IsTuplet => count != inTimeOf;
        public long Plain => Ticks.PerBeat * 4 / value;                       // without the dot and the group
        public long Unit => Plain * inTimeOf / count;                         // one of the group
        public long Group => Plain * inTimeOf;                                // all of the group
        public long Length => (Plain * 2 - (Plain >> dots)) * inTimeOf / count;

        public bool Equals(NoteLength other) => value == other.value && dots == other.dots && count * other.inTimeOf == other.count * inTimeOf;
        public override bool Equals(object other) => other is NoteLength length && Equals(length);
        public override int GetHashCode() => (int)(Length % int.MaxValue);

        // False for a length that can't be written as one note, like five 16ths.
        public static bool TryFrom(long ticks, out NoteLength length)
        {
            for (int dots = 0; dots <= 2; dots++)
                if (TryFrom(ticks, dots, 1, 1, out length)) return true;
            foreach ((int count, int inTimeOf) in Tuplets)
                for (int dots = 0; dots <= 1; dots++)
                    if (TryFrom(ticks, dots, count, inTimeOf, out length)) return true;
            length = Sixteenth;
            return false;
        }

        static bool TryFrom(long ticks, int dots, int count, int inTimeOf, out NoteLength length)
        {
            for (int value = 1; value <= ShortestKnown; value *= 2)
            {
                length = new NoteLength(value, dots, count, inTimeOf);
                if (length.Length == ticks && (Ticks.PerBeat * 4 / value >> dots) << dots == Ticks.PerBeat * 4 / value) return true;
            }
            length = Sixteenth;
            return false;
        }

        // The longest plain note that still fits, or false if not even the shortest does.
        public static bool LongestIn(long room, out NoteLength length)
        {
            for (int value = 1; value <= ShortestKnown; value *= 2)
            {
                length = new NoteLength(value);
                if (length.Length <= room) return true;
            }
            length = Sixteenth;
            return false;
        }

        // ---------- As text ----------

        // For files: "8", "8." with a dot, "8(3:2)" in a triplet, "#1801800" for anything that has no name.
        public static string Write(long ticks)
        {
            if (!TryFrom(ticks, out NoteLength length)) return Exact + ticks.ToString(CultureInfo.InvariantCulture);
            return length.value + new string('.', length.dots) + (length.IsTuplet ? $"({length.count}:{length.inTimeOf})" : "");
        }

        // Returns 0 if it isn't a length.
        public static long Read(string text)
        {
            if (text.StartsWith(Exact, StringComparison.Ordinal)) return Number(text.Substring(1));
            int count = 1, inTimeOf = 1, bracket = text.IndexOf('(');
            if (bracket >= 0)
            {
                string[] group = text.Substring(bracket + 1).TrimEnd(')').Split(':');
                if (group.Length != 2) return 0;
                count = (int)Math.Min(1000, Number(group[0]));
                inTimeOf = (int)Math.Min(1000, Number(group[1]));
                text = text.Substring(0, bracket);
            }
            string plain = text.TrimEnd('.');
            long value = Number(plain);
            int dots = text.Length - plain.Length;
            if (value < 1 || value > ShortestKnown || (value & (value - 1)) != 0 || dots > 2 || count < 1 || inTimeOf < 1) return 0;
            return new NoteLength((int)value, dots, count, inTimeOf).Length;
        }

        static long Number(string text) =>
            long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long number) ? number : 0;

        // "8th", "dotted quarter", "16th, 5 in the time of 4"
        public override string ToString()
        {
            string name = value == 1 ? "whole" : value == 2 ? "half" : value == 4 ? "quarter" : value == 32 ? "32nd" : value + "th";
            if (dots > 0) name = (dots == 1 ? "dotted " : "double dotted ") + name;
            return !IsTuplet ? name : count == 3 && inTimeOf == 2 ? name + " triplet" : $"{name}, {count} in the time of {inTimeOf}";
        }

        // "an 8th note too long", "1.25 beats too short". For Riff.TooLong.
        public static string DescribeTooLong(long ticks)
        {
            long amount = Math.Abs(ticks);
            string much = Ticks.ToBeats(amount).ToString("0.##", CultureInfo.InvariantCulture) + " beats";
            if (TryFrom(amount, out NoteLength length) && !length.IsTuplet) much = (length.value == 8 && length.dots == 0 ? "an " : "a ") + length + " note";
            return much + (ticks > 0 ? " too long" : " too short");
        }

        public static string Describe(long ticks) =>
            TryFrom(ticks, out NoteLength length) ? length.ToString() : Ticks.ToBeats(ticks).ToString("0.###", CultureInfo.InvariantCulture) + " beats";
    }
}
