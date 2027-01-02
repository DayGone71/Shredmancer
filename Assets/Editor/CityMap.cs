using System;
using System.Collections.Generic;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;

namespace Shredmancer.EditorTools
{
    // Where every place in the city stands. To move a place, change its line here and create the Street scene again.
    //
    // A place is a piece that doesn't know where it is:
    //  - It measures from its own anchor: the middle of its front edge, at pavement height. It faces its own -Z.
    //  - Nothing of it sticks out of its footprint (wide along the front, deep behind it).
    //  - The ways in are markers with a name of their own. Scripts find those by name, never by where they are.
    // The streets between the pieces are in CityStreets. They know the map, so they change when it does.
    public static class CityMap
    {
        public class Piece
        {
            public string name;
            public float x, z, turn;         // the anchor, and which way it's turned: 0 faces south, 90 west, 180 north, 270 east
            public float wide, deep;
            public bool onBlock;             // part of 28th Street, which is hidden while you're in the back of Jay's house
            public Action<Transform, Transform> build; // the piece, and where its markers and spots go. Null: room that's kept free

            // The ground it stands on, in the city's metres.
            public Rect Ground
            {
                get
                {
                    Quaternion way = Quaternion.Euler(0f, turn, 0f);
                    Vector3 a = way * new Vector3(-wide / 2f, 0f, 0f), b = way * new Vector3(wide / 2f, 0f, deep);
                    return Rect.MinMaxRect(x + Mathf.Min(a.x, b.x), z + Mathf.Min(a.z, b.z), x + Mathf.Max(a.x, b.x), z + Mathf.Max(a.z, b.z));
                }
            }
        }

        const float Front = StreetSetup.Front;

        public static readonly Piece[] All =
        {
            // 28th Street, a closed row of fronts
            new Piece { name = "Jacob's Laundry", x = 0f, z = Front, wide = 13f, deep = 8f, onBlock = true, build = StreetSetup.BuildLaundry },
            new Piece { name = "Minotaur's Maze", x = 13.5f, z = Front, wide = 14f, deep = 8f, onBlock = true, build = StreetSetup.BuildHall },
            new Piece { name = "Home", x = StreetSetup.HomeX, z = -Front, turn = 180f, wide = 12f, deep = 8f, onBlock = true, build = StreetSetup.BuildHome },
            new Piece { name = "Music store", x = -13f, z = -Front, turn = 180f, wide = 13f, deep = 8f, onBlock = true, build = StreetSetup.BuildStore },
            new Piece { name = "Empty shop", x = 14f, z = -Front, turn = 180f, wide = 12f, deep = 8f, onBlock = true, build = StreetSetup.BuildEmptyShop }, // kept for the Barbershop

            // Around Bethel Avenue and 29th Street, buildings that stand by themselves
            new Piece { name = "The Lion's Den", x = -12.7f, z = 33.8f, wide = 13.6f, deep = 18f, build = LionsDen.Build },
            new Piece { name = "Coffee Shop", x = -7.6f, z = 18.6f, turn = 90f, wide = 8f, deep = 10.7f, build = CoffeeCorner.Build },
            new Piece { name = "Animal Kingdom", x = 10.55f, z = 33.8f, wide = 32.9f, deep = 26f, build = AnimalKingdom.Build },
            new Piece { name = "Empty lot", x = 11.8f, z = 22.6f, turn = 180f, wide = 17.4f, deep = 9f, build = EmptyLot.Build }, // kept for the gym

            // Behind 28th Street, through the alley between the music store and your building
            new Piece { name = "Bowling lot", x = 0.5f, z = -13.6f, turn = 180f, wide = 40f, deep = 20f, build = BowlingLot.Build }, // kept for the bowling alley

            // Past the west end of 29th Street, in the field behind Jay's fence.
            new Piece { name = "Storage units", x = -19.5f, z = 30f, turn = 270f, wide = 24f, deep = 28f, build = StorageYard.Build },
        };

        // block: what's hidden with 28th Street. open: what's always there.
        public static void Build(Transform block, Transform open, Transform spots)
        {
            foreach (string clash in Clashes()) Debug.LogWarning("[City] " + clash);
            foreach (Piece piece in All)
            {
                if (piece.build == null) continue;
                Transform at = Group(piece.name, piece.onBlock ? block : open, new Vector3(piece.x, StreetSetup.Step, piece.z), piece.turn);
                piece.build(at, spots);
                SceneMerger.Merge(at); // one light is worth many small things, so glue everything together that stands still
            }
        }

        // How far a point is from the nearest piece out in the field, past the west end of the streets. The ground is flat under those.
        public static float AwayInField(float x, float z)
        {
            float nearest = float.MaxValue;
            foreach (Piece piece in All)
            {
                Rect at = piece.Ground;
                if (piece.onBlock || at.xMax > StreetSetup.West + 0.1f) continue;
                float dx = Mathf.Max(0f, at.xMin - x, x - at.xMax), dz = Mathf.Max(0f, at.yMin - z, z - at.yMax);
                nearest = Mathf.Min(nearest, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return nearest;
        }

        // Pieces that stand on each other's ground.
        public static IEnumerable<string> Clashes()
        {
            const float Slack = 0.02f; // neighbours may touch
            for (int i = 0; i < All.Length; i++)
            for (int j = i + 1; j < All.Length; j++)
            {
                Rect a = All[i].Ground, b = All[j].Ground;
                if (Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > Slack && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > Slack)
                    yield return $"{All[i].name} and {All[j].name} stand on the same ground. Move one of them in CityMap.";
            }
        }
    }
}
