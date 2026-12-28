using UnityEngine;

namespace Shredmancer.Gear
{
    // One of the guitars you can choose. The number of frets is also the highest fret the tab editor accepts.
    public class GuitarPreset
    {
        public string name;
        public int frets;
        public Vector2[] body;      // the outline, seen from the front with the neck along -X, in metres
        public bool roundBody;      // true = smooth curves through the points, false = straight edges
        public Vector2[] headstock; // measured from the nut
        public bool bareHeadstock;  // plain wood instead of painted like the body
        public bool threeAndThree;  // true = tuners on both sides, false = six in a line
        public int pickups;
        public Vector2 strapHorn;   // where the front end of the strap is attached
        public Vector2 strapTail;   // and the back end
        public Color accent;        // pickups, knobs and tuners

        // A bass is longer than a guitar, with fewer and thicker strings.
        public int strings = 6;
        public float scaleLength = 0.66f, bridgeX = 0.07f;
        public float spacingAtNut = 0.0098f, spacingAtBridge = 0.0118f;
        public float stringThickness = 1f;
        public float bodyBack = -0.0225f; // how deep the body goes
        public bool acoustic;             // a sound hole instead of pickups and knobs
        public float neckEnd = -0.06f; // how far the neck reaches into the body
    }

    public static class GuitarPresets
    {
        // To add a guitar, add an entry and a picture called "<name> Body.png" in Assets/Gear.
        // The names are placeholders.
        public static readonly GuitarPreset[] All =
        {
            // The cheap one the player starts with.
            new GuitarPreset
            {
                name = "Starter Guitar", frets = 21, roundBody = true, bareHeadstock = true, pickups = 3,
                accent = new Color(0.86f, 0.83f, 0.72f),
                body = Points(-0.11f, 0.042f, -0.15f, 0.07f, -0.215f, 0.122f, -0.205f, 0.155f, -0.13f, 0.152f, -0.04f, 0.125f,
                              0.05f, 0.135f, 0.14f, 0.172f, 0.21f, 0.14f, 0.235f, 0.03f, 0.22f, -0.09f, 0.15f, -0.165f,
                              0.06f, -0.147f, -0.02f, -0.12f, -0.09f, -0.145f, -0.155f, -0.152f, -0.165f, -0.12f, -0.12f, -0.07f, -0.105f, -0.042f),
                headstock = Points(0f, 0.034f, -0.04f, 0.05f, -0.17f, 0.062f, -0.195f, 0.03f, -0.18f, -0.02f, -0.15f, -0.03f, -0.05f, -0.034f, 0f, -0.034f),
                strapHorn = new Vector2(-0.205f, 0.14f), strapTail = new Vector2(0.23f, 0.03f),
            },
            new GuitarPreset
            {
                name = "Flying Wedge", frets = 22, threeAndThree = true, pickups = 2,
                accent = new Color(0.75f, 0.75f, 0.78f),
                body = Points(-0.15f, 0.045f, -0.10f, 0.065f, 0.27f, 0.215f, 0.315f, 0.165f, 0.145f, 0.02f,
                              0.145f, -0.02f, 0.315f, -0.165f, 0.27f, -0.215f, -0.10f, -0.065f, -0.15f, -0.045f),
                headstock = Points(0f, 0.034f, -0.05f, 0.056f, -0.19f, 0f, -0.05f, -0.056f, 0f, -0.034f),
                strapHorn = new Vector2(-0.06f, 0.075f), strapTail = new Vector2(0.27f, 0.19f),
            },
            new GuitarPreset
            {
                name = "Bloodhorn", frets = 24, pickups = 2,
                accent = new Color(0.08f, 0.08f, 0.09f),
                body = Points(-0.10f, 0.042f, -0.14f, 0.065f, -0.27f, 0.175f, -0.13f, 0.138f, -0.02f, 0.105f, 0.08f, 0.135f, 0.255f, 0.21f,
                              0.205f, 0.05f, 0.265f, -0.16f, 0.08f, -0.135f, -0.02f, -0.11f, -0.11f, -0.14f, -0.235f, -0.17f, -0.13f, -0.07f, -0.09f, -0.042f),
                headstock = Points(0f, 0.034f, -0.045f, 0.045f, -0.225f, 0.085f, -0.17f, 0.01f, -0.05f, -0.036f, 0f, -0.034f),
                strapHorn = new Vector2(-0.24f, 0.16f), strapTail = new Vector2(0.21f, 0.05f),
            },
        };

        // Ether's bass: a crescent moon with a headstock like the spade on her ponytail.
        // It isn't in the list above, because the tab editor only writes for guitar.
        public static readonly GuitarPreset Bass = new GuitarPreset
        {
            name = "Crescent Bass", frets = 24, threeAndThree = true, pickups = 2,
            strings = 4, scaleLength = 0.80f, bridgeX = 0.13f, spacingAtNut = 0.0115f, spacingAtBridge = 0.0175f, stringThickness = 1.9f, neckEnd = 0.02f,
            accent = new Color(0.72f, 0.75f, 0.84f),
            body = Crescent(),
            headstock = Points(0f, 0.032f, -0.035f, 0.030f, -0.030f, 0.074f, -0.075f, 0.084f, -0.135f, 0.056f, -0.235f, 0f,
                               -0.135f, -0.056f, -0.075f, -0.084f, -0.030f, -0.074f, -0.035f, -0.030f, 0f, -0.032f),
            strapHorn = new Vector2(-0.235f, 0.120f), strapTail = new Vector2(0.255f, 0.02f),
        };

        // The busker's. You can't choose it either, only borrow it.
        public static readonly GuitarPreset Acoustic = new GuitarPreset
        {
            name = "Park Acoustic", frets = 20, roundBody = true, bareHeadstock = true, threeAndThree = true, acoustic = true,
            scaleLength = 0.65f, bridgeX = 0.075f, bodyBack = -0.055f, neckEnd = -0.2f,
            accent = new Color(0.16f, 0.11f, 0.08f),
            body = Points(-0.215f, 0.05f, -0.205f, 0.115f, -0.165f, 0.142f, -0.11f, 0.14f, -0.045f, 0.122f, 0.02f, 0.134f, 0.10f, 0.176f, 0.19f, 0.188f,
                          0.255f, 0.15f, 0.283f, 0.06f, 0.283f, -0.06f, 0.255f, -0.15f, 0.19f, -0.188f, 0.10f, -0.176f, 0.02f, -0.134f, -0.045f, -0.122f,
                          -0.11f, -0.14f, -0.165f, -0.142f, -0.205f, -0.115f, -0.215f, -0.05f),
            headstock = Points(0f, 0.032f, -0.03f, 0.04f, -0.185f, 0.036f, -0.185f, -0.036f, -0.03f, -0.04f, 0f, -0.032f),
            strapHorn = new Vector2(-0.205f, 0.09f), strapTail = new Vector2(0.28f, 0.02f),
        };

        // A round moon with a round bite out of the neck side. The points are pulled out into horns, the upper one longest.
        static Vector2[] Crescent()
        {
            const int steps = 26;
            const float moon = 0.215f, bite = 0.12f, moonX = 0.05f, biteX = -0.165f;
            float apart = moonX - biteX;
            float tipX = moonX - (moon * moon - bite * bite + apart * apart) / (2f * apart);
            float tipY = Mathf.Sqrt(moon * moon - (moonX - tipX) * (moonX - tipX));
            float outer = Mathf.Atan2(tipY, tipX - moonX), inner = Mathf.Atan2(tipY, tipX - biteX);

            var points = new Vector2[steps * 2];
            for (int i = 0; i < steps; i++)
            {
                float t = (float)i / steps;
                float around = Mathf.Lerp(outer, -outer, t), back = Mathf.Lerp(-inner, inner, t);
                points[i] = new Vector2(moonX + Mathf.Cos(around) * moon, Mathf.Sin(around) * moon);
                points[steps + i] = new Vector2(biteX + Mathf.Cos(back) * bite, Mathf.Sin(back) * bite);
            }
            for (int i = 0; i < points.Length; i++)
                if (points[i].x < -0.04f) points[i].x = -0.04f + (points[i].x + 0.04f) * (points[i].y > 0f ? 2.4f : 1.7f);
            return points;
        }

        static Vector2[] Points(params float[] numbers)
        {
            var points = new Vector2[numbers.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector2(numbers[i * 2], numbers[i * 2 + 1]);
            return points;
        }
    }
}
