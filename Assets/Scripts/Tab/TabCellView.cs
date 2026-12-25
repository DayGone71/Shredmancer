using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Shredmancer.Tab
{
    // Sits on each grid cell so a mouse click can move the cursor there.
    public class TabCellView : MonoBehaviour, IPointerClickHandler
    {
        public int stringIndex;
        public int step;
        public Action<int, int> clicked;

        public void OnPointerClick(PointerEventData eventData) => clicked?.Invoke(stringIndex, step);
    }
}
