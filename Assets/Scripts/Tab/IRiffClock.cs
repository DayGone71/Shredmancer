namespace Shredmancer.Tab
{
    // Tells a character's hands where a riff is right now.
    public interface IRiffClock
    {
        bool IsPlaying { get; }
        int CurrentStep { get; }
        bool Loop { get; }
    }
}
