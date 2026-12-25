using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredmancer.Windmill
{
    // Drag with the left mouse button to walk around the characters, scroll to get closer.
    public class WindmillCamera : MonoBehaviour
    {
        public Vector3 target;  // the spot on the floor to look above
        public float stepBack;  // extra distance, for fitting two characters in
        public float lookHeight = 1.05f;
        public float yaw, pitch = 6f, distance = 3.7f; // yaw 0 = looking at the face

        Vector3 focus;
        float extra;
        bool started;

        void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.isPressed)
                {
                    Vector2 drag = mouse.delta.ReadValue();
                    yaw += drag.x * 0.3f;
                    pitch = Mathf.Clamp(pitch - drag.y * 0.3f, -5f, 70f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0f) distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * 0.25f, 1.2f, 6f);
            }

            Vector3 wanted = target + Vector3.up * lookHeight;
            float ease = started ? 1f - Mathf.Exp(-Time.deltaTime * 5f) : 1f;
            focus = Vector3.Lerp(focus, wanted, ease);
            extra = Mathf.Lerp(extra, stepBack, ease);
            started = true;

            transform.rotation = Quaternion.Euler(pitch, 180f + yaw, 0f);
            transform.position = focus - transform.forward * (distance + extra);
        }
    }
}
