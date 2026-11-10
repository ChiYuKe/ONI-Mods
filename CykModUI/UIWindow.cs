using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CykModUI
{
    /// <summary>A draggable window under a host-owned UI canvas/screen.</summary>
    public sealed class UIWindow
    {
        public GameObject Root { get; }
        public RectTransform Rect { get; }
        public Transform Content { get; }
        public ScrollRect Scroll { get; }

        internal UIWindow(GameObject root, Transform content, ScrollRect scroll)
        {
            Root = root;
            Rect = root.GetComponent<RectTransform>();
            Content = content;
            Scroll = scroll;
        }

        public void Close() { if (Root != null) UnityEngine.Object.Destroy(Root); }
    }

    public static partial class UIBuilder
    {
        /// <summary>The host owns screen registration, pause behavior and modal input routing.</summary>
        public static UIWindow CreateWindow(Transform parent, string name, string title, Vector2 size,
            string layoutKey = null, IWindowLayoutStore layoutStore = null)
        {
            return CreateWindow(parent, name, title, size, layoutKey, layoutStore, null);
        }

        public static UIWindow CreateWindow(Transform parent, string name, string title, Vector2 size,
            string layoutKey, IWindowLayoutStore layoutStore, System.Action onClose)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            var root = CreateBox(name, parent, Palette.WindowBackground);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var header = CreateBox("Header", root.transform, Palette.HeaderBackground);
            var headerRect = header.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = Vector2.one;
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.sizeDelta = new Vector2(0f, 36f);
            header.AddComponent<WindowDrag>().Configure(rect, layoutKey, store: layoutStore);
            var label = CreateText("Title", header.transform, title, 16, TextAlignmentOptions.MidlineLeft);
            Stretch(label.rectTransform, 12f, 0f);
            label.rectTransform.offsetMax = new Vector2(-44f, 0f);

            var viewport = CreateBox("Viewport", root.transform, Color.clear);
            var viewportRect = viewport.GetComponent<RectTransform>();
            Stretch(viewportRect);
            viewportRect.offsetMin = new Vector2(8f, 8f);
            viewportRect.offsetMax = new Vector2(-8f, -44f);
            viewport.AddComponent<RectMask2D>();
            viewport.AddComponent<ScrollWheelBlocker>();
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = Vector2.zero;
            AddVerticalContainer(content, 8f, 8, 8, 8, 8);
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.AddComponent<ScrollRect>();
            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;

            var window = new UIWindow(root, content.transform, scroll);
            var close = CreateCloseIconButton("Close", header.transform, onClose ?? window.Close);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 0.5f);
            closeRect.sizeDelta = new Vector2(28f, 26f);
            closeRect.anchoredPosition = new Vector2(-20f, 0f);
            WindowDrag.TryApplyLayout(layoutKey, rect, new Vector2(160f, 100f),
                new Vector2(float.MaxValue, float.MaxValue), layoutStore);
            return window;
        }
    }
}
