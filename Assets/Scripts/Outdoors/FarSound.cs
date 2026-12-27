using System;
using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // Makes the sound of this object quieter the further away you are, and puts it on the side it comes from. Unity
    // only does that for recordings, and the guitars here make their sound while they play. Add it after what plays.
    public class FarSound : MonoBehaviour
    {
        const float FullWithin = 5f;

        volatile float left = 0f, right = 0f;
        float nowLeft, nowRight; // only for the audio thread
        Transform ears;

        void Update()
        {
            if (ears == null)
            {
                var player = FindFirstObjectByType<RoomPlayer>(FindObjectsInactive.Include);
                if (player == null) return;
                ears = player.eyes;
            }
            Vector3 way = transform.position - ears.position;
            float far = way.magnitude, loud = Loudness(far);
            float side = far < 0.1f ? 0f : Vector3.Dot(ears.right, way / far) * Mathf.InverseLerp(1f, 6f, far) * 0.6f;
            left = loud * Mathf.Min(1f, 1f - side);
            right = loud * Mathf.Min(1f, 1f + side);
        }

        public static float Loudness(float metres)
        {
            float share = FullWithin / Mathf.Max(FullWithin, metres);
            return share * Mathf.Clamp01((ParkRules.HeardFrom - metres) / (ParkRules.HeardFrom * 0.5f));
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float step = (float)channels / Math.Max(1, data.Length), fromLeft = nowLeft, fromRight = nowRight, toLeft = left, toRight = right;
            for (int i = 0; i < data.Length; i += channels)
            {
                float share = i / channels * step;
                float l = fromLeft + (toLeft - fromLeft) * share, r = fromRight + (toRight - fromRight) * share;
                for (int c = 0; c < channels; c++) data[i + c] *= c == 0 ? l : c == 1 ? r : (l + r) * 0.5f;
            }
            nowLeft = toLeft;
            nowRight = toRight;
        }
    }
}
