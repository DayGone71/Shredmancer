using System;
using System.Collections.Generic;
using Shredmancer.Tab;
using UnityEngine;

namespace Shredmancer.Songs
{
    // The song is called Grave Raise (dDd, 2027-01-02), but some of its riffs were saved as "Grave Rise 2" and so on.
    // This gives them the right name when the game starts, together with their bass, their drums and the songs they're in.
    // Once that's done it finds nothing, and it can go.
    static class OldSpelling
    {
        const string Old = "Grave Rise", Right = "Grave Raise";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Fix()
        {
            // The guitar first, because what was made for a riff goes along with it.
            foreach (string instrument in new[] { Instruments.Guitar, Instruments.Bass, Instruments.Drums })
            foreach (string name in SongPartStorage.List(instrument))
            {
                if (!name.StartsWith(Old, StringComparison.Ordinal)) continue;
                string better = Right + name.Substring(Old.Length);
                if (PartRenamer.IsTaken(instrument, better, null)) continue;
                try
                {
                    PartRenamer.Rename(instrument, name, better, null, new List<string>());
                    Debug.Log($"[Songs] \"{name}\" is called \"{better}\" now.");
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Songs] \"{name}\" keeps its old name: {e.Message}");
                }
            }
        }
    }
}
