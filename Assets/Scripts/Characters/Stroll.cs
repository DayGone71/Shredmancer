using System;
using Shredmancer.Days;
using UnityEngine;

namespace Shredmancer.Characters
{
    // Walks somebody along a row of points, one foot after the other. Whatever else poses them (a guitar,
    // a conversation) keeps doing the upper body.
    [DefaultExecutionOrder(60)] // after the Guitarist, before the hair
    public class Stroll : MonoBehaviour
    {
        public WindmillBody body;
        public float speed = 1.55f;       // metres per second
        public float turnSpeed = 260f;    // degrees per second
        public Func<bool> waitFor;        // true = stop here for a moment
        public Transform lookBackAt;      // who to turn to while waiting

        const float FootLift = 0.13f, FeetApart = 0.13f;

        Vector3[] points;
        int next;
        float endYaw, phase, amount; // amount: 0 = standing, 1 = walking
        Action arrived;

        public bool Walking => points != null;
        public float ArmSwing => Mathf.Cos(phase) * amount; // -1 to 1: how far the right hand is ahead of the left

        public void Stop()
        {
            points = null;
            arrived = null;
        }

        public void Go(Vector3[] way, float yawAtTheEnd, Action whenThere)
        {
            points = way;
            next = 0;
            endYaw = yawAtTheEnd;
            arrived = whenThere;
        }

        float dt; // people walk faster while time does

        void Update()
        {
            dt = Time.deltaTime * DayClock.Pace;
            bool moving = false;
            if (points != null)
            {
                if (waitFor != null && waitFor())
                {
                    if (lookBackAt != null) TurnTo(YawTo(lookBackAt.position));
                }
                else if (next < points.Length) moving = StepTowards(points[next]);
                else if (TurnTo(endYaw))
                {
                    points = null;
                    Action then = arrived;
                    arrived = null;
                    then?.Invoke();
                }
            }
            amount = Mathf.MoveTowards(amount, moving ? 1f : 0f, dt * 4f);
            float size = transform.localScale.y;
            phase = Mathf.Repeat(phase + Mathf.PI * speed / Stride / size * dt, 2f * Mathf.PI);
        }

        float Stride => 0.3f + 0.17f * speed;

        bool StepTowards(Vector3 goal)
        {
            Vector3 way = goal - transform.position;
            way.y = 0f;
            float left = way.magnitude;
            if (left < 0.02f)
            {
                next++;
                return true;
            }
            TurnTo(YawTo(goal));
            float ahead = Vector3.Dot(transform.forward, way / left);
            float step = speed * Mathf.Clamp01(ahead * 1.6f - 0.6f) * dt; // turn first, then walk
            transform.position += way / left * Mathf.Min(step, left);
            return step > 0f;
        }

        float YawTo(Vector3 point) => Mathf.Atan2(point.x - transform.position.x, point.z - transform.position.z) * Mathf.Rad2Deg;

        bool TurnTo(float yaw)
        {
            float now = Mathf.MoveTowardsAngle(transform.eulerAngles.y, yaw, turnSpeed * dt);
            transform.rotation = Quaternion.Euler(0f, now, 0f);
            return Mathf.Abs(Mathf.DeltaAngle(now, yaw)) < 0.5f;
        }

        void LateUpdate()
        {
            if (amount > 0f) PoseLegs(phase, amount);
        }

        // From the wide stance to walking and back.
        public void PoseLegs(float at, float share)
        {
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, foot = at + i * Mathf.PI;
                float ahead = Mathf.Cos(foot) * Stride * 0.5f * share, lift = Mathf.Max(0f, -Mathf.Sin(foot)) * FootLift * share;
                var hip = new Vector3(side * body.hipWidth, 0.84f + body.rise, 0f);
                var ankle = new Vector3(side * Mathf.Lerp(body.wideFeet, FeetApart, share), 0.12f + body.heel + lift, ahead);
                WindmillBody.Limb leg = body.legs[i];
                WindmillBody.PlaceLimb(leg, hip, ankle, body.legBone, body.legBone, new Vector3(side * Mathf.Lerp(0.3f, 0.05f, share), 0f, 1f));
                leg.end.localPosition = ankle + new Vector3(side * 0.03f, -0.05f, 0.06f);
                leg.end.localRotation = Quaternion.Euler(90f + body.toeDrop + lift * 160f, side * Mathf.Lerp(20f, 6f, share), 0f);
            }
        }
    }
}
