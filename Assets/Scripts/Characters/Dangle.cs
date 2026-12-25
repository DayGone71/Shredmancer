using UnityEngine;

namespace Shredmancer.Characters
{
    // Something that hangs from the body on a little chain and swings: skulls, earrings.
    // This object's origin is where the chain is fixed; everything hanging on it is a child, below.
    [DefaultExecutionOrder(100)] // after the body has moved
    public class Dangle : MonoBehaviour
    {
        public float length = 0.12f;       // how far down its weight is
        public Transform middle;           // it never swings closer to the middle of this than it hangs now
        [Range(0.9f, 1f)] public float swing = 0.99f;

        const float Step = 1f / 120f;

        Vector3 now, before; // the weight, in the world
        Vector3 rest;        // where the weight hangs, in the parent's space
        float leftover;

        void Start()
        {
            rest = transform.localPosition + transform.localRotation * Vector3.down * length;
            now = before = transform.parent.TransformPoint(rest);
        }

        void LateUpdate()
        {
            leftover += Mathf.Min(Time.deltaTime, 0.05f);
            while (leftover >= Step)
            {
                leftover -= Step;
                Vector3 velocity = (now - before) * swing;
                before = now;
                now += velocity + Vector3.down * (9.81f * Step * Step);
                StayOutside();
                Vector3 chain = now - transform.position;
                now = transform.position + chain.normalized * (length * transform.lossyScale.x);
            }
            // Turn so that the chain points at the weight, without spinning around it.
            Vector3 up = transform.position - now;
            transform.rotation = Quaternion.FromToRotation(transform.up, up) * transform.rotation;
        }

        void StayOutside()
        {
            if (middle == null) return;
            Transform parent = transform.parent;
            Vector3 centre = parent.InverseTransformPoint(middle.position);
            Vector3 point = parent.InverseTransformPoint(now);
            var outward = new Vector3(rest.x - centre.x, 0f, rest.z - centre.z);
            float missing = outward.magnitude - Vector3.Dot(point - centre, outward.normalized);
            if (missing > 0f) now = parent.TransformPoint(point + outward.normalized * missing);
        }
    }
}
