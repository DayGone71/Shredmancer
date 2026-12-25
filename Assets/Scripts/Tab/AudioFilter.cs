using System;

namespace Shredmancer.Tab
{
    // A small EQ filter (standard "biquad"), the building block for amp and speaker tone.
    public class AudioFilter
    {
        readonly float b0, b1, b2, a1, a2;
        float z1, z2;

        AudioFilter(double b0, double b1, double b2, double a0, double a1, double a2)
        {
            this.b0 = (float)(b0 / a0);
            this.b1 = (float)(b1 / a0);
            this.b2 = (float)(b2 / a0);
            this.a1 = (float)(a1 / a0);
            this.a2 = (float)(a2 / a0);
        }

        // Keeps what's below hz.
        public static AudioFilter LowPass(double rate, double hz, double q = 0.707)
        {
            double w = 2 * Math.PI * hz / rate, cos = Math.Cos(w), alpha = Math.Sin(w) / (2 * q);
            return new AudioFilter((1 - cos) / 2, 1 - cos, (1 - cos) / 2, 1 + alpha, -2 * cos, 1 - alpha);
        }

        // Keeps what's above hz.
        public static AudioFilter HighPass(double rate, double hz, double q = 0.707)
        {
            double w = 2 * Math.PI * hz / rate, cos = Math.Cos(w), alpha = Math.Sin(w) / (2 * q);
            return new AudioFilter((1 + cos) / 2, -(1 + cos), (1 + cos) / 2, 1 + alpha, -2 * cos, 1 - alpha);
        }

        // Boosts or cuts around hz.
        public static AudioFilter Peak(double rate, double hz, double q, double decibels)
        {
            double w = 2 * Math.PI * hz / rate, cos = Math.Cos(w), alpha = Math.Sin(w) / (2 * q);
            double a = Math.Pow(10, decibels / 40);
            return new AudioFilter(1 + alpha * a, -2 * cos, 1 - alpha * a, 1 + alpha / a, -2 * cos, 1 - alpha / a);
        }

        public float Process(float x)
        {
            float y = b0 * x + z1;
            z1 = b1 * x - a1 * y + z2;
            z2 = b2 * x - a2 * y;
            if (Math.Abs(z1) < 1e-15f) z1 = 0f; // vanishingly small numbers are slow to compute
            if (Math.Abs(z2) < 1e-15f) z2 = 0f;
            return y;
        }
    }
}
