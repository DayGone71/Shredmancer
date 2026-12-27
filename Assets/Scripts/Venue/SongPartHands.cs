using System;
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
            riff = new Riff(tuning, 1) { instrument = instrument, beatsPerMeasure = song.steps / SongTimeline.StepsPerBeat };
            riff.cells = new TabCell[riff.StringCount * riff.StepCount];
            for (int m = 0; m < song.measures.Length; m++)
            {
                SongBar bar = source.BarAt(track, m);
                Riff block = source.GetBlock(instrument, bar.block);
                if (block == null) continue;
                TimelineMeasure measure = song.measures[m];
                for (int s = 0; s < block.StringCount; s++)
                    for (int step = 0; step < measure.steps; step++)
                        riff.cells[s * riff.StepCount + measure.firstStep + step] = block.Get(s, bar.bar * block.StepsPerMeasure + step);
            }
            MoveTo(0.0, false);
        }

        // Every frame, with the time in the song as you hear it.
        public void MoveTo(double seconds, bool playing)
        {
            IsPlaying = playing;
            int m = song.MeasureAt(seconds);
            TimelineMeasure measure = song.measures[m];
            int inside = (int)((seconds - measure.seconds) / measure.secondsPerStep);
            CurrentStep = measure.firstStep + Math.Max(0, Math.Min(measure.steps - 1, inside));
            riff.tempo = song.sections[measure.section].tempo;
            riff.ampOn = amp[m];
        }
    }
}
