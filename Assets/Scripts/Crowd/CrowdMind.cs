using System;
using System.Collections.Generic;
using Shredmancer.Music;
using Shredmancer.Pit;
using Shredmancer.Tab;

namespace Shredmancer.Crowd
{
    public enum CrowdPlace { Floor, Bar, Gone }

    // One person at a show: who they are, how they feel about what they hear, and what that makes them do.
    // The same number always gives the same person.
    public class CrowdMind
    {
        public readonly int number;
        public readonly bool moshes;

        // ---------- Who they are, 0 to 1 ----------
        public readonly float energy;   // how much they move at all
        public readonly float timing;   // how well they keep the beat
        public readonly float nerve;    // up front, on top of people, into the pit
        public readonly float crowding; // how much they like being packed in
        public readonly float ear;      // hears the clever parts, and the mistakes
        public readonly int patience;   // measures of boredom before they drift off to the bar
        public readonly bool sways;     // one of the few who dance a little
        public readonly bool barfly;    // watches from the bar, however good it gets
        public readonly bool barGuy;    // Bar Guy: always there, best ear in the room, hard to impress
        readonly string favorite, second, sworn; // genres

        // ---------- How they are now ----------
        public CrowdPlace place;
        public float into = 0.25f;      // how much they feel the music
        public int boredFor;            // measures in a row
        float moved;                    // what's left of the last moment that got them

        // ---------- What it looks like ----------
        public HeadMove head;
        public CrowdLook look;
        public float beat, reach, sway, closeness, elbowRoom; // see PitMosher.Mood

        // Half the room came for this kind of music.
        public CrowdMind(int number, bool moshes, string genreTonight, bool barGuy = false)
        {
            this.number = number;
            this.moshes = moshes;
            var random = new Random(number * 7919 + 17);
            float Roll() => (float)random.NextDouble();
            float Middling() => (Roll() + Roll()) / 2f;
            energy = moshes ? 0.55f + 0.45f * Roll() : Middling();
            timing = 0.25f + 0.65f * Middling();
            nerve = moshes ? 0.6f + 0.4f * Roll() : Middling();
            crowding = moshes ? 0.6f + 0.4f * Roll() : 0.15f + 0.85f * Roll();
            ear = Roll() * Roll() + (Roll() < 0.12f ? 0.5f : 0f);
            if (ear > 1f) ear = 1f;
            sways = Roll() < 0.13f;
            string Genre() => Genres.All[random.Next(Genres.All.Length)];
            bool cameForThis = Roll() < 0.5f;
            favorite = cameForThis && genreTonight != Genres.None ? genreTonight : Genre();
            second = Genre();
            sworn = Genre();
            patience = 3 + random.Next(9);
            barfly = !moshes && Roll() < 0.08f;
            this.barGuy = barGuy;
            if (barGuy)
            {
                ear = 1f;
                timing = 0.95f;
                energy = 0.3f;
                sways = false;
                barfly = true;
            }
            closeness = 0.2f + 0.5f * nerve;
            elbowRoom = 0.6f;
            beat = timing;
        }

        public float Taste(string genre)
        {
            if (barGuy) return 0.8f; // he's here for good music, whatever it's called
            if (genre == Genres.None) return 0.6f;
            if (genre == favorite) return 1f;
            if (genre == second) return 0.8f;
            return genre == sworn ? 0.25f : 0.55f;
        }

        // Once a measure. rowdy: how much everybody has been bought to drink, 0 to 1. played: how well the band is doing, 0 to 1. around: how into it the people next to them are.
        public void Feel(MeasureReading music, float played, float around, float rowdy = 0f)
        {
            float taste = Taste(music.genre);
            // Everybody hears sloppy playing. A good ear hears more of it, and also what's great about it.
            float playing = 0.5f + (played - 0.5f) * (0.9f + 0.6f * ear);
            playing += rowdy * 0.25f * (1f - 0.7f * ear) * Clamp(1.2f - playing); // after a few it all sounds better
            float want = (0.15f + 0.85f * music.energy) * (0.3f + 0.7f * taste);
            want *= 0.1f + 1.1f * Clamp(playing);
            // The same thing over and over wears off, unless you're locked in.
            want -= 0.03f * Math.Min(music.timesHeard, 4) * (1f - into);
            want += 0.3f * (around - into); // it's catching, both ways
            want += 0.08f * rowdy;
            want += moved;
            moved *= 0.7f;
            into = Clamp(into + (Clamp(want) - into) * (want > into ? 0.17f : 0.2f));
            boredFor = into < 0.24f ? boredFor + 1 : 0;
        }

        // Something happened in the song. How much of it reaches this one, below 0 if it was botched.
        public float React(SongMoment moment, float played)
        {
            float notices = moment.kind == MomentKind.Twist ? Clamp(1.3f * ear) : 0.4f + 0.6f * energy;
            float landed = played < 0.45f ? -0.6f * (1f - played) : Clamp((played - 0.3f) / 0.5f);
            float hit = 0.45f * moment.strength * notices * landed;
            moved = Math.Max(-0.3f, Math.Min(0.4f, moved + hit));
            if (hit > 0.12f && moment.kind == MomentKind.Twist) look = CrowdLook.EyesClosed;
            else if (hit > 0.16f) look = CrowdLook.Stoked;
            return hit;
        }

        // Turns the feeling into a body. together: how well the band holds the beat, 0 to 1.
        public void Show(MeasureReading music, float together, float nodsPerSecond)
        {
            float loud = into * (0.65f + 0.5f * energy) + 0.15f * (music.energy - 0.5f);
            bool canWhirl = nodsPerSecond > 0.6f && nodsPerSecond < 2.6f && nerve > 0.5f && energy > 0.5f;
            head = loud < 0.17f ? HeadMove.Still : loud < 0.45f ? HeadMove.Bob : loud < 0.8f || !canWhirl ? HeadMove.Bang : HeadMove.Windmill;
            if (place == CrowdPlace.Bar && head > HeadMove.Bob) head = HeadMove.Bob;

            beat = Clamp(timing * (0.55f + 0.45f * into) + 0.45f * together * into);
            reach = Clamp(0.15f + 0.85f * loud);
            sway = sways && into > 0.5f ? Clamp(0.3f + 0.7f * (into - 0.5f) * 2f) * (music.tempo < 130 ? 1f : 0.5f) : 0f;

            // Moving up is the biggest tell. Slow and heavy packs people in, fast music needs room for arms.
            closeness = Clamp(into * 1.05f * (0.55f + 0.3f * nerve + 0.25f * crowding));
            float fast = Clamp((nodsPerSecond * (music.backbeats > 2f ? 1.4f : 1f) - 1.2f) / 1.6f);
            elbowRoom = Clamp(0.65f - 0.5f * into * (1f - fast) + 0.35f * into * fast + 0.25f * (0.5f - crowding));

            if (into < 0.2f) look = CrowdLook.Bored;
            else if (barGuy) look = CrowdLook.Focused; // his eyes only close for a moment that earns it
            else if (into > 0.75f && energy > 0.45f) look = CrowdLook.Stoked;
            else if (sway > 0.5f || (ear > 0.6f && into > 0.6f)) look = CrowdLook.EyesClosed;
            else if (into > 0.42f) look = ear + timing > 0.95f ? CrowdLook.Focused : CrowdLook.Smile;
            else look = CrowdLook.Plain;
        }

        static float Clamp(float x) => Math.Max(0f, Math.Min(1f, x));
    }
}
