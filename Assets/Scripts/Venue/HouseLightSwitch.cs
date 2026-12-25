using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Venue
{
    // Press E to turn the house lights on or off. There can be as many of these as you like.
    public class HouseLightSwitch : RoomSpot
    {
        public HouseLights house;
        public Transform lever;
        public float leverAngle = 32f; // up is on

        void Update()
        {
            prompt = house.on ? "turn the house lights off" : "turn the house lights on";
            lever.localRotation = Quaternion.Euler(house.on ? -leverAngle : leverAngle, 0f, 0f);
        }

        public override void Use(RoomPlayer player) => house.Toggle();
    }
}
