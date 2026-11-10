using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CykModUI
{
    public class UIElement
    {
        public GameObject Root { get; }
        internal UILifetime Lifetime { get; }
        internal UIElement(GameObject root, UILifetime lifetime) { Root = root; Lifetime = lifetime; }
        private LayoutElement layout;
        private LayoutElement Layout => layout != null ? layout : (layout = Root.GetComponent<LayoutElement>() ?? Root.AddComponent<LayoutElement>());
        public UIElement Height(float height) { Layout.preferredHeight = height; return this; }
        public UIElement Width(float width) { Layout.preferredWidth = width; Layout.flexibleWidth = 0f; return this; }
        public UIElement Grow() { Layout.flexibleWidth = 1f; return this; }
        public UIElement Visible(bool visible) { if (Root.activeSelf != visible) Root.SetActive(visible); return this; }
        public UIElement Tooltip(string text)
        {
            (Root.GetComponent<ToolTip>() ?? Root.AddComponent<ToolTip>()).SetSimpleTooltip(text);
            return this;
        }
        public UIElement BindVisible(UIState<bool> state)
        {
            Lifetime.Own(state.Subscribe(value => { if (Root != null && !Lifetime.IsDisposed) Visible(value); }));
            return this;
        }
    }

    public sealed class UIText : UIElement
    {
        public TextMeshProUGUI Text { get; }
        internal UIText(TextMeshProUGUI text, UILifetime lifetime) : base(text.gameObject, lifetime) { Text = text; }
        public UIText Color(Color color) { Text.color = color; return this; }
        public UIText Bind<T>(UIState<T> state, Func<T, string> format)
        {
            Lifetime.Own(state.Subscribe(value => { if (Text != null) Text.text = format(value); }));
            return this;
        }
    }

    public sealed class UIButton : UIElement
    {
        private readonly KButton button;
        private readonly KImage image;
        private readonly TextMeshProUGUI label;
        private readonly ColorStyleSetting normalStyle;
        private readonly ColorStyleSetting selectedStyle;
        private Image icon;
        private bool iconHasLabel;
        private UIIconPosition iconPosition;
        private float? heightBeforeVerticalIcon;
        private float verticalIconHeight;
        internal UIButton(GameObject root, UITheme theme, UILifetime lifetime) : base(root, lifetime)
        {
            button = root.GetComponent<KButton>();
            image = root.GetComponent<KImage>();
            label = root.GetComponentInChildren<TextMeshProUGUI>();
            normalStyle = theme.ButtonStyle();
            selectedStyle = theme.ButtonStyle(true);
        }
        public UIButton Enabled(bool enabled)
        {
            if (button.isInteractable == enabled) return this;
            button.isInteractable = enabled;
            image.ColorState = enabled ? KImage.ColorSelector.Inactive : KImage.ColorSelector.Disabled;
            return this;
        }
        public UIButton BindEnabled(UIState<bool> state)
        {
            Lifetime.Own(state.Subscribe(value => { if (Root != null) Enabled(value); }));
            return this;
        }
        public UIButton Primary() { Selected(true); return this; }
        public UIButton Icon(string name) => Icon(name, UIIconPosition.Left);
        public UIButton Icon(string name, UIIconPosition position)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("An icon name is required.", nameof(name));
            var sprite = Assets.GetSprite(name);
            if (sprite == null) throw new ArgumentException("Icon not found: " + name, nameof(name));
            return Icon(sprite, position);
        }
        public UIButton Icon(Sprite sprite) => Icon(sprite, UIIconPosition.Left);
        public UIButton Icon(Sprite sprite, UIIconPosition position)
        {
            if (sprite == null) throw new ArgumentNullException(nameof(sprite));
            if (position != UIIconPosition.Left && position != UIIconPosition.Right &&
                position != UIIconPosition.Top && position != UIIconPosition.Bottom)
                throw new ArgumentOutOfRangeException(nameof(position));
            iconPosition = position;
            if (icon == null)
            {
                var root = new GameObject("Icon", typeof(RectTransform));
                root.transform.SetParent(Root.transform, false);
                icon = root.AddComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = label.color;
            }
            icon.sprite = sprite;
            UpdateIconLayout();
            return this;
        }
        public UIButton BindText(UIState<string> state)
        {
            Lifetime.Own(state.Subscribe(value => { if (Root != null) SetText(value); }));
            return this;
        }
        internal void Selected(bool selected)
        {
            var style = selected ? selectedStyle : normalStyle;
            if (image.colorStyleSetting == style) return;
            image.colorStyleSetting = style;
            image.ColorState = button.isInteractable ? KImage.ColorSelector.Inactive : KImage.ColorSelector.Disabled;
        }
        internal void SetText(string text)
        {
            if (label.text != text) label.text = text;
            if (icon != null && iconHasLabel != !string.IsNullOrWhiteSpace(text)) UpdateIconLayout();
        }
        private void UpdateIconLayout()
        {
            iconHasLabel = !string.IsNullOrWhiteSpace(label.text);
            label.gameObject.SetActive(iconHasLabel);
            var rect = icon.rectTransform;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(18f, 18f);
            var layout = Root.GetComponent<LayoutElement>();
            if (iconHasLabel && (iconPosition == UIIconPosition.Top || iconPosition == UIIconPosition.Bottom))
            {
                if (!heightBeforeVerticalIcon.HasValue)
                {
                    heightBeforeVerticalIcon = layout.preferredHeight;
                    verticalIconHeight = Mathf.Max(64f, layout.preferredHeight);
                    layout.preferredHeight = verticalIconHeight;
                }
                bool top = iconPosition == UIIconPosition.Top;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, top ? 1f : 0f);
                rect.anchoredPosition = new Vector2(0f, top ? -17f : 17f);
                label.rectTransform.offsetMin = new Vector2(4f, top ? 4f : 32f);
                label.rectTransform.offsetMax = new Vector2(-4f, top ? -32f : -4f);
                return;
            }
            if (heightBeforeVerticalIcon.HasValue)
            {
                if (layout.preferredHeight == verticalIconHeight) layout.preferredHeight = heightBeforeVerticalIcon.Value;
                heightBeforeVerticalIcon = null;
            }
            bool right = iconHasLabel && iconPosition == UIIconPosition.Right;
            rect.anchorMin = rect.anchorMax = !iconHasLabel ? new Vector2(0.5f, 0.5f)
                : new Vector2(right ? 1f : 0f, 0.5f);
            rect.anchoredPosition = !iconHasLabel ? Vector2.zero : new Vector2(right ? -18f : 18f, 0f);
            label.rectTransform.offsetMin = new Vector2(iconHasLabel && !right ? 34f : 4f, 0f);
            label.rectTransform.offsetMax = new Vector2(right ? -34f : -4f, 0f);
        }
    }
}
