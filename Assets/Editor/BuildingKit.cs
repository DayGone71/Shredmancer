using System.Collections.Generic;
using Shredmancer.Room;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;

namespace Shredmancer.EditorTools
{
    // Rooms with doorways: walls, floors, frames and stairs, for buildings with more than one room.
    // Everything here is straight along X or Z.
    public static class BuildingKit
    {
        // An opening in a wall. The middle is measured along the wall, in the world's X or Z.
        public class Gap
        {
            public readonly float middle, width, top;
            public readonly float bottom; // 0 = a doorway, higher = a window. You can see through it but not climb out.

            public Gap(float middle, float width = 1.1f, float top = 2.2f, float bottom = 0f)
            {
                this.middle = middle;
                this.width = width;
                this.top = top;
                this.bottom = bottom;
            }
        }

        const float Thick = 0.1f; // every room has its own side of the wall

        // One side of a wall, from corner to corner, seen from the side where "inside" is. The picture is pictureHeight tall.
        // skirting: a wooden board along the floor.
        public static void Wall(Transform parent, Vector3 from, Vector3 to, Vector3 inside, float height, Material material, float pictureHeight, bool skirting, params Gap[] gaps)
        {
            bool alongX = Mathf.Abs(to.x - from.x) > Mathf.Abs(to.z - from.z);
            float low = alongX ? Mathf.Min(from.x, to.x) : Mathf.Min(from.z, to.z), high = alongX ? Mathf.Max(from.x, to.x) : Mathf.Max(from.z, to.z);
            Vector3 outward = alongX ? new Vector3(0f, 0f, Mathf.Sign(from.z - inside.z)) : new Vector3(Mathf.Sign(from.x - inside.x), 0f, 0f);
            Vector3 right = Vector3.Cross(Vector3.up, outward); // seen from inside
            bool flipped = (alongX ? right.x : right.z) < 0f;

            var openings = new List<Gap>(gaps);
            openings.Sort((a, b) => a.middle.CompareTo(b.middle));
            float at = low;
            foreach (Gap gap in openings)
            {
                Piece(at, gap.middle - gap.width / 2f, 0f, height, true);
                Piece(gap.middle - gap.width / 2f, gap.middle + gap.width / 2f, gap.top, height, false);
                if (gap.bottom > 0f)
                {
                    Piece(gap.middle - gap.width / 2f, gap.middle + gap.width / 2f, 0f, gap.bottom, true);
                    Vector3 hole = alongX ? new Vector3(gap.middle, 0f, from.z) : new Vector3(from.x, 0f, gap.middle);
                    float tall = gap.top - gap.bottom;
                    WallBlock("Window block", parent, hole + Vector3.up * (from.y + gap.bottom + tall / 2f) + outward * Thick / 2f, alongX ? new Vector3(gap.width, tall, Thick) : new Vector3(Thick, tall, gap.width));
                }
                at = gap.middle + gap.width / 2f;
            }
            Piece(at, high, 0f, height, true);

            void Piece(float start, float end, float bottom, float top, bool onFloor)
            {
                float wide = end - start, tall = top - bottom;
                if (wide < 0.01f || tall < 0.01f) return;
                float middle = (start + end) / 2f;
                Vector3 place = alongX ? new Vector3(middle, 0f, from.z) : new Vector3(from.x, 0f, middle);
                place.y = from.y;
                float left = flipped ? high - end : start - low;
                var image = new Rect(left / pictureHeight, bottom / pictureHeight, wide / pictureHeight, tall / pictureHeight);
                Transform sheet = Put("Wall", parent, Sheet(wide, tall, 0f, image), material, place + Vector3.up * (bottom + top) / 2f);
                sheet.localRotation = Quaternion.LookRotation(outward);
                VenueSetup.Closed(sheet);
                WallBlock("Wall block", parent, place + Vector3.up * (bottom + top) / 2f + outward * Thick / 2f, alongX ? new Vector3(wide, tall, Thick) : new Vector3(Thick, tall, wide));
                if (skirting && onFloor)
                    Put("Skirting", parent, Box(new Vector3(wide, 0.14f, 0.03f), 0f, 1, 0.6f), Wood, place - outward * 0.012f, new Vector3(0f, alongX ? 0f : 90f, 0f));
            }
        }

        // What you bump into. On a layer of its own, so nobody can press E on something behind it.
        static void WallBlock(string name, Transform parent, Vector3 position, Vector3 size)
        {
            Block(name, parent, position, size);
            parent.GetChild(parent.childCount - 1).gameObject.layer = RoomPlayer.WallLayer;
        }

        static Material Wood => Surface("Dark Wood", "WoodDark", Color.white, 0.3f);

        // up: true = a floor, false = a ceiling. tile = metres per picture.
        public static void Slab(string name, Transform parent, float west, float east, float south, float north, float y, Material material, float tile, bool up)
        {
            float wide = east - west, deep = north - south;
            var middle = new Vector3((west + east) / 2f, y, (south + north) / 2f);
            VenueSetup.Closed(Put(name, parent, Sheet(wide, deep, 0f, VenueSetup.Tiles(wide, deep, tile)), material, middle, new Vector3(up ? 90f : -90f, 0f, 0f)));
            Block(name + " block", parent, middle + Vector3.up * (up ? -0.1f : 0.1f), new Vector3(wide, 0.2f, deep));
        }

        // The wood around an opening, as deep as the wall between two rooms.
        public static void DoorFrame(Transform parent, Vector3 floor, bool alongX, Gap gap, float deep = 0.26f)
        {
            Transform frame = Group("Door frame", parent, floor, alongX ? 0f : 90f);
            foreach (float side in new[] { -1f, 1f })
                Put("Post", frame, Box(new Vector3(0.09f, gap.top, deep), 0f, 970, 0.6f), Wood, new Vector3(side * (gap.width / 2f + 0.02f), 0f, 0f));
            Put("Lintel", frame, Box(new Vector3(gap.width + 0.13f, 0.1f, deep), 0f, 971, 0.6f), Wood, new Vector3(0f, gap.top, 0f));
            Put("Threshold", frame, Box(new Vector3(gap.width, 0.012f, deep), 0f, 972, 0.6f), Wood, Vector3.zero);
            Block("Threshold block", frame, new Vector3(0f, -0.1f, 0f), new Vector3(gap.width + 0.2f, 0.2f, deep));
        }

        // Stairs that go towards +Z from the point, up or down. What you walk on is a smooth ramp.
        public static void Stairs(Transform parent, Vector3 start, float width, int steps, float rise, float run, Material wood)
        {
            Transform stairs = Group("Stairs", parent, start);
            bool up = rise > 0f;
            float each = rise / steps, going = run / steps;
            for (int i = 0; i < steps; i++)
            {
                float top = each * (i + 1);
                Put("Step", stairs, Box(new Vector3(width, Mathf.Abs(each) + 0.05f, going + 0.03f), 0f, 700 + i, 0.8f), wood, new Vector3(0f, top - Mathf.Abs(each) - 0.05f, (i + 0.5f) * going));
            }
            // Along the noses of the steps.
            Vector3 low = up ? new Vector3(0f, 0f, -going) : Vector3.zero, high = up ? new Vector3(0f, rise, run - going) : new Vector3(0f, rise, run);
            Vector3 slope = high - low;
            var ramp = new GameObject("Ramp").AddComponent<BoxCollider>();
            ramp.transform.SetParent(stairs, false);
            ramp.transform.localRotation = Quaternion.LookRotation(slope);
            ramp.transform.localPosition = (low + high) / 2f + ramp.transform.localRotation * Vector3.down * 0.1f;
            ramp.size = new Vector3(width, 0.2f, slope.magnitude);
            if (up) Block("Top step", stairs, new Vector3(0f, rise - 0.1f, run - going / 2f), new Vector3(width, 0.2f, going + 0.02f));
        }
    }
}
