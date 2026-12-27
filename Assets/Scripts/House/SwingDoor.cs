using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.House
{
    // A door that swings open when you press E, and shut when you press it again.
    public class SwingDoor : RoomSpot
    {
        public Transform leaf;       // turns around its own origin, so that's the hinge
        public BoxCollider block;    // what you bump into while it's shut
        public float openAngle = 100f;
        public string opens = "open the door", closes = "close the door";

        const float Speed = 5f;
        const float Clear = 0.65f; // metres from the doorway before it's solid again, so it never shuts on you

        bool isOpen;
        float angle;
        Quaternion shut;
        Transform player;

        void Awake() => shut = leaf.localRotation;

        void Start()
        {
            var found = FindFirstObjectByType<RoomPlayer>();
            if (found != null) player = found.transform;
            prompt = opens;
        }

        public override void Use(RoomPlayer player)
        {
            isOpen = !isOpen;
            prompt = isOpen ? closes : opens;
            if (isOpen) block.enabled = false;
        }

        void Update()
        {
            angle = Mathf.Lerp(angle, isOpen ? openAngle : 0f, 1f - Mathf.Exp(-Speed * Time.deltaTime));
            leaf.localRotation = shut * Quaternion.Euler(0f, angle, 0f);
            if (isOpen || block.enabled || Mathf.Abs(angle) > 4f || PlayerInDoorway()) return;
            block.enabled = true;
        }

        bool PlayerInDoorway()
        {
            if (player == null) return false;
            Vector3 away = player.position - block.transform.position;
            away.y = 0f;
            return away.magnitude < Clear;
        }
    }
}
