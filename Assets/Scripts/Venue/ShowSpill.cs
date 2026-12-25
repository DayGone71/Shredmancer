using System;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Venue
{
    // One light that throws the stage's colours over the crowd and hits on the beat.
    // It stands in for the whole light show, which would be too much work to draw on that many people.
    [RequireComponent(typeof(Light))]
    public class ShowSpill : MonoBehaviour
    {
        public BandShow band;
        public StageShow show;
        [Range(0f, 1f)] public float idle = 0.25f;     // while nobody plays
        [Range(0f, 1f)] public float offBeat = 0.45f;  // what's left between the beats

        Light lamp;
        float full;

        void Awake()
        {
            lamp = GetComponent<Light>();
            full = lamp.intensity;
        }

        void LateUpdate()
        {
            double beats = band.Beats;
            float sinceBeat = (float)(beats - Math.Floor(beats));
            float playing = band.Started ? Mathf.Lerp(offBeat, 1f, Mathf.Exp(-4f * sinceBeat)) : idle;
            lamp.intensity = Mathf.MoveTowards(lamp.intensity, full * playing, full * Time.deltaTime * 8f);
            float swing = 0.5f + 0.5f * Mathf.Sin((float)(beats % 64.0) * Mathf.PI / 8f);
            lamp.color = Color.Lerp(show.Look.left, show.Look.right, swing);
        }
    }
}
