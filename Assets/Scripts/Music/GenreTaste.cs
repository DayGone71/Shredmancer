using Shredmancer.Tab;

namespace Shredmancer.Music
{
    // What each genre expects from its drums, in things you can count. The critic compares parts to this.
    // These are starting numbers: this is the table to change when the critic's taste is off.
    public class GenreTaste
    {
        public float slowPulse, fastPulse; // snares per second: how fast the music feels, whatever its tempo says
        public float fewKicks, manyKicks;  // bass drum hits per second
        public float wash;                 // 0 = tight closed hats, 1 = everything ringing
        public float togetherness;         // how much it matters that the drums hit with the guitar, 0 to 1

        GenreTaste(float slowPulse, float fastPulse, float fewKicks, float manyKicks, float wash, float together)
        {
            this.slowPulse = slowPulse;
            this.fastPulse = fastPulse;
            this.fewKicks = fewKicks;
            this.manyKicks = manyKicks;
            this.wash = wash;
            togetherness = together;
        }

        // The speed this genre feels most at home at.
        public float HomePulse => (float)System.Math.Sqrt(slowPulse * fastPulse);

        static readonly GenreTaste Clean = new GenreTaste(0.5f, 1.3f, 0.7f, 2.5f, 0.5f, 0.7f);
        static readonly GenreTaste Any = new GenreTaste(0.6f, 5.0f, 1.5f, 9f, 0.5f, 0.7f); // no genre set, so stay open-minded

        public static GenreTaste For(string genre, bool ampOn)
        {
            if (!ampOn) return Clean; // nobody blasts over a clean guitar. Nobody with taste.
            switch (genre)
            {
                case Genres.Heavy: return new GenreTaste(1.0f, 2.7f, 1.5f, 5f, 0.4f, 0.6f);
                case Genres.Thrash: return new GenreTaste(1.3f, 5.5f, 3.5f, 10.7f, 0.4f, 0.9f);
                case Genres.Black: return new GenreTaste(2.0f, 7.0f, 4.0f, 12f, 0.9f, 0.4f);
                case Genres.Death: return new GenreTaste(0.8f, 6.0f, 2.5f, 11f, 0.5f, 1.0f);
                case Genres.Doom: return new GenreTaste(0.3f, 0.9f, 0.5f, 2.5f, 0.9f, 0.8f);
                case Genres.Drone: return new GenreTaste(0.1f, 0.5f, 0.2f, 1.2f, 1.0f, 0.6f);
                case Genres.Stoner: return new GenreTaste(0.6f, 1.6f, 1.0f, 3.5f, 0.8f, 0.7f);
                case Genres.Prog: return new GenreTaste(0.7f, 2.7f, 1.5f, 8f, 0.4f, 1.0f);
                case Genres.Post: return new GenreTaste(0.4f, 1.5f, 0.8f, 4f, 0.9f, 0.5f);
                case Genres.Power: return new GenreTaste(1.5f, 3.5f, 4.0f, 12f, 0.5f, 0.4f);
                case Genres.Symphonic: return new GenreTaste(1.0f, 3.5f, 3.0f, 12f, 0.6f, 0.4f);
                case Genres.Folk: return new GenreTaste(1.2f, 3.5f, 1.5f, 8f, 0.5f, 0.5f);
                case Genres.Glam: return new GenreTaste(0.9f, 2.2f, 1.0f, 3f, 0.6f, 0.4f);
                case Genres.Nu: return new GenreTaste(0.7f, 1.6f, 1.5f, 4.5f, 0.6f, 1.0f);
                default: return Any;
            }
        }
    }
}
