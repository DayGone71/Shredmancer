namespace Shredmancer.Tab
{
    // What one string is doing on one step.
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
        public bool palmMuted; // the same

        public static TabCell Rest => default;
        public static TabCell Note(int fret, bool palmMuted = false) => new TabCell { type = CellType.Fret, fret = fret, palmMuted = palmMuted };
        public static TabCell Linked => new TabCell { type = CellType.Link };

        // The same pitch in the same place. A palm mute doesn't matter for that.
        public bool IsSameNote(TabCell other) => type == other.type && (type != CellType.Fret || fret == other.fret);
    }
}
