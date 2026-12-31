using CubeRhythm.Application;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// X-18、DEC-65。手機調整虛擬鍵位置的畫面：拖曳三個鍵，放開就存。
    /// 按鈕放在 HUD 頂欄的高度，鍵進不去，所以不會互相蓋住。
    /// </summary>
    public sealed class PadLayoutEditorView : MonoBehaviour
    {
        private const int NoPointer = int.MinValue;

        private readonly RectTransform[] _handles = new RectTransform[3];
        private readonly Vector2[] _centers = new Vector2[3];
        private RectTransform _root;
        private int _pointerId = NoPointer;
        private PadKey _draggedKey;
        private Vector2 _grabOffset;
        private Vector2 _startCenter;

        /// <summary>root 是撐滿畫布的面板，與 VirtualPad 同大小。</summary>
        public void Build(RectTransform root, Font font)
        {
            _root = root;
            AddHandle(PadKey.SwitchHeight, "換高", Palette.PadStroke, Palette.HudText, font);
            AddHandle(PadKey.Red, "紅", Palette.Red, Palette.RedText, font);
            AddHandle(PadKey.Green, "綠", Palette.Green, Palette.GreenText, font);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            _pointerId = NoPointer;
            PlaceHandles();
        }

        public void ResetToDefault()
        {
            _pointerId = NoPointer;
            PadLayoutSettings.ResetToDefault();
            PlaceHandles();
        }

        private void PlaceHandles()
        {
            Rect area = PadLayoutSettings.AreaOf(_root);
            foreach (PadKey key in PadLayoutSettings.Keys)
            {
                MoveTo(key, PadLayoutSettings.CenterOf(key, _root.rect.size, area));
            }
        }

        private void MoveTo(PadKey key, Vector2 center)
        {
            _centers[(int)key] = center;
            _handles[(int)key].anchoredPosition = center;
        }

        private void AddHandle(PadKey key, string label, Color stroke, Color textColor, Font font)
        {
            var go = new GameObject("Edit" + key, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(_root, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = PadLayoutSettings.SizeOf(key);
            var image = go.AddComponent<Image>();
            image.color = Palette.PadFill;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = stroke;
            outline.effectDistance = new Vector2(2f, 2f);

            var textGo = new GameObject("Label", typeof(RectTransform));
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.SetParent(rt, false);
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.font = font;
            text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = textColor;
            text.text = label;
            text.raycastTarget = false;

            var handle = go.AddComponent<PadKeyDragHandle>();
            handle.DragBegan += e => BeginDrag(key, e);
            handle.Dragged += e => Drag(key, e);
            handle.DragEnded += e => EndDrag(key, e);
            _handles[(int)key] = rt;
        }

        // 一次只拖一個鍵；第二根手指不理會。
        private void BeginDrag(PadKey key, PointerEventData e)
        {
            if (_pointerId != NoPointer || !TryGetPoint(e, e.pressPosition, out Vector2 point))
            {
                return;
            }

            _pointerId = e.pointerId;
            _draggedKey = key;
            _startCenter = _centers[(int)key];
            _grabOffset = _startCenter - point;
            _handles[(int)key].SetAsLastSibling();
        }

        private void Drag(PadKey key, PointerEventData e)
        {
            if (!IsActiveDrag(key, e) || !TryGetPoint(e, e.position, out Vector2 point))
            {
                return;
            }

            MoveTo(key, PadLayoutSettings.ClampCenter(key, point + _grabOffset, PadLayoutSettings.AreaOf(_root)));
        }

        private void EndDrag(PadKey key, PointerEventData e)
        {
            if (!IsActiveDrag(key, e))
            {
                return;
            }

            _pointerId = NoPointer;
            if (PadLayoutSettings.OverlapsOthers(key, _centers))
            {
                MoveTo(key, _startCenter);
                return;
            }

            PadLayoutSettings.Save(_centers, _root.rect.size);
        }

        private bool IsActiveDrag(PadKey key, PointerEventData e)
        {
            return _pointerId == e.pointerId && _draggedKey == key;
        }

        /// <summary>螢幕座標換成以畫布左下角為原點的座標。</summary>
        private bool TryGetPoint(PointerEventData e, Vector2 screenPoint, out Vector2 point)
        {
            bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPoint, e.pressEventCamera, out point);
            point -= _root.rect.min;
            return ok;
        }
    }
}
