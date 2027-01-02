using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.House
{
    // A roller door, like on a storage unit. E pulls it down and pushes it up again, from both sides.
    // Up, you look at what still hangs out at the top. Down, you can look at any part of it.
    public class RollDoor : RoomSpot
    {
        public Transform curtain;        // hangs from its own origin
        public Transform bar;            // along the bottom edge
        public MeshRenderer[] sheets;    // show the lower part of their picture, as much as there is of the door
        public BoxCollider block;        // what you bump into while it's down
        public float tall = 2.44f;
        public float hangs = 0.05f;      // how much you still see of it when it's up, 0 to 1
        public string opens = "push the door up", closes = "pull the door down";

        const float Seconds = 1.1f;      // all the way
        const float Clear = 0.45f;       // metres in front of and behind it. It waits while you're in there

        static readonly int Picture = Shader.PropertyToID("_MainTex_ST");

        bool isDown;
        float shown;
        Transform player;
        MaterialPropertyBlock paint;

        void Start()
        {
            var found = FindFirstObjectByType<RoomPlayer>();
            if (found != null) player = found.transform;
            Hang(hangs);
            Aim();
        }

        public override void Use(RoomPlayer player)
        {
            isDown = !isDown;
            if (!isDown) block.enabled = false;
            Aim();
        }

        void Update()
        {
            float goal = isDown ? 1f : hangs;
            if (shown == goal || (isDown && PlayerUnderneath())) return;
            Hang(Mathf.MoveTowards(shown, goal, Time.deltaTime / Seconds));
            if (isDown && shown == 1f) block.enabled = true;
        }

        // How much of the door is out, 0 to 1.
        public void Hang(float share)
        {
            shown = share;
            curtain.localScale = new Vector3(1f, share, 1f);
            bar.localPosition = new Vector3(0f, tall * (1f - share), 0f);
            paint ??= new MaterialPropertyBlock();
            paint.SetVector(Picture, new Vector4(1f, share, 0f, 0f)); // otherwise the slats get squeezed
            foreach (MeshRenderer sheet in sheets) sheet.SetPropertyBlock(paint);
        }

        // The box you look at. It never turns, so its sides have to.
        void Aim()
        {
            prompt = isDown ? opens : closes;
            float bottom = isDown ? 0f : 1.75f, top = tall + 0.05f;
            boxCentre = new Vector3(0f, (bottom + top) / 2f, 0f);
            Vector3 size = transform.rotation * new Vector3(block.size.x, top - bottom, 0.3f);
            boxSize = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        }

        bool PlayerUnderneath()
        {
            if (player == null) return false;
            Vector3 place = transform.InverseTransformPoint(player.position);
            return Mathf.Abs(place.z) < Clear && Mathf.Abs(place.x) < block.size.x / 2f + 0.3f;
        }
    }
}
