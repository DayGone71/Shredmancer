using System;
using System.Collections.Generic;
using System.Linq;
using Shredmancer.Bodies;
using Shredmancer.Characters;
using Shredmancer.Days;
using Shredmancer.Gear;
using Shredmancer.Playing;
using Shredmancer.Room;
using Shredmancer.Songs;
using Shredmancer.Story;
using Shredmancer.Tab;
using Shredmancer.Venue;
using Shredmancer.Windmill;
using Shredmancer.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Gig
{
    // Practice at Sledge's unit. It works like a show (see LivePerformance), with the same keys, but you look at your
    // bandmates instead of a crowd, and there's no pay. Everybody who's there takes a part of the song on their own
    // instrument. A part that nobody plays is silent, so without a drummer there are no drums,
    // only the metronome if it's on.
    // Who's in the band and what they play is in Story/Bandmate. SledgesUnit puts this in the scene.
    public class BandPractice : MonoBehaviour
    {
        enum Step { Away, Choosing, Playing }

        // A place in the unit for one instrument. The guitars are hidden until somebody plays: they're in their cases.
        [Serializable]
        public class Place
        {
            public string instrument;   // one of Instruments, or Bandmate.Vocals
            public Transform spot;
            public GuitarModel guitar;  // one of these three, for what they do here
            public Drummer kit;
            public Singer mic;
            public Transform stand;     // the one under the mic: as tall as they need it

            public bool IsReady => guitar != null || kit != null || mic != null;
        }

        // One of them, while you practise together.
        class Player
        {
            public Bandmate mate;
            public WindmillBody body;
            public MonoBehaviour idle;
            public Place place;
            public Guitarist hands;     // null for a drummer and a singer
            public Transform cameOutOf; // what the body belonged to
            public float groove;        // of a drummer and a singer, from 0 to 1
            public Vector3 cameFrom;
            public Quaternion turned;
            public int track = -1;      // of the song, or -1 when there's nothing for them in it
            public SongPartHands part;
        }

        const float StartsAs = 0.62f, StrumCounts = 0.1f; // how good you sound: at first, and how much one strum changes it
        const double RingOut = 1.0;     // seconds of standing there after the last note
        const float HalfTimeAbove = 130f; // faster than this, everybody nods once every two beats
        const float ChestHeight = 1.25f;
        const float MicHeight = 1.53f;  // of the stand as it is
        const float Nodding = 0.06f;    // how much lower a mouth is on average while they nod
        const float GetsGoing = 3f;     // how fast a drummer and a singer start and stop, per second

        public Transform you;
        public GuitarModel yourGuitar;
        public Place[] places;
        public MetronomeSpot metronome;
        public Material strap, pick;

        // Remembered from one time to the next.
        static PlayLevel level = PlayLevel.Easy;
        static TabView tabView = TabView.Both;
        static bool autopilot;

        public static bool IsPlaying { get; private set; }

        readonly AmpSettings amp = new AmpSettings();
        readonly List<Player> band = new List<Player>();
        RoomPlayer player;
        GigScreen screen;
        GuitarHands hands;
        Metronome countIn;
        SongClicks clicks;
        SongPlayer sound;
        SongVocals vocals;
        bool[] drumming; // per measure
        GuitarView view;

        Step step;
        Song song;
        SongTimeline times;
        PlayPiece piece;
        List<int> guitars;
        SongPartHands yourPart;
        int track;
        float going, lookFor;
        bool playedOnce;

        public string LastSong { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartFresh() => IsPlaying = false;

        public static bool SomebodyIsHere => Bandmate.All.Any(mate => mate.find().body != null);

        // Returns an empty text, or why you can't play that one.
        public string Open(string songName, RoomPlayer walker)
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
            times = new SongTimeline(song);
            guitars = song.TracksPlaying(Instruments.Guitar);
            drumming = new bool[times.measures.Length];
            foreach (int t in song.TracksPlaying(Instruments.Drums))
            foreach (SongNote note in times.tracks[t].notes) drumming[times.MeasureAt(note.seconds + 0.001)] = true;
            track = lead;
            LastSong = songName;
            player = walker;
            playedOnce = false;
            DayClock.LetThemIn();
            PlugIn();
            vocals.Load(songName, band.Find(one => one.place.mic != null)?.mate.name);
            Changed();
            return "";
        }

        // ---------- Everybody to their place, and back ----------

        void PlugIn()
        {
            if (hands == null) MakeThings();
            player.enabled = false;
            player.eyes.GetComponent<Camera>().enabled = false;
            player.hud.gameObject.SetActive(false);

            foreach (Bandmate mate in Bandmate.All)
            {
                (WindmillBody body, MonoBehaviour idle) = mate.find();
                Place place = places.FirstOrDefault(one => one.IsReady && one.instrument == mate.plays && band.All(other => other.place != one));
                if (body != null && place != null) band.Add(StepUp(mate, body, idle, place));
            }

            yourGuitar.gameObject.SetActive(true);
            view.Open(you, yourGuitar, strap, pick);
            hands.Enable();
            hands.SetLevel(level);
            screen.Open();
            LivePerformance.Eyes = view.transform;
            LookSomewhere();
            step = Step.Choosing;
        }

        Player StepUp(Bandmate mate, WindmillBody body, MonoBehaviour idle, Place place)
        {
            var one = new Player { mate = mate, body = body, idle = idle, place = place, cameFrom = body.transform.position, turned = body.transform.rotation, cameOutOf = body.transform.parent };
            if (idle != null) idle.enabled = false;
            if (place.guitar == null)
            {
                body.transform.SetParent(place.kit != null ? place.kit.transform : place.mic.transform, false);
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.identity;
                if (place.kit != null) SitDown(body, place.kit);
                else StepToTheMic(body, place);
                Move(one, 0f);
                RestartHair(body);
                return one;
            }
            // Towards you, and a bit towards everybody else.
            Vector3 middle = places.Aggregate(Vector3.zero, (sum, other) => sum + other.spot.position) / places.Length;
            Vector3 way = Vector3.Lerp(you.position, middle, 0.3f) - place.spot.position;
            way.y = 0f;
            body.transform.SetPositionAndRotation(place.spot.position, Quaternion.LookRotation(way));
            if (!body.TryGetComponent(out one.hands)) one.hands = GuitaristBuilder.Build(body, strap, pick);
            place.guitar.gameObject.SetActive(true);
            one.hands.Hold(place.guitar);
            RestartHair(body);
            return one;
        }

        static void SitDown(WindmillBody body, Drummer kit)
        {
            kit.body = body;
            foreach (Transform stick in kit.sticks) stick.gameObject.SetActive(true);
        }

        static void StepToTheMic(WindmillBody body, Place place)
        {
            place.mic.body = body;
            place.mic.head = body.neck.Find("Head");
            place.mic.mouth = body.GetComponentInChildren<Mouth>();
            place.stand.localScale = new Vector3(1f, (place.mic.LeanIn().y - Nodding) / MicHeight, 1f);
        }

        // For a drummer and a singer. The guitarists move by themselves.
        static void Move(Player one, float beat)
        {
            if (one.place.kit != null) one.place.kit.Pose(beat, one.groove);
            else if (one.place.mic != null) one.place.mic.Pose(beat, one.groove);
        }

        void StepBack(Player one)
        {
            if (one.hands != null)
            {
                one.hands.LetGo(one.place.spot, transform);
                one.place.guitar.gameObject.SetActive(false);
            }
            else
            {
                if (one.place.mic != null && one.place.mic.mouth != null) one.place.mic.mouth.Show(MouthShape.Rest);
                one.body.transform.SetParent(one.cameOutOf, true);
            }
            one.body.transform.SetPositionAndRotation(one.cameFrom, one.turned);
            if (one.idle != null) one.idle.enabled = true;
            RestartHair(one.body);
        }

        // It remembers where it hung.
        static void RestartHair(WindmillBody body)
        {
            foreach (HairLocks hair in body.GetComponentsInChildren<HairLocks>()) hair.Restart();
            foreach (HairTail hair in body.GetComponentsInChildren<HairTail>()) hair.Restart();
            foreach (HairStrands hair in body.GetComponentsInChildren<HairStrands>()) hair.Restart();
        }

        void MakeThings()
        {
            countIn = Sound<Metronome>("Count-in");
            clicks = Sound<SongClicks>("Metronome");
            hands = new GuitarHands(countIn, Sound<StrumPlayer>("Your guitar"));
            hands.Judged += StrumJudged;
            hands.HarmonicDone += text => screen.Explain(text);
            sound = Sound<SongPlayer>("The band");
            vocals = Sound<SongVocals>("The singer");
            screen = new GigScreen(transform, Play, NextLevel, NextGuitar, NextView, SwitchHands, SwitchClick) { Fretted = hands.Fretted };
            view = GuitarView.Create(transform, player.eyes.GetComponent<Camera>());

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
            view.Close(you, transform);
            yourGuitar.gameObject.SetActive(false);
            vocals.Load("", null);
            foreach (Player one in band) StepBack(one);
            band.Clear();
            player.hud.gameObject.SetActive(true);
            player.hud.ShowWallet();
            player.eyes.GetComponent<Camera>().enabled = true;
            player.enabled = true; // it takes the mouse again
        }

        void OnDestroy()
        {
            if (step != Step.Away) LivePerformance.Eyes = null;
            IsPlaying = false;
            hands?.Dispose();
        }

        // ---------- Who plays what ----------

        // You have yours. Everybody else gets the first part for their instrument that's still free.
        void HandOutParts()
        {
            foreach (Player one in band) one.track = -1;
            foreach (Player one in band)
            {
                List<int> parts = song.TracksPlaying(one.mate.plays);
                int free = parts.FindIndex(t => t != track && band.All(other => other.track != t));
                if (free >= 0) one.track = parts[free];
            }
        }

        bool IsPlayed(int t) => t == track || band.Any(one => one.track == t);

        // With a drummer nobody needs it.
        bool HasDrums => song.TracksPlaying(Instruments.Drums).Any(IsPlayed);
        bool IsTicking => MetronomeSpot.IsOn && !HasDrums;

        string WhoPlaysWhat()
        {
            var text = new List<string> { "You: " + song.tracks[track].name };
            foreach (Player one in band) text.Add($"{one.mate.name}: {(one.place.mic != null ? vocals.HasSound ? "Vocals" : "no words for this one yet" : one.track < 0 ? "no part in this one" : song.tracks[one.track].name)}");
            string[] nobody = new[] { Instruments.Guitar, Instruments.Bass, Instruments.Drums }.SelectMany(song.TracksPlaying).Where(t => !IsPlayed(t)).Select(t => song.tracks[t].name).ToArray();
            return string.Join("     ", text) + (nobody.Length == 0 ? "" : $"\n<color=#9A8F86>Nobody plays: {string.Join(", ", nobody)}</color>");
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
                Ask("You stopped halfway.\n<size=75%>\nSpace: from the top     Esc: unplug</size>");
                return;
            }

            double now = countIn.Now;
            if (now > times.length + RingOut)
            {
                Finish();
                return;
            }
            hands.Advance(now);
            MoveTheBand(now);
            screen.Follow(now);
            screen.ShowStats(hands.Judge);
        }

        void LateUpdate()
        {
            if (step == Step.Away) return;
            if ((lookFor -= Time.deltaTime) < 0f) LookSomewhere();
            view.Going = step == Step.Playing && !autopilot ? going : (float?)null; // losing the song? Then you look at your hands
        }

        void MoveTheBand(double now)
        {
            bool playing = now >= 0.0 && now < times.length;
            double at = Math.Max(0.0, Math.Min(now, times.length - 0.001));
            yourPart.MoveTo(at, playing);
            float nods = (float)(times.BeatAt(Math.Min(now, at)) % 64.0) / (times.SectionAt(at).tempo > HalfTimeAbove ? 2 : 1);
            foreach (Player one in band)
            {
                one.part?.MoveTo(at, playing);
                if (one.hands != null) one.hands.NodTo(nods);
                else
                {
                    bool busy = playing && (one.place.mic != null || one.track >= 0 && drumming[times.MeasureAt(at)]);
                    one.groove = Mathf.MoveTowards(one.groove, busy ? 1f : 0f, GetsGoing * Time.deltaTime);
                    if (one.place.mic != null) one.place.mic.Singing = playing ? vocals.MouthAt(times.BeatAt(at)) : MouthShape.Rest;
                    Move(one, now < 0.0 ? 0f : (float)times.BeatAt(at));
                }
            }
            screen.ShowWords(playing ? vocals.LineAt(times.BeatAt(at)) : "");
            if (view.Yours != null) view.Yours.NodTo(nods);
            if (IsTicking && playing) metronome.Move(times.BeatAt(at));
        }

        // At whoever is playing, and now and then at the place where nobody is.
        void LookSomewhere()
        {
            Place[] empty = places.Where(place => band.All(one => one.place != place)).ToArray();
            Vector3 at = band.Count > 0 && (empty.Length == 0 || UnityEngine.Random.value < 0.75f)
                ? band[UnityEngine.Random.Range(0, band.Count)].body.neck.position
                : empty[UnityEngine.Random.Range(0, empty.Length)].spot.position + Vector3.up * ChestHeight;
            view.LookAt(at, 70f, 12f);
            lookFor = UnityEngine.Random.Range(3.5f, 7f);
        }

        // ---------- The song ----------

        void Play()
        {
            Changed(); // clears the marks of the last time
            screen.Begin(false);
            going = StartsAs;
            playedOnce = true;

            sound.Load(song, amp);
            sound.Loop = SongLoop.Off;
            for (int t = 0; t < song.tracks.Count; t++) sound.SetMuted(t, !IsPlayed(t) || t == track && !autopilot);
            if (!autopilot) hands.Begin(piece, amp, PlayerBody.Grace);
            double start = countIn.Begin(times.sections[0].tempo, 1, 0, true);
            hands.StartsAt(start);
            sound.PlayAt(start);
            vocals.PlayAt(start);
            if (IsTicking) clicks.PlayAt(start, times);

            yourPart = new SongPartHands(song, times, track);
            if (view.Yours != null) view.Yours.Follow(yourPart.riff, yourPart);
            foreach (Player one in band)
            {
                one.part = one.track < 0 ? null : new SongPartHands(song, times, one.track);
                if (one.part != null && one.hands != null) one.hands.Follow(one.part.riff, one.part);
            }
            step = Step.Playing;
            IsPlaying = true;
        }

        void StrumJudged(Hit hit, int index, string reason)
        {
            going = Mathf.Lerp(going, (float)StrumJudge.Worth(hit), StrumCounts);
            screen.Mark(hit, index, reason);
        }

        void EndSong()
        {
            countIn.Silence();
            clicks.Stop();
            metronome.Rest();
            if (hands.Playing) hands.Stop();
            sound.Stop();
            vocals.Stop();
            yourPart.MoveTo(0.0, false);
            foreach (Player one in band)
            {
                one.part?.MoveTo(0.0, false);
                if (one.hands != null) continue;
                one.groove = 0f;
                if (one.place.mic != null) one.place.mic.Singing = MouthShape.Rest;
                Move(one, 0f);
            }
            IsPlaying = false;
            step = Step.Choosing;
        }

        void Finish()
        {
            StrumJudge judge = hands.Judge; // null on autopilot
            string text = judge == null
                ? "Your hands knew the way."
                : $"<size=150%>Rank {WindmillRank.Name(judge.LockedShare, judge.Steadiness, judge.AllLocked)}</size>\n{WindmillHud.Percent(judge.Steadiness)} steady, {WindmillHud.Percent(judge.LockedShare)} locked, best streak {judge.BestStreak}";
            EndSong();
            using (BodyLog.During("Band practice")) PlayerBody.Tire(BodyRules.ShowCosts * Mathf.Clamp01((float)times.length / 90f));
            PlayerSave.Current.Save();
            Ask(text + "\n<size=70%>\nSpace: play it again     Esc: unplug</size>");
        }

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
            playedOnce = false; // say again who plays what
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

        void SwitchClick()
        {
            MetronomeSpot.Switch();
            Changed();
        }

        void Changed()
        {
            HandOutParts();
            piece = PlayPiece.FromSong(song, times, track, level, 0);
            screen.Load(piece, tabView);
            screen.ShowChoices(level, song.tracks[track].name, guitars.Count > 1, tabView, autopilot);
            screen.ShowClick(IsTicking, !HasDrums);
            if (!playedOnce) Ask(WhoPlaysWhat() + "\n<size=75%>\nFour clicks, then everybody's in.\nHold the letters and strum as the notes cross the line.\nEsc: unplug</size>");
        }

        void Ask(string text) => screen.Ask(LastSong, text);
    }
}
