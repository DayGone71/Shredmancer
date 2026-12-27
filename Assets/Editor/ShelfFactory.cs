using System;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;
using static Shredmancer.EditorTools.PracticeRoomMeshes;
using static Shredmancer.EditorTools.VenueKit;

namespace Shredmancer.EditorTools
{
    // Empty shelves, racks and tables, for any shop, bar or bedroom. Each comes back as a Storage that knows
    // where things can stand; fill it with whatever that place sells (Jubilation's goods are in StoreGoods).
    public class Storage
    {
        public class Row
        {
            public Vector3 middle;   // on top of the board, in the storage's own space
            public float width, depth;
            public float turn;       // which way the front of this row faces: 0 = +Z, 180 = -Z
        }

        public Transform root;
        public Row[] rows;

        // Puts this many things next to each other, all facing the customer.
        public void Fill(int row, int count, Action<Transform, int> thing, float from = 0f, float to = 1f)
        {
            Row board = rows[row];
            Transform line = Group("Row", root, board.middle, board.turn);
            for (int i = 0; i < count; i++)
            {
                // From left to right, as you look at it.
                float share = Mathf.Lerp(from, to, (i + 0.5f) / count);
                thing(Group("Item", line, new Vector3((0.5f - share) * board.width, 0f, 0f)), i);
            }
        }
    }

    public static class ShelfFactory
    {
        static Material Dark => Surface("Dark Wood", "WoodDark", Color.white, 0.3f);
        static Material Pale => Surface("Pale Wood", "WoodPale", Color.white, 0.15f);
        static Material Steel => Plain("Steel", new Color(0.55f, 0.55f, 0.57f), 0.6f, 0.7f);
        static Material Paint => Surface("Shelf Paint", "Enamel", new Color(0.36f, 0.39f, 0.24f), 0.35f);

        // Boards on brackets. The place is on the floor against the wall, and its +Z points into the room.
        public static Storage Wall(Transform parent, Vector3 place, float turn, float width, float lowest, int boards, float gap = 0.42f, float depth = 0.28f)
        {
            var storage = new Storage { root = Group("Wall shelves", parent, place, turn), rows = new Storage.Row[boards] };
            for (int i = 0; i < boards; i++)
            {
                float y = lowest + i * gap;
                Put("Board", storage.root, Box(new Vector3(width, 0.03f, depth), 0f, 720 + i, 0.8f), Pale, new Vector3(0f, y - 0.03f, depth / 2f));
                foreach (float side in new[] { -0.4f, 0.4f })
                {
                    Bar("Bracket", storage.root, Steel, new Vector3(side * width, y - 0.035f, 0.01f), new Vector3(side * width, y - 0.035f, depth * 0.85f), 0.008f);
                    Bar("Bracket", storage.root, Steel, new Vector3(side * width, y - 0.2f, 0.01f), new Vector3(side * width, y - 0.035f, depth * 0.7f), 0.006f);
                }
                storage.rows[i] = new Storage.Row { middle = new Vector3(0f, y, depth / 2f), width = width - 0.08f, depth = depth };
            }
            return storage;
        }

        // Stands free, with goods on both sides. Rows go from the bottom up: first the +Z side, then the -Z side.
        public static Storage Standing(Transform parent, Vector3 place, float turn, float width, int boards = 3, float height = 1.42f, float depth = 0.34f)
        {
            var storage = new Storage { root = Group("Standing shelves", parent, place, turn), rows = new Storage.Row[boards * 2] };
            Transform root = storage.root;
            Put("Plinth", root, Box(new Vector3(width, 0.12f, depth * 2f + 0.04f), 0f, 730, 0.8f), Paint, Vector3.zero);
            Put("Back", root, Box(new Vector3(width, height - 0.12f, 0.03f), 0f, 731, 0.8f), Paint, new Vector3(0f, 0.12f, 0f));
            Put("Top", root, Box(new Vector3(width + 0.05f, 0.05f, 0.12f), 0f, 732, 0.8f), Dark, new Vector3(0f, height, 0f));
            foreach (float end in new[] { -1f, 1f })
                Put("End", root, Box(new Vector3(0.035f, height, depth * 1.1f), 0f, 733, 0.8f), Dark, new Vector3(end * width / 2f, 0f, 0f));
            float gap = (height - 0.2f) / boards;
            for (int side = 0; side < 2; side++)
            for (int i = 0; i < boards; i++)
            {
                float way = side == 0 ? 1f : -1f, deep = i == 0 ? depth : depth * 0.85f, y = 0.15f + i * gap;
                var middle = new Vector3(0f, y, way * (deep / 2f + 0.015f));
                Put("Board", root, Box(new Vector3(width - 0.03f, 0.028f, deep), 0f, 734 + i, 0.8f), Pale, middle + Vector3.down * 0.028f);
                Bar("Lip", root, Steel, new Vector3(-width / 2f + 0.03f, y + 0.012f, way * (deep + 0.02f)), new Vector3(width / 2f - 0.03f, y + 0.012f, way * (deep + 0.02f)), 0.006f);
                storage.rows[side * boards + i] = new Storage.Row { middle = middle, width = width - 0.12f, depth = deep, turn = side == 0 ? 0f : 180f };
            }
            Block("Shelf block", root, new Vector3(0f, height / 2f, 0f), new Vector3(width + 0.05f, height, depth * 2f + 0.06f));
            return storage;
        }

        // One rail to hang things on. The row is the rail itself, so things hang down from it.
        public static Storage Rail(Transform parent, Vector3 place, float turn, float width, float height = 1.5f)
        {
            var storage = new Storage { root = Group("Clothes rail", parent, place, turn) };
            Transform root = storage.root;
            Bar("Rail", root, Steel, new Vector3(-width / 2f, height, 0f), new Vector3(width / 2f, height, 0f), 0.014f);
            foreach (float end in new[] { -1f, 1f })
            {
                float x = end * width / 2f;
                Bar("Post", root, Steel, new Vector3(x, 0.06f, 0f), new Vector3(x, height, 0f), 0.014f);
                Bar("Foot", root, Steel, new Vector3(x, 0.06f, -0.26f), new Vector3(x, 0.06f, 0.26f), 0.014f);
                foreach (float z in new[] { -0.24f, 0.24f }) Put("Wheel", root, Cushion(Vector3.one * 0.055f, 1f, 0f, 1, 1f), Plain("Black Plastic", new Color(0.06f, 0.06f, 0.065f), 0.45f), new Vector3(x, 0f, z));
            }
            Block("Rail block", root, new Vector3(0f, height / 2f, 0f), new Vector3(width + 0.1f, height, 0.5f));
            storage.rows = new[] { new Storage.Row { middle = new Vector3(0f, height, 0f), width = width - 0.16f, depth = 0.5f } };
            return storage;
        }

        // Four legs and a top. drawers: a deep front, like a desk.
        public static Storage Table(Transform parent, Vector3 place, float turn, Vector3 size, bool drawers = false)
        {
            var storage = new Storage { root = Group("Table", parent, place, turn) };
            Transform root = storage.root;
            Put("Top", root, Box(new Vector3(size.x, 0.05f, size.z), 0.002f, 740, 0.8f), Pale, new Vector3(0f, size.y - 0.05f, 0f));
            foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
                Put("Leg", root, Box(new Vector3(0.07f, size.y - 0.05f, 0.07f), 0.002f, 741, 0.6f), Dark, new Vector3(x * (size.x / 2f - 0.07f), 0f, z * (size.z / 2f - 0.07f)));
            Put("Apron", root, Box(new Vector3(size.x - 0.16f, drawers ? 0.2f : 0.1f, size.z - 0.16f), 0f, 742, 0.8f), Dark, new Vector3(0f, size.y - (drawers ? 0.25f : 0.15f), 0f));
            Block("Table block", root, new Vector3(0f, size.y / 2f, 0f), size);
            storage.rows = new[] { new Storage.Row { middle = new Vector3(0f, size.y, 0f), width = size.x - 0.1f, depth = size.z } };
            return storage;
        }
    }
}
