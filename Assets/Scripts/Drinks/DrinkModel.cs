using System.Collections.Generic;
using Shredmancer.Characters;
using UnityEngine;

namespace Shredmancer.Drinks
{
    // What a drink comes in.
    public enum Vessel { Glass, Bottle, StoutGlass, ShotGlass, Cup, LittleCup }

    // A drink and the hand around it, made while the game runs. The foot of the drink is at 0, 0, 0, upright.
    // The hand holds it from the right (+x), and you look at it along +z.
    public class DrinkModel
    {
        public readonly Transform root;
        public readonly float height;      // up to where you drink from
        readonly Transform liquid, top;    // what's in it, and its surface or foam. null: you can't see it.
        readonly float bottom, full;
        readonly List<Object> made = new List<Object>();

        static readonly Color Pane = new Color(0.62f, 0.68f, 0.68f), China = new Color(0.86f, 0.83f, 0.76f), Band = new Color(0.07f, 0.065f, 0.08f);

        public DrinkModel(Vessel vessel, Color skin, Transform parent, int layer)
        {
            root = Group("Drink", parent);
            float radius, grip; // where the hand goes around it
            int fingers = 4;
            switch (vessel)
            {
                case Vessel.Bottle:
                    height = 0.225f; radius = 0.030f; grip = 0.046f;
                    Put("Bottle", Turned(P(0f, 0f), P(0.029f, 0f), P(0.031f, 0.006f), P(0.031f, 0.125f), P(0.027f, 0.145f), P(0.0145f, 0.172f), P(0.0125f, 0.212f), P(0.015f, 0.214f), P(0.015f, 0.225f), P(0.009f, 0.225f), P(0.008f, 0.19f), P(0f, 0.19f)), new Color(0.10f, 0.22f, 0.10f), 0.8f);
                    Put("Label", Turned(P(0.0316f, 0.068f), P(0.0316f, 0.120f)), Color.white, 0.15f, Resources.Load<Texture2D>("Drinks/BottleLabel")).localRotation = Quaternion.Euler(0f, -38f, 0f); // the goat faces you
                    Put("Neck label", Turned(P(0.0205f, 0.163f), P(0.0146f, 0.176f)), new Color(0.62f, 0.10f, 0.09f), 0.3f);
                    break;
                case Vessel.ShotGlass:
                    height = 0.062f; radius = 0.023f; grip = 0.026f; fingers = 2;
                    Put("Glass", Turned(P(0f, 0f), P(0.018f, 0f), P(0.024f, 0.062f), P(0.0215f, 0.062f), P(0.0165f, 0.014f), P(0f, 0.014f)), Pane, 0.9f);
                    bottom = 0.006f; full = 0.048f;
                    liquid = Put("Liquor", Turned(P(0f, 0f), P(0.0190f, 0f), P(0.0236f, 1f), P(0f, 1f)), new Color(0.62f, 0.30f, 0.06f), 0.85f);
                    break;
                case Vessel.Cup:
                case Vessel.LittleCup:
                    float size = vessel == Vessel.Cup ? 1.15f : 0.78f;
                    height = 0.075f * size; radius = 0.041f * size; grip = 0.036f * size; fingers = vessel == Vessel.Cup ? 3 : 2;
                    Put("Cup", Turned(CupLine(size)), China, 0.55f);
                    Put("Stripe", Turned(P(0.0420f * size, 0.057f * size), P(0.0424f * size, 0.063f * size)), new Color(0.25f, 0.45f, 0.42f), 0.5f);
                    Vector3 ear = Around(1f, 205f, 0f); // on the left, where no finger is
                    Put("Handle", Bent(0.0185f * size, 0.0046f * size, -105f, 105f, 0f), China, 0.55f).Place(ear * (0.0405f * size) + Vector3.up * (0.042f * size), Vector3.one, Quaternion.LookRotation(Vector3.up, Vector3.Cross(Vector3.up, ear)));
                    bottom = 0.016f * size; full = 0.066f * size;
                    top = Put("Coffee", Turned(P(0.0375f * size, 0f), P(0f, 0f)), new Color(0.09f, 0.045f, 0.025f), 0.85f);
                    break;
                default:
                    bool stout = vessel == Vessel.StoutGlass;
                    height = 0.148f; radius = 0.036f; grip = 0.058f;
                    Put("Glass", Turned(P(0f, 0f), P(0.028f, 0f), P(0.040f, 0.148f), P(0.0375f, 0.148f), P(0.0265f, 0.012f), P(0f, 0.012f)), Pane, 0.9f);
                    bottom = 0.008f; full = 0.118f;
                    liquid = Put("Beer", Turned(P(0f, 0f), P(0.0293f, 0f), P(0.0382f, 1f), P(0f, 1f)), stout ? new Color(0.10f, 0.05f, 0.03f) : new Color(0.78f, 0.46f, 0.09f), 0.85f);
                    top = Put("Foam", Turned(P(0.0378f, 0f), P(0.0384f, 0.016f), P(0.030f, 0.020f), P(0f, 0.019f)), stout ? new Color(0.78f, 0.62f, 0.42f) : new Color(0.94f, 0.90f, 0.80f), 0.1f);
                    break;
            }
            Fill(1f);
            Hand(radius, grip, fingers, skin);
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
        }

        // How much is left in it, 0 to 1.
        public void Fill(float left)
        {
            float level = Mathf.Lerp(bottom, full, left);
            if (liquid != null)
            {
                // Lower down the glass is narrower. The liquid keeps outside of it by a hair.
                liquid.localPosition = new Vector3(0f, bottom, 0f);
                liquid.localScale = new Vector3(1f, Mathf.Max(0.001f, level - bottom), 1f);
                liquid.gameObject.SetActive(left > 0.01f);
            }
            if (top != null)
            {
                float narrow = Mathf.Lerp(0.78f, 1f, left);
                top.localPosition = new Vector3(0f, level, 0f);
                top.localScale = new Vector3(narrow, 1f, narrow);
                top.gameObject.SetActive(left > 0.01f);
            }
        }

        public void Destroy()
        {
            foreach (Object thing in made) Object.Destroy(thing);
            Object.Destroy(root.gameObject);
        }

        // ---------- The hand: fingers around the far side with their tips on the left, the thumb on your side ----------

        void Hand(float radius, float grip, int fingers, Color skin)
        {
            const float thick = 0.0093f, apart = 0.0205f;
            Color nail = Color.Lerp(skin, new Color(1f, 0.86f, 0.80f), 0.45f);
            float ring = radius + thick * 0.75f;
            for (int i = 0; i < fingers; i++)
            {
                float y = grip + (fingers * 0.5f - 0.5f - i) * apart;
                float reach = (i == 0 || i == 3 ? 0.092f : 0.102f) / ring * Mathf.Rad2Deg; // the same length, however thin the glass is
                float end = Mathf.Min(8f + reach, 214f);
                Put("Finger", Bent(ring, thick, -14f, end, 0f), skin, 0.25f).localPosition = new Vector3(0f, y, 0f);
                Put("Nail", Ball(), nail, 0.5f).Place(Around(ring + thick * 0.76f, end - 2f, y), new Vector3(0.0020f, 0.0052f, 0.0066f), Quaternion.Euler(0f, 2f - end, 0f));
            }
            float middle = grip + 0.004f, side = ring + 0.012f;
            Put("Palm", Ball(), skin, 0.25f).Place(new Vector3(side + 0.006f, middle, -0.012f), new Vector3(0.022f, 0.013f + fingers * 0.0095f, 0.034f), Quaternion.Euler(0f, 24f, 0f));
            float thumbEnd = -30f - Mathf.Min(0.066f / ring * Mathf.Rad2Deg, 105f);
            Put("Thumb", Bent(ring + 0.001f, 0.0112f, -30f, thumbEnd, 0.016f), skin, 0.25f).localPosition = new Vector3(0f, middle + 0.004f, 0f);
            Put("Thumb nail", Ball(), nail, 0.5f).Place(Around(ring + 0.0096f, thumbEnd + 2f, middle + 0.0195f), new Vector3(0.0022f, 0.0064f, 0.0080f), Quaternion.Euler(0f, -2f - thumbEnd, 0f));

            // The arm comes from below on the right.
            var wrist = new Vector3(side + 0.016f, middle - 0.012f, -0.026f);
            Vector3 way = new Vector3(0.50f, -0.62f, -0.60f).normalized;
            Quaternion along = Quaternion.FromToRotation(Vector3.up, way);
            // The heel of the hand, from the knuckles into the wrist.
            Put("Heel", Ball(), skin, 0.25f).Place(wrist + new Vector3(-0.004f, 0.004f, 0.004f), new Vector3(0.0235f, 0.032f, 0.026f), along);
            Put("Arm", Turned(P(0f, -0.018f), P(0.012f, -0.015f), P(0.019f, -0.006f), P(0.0222f, 0.010f), P(0.0228f, 0.03f), P(0.027f, 0.10f), P(0.040f, 0.34f), P(0f, 0.36f)), skin, 0.25f).Place(wrist, Vector3.one, along);
            Put("Wristband", Turned(P(0.0235f, 0.040f), P(0.0285f, 0.042f), P(0.0305f, 0.082f), P(0.0250f, 0.084f)), Band, 0.2f).Place(wrist, Vector3.one, along);
        }

        // From the foot up the outside, over a round rim, and down the inside.
        static Vector2[] CupLine(float size)
        {
            Vector2[] line =
            {
                P(0f, 0f), P(0.0200f, 0f), P(0.0220f, 0.003f), P(0.0290f, 0.009f), P(0.0345f, 0.018f), P(0.0380f, 0.030f), P(0.0403f, 0.045f), P(0.0415f, 0.060f), P(0.0420f, 0.0735f),
                P(0.0413f, 0.0750f), P(0.0398f, 0.0750f), P(0.0388f, 0.073f), P(0.0375f, 0.055f), P(0.0350f, 0.035f), P(0.0290f, 0.018f), P(0.0180f, 0.0125f), P(0f, 0.012f),
            };
            for (int i = 0; i < line.Length; i++) line[i] *= size;
            return line;
        }

        static Vector3 Around(float ring, float degrees, float y)
            => new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad) * ring, y, Mathf.Sin(degrees * Mathf.Deg2Rad) * ring);

        // ---------- Meshes ----------

        static Vector2 P(float radius, float height) => new Vector2(radius, height);

        // Turns a line of points (from the outside bottom, up, over the rim and down inside) around the middle.
        public static Mesh Turned(params Vector2[] line)
        {
            const int sides = 28;
            List<Vector3> places = new List<Vector3>(), normals = new List<Vector3>();
            var pictures = new List<Vector2>();
            var corners = new List<int>();
            for (int i = 0; i + 1 < line.Length; i++)
            {
                // Round where the line bends a little, a sharp edge where it turns a corner.
                Vector2 along = Along(i), before = i > 0 ? Along(i - 1) : along, after = i + 2 < line.Length ? Along(i + 1) : along;
                Vector2 atStart = Vector2.Dot(along, before) > 0.7f ? (along + before).normalized : along, atEnd = Vector2.Dot(along, after) > 0.7f ? (along + after).normalized : along;
                int first = places.Count;
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * 2f * Mathf.PI / sides;
                    var out_ = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    for (int end = 0; end < 2; end++)
                    {
                        places.Add(out_ * line[i + end].x + Vector3.up * line[i + end].y);
                        Vector2 way = end == 0 ? atStart : atEnd;
                        normals.Add(out_ * way.y + Vector3.down * way.x);
                        pictures.Add(new Vector2((float)s / sides, end));
                    }
                }
                for (int s = 0; s < sides; s++) Square(corners, first + s * 2, first + s * 2 + 1, first + s * 2 + 2, first + s * 2 + 3);
            }
            return Make(places, normals, pictures, corners);

            Vector2 Along(int i) => (line[i + 1] - line[i]).normalized;
        }

        public static Mesh Ball()
        {
            var line = new Vector2[9];
            for (int i = 0; i < line.Length; i++)
            {
                float angle = (i / 8f - 0.5f) * Mathf.PI;
                line[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            Mesh ball = Turned(line);
            ball.normals = ball.vertices; // round, not in bands
            return ball;
        }

        // A finger: a tube with round ends that lies around the glass, from one angle to the other. rises: how much its end is higher.
        static Mesh Bent(float ring, float thick, float from, float to, float rises)
        {
            const int steps = 16, sides = 10, round = 4;
            List<Vector3> places = new List<Vector3>(), normals = new List<Vector3>();
            var pictures = new List<Vector2>();
            var corners = new List<int>();
            float way = Mathf.Sign(to - from);
            int rings = 0;
            for (int i = 0; i <= round; i++) Ring(0f, -Mathf.Cos(i * Mathf.PI * 0.5f / round), Mathf.Sin(i * Mathf.PI * 0.5f / round));
            for (int i = 1; i < steps; i++) Ring((float)i / steps, 0f, 1f);
            for (int i = 0; i <= round; i++) Ring(1f, Mathf.Sin(i * Mathf.PI * 0.5f / round), Mathf.Cos(i * Mathf.PI * 0.5f / round));
            for (int r = 0; r + 1 < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s, b = a + sides + 1;
                    if (way < 0f) Square(corners, a, b, a + 1, b + 1);
                    else Square(corners, a, a + 1, b, b + 1);
                }
            return Make(places, normals, pictures, corners);

            // past: how far beyond the end, for the round tip. wide: how thick it still is there.
            void Ring(float share, float past, float wide)
            {
                float angle = Mathf.Lerp(from, to, share) * Mathf.Deg2Rad;
                var out_ = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 ahead = new Vector3(-out_.z, 0f, out_.x) * way;
                float thin = thick * Mathf.Lerp(1.08f, 0.9f, share); // it gets thinner towards the tip
                Vector3 middle = out_ * ring + Vector3.up * (rises * share) + ahead * (past * thin);
                for (int s = 0; s <= sides; s++)
                {
                    float turn = s * 2f * Mathf.PI / sides;
                    Vector3 side = out_ * Mathf.Cos(turn) + Vector3.up * Mathf.Sin(turn);
                    places.Add(middle + side * (thin * wide));
                    normals.Add((side * wide + ahead * past).normalized);
                    pictures.Add(new Vector2(share, (float)s / sides));
                }
                rings++;
            }
        }

        // Clockwise is the front in Unity.
        static void Square(List<int> corners, int a, int b, int c, int d)
        {
            corners.Add(a); corners.Add(b); corners.Add(c);
            corners.Add(b); corners.Add(d); corners.Add(c);
        }

        static Mesh Make(List<Vector3> places, List<Vector3> normals, List<Vector2> pictures, List<int> corners)
        {
            var mesh = new Mesh { vertices = places.ToArray(), normals = normals.ToArray(), uv = pictures.ToArray(), triangles = corners.ToArray() };
            mesh.RecalculateBounds();
            return mesh;
        }

        static Transform Group(string name, Transform parent)
        {
            Transform thing = new GameObject(name).transform;
            thing.SetParent(parent, false);
            return thing;
        }

        Transform Put(string name, Mesh mesh, Color colour, float smooth, Texture2D picture = null)
        {
            Transform thing = Group(name, root);
            thing.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            Material material = PersonParts.Loaded != null ? new Material(PersonParts.Loaded.cloth) : new Material(Shader.Find("Standard"));
            material.color = colour;
            material.mainTexture = picture;
            material.SetFloat("_Glossiness", smooth);
            var renderer = thing.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            made.Add(mesh);
            made.Add(material);
            return thing;
        }
    }

    static class Placing
    {
        public static void Place(this Transform thing, Vector3 at, Vector3 size, Quaternion turn)
        {
            thing.localPosition = at;
            thing.localRotation = turn;
            thing.localScale = size;
        }
    }
}
