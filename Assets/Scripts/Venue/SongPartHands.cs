using System;
using System.Collections.Generic;
using Shredmancer.Songs;
using Shredmancer.Tab;

namespace Shredmancer.Venue
{
    // One guitar or bass of a whole song, written out as a single long riff, so a Guitarist can follow it.
    // Its tempo and amp change along with the song.
    public class SongPartHands : IRiffClock
    {
        public readonly Riff riff;

        readonly SongTimeline song;
        readonly bool[] amp; // per measure
        readonly int[] firstSteps; // the same

        public bool IsPlaying { get; private set; }
        public int CurrentStep { get; private set; }
        public bool Loop => false;

        public SongPartHands(Song source, SongTimeline song, int track)
        {
            this.song = song;
            string instrument = source.tracks[track].instrument;
            amp = song.tracks[track].amp;

            int[] tuning = Instruments.TuningFor(instrument);
            foreach ((string player, string name) in source.BlocksInUse())
            {
                Riff block = source.GetBlock(player, name);
                if (player == instrument && block.StringCount > tuning.Length) tuning = block.tuning;
            }

            // One very long measure, because the meters in the song can differ.
            var starts = new List<long>();
            var from = new List<(Riff block, int step)>();
            firstSteps = new int[song.measures.Length];
            long at = 0;
            for (int m = 0; m < song.measures.Length; m++)
            {
                SongBar bar = source.BarAt(track, m);
                Riff block = source.GetBlock(instrument, bar.block);
                firstSteps[m] = starts.Count;
                long end = song.sections[song.measures[m].section].beatsPerMeasure * Ticks.PerBeat;
                if (block != null)
                    for (int step = block.FirstStepOf(bar.bar); step < block.FirstStepOf(bar.bar + 1); step++)
                    {
                        starts.Add(at + block.StartOf(step) - bar.bar * block.TicksPerMeasure);
                        from.Add((block, step));
                    }
                else
                    for (long tick = 0; tick < end; tick += Ticks.Sixteenth)
                    {
                        starts.Add(at + tick);
                        from.Add((null, 0));
                    }
                at += end;
            }
            riff = new Riff(tuning, 1, Riff.DefaultMaxFret, (int)(at / Ticks.PerBeat), starts) { instrument = instrument };
            for (int i = 0; i < from.Count; i++)
                for (int s = 0; from[i].block != null && s < from[i].block.StringCount; s++) riff.cells[riff.Index(s, i)] = from[i].block.Get(s, from[i].step);
            MoveTo(0.0, false);
        }

        // Every frame, with the time in the song as you hear it.
        public void MoveTo(double seconds, bool playing)
        {
            IsPlaying = playing;
            int m = song.MeasureAt(seconds);
            TimelineMeasure measure = song.measures[m];
            long inside = Ticks.FromBeats((seconds - measure.seconds) / measure.secondsPerBeat);
            int last = (m + 1 < firstSteps.Length ? firstSteps[m + 1] : riff.StepCount) - 1;
            CurrentStep = Math.Max(firstSteps[m], Math.Min(last, riff.StepAt(riff.StartOf(firstSteps[m]) + Math.Max(0, inside))));
            riff.tempo = song.sections[measure.section].tempo;
            riff.ampOn = amp[m];
        }
    }
}
