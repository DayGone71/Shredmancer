using System;

namespace Shredmancer.Playing
{
    public enum PlayLevel { Easy, Normal, Hard, Expert }

    // Which keys are the frets and which ones pick. The fretting hand has the letters.
    //   Easy     Z X C and A S D, one key at a time, from low notes to high ones instead of real frets.
    //   Normal   two rows, almost whole. The thick strings are at the bottom, the others share the row above.
    //   Hard     three rows, one per pair of strings.
    //   Expert   the number row too.
    // Row 0 is Z to M, 1 is A to L, 2 is Q to P, 3 is 1 to 0.
    public static class FretKeys
    {
        public const int Rows = 4, MostColumns = 10;

        public static readonly string[] Names = { "ZXCVBNM", "ASDFGHJKL", "QWERTYUIOP", "1234567890" };

        // The keys at the end of each row, for Expert. The picture shows the names, Unity needs the paths.
        public static readonly string[] NaturalNames = { ".", ";", "[", "-" }, StrumNames = { "/", "'", "]", "=" }, PinchNames = { "Shift", "Enter", "\\", "Back" };
        public static readonly string[] NaturalPaths = { "period", "semicolon", "leftBracket", "minus" };
        public static readonly string[] StrumPaths = { "slash", "quote", "rightBracket", "equals" };
        public static readonly string[] PinchPaths = { "rightShift", "enter", "backslash", "backspace" };

        public static int RowsFor(PlayLevel level) => level == PlayLevel.Expert ? 4 : level == PlayLevel.Hard ? 3 : 2;

        // How many keys of a row are in use.
        public static int ColumnsFor(PlayLevel level, int row)
        {
            if (row >= RowsFor(level)) return 0;
            return level == PlayLevel.Easy ? 3 : level == PlayLevel.Normal ? Names[row].Length - (row == 0 ? 1 : 2) : Names[row].Length;
        }

        // The row a string is on when it's played alone. String 0 is the thickest one.
        public static int HomeRow(PlayLevel level, int stringFromLow) => Math.Min(Math.Min(2, RowsFor(level) - 1), stringFromLow / 2);

        public static string StringsOn(PlayLevel level, int row) =>
            level == PlayLevel.Easy ? row == 0 ? "lower" : "higher" : row == 0 ? "E  A" : row == 3 ? "chords" : row == 2 ? "B  e" : RowsFor(level) == 2 ? "D G B e" : "D  G";

        // From Normal up: the first key of a row is always the open string. The next one is the fret your hand is
        // at, and so on. hand is the fret under your first finger. Returns -1 if that row has no key for it.
        public static int ColumnFor(PlayLevel level, int row, int fret, int hand)
        {
            if (fret == 0) return 0;
            int column = fret - hand + 1;
            return column >= 1 && column < ColumnsFor(level, row) ? column : -1;
        }

        // From Normal up, the first key of a row is the open string, so a note there needs no finger. Easy has no real
        // frets, so there the chart says which notes are open.
        public static bool FirstKeyIsOpen(PlayLevel level) => level != PlayLevel.Easy;

        public static int FretAt(int column, int hand) => column == 0 ? 0 : hand + column - 1;
    }
}
