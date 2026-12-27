using System;
using Shredmancer.Room;
using Shredmancer.Tab;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Store
{
    // The rig in Jubilation's basement: the real lights and smoke, with every fader within reach.
    // Set it up at the desks (AvSpot). The windmill wall runs on the same rig, exactly the way you left it.
    public class AvRig : DuelShow
    {
        static readonly float[] Levels = { 0f, 0.3f, 0.6f, 1f };
        const double IdleTempo = 60.0, Settle = 0.25;

        public StageShow stage;
        public Light[] roomLights; // these step back for the show
        [Range(0f, 1f)] public float smoke = 0.3f, lights = 0.6f;

        int lookIndex, tickedFrame = -1;
        float[] smokes, brights, roomFull;
        TabPlayer sound;
        Riff riff;
        double start;

        public string LookName => stage.Look.genre;
        public string RiffName { get; private set; } = "";
        public bool SoundOn => riff != null;

        public override LightLook Look
        {
            get => stage.Look;
            set
            {
                stage.Look = value;
                lookIndex = Mathf.Max(0, Array.IndexOf(LightLooks.All, value));
            }
        }

        void Awake()
        {
            smokes = new float[stage.sides.Length];
            brights = new float[stage.sides.Length];
            roomFull = Array.ConvertAll(roomLights, lamp => lamp.intensity);
        }

        void OnDisable() => StopSound(); // you went upstairs

        // ---------- The desks ----------

        public void NextLook() => Look = LightLooks.All[(lookIndex + 1) % LightLooks.All.Length];
        public void NextSmoke() => smoke = Next(smoke);
        public void NextLights() => lights = Next(lights);

        static float Next(float level)
        {
            foreach (float higher in Levels)
                if (higher > level + 0.01f) return higher;
            return Levels[0];
        }

        // Plays one of your riffs over and over, with the lights on the beat. Returns what went wrong, or null.
        public string PlaySound(string name)
        {
            try
            {
                riff = SongPartStorage.Load(name);
            }
            catch (Exception e) // the file is damaged or gone
            {
                Debug.LogWarning($"[AV] Couldn't open \"{name}\": {e.Message}");
                riff = null;
                return $"Nothing but hum. \"{name}\" is damaged.";
            }
            if (sound == null)
            {
                sound = new GameObject("AV Sound", typeof(AudioSource)).AddComponent<TabPlayer>();
                sound.transform.SetParent(transform, false);
                sound.SetAmp(new AmpSettings());
            }
            RiffName = name;
            sound.Load(riff);
            sound.Loop = true;
            start = AudioSettings.dspTime + Settle;
            sound.PlayAt(start);
            if (riff.genre != Genres.None) Look = LightLooks.For(riff.genre);
            return null;
        }

        public void StopSound()
        {
            if (riff == null) return;
            riff = null;
            RiffName = "";
            if (sound != null) sound.Stop();
        }

        // ---------- The show ----------

        // The windmill game calls this. It says when the beats are, and the faders say how much.
        public override void Tick(float[] ignoredSmoke, float[] ignoredLights, double beats, bool playing)
        {
            tickedFrame = Time.frameCount;
            Run(beats, playing);
        }

        void LateUpdate()
        {
            if (tickedFrame == Time.frameCount) return;
            double beats = riff != null ? (AudioSettings.dspTime - start) * riff.tempo / 60.0 : Time.timeAsDouble * IdleTempo / 60.0;
            Run(beats, riff != null && beats >= 0.0);
        }

        void Run(double beats, bool playing)
        {
            for (int i = 0; i < smokes.Length; i++)
            {
                smokes[i] = smoke;
                brights[i] = lights;
            }
            stage.Tick(smokes, brights, beats, playing);
            for (int i = 0; i < roomLights.Length; i++) roomLights[i].intensity = roomFull[i] * (1f - 0.55f * lights);
        }
    }
}
