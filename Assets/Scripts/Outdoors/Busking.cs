using System;
using System.Collections.Generic;
using System.Linq;
using Shredmancer.Bodies;
using Shredmancer.Characters;
using Shredmancer.Gear;
using Shredmancer.Gig;
using Shredmancer.Playing;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.Tab;
using Shredmancer.Venue;
using Shredmancer.Windmill;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Outdoors
{
    // Playing Leo's guitar on the bridge. It works like a show (see Gig/LivePerformance), with the same keys, but you're
    // alone: only your own part of the song, or one riff, and never with an amp. There's no pay. People who like it stop,
    // and every one of them decides for themselves what it's worth (see ParkPeople and ParkRules).
    public class Busking : MonoBehaviour
    {
        enum Step { Away, Choosing, Playing }

        const int AutopilotRank = 2;                    // C, like on stage
        const float StartsAs = 0.62f, StrumCounts = 0.1f; // how good you sound: at first, and how much one strum changes it
        const float AutopilotIs = 0.55f;
        const float AfterTheEnd = 0.8f;                 // seconds that the last notes ring

        // Where you look. Degrees, metres and seconds.
        const float EyesAboveNeck = 0.24f, EyesForward = 0.10f, LookBelow = 7f, TurnSmooth = 0.7f;
        const float LookDownAt = 0.4f, LookUpAt = 0.55f, DownYaw = -34f, DownPitch = 79f, OverGuitar = 0.30f, TowardsNeck = 0.14f;

        // Remembered from one time to the next.
        static PlayLevel level = PlayLevel.Easy;
        static TabView tabView = TabView.Both;
        static bool autopilot;

        public static bool IsOn { get; private set; }      // you've got the guitar
        public static bool IsPlaying { get; private set; } // and there's music

        // Where a riff is, for the hands.
        class RiffClock : IRiffClock
        {
            public bool IsPlaying { get; set; }
            public int CurrentStep { get; set; }
            public bool Loop => true;
        }

        Busker busker;
        RoomPlayer player;
        GigScreen screen;
        GuitarHands hands;
        Metronome beat;
        SongPlayer songByItself;
        TabPlayer riffByItself;
        Camera view;

        Step step;
        Song song;             // or
        Riff riff;
        SongTimeline times;
        SongPartHands songHands;
        readonly RiffClock riffClock = new RiffClock();
        PlayPiece piece;
        List<int> guitars;
        int track, tips, tippers;
        string pieceName;
        Func<string> message; // what the screen says between two pieces

        WindmillBody you;
        Guitarist yours;
        float eyeHeight, yaw, pitch, yawSpeed, pitchSpeed, leaning, leanSpeed, wantedYaw, wantedPitch, lookFor, going;
        bool down;

        public string LastPick { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartFresh() => IsOn = IsPlaying = false;

        public static Busking Create(Busker busker)
        {
            var busking = new GameObject("Busking").AddComponent<Busking>();
            busking.busker = busker;
            return busking;
        }

        // Returns an empty text, or why you can't play that one.
        public string Open(string pick, string name, bool isRiff, RoomPlayer walker)
        {
            try
            {
                Riff loadedRiff = isRiff ? SongPartStorage.Load(name) : null;
                Song loaded = isRiff ? null : SongStorage.Load(name, new List<string>());
                int lead = isRiff ? 0 : BandShow.LeadGuitarOf(loaded);
                if (lead < 0) return $"There's no guitar in \"{name}\" yet, so there's nothing for you to play.";
                riff = loadedRiff;
                song = loaded;
                track = lead;
            }
            catch (Exception e) // the file is damaged or gone
            {
                return $"Couldn't open \"{name}\": {e.Message}";
            }
            times = song == null ? null : new SongTimeline(song);
            guitars = song == null ? new List<int> { 0 } : song.TracksPlaying(Instruments.Guitar);
            LastPick = pick;
            pieceName = name;
            player = walker;
            TakeTheGuitar();
            Changed();
            Ask(() => "Four clicks, then it's just you.\n<size=75%>Hold the letters and strum as the notes cross the line.\nPeople stop when it's good, and pay what they think it's worth.\n\nEsc: put the guitar back</size>");
            return "";
        }

        // ---------- With the guitar, and without it ----------

        void TakeTheGuitar()
        {
            if (hands == null) MakeThings();
            player.enabled = false;
            player.eyes.GetComponent<Camera>().enabled = false;
            player.hud.gameObject.SetActive(false);
            IsOn = true;
            tips = tippers = 0;

            Transform spot = busker.Spot;
            you = PlayerFighter.Build(spot, 0); // the character you made, or null
            if (you == null && PersonBuilder.Ready)
            {
                you = PersonBuilder.Build(PersonRecipe.Random(1));
                you.transform.SetPositionAndRotation(spot.position, spot.rotation);
            }
            eyeHeight = 1.62f;
            if (you != null)
            {
                eyeHeight = you.hips.position.y + (you.neck.position - you.hips.position).magnitude + EyesAboveNeck * you.transform.lossyScale.y - spot.position.y;
                yours = GuitaristBuilder.Build(you, busker.strap, busker.pick);
                yours.Hold(busker.guitar);
                // You can't see your own head, so it's as good as gone. The rest of you is still there when you look down.
                you.neck.localScale = Vector3.one * 0.0001f;
                foreach (Component hair in you.GetComponentsInChildren<HairStrands>().Cast<Component>().Concat(you.GetComponentsInChildren<HairLocks>()).Concat(you.GetComponentsInChildren<HairTail>()))
                    if (hair.TryGetComponent(out Renderer picture)) picture.enabled = false;
            }

            hands.Enable();
            hands.SetLevel(level);
            screen.Open();
            view.gameObject.SetActive(true);
            LivePerformance.Eyes = view.transform;
            yaw = yawSpeed = pitchSpeed = leaning = leanSpeed = 0f;
            pitch = 4f;
            down = false;
            LookSomewhere();
            step = Step.Choosing;
        }

        void MakeThings()
        {
            beat = new GameObject("Your foot", typeof(AudioSource)).AddComponent<Metronome>();
            beat.volumeWithRiff = 0.16f; // on the planks
            beat.transform.SetParent(transform, false);
            hands = new GuitarHands(beat, Sound<StrumPlayer>("Your guitar"));
            hands.Judged += StrumJudged;
            hands.HarmonicDone += text => screen.Explain(text);
            songByItself = Sound<SongPlayer>("Your song");
            riffByItself = Sound<TabPlayer>("Your riff");
            screen = new GigScreen(transform, Play, NextLevel, NextGuitar, NextView, SwitchHands) { Fretted = hands.Fretted };

            view = new GameObject("Busking Eyes", typeof(Camera)).GetComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.CopyFrom(player.eyes.GetComponent<Camera>());
            view.fieldOfView = 68f;
            view.tag = "MainCamera";
            view.gameObject.SetActive(false);

            T Sound<T>(string called) where T : Component
            {
                var thing = new GameObject(called, typeof(AudioSource)).AddComponent<T>();
                thing.transform.SetParent(transform, false);
                return thing;
            }
        }

        void Leave()
        {
            step = Step.Away;
            LivePerformance.Eyes = null;
            hands.Disable();
            screen.Close();
            view.gameObject.SetActive(false);
            if (yours != null) yours.LetGo(busker.Rest, busker.Shelf);
            if (you != null) Destroy(you.gameObject);
            you = null;
            yours = null;
            IsOn = false;
            PlayerSave.Current.Save();
            player.hud.gameObject.SetActive(true);
            player.hud.ShowWallet();
            player.eyes.GetComponent<Camera>().enabled = true;
            player.enabled = true; // it takes the mouse again
        }

        void OnDestroy()
        {
            if (step != Step.Away)
            {
                LivePerformance.Eyes = null;
                PlayerSave.Current.Save();
            }
            IsOn = IsPlaying = false;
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
                EndPiece();
                Ask(() => $"You stopped halfway. They noticed.\n{TipsSoFar}\n<size=75%>\nEsc: put the guitar back</size>");
                return;
            }

            double now = beat.Now;
            if (now > piece.length + AfterTheEnd)
            {
                Finish();
                return;
            }
            hands.Advance(now);
            MoveHands(now);
            screen.Follow(now);
            screen.ShowStats(hands.Judge);
            if (ParkPeople.Here == null) return;
            // Nobody judges the count-in.
            if (now > 0.0) ParkPeople.Here.Music(going, Tempo / 60f, Tipped);
            screen.ShowRoom(ParkPeople.Here.Room, "THE BRIDGE");
        }

        void MoveHands(double now)
        {
            bool playing = now >= 0.0 && now < piece.length;
            if (song != null)
            {
                songHands.MoveTo(Math.Max(0.0, Math.Min(now, times.length - 0.001)), playing);
                songHands.riff.ampOn = false; // nobody headbangs to this
                return;
            }
            riffClock.IsPlaying = playing;
            riffClock.CurrentStep = playing ? riff.StepAtBeat(now * riff.tempo / 60.0 % (riff.measures * riff.beatsPerMeasure)) : 0;
        }

        float Tempo => song == null ? riff.tempo : times.SectionAt(Math.Max(0.0, Math.Min(beat.Now, times.length - 0.001))).tempo;

        // ---------- The music ----------

        void Play()
        {
            Changed(); // clears the marks of the last time
            screen.Begin(ParkPeople.Here != null);
            going = autopilot ? AutopilotIs : StartsAs;
            bool steady = song == null || times.sections.All(section => section.tempo == times.sections[0].tempo);
            int tempo = song == null ? riff.tempo : times.sections[0].tempo;
            if (!autopilot) hands.Begin(piece, new AmpSettings(), PlayerBody.Grace);
            // Your foot keeps time, except in a song that changes its mind about it.
            double start = beat.Begin(tempo, 1, steady ? Mathf.RoundToInt((float)(piece.length * tempo / 60.0)) : 0, true);
            hands.StartsAt(start);
            if (autopilot) PlayByItself(start);
            if (yours != null)
            {
                if (song != null) yours.Follow((songHands = new SongPartHands(song, times, track)).riff, songHands);
                else yours.Follow(riff, riffClock);
            }
            else if (song != null) songHands = new SongPartHands(song, times, track);
            step = Step.Playing;
            IsPlaying = true;
        }

        void PlayByItself(double start)
        {
            if (song == null)
            {
                riffByItself.Load(riff);
                riffByItself.Loop = true;
                riffByItself.PlayAt(start);
                return;
            }
            songByItself.Load(song, new AmpSettings());
            for (int t = 0; t < song.tracks.Count; t++) songByItself.SetMuted(t, t != track);
            bool[] amp = songByItself.Timeline.tracks[track].amp;
            for (int m = 0; m < amp.Length; m++) amp[m] = false;
            songByItself.PlayAt(start);
        }

        void StrumJudged(Hit hit, int index, string reason)
        {
            going = Mathf.Lerp(going, (float)StrumJudge.Worth(hit), StrumCounts);
            screen.Mark(hit, index, reason);
        }

        void Tipped(int dollars)
        {
            tips += dollars;
            tippers++;
            PlayerSave.Current.cash += dollars;
            if (step == Step.Playing) screen.Explain($"<color=#FFC23F>+${dollars}</color>");
            else if (step == Step.Choosing) // the last ones come after the last note
            {
                PlayerSave.Current.Save();
                screen.Ask(pieceName, message());
            }
        }

        void EndPiece()
        {
            beat.Silence();
            if (hands.Playing) hands.Stop();
            if (song == null && riffByItself.IsPlaying) riffByItself.Stop();
            if (song != null && songByItself.IsPlaying) songByItself.Stop();
            riffClock.IsPlaying = false;
            songHands?.MoveTo(0.0, false);
            IsPlaying = false;
            step = Step.Choosing;
        }

        void Finish()
        {
            StrumJudge judge = hands.Judge; // null on autopilot
            int rank = judge == null ? AutopilotRank : WindmillRank.Level(judge.LockedShare, judge.Steadiness, judge.AllLocked);
            string text = judge == null
                ? "Your hands knew the way. You watched the ducks.\n"
                : $"<size=150%>Rank {WindmillRank.Name(judge.LockedShare, judge.Steadiness, judge.AllLocked)}</size>\n{WindmillHud.Percent(judge.Steadiness)} steady, {WindmillHud.Percent(judge.LockedShare)} locked, best streak {judge.BestStreak}\n";
            EndPiece();
            if (ParkPeople.Here != null) ParkPeople.Here.SongOver();
            int rep = ParkRules.Rep(rank, tippers);
            PlayerSave.Current.rep += rep;
            using (BodyLog.During("Busking")) PlayerBody.Tire(BodyRules.ShowCosts * Mathf.Clamp01((float)piece.length / 90f));
            PlayerSave.Current.Save();
            Ask(() => $"{text}{TipsSoFar}{(rep > 0 ? $"    <color=#FFC23F>+{rep} rep</color>" : "")}\n<size=70%>Space: play it again     Esc: put the guitar back</size>");
        }

        string TipsSoFar => tippers == 0 ? "Nothing in the case yet." : $"<color=#FFC23F>${tips} in the case</color>, from {(tippers == 1 ? "one person" : tippers + " people")}.";

        // ---------- Before you play ----------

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
            if (song == null) riff.ampOn = false;
            piece = song != null ? PlayPiece.FromSong(song, times, track, level, 0) : PlayPiece.FromRiff(riff, level, 1.0, pieceName);
            foreach (PieceMeasure measure in piece.measures) measure.amp = false; // it's an acoustic
            screen.Load(piece, tabView);
            screen.ShowChoices(level, song != null ? song.tracks[track].name : "Leo's guitar", guitars.Count > 1, tabView, autopilot);
        }

        void Ask(Func<string> text)
        {
            message = text;
            screen.Ask(pieceName, text());
        }

        // ---------- What you see ----------

        void LookSomewhere()
        {
            // The people in front of you, the case, or over their heads at the stone.
            Vector3 eyes = busker.Spot.position + Vector3.up * eyeHeight, at = new Vector3(UnityEngine.Random.Range(-9f, 9f), UnityEngine.Random.Range(1f, 9f), 0f);
            ParkWalker[] here = FindObjectsByType<ParkWalker>(FindObjectsSortMode.None).Where(one => one.doing != ParkWalker.Doing.Walking).ToArray();
            if (here.Length > 0 && UnityEngine.Random.value < 0.75f) at = here[UnityEngine.Random.Range(0, here.Length)].body.neck.position;
            Vector3 way = at - eyes;
            wantedYaw = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -60f, 60f);
            wantedPitch = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -12f, 14f) + LookBelow; // the tab covers the bottom of the screen
            lookFor = UnityEngine.Random.Range(3.5f, 7f);
        }

        void LateUpdate()
        {
            if (step == Step.Away) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            if ((lookFor -= dt) < 0f) LookSomewhere();
            // Losing the song? Then your eyes go to your hands until you've got it back.
            down = step == Step.Playing && !autopilot && yours != null && going < (down ? LookUpAt : LookDownAt);
            leaning = Mathf.SmoothDamp(leaning, down ? 1f : 0f, ref leanSpeed, 0.5f, 10f, dt);
            yaw = Mathf.SmoothDamp(yaw, down ? DownYaw : wantedYaw, ref yawSpeed, TurnSmooth, 160f, dt);
            pitch = Mathf.SmoothDamp(pitch, down ? DownPitch : wantedPitch, ref pitchSpeed, TurnSmooth, 90f, dt);
            Transform spot = busker.Spot;
            Vector3 eyes = spot.position + Vector3.up * eyeHeight + spot.rotation * (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * EyesForward + new Vector3(-TowardsNeck, 0f, OverGuitar) * leaning);
            view.transform.SetPositionAndRotation(eyes, spot.rotation * Quaternion.Euler(Mathf.Min(pitch, 80f), yaw, 0f));
        }
    }
}
