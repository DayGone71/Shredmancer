using System;
using Shredmancer.Characters;
using Shredmancer.Tab;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Venue
{
    // Runs a gig: the band plays one of your saved riffs over and over, and the lights and smoke
    // build up. The club's desks and set list tell it what to do.
    public class BandShow : MonoBehaviour
    {
        public StageShow show;
        public Metronome metronome; // counts in, then plays the click and kick behind the riff
        public Guitarist[] guitarists;
        public Drummer drummer;
        public Singer singer;
        public Light[] houseLights; // these go down when the band starts

        [Header("The guitar amp")]
        public AmpSettings amp = new AmpSettings();

        [Header("How the show builds up (times through the riff)")]
        public int smokeAfter = 1;
        public int everythingAfter = 3;
        [Range(0f, 1f)] public float houseLightsDuringSong = 0.25f;

        public float halfTimeAbove = 130f; // in faster riffs everybody nods once every two beats

        const int Forever = 100000; // beats the metronome is good for
        const float IdleTempo = 50f;

        TabPlayer player;
        Riff riff;
        float[] smoke, lights, houseFull;
        float groove, beat, nods;
        int beatsPerNod = 1;
        int lookIndex;
        double soundDelay; // seconds between the audio clock and your ears

        public bool Playing => riff != null;
        public string SongName { get; private set; } = "";
        public string LookName => LightLooks.All[lookIndex].genre;

        // For anything else that moves to the music, like a crowd.
        public bool Started { get; private set; }     // the count-in is over and the riff is playing
        public double Beats { get; private set; }     // quarter notes since the riff started, below 0 during the count-in
        public float Tempo => Playing ? riff.tempo : 0f;
        public float Groove => groove;                // 0 = no music, 1 = the band is playing
        public int BeatsPerNod => beatsPerNod;        // heads are down when Beats is a multiple of this
        public int TimesThrough { get; private set; } // how often the riff has been played to the end

        void Awake()
        {
            smoke = new float[show.sides.Length];
            lights = new float[show.sides.Length];
            houseFull = Array.ConvertAll(houseLights, light => light.intensity);
        }

        void Start()
        {
            player = new GameObject("Guitar Sound", typeof(AudioSource)).AddComponent<TabPlayer>();
            player.SetAmp(amp);
            AudioSettings.GetDSPBufferSize(out int length, out int buffers);
            soundDelay = Math.Max(0.0, (buffers - 1.5) * length / AudioSettings.outputSampleRate);
        }

        // Returns an empty text, or what went wrong.
        public string Play(string song)
        {
            Riff loaded;
            try
            {
                loaded = SongPartStorage.Load(song);
            }
            catch (Exception e) // the file is damaged or gone
            {
                return $"Couldn't open \"{song}\": {e.Message}";
            }

            Stop();
            riff = loaded;
            SongName = song;
            player.Load(riff); // with the tone it was saved with
            player.Loop = true;
            foreach (Guitarist guitarist in guitarists) guitarist.Follow(riff, player);
            beatsPerNod = riff.tempo > halfTimeAbove ? 2 : 1;
            drummer.beatsPerNod = singer.beatsPerNod = beatsPerNod;
            if (riff.genre != Genres.None) SetLook(Array.IndexOf(LightLooks.All, LightLooks.For(riff.genre)));
            player.PlayAt(metronome.Begin(riff.tempo, 1, Forever, true));
            return "";
        }

        public void Stop()
        {
            if (riff == null) return;
            metronome.Silence();
            player.Stop();
            riff = null;
            SongName = "";
        }

        public void NextLook() => SetLook((lookIndex + 1) % LightLooks.All.Length);

        void SetLook(int index)
        {
            lookIndex = index;
            show.Look = LightLooks.All[index];
        }

        void Update()
        {
            // Everything you see waits for the sound to come out of the speakers.
            double beats = Playing ? (metronome.Now - soundDelay) * riff.tempo / 60.0 : Time.timeAsDouble * IdleTempo / 60.0;
            bool started = Playing && beats >= 0.0;
            Started = started;
            Beats = Playing ? beats : 0.0;
            TimesThrough = started ? (int)(beats / (riff.measures * riff.beatsPerMeasure)) : 0;

            groove = Mathf.MoveTowards(groove, started ? 1f : 0f, Time.deltaTime * 2f);
            // Everybody stops where they are when the song does. Wrapped, because a float gets too coarse after a long song.
            if (started) beat = (float)(beats % 64.0);
            drummer.Pose(beat, groove);
            singer.Pose(beat, groove);
            // The guitarists already nod along while it's being counted in.
            if (Playing) nods = (float)(beats % 64.0) / beatsPerNod;
            foreach (Guitarist guitarist in guitarists) guitarist.NodTo(nods);

            // Dim and lazy between songs, everything at once by the end.
            float smokeNow = 0f, lightsNow = 0.4f;
            if (started)
            {
                if (TimesThrough >= smokeAfter) smokeNow = 0.45f;
                lightsNow = 0.6f;
                if (TimesThrough >= everythingAfter) smokeNow = lightsNow = 1f;
            }
            for (int i = 0; i < smoke.Length; i++)
            {
                smoke[i] = smokeNow;
                lights[i] = lightsNow;
            }
            show.Tick(smoke, lights, beats, started);

            for (int i = 0; i < houseLights.Length; i++)
                houseLights[i].intensity = Mathf.MoveTowards(houseLights[i].intensity,
                    houseFull[i] * (Playing ? houseLightsDuringSong : 1f), houseFull[i] * Time.deltaTime);
        }
    }
}
