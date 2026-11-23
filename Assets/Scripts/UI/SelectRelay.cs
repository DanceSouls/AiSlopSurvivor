using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Slopocalypse
{
    /// <summary>Forwards hover (mouse) and selection (keyboard/gamepad) to a callback.</summary>
    public class SelectRelay : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        public Action onHover;

        public void OnPointerEnter(PointerEventData eventData) => onHover?.Invoke();
        public void OnSelect(BaseEventData eventData) => onHover?.Invoke();
    }
}
