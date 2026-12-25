using System;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Room
{
    // The poor man's stage show: smoke over the windowsill, light through the window,
    // a steaming pizza and a flaring TV. Any prop can be missing.
    public class RoomShow : DuelShow
    {
        [Serializable]
        public class Side
        {
            public ParticleSystem smoke;
            public Light light;
            public Renderer screen; // glows with the light: the neon sign or the TV
            [NonSerialized] public float smokeAmount, lightAmount, smokeWanted, lightWanted;
            [NonSerialized] public float normalIntensity;
            [NonSerialized] public Color normalColor;
            [NonSerialized] public bool lit;
        }

        public Side[] sides; // same order as the characters
        public Light[] roomLights; // these step back while the props light up
        public Transform pigeonHead; // nods on the beat

        [Header("At full power")]
        public float smokePerSecond = 40f;
        public float lightIntensity = 5f;
        public float screenGlow = 2.5f;
        public float pigeonNod = 25f; // degrees

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        float[] roomNormal;
        MaterialPropertyBlock glow;
        double beats;

        bool playing, dimmed;
        Quaternion pigeonRest;

        public override LightLook Look { get; set; } = LightLooks.All[0];

        void Awake()
        {
            glow = new MaterialPropertyBlock();
            if (pigeonHead != null) pigeonRest = pigeonHead.localRotation;
            roomNormal = Array.ConvertAll(roomLights, lamp => lamp.intensity);
            foreach (Side side in sides)
            {
                if (side.light == null) continue;
                side.normalIntensity = side.light.intensity;
                side.normalColor = side.light.color;
            }
        }

        public override void Tick(float[] smoke, float[] lights, double beats, bool playing)
        {
            this.beats = beats;
            this.playing = playing;
            for (int i = 0; i < sides.Length; i++)
            {
                sides[i].smokeWanted = smoke[i];
                sides[i].lightWanted = lights[i];
            }
        }

        // Puts the room back to normal at once. Smoke that's already in the air drifts off by itself.
        public void Rest()
        {
            playing = false;
            foreach (Side side in sides) side.smokeWanted = side.lightWanted = side.smokeAmount = side.lightAmount = 0f;
            Update();
        }

        void Update()
        {
            float fade = Time.deltaTime * 2.5f;
            float hit = Mathf.Exp(-4f * (float)(beats - Math.Floor(beats))); // 1 on the beat, then dies away
            float brightness = Mathf.Lerp(1f, 0.25f + 0.75f * hit, Look.pulse);
            float most = 0f;

            for (int i = 0; i < sides.Length; i++)
            {
                Side side = sides[i];
                side.smokeAmount = Mathf.MoveTowards(side.smokeAmount, side.smokeWanted, fade);
                side.lightAmount = Mathf.MoveTowards(side.lightAmount, side.lightWanted, fade);
                most = Mathf.Max(most, side.lightAmount);
                Blow(side);
                // The window keeps one colour, the TV changes channel on every beat.
                bool other = i == 1 && (long)Math.Floor(beats) % 2 == 0;
                Shine(side, other ? Look.right : Look.left, brightness);
            }

            // Only touch the room's lights while they're dimmed, so the room can flicker them itself.
            if (most > 0f || dimmed)
                for (int i = 0; i < roomLights.Length; i++) roomLights[i].intensity = roomNormal[i] * (1f - 0.6f * most);
            dimmed = most > 0f;

            if (pigeonHead != null) pigeonHead.localRotation = pigeonRest * Quaternion.Euler(playing ? pigeonNod * hit : 0f, 0f, 0f);
        }

        void Blow(Side side)
        {
            if (side.smoke == null) return;
            ParticleSystem.EmissionModule emission = side.smoke.emission;
            emission.rateOverTime = smokePerSecond * side.smokeAmount;
            ParticleSystem.MainModule main = side.smoke.main;
            Color tint = Color.Lerp(Look.smoke, Look.left, 0.15f) * 0.5f;
            main.startColor = new Color(tint.r, tint.g, tint.b, 0.35f);
        }

        void Shine(Side side, Color color, float brightness)
        {
            bool on = side.lightAmount > 0f;
            if (!on && !side.lit) return; // leave them alone, they have their own flicker
            side.lit = on;

            if (side.light != null)
            {
                side.light.color = Color.Lerp(side.normalColor, color, side.lightAmount);
                side.light.intensity = Mathf.Lerp(side.normalIntensity, lightIntensity * brightness, side.lightAmount);
            }
            if (side.screen == null) return;
            glow.SetColor(Emission, color * (screenGlow * brightness * side.lightAmount));
            side.screen.SetPropertyBlock(on ? glow : null); // null = back to its own picture
        }
    }
}
