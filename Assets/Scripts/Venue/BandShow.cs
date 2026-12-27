using System;
using System.Collections.Generic;
using Shredmancer.Characters;
using Shredmancer.Songs;
using Shredmancer.Tab;
using Shredmancer.Windmill;
using UnityEngine;

namespace Shredmancer.Venue
{
    // Runs a gig: the band plays a whole song once, or one of your riffs over and over, and the lights and smoke
    // go along with it. The club's desks, the set list and the live performance tell it what to do.
    public class BandShow : MonoBehaviour
    {
        public StageShow show;
        public Metronome metronome; // counts in, and plays the click and kick behind a riff
        public Guitarist[] guitarists; // lead guitar, bass, rhythm guitar
        public Drummer drummer;
        public Singer singer;
        public Light[] houseLights; // these go down when the band starts

        [Header("The guitar amp")]
        public AmpSettings amp = new AmpSettings();

        [Header("How the show builds up (times through the riff)")]
        public int smokeAfter = 1;
        public int everythingAfter = 3;
        [Range(0f, 1f)] public float houseLightsDuringSong = 0.25f;

        public float halfTimeAbove = 130f; // when it's faster than this, everybody nods once every two beats

        const int Lead = 0, Bass = 1, Rhythm = 2; // in guitarists
        const int Forever = 100000; // beats the metronome is good for
        const float IdleTempo = 50f;
        const double RingOut = 1.0; // seconds of standing there after the last note of a song

        TabPlayer player;
        SongPlayer songPlayer;
        Riff riff;         // one of these two is null, or both
        SongTimeline song;
        readonly List<SongPartHands> hands = new List<SongPartHands>(); // of the guitarists, in a song
        int section;       // of the song
        float[] smoke, lights, houseFull;
        float groove, beat, nods;
        int beatsPerNod = 1;
        int lookIndex;
        double soundDelay; // seconds between the audio clock and your ears

        public bool Playing => riff != null || song != null;
        public string SongName { get; private set; } = "";
        public string LookName => LightLooks.All[lookIndex].genre;

        // For anything else that moves to the music, like a crowd.
        public bool Started { get; private set; }     // the count-in is over and the music is playing
        public double Beats { get; private set; }     // quarter notes since it started, below 0 during the count-in
        public float Tempo => song != null ? song.sections[section].tempo : riff != null ? riff.tempo : 0f; // right now
        public float Groove => groove;                // 0 = no music, 1 = the band is playing
        public int BeatsPerNod => beatsPerNod;        // heads are down when Beats is a multiple of this
        public int TimesThrough { get; private set; } // how often the riff has been played to the end. A song is played once

        // Only for a whole song; null for a riff.
        public SongTimeline Timeline => song;
        public double Seconds { get; private set; }   // into the music as you hear it, below 0 during the count-in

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
            songPlayer = new GameObject("Song Sound", typeof(AudioSource)).AddComponent<SongPlayer>();
            AudioSettings.GetDSPBufferSize(out int length, out int buffers);
            soundDelay = Math.Max(0.0, (buffers - 1.5) * length / AudioSettings.outputSampleRate);
        }

        // One riff, on repeat. Returns an empty text, or what went wrong.
        public string Play(string riffName)
        {
            Riff loaded;
            try
            {
                loaded = SongPartStorage.Load(riffName);
            }
            catch (Exception e) // the file is damaged or gone
            {
                return $"Couldn't open \"{riffName}\": {e.Message}";
            }

            Stop();
            riff = loaded;
            SongName = riffName;
            player.Load(riff); // with the tone it was saved with
            player.Loop = true;
            foreach (Guitarist guitarist in guitarists) guitarist.Follow(riff, player);
            NodAt(riff.tempo);
            LookLike(riff.genre);
            player.PlayAt(metronome.Begin(riff.tempo, 1, Forever, true));
            return "";
        }

        // A whole song, once. Returns an empty text, or what went wrong.
        public string PlaySong(string songName)
        {
            Song loaded;
            try
            {
                loaded = SongStorage.Load(songName, new List<string>());
            }
            catch (Exception e)
            {
                return $"Couldn't open \"{songName}\": {e.Message}";
            }
            if (loaded.IsEmpty) return $"There's nothing in \"{songName}\" yet.";
            PlaySong(loaded, songName);
            return "";
        }

        // yours is the track the lead guitarist has, or -1 for the lead guitar. With byHand you play it yourself, so
        // the band leaves it out.
        // Returns the audio clock's time of the first beat.
        public double PlaySong(Song newSong, string songName, int yours = -1, bool byHand = false)
        {
            Stop();
            songPlayer.Load(newSong, amp);
            songPlayer.Loop = SongLoop.Off;
            for (int t = 0; t < newSong.tracks.Count; t++) songPlayer.SetMuted(t, byHand && t == yours);
            song = songPlayer.Timeline;
            SongName = songName;
            section = 0;
            Seconds = -10.0; // until the count-in is running
            HandOutParts(newSong, yours >= 0 ? yours : LeadGuitarOf(newSong));
            NodAt(Tempo);
            LookLike(song.sections[0].genre);
            double start = metronome.Begin(Tempo, 1, 0, true); // only the count-in: a song has drums
            songPlayer.PlayAt(start);
            return start;
        }

        // The guitar that says it's the lead, or else the one that plays most. -1 if there's no guitar in it.
        public static int LeadGuitarOf(Song song)
        {
            List<int> guitars = song.TracksPlaying(Instruments.Guitar);
            int lead = guitars.FindIndex(t => song.tracks[t].name.IndexOf("lead", StringComparison.OrdinalIgnoreCase) >= 0);
            return guitars.Count == 0 ? -1 : guitars[Math.Max(0, lead)];
        }

        // Whoever has no part of their own joins in with the lead guitar.
        void HandOutParts(Song newSong, int lead)
        {
            List<int> guitars = newSong.TracksPlaying(Instruments.Guitar), basses = newSong.TracksPlaying(Instruments.Bass);
            int rhythm = guitars.Find(t => t != lead);
            if (!guitars.Exists(t => t != lead)) rhythm = lead;
            var tracks = new int[guitarists.Length];
            tracks[Lead] = lead;
            tracks[Bass] = basses.Count > 0 ? basses[0] : lead;
            tracks[Rhythm] = rhythm;

            hands.Clear();
            for (int i = 0; i < guitarists.Length; i++)
            {
                if (tracks[i] < 0) continue; // only drums in this song
                var part = new SongPartHands(newSong, song, tracks[i]);
                hands.Add(part);
                guitarists[i].Follow(part.riff, part);
            }
        }

        public void Stop()
        {
            if (!Playing) return;
            metronome.Silence();
            if (riff != null) player.Stop();
            if (song != null) songPlayer.Stop();
            foreach (SongPartHands part in hands) part.MoveTo(0.0, false);
            hands.Clear();
            riff = null;
            song = null;
            SongName = "";
        }

        public void NextLook() => SetLook((lookIndex + 1) % LightLooks.All.Length);

        void SetLook(int index)
        {
            lookIndex = index;
            show.Look = LightLooks.All[index];
        }

        void LookLike(string genre)
        {
            if (genre != Genres.None) SetLook(Array.IndexOf(LightLooks.All, LightLooks.For(genre)));
        }

        void NodAt(float tempo)
        {
            beatsPerNod = tempo > halfTimeAbove ? 2 : 1;
            drummer.beatsPerNod = singer.beatsPerNod = beatsPerNod;
        }

        void Update()
        {
            // Everything you see waits for the sound to come out of the speakers.
            Seconds = Playing ? metronome.Now - soundDelay : 0.0;
            if (song != null && Seconds > song.length + RingOut) Stop();
            double beats = song != null ? song.BeatAt(Seconds) : riff != null ? Seconds * riff.tempo / 60.0 : Time.timeAsDouble * IdleTempo / 60.0;
            bool started = Playing && beats >= 0.0 && (song == null || Seconds < song.length);
            Started = started;
            Beats = Playing ? beats : 0.0;
            TimesThrough = started && riff != null ? (int)(beats / (riff.measures * riff.beatsPerMeasure)) : 0;
            if (song != null) FollowSong(started);

            groove = Mathf.MoveTowards(groove, started ? 1f : 0f, Time.deltaTime * 2f);
            // Everybody stops where they are when the song does. Wrapped, because a float gets too coarse after a long song.
            if (started) beat = (float)(beats % 64.0);
            drummer.Pose(beat, groove);
            singer.Pose(beat, groove);
            // The guitarists already nod along while it's being counted in.
            if (Playing) nods = (float)(beats % 64.0) / beatsPerNod;
            foreach (Guitarist guitarist in guitarists) guitarist.NodTo(nods);

            // Dim and lazy between songs.
            float smokeNow = 0f, lightsNow = 0.4f;
            if (started && song != null) LightSection(song.sections[section].kind, out smokeNow, out lightsNow);
            else if (started) // everything at once by the end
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

        void FollowSong(bool started)
        {
            foreach (SongPartHands part in hands) part.MoveTo(Seconds, started);
            int now = song.measures[song.MeasureAt(Seconds)].section;
            if (now == section) return;
            string before = song.sections[section].genre;
            section = now;
            NodAt(Tempo);
            // Somebody at the light desk may have picked another look, so only a change of genre changes it.
            if (song.sections[now].genre != before) LookLike(song.sections[now].genre);
        }

        // The big moments get everything there is.
        static void LightSection(string kind, out float smoke, out float lights)
        {
            switch (kind)
            {
                case "Chorus": case "Breakdown": case "Solo": smoke = lights = 1f; break;
                case "Bridge": case "Outro": smoke = 0.7f; lights = 0.8f; break;
                case "Intro": case "Interlude": smoke = 0.3f; lights = 0.5f; break;
                default: smoke = 0.45f; lights = 0.65f; break;
            }
        }
    }
}
