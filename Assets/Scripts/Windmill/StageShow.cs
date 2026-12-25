using System;
using UnityEngine;

namespace Shredmancer.Windmill
{
    // Runs the stage: the coloured lights, the smoke machines and the moving beams.
    // WindmillGame says how much each side should get; this fades it in and out.
    public class StageShow : DuelShow
    {
        [Serializable]
        public class Side
        {
            public ParticleSystem[] smoke;
            public LineRenderer[] beams; // the light you see in the air...
            public Light wash;           // ...and the light that lands on the character
            [NonSerialized] public float smokeAmount, lightAmount;
        }

        public Side[] sides; // same order as the characters
        public Light leftLight, rightLight, keyLight;

        [Header("At full power")]
        public float smokePerSecond = 45f;
        public float washIntensity = 5f;
        public float beamLength = 5.5f;

        LightLook look = LightLooks.All[0];
        float leftBase, rightBase, keyBase;

        public override LightLook Look
        {
            get => look;
            set
            {
                look = value;
                leftLight.color = look.left;
                rightLight.color = look.right;
            }
        }

        void Awake()
        {
            leftBase = leftLight.intensity;
            rightBase = rightLight.intensity;
            keyBase = keyLight.intensity;
            Look = look;
        }

        // smoke and lights: how much each side gets, 0..1. playing: is the metronome running?
        public override void Tick(float[] smoke, float[] lights, double beats, bool playing)
        {
            float sinceBeat = (float)(beats - Math.Floor(beats));
            float hit = playing ? Mathf.Exp(-4f * sinceBeat) : 0.4f; // 1 on the beat, then dies away
            float fade = Time.deltaTime * 2.5f;
            float most = 0f;

            for (int i = 0; i < sides.Length; i++)
            {
                Side side = sides[i];
                side.smokeAmount = Mathf.MoveTowards(side.smokeAmount, smoke[i], fade);
                side.lightAmount = Mathf.MoveTowards(side.lightAmount, lights[i], fade);
                most = Mathf.Max(most, side.lightAmount);
                Blow(side);
                Shine(side, (float)beats, hit);
            }

            // The normal stage lights step back so the beams stand out.
            float dim = 1f - 0.6f * most;
            float glow = playing ? 0.55f + 0.9f * hit : 1f;
            leftLight.intensity = leftBase * glow * dim;
            rightLight.intensity = rightBase * glow * dim;
            keyLight.intensity = keyBase * dim;
        }

        void Blow(Side side)
        {
            foreach (ParticleSystem machine in side.smoke)
            {
                ParticleSystem.EmissionModule emission = machine.emission;
                emission.rateOverTime = smokePerSecond * side.smokeAmount;
                ParticleSystem.MainModule main = machine.main;
                main.startSpeedMultiplier = Mathf.Lerp(3f, 7f, side.smokeAmount); // more smoke also shoots higher
                Color tint = Color.Lerp(look.smoke, look.left, 0.15f);
                main.startColor = new Color(tint.r * 0.5f, tint.g * 0.5f, tint.b * 0.5f, 0.35f);
            }
        }

        void Shine(Side side, float beats, float hit)
        {
            float brightness = side.lightAmount * Mathf.Lerp(1f, 0.25f + 0.75f * hit, look.pulse);
            int lit = Mathf.CeilToInt(side.lightAmount * side.beams.Length - 0.01f);
            for (int i = 0; i < side.beams.Length; i++)
            {
                LineRenderer beam = side.beams[i];
                beam.enabled = i < lit;
                if (!beam.enabled) continue;

                // Neighbouring beams swing opposite ways, so they cross.
                float swing = Mathf.Sin(beats / look.sweepBeats * 2f * Mathf.PI + i * 0.8f) * look.sweepDegrees;
                if (i % 2 == 1) swing = -swing;
                Vector3 direction = Quaternion.Euler(42f + 6f * (i % 3), swing, 0f) * Vector3.forward;
                Vector3 start = beam.transform.position;
                for (int p = 0; p < beam.positionCount; p++)
                    beam.SetPosition(p, start + direction * (beamLength * p / (beam.positionCount - 1)));

                Color color = i % 2 == 0 ? look.left : look.right;
                color.a = 0.5f * brightness;
                beam.startColor = color;
                color.a = 0f;
                beam.endColor = color;
            }

            side.wash.color = Color.Lerp(look.left, look.right, 0.5f + 0.5f * Mathf.Sin(beats * Mathf.PI / look.sweepBeats));
            side.wash.intensity = washIntensity * brightness;
        }
    }
}
