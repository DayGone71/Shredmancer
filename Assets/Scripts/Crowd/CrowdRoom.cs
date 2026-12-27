using System;
using System.Collections.Generic;
using Shredmancer.Music;
using Shredmancer.Pit;
using Shredmancer.Songs;

namespace Shredmancer.Crowd
{
    // What the room asks of the venue. CrowdCritic does it for real, the tests only write it down.
    public interface IVenue
    {
        void Show(CrowdMind mind);              // head, look, closeness and so on changed
        bool Say(CrowdMind mind, string line);  // false if nobody could hear it
        void Send(CrowdMind mind, CrowdMove move);
        void StartPit(CrowdMove move);
        void Leave(CrowdMind mind);
        void Arrive(int count);                 // whoever comes in is added with Add
    }

    // Everybody at the show together, during one song. It listens along beat by beat:
    // every beat a few people make up their mind, so the room never changes all at once.
    public class CrowdRoom
    {
        const float NobodySays = 0.6f;    // how good the band is if nobody tells: decent, not great
        const int OneMoreDrink = 3;       // measures at the bar, on top of somebody's patience, before they go home
        const int BetweenSurfers = 64;    // beats
        const float PeoplePerMeasure = 0.05f; // at best, for every person already there
        const float HalfTimeAbove = 130f; // the same as BandShow: above this heads go at half speed

        readonly SongReading reading;
        readonly SongTimeline song;
        readonly IVenue venue;
        readonly int roomFor;
        readonly Random random;
        readonly List<CrowdMind> minds = new List<CrowdMind>();

        float form = NobodySays, lately = NobodySays; // how it's been going, and the last second or two
        float comingIn;
        int nextBeat, nextMoment, talkFrom, surfFrom;
        CrowdMind lastUp;
        CrowdMove pit = CrowdMove.Watch;
        readonly double[] sectionSum;
        readonly int[] sectionCount;

        public IReadOnlyList<CrowdMind> People => minds;
        public SongReading Reading => reading;
        public float Room { get; private set; }     // how into it everybody is, 0 to 1
        public float Together { get; private set; } // the share of the people on the beat
        public int Came { get; private set; }
        public int Left { get; private set; }
        public string Best { get; private set; } = "";
        public string Worst { get; private set; } = "";
        public CrowdMove Pit => pit;
        public float Rowdy { get; set; }            // the rounds somebody bought them, 0 to 1

        public CrowdRoom(SongTimeline song, IVenue venue, int roomFor, int seed)
        {
            this.song = song;
            this.venue = venue;
            this.roomFor = roomFor;
            reading = new SongReading(song);
            random = new Random(seed);
            sectionSum = new double[song.sections.Length];
            sectionCount = new int[song.sections.Length];
            talkFrom = 6;
            surfFrom = (int)(song.beats * 0.4); // it takes a while before anybody trusts the room
        }

        public CrowdMind Add(int number, bool moshes, CrowdPlace place, bool justCame, bool barGuy = false)
        {
            var mind = new CrowdMind(number, moshes, reading.genre, barGuy) { place = place };
            if (justCame) // they came in because of what they heard from the street
            {
                Came++;
                mind.into = 0.45f;
                mind.closeness = 0.25f;
            }
            minds.Add(mind);
            return mind;
        }

        // Somebody disappeared without the room asking for it.
        public void Forget(CrowdMind mind) => minds.Remove(mind);

        public void Played(float quality)
        {
            quality = Clamp(quality);
            lately += (quality - lately) * 0.3f;
            form += (quality - form) * 0.06f;
        }

        // Call this often. seconds: how far the song is, as it sounds right now.
        public void Follow(double seconds)
        {
            if (seconds < 0 || song.measures.Length == 0) return;
            double beat = seconds >= song.length ? song.beats : song.BeatAt(seconds);
            // Moments get their reaction a beat late: people have to hear it first, and hear how it was played.
            while (nextMoment < reading.moments.Count && song.BeatAt(reading.moments[nextMoment].seconds) + 1 <= beat + 0.001)
                Happen(reading.moments[nextMoment++]);
            while (nextBeat < beat && nextBeat < song.beats) Beat(nextBeat++);
        }

        public void End()
        {
            while (nextMoment < reading.moments.Count && reading.moments[nextMoment].kind != MomentKind.LastHit) nextMoment++;
            if (nextBeat >= song.beats - 1 && nextMoment < reading.moments.Count) Happen(reading.moments[nextMoment++]);
            SetPit(CrowdMove.Watch);
            double best = -1, worst = 2;
            for (int s = 0; s < sectionSum.Length; s++)
            {
                if (sectionCount[s] == 0) continue;
                double average = sectionSum[s] / sectionCount[s];
                if (average > best) { best = average; Best = NameOf(s); }
                if (average < worst) { worst = average; Worst = NameOf(s); }
            }
        }

        // "Bridge 2" if there are more of them.
        string NameOf(int section)
        {
            string kind = song.sections[section].kind;
            int before = 1, all = 0;
            for (int s = 0; s < song.sections.Length; s++)
            {
                if (song.sections[s].kind != kind) continue;
                all++;
                if (s < section) before++;
            }
            return all > 1 ? kind + " " + before : kind;
        }

        // ---------- Every beat ----------

        void Beat(int beat)
        {
            int m = 0;
            while (m + 1 < song.measures.Length && song.measures[m + 1].beat <= beat + 0.001) m++;
            TimelineMeasure measure = song.measures[m];
            int inMeasure = beat - (int)Math.Round(measure.beat), beats = song.sections[measure.section].beatsPerMeasure;
            MeasureReading music = reading.measures[m];
            float nods = music.tempo / 60f * (music.tempo > HalfTimeAbove ? 0.5f : 1f);

            float played = 0.5f * form + 0.5f * lately;
            float[] around = FeelingByRow();
            for (int i = minds.Count - 1; i >= 0; i--)
            {
                CrowdMind mind = minds[i];
                if (mind.number % beats != inMeasure) continue;
                mind.Feel(music, played, mind.place == CrowdPlace.Bar ? Room : around[Row(mind)], Rowdy);
                mind.Show(music, played, nods);
                venue.Show(mind);
                GoSomewhere(mind);
            }
            TakeStock(measure.section);
            if (inMeasure != 0) return;
            if (m > 0 && m == song.sections[measure.section].firstMeasure) NewPart(music);
            DecidePit(music, nods);
            ComeIn();
        }

        // Feelings spread between people who stand together, and who stands together is mostly a matter of how far up they are.
        const int Rows = 5;
        static int Row(CrowdMind mind) => Math.Min(Rows - 1, (int)(mind.closeness * Rows));

        float[] FeelingByRow()
        {
            var sum = new float[Rows];
            var count = new int[Rows];
            foreach (CrowdMind mind in minds)
            {
                if (mind.place != CrowdPlace.Floor) continue;
                sum[Row(mind)] += mind.into;
                count[Row(mind)]++;
            }
            for (int r = 0; r < Rows; r++) sum[r] = count[r] > 0 ? sum[r] / count[r] : Room;
            return sum;
        }

        void TakeStock(int section)
        {
            float into = 0f;
            int onBeat = 0;
            foreach (CrowdMind mind in minds)
            {
                into += mind.into;
                if (mind.head != HeadMove.Still && mind.beat > 0.6f) onBeat++;
            }
            Room = minds.Count == 0 ? 0f : into / minds.Count;
            Together = minds.Count == 0 ? 0f : onBeat / (float)minds.Count;
            sectionSum[section] += Room;
            sectionCount[section]++;
        }

        // Nobody turns on the band. They drift off, and then they go.
        void GoSomewhere(CrowdMind mind)
        {
            if (mind.moshes) return; // the pit's regulars only stop moshing
            if (mind.place == CrowdPlace.Floor && mind.boredFor >= mind.patience)
            {
                mind.place = CrowdPlace.Bar;
                mind.boredFor = 0;
                Talk(mind, CrowdLines.Drifting, 0.3f);
                venue.Send(mind, CrowdMove.HangAtBar);
            }
            else if (mind.place == CrowdPlace.Bar && mind.boredFor >= mind.patience + OneMoreDrink && !mind.barfly)
            {
                mind.place = CrowdPlace.Gone;
                minds.Remove(mind);
                Left++;
                venue.Leave(mind);
            }
            else if (mind.place == CrowdPlace.Bar && !mind.barfly && mind.into > 0.42f)
            {
                mind.place = CrowdPlace.Floor;
                venue.Send(mind, CrowdMove.Watch);
            }
        }

        void ComeIn()
        {
            float good = Clamp((form - 0.55f) / 0.35f);
            float full = roomFor <= 0 ? 1f : minds.Count / (float)roomFor;
            comingIn += PeoplePerMeasure * Math.Max(8, minds.Count) * good * Clamp((Room - 0.35f) / 0.3f) * Clamp(1f - full);
            int now = Math.Min((int)comingIn, 4); // nobody arrives as a busload
            if (now == 0) return;
            comingIn -= now;
            venue.Arrive(now);
        }

        // ---------- The pit ----------

        void DecidePit(MeasureReading music, float nods)
        {
            float into = 0f;
            int count = 0;
            foreach (CrowdMind mind in minds)
            {
                if (!mind.moshes) continue;
                into += mind.into;
                count++;
            }
            if (count > 0) into /= count;
            // Easier to keep going than to start.
            bool on = count > 0 && music.energy > 0.55f && into > (pit == CrowdMove.Watch ? 0.54f : 0.44f) - 0.08f * Rowdy;
            CrowdMove move = CrowdMove.Watch;
            // A circle has to run, so the song has to be fast and the drums have to drive it.
            if (on) move = music.tempo >= 140 && music.backbeats >= 1.6f ? CrowdMove.CirclePit
                         : music.genre == Shredmancer.Tab.Genres.Nu ? CrowdMove.Jump
                         : CrowdMove.Mosh;
            SetPit(move);
        }

        // A new part of the song starts, and the room is hot: somebody lets it be known, somebody goes up.
        void NewPart(MeasureReading music)
        {
            if (Room < 0.55f || lately < 0.6f || music.energy < 0.7f) return;
            if (random.NextDouble() < 0.5)
                for (int tries = 0; tries < 6; tries++)
                {
                    CrowdMind anybody = minds[random.Next(minds.Count)];
                    if (!anybody.barGuy && anybody.into > 0.6f && Talk(anybody, CrowdLines.Big, 1f)) break;
                }
            SomebodyGoesUp();
        }

        void SetPit(CrowdMove move)
        {
            if (move == pit) return;
            pit = move;
            venue.StartPit(move);
        }

        // ---------- Moments ----------

        void Happen(SongMoment moment)
        {
            var hit = new List<(float reaction, CrowdMind mind)>();
            foreach (CrowdMind mind in minds)
            {
                float reaction = mind.React(moment, lately);
                if (reaction > 0.12f) venue.Show(mind); // the face comes right away, the rest follows
                reaction *= 0.6f + 0.8f * (float)random.NextDouble(); // not always the same loudmouth
                if (mind.barGuy && moment.kind == MomentKind.Twist) reaction *= 1.5f; // this one is his
                if (reaction > 0.12f) hit.Add((reaction, mind));
            }
            if (random.NextDouble() < 0.4) return; // most of the time it stays a look on their face
            // Whoever it hit hardest, or the next one if nobody can hear them from here.
            hit.Sort((a, b) => b.reaction.CompareTo(a.reaction));
            for (int i = 0; i < hit.Count && i < 5; i++)
                if (Talk(hit[i].mind, moment.kind == MomentKind.Twist ? CrowdLines.Clever : CrowdLines.Big, 1f)) break;
        }

        // One brave soul on top of everybody, when the room is packed and hot enough to carry them.
        void SomebodyGoesUp()
        {
            if (nextBeat < surfFrom || Room < 0.55f || pit == CrowdMove.Watch) return;
            int close = 0;
            CrowdMind bravest = null;
            foreach (CrowdMind mind in minds)
            {
                if (mind.place != CrowdPlace.Floor) continue;
                if (mind.closeness > 0.5f) close++;
                if (!mind.moshes && mind != lastUp && mind.into > 0.6f && mind.closeness > 0.5f && (bravest == null || mind.nerve > bravest.nerve)) bravest = mind;
            }
            if (bravest == null || close < 8) return;
            surfFrom = nextBeat + BetweenSurfers;
            lastUp = bravest;
            venue.Send(bravest, CrowdMove.Crowdsurf);
        }

        bool Talk(CrowdMind mind, string[] lines, float chance)
        {
            if (nextBeat < talkFrom || random.NextDouble() > chance) return false;
            if (!venue.Say(mind, lines[random.Next(lines.Length)])) return false;
            talkFrom = nextBeat + 4 + random.Next(6); // one voice at a time, with air in between
            return true;
        }

        static float Clamp(float x) => Math.Max(0f, Math.Min(1f, x));
    }
}
