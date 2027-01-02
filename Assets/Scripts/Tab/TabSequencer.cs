using System;

namespace Shredmancer.Tab
{
    // Reads a riff and tells an instrument what to play. Time is counted in audio samples
    // rather than frames, so the rhythm stays tight whatever the frame rate does.
    // Play, Stop and the properties are called from the game; NextSample from the audio thread.
    public class TabSequencer
    {
        volatile Riff riff;
        readonly ITabInstrument instrument;
        readonly int sampleRate;

        volatile bool playing;
        volatile bool loop = true;
        volatile int startRequest = -1;
        int startDelay; // in samples; written just before startRequest
        volatile int currentStep;

        // Audio thread only
        bool wasPlaying;
        long nextTick; // kept as a time, because after an edit the steps can be different ones
        double samplesUntilNextStep;

        public TabSequencer(Riff riff, ITabInstrument instrument, int sampleRate)
        {
            this.riff = riff;
            this.instrument = instrument;
            this.sampleRate = sampleRate;
        }

        public bool IsPlaying => playing;
        public int CurrentStep => currentStep;
        public bool Loop { get => loop; set => loop = value; }

        public void Play(int fromStep, int delaySamples = 0)
        {
            currentStep = fromStep;
            startDelay = delaySamples;
            startRequest = fromStep;
            playing = true;
        }

        public void Stop() => playing = false;

        // Swaps in an edited version, also while it's playing. It goes on from the same moment.
        public void Change(Riff edited) => riff = edited;

        public float NextSample()
        {
            if (playing) Advance();
            else if (wasPlaying) instrument.MuteAll();
            wasPlaying = playing;
            return instrument.NextSample();
        }

        void Advance()
        {
            Riff riff = this.riff;
            int request = startRequest;
            if (request >= 0)
            {
                startRequest = -1;
                nextTick = riff.StartOf(Math.Min(request, riff.StepCount - 1));
                samplesUntilNextStep = startDelay;
                if (startDelay > 0) instrument.MuteAll();
            }

            if (samplesUntilNextStep <= 0)
            {
                if (nextTick >= riff.TickCount)
                {
                    if (!loop)
                    {
                        playing = false;
                        instrument.MuteAll();
                        return;
                    }
                    nextTick = 0;
                }

                int step = riff.StepAt(nextTick);
                if (riff.StartOf(step) < nextTick) step++; // the one it was waiting for is gone
                if (step < riff.StepCount && riff.StartOf(step) == nextTick)
                {
                    PlayStep(riff, step);
                    currentStep = step;
                    step++;
                }
                long until = step < riff.StepCount ? riff.StartOf(step) : riff.TickCount;
                samplesUntilNextStep += sampleRate * 60.0 / riff.tempo * Ticks.ToBeats(until - nextTick);
                nextTick = until;
            }
            samplesUntilNextStep--;
        }

        void PlayStep(Riff riff, int step)
        {
            for (int s = 0; s < riff.StringCount; s++)
            {
                TabCell cell = riff.Get(s, step);
                if (cell.type == CellType.Fret) instrument.Pluck(s, riff.GetPitch(s, cell.fret), cell.palmMuted);
                else if (cell.type == CellType.Rest || !riff.IsLinkValid(s, step)) instrument.Mute(s);
                // A valid link does nothing, so the note keeps ringing.
            }
        }
    }
}
