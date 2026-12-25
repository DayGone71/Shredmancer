using UnityEngine;

namespace Shredmancer.Songs
{
    // Remembers the song you're working on while you're somewhere else in the game.
    public static class ComposerSession
    {
        // The song, as the Composer left it.
        public static Song Song;
        public static string SongName = "";
        public static bool Unsaved, IsRecovered;
        public static int Track, Measure;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Song = null;
            SongName = "";
            Unsaved = IsRecovered = false;
            Track = Measure = 0;
        }
    }
}
