using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Shredmancer.Characters
{
    // Does something for as long as you hold the button down. It gets the seconds since the last frame,
    // and whether you've only just pressed it.
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action<float, bool> held;

        bool down, started;

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            down = true;
            started = false;
        }

        public void OnPointerUp(PointerEventData data) => down = false;

        void OnDisable() => down = false;

        void Update()
        {
            if (!down) return;
            held?.Invoke(Time.deltaTime, !started);
            started = true;
        }
    }
}
