using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace StorageNetwork.UI
{
    internal sealed class StorageNetworkWindowDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform target;
        private RectTransform parent;
        private Vector2 lastScreenPointerPosition;
        private string layoutKey;
        private Action<RectTransform> onDragEnded;

        // 绑定需要被拖动的窗口根节点；拖动组件通常挂在标题栏上。
        public StorageNetworkWindowDrag Configure(RectTransform targetRect, string key = null, Action<RectTransform> dragEnded = null)
        {
            target = targetRect;
            parent = targetRect != null ? targetRect.parent as RectTransform : null;
            layoutKey = key;
            onDragEnded = dragEnded;
            parent?.GetComponent<StorageNetworkViewport>()?.TrackWindow(target);
            return this;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            lastScreenPointerPosition = eventData.position;
            eventData.Use();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (target == null)
            {
                return;
            }

            if (parent != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, lastScreenPointerPosition, eventData.pressEventCamera, out Vector2 previousLocalPosition) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out Vector2 localPointerPosition))
            {
                target.anchoredPosition += localPointerPosition - previousLocalPosition;
            }
            else
            {
                target.anchoredPosition += eventData.delta;
            }

            lastScreenPointerPosition = eventData.position;
            ClampToScreen(target);
            eventData.Use();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (target != null)
            {
                ClampToScreen(target);
                onDragEnded?.Invoke(target);
                SaveLayout(layoutKey, target);
            }

            eventData.Use();
        }

        public static void ClampToScreen(RectTransform rectTransform)
        {
            if (rectTransform == null)
            {
                return;
            }

            RectTransform parentRect = rectTransform.parent as RectTransform;
            if (parentRect == null || parentRect.rect.width <= 0f || parentRect.rect.height <= 0f)
            {
                return;
            }

            Rect bounds = parentRect.rect;
            Vector2 size = rectTransform.rect.size;
            Vector2 pivot = rectTransform.pivot;
            Vector2 anchorOffset = bounds.min + Vector2.Scale(bounds.size, rectTransform.anchorMin);
            Vector2 localPosition = anchorOffset + rectTransform.anchoredPosition;

            float minX = bounds.xMin + size.x * pivot.x;
            float maxX = bounds.xMax - size.x * (1f - pivot.x);
            float minY = bounds.yMin + size.y * pivot.y;
            float maxY = bounds.yMax - size.y * (1f - pivot.y);

            // If a window is taller than its parent, keep its header reachable.
            localPosition.x = minX <= maxX ? Mathf.Clamp(localPosition.x, minX, maxX) : (minX + maxX) * 0.5f;
            localPosition.y = minY <= maxY ? Mathf.Clamp(localPosition.y, minY, maxY) : maxY;
            rectTransform.anchoredPosition = localPosition - anchorOffset;
        }

        public static void SaveLayout(string key, RectTransform rectTransform)
        {
            if (string.IsNullOrEmpty(key) || rectTransform == null)
            {
                return;
            }

            Config config = Config.Instance;
            if (config.WindowLayouts == null)
            {
                config.WindowLayouts = new System.Collections.Generic.Dictionary<string, StorageNetworkWindowLayout>();
            }

            config.WindowLayouts[key] = new StorageNetworkWindowLayout
            {
                X = rectTransform.anchoredPosition.x,
                Y = rectTransform.anchoredPosition.y,
                Width = rectTransform.rect.width,
                Height = rectTransform.rect.height
            };
            Config.Save();
        }

        public static bool TryApplyLayout(string key, RectTransform rectTransform, Vector2 minSize, Vector2 maxSize)
        {
            if (string.IsNullOrEmpty(key) || rectTransform == null ||
                Config.Instance.WindowLayouts == null ||
                !Config.Instance.WindowLayouts.TryGetValue(key, out StorageNetworkWindowLayout layout))
            {
                return false;
            }

            if (layout.Width > 0f && layout.Height > 0f)
            {
                rectTransform.sizeDelta = new Vector2(
                    Mathf.Clamp(layout.Width, minSize.x, maxSize.x),
                    Mathf.Clamp(layout.Height, minSize.y, maxSize.y));
            }

            rectTransform.anchoredPosition = new Vector2(layout.X, layout.Y);
            ClampToScreen(rectTransform);
            return true;
        }
    }
}
