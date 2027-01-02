using Shredmancer.Room;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.StorageYard;
using static Shredmancer.EditorTools.StreetSetup;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // Where you'd rent a unit, if somebody were there. Unit 1 of The Ark, with a counter in it.
    // Metres from the middle of the front, +Z goes in. Nobody works here yet: "Office: Clerk" is where they'd stand and
    // "Office: Counter" is where you would. Renting isn't built. Everything to read is CLAUDE'S placeholder.
    public static class ArkOffice
    {
        const float Inside = 3f, CounterZ = 1.55f, DoorX = 0.85f, DoorWide = 1.15f;

        public static void Build(Transform office, Transform spots, float wide, float deep)
        {
            Material paint = Surface("Office Wall", "Enamel", new Color(0.50f, 0.60f, 0.58f), 0.15f);
            Hollow(office, wide, Inside, deep, paint, paint, paint);
            float half = wide / 2f, doorWest = DoorX - DoorWide / 2f, doorEast = DoorX + DoorWide / 2f;

            // A window and a doorway. The door itself is long gone.
            float pane = doorWest + half;
            Front(office, doorWest - pane / 2f, pane, 0f, 1f);
            Front(office, -half + 0.12f, 0.24f, 1f, 2.1f); // no two pieces in the same place, or they flicker
            Front(office, doorWest - 0.1f, 0.2f, 1f, 2.1f);
            Front(office, doorWest - pane / 2f, pane, 2.1f, 2.45f);
            Front(office, (doorEast + half) / 2f, half - doorEast, 0f, 2.45f);
            Front(office, DoorX, DoorWide, 2.15f, 2.45f);
            DoorFrame(office, DoorX, DoorWide - 0.12f, 2.1f, 4400);
            Put("Window sill", office, Box(new Vector3(pane - 0.2f, 0.05f, 0.26f), 0.005f, 4401, 0.6f), Steel, new Vector3(doorWest - pane / 2f, 1f, 0.05f));
            for (int i = 0; i < 4; i++) Bar("Window bar", office, Steel, new Vector3(-half + 0.5f + i * 0.34f, 1.03f, 0.07f), new Vector3(-half + 0.5f + i * 0.34f, 2.1f, 0.07f), 0.012f);
            Block("Window block", office, new Vector3(doorWest - pane / 2f, 1.5f, 0.07f), new Vector3(pane, 1.2f, 0.14f));
            Sign(office, 9, new Vector3(-0.7f, 2.72f, -0.03f), 0.9f, 0f, -2f);

            // The counter. You go around it on the right, if you work here.
            Transform counter = Group("Counter", office, new Vector3(-0.35f, 0f, CounterZ));
            Put("Front", counter, Box(new Vector3(2.5f, 1f, 0.42f), 0.006f, 4410, 0.8f), HouseKit.Dark, Vector3.zero, default, true);
            Put("Top", counter, Box(new Vector3(2.56f, 0.05f, 0.52f), 0.006f, 4411, 0.8f), HouseKit.Pale, new Vector3(0f, 1f, 0f));
            foreach (float x in new[] { 0.3f, 0.48f }) // two of everything
                Put("Bell", counter, Turned(new[] { new Vector2(0.05f, 0f), new Vector2(0.05f, 0.012f), new Vector2(0.042f, 0.035f), new Vector2(0.015f, 0.052f), new Vector2(0.006f, 0.07f), new Vector2(0f, 0.07f) }, 16, 0f, 1), HouseKit.Brass, new Vector3(x, 1.05f, -0.08f));
            Put("Register", counter, Box(new Vector3(0.36f, 0.24f, 0.3f), 0.006f, 4412, 0.5f), HouseKit.White, new Vector3(-0.75f, 1.05f, 0.04f), new Vector3(0f, 8f, 0f));
            Put("Register screen", counter, Box(new Vector3(0.2f, 0.1f, 0.06f), 0.004f, 4413, 0.5f), Black, new Vector3(-0.75f, 1.29f, 0.08f), new Vector3(0f, 8f, 0f));
            Put("Form", counter, Sheet(0.21f, 0.29f, 0f, Whole), HouseKit.White, new Vector3(-0.08f, 1.052f, -0.06f), new Vector3(90f, 6f, 0f));
            Read(spots, counter, new Vector3(0.39f, 1.1f, -0.1f), new Vector3(0.9f, 0.8f, 0.8f), "ring the bell", "There are two. You ring both, to be fair. Nobody comes.");

            // Keys: two on every hook, except 7 and 8.
            Transform keys = Group("Key board", office, new Vector3(-0.75f, 1.6f, Inside - 0.02f));
            Put("Board", keys, Box(new Vector3(1.1f, 0.66f, 0.02f), 0.003f, 4420, 0.6f), HouseKit.Dark, new Vector3(0f, -0.33f, -0.005f));
            for (int i = 0; i < 15; i++)
            {
                var hook = new Vector3(-0.42f + i % 5 * 0.21f, 0.24f - i / 5 * 0.2f, -0.02f);
                Put("Hook", keys, Cushion(Vector3.one * 0.016f, 1f, 0f, 1, 0.3f), HouseKit.Brass, hook);
                if (i == 6 || i == 7) continue;
                foreach (float s in new[] { -1f, 1f }) Put("Key", keys, Box(new Vector3(0.018f, 0.07f, 0.004f), 0f, 1, 0.3f), s < 0f ? HouseKit.Brass : Steel, hook + new Vector3(s * 0.011f, -0.075f, -0.004f), new Vector3(0f, 0f, s * 9f));
            }

            // Ready for anything.
            Transform stand = Group("Umbrella stand", office, new Vector3(half - 0.38f, 0f, 0.5f));
            Put("Pot", stand, Turned(new[] { new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.18f, 0.45f), new Vector2(0.165f, 0.45f), new Vector2(0.15f, 0.05f), new Vector2(0f, 0.05f) }, 18, 0.02f, 4430), Steel, Vector3.zero);
            Color[] colours = { new Color(0.10f, 0.10f, 0.12f), new Color(0.15f, 0.26f, 0.42f), new Color(0.50f, 0.12f, 0.12f), new Color(0.72f, 0.62f, 0.20f) };
            for (int i = 0; i < 8; i++)
            {
                Transform umbrella = Group("Umbrella", stand, Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0.07f, 0.06f, 0f));
                umbrella.localRotation = Quaternion.Euler(0f, i * 45f, -8f - 5f * Random(4431, i));
                Put("Cloth", umbrella, Turned(new[] { new Vector2(0.008f, 0f), new Vector2(0.03f, 0.3f), new Vector2(0.034f, 0.55f), new Vector2(0.01f, 0.64f) }, 8, 0.05f, 4432 + i), Plain("Umbrella " + i / 2, colours[i / 2], 0.2f), Vector3.zero);
                Bar("Handle", umbrella, HouseKit.Dark, Vector3.up * 0.62f, Vector3.up * 0.8f, 0.011f);
            }
            Block("Stand block", stand, new Vector3(0f, 0.4f, 0f), new Vector3(0.34f, 0.8f, 0.34f));
            Read(spots, stand, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 1f, 0.6f), "count the umbrellas", "Eight. Somebody here is expecting weather.");

            NoShadow(Put("Tube", office, Box(new Vector3(1.2f, 0.05f, 0.08f), 0f, 1, 1f), Glowing("Office Tube", null, new Color(0.82f, 1f, 0.90f)), new Vector3(-0.1f, Ceiling - 0.07f, 1.3f)));
            Lamp("Office light", office, new Vector3(-0.1f, 2.35f, 1.0f), new Color(0.80f, 1f, 0.88f), 1.4f, 5.5f);

            Group("Office: Clerk", spots, office.TransformPoint(new Vector3(-0.35f, 0.02f, 2.3f)), office.eulerAngles.y + 180f);
            Group("Office: Counter", spots, office.TransformPoint(new Vector3(-0.1f, 0.02f, 0.85f)), office.eulerAngles.y);
        }
    }
}
