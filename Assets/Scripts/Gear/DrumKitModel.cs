using System;
using UnityEngine;

namespace Shredmancer.Gear
{
    // A drum kit you can see. Its origin is on the floor under its middle and the bass drums face +Z,
    // so the drummer sits at the back and looks along +Z too. Every place below is in the kit's own space.
    public class DrumKitModel : MonoBehaviour
    {
        [Serializable]
        public class Pedal
        {
            public Vector3 foot;     // where the ankle goes
            public Transform beater; // turns around the bottom of its rod
        }

        public Vector3 seat;             // the middle of the top of the seat
        public Vector3 snare, ride;      // where the sticks hit
        public Pedal[] pedals;           // 0 = left, 1 = right

        const float BeaterAway = -48f, BeaterHit = 14f;

        // away: 0 = the beater touches the drum, 1 = pulled all the way back.
        public void MoveBeater(int pedal, float away) =>
            pedals[pedal].beater.localRotation = Quaternion.Euler(Mathf.Lerp(BeaterHit, BeaterAway, away), 0f, 0f);
    }
}
