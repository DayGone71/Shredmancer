using Shredmancer.Characters;
using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Hustle
{
    // Somebody to talk to who has a body.
    public abstract class PersonSpot : RoomSpot
    {
        const float TuckedIn = 0.12f; // feet closer to the seat than usual, because there may be a table

        public WindmillBody body;

        public string Marker { get; private set; } // where Days/Routines put them, or null if they never moved

        // Puts them somewhere else, together with the box you look at.
        // seat: how high the marker is above the ground if it's the top of a seat. 0: their feet, with a wall behind them.
        public void MoveTo(Transform marker, float seat)
        {
            Marker = marker.gameObject.name;
            float floor = marker.position.y - seat;
            if (seat > 0f)
            {
                Lounger lounger = Lounger.Sit(body, marker, floor);
                for (int i = 0; i < 2; i++) lounger.ankles[i].z -= TuckedIn;
                lounger.Pose(0f);
            }
            else Lounger.LeanOnWall(body, marker);
            boxCentre = Vector3.zero;
            boxSize = seat > 0f ? new Vector3(1.1f, 1.5f, 1.1f) : new Vector3(1f, 2.4f, 1f);
            Vector3 middle = marker.position + marker.forward * 0.1f;
            middle.y = floor + boxSize.y / 2f;
            transform.position = middle;
        }
    }
}
