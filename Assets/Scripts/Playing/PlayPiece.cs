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
        public double seconds, secondsPerStep;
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
            double secondsPerStep = 60.0 / (riff.tempo * speed) / riff.stepsPerBeat;
            for (int i = 0; i < rounds * riff.measures; i++)
                measures.Add(new PieceMeasure
                {
                    riff = riff, name = name, bar = i % riff.measures, firstStep = i * riff.StepsPerMeasure, steps = riff.StepsPerMeasure, beats = riff.beatsPerMeasure,
                    seconds = i * riff.StepsPerMeasure * secondsPerStep, secondsPerStep = secondsPerStep, amp = riff.ampOn, sheet = i % riff.measures
                });
            return new PlayPiece(measures, riff.measures, riff.tuning, level);
        }

        // timeline is the song's own, already at the speed you're playing it.
        public static PlayPiece FromSong(Song song, SongTimeline timeline, int track, PlayLevel level, int fromSection)
        {
            string instrument = song.tracks[track].instrument;
            var measures = new List<PieceMeasure>();
            int first = timeline.sections[fromSection].firstMeasure;
            int[] tuning = null; // the riffs' own: that can be drop B
            for (int m = first; m < timeline.measures.Length; m++)
            {
                TimelineMeasure measure = timeline.measures[m];
                TimelineSection section = timeline.sections[measure.section];
                SongBar bar = song.BarAt(track, m);
                Riff riff = song.GetBlock(instrument, bar.block);
                if (riff != null && (tuning == null || riff.StringCount > tuning.Length)) tuning = riff.tuning;
                measures.Add(new PieceMeasure
                {
                    riff = riff, name = bar.block, bar = bar.bar, firstStep = measure.firstStep - timeline.measures[first].firstStep, steps = measure.steps, beats = section.beatsPerMeasure,
                    seconds = measure.seconds - timeline.measures[first].seconds, secondsPerStep = measure.secondsPerStep, amp = timeline.tracks[track].amp[m],
                    heading = m == section.firstMeasure ? SectionName(timeline, measure.section) : null, sheet = m - first
                });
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
            length = last.seconds + last.steps * last.secondsPerStep;

            var charts = new Dictionary<Riff, KeyChart>();
            var extras = new List<Moment>();
            foreach (PieceMeasure measure in measures)
            {
                if (measure.riff == null) continue;
                if (!charts.TryGetValue(measure.riff, out KeyChart chart)) charts[measure.riff] = chart = ChartBook.For(measure.name, measure.riff, level);
                int start = measure.bar * measure.riff.StepsPerMeasure;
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
            return measure.seconds + (step - measure.firstStep) * measure.secondsPerStep;
        }

        // How long something that starts there sounds, in seconds.
        public double LengthOf(Moment moment) => TimeOf(moment.step + moment.lengthSteps) - TimeOf(moment.step);
    }
}
