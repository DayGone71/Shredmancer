using UnityEngine;

namespace Shredmancer.Gear
{
    // A guitar or a bass you can see. It knows where every string and fret is, so hands can find them.
    // The middle of the body is at the origin, the face looks along +Z and the neck points along -X.
    // Strings are counted like the tab: 0 is the top line (high e).
    public class GuitarModel : MonoBehaviour
    {
        public const float StringHeight = 0.046f;   // how far the strings are in front of the middle of the body
        public const float NeckMiddle = 0.018f;

        public float scaleLength = 0.66f;           // nut to bridge
        public float bridgeX = 0.07f;
        public float spacingAtNut = 0.0098f;        // from one string to the next
        public float spacingAtBridge = 0.0118f;

        public string guitarName;
        public int frets;
        public Vector3 strapHorn, strapTail;
        public Transform[] strings;

        float[] ringing; // 1 = just picked, fades to 0
        float[] restingWidth;

        public int StringCount => strings.Length;
        public float NutX => bridgeX - scaleLength;

        // Every fret is a little closer to the next one, like on a real neck.
        public float FretX(float fret) => bridgeX - scaleLength * Mathf.Pow(2f, -fret / 12f);

        public float StringY(int s, float x, int stringCount) =>
            (s - (stringCount - 1) * 0.5f) * Mathf.Lerp(spacingAtNut, spacingAtBridge, (x - NutX) / scaleLength);

        public Vector3 OnString(int s, float x) => new Vector3(x, StringY(s, x, StringCount), StringHeight);

        // Where a fingertip goes: just behind the fret.
        public float PressX(int fret) => Mathf.Lerp(FretX(fret - 1), FretX(fret), 0.6f);

        // Makes a string shake.
        public void Pluck(int s)
        {
            if (ringing != null && s < ringing.Length) ringing[s] = 1f;
        }

        void Awake()
        {
            ringing = new float[strings.Length];
            restingWidth = new float[strings.Length];
            for (int s = 0; s < strings.Length; s++) restingWidth[s] = strings[s].localScale.x;
        }

        // Too fast to see each shake, so a ringing string is just drawn wider.
        void Update()
        {
            for (int s = 0; s < strings.Length; s++)
            {
                if (ringing[s] <= 0f) continue;
                ringing[s] = Mathf.Max(0f, ringing[s] - Time.deltaTime * 2.5f);
                Vector3 size = strings[s].localScale;
                size.x = restingWidth[s] * (1f + 2.2f * ringing[s]);
                strings[s].localScale = size;
            }
        }
    }
}
