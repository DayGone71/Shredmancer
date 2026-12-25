namespace Shredmancer.Tab
{
    // Reads a riff and tells an instrument what to play. Time is counted in audio samples
    // rather than frames, so the rhythm stays tight whatever the frame rate does.
    // Play, Stop and the properties are called from the game; NextSample from the audio thread.
    public class TabSequencer
    {
        readonly Riff riff;
        readonly ITabInstrument instrument;
        readonly int sampleRate;

        volatile bool playing;
        volatile bool loop = true;
        volatile int startRequest = -1;
        int startDelay; // in samples; written just before startRequest
        volatile int currentStep;

        // Audio thread only
        bool wasPlaying;
        int nextStep;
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

        public float NextSample()
        {
            if (playing) Advance();
            else if (wasPlaying) instrument.MuteAll();
            wasPlaying = playing;
            return instrument.NextSample();
        }

        void Advance()
        {
            int request = startRequest;
            if (request >= 0)
            {
                startRequest = -1;
                nextStep = request;
                samplesUntilNextStep = startDelay;
                if (startDelay > 0) instrument.MuteAll();
            }

            if (samplesUntilNextStep <= 0)
            {
                if (nextStep >= riff.StepCount)
                {
                    if (!loop)
                    {
                        playing = false;
                        instrument.MuteAll();
                        return;
                    }
                    nextStep = 0;
                }

                PlayStep(nextStep);
                currentStep = nextStep;
                nextStep++;
                samplesUntilNextStep += sampleRate * 60.0 / riff.tempo / riff.stepsPerBeat;
            }
            samplesUntilNextStep--;
        }

        void PlayStep(int step)
        {
            for (int s = 0; s < riff.StringCount; s++)
            {
                TabCell cell = riff.Get(s, step);
                if (cell.type == CellType.Fret) instrument.Pluck(s, riff.GetPitch(s, cell.fret));
                else if (cell.type == CellType.Rest || !riff.IsLinkValid(s, step)) instrument.Mute(s);
                // A valid link does nothing, so the note keeps ringing.
            }
        }
    }
}
