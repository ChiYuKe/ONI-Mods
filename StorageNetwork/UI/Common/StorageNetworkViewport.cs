using System.Collections.Generic;
using UnityEngine;

namespace StorageNetwork.UI
{
    internal sealed class StorageNetworkViewport : MonoBehaviour
    {
        private static readonly Vector2 ReferenceSize = new Vector2(1920f, 1080f);

        private readonly List<RectTransform> windows = new List<RectTransform>();
        private RectTransform viewport;
        private RectTransform parent;
        private Vector2 lastAvailableSize;

        internal static GameObject Create(string name, Transform parent)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            root.AddComponent<StorageNetworkViewport>();
            return root;
        }

        private void Awake()
        {
            viewport = (RectTransform)transform;
            parent = transform.parent as RectTransform;
            viewport.anchorMin = viewport.anchorMax = new Vector2(0.5f, 0.5f);
            viewport.anchoredPosition = Vector2.zero;
        }

        private void OnEnable() => UpdateViewport();

        private void LateUpdate() => UpdateViewport();

        internal void TrackWindow(RectTransform window)
        {
            windows.Add(window);
            StorageNetworkWindowDrag.ClampToScreen(window);
        }

        private void UpdateViewport()
        {
            Vector2 availableSize = parent != null ? parent.rect.size : new Vector2(Screen.width, Screen.height);
            if (availableSize.x <= 0f || availableSize.y <= 0f || availableSize == lastAvailableSize)
            {
                return;
            }

            lastAvailableSize = availableSize;
            float scale = Mathf.Min(1f, Mathf.Min(availableSize.x / ReferenceSize.x, availableSize.y / ReferenceSize.y));
            viewport.localScale = new Vector3(scale, scale, 1f);
            // Keep the overlay covering the entire canvas after scaling its contents.
            viewport.sizeDelta = availableSize / scale;

            windows.RemoveAll(window => window == null);
            foreach (RectTransform window in windows)
            {
                StorageNetworkWindowDrag.ClampToScreen(window);
            }
        }
    }
}
