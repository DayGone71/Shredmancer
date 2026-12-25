using Shredmancer.Gear;
using UnityEngine;

namespace Shredmancer.Characters
{
    // A character who sits at a drum kit. It sits still until something calls Pose with a beat.
    // The beat it knows is a plain fast metal one: ride on the 8ths, snare on 2 and 4, feet taking turns.
    public class Drummer : MonoBehaviour
    {
        public WindmillBody body;
        public DrumKitModel kit;
        public Transform[] sticks; // 0 = left
        public float lean = 10f;
        public float headbang = 16f;
        public int beatsPerNod = 2;

        const float StickLength = 0.40f, Held = 0.31f; // the hand is this far from the tip
        const float HipHeight = 0.12f;                 // hips above the seat

        // beat counts quarter notes. groove: 0 = waiting with one stick in the air, 1 = playing.
        public void Pose(float beat, float groove)
        {
            float size = body.transform.localScale.x;
            body.transform.localPosition = kit.seat + Vector3.up * (HipHeight - (0.84f + body.rise) * size);

            float down = 0.5f + 0.5f * Mathf.Cos(beat * 2f * Mathf.PI / beatsPerNod); // 1 on the beat
            body.hips.localRotation = Quaternion.Euler(lean + 5f * groove * down, 0f, 0f);
            body.neck.localRotation = Quaternion.Euler(-4f + headbang * groove * (down * 1.5f - 0.4f), 0f, 0f);

            for (int i = 0; i < 2; i++)
            {
                // Each foot hits once per beat, half a beat after the other.
                float away = Mathf.Lerp(0.75f, Lift(beat + i * 0.5f, 1f), groove);
                kit.MoveBeater(i, away);
                PoseLeg(i, kit.pedals[i].foot + Vector3.up * (0.05f * away * groove));
            }

            float left = Lift(beat + 1f, 2f) * groove, right = Lift(beat, 0.5f) * groove;
            PoseArm(0, kit.snare + Vector3.up * (0.34f * left), 0.10f + 0.10f * left);
            Vector3 raised = kit.ride + new Vector3(-0.22f, 0.80f, -0.22f);
            PoseArm(1, Vector3.Lerp(raised, kit.ride + Vector3.up * (0.10f * right), groove), Mathf.Lerp(-0.30f, 0.09f, groove));
        }

        // 0 at every hit, 1 halfway between two hits.
        static float Lift(float beat, float every)
        {
            float t = Mathf.Repeat(beat / every, 1f);
            return 4f * t * (1f - t);
        }

        void PoseLeg(int i, Vector3 ankle)
        {
            float side = i == 0 ? -1f : 1f;
            WindmillBody.Limb leg = body.legs[i];
            Vector3 foot = InBody(ankle);
            WindmillBody.PlaceLimb(leg, new Vector3(side * body.hipWidth, 0.84f + body.rise, 0f), foot, body.legBone, body.legBone, new Vector3(side * 0.55f, 1f, 0.3f));
            leg.end.localPosition = foot + new Vector3(0f, -0.05f, 0.06f);
            leg.end.localRotation = Quaternion.Euler(80f, 0f, 0f);
        }

        // handHigher: how far the hand is above the tip of the stick.
        void PoseArm(int i, Vector3 tip, float handHigher)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 shoulder = body.hips.localPosition + body.hips.localRotation * new Vector3(side * body.shoulderWidth, 0.60f, 0f);
            Vector3 back = InKit(shoulder) - tip;
            back.y = 0f;
            Vector3 stick = back.normalized * Mathf.Sqrt(Held * Held - handHigher * handHigher) + Vector3.up * handHigher; // from the tip to the hand
            WindmillBody.PlaceLimb(body.arms[i], shoulder, InBody(tip + stick), WindmillBody.UpperArm, WindmillBody.Forearm, new Vector3(side, -0.5f, -0.3f));

            // The hand may not have made it all the way, so the stick starts where the hand really is.
            Vector3 hand = InKit(body.arms[i].end.localPosition);
            sticks[i].localPosition = hand - stick.normalized * (Held - StickLength * 0.5f);
            sticks[i].localRotation = Quaternion.FromToRotation(Vector3.up, -stick);
        }

        Vector3 InBody(Vector3 onKit) => body.transform.InverseTransformPoint(transform.TransformPoint(onKit));
        Vector3 InKit(Vector3 onBody) => transform.InverseTransformPoint(body.transform.TransformPoint(onBody));
    }
}
