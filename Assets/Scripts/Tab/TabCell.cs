namespace Shredmancer.Tab
{
    // What one string is doing on one 16th-note step.
    public enum CellType
    {
        Rest, // the string is silent on this step (the default for every cell)
        Fret, // a new note is picked at this fret
        Link  // the note from the step before keeps ringing (a tie)
    }

    [System.Serializable]
    public struct TabCell
    {
        public CellType type;
        public int fret; // only meaningful when type == Fret

        public static TabCell Rest => default;
        public static TabCell Note(int fret) => new TabCell { type = CellType.Fret, fret = fret };
        public static TabCell Linked => new TabCell { type = CellType.Link };
    }
}
