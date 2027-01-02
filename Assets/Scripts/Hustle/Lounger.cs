using Shredmancer.Characters;
using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Hustle
{
    // Somebody who isn't going anywhere: sitting down, or leaning on a wall. They breathe, and look at you when you're near.
    // All places are in the body's own space, from between where their feet would be if they stood up straight.
    public class Lounger : MonoBehaviour
    {
        public WindmillBody body;
        public float lean;            // degrees forward, so below 0 is back
        public Vector3[] hands, elbows, ankles, knees; // 0 = left, 1 = right. Elbows and knees are the way they bend.
        public Vector3[] boots;       // how the feet are turned

        const float LooksUpAt = 5f;   // metres
        const float MostTurn = 65f, MostUp = 28f, TurnSpeed = 4f;
        const float HipHeight = 0.84f, PelvisUnder = 0.75f; // where a thigh starts, and what you sit on

        Transform eyes;
        float turn, up;

        // seat: the middle of where they sit, with +Z the way they look. floor: the height of the ground, in the world.
        public static Lounger Sit(WindmillBody body, Transform seat, float floor)
        {
            float size = body.transform.localScale.y;
            body.transform.SetPositionAndRotation(seat.position + Vector3.down * ((PelvisUnder + body.rise) * size), seat.rotation);
            float ankle = (floor - body.transform.position.y) / size + 0.12f + body.heel;
            float apart = 0.10f + 0.10f * body.torsoWidth;
            float lap = HipHeight + body.rise + 0.17f;
            return Make(body, -6f,
                new[] { new Vector3(-0.15f, lap, 0.36f), new Vector3(0.15f, lap, 0.36f) }, new Vector3(1f, -0.3f, -0.5f),
                new[] { new Vector3(-apart, ankle, 0.44f), new Vector3(apart, ankle, 0.52f) }, new Vector3(0.25f, 0.7f, 1f),
                new[] { new Vector3(90f, -14f, 0f), new Vector3(90f, 14f, 0f) });
        }

        // place: where the feet are, with the back to the wall.
        public static Lounger LeanOnWall(WindmillBody body, Transform place)
        {
            body.transform.SetPositionAndRotation(place.position, place.rotation);
            float hip = HipHeight + body.rise, side = body.shoulderWidth;
            return Make(body, -7f,
                new[] { new Vector3(-side - 0.03f, hip + 0.04f, 0.09f), new Vector3(side + 0.03f, hip + 0.04f, 0.09f) }, new Vector3(1f, 0f, -0.7f),
                new[] { new Vector3(-0.14f, 0.12f + body.heel, 0.24f), new Vector3(0.13f, 0.44f + body.heel, -0.10f) }, new Vector3(0.12f, 0f, 1f),
                new[] { new Vector3(90f, -14f, 0f), new Vector3(152f, 6f, 0f) }); // one foot up against the wall
        }

        static Lounger Make(WindmillBody body, float lean, Vector3[] hands, Vector3 elbow, Vector3[] ankles, Vector3 knee, Vector3[] boots)
        {
            if (!body.TryGetComponent(out Lounger lounger)) lounger = body.gameObject.AddComponent<Lounger>(); // they may have sat somewhere else before
            lounger.body = body;
            lounger.lean = lean;
            lounger.hands = hands;
            lounger.elbows = new[] { new Vector3(-elbow.x, elbow.y, elbow.z), elbow };
            lounger.ankles = ankles;
            lounger.knees = new[] { new Vector3(-knee.x, knee.y, knee.z), knee };
            lounger.boots = boots;
            lounger.Pose(0f);
            return lounger;
        }

        void Start()
        {
            var player = FindFirstObjectByType<RoomPlayer>();
            if (player != null) eyes = player.eyes;
        }

        void Update()
        {
            float wantedTurn = 0f, wantedUp = 0f;
            if (eyes != null && Vector3.Distance(eyes.position, body.neck.position) < LooksUpAt)
            {
                Vector3 way = body.transform.InverseTransformPoint(eyes.position) - body.transform.InverseTransformPoint(body.neck.position) - Vector3.up * 0.25f;
                if (way.z > 0f)
                {
                    wantedTurn = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -MostTurn, MostTurn);
                    wantedUp = Mathf.Clamp(Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -MostUp, MostUp);
                }
            }
            float keepUp = 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime);
            turn = Mathf.Lerp(turn, wantedTurn, keepUp);
            up = Mathf.Lerp(up, wantedUp, keepUp);
            Pose(Mathf.Sin(Time.time * 1.5f));
        }

        // breath: -1 to 1.
        public void Pose(float breath)
        {
            Quaternion back = Quaternion.Euler(lean + breath * 0.6f, turn * 0.12f, 0f);
            body.hips.localRotation = back;
            body.neck.localRotation = Quaternion.Inverse(back) * Quaternion.Euler(-up, turn, 0f); // the head stays level, however far they lean
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                WindmillBody.Limb arm = body.arms[i], leg = body.legs[i];
                Vector3 shoulder = body.hips.localPosition + back * new Vector3(side * body.shoulderWidth, 0.60f, 0f);
                WindmillBody.PlaceLimb(arm, shoulder, hands[i], WindmillBody.UpperArm, WindmillBody.Forearm, elbows[i]);

                WindmillBody.PlaceLimb(leg, new Vector3(side * body.hipWidth, HipHeight + body.rise, 0f), ankles[i], body.legBone, body.legBone, knees[i]);
                Quaternion boot = Quaternion.Euler(0f, boots[i].y, 0f) * Quaternion.Euler(boots[i].x + body.toeDrop, 0f, 0f);
                leg.end.localPosition = ankles[i] + boot * new Vector3(0f, 0.06f, 0.05f);
                leg.end.localRotation = boot;
            }
        }
    }
}
