using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CubeRhythm.Presentation
{
    /// <summary>DEC-65。把一個調整畫面上的鍵的拖曳事件轉給 PadLayoutEditorView。</summary>
    public sealed class PadKeyDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public event Action<PointerEventData> DragBegan;
        public event Action<PointerEventData> Dragged;
        public event Action<PointerEventData> DragEnded;

        public void OnBeginDrag(PointerEventData eventData)
        {
            DragBegan?.Invoke(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            Dragged?.Invoke(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            DragEnded?.Invoke(eventData);
        }
    }
}
