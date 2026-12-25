using System;
using UnityEngine;

namespace Shredmancer.Tab
{
    // The knobs on an amp. The player's first amp has everything on 10.
    [Serializable]
    public class AmpSettings
    {
        [Range(0f, 10f)] public float gain = 10f;
        [Range(0f, 10f)] public float bass = 10f;
        [Range(0f, 10f)] public float mid = 10f;
        [Range(0f, 10f)] public float treble = 10f;
    }
}
