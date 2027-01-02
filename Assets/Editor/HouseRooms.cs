using Shredmancer.RoomLook;
using UnityEngine;
using static Shredmancer.EditorTools.HouseKit;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.UncleJaysHouse;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // What's in Uncle Jay's rooms. Places are in world metres. Furniture is built with its back at z = 0 and its front
    // towards +Z, and then turned: 0 = against the -Z wall, 180 = the +Z wall, 90 = the -X wall, -90 = the +X wall.
    // The words you get for looking at things are in StreamingAssets/Talk/House.txt.
    public static class HouseRooms
    {
        static readonly Color Warm = new Color(1f, 0.78f, 0.50f);

        static Transform At(string name, Transform look, float x, float z, float turn, float up = 0f) => Group(name, look, new Vector3(x, Floor + up, z), turn);

        // An empty place for something that comes later.
        static void Marker(Transform spots, string name, float x, float z, float turn) => Group(name, spots, new Vector3(x, Floor, z), turn);

        // ---------- Hall ----------

        public static void BuildHall(Transform look, Transform spots)
        {
            Jubilation.BareBulb(look, new Vector3(-32.4f, Floor + 2.35f, 0f), Floor + Height, Warm, 1.25f, 6.5f);
            Jubilation.BareBulb(look, new Vector3(-39.8f, Floor + 2.35f, 0f), Floor + Height, Warm, 1.0f, 6.5f);

            // Coats on the left as you come in. The one at the end is yours.
            Transform hooks = At("Coat hooks", look, -31.1f, -HallSide, 0f, 1.55f);
            Put("Board", hooks, Box(new Vector3(1.1f, 0.1f, 0.03f), 0.003f, 10, 0.6f), Dark, new Vector3(0f, 0f, 0.015f));
            Color[] coats = { new Color(0.30f, 0.12f, 0.10f), new Color(0.12f, 0.12f, 0.14f), new Color(0.30f, 0.30f, 0.20f) };
            for (int i = 0; i < 3; i++)
            {
                float x = -0.36f + i * 0.34f;
                Bar("Hook", hooks, Brass, new Vector3(x, 0.05f, 0.03f), new Vector3(x, 0.07f, 0.1f), 0.008f);
                Put("Coat", hooks, Cushion(new Vector3(0.36f, 1.0f - 0.12f * i, 0.17f), 2.6f, 0.1f, 11 + i, 0.6f), Surface("Coat " + i, "Cloth", coats[i], 0.1f), new Vector3(x, -0.93f + 0.12f * i, 0.1f));
            }
            Transform mat = Pin("Rug", look, 1.0f, 2.6f, new Vector3(-38.0f, Floor + 0.012f, 0.05f), 0f);
            mat.localRotation = Quaternion.Euler(90f, 88f, 0f);
            for (int i = 0; i < 4; i++) // shoes, off, as the mat says
                Put("Shoe", look, Cushion(new Vector3(0.11f, 0.1f, 0.3f), 1.8f, 0.06f, 20 + i, 0.4f), i < 2 ? Black : Surface("Shoe", "WoodDark", new Color(0.8f, 0.5f, 0.35f), 0.4f), new Vector3(-30.75f - i / 2 * 0.42f - i % 2 * 0.14f, Floor, 0.72f), new Vector3(0f, 175f + 22f * Random(21, i), 0f));

            Framed("Photo_Porch", look, 0.42f, new Vector3(-38.5f, Floor + 1.6f, -HallSide + 0.002f), 180f, -1.5f);
            Framed("Photo_Lanes", look, 0.36f, new Vector3(-39.2f, Floor + 1.52f, -HallSide + 0.002f), 180f, 2f);
            Words(spots, "porch photo", "look at the photo", new Vector3(-38.5f, Floor + 1.6f, -HallSide), new Vector3(0.5f, 0.45f, 0.3f));

            // The way up to the attic window.
            Transform hatch = Group("Attic hatch", look, new Vector3(-36.4f, Floor + Height, 0f));
            Put("Lid", hatch, Box(new Vector3(1.15f, 0.03f, 0.62f), 0.004f, 30, 0.9f), Pale, new Vector3(0f, -0.032f, 0f));
            foreach (float z in new[] { -0.34f, 0.34f }) Put("Edge", hatch, Box(new Vector3(1.3f, 0.04f, 0.07f), 0f, 31, 0.6f), Dark, new Vector3(0f, -0.04f, z));
            foreach (float x in new[] { -0.61f, 0.61f }) Put("Edge", hatch, Box(new Vector3(0.07f, 0.04f, 0.75f), 0f, 32, 0.6f), Dark, new Vector3(x, -0.04f, 0f));
            Bar("Cord", hatch, White, new Vector3(0.45f, -0.03f, 0f), new Vector3(0.45f, -0.55f, 0f), 0.005f);
            Put("Cord end", hatch, Cushion(Vector3.one * 0.05f, 1f, 0f, 1, 1f), Brass, new Vector3(0.45f, -0.59f, 0f));
            Words(spots, "attic", "pull the cord", new Vector3(-35.95f, Floor + Height - 0.5f, 0f), new Vector3(0.5f, 0.7f, 0.5f));
        }

        // ---------- Living room ----------

        public static void BuildLiving(Transform look, Transform spots)
        {
            Transform rug = Pin("Rug", look, 2.5f, 3.6f, new Vector3(-33.5f, Floor + 0.012f, -4.4f), 0f);
            rug.localRotation = Quaternion.Euler(90f, 3f, 0f);

            Material plaid = Surface("Couch", "Flannel", new Color(0.86f, 0.66f, 0.46f), 0.06f), leather = Surface("Recliner", "Cloth", new Color(0.32f, 0.17f, 0.10f), 0.35f);
            Couch(At("Couch", look, InFront - 0.06f, -4.0f, -90f), plaid, 2.15f, 40);
            Recliner(At("Recliner", look, -32.1f, -6.05f, -72f), leather);
            Words(spots, "recliner", "sit in Jay's chair", new Vector3(-32.4f, Floor + 0.6f, -5.95f), new Vector3(0.9f, 1f, 0.9f));
            Curtains(look, new Vector3(InFront, Floor + 2.22f, LivingFront.middle), -90f, LivingFront.width, 1.62f, Surface("Living Curtain", "Cloth", new Color(0.62f, 0.38f, 0.16f), 0.08f), 50, 0.72f);
            Curtains(look, new Vector3(LivingSide.middle, Floor + 2.22f, -InSide), 0f, LivingSide.width, 1.62f, Surface("Living Curtain", "Cloth", new Color(0.62f, 0.38f, 0.16f), 0.08f), 54, 0.6f);

            // The coffee table is where the work happens.
            Transform table = At("Coffee table", look, -32.55f, -4.1f, 90f);
            Put("Top", table, Box(new Vector3(1.2f, 0.05f, 0.6f), 0.004f, 60, 0.8f), Dark, new Vector3(0f, 0.38f, 0f));
            foreach (float x in new[] { -0.5f, 0.5f })
            foreach (float z in new[] { -0.22f, 0.22f }) Put("Leg", table, Box(new Vector3(0.06f, 0.38f, 0.06f), 0.003f, 61, 0.5f), Dark, new Vector3(x, 0f, z));
            Block("Table block", table, new Vector3(0f, 0.22f, 0f), new Vector3(1.2f, 0.44f, 0.6f));
            Put("Tray", table, Box(new Vector3(0.36f, 0.015f, 0.26f), 0.002f, 62, 0.5f), Steel, new Vector3(0.12f, 0.43f, 0.02f), new Vector3(0f, 8f, 0f));
            for (int i = 0; i < 7; i++) // Js, in a neat row, except one
                Put("J", table, Turned(new[] { new Vector2(0.003f, 0f), new Vector2(0.0055f, 0.075f), new Vector2(0f, 0.085f) }, 7, 0.1f, 63 + i), White, new Vector3(0.02f + i * 0.028f + (i == 6 ? 0.03f : 0f), 0.452f, -0.03f), new Vector3(90f, i == 6 ? 50f : 4f * (Random(63, i) - 0.5f), 0f));
            Put("Jar", table, Turned(new[] { new Vector2(0.05f, 0f), new Vector2(0.055f, 0.02f), new Vector2(0.055f, 0.12f), new Vector2(0.045f, 0.13f), new Vector2(0.05f, 0.15f), new Vector2(0f, 0.15f) }, 16, 0f, 70), Plain("Green Jar", new Color(0.16f, 0.24f, 0.10f), 0.85f), new Vector3(-0.22f, 0.43f, 0.08f));
            Put("Ashtray", table, Turned(new[] { new Vector2(0.06f, 0f), new Vector2(0.075f, 0.035f), new Vector2(0.06f, 0.035f), new Vector2(0.05f, 0.01f), new Vector2(0f, 0.01f) }, 12, 0.04f, 71), Plain("Amber Glass", new Color(0.55f, 0.26f, 0.05f), 0.85f), new Vector3(-0.42f, 0.43f, -0.12f));
            Words(spots, "tray", "look at the tray", new Vector3(-32.55f, Floor + 0.5f, -4.2f), new Vector3(0.6f, 0.35f, 0.9f));

            Television(At("Television", look, LivingWest + 0.02f, -5.35f, 90f));

            // Trophies in the corner by the front door, for bowling. Third place, mostly.
            Storage shelf = ShelfFactory.Wall(look, new Vector3(InFront, Floor, -1.95f), -90f, 1.1f, 1.1f, 2, 0.42f, 0.24f);
            shelf.Fill(0, 4, (at, i) => Trophy(at, 0.24f + 0.05f * (i % 3), 80 + i));
            shelf.Fill(1, 2, (at, i) => Trophy(at, 0.3f - 0.08f * i, 86 + i), 0.05f, 0.6f);
            Put("Bowling ball", shelf.root, Cushion(Vector3.one * 0.216f, 1f, 0f, 1, 1f), Plain("Bowling Ball", new Color(0.18f, 0.03f, 0.05f), 0.95f), shelf.rows[1].middle + Vector3.left * 0.36f);
            Words(spots, "trophies", "look at the trophies", new Vector3(InFront - 0.15f, Floor + 1.45f, -1.95f), new Vector3(0.5f, 0.8f, 1.2f));

            // Under the photos: the telephone, with a cord long enough to walk around with.
            Transform board = At("Sideboard", look, -35.65f, -RoomSide, 180f);
            Cabinet(board, new Vector3(1.5f, 0.78f, 0.42f), 3, Dark, 90);
            Put("Telephone", board, Box(new Vector3(0.2f, 0.07f, 0.2f), 0.004f, 94, 0.4f), Plain("Telephone", new Color(0.50f, 0.07f, 0.06f), 0.7f), new Vector3(0.45f, 0.78f, 0.2f), new Vector3(0f, 12f, 0f));
            Put("Receiver", board, Cable(new[] { new Vector3(0.36f, 0.875f, 0.17f), new Vector3(0.40f, 0.9f, 0.18f), new Vector3(0.52f, 0.9f, 0.16f), new Vector3(0.56f, 0.875f, 0.15f) }, 0.02f), Plain("Telephone", new Color(0.50f, 0.07f, 0.06f), 0.7f), Vector3.zero);
            Words(spots, "phone", "pick up the phone", new Vector3(-36.1f, Floor + 0.9f, -1.3f), new Vector3(0.45f, 0.4f, 0.5f));
            Framed("Photo_Car", look, 0.5f, new Vector3(-35.5f, Floor + 1.62f, -RoomSide - 0.002f), 0f, 1f);
            Framed("Photo_Porch", look, 0.3f, new Vector3(-36.15f, Floor + 1.72f, -RoomSide - 0.002f), 0f, -2f);
            Framed("Photo_Lanes", look, 0.32f, new Vector3(-34.85f, Floor + 1.7f, -RoomSide - 0.002f), 0f, 1.5f);

            FloorLamp(At("Floor lamp", look, -30.62f, -6.35f, 0f), Warm, 2.1f, 9f);
            Lamp("Living room light", look, new Vector3(-34.2f, Floor + 2.3f, -3.2f), new Color(1f, 0.70f, 0.42f), 1.0f, 7f);
        }

        internal static void Couch(Transform couch, Material cloth, float width, int seed)
        {
            Put("Base", couch, Box(new Vector3(width, 0.26f, 0.82f), 0.015f, seed, 0.7f), cloth, new Vector3(0f, 0.08f, 0.45f));
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * (width - 0.4f) / 3f;
                Put("Seat", couch, Cushion(new Vector3((width - 0.4f) / 3f, 0.2f, 0.66f), 4.5f, 0.04f, seed + 1 + i, 0.7f), cloth, new Vector3(x, 0.31f, 0.52f));
                Put("Back", couch, Cushion(new Vector3((width - 0.4f) / 3f, 0.52f, 0.24f), 4f, 0.05f, seed + 4 + i, 0.7f), cloth, new Vector3(x, 0.42f, 0.17f), new Vector3(-9f, 0f, 0f));
            }
            foreach (float side in new[] { -1f, 1f }) Put("Arm", couch, Cushion(new Vector3(0.22f, 0.6f, 0.86f), 5f, 0.03f, seed + 8, 0.7f), cloth, new Vector3(side * (width / 2f - 0.1f), 0.02f, 0.45f));
            Block("Couch block", couch, new Vector3(0f, 0.35f, 0.44f), new Vector3(width, 0.7f, 0.86f));
        }

        static void Recliner(Transform chair, Material leather)
        {
            Put("Seat", chair, Cushion(new Vector3(0.6f, 0.3f, 0.66f), 4.5f, 0.05f, 120, 0.7f), leather, new Vector3(0f, 0.2f, 0.42f));
            Put("Back", chair, Cushion(new Vector3(0.64f, 0.8f, 0.26f), 3.4f, 0.06f, 121, 0.7f), leather, new Vector3(0f, 0.36f, 0.08f), new Vector3(-16f, 0f, 0f));
            Put("Foot", chair, Cushion(new Vector3(0.54f, 0.14f, 0.42f), 4f, 0.04f, 122, 0.7f), leather, new Vector3(0f, 0.3f, 0.95f), new Vector3(8f, 0f, 0f));
            foreach (float side in new[] { -0.38f, 0.38f }) Put("Arm", chair, Cushion(new Vector3(0.18f, 0.6f, 0.76f), 4.5f, 0.04f, 123, 0.7f), leather, new Vector3(side, 0f, 0.4f));
            Bar("Lever", chair, Steel, new Vector3(0.48f, 0.3f, 0.5f), new Vector3(0.5f, 0.42f, 0.66f), 0.012f);
            Put("Tape", chair, Box(new Vector3(0.2f, 0.01f, 0.06f), 0.002f, 124, 0.5f), Steel, new Vector3(-0.38f, 0.602f, 0.5f), new Vector3(0f, 30f, 0f)); // duct tape
            Block("Recliner block", chair, new Vector3(0f, 0.4f, 0.5f), new Vector3(0.92f, 0.8f, 1.1f));
        }

        static void Television(Transform stand)
        {
            Cabinet(stand, new Vector3(1.3f, 0.5f, 0.45f), 2, Pale, 130);
            Material shell = Surface("TV Shell", "WoodDark", new Color(0.8f, 0.72f, 0.66f), 0.4f);
            Put("Set", stand, Box(new Vector3(0.86f, 0.62f, 0.4f), 0.008f, 131, 0.5f), shell, new Vector3(0f, 0.5f, 0.23f), default, true);
            Put("Front", stand, Box(new Vector3(0.64f, 0.52f, 0.02f), 0.004f, 132, 0.5f), Black, new Vector3(-0.08f, 0.55f, 0.43f));
            Transform screen = Put("TV Screen", stand, Sheet(0.56f, 0.43f, 0f, Whole), Glowing("TV Static", "Static", new Color(0.75f, 0.85f, 1f)), new Vector3(-0.08f, 0.81f, 0.445f), new Vector3(0f, 180f, 0f));
            for (int i = 0; i < 3; i++) Put("Dial", stand, Turned(new[] { new Vector2(0.028f, 0f), new Vector2(0.024f, 0.025f), new Vector2(0f, 0.025f) }, 10, 0f, 1), Steel, new Vector3(0.34f, 1.0f - i * 0.1f, 0.43f), new Vector3(90f, 0f, 0f));
            foreach (float x in new[] { -0.34f, 0.3f }) Put("Aerial", stand, Cable(new[] { new Vector3(0f, 1.12f, 0.2f), new Vector3(x, 1.62f, 0.12f) }, 0.004f), Steel, Vector3.zero);
            Flicker(Lamp("TV Light", stand, new Vector3(-0.08f, 0.85f, 0.95f), new Color(0.5f, 0.65f, 1f), 0.95f, 3.6f), screen, 0.35f, 11f);
        }

        static void Trophy(Transform at, float height, int seed)
        {
            Put("Foot", at, Box(new Vector3(0.09f, height * 0.25f, 0.08f), 0.002f, seed, 0.3f), Dark, Vector3.zero);
            Put("Cup", at, Turned(new[] { new Vector2(0.03f, 0f), new Vector2(0.01f, height * 0.2f), new Vector2(0.012f, height * 0.35f), new Vector2(0.045f, height * 0.7f), new Vector2(0.04f, height * 0.7f), new Vector2(0f, height * 0.5f) }, 12, 0.02f, seed), Brass, new Vector3(0f, height * 0.25f, 0f), new Vector3(0f, 0f, 4f * (Random(seed, 1) - 0.5f)));
        }

        // A box with doors and knobs, standing against a wall.
        static void Cabinet(Transform at, Vector3 size, int doors, Material wood, int seed)
        {
            Put("Body", at, Box(size - new Vector3(0f, 0.04f, 0.02f), 0.004f, seed, 0.8f), wood, new Vector3(0f, 0f, size.z / 2f));
            Put("Top", at, Box(new Vector3(size.x + 0.05f, 0.04f, size.z + 0.03f), 0.004f, seed + 1, 0.8f), wood, new Vector3(0f, size.y - 0.04f, size.z / 2f));
            float each = size.x / doors;
            for (int i = 0; i < doors; i++)
            {
                float x = (i + 0.5f) * each - size.x / 2f;
                Put("Door", at, Box(new Vector3(each - 0.03f, size.y - 0.14f, 0.02f), 0.003f, seed + 2 + i, 0.8f), wood, new Vector3(x, 0.05f, size.z));
                Put("Knob", at, Cushion(Vector3.one * 0.035f, 1f, 0f, 1, 1f), Brass, new Vector3(x + each * (i % 2 == 0 ? 0.36f : -0.36f), size.y * 0.55f, size.z + 0.02f));
            }
            Block("Cabinet block", at, new Vector3(0f, size.y / 2f, size.z / 2f), size);
        }

        static void FloorLamp(Transform at, Color color, float brightness, float range)
        {
            Put("Foot", at, Turned(new[] { new Vector2(0.15f, 0f), new Vector2(0.14f, 0.025f), new Vector2(0.015f, 0.04f), new Vector2(0.012f, 1.45f), new Vector2(0f, 1.46f) }, 16, 0.01f, 140), Brass, Vector3.zero);
            Shade(at, 1.35f, 0.24f, 0.3f);
            Lamp("Lamp light", at, new Vector3(0f, 1.55f, 0f), color, brightness, range);
        }

        static void Shade(Transform at, float up, float radius, float height)
        {
            Transform shade = Put("Shade", at, Turned(new[] { new Vector2(radius, 0f), new Vector2(radius * 0.62f, height) }, 20, 0.015f, 141), Glowing("Lampshade Glow", null, new Color(0.95f, 0.62f, 0.30f)), new Vector3(0f, up, 0f));
            NoShadow(shade);
        }

        static void TableLamp(Transform at, Color color, float brightness, float range)
        {
            Put("Foot", at, Turned(new[] { new Vector2(0.06f, 0f), new Vector2(0.075f, 0.06f), new Vector2(0.03f, 0.18f), new Vector2(0.01f, 0.22f), new Vector2(0f, 0.3f) }, 14, 0.02f, 142), Plain("Lamp Foot", new Color(0.30f, 0.36f, 0.34f), 0.7f), Vector3.zero);
            Shade(at, 0.22f, 0.15f, 0.19f);
            Lamp("Lamp light", at, new Vector3(0f, 0.42f, 0f), color, brightness, range);
        }

        // ---------- Kitchen ----------

        public static void BuildKitchen(Transform look, Transform spots)
        {
            Material laminate = Surface("Jay Kitchen", "Enamel", new Color(0.62f, 0.42f, 0.24f), 0.35f), top = Surface("Counter Top", "Enamel", new Color(0.72f, 0.62f, 0.48f), 0.45f);
            Transform line = At("Kitchen", look, -40.4f, -InSide, 0f);
            Counter(line, -0.95f, 1.0f, 2, laminate, top, 150);
            Counter(line, 0.3f, 1.5f, 3, laminate, top, 156);
            Counter(line, 2.35f, 0.9f, 2, laminate, top, 162);

            // The sink is under the window, so whoever washes up sees who's coming over the grass.
            Put("Sink", line, Box(new Vector3(0.62f, 0.012f, 0.42f), 0.002f, 168, 0.4f), Steel, new Vector3(0.05f, 0.9f, 0.3f));
            Put("Basin", line, Box(new Vector3(0.52f, 0.004f, 0.32f), 0.002f, 169, 0.4f), Black, new Vector3(0.05f, 0.912f, 0.3f));
            Put("Tap", line, Cable(new[] { new Vector3(0.05f, 0.9f, 0.08f), new Vector3(0.05f, 1.12f, 0.08f), new Vector3(0.05f, 1.17f, 0.15f), new Vector3(0.05f, 1.1f, 0.24f) }, 0.014f), Steel, Vector3.zero);
            for (int i = 0; i < 5; i++)
                Put("Plate", line, Turned(new[] { new Vector2(0.06f, 0f), new Vector2(0.125f, 0.022f), new Vector2(0.12f, 0.026f), new Vector2(0f, 0.012f) }, 16, 0f, 170 + i), White, new Vector3(0.68f, 0.905f + i * 0.022f, 0.3f), new Vector3(3f * (Random(170, i) - 0.5f), 0f, 0f));

            // The stove.
            Transform stove = Group("Stove", line, new Vector3(1.47f, 0f, 0f));
            Put("Body", stove, Box(new Vector3(0.66f, 0.89f, 0.6f), 0.004f, 176, 0.9f), White, new Vector3(0f, 0f, 0.3f));
            Put("Oven door", stove, Box(new Vector3(0.56f, 0.44f, 0.02f), 0.003f, 177, 0.9f), Black, new Vector3(0f, 0.2f, 0.61f));
            Bar("Handle", stove, Steel, new Vector3(-0.24f, 0.7f, 0.65f), new Vector3(0.24f, 0.7f, 0.65f), 0.013f);
            Put("Back plate", stove, Box(new Vector3(0.66f, 0.2f, 0.04f), 0.003f, 178, 0.9f), White, new Vector3(0f, 0.89f, 0.03f));
            for (int i = 0; i < 4; i++)
            {
                Put("Ring", stove, Turned(new[] { new Vector2(0.09f, 0f), new Vector2(0.09f, 0.012f), new Vector2(0.05f, 0.012f), new Vector2(0f, 0.004f) }, 18, 0f, 1), Black, new Vector3(i % 2 == 0 ? -0.16f : 0.16f, 0.89f, i < 2 ? 0.18f : 0.44f));
                Put("Dial", stove, Turned(new[] { new Vector2(0.022f, 0f), new Vector2(0.018f, 0.02f), new Vector2(0f, 0.02f) }, 10, 0f, 1), Black, new Vector3(-0.22f + i * 0.145f, 1.0f, 0.05f), new Vector3(90f, 0f, 0f));
            }
            Put("Pot", stove, Turned(new[] { new Vector2(0.12f, 0f), new Vector2(0.13f, 0.17f), new Vector2(0.12f, 0.17f), new Vector2(0.115f, 0.1f), new Vector2(0f, 0.1f) }, 18, 0.02f, 180), Plain("Enamel Pot", new Color(0.16f, 0.26f, 0.42f), 0.6f), new Vector3(-0.16f, 0.9f, 0.44f));
            Block("Kitchen block", line, new Vector3(0.68f, 0.45f, 0.31f), new Vector3(4.3f, 0.9f, 0.62f));
            Words(spots, "pot", "look in the pot", new Vector3(-39.1f, Floor + 1f, -6.35f), new Vector3(0.5f, 0.4f, 0.5f));

            foreach (float x in new[] { -1.38f, 1.62f }) // on both sides of the window
            {
                Transform upper = Group("Wall cupboard", line, new Vector3(x, 1.5f, 0f));
                Cabinet(upper, new Vector3(0.95f, 0.7f, 0.32f), 2, laminate, 184);
            }
            Curtains(look, new Vector3(KitchenSide.middle, Floor + 2.2f, -InSide), 0f, KitchenSide.width, 0.42f, Surface("Kitchen Curtain", "Cloth", new Color(0.85f, 0.72f, 0.42f), 0.08f), 190, 0f);

            // The fridge, with the month on it.
            Transform fridge = At("Fridge", look, InBack + 0.02f, -6.35f, 90f);
            Material enamel = Surface("Jay Fridge", "Enamel", new Color(0.62f, 0.66f, 0.46f), 0.5f);
            Put("Body", fridge, Box(new Vector3(0.7f, 1.7f, 0.64f), 0.006f, 196, 1.1f), enamel, new Vector3(0f, 0f, 0.32f), default, true);
            Put("Freezer door", fridge, Box(new Vector3(0.69f, 0.44f, 0.05f), 0.004f, 197, 1.1f), enamel, new Vector3(0f, 1.24f, 0.66f));
            Put("Door", fridge, Box(new Vector3(0.69f, 1.14f, 0.05f), 0.004f, 198, 1.1f), enamel, new Vector3(0f, 0.08f, 0.66f));
            foreach (float y in new[] { 0.85f, 1.3f }) Put("Handle", fridge, Cable(new[] { new Vector3(0.28f, y, 0.69f), new Vector3(0.28f, y + 0.02f, 0.73f), new Vector3(0.28f, y + 0.24f, 0.73f), new Vector3(0.28f, y + 0.26f, 0.69f) }, 0.012f), Steel, Vector3.zero);
            Pin("Calendar", fridge, 0.3f, 0.4f, new Vector3(-0.08f, 0.96f, 0.692f), 180f, 2f, 0.01f);
            Words(spots, "calendar", "look at the calendar", new Vector3(-43.05f, Floor + 1f, -6.3f), new Vector3(0.5f, 0.6f, 0.6f));

            // The table where the rent is counted.
            Transform table = At("Kitchen table", look, -41.3f, -3.55f, 0f);
            Put("Top", table, Box(new Vector3(1.35f, 0.045f, 0.85f), 0.003f, 200, 0.9f), top, new Vector3(0f, 0.72f, 0f));
            foreach (float x in new[] { -0.58f, 0.58f })
            foreach (float z in new[] { -0.34f, 0.34f }) Bar("Leg", table, Steel, new Vector3(x, 0f, z), new Vector3(x * 0.94f, 0.72f, z * 0.94f), 0.018f);
            Block("Table block", table, new Vector3(0f, 0.38f, 0f), new Vector3(1.35f, 0.77f, 0.85f));
            Pin("RentEnvelope", table, 0.24f, 0.144f, new Vector3(0.12f, 0.768f, 0.08f), 0f).localRotation = Quaternion.Euler(90f, 14f, 0f);
            for (int i = 0; i < 9; i++) // coins, in piles, counted twice
                Put("Coins", table, Turned(new[] { new Vector2(0.013f, 0f), new Vector2(0.013f, 0.012f + 0.03f * Random(205, i)), new Vector2(0f, 0.012f + 0.03f * Random(205, i)) }, 12, 0.03f, 206 + i), i % 3 == 0 ? Brass : Steel, new Vector3(-0.28f + 0.04f * (i % 5), 0.765f, -0.05f + 0.045f * (i / 5)));
            Put("Mug", table, Turned(new[] { new Vector2(0.04f, 0f), new Vector2(0.042f, 0.095f), new Vector2(0.037f, 0.095f), new Vector2(0.035f, 0.06f), new Vector2(0f, 0.06f) }, 14, 0f, 215), Plain("Enamel Pot", new Color(0.16f, 0.26f, 0.42f), 0.6f), new Vector3(0.42f, 0.765f, -0.18f));
            Words(spots, "rent", "look at the envelope", new Vector3(-41.2f, Floor + 0.8f, -3.5f), new Vector3(0.7f, 0.35f, 0.6f));
            Chair(table, new Vector3(-0.3f, 0f, 0.7f), 176f, 216);
            Chair(table, new Vector3(0.35f, 0f, -0.68f), 6f, 217);
            Chair(table, new Vector3(0.98f, 0f, 0.05f), -80f, 218);
            Jubilation.HangingLamp(look, new Vector3(-41.3f, Floor + 1.75f, -3.55f), Floor + Height, 1.9f, true, 7.5f);
            Lamp("Stove light", look, new Vector3(-39.2f, Floor + 2.1f, -5.3f), Warm, 0.55f, 4f);
            Curtains(look, new Vector3(InBack, Floor + 2.22f, KitchenBack.middle), 90f, KitchenBack.width, 1.5f, Surface("Kitchen Curtain", "Cloth", new Color(0.85f, 0.72f, 0.42f), 0.08f), 194, 0.7f);
            Marker(spots, "Jay Kitchen Spot", -41.0f, -4.9f, 0f);
        }

        static void Counter(Transform line, float x, float width, int doors, Material laminate, Material top, int seed)
        {
            Transform part = Group("Counter", line, new Vector3(x, 0f, 0f));
            Put("Body", part, Box(new Vector3(width, 0.86f, 0.56f), 0.003f, seed, 0.9f), laminate, new Vector3(0f, 0f, 0.28f));
            Put("Top", part, Box(new Vector3(width + 0.01f, 0.045f, 0.62f), 0.003f, seed + 1, 0.9f), top, new Vector3(0f, 0.86f, 0.31f));
            for (int i = 0; i < doors; i++)
            {
                float each = width / doors, at = (i + 0.5f) * each - width / 2f;
                Put("Cupboard door", part, Box(new Vector3(each - 0.04f, 0.68f, 0.02f), 0.004f, seed + 2 + i, 0.8f), laminate, new Vector3(at, 0.1f, 0.57f), new Vector3(0f, 0f, i == 1 ? 1.2f : 0f));
                Put("Handle", part, Box(new Vector3(0.1f, 0.015f, 0.025f), 0.001f, 1, 0.4f), Steel, new Vector3(at, 0.68f, 0.59f));
            }
        }

        static void Chair(Transform parent, Vector3 place, float turn, int seed)
        {
            Transform chair = Group("Chair", parent, place, turn);
            Put("Seat", chair, Cushion(new Vector3(0.42f, 0.09f, 0.42f), 5f, 0.02f, seed, 0.5f), Plain("Chair Vinyl", new Color(0.50f, 0.13f, 0.09f), 0.55f), new Vector3(0f, 0.41f, 0f));
            Put("Back", chair, Cushion(new Vector3(0.4f, 0.24f, 0.05f), 4f, 0.02f, seed + 1, 0.5f), Plain("Chair Vinyl", new Color(0.50f, 0.13f, 0.09f), 0.55f), new Vector3(0f, 0.68f, -0.21f), new Vector3(-6f, 0f, 0f));
            foreach (float x in new[] { -0.17f, 0.17f })
            {
                Bar("Leg", chair, Steel, new Vector3(x, 0f, 0.18f), new Vector3(x, 0.43f, 0.16f), 0.011f);
                Bar("Leg", chair, Steel, new Vector3(x, 0f, -0.2f), new Vector3(x, 0.92f, -0.23f), 0.011f);
            }
            Block("Chair block", chair, new Vector3(0f, 0.35f, 0f), new Vector3(0.42f, 0.7f, 0.42f));
        }

        // ---------- Your room ----------

        public static void BuildYours(Transform look, Transform spots)
        {
            Transform bed = At("Your bed", look, -33.75f, 6.2f, 90f);
            Bed(bed, 1.0f, 2.0f, Surface("Flannel", "Flannel", Color.white, 0.06f), 230);
            Words(spots, "your bed", "lie down", new Vector3(-33.6f, Floor + 0.5f, 6.1f), new Vector3(1.8f, 0.6f, 0.9f));

            Marker(spots, "Sleep Spot", -33.5f, 5.3f, 0f); // on the floor next to it, looking at it

            Transform drawers = At("Dresser", look, YoursWest, 4.35f, 90f);
            Drawers(drawers, new Vector3(0.95f, 0.95f, 0.45f), 4, Pale, 240);
            for (int i = 0; i < 5; i++) Put("Tape", drawers, Box(new Vector3(0.11f, 0.018f, 0.07f), 0.001f, 246 + i, 0.3f), i == 2 ? Plain("Telephone", new Color(0.50f, 0.07f, 0.06f), 0.7f) : Black, new Vector3(-0.25f, 0.955f + i * 0.018f, 0.22f), new Vector3(0f, 40f * (Random(246, i) - 0.5f), 0f));

            Transform desk = At("Desk", look, InFront, YourFront.middle, -90f);
            Put("Top", desk, Box(new Vector3(1.3f, 0.04f, 0.6f), 0.003f, 250, 0.8f), Pale, new Vector3(0f, 0.72f, 0.32f));
            foreach (float x in new[] { -0.6f, 0.6f }) Put("Side", desk, Box(new Vector3(0.04f, 0.72f, 0.54f), 0.003f, 251, 0.8f), Pale, new Vector3(x, 0f, 0.32f));
            Block("Desk block", desk, new Vector3(0f, 0.38f, 0.32f), new Vector3(1.3f, 0.76f, 0.6f));
            TableLamp(Group("Lamp", desk, new Vector3(-0.5f, 0.76f, 0.22f)), Warm, 1.25f, 5.5f);
            for (int i = 0; i < 4; i++) Put("Notebook", desk, Box(new Vector3(0.21f, 0.014f, 0.28f), 0.001f, 254 + i, 0.3f), Plain("Notebook " + i, new[] { new Color(0.1f, 0.1f, 0.12f), new Color(0.35f, 0.06f, 0.08f), new Color(0.12f, 0.22f, 0.30f), new Color(0.1f, 0.1f, 0.12f) }[i], 0.3f), new Vector3(0.35f, 0.76f + i * 0.014f, 0.3f), new Vector3(0f, 24f * (Random(254, i) - 0.5f), 0f));
            Words(spots, "notebooks", "open a notebook", new Vector3(-30.6f, Floor + 0.85f, 4.2f), new Vector3(0.6f, 0.35f, 0.7f));
            Chair(desk, new Vector3(0.1f, 0f, 0.95f), 168f, 258);

            Put("Poster", look, Sheet(0.7f, 1.0f, 0.01f, Whole), Picture("Poster_ScytheLord"), new Vector3(YoursWest + 0.004f, Floor + 1.65f, 5.75f), new Vector3(0f, -90f, 2f));
            Put("Poster", look, Sheet(0.6f, 0.85f, 0.015f, Whole), Picture("Poster_NightsMaw"), new Vector3(-31.4f, Floor + 1.55f, RoomSide + 0.004f), new Vector3(0f, 180f, -2f));
            Put("Poster", look, Sheet(0.6f, 0.85f, 0.015f, Whole), Picture("Poster_Gorelord"), new Vector3(InFront - 0.004f, Floor + 1.55f, 5.9f), new Vector3(0f, 90f, 1.5f));
            Curtains(look, new Vector3(InFront, Floor + 2.22f, YourFront.middle), -90f, YourFront.width, 1.25f, Surface("Your Curtain", "Cloth", new Color(0.16f, 0.14f, 0.22f), 0.08f), 260, 0.7f);
            Curtains(look, new Vector3(YourSide.middle, Floor + 2.22f, InSide), 180f, YourSide.width, 1.25f, Surface("Your Curtain", "Cloth", new Color(0.16f, 0.14f, 0.22f), 0.08f), 264, 0.55f);

            // The corner by the door is empty on purpose: that's where the guitar and the amp go, once somebody brings them.
            Marker(spots, "House Guitar Place", -30.85f, 2.6f, -90f);
            Marker(spots, "House Amp Place", -30.75f, 1.7f, -70f);
            Words(spots, "empty corner", "look at the empty corner", new Vector3(-30.7f, Floor + 0.5f, 2.0f), new Vector3(0.9f, 1f, 1.3f));
            Lamp("Your light", look, new Vector3(-33.2f, Floor + 2.35f, 3.6f), new Color(0.80f, 0.74f, 1f), 0.8f, 6f);
        }

        static void Bed(Transform bed, float width, float length, Material blanket, int seed)
        {
            // The head end is at z = 0 of a bed that sticks out into the room, centred on the point.
            float head = -length / 2f;
            Put("Frame", bed, Box(new Vector3(width + 0.06f, 0.24f, length), 0.006f, seed, 0.8f), Dark, new Vector3(0f, 0.08f, 0f));
            Put("Headboard", bed, Box(new Vector3(width + 0.1f, 0.95f, 0.05f), 0.006f, seed + 1, 0.8f), Dark, new Vector3(0f, 0f, head));
            Put("Mattress", bed, Cushion(new Vector3(width, 0.24f, length - 0.08f), 5f, 0.02f, seed + 2, 0.7f), Surface("Mattress", "Mattress", Color.white, 0.08f), new Vector3(0f, 0.28f, 0f));
            int pillows = width > 1.3f ? 2 : 1;
            for (int i = 0; i < pillows; i++)
                Put("Pillow", bed, Cushion(new Vector3(0.6f, 0.16f, 0.38f), 2.1f, 0.07f, seed + 3 + i, 0.7f), Surface("Pillow", "Mattress", new Color(0.92f, 0.88f, 0.8f), 0.08f), new Vector3((i - (pillows - 1) / 2f) * 0.74f, 0.49f, head + 0.3f), new Vector3(-6f, 7f * (Random(seed, i) - 0.5f), 0f));
            Put("Blanket", bed, Cushion(new Vector3(width + 0.12f, 0.24f, length * 0.68f), 4f, 0.05f, seed + 6, 0.62f), blanket, new Vector3(0f, 0.35f, length * 0.15f));
            Block("Bed block", bed, new Vector3(0f, 0.28f, 0f), new Vector3(width + 0.06f, 0.56f, length));
        }

        static void Drawers(Transform at, Vector3 size, int rows, Material wood, int seed)
        {
            Put("Body", at, Box(size, 0.004f, seed, 0.8f), wood, new Vector3(0f, 0f, size.z / 2f), default, true);
            float each = (size.y - 0.1f) / rows;
            for (int i = 0; i < rows; i++)
            {
                float open = i == 1 ? 0.05f : 0f; // never shuts all the way
                Put("Drawer", at, Box(new Vector3(size.x - 0.06f, each - 0.03f, 0.02f), 0.003f, seed + 1 + i, 0.7f), wood, new Vector3(0f, 0.06f + i * each, size.z + 0.005f + open));
                foreach (float x in new[] { -0.25f, 0.25f }) Put("Knob", at, Cushion(Vector3.one * 0.035f, 1f, 0f, 1, 1f), Brass, new Vector3(x * size.x, 0.05f + (i + 0.45f) * each, size.z + 0.03f + open));
            }
        }

        // ---------- Bathroom ----------

        // The bathtub from the rim down to the bottom. Every step: middle along x, half as long, half as wide, height, and how square.
        // One end goes down straight, under the tap. The other one slopes, for your back.
        static readonly float[][] TubShape =
        {
            new[] { 0f, 1.275f, 0.4f, 0.55f, 60f }, new[] { -0.04f, 1.03f, 0.325f, 0.555f, 5f }, new[] { -0.04f, 1.01f, 0.31f, 0.55f, 5f },
            new[] { -0.03f, 0.985f, 0.297f, 0.52f, 5f }, new[] { 0.03f, 0.88f, 0.272f, 0.3f, 4.5f }, new[] { 0.07f, 0.79f, 0.245f, 0.19f, 4f },
            new[] { 0.09f, 0.72f, 0.2f, 0.148f, 3.6f }, new[] { 0.1f, 0.62f, 0.14f, 0.136f, 3f }, new[] { 0.1f, 0.01f, 0.01f, 0.133f, 2f },
        };

        // The outline of the tub at a height, a little inside of it.
        static float[] AtHeight(float height, float inside)
        {
            int i = 3;
            while (TubShape[i + 1][3] > height) i++;
            float share = Mathf.InverseLerp(TubShape[i][3], TubShape[i + 1][3], height);
            var step = new float[5];
            for (int k = 0; k < step.Length; k++) step[k] = Mathf.Lerp(TubShape[i][k], TubShape[i + 1][k], share);
            step[1] -= inside;
            step[2] -= inside;
            return step;
        }

        static Mesh Tub(float[][] steps)
        {
            const int around = 64;
            var shape = new Shape();
            foreach (float[] step in steps)
                for (int i = 0; i < around; i++)
                {
                    float angle = -i * 2f * Mathf.PI / around, across = Mathf.Cos(angle), along = Mathf.Sin(angle), round = 2f / step[4];
                    var point = new Vector3(step[0] + step[1] * Mathf.Sign(across) * Mathf.Pow(Mathf.Abs(across), round), step[3], 0.4f + step[2] * Mathf.Sign(along) * Mathf.Pow(Mathf.Abs(along), round));
                    shape.Point(point, new Vector2(point.x, point.z + point.y) * 0.9f);
                }
            shape.Ring(around, steps.Length - 1, 0);
            return shape.ToMesh("Tub");
        }

        public static void BuildBath(Transform look, Transform spots)
        {
            float middle = (BathWest + BathEast) / 2f;
            Transform tub = At("Tub", look, middle, InSide - 0.02f, 180f);
            Put("Outside", tub, Box(new Vector3(2.55f, 0.54f, 0.05f), 0.004f, 270, 0.9f), White, new Vector3(0f, 0f, 0.77f));
            Material enamel = Surface("Tub Enamel", "Enamel", new Color(0.93f, 0.91f, 0.84f), 0.6f), grime = Plain("Tub Ring", new Color(0.60f, 0.54f, 0.41f), 0.35f), hole = Plain("Drain Hole", new Color(0.03f, 0.03f, 0.03f), 0.1f);
            Put("Basin", tub, Tub(TubShape), enamel, Vector3.zero);
            Put("Ring of grime", tub, Tub(new[] { AtHeight(0.345f, 0.004f), AtHeight(0.32f, 0.004f) }), grime, Vector3.zero); // that's how full Jay fills it
            Put("Drain", tub, Turned(new[] { new Vector2(0.045f, 0f), new Vector2(0.04f, 0.006f), new Vector2(0.026f, 0.006f) }, 18, 0f, 275), Steel, new Vector3(0.6f, 0.133f, 0.4f));
            Put("Drain hole", tub, Turned(new[] { new Vector2(0.027f, 0f), new Vector2(0f, 0.001f) }, 14, 0f, 276), hole, new Vector3(0.6f, 0.135f, 0.4f));
            Put("Overflow", tub, Turned(new[] { new Vector2(0.036f, 0f), new Vector2(0.03f, 0.012f), new Vector2(0f, 0.014f) }, 18, 0f, 277), Steel, new Vector3(0.927f, 0.43f, 0.4f), new Vector3(0f, 0f, 84f));
            Put("Tap", tub, Cable(new[] { new Vector3(1.1f, 0.53f, 0.4f), new Vector3(1.1f, 0.7f, 0.4f), new Vector3(1.05f, 0.75f, 0.4f), new Vector3(0.92f, 0.75f, 0.4f), new Vector3(0.88f, 0.69f, 0.4f) }, 0.02f), Steel, Vector3.zero);
            foreach (float side in new[] { 0.27f, 0.53f }) Put("Tap handle", tub, Turned(new[] { new Vector2(0.014f, 0f), new Vector2(0.014f, 0.05f), new Vector2(0.036f, 0.055f), new Vector2(0.03f, 0.085f), new Vector2(0f, 0.09f) }, 8, 0f, 278), Steel, new Vector3(1.1f, 0.55f, side));
            Put("Soap", tub, Cushion(new Vector3(0.09f, 0.03f, 0.06f), 3f, 0f, 279, 1f), Plain("Soap", new Color(0.62f, 0.70f, 0.50f), 0.5f), new Vector3(0.45f, 0.552f, 0.72f), new Vector3(0f, 14f, 0f));
            Bar("Curtain rail", tub, Steel, new Vector3(-1.29f, 2.0f, 0.82f), new Vector3(1.29f, 2.0f, 0.82f), 0.012f);
            Curtain("Shower curtain", tub, Surface("Shower Curtain", "Cloth", new Color(0.55f, 0.66f, 0.62f), 0.3f), new Vector3(-0.8f, 2.0f, 0.82f), 0.85f, 1.65f, 274);
            Block("Tub block", tub, new Vector3(0f, 0.3f, 0.4f), new Vector3(2.6f, 0.6f, 0.86f));

            Transform toilet = At("Toilet", look, BathWest, 4.5f, 90f);
            Put("Tank", toilet, Box(new Vector3(0.44f, 0.36f, 0.18f), 0.006f, 280, 0.9f), White, new Vector3(0f, 0.42f, 0.1f));
            Put("Lid", toilet, Box(new Vector3(0.47f, 0.03f, 0.21f), 0.004f, 281, 0.9f), White, new Vector3(0f, 0.78f, 0.1f));
            Put("Bowl", toilet, Turned(new[] { new Vector2(0.13f, 0f), new Vector2(0.11f, 0.14f), new Vector2(0.2f, 0.36f), new Vector2(0.21f, 0.4f), new Vector2(0f, 0.4f) }, 20, 0.01f, 282), White, new Vector3(0f, 0f, 0.4f));
            Put("Seat", toilet, Turned(new[] { new Vector2(0.21f, 0f), new Vector2(0.21f, 0.025f), new Vector2(0f, 0.03f) }, 20, 0f, 283), Dark, new Vector3(0f, 0.4f, 0.4f));
            Block("Toilet block", toilet, new Vector3(0f, 0.4f, 0.32f), new Vector3(0.46f, 0.8f, 0.62f));

            Transform sink = At("Sink", look, BathEast, 4.2f, -90f);
            Put("Foot", sink, Turned(new[] { new Vector2(0.11f, 0f), new Vector2(0.07f, 0.1f), new Vector2(0.08f, 0.72f), new Vector2(0f, 0.72f) }, 14, 0f, 284), White, new Vector3(0f, 0f, 0.2f));
            Put("Basin", sink, Cushion(new Vector3(0.56f, 0.2f, 0.44f), 3f, 0f, 1, 0.9f), White, new Vector3(0f, 0.68f, 0.23f));
            Put("Drain", sink, Turned(new[] { new Vector2(0.16f, 0f), new Vector2(0f, 0.003f) }, 18, 0f, 1), Surface("Tub Inside", "Enamel", new Color(0.55f, 0.52f, 0.44f), 0.6f), new Vector3(0f, 0.88f, 0.24f));
            Put("Tap", sink, Cable(new[] { new Vector3(0f, 0.86f, 0.06f), new Vector3(0f, 0.98f, 0.07f), new Vector3(0f, 0.97f, 0.17f) }, 0.013f), Steel, Vector3.zero);
            Block("Sink block", sink, new Vector3(0f, 0.45f, 0.23f), new Vector3(0.56f, 0.9f, 0.46f));
            Put("Cabinet", sink, Box(new Vector3(0.55f, 0.7f, 0.12f), 0.004f, 286, 0.8f), White, new Vector3(0f, 1.25f, 0.06f));
            Put("Mirror", sink, Sheet(0.49f, 0.62f, 0f, Whole), Plain("Old Mirror", new Color(0.42f, 0.46f, 0.50f), 0.95f, 0.9f), new Vector3(0f, 1.6f, 0.124f), new Vector3(0f, 180f, 0f));
            Words(spots, "mirror", "look in the mirror", new Vector3(BathEast - 0.1f, Floor + 1.6f, 4.2f), new Vector3(0.4f, 0.7f, 0.6f));

            Transform washer = At("Washing machine", look, BathWest, 2.9f, 90f);
            Put("Body", washer, Box(new Vector3(0.62f, 0.88f, 0.6f), 0.006f, 290, 0.9f), White, new Vector3(0f, 0f, 0.31f), default, true);
            Put("Door", washer, Turned(new[] { new Vector2(0.2f, 0f), new Vector2(0.19f, 0.03f), new Vector2(0.14f, 0.04f), new Vector2(0f, 0.02f) }, 22, 0f, 291), Steel, new Vector3(0f, 0.44f, 0.61f), new Vector3(90f, 0f, 0f));
            Put("Towels", washer, Cushion(new Vector3(0.42f, 0.2f, 0.34f), 3f, 0.08f, 292, 0.6f), Surface("Towel", "Cloth", new Color(0.62f, 0.30f, 0.26f), 0.05f), new Vector3(0f, 0.88f, 0.3f));
            Jubilation.BareBulb(look, new Vector3(middle, Floor + 2.35f, 3.6f), Floor + Height, new Color(0.96f, 0.95f, 0.80f), 1.5f, 6f);
        }

        // ---------- Jay's room ----------

        public static void BuildJays(Transform look, Transform spots)
        {
            Material cover = Surface("Jay Blanket", "Cloth", new Color(0.20f, 0.13f, 0.30f), 0.12f);
            Bed(At("Jay's bed", look, InBack + 1.05f, JaysBack.middle, 90f), 1.6f, 2.05f, cover, 300);
            foreach (float side in new[] { -1.15f, 1.15f }) Cabinet(At("Bedside table", look, InBack, JaysBack.middle + side, 90f), new Vector3(0.45f, 0.5f, 0.4f), 1, Dark, 310);
            TableLamp(At("Bedside lamp", look, InBack + 0.22f, JaysBack.middle - 1.15f, 90f, 0.5f), new Color(1f, 0.66f, 0.38f), 1.6f, 7f);
            Framed("Photo_Porch", look, 0.24f, new Vector3(InBack + 0.3f, Floor + 0.63f, JaysBack.middle + 1.15f), -90f);
            Words(spots, "jays photo", "look at the photo", new Vector3(InBack + 0.3f, Floor + 0.65f, JaysBack.middle + 1.15f), new Vector3(0.5f, 0.5f, 0.5f));

            // A bowling bag next to the bed. He never bowls on Tuesdays.
            Transform bag = At("Bowling bag", look, -41.6f, 5.35f, 25f);
            Put("Bag", bag, Cushion(new Vector3(0.42f, 0.3f, 0.26f), 3f, 0.04f, 320, 0.4f), Surface("Bowling Bag", "Cloth", new Color(0.13f, 0.12f, 0.14f), 0.4f), Vector3.zero, default, true);
            Put("Handles", bag, Cable(new[] { new Vector3(-0.12f, 0.27f, 0f), new Vector3(-0.08f, 0.4f, 0f), new Vector3(0.08f, 0.4f, 0f), new Vector3(0.12f, 0.27f, 0f) }, 0.012f), Black, Vector3.zero);
            Words(spots, "bowling bag", "pick up the bowling bag", new Vector3(-41.6f, Floor + 0.2f, 5.35f), new Vector3(0.6f, 0.5f, 0.6f));

            Transform wardrobe = At("Wardrobe", look, -38.85f, InSide, 180f);
            Cabinet(wardrobe, new Vector3(1.4f, 2.05f, 0.58f), 2, Dark, 325);
            Transform dresser = At("Jay's dresser", look, JaysEast, 3.6f, -90f);
            Drawers(dresser, new Vector3(1.1f, 0.85f, 0.45f), 3, Dark, 330);
            Framed("Photo_Lanes", look, 0.4f, new Vector3(JaysEast - 0.002f, Floor + 1.5f, 3.6f), 90f, -1.5f);
            for (int i = 0; i < 3; i++) Put("Bottle", dresser, Turned(new[] { new Vector2(0.03f, 0f), new Vector2(0.032f, 0.08f), new Vector2(0.01f, 0.1f), new Vector2(0.012f, 0.13f), new Vector2(0f, 0.13f) }, 12, 0f, 336 + i), Plain("Amber Glass", new Color(0.55f, 0.26f, 0.05f), 0.85f), new Vector3(0.2f + i * 0.1f, 0.85f, 0.2f + 0.05f * (i % 2)));

            // The safe, wearing a tablecloth and a plant so nobody notices.
            Transform safe = At("Safe", look, InBack + 0.02f, 1.62f, 90f);
            Put("Body", safe, Box(new Vector3(0.62f, 0.72f, 0.55f), 0.004f, 340, 0.8f), Plain("Safe", new Color(0.16f, 0.19f, 0.18f), 0.45f, 0.5f), new Vector3(0f, 0f, 0.3f), default, true);
            Put("Door", safe, Box(new Vector3(0.52f, 0.58f, 0.03f), 0.002f, 341, 0.8f), Plain("Safe", new Color(0.16f, 0.19f, 0.18f), 0.45f, 0.5f), new Vector3(0f, 0.06f, 0.585f));
            Put("Dial", safe, Turned(new[] { new Vector2(0.055f, 0f), new Vector2(0.045f, 0.03f), new Vector2(0f, 0.03f) }, 18, 0f, 1), Steel, new Vector3(-0.08f, 0.38f, 0.61f), new Vector3(90f, 0f, 0f));
            Bar("Handle", safe, Steel, new Vector3(0.12f, 0.31f, 0.64f), new Vector3(0.12f, 0.45f, 0.64f), 0.012f);
            Put("Tablecloth", safe, Cushion(new Vector3(0.7f, 0.1f, 0.64f), 5f, 0.05f, 343, 0.5f), White, new Vector3(0f, 0.68f, 0.3f));
            Put("Flowerpot", safe, Turned(new[] { new Vector2(0.06f, 0f), new Vector2(0.085f, 0.13f), new Vector2(0.075f, 0.13f), new Vector2(0f, 0.11f) }, 14, 0.02f, 344), Plain("Clay", new Color(0.52f, 0.25f, 0.15f), 0.1f), new Vector3(0f, 0.77f, 0.3f));
            for (int i = 0; i < 6; i++) Put("Leaf", safe, Cable(new[] { new Vector3(0f, 0.88f, 0.3f), new Vector3(0.06f * Mathf.Cos(i), 1.02f, 0.3f + 0.06f * Mathf.Sin(i)), new Vector3(0.17f * Mathf.Cos(i), 1.04f, 0.3f + 0.17f * Mathf.Sin(i)) }, 0.012f), Plain("Plant", new Color(0.16f, 0.30f, 0.12f), 0.3f), Vector3.zero);
            Words(spots, "safe", "try the safe", new Vector3(InBack + 0.4f, Floor + 0.45f, 1.62f), new Vector3(0.7f, 0.9f, 0.7f));

            Transform rug = Pin("Rug", look, 1.5f, 2.2f, new Vector3(-40.3f, Floor + 0.012f, 3.7f), 0f);
            rug.localRotation = Quaternion.Euler(90f, -5f, 0f);
            Material curtain = Surface("Jay Curtain", "Cloth", new Color(0.34f, 0.10f, 0.12f), 0.08f);
            Curtains(look, new Vector3(InBack, Floor + 2.22f, JaysBack.middle), 90f, JaysBack.width, 1.25f, curtain, 350, 0.5f);
            Curtains(look, new Vector3(JaysSide.middle, Floor + 2.22f, InSide), 180f, JaysSide.width, 1.4f, curtain, 356, 0.4f);
            Lamp("Jay's light", look, new Vector3(-39.6f, Floor + 2.3f, 3.6f), new Color(1f, 0.62f, 0.45f), 1.15f, 7f);
        }
    }
}
