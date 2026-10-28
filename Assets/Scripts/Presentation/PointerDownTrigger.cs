using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// DEC-45。指標按下的當幀就觸發，不等放開。掛在虛擬鍵上取代 Button.onClick。
    /// 同一個指標按住不放不會重複觸發；每個新指標各觸發一次。
    /// </summary>
    public sealed class PointerDownTrigger : MonoBehaviour, IPointerDownHandler
    {
        public event Action Pressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            Pressed?.Invoke();
        }

        public static PointerDownTrigger On(Component target)
        {
            if (target == null)
            {
                return null;
            }

            var trigger = target.GetComponent<PointerDownTrigger>();
            return trigger != null ? trigger : target.gameObject.AddComponent<PointerDownTrigger>();
        }
    }
}
