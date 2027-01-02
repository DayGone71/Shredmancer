using System;
using System.Collections.Generic;
using System.Linq;
using Shredmancer.Bodies;
using Shredmancer.Crowd;
using Shredmancer.Pit;
using Shredmancer.Playing;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.Tab;
using Shredmancer.Venue;
using Shredmancer.Windmill;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Gig
{
    // Playing one of your songs live. You take the lead guitarist's place, the rest of the band plays along, and
    // you see it through their eyes. The crowd hears how well you play (see CrowdCritic).
    //   Space   play        D   level        P   which guitar        T   what you see of the tab
    //   Esc     stop, and then off the stage                         A   autopilot: your hands know the song
    // While you play, the keys are the same as in the practice screen (see GuitarHands).
    //
    // BackstageSpot makes one of these in every place with a band, so the scenes don't need to have it.
    public class LivePerformance : MonoBehaviour
    {
        enum Step { Away, Choosing, Playing }

        const int AutopilotRank = 2; // C: nobody complains, nobody remembers it

        // Remembered from one show to the next.
        static PlayLevel level = PlayLevel.Easy;
        static TabView tabView = TabView.Both;
        static bool autopilot;

        BandShow band;
        RoomPlayer player;
        StageEyes eyes;
        GigScreen screen;
        GuitarHands hands;

        Step step;
        Song song;
        SongTimeline songTimes;
        PlayPiece piece;
        List<int> guitars;
        int track;
        readonly List<CrowdKeys> testKeys = new List<CrowdKeys>();

        public string LastSong { get; private set; } = "";

        // Where you're looking from while you're on stage, null when you're not. For whoever has to know
        // what's in view, like the crowd. Playing on the bridge in the park sets it too (see Outdoors/Busking).
        public static Transform Eyes { get; internal set; }

        public static LivePerformance Create(BandShow band)
        {
            var performance = new GameObject("Live Performance").AddComponent<LivePerformance>();
            performance.band = band;
            return performance;
        }

        // Returns an empty text, or why you can't play that one.
        public string Open(string songName, RoomPlayer you)
        {
            Song loaded;
            try
            {
                loaded = SongStorage.Load(songName, new List<string>());
            }
            catch (Exception e) // the file is damaged or gone
            {
                return $"Couldn't open \"{songName}\": {e.Message}";
            }
            int lead = BandShow.LeadGuitarOf(loaded);
            if (lead < 0) return $"There's no guitar in \"{songName}\" yet, so there's nothing for you to play.";

            song = loaded;
            songTimes = new SongTimeline(song);
            guitars = song.TracksPlaying(Instruments.Guitar);
            track = lead;
            LastSong = songName;
            player = you;
            band.Stop();
            GoOnStage();
            Changed();
            Ask("Four clicks, then you're on.\n<size=75%>Hold the letters and strum as the notes cross the line.\nThe band plays the rest. Your eyes wander by themselves.\n\nEsc: back to the door</size>");
            return "";
        }

        void GoOnStage()
        {
            if (hands == null)
            {
                hands = new GuitarHands(band.metronome, new GameObject("Your Guitar", typeof(AudioSource)).AddComponent<StrumPlayer>());
                hands.Judged += StrumJudged;
                hands.HarmonicDone += text => screen.Explain(text);
                screen = new GigScreen(transform, Play, NextLevel, NextGuitar, NextView, SwitchHands) { Fretted = hands.Fretted };
                eyes = StageEyes.Create(transform, band, player.eyes.GetComponent<Camera>());
            }
            // You're still standing at the door as far as the crowd knows, but nobody walks or looks for you.
            player.enabled = false;
            player.eyes.GetComponent<Camera>().enabled = false;
            player.hud.gameObject.SetActive(false);
            testKeys.Clear();
            testKeys.AddRange(FindObjectsByType<CrowdKeys>(FindObjectsSortMode.None).Where(keys => keys.enabled)); // C, V, B and the numbers are frets now
            foreach (CrowdKeys keys in testKeys) keys.enabled = false;

            hands.Enable();
            hands.SetLevel(level);
            screen.Open();
            eyes.Open();
            Eyes = eyes.Eyes;
            SeeCrowdFromStage(true);
            step = Step.Choosing;
        }

        void Leave()
        {
            step = Step.Away;
            Eyes = null;
            SeeCrowdFromStage(false);
            hands.Disable();
            eyes.Close();
            screen.Close();
            foreach (CrowdKeys keys in testKeys)
                if (keys != null) keys.enabled = true;
            player.hud.gameObject.SetActive(true);
            player.hud.ShowWallet();
            player.eyes.GetComponent<Camera>().enabled = true;
            player.enabled = true; // it takes the mouse again
        }

        // From up here they're a dark crowd, which is also a lot less work to draw.
        static void SeeCrowdFromStage(bool onStage)
        {
            foreach (MoshPit pit in FindObjectsByType<MoshPit>(FindObjectsSortMode.None)) pit.SeenFromStage = onStage;
        }

        void OnDestroy()
        {
            if (step != Step.Away) Eyes = null;
            hands?.Dispose();
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (step == Step.Away) return;
            Cursor.visible = GameMenu.IsOpen;
            if (step == Step.Playing) hands.Paused = GameMenu.IsOpen;
            if (GameMenu.IsOpen) return;

            Keyboard kb = Keyboard.current;
            bool escape = kb != null && kb.escapeKey.wasPressedThisFrame;
            if (step == Step.Choosing)
            {
                if (escape) Leave();
                else if (kb != null) screen.HandleKeys(kb);
                return;
            }
            if (escape)
            {
                EndSong();
                Ask("You stopped in the middle of a song. No pay for that.\n<size=75%>\nEsc: back to the door</size>");
                return;
            }

            if (!band.Playing) // the song is over, and so is the clock
            {
                Finish();
                return;
            }
            double now = band.metronome.Now;
            hands.Advance(now);
            screen.Follow(now);
            screen.ShowStats(hands.Judge);
            CrowdCritic critic = CrowdCritic.Here;
            if (critic != null)
            {
                critic.Follow(band.Seconds);
                screen.ShowRoom(critic.Room);
            }
        }

        // ---------- The song ----------

        void Play()
        {
            Changed(); // clears the marks of the last time
            screen.Begin(CrowdCritic.Here != null);
            if (!autopilot) hands.Begin(piece, band.amp, PlayerBody.Grace); // nerves, drinks and sore arms count in front of people
            hands.StartsAt(band.PlaySong(song, LastSong, track, !autopilot));
            if (CrowdCritic.Here != null) CrowdCritic.Here.StartSong(band.Timeline);
            eyes.StartSong();
            step = Step.Playing;
        }

        void StrumJudged(Hit hit, int index, string reason)
        {
            float worth = (float)StrumJudge.Worth(hit);
            screen.Mark(hit, index, reason);
            eyes.Played(worth);
            if (CrowdCritic.Here != null) CrowdCritic.Here.Played(worth);
        }

        void EndSong()
        {
            band.Stop();
            if (hands.Playing) hands.Stop();
            if (CrowdCritic.Here != null) CrowdCritic.Here.EndSong();
            step = Step.Choosing;
        }

        void Finish()
        {
            StrumJudge you = hands.Judge; // null on autopilot
            int harmonics = hands.Harmonics;
            EndSong();

            int rank = you == null ? AutopilotRank : WindmillRank.Level(you.LockedShare, you.Steadiness, you.AllLocked);
            string text = you == null
                ? "Your hands knew the way. Solid, but nobody will talk about it tomorrow.\n"
                : $"<size=150%>Rank {WindmillRank.Name(you.LockedShare, you.Steadiness, you.AllLocked)}</size>\n{WindmillHud.Percent(you.Steadiness)} steady, {WindmillHud.Percent(you.LockedShare)} locked, best streak {you.BestStreak}{(harmonics == 0 ? "" : harmonics == 1 ? ", 1 harmonic" : $", {harmonics} harmonics")}\n";

            CrowdCritic critic = CrowdCritic.Here;
            float room = 0f;
            int came = 0;
            if (critic != null)
            {
                room = critic.Room;
                came = critic.Came;
                text += $"The room: {WindmillHud.Percent(room)}.   {critic.Came} came in, {critic.Left} left.\n";
                if (!string.IsNullOrEmpty(critic.Best)) text += $"Hottest: {critic.Best}.";
                if (!string.IsNullOrEmpty(critic.Worst) && critic.Worst != critic.Best) text += $"   Coldest: {critic.Worst}.";
                text += "\n";
            }

            (int cash, int rep) = GigPay.For(rank, room, came, songTimes.length);
            PlayerSave save = PlayerSave.Current;
            save.cash += cash;
            save.rep += rep;
            using (BodyLog.During("A song on stage")) PlayerBody.Tire(BodyRules.ShowCosts);
            save.Save();
            Ask(text + $"<color=#FFC23F>+${cash}    +{rep} rep</color>\n<size=70%>Space: play it again     Esc: back to the door</size>");
        }

        // ---------- Before you go on ----------

        void NextLevel()
        {
            level = (PlayLevel)(((int)level + 1) % 4);
            hands.SetLevel(level);
            Changed();
        }

        void NextGuitar()
        {
            track = guitars[(guitars.IndexOf(track) + 1) % guitars.Count];
            Changed();
        }

        void NextView()
        {
            tabView = (TabView)(((int)tabView + 1) % 3);
            Changed();
        }

        void SwitchHands()
        {
            autopilot = !autopilot;
            Changed();
        }

        void Changed()
        {
            piece = PlayPiece.FromSong(song, songTimes, track, level, 0);
            screen.Load(piece, tabView);
            screen.ShowChoices(level, song.tracks[track].name, guitars.Count > 1, tabView, autopilot);
        }

        void Ask(string text) => screen.Ask(LastSong, text);
    }
}
