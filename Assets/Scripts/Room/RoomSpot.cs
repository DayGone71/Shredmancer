using UnityEngine;

namespace Shredmancer.Room
{
    // Something in the room you can look at and press E on. Make a new kind by
    // inheriting from this and writing Use().
    public abstract class RoomSpot : MonoBehaviour
    {
        public string prompt = "use";

        // Says why you can't use it right now, or null when you can. A shop door is locked at night, for example.
        public System.Func<string> whyNot;

        [Header("The box you have to look at (orange in the Scene view when selected)")]
        public Vector3 boxCentre = new Vector3(0f, 0.9f, 0f);
        public Vector3 boxSize = new Vector3(1f, 1.8f, 1f);

        const float Step = 0.05f;

        public abstract void Use(RoomPlayer player);

        // Called every frame while the player looks at this from close by.
        public virtual void LookedAt(RoomPlayer player) { }

        Bounds Box => new Bounds(transform.position + boxCentre, boxSize);

        // How far along the line of sight this is. Infinity if it's out of reach or not in view.
        public float DistanceAlong(Vector3 eyes, Vector3 forward, float reach)
        {
            Bounds box = Box;
            for (float distance = 0f; distance <= reach; distance += Step)
                if (box.Contains(eyes + forward * distance)) return distance;
            return float.PositiveInfinity;
        }

        // The middle of the box, as close to this height as the box goes.
        public Vector3 MiddleAt(float height)
        {
            Bounds box = Box;
            return new Vector3(box.center.x, Mathf.Clamp(height, box.min.y, box.max.y), box.center.z);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f);
            Gizmos.DrawWireCube(Box.center, Box.size);
        }
    }
}
