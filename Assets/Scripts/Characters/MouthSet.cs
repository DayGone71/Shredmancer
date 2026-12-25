using UnityEngine;

namespace Shredmancer.Characters
{
    // What a mouth can do. Every character fills these in with their own pictures, so any
    // set of mouths works on any face, and the same speech or song works for everyone.
    // Add new ones at the end: saved sets go by the number.
    public enum MouthShape
    {
        Rest,   // what their face does when nothing is going on
        Closed, // listening, and the M, B and P in speech
        Talk,   // most of the syllables
        Ooh,    // O, U and W, and being impressed
        Ah,     // wide open: held notes
        Laugh,
        Scream, // harsh vocals, and rage

        // Special ones, which only some characters have. The others keep their resting face.
        Hiss,   // Ether and Ravah, baring their fangs
    }

    // One character's mouths, saved as an asset, so it can be shared, swapped or unlocked.
    public class MouthSet : ScriptableObject
    {
        public Texture2D[] pictures; // in the order of MouthShape
        public float[] lipDrop;      // how far the bottom lip moves down, in degrees around the head; only for pierced lips
        public float chuckle;        // how far a laugh bobs up and down, in degrees; 0 holds it still

        // The resting mouth stands in for anything that hasn't been drawn.
        public Texture2D Picture(MouthShape shape)
        {
            int i = (int)shape;
            return i < pictures.Length && pictures[i] != null ? pictures[i] : pictures[0];
        }

        public float LipDrop(MouthShape shape)
        {
            int i = (int)shape;
            return lipDrop != null && i < lipDrop.Length ? lipDrop[i] : 0f;
        }
    }
}
