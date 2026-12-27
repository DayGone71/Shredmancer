using UnityEngine;

namespace Shredmancer.Outdoors
{
    // The plan of the Park, in metres. Two round paths of the same size, and each one's middle lies on the way to the
    // other: a Vesica Piscis. The stone stands in the middle of it all, the trees are to the north (+Z), the pond to the
    // south (-Z), and you come in from the west (-X), where the two paths cross.
    // The scene is built from this, and everybody who walks there uses it to know where the ground is.
    public static class ParkMap
    {
        public const float Radius = 40f, Apart = 20f;        // of a path, and how far its middle is from the stone
        public const float PathHalf = 1.4f;                  // half as wide as the path
        public const float Verge = 14f;                      // from the path to the fence
        public const float DeckHalf = 2.1f, DeckTop = 1.1f, BridgeHalf = 16.5f, DeckFlat = 7.5f; // the bridge, along its path
        public const float BayRadius = 3.6f, BayZ = -Apart - Radius - 1.9f;                      // the round part where the busker is
        public const float Plaza = 8.4f;                     // the paving around the stone
        public const float WaterLevel = -0.3f;

        public static readonly Vector3 Trees = new Vector3(0f, 0f, Apart), Pond = new Vector3(0f, 0f, -Apart);
        public static readonly Vector3 Water = new Vector3(0f, 0f, -47f);
        public static readonly Vector3 Meadow = new Vector3(9f, 0f, 37f); // open grass between the trees
        public const float MeadowRadius = 10f;

        // Where the two paths cross. The first one is where you come in.
        public static readonly float Tip = Mathf.Sqrt(Radius * Radius - Apart * Apart);
        public static readonly float Gate = Mathf.Sqrt((Radius + Verge) * (Radius + Verge) - Apart * Apart);

        // On one of the round paths. Degrees go from east (+X) over north (+Z) for the trees, over south for the pond, so
        // on both of them 90 is as far from the stone as you can get. out: metres to the outside of the path.
        public static Vector3 OnPath(bool trees, float degrees, float outwards = 0f)
        {
            float angle = degrees * Mathf.Deg2Rad, side = trees ? 1f : -1f, r = Radius + outwards;
            var place = new Vector3(Mathf.Cos(angle) * r, 0f, side * (Apart + Mathf.Sin(angle) * r));
            place.y = Height(place.x, place.z);
            return place;
        }

        static float From(Vector3 middle, float x, float z)
        {
            x -= middle.x;
            z -= middle.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        public static float FromTrees(float x, float z) => From(Trees, x, z);
        public static float FromPond(float x, float z) => From(Pond, x, z);

        // To the middle of the nearest path.
        public static float FromPaths(float x, float z)
        {
            float loops = Mathf.Min(Mathf.Abs(FromTrees(x, z) - Radius), Mathf.Abs(FromPond(x, z) - Radius));
            return x < -Tip ? Mathf.Min(loops, Mathf.Abs(z)) : loops;
        }

        // Below 0 is inside the fence.
        public static float FromFence(float x, float z) => Mathf.Min(FromTrees(x, z), FromPond(x, z)) - Radius - Verge;

        // The edge of the water in this direction from its middle.
        public static float Shore(float angle)
        {
            float x = Mathf.Cos(angle) / 17f, z = Mathf.Sin(angle) / 21f;
            return 1f / Mathf.Sqrt(x * x + z * z) * (1f + 0.035f * Mathf.Sin(angle * 3f + 0.7f) + 0.022f * Mathf.Sin(angle * 5f + 2f));
        }

        // Below 0 is water. About right in metres.
        public static float FromShore(float x, float z) => From(Water, x, z) - Shore(Mathf.Atan2(z - Water.z, x - Water.x));

        // Flat on and near the paths, and a bit up and down between the trees and past the fence.
        public static float Ground(float x, float z)
        {
            float shore = FromShore(x, z);
            if (shore < 0f) return -1.2f * Smooth(-shore / 2.5f);

            float inTrees = Mathf.Min(Radius - 3f - FromTrees(x, z), FromPond(x, z) - Radius - 3f);
            inTrees = Mathf.Min(inTrees, From(Meadow, x, z) - MeadowRadius);
            float rolling = 0.55f + 0.4f * Mathf.Sin(x * 0.31f + 1f) * Mathf.Sin(z * 0.27f) + 0.3f * Mathf.Sin(x * 0.13f - z * 0.17f + 2f);
            float outside = FromFence(x, z) - 1.5f;
            float open = Mathf.Abs(z) < 10f && x < -Tip ? 0f : 1f; // the street comes in there
            return 0.8f * rolling * Smooth(inTrees / 7f) + 1.6f * rolling * Smooth(outside / 10f) * open;
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // Metres along the bridge's path from its middle.
        public static float AlongBridge(float x, float z) => Mathf.Atan2(x, -(z + Apart)) * Radius;

        public static float Deck(float along) => 0.03f + DeckTop * Smooth((BridgeHalf - Mathf.Abs(along)) / (BridgeHalf - DeckFlat));

        public static bool InBay(float x, float z) => z <= BayZ + 0.3f && x * x + (z - BayZ) * (z - BayZ) < BayRadius * BayRadius;

        public static bool OnBridge(float x, float z) =>
            z < -Apart && (InBay(x, z) || Mathf.Abs(FromPond(x, z) - Radius) < DeckHalf + 0.1f && Mathf.Abs(AlongBridge(x, z)) < BridgeHalf);

        // Where somebody's feet are.
        public static float Height(float x, float z) => OnBridge(x, z) ? Deck(InBay(x, z) ? 0f : AlongBridge(x, z)) : Ground(x, z);

        public static Vector3 Feet(Vector3 place) => new Vector3(place.x, Height(place.x, place.z), place.z);
    }
}
