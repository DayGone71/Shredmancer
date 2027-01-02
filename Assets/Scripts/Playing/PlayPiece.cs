using System;
using System.Collections.Generic;
using Shredmancer.Songs;
using Shredmancer.Tab;

namespace Shredmancer.Playing
{
    // One measure of what you're playing.
    public class PieceMeasure
    {
        public Riff riff;      // null for silence
        public string name;    // of the riff, to find the chart you wrote for it
        public int bar;        // which measure of the riff
        public int firstStep, steps, beats;
        public double beat, seconds, secondsPerBeat; // where it starts, and how fast it goes
        public double Length => beats * secondsPerBeat;
        public bool amp = true;
        public string heading; // the name of the section that starts here, or null
        public int sheet;      // which measure of the tab it is: a riff that repeats is only written once
    }

    // What you're going to play, laid out in time: one riff a few times over, or one guitar of a whole song.
    // A song uses the same keys for a riff as the riff alone, so what you practiced is what you play.
    public class PlayPiece
    {
        const int LeastBeats = 32; // a riff repeats until it's at least this long

        public readonly PlayLevel level;
        public readonly List<PieceMeasure> measures = new List<PieceMeasure>();
        public readonly List<Strum> strums = new List<Strum>();
        public readonly double[] times;    // when every strum is, in seconds
        public readonly double length;
        public readonly int sheetMeasures; // how many measures the tab has
        public readonly int[] tuning;

        public static PlayPiece FromRiff(Riff riff, PlayLevel level, double speed, string name = null)
        {
            int riffBeats = riff.measures * riff.beatsPerMeasure;
            int rounds = (LeastBeats + riffBeats - 1) / riffBeats;
            var measures = new List<PieceMeasure>();
            double secondsPerBeat = 60.0 / (riff.tempo * speed);
            int firstStep = 0;
            for (int i = 0; i < rounds * riff.measures; i++)
            {
                int bar = i % riff.measures, steps = riff.StepsIn(bar);
                measures.Add(new PieceMeasure
                {
                    riff = riff, name = name, bar = bar, firstStep = firstStep, steps = steps, beats = riff.beatsPerMeasure,
                    beat = i * riff.beatsPerMeasure, seconds = i * riff.beatsPerMeasure * secondsPerBeat, secondsPerBeat = secondsPerBeat, amp = riff.ampOn, sheet = bar
                });
                firstStep += steps;
            }
            return new PlayPiece(measures, riff.measures, riff.tuning, level);
        }

        // timeline is the song's own, already at the speed you're playing it.
        public static PlayPiece FromSong(Song song, SongTimeline timeline, int track, PlayLevel level, int fromSection)
        {
            string instrument = song.tracks[track].instrument;
            var measures = new List<PieceMeasure>();
            int first = timeline.sections[fromSection].firstMeasure;
            int firstStep = 0;
            int[] tuning = null; // the riffs' own: that can be drop B
            for (int m = first; m < timeline.measures.Length; m++)
            {
                TimelineMeasure measure = timeline.measures[m];
                TimelineSection section = timeline.sections[measure.section];
                SongBar bar = song.BarAt(track, m);
                Riff riff = song.GetBlock(instrument, bar.block);
                if (riff != null && (tuning == null || riff.StringCount > tuning.Length)) tuning = riff.tuning;
                int steps = riff == null ? 1 : riff.StepsIn(bar.bar);
                measures.Add(new PieceMeasure
                {
                    riff = riff, name = bar.block, bar = bar.bar, firstStep = firstStep, steps = steps, beats = section.beatsPerMeasure,
                    beat = measure.beat - timeline.measures[first].beat, seconds = measure.seconds - timeline.measures[first].seconds, secondsPerBeat = measure.secondsPerBeat, amp = timeline.tracks[track].amp[m],
                    heading = m == section.firstMeasure ? SectionName(timeline, measure.section) : null, sheet = m - first
                });
                firstStep += steps;
            }
            return new PlayPiece(measures, measures.Count, tuning ?? Instruments.TuningFor(instrument), level);
        }

        // "Verse", or "Verse 2" when there are more of them.
        public static string SectionName(SongTimeline timeline, int index)
        {
            string kind = timeline.sections[index].kind;
            int number = 0, count = 0;
            for (int i = 0; i < timeline.sections.Length; i++)
            {
                if (timeline.sections[i].kind != kind) continue;
                count++;
                if (i <= index) number++;
            }
            return count > 1 ? $"{kind} {number}" : kind;
        }

        PlayPiece(List<PieceMeasure> measures, int sheetMeasures, int[] tuning, PlayLevel level)
        {
            this.measures = measures;
            this.sheetMeasures = sheetMeasures;
            this.tuning = tuning;
            this.level = level;
            PieceMeasure last = measures[measures.Count - 1];
            length = last.seconds + last.Length;

            var charts = new Dictionary<Riff, KeyChart>();
            var extras = new List<Moment>();
            foreach (PieceMeasure measure in measures)
            {
                if (measure.riff == null) continue;
                if (!charts.TryGetValue(measure.riff, out KeyChart chart)) charts[measure.riff] = chart = ChartBook.For(measure.name, measure.riff, level);
                int start = measure.riff.FirstStepOf(measure.bar);
                foreach (Strum strum in chart.strums)
                    if (strum.step >= start && strum.step < start + measure.steps) strums.Add((Strum)strum.At(measure.firstStep + strum.step - start));
                foreach (Moment moment in chart.leftOut)
                    if (moment.step >= start && moment.step < start + measure.steps) extras.Add(moment.At(measure.firstStep + moment.step - start));
            }

            times = new double[strums.Count];
            for (int i = 0; i < strums.Count; i++)
            {
                times[i] = TimeOf(strums[i].step);
                strums[i].handMoved = i > 0 && strums[i].hand != strums[i - 1].hand;
                int until = i + 1 < strums.Count ? strums[i + 1].step : int.MaxValue, from = strums[i].step;
                strums[i].extras = extras.FindAll(extra => extra.step > from && extra.step < until).ToArray();
            }
            NoteLooks.PlaceHand(strums, level);
        }

        public PieceMeasure MeasureOf(int step)
        {
            int low = 0, high = measures.Count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (measures[middle].firstStep <= step) low = middle;
                else high = middle - 1;
            }
            return measures[low];
        }

        public PieceMeasure MeasureAt(double seconds)
        {
            int low = 0, high = measures.Count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (measures[middle].seconds <= seconds) low = middle;
                else high = middle - 1;
            }
            return measures[low];
        }

        public double TimeOf(int step)
        {
            PieceMeasure measure = MeasureOf(step);
            return measure.seconds + BeatIn(measure, step - measure.firstStep) * measure.secondsPerBeat;
        }

        // How long something that starts there sounds, in seconds.
        public double LengthOf(Moment moment)
        {
            PieceMeasure measure = MeasureOf(moment.step);
            double inside = BeatIn(measure, moment.step - measure.firstStep), left = moment.beats - (measure.beats - inside);
            if (left <= 1e-9) return moment.beats * measure.secondsPerBeat;
            // The next measures can have another tempo.
            double length = (measure.beats - inside) * measure.secondsPerBeat;
            for (int m = measures.IndexOf(measure) + 1; left > 1e-9; m++)
            {
                if (m < measures.Count) measure = measures[m];
                double part = m < measures.Count ? Math.Min(left, measure.beats) : left;
                length += part * measure.secondsPerBeat;
                left -= part;
            }
            return length;
        }

        // How many beats into its measure a step is.
        public static double BeatIn(PieceMeasure measure, int inside)
        {
            if (inside <= 0) return 0.0;
            if (measure.riff == null || inside >= measure.steps) return measure.beats;
            return measure.riff.BeatOf(measure.riff.FirstStepOf(measure.bar) + inside) - measure.bar * measure.riff.beatsPerMeasure;
        }
    }
}
