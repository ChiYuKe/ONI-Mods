using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CykModUI
{
    public sealed partial class UIContainer
    {
        public UICanvas Canvas(Vector2 size, float height, System.Action<UICanvas> build)
        {
            var viewport = UIBuilder.CreateBox("CanvasViewport", Root, Theme.Button);
            viewport.AddComponent<LayoutElement>().preferredHeight = height;
            viewport.AddComponent<RectMask2D>();
            viewport.AddComponent<ScrollWheelBlocker>();
            var content = UIBuilder.CreateBox("CanvasContent", viewport.transform, Theme.Surface);
            var rect = content.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            var panZoom = viewport.AddComponent<PanZoom>();
            var canvas = new UICanvas(content.transform, Theme, Lifetime,
                () => { rect.anchoredPosition = Vector2.zero; panZoom.Configure(viewport.GetComponent<RectTransform>(), rect); });
            build(canvas);
            canvas.Reset();
            return canvas;
        }
    }

    public sealed class UICanvas
    {
        public Transform Root { get; }
        private readonly UITheme theme;
        private readonly UILifetime lifetime;
        private readonly System.Action reset;
        internal UICanvas(Transform root, UITheme theme, UILifetime lifetime, System.Action reset)
        { Root = root; this.theme = theme; this.lifetime = lifetime; this.reset = reset; }
        public UIElement Node(string title, Vector2 position, Vector2 size, Color? color = null)
        {
            var root = UIBuilder.CreateBox("Node", Root, color ?? theme.Selected);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = UIBuilder.CreateText("Label", root.transform, title, theme.FontSize, TextAlignmentOptions.Center);
            text.color = theme.ButtonText;
            text.richText = false;
            UIBuilder.Stretch(text.rectTransform, 6f, 4f);
            return new UIElement(root, lifetime);
        }
        public void Reset() { if (!lifetime.IsDisposed && Root != null) reset(); }
    }
}
