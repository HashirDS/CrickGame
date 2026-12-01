// A button that fires the moment a finger touches it, not when it lifts.
// Batting is about timing, so waiting for the finger to come up would add delay.
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Crease.UI
{
    public sealed class PressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action OnPress;
        public bool Held { get; private set; }

        public void OnPointerDown(PointerEventData e)
        {
            Held = true;
            transform.localScale = Vector3.one * 0.92f;
            if (OnPress != null) OnPress();
        }

        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { Release(); }

        void Release()
        {
            Held = false;
            transform.localScale = Vector3.one;
        }
    }
}
