using System;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Poses a metalhead. The minigame says where the head is on its circle; this works out
    // where the back, neck, arms and legs go.
    public class WindmillBody : MonoBehaviour
    {
        [Serializable]
        public class Limb
        {
            public Transform upper, lower, end;
            public float thickness;
        }

        public Transform hips, neck;
        public Limb[] arms, legs; // 0 = left, 1 = right
        public float shoulderWidth = 0.23f;
        public float torsoWidth = 1f;
        public float chestDepth; // how far the bust sticks out, so a strap can lie on it
        public float bellyDepth; // how far the belly sticks out, so a guitar can hang in front of it

        [Header("Legs and standing around")]
        public float rise;               // how much higher the hips are than usual: long legs plus heels
        public float heel;               // how high the shoes lift the ankles
        public float toeDrop;            // degrees the toes point down in high heels
        public float legBone = 0.46f;    // the length of a thigh, and of a shin
        public float hipWidth = 0.10f;
        public float standingFeet = 0.42f, wideFeet = 0.42f; // how far each foot is from the middle
        public float hipCock;            // degrees sideways while standing around
        public bool handOnHip;           // the right one, while standing around

        [Header("Windmill shape (degrees)")]
        public float standingLean = 6f;
        public float windmillLean = 40f;   // how far the back bends forward
        public float neckLean = 20f;       // extra forward bend in the neck
        public float whirlSize = 50f;      // how far the head swings from the middle of its circle
        public float backSway = 8f;        // the back follows the head a little

        public const float UpperArm = 0.36f, Forearm = 0.35f;

        // turn:   where the head is on its circle. 0 = W (up), 0.25 = D, 0.5 = X (down), 0.75 = A.
        // whirl:  0 = head still, 1 = full-size circles.
        // stance: 0 = standing around, 1 = bent over and ready to go.
        public void Pose(float turn, float whirl, float stance)
        {
            float lean = Mathf.Lerp(standingLean, windmillLean, stance);
            hips.localRotation = Tilt(turn - 0.06f, backSway * whirl) * Quaternion.Euler(lean, 0f, hipCock * (1f - stance));
            neck.localRotation = Quaternion.Euler(neckLean * stance, 0f, hipCock * -1.6f * (1f - stance)) * Tilt(turn, whirlSize * whirl);

            PoseLegs(Mathf.Lerp(standingFeet, wideFeet, stance));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f; // the character's own left is -X
                PoseArm(arms[i], side, stance);
            }
        }

        // Tips something over towards one point of the circle. D is the right of the SCREEN when
        // you face the character, which is -X, so the keys match what the player sees.
        static Quaternion Tilt(float turn, float degrees)
        {
            float angle = turn * 2f * Mathf.PI;
            var towards = new Vector3(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
            return Quaternion.AngleAxis(degrees, Vector3.Cross(Vector3.up, towards));
        }

        // The wide stance.
        public void PoseLegs() => PoseLegs(wideFeet);

        void PoseLegs(float feet)
        {
            for (int i = 0; i < 2; i++) PoseLeg(legs[i], i == 0 ? -1f : 1f, feet);
        }

        void PoseLeg(Limb leg, float side, float feet)
        {
            var hip = new Vector3(side * hipWidth, 0.84f + rise, 0f);
            var ankle = new Vector3(side * feet, 0.12f + heel, 0f);
            PlaceLimb(leg, hip, ankle, legBone, legBone, new Vector3(side * 0.3f, 0f, 1f));
            // Boots lie flat, toes turned out.
            leg.end.localPosition = ankle + new Vector3(side * 0.03f, -0.05f, 0.06f);
            leg.end.localRotation = Quaternion.Euler(90f + toeDrop, side * 20f, 0f);
        }

        void PoseArm(Limb arm, float side, float stance)
        {
            Vector3 shoulder = hips.localPosition + hips.localRotation * new Vector3(side * shoulderWidth, 0.60f, 0f);
            var hanging = new Vector3(side * Mathf.Max(0.36f, shoulderWidth + 0.13f), 0.80f + rise, 0.10f);
            if (handOnHip && side > 0f) hanging = new Vector3(hipWidth + 0.13f, 1.01f + rise, 0.04f);
            var onThigh = new Vector3(side * 0.27f, 0.70f + rise, 0.20f);
            Vector3 hand = Vector3.Lerp(hanging, onThigh, stance);
            PlaceLimb(arm, shoulder, hand, UpperArm, Forearm, new Vector3(side, 0f, -0.4f));
        }

        // Classic two-bone reach: find the elbow (or knee) from the two lengths.
        public static void PlaceLimb(Limb limb, Vector3 start, Vector3 end, float upperLength, float lowerLength, Vector3 bendTowards)
        {
            Vector3 reach = end - start;
            float distance = Mathf.Min(reach.magnitude, (upperLength + lowerLength) * 0.995f);
            Vector3 direction = reach.normalized;
            end = start + direction * distance;

            float along = (distance * distance + upperLength * upperLength - lowerLength * lowerLength) / (2f * distance);
            float outward = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 bend = Vector3.ProjectOnPlane(bendTowards, direction).normalized;
            Vector3 joint = start + direction * along + bend * outward;

            Stretch(limb.upper, start, joint, limb.thickness);
            Stretch(limb.lower, joint, end, limb.thickness * 0.85f);
            limb.end.localPosition = end;
            limb.end.localRotation = Quaternion.FromToRotation(Vector3.up, joint - end);
        }

        // Unity's capsule is 2 tall and 1 wide.
        static void Stretch(Transform capsule, Vector3 from, Vector3 to, float radius)
        {
            var scale = new Vector3(radius * 2f, (to - from).magnitude * 0.5f + radius, radius * 2f);
            capsule.localPosition = (from + to) * 0.5f;
            capsule.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            capsule.localScale = scale;
            // Keep anything worn on the limb (spikes) from being stretched with it.
            foreach (Transform worn in capsule)
                worn.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        }
    }
}
