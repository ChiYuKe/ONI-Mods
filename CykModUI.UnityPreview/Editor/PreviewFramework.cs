using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace CykModUI.UnityPreview
{
    // Editor backend: no KScreen, game bootstrap, Harmony or play mode required.
    public abstract class UIPage
    {
        public abstract string Id { get; }
        public abstract string Title { get; }
        public virtual Vector2 Size => new Vector2(820f, 740f);
        public UITheme Theme { get; set; } = new UITheme();
        public abstract void Build(UIContainer ui);
        public virtual void OnOpened() { }
    }

    public static class UI
    {
        public static UIPreviewWindow Open(UIPage page)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            bool alreadyOpen = Resources.FindObjectsOfTypeAll<UIPreviewWindow>().Length > 0;
            var window = EditorWindow.GetWindow<UIPreviewWindow>();
            window.titleContent = new GUIContent("CykModUI 预览");
            window.minSize = new Vector2(420f, 420f);
            if (!alreadyOpen) window.position = new Rect(new Vector2(100f, 100f), page.Size);
            window.SetPage(page);
            window.Show();
            return window;
        }
    }

    public sealed class UIPreviewWindow : EditorWindow
    {
        private UIPage page;
        private UILifetime lifetime;

        [MenuItem("Tools/CykModUI/打开控件预览")]
        public static void OpenGallery() => UI.Open(new GalleryPage());

        [MenuItem("Tools/CykModUI/打开空面板")]
        public static void OpenEmpty() => UI.Open(new EmptyPanelPage());

        public void CreateGUI() { if (page == null) page = new GalleryPage(); Render(); }
        internal void SetPage(UIPage definition) { page = definition; Render(); }
        public void RefreshPreview() => Render();

        private void OnDisable() => Release();
        private void Release()
        {
            try { lifetime?.Dispose(); } catch (Exception error) { Debug.LogException(error); }
            lifetime = null;
        }

        private void Render()
        {
            if (page == null) return;
            Release();
            rootVisualElement.Clear();
            lifetime = new UILifetime();
            var toolbar = new Toolbar();
            toolbar.Add(new ToolbarButton(() => SetPage(new GalleryPage())) { text = "控件与容器" });
            toolbar.Add(new ToolbarButton(() => SetPage(new EmptyPanelPage())) { text = "空面板" });
            toolbar.Add(new ToolbarButton(RefreshPreview) { text = "重新构建" });
            rootVisualElement.Add(toolbar);
            var theme = page.Theme;
            var frame = new VisualElement { name = "CykModUIFrame" };
            frame.style.flexGrow = 1;
            UIStyle.Skin(frame, "web_box", theme.Background);
            UIStyle.Padding(frame, 8);
            frame.style.paddingTop = 6;
            rootVisualElement.Add(frame);
            var header = new VisualElement { name = "Header" };
            header.style.flexDirection = FlexDirection.Row;
            header.style.height = theme.HeaderHeight;
            header.style.minHeight = theme.HeaderHeight;
            header.style.backgroundColor = theme.Header;
            header.style.alignItems = Align.Center;
            header.style.marginLeft = header.style.marginRight = -2;
            header.style.paddingLeft = 12;
            header.style.paddingRight = 6;
            frame.Add(header);
            var title = new Label(page.Title);
            title.style.color = theme.HeaderText;
            title.style.fontSize = theme.HeaderFontSize;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.flexGrow = 1;
            header.Add(title);
            var close = new UIButton("", Close, theme, lifetime).Icon("cancel");
            close.Root.style.flexGrow = close.Root.style.flexShrink = 0;
            close.Root.style.width = 28;
            close.Root.style.height = close.Root.style.minHeight = 26;
            close.Tooltip("关闭");
            header.Add(close.Root);
            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "Content" };
            scroll.style.flexGrow = 1;
            scroll.style.marginTop = 8;
            scroll.style.backgroundColor = theme.ContentBackground;
            UIStyle.Padding(scroll.contentContainer, theme.Padding);
            frame.Add(scroll);
            try
            {
                page.Build(new UIContainer(scroll.contentContainer, theme, lifetime));
                page.OnOpened();
            }
            catch { Release(); throw; }
        }
    }

    public class UIElement
    {
        public VisualElement Root { get; }
        internal readonly UILifetime Lifetime;
        internal UIElement(VisualElement root, UILifetime lifetime) { Root = root; Lifetime = lifetime; }
        public UIElement Width(float width) { Root.style.width = width; Root.style.flexGrow = 0; return this; }
        public UIElement Height(float height) { Root.style.height = height; return this; }
        public UIElement Grow() { Root.style.flexGrow = 1; return this; }
        public UIElement Tooltip(string text) { Root.tooltip = text; return this; }
        public UIElement Visible(bool visible) { Root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None; return this; }
        public UIElement BindVisible(UIState<bool> state)
        { Lifetime.Own(state.Subscribe(value => Visible(value))); return this; }
    }

    public sealed class UIText : UIElement
    {
        public Label Text { get; }
        internal UIText(Label label, UILifetime lifetime) : base(label, lifetime) { Text = label; }
        public UIText Color(Color color) { Text.style.color = color; return this; }
        public UIText Bind<T>(UIState<T> state, Func<T, string> format)
        { Lifetime.Own(state.Subscribe(value => Text.text = format(value))); return this; }
    }

    public sealed class UIButton : UIElement
    {
        private readonly UnityEngine.UIElements.Button button;
        private readonly Label label;
        private readonly UITheme theme;
        private Image icon;
        private UIIconPosition iconPosition;
        private bool primary;
        private bool hovered;

        internal UIButton(string title, System.Action click, UITheme theme, UILifetime lifetime)
            : base(new UnityEngine.UIElements.Button(), lifetime)
        {
            this.theme = theme;
            button = (UnityEngine.UIElements.Button)Root;
            UIStyle.Button(button, theme);
            label = new Label(title ?? "");
            label.pickingMode = PickingMode.Ignore;
            label.style.color = theme.ButtonText;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.flexGrow = 1;
            button.Add(label);
            System.Action handler = () => { if (!lifetime.IsDisposed) click?.Invoke(); };
            button.clicked += handler;
            lifetime.OnDispose(() => button.clicked -= handler);
            button.RegisterCallback<MouseEnterEvent>(_ => { hovered = true; Paint(); });
            button.RegisterCallback<MouseLeaveEvent>(_ => { hovered = false; Paint(); });
        }
        private void Paint()
        {
            var color = primary ? (hovered ? theme.SelectedHover : theme.Selected)
                : (hovered ? theme.ButtonHover : theme.Button);
            UIStyle.Tint(button, color);
        }
        public UIButton Primary() { SetSelected(true); return this; }
        internal void SetSelected(bool selected) { primary = selected; Paint(); }
        public UIButton Enabled(bool enabled) { Root.SetEnabled(enabled); Root.style.opacity = enabled ? 1f : 0.5f; return this; }
        public UIButton BindEnabled(UIState<bool> state) { Lifetime.Own(state.Subscribe(value => Enabled(value))); return this; }
        public UIButton BindText(UIState<string> state) { Lifetime.Own(state.Subscribe(SetText)); return this; }
        internal void SetText(string text) { label.text = text ?? ""; if (icon != null) ArrangeIcon(); }
        public UIButton Icon(string name) => Icon(name, UIIconPosition.Left);
        public UIButton Icon(string name, UIIconPosition position)
        {
            var sprite = UIStyle.Sprite(name);
            if (sprite == null) throw new ArgumentException("图标不存在：" + name);
            return Icon(sprite, position);
        }
        public UIButton Icon(Sprite sprite) => Icon(sprite, UIIconPosition.Left);
        public UIButton Icon(Sprite sprite, UIIconPosition position)
        {
            if (sprite == null) throw new ArgumentNullException(nameof(sprite));
            if (position < UIIconPosition.Left || position > UIIconPosition.Bottom) throw new ArgumentOutOfRangeException(nameof(position));
            iconPosition = position;
            if (icon == null)
            {
                icon = new Image { pickingMode = PickingMode.Ignore, name = "Icon" };
                icon.style.width = icon.style.height = 18;
                icon.style.flexShrink = 0;
                icon.tintColor = theme.ButtonText;
                button.Add(icon);
            }
            icon.sprite = sprite;
            ArrangeIcon();
            return this;
        }
        private void ArrangeIcon()
        {
            bool hasText = !string.IsNullOrWhiteSpace(label.text);
            bool vertical = hasText && (iconPosition == UIIconPosition.Top || iconPosition == UIIconPosition.Bottom);
            label.style.display = hasText ? DisplayStyle.Flex : DisplayStyle.None;
            button.style.height = vertical ? Mathf.Max(64, theme.ControlHeight) : theme.ControlHeight;
            button.style.flexDirection = vertical ? FlexDirection.Column : FlexDirection.Row;
            button.style.justifyContent = Justify.Center;
            button.style.alignItems = Align.Center;
            label.style.flexGrow = vertical ? 0 : 1;
            icon.style.marginLeft = icon.style.marginRight = 0;
            icon.style.marginTop = icon.style.marginBottom = 0;
            if (iconPosition == UIIconPosition.Left || iconPosition == UIIconPosition.Top) icon.SendToBack();
            else icon.BringToFront();
            if (hasText && iconPosition == UIIconPosition.Left) icon.style.marginRight = 8;
            if (hasText && iconPosition == UIIconPosition.Right) icon.style.marginLeft = 8;
            if (vertical && iconPosition == UIIconPosition.Top) icon.style.marginBottom = 6;
            if (vertical && iconPosition == UIIconPosition.Bottom) icon.style.marginTop = 6;
        }
    }

    public sealed class UITab
    {
        public string Title { get; }
        internal readonly System.Action<UIContainer> Build;
        public UITab(string title, System.Action<UIContainer> build) { Title = title; Build = build; }
    }

    public sealed partial class UIContainer
    {
        public VisualElement Root { get; }
        public UITheme Theme { get; }
        private readonly UILifetime lifetime;
        internal UIContainer(VisualElement root, UITheme theme, UILifetime lifetime)
        { Root = root; Theme = theme; this.lifetime = lifetime; }
        private void Add(VisualElement element)
        {
            element.style.marginTop = Root.childCount > 0 && Root.style.flexDirection.value != FlexDirection.Row ? Theme.Spacing : 0;
            if (Root.style.flexDirection.value == FlexDirection.Row && Root.childCount > 0) element.style.marginLeft = Theme.Spacing;
            Root.Add(element);
        }
        public UIText Text(string text)
        {
            var label = new Label(text ?? "");
            label.enableRichText = false;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.color = Theme.Text;
            label.style.fontSize = Theme.FontSize;
            label.style.minHeight = Theme.LineHeight;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.style.flexGrow = Root.style.flexDirection.value == FlexDirection.Row ? 1 : 0;
            Add(label);
            return new UIText(label, lifetime);
        }
        public UIText Heading(string text)
        {
            var label = Text(text);
            label.Text.style.fontSize = Theme.HeadingSize;
            label.Text.style.unityFontStyleAndWeight = FontStyle.Bold;
            return label.Color(Theme.HeadingText);
        }
        public UIButton Button(string title, System.Action click)
        {
            var button = new UIButton(title, click, Theme, lifetime);
            Add(button.Root);
            return button;
        }
        public UIButton IconButton(string icon, System.Action click, string tooltip = null)
        {
            var button = Button("", click).Icon(icon);
            button.Root.style.alignSelf = Align.FlexStart;
            button.Width(Theme.ControlHeight);
            button.Tooltip(tooltip);
            return button;
        }
        public UIButton Toggle(string title, UIState<bool> state)
        {
            var button = Button(title, () => state.Value = !state.Value);
            lifetime.Own(state.Subscribe(value => { button.SetSelected(value); button.SetText(title + (value ? "：开启" : "：关闭")); }));
            return button;
        }
        public UIContainer Column(System.Action<UIContainer> build) => Group(false, build);
        public UIContainer Row(System.Action<UIContainer> build) => Group(true, build);
        private UIContainer Group(bool row, System.Action<UIContainer> build)
        {
            var root = new VisualElement();
            root.style.flexDirection = row ? FlexDirection.Row : FlexDirection.Column;
            root.style.flexGrow = 1;
            root.style.flexShrink = 0;
            var childScope = new UILifetime();
            lifetime.Own(childScope);
            var group = new UIContainer(root, Theme, childScope);
            Add(root);
            build(group);
            return group;
        }
        public UIContainer Section(string title, System.Action<UIContainer> build, string description = null)
        {
            var section = Column(body =>
            {
                body.Heading(title);
                if (!string.IsNullOrEmpty(description)) body.Text(description).Color(Theme.Muted);
                build(body);
            });
            section.Root.style.backgroundColor = Theme.Surface;
            UIStyle.Padding(section.Root, Theme.Padding);
            return section;
        }
        public UIElement TextField(string title, UIState<string> state, int maxLength = 80)
        {
            Text(title).Color(Theme.Muted);
            var field = new UnityEngine.UIElements.TextField { isDelayed = true, maxLength = maxLength };
            UIStyle.Field(field, Theme);
            Add(field);
            lifetime.Own(state.Subscribe(value =>
            {
                string normalized = value ?? "";
                if (normalized.Length > maxLength) normalized = normalized.Substring(0, maxLength);
                field.SetValueWithoutNotify(normalized);
                state.Value = normalized;
            }));
            EventCallback<ChangeEvent<string>> change = e => state.Value = e.newValue;
            field.RegisterValueChangedCallback(change);
            lifetime.OnDispose(() => field.UnregisterValueChangedCallback(change));
            return new UIElement(field, lifetime);
        }
        public UIElement Number(string title, UIState<float> state, float min = 0, float max = 1000, bool integer = false)
        {
            if (min > max || float.IsNaN(min) || float.IsNaN(max) || float.IsInfinity(min) || float.IsInfinity(max))
                throw new ArgumentException("数值范围无效");
            if (integer) { min = Mathf.Ceil(min); max = Mathf.Floor(max); if (min > max) throw new ArgumentException("范围不含整数"); }
            Text(title).Color(Theme.Muted);
            var field = new FloatField { isDelayed = true, formatString = integer ? "0" : "0.###" };
            UIStyle.Field(field, Theme);
            Add(field);
            lifetime.Own(state.Subscribe(value =>
            {
                float normalized = Mathf.Clamp(float.IsNaN(value) ? min : value, min, max);
                if (integer) normalized = Mathf.Round(normalized);
                field.SetValueWithoutNotify(normalized);
                state.Value = normalized;
            }));
            EventCallback<ChangeEvent<float>> change = e => state.Value = e.newValue;
            field.RegisterValueChangedCallback(change);
            lifetime.OnDispose(() => field.UnregisterValueChangedCallback(change));
            return new UIElement(field, lifetime);
        }
        public UIElement Choice(string title, UIState<int> state, params string[] options)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (options == null || options.Length == 0)
                throw new ArgumentException("At least one option is required.", nameof(options));
            var group = Column(body =>
            {
                if (!string.IsNullOrEmpty(title)) body.Text(title).Color(Theme.Muted);
                var buttons = new UIButton[options.Length];
                body.Row(row =>
                {
                    for (int i = 0; i < buttons.Length; i++)
                    {
                        int index = i;
                        buttons[i] = row.Button(options[i], () => state.Value = index);
                    }
                });
                int selected = -1;
                body.lifetime.Own(state.Subscribe(value =>
                {
                    int next = value >= 0 && value < buttons.Length ? value : -1;
                    if (next == selected) return;
                    if (selected >= 0) buttons[selected].SetSelected(false);
                    if (next >= 0) buttons[next].SetSelected(true);
                    selected = next;
                }));
            });
            return new UIElement(group.Root, group.lifetime);
        }

        public UIElement Progress(string title, UIState<float> state, float max = 100f)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (!(max > 0f) || float.IsInfinity(max)) throw new ArgumentOutOfRangeException(nameof(max));
            var group = Column(body =>
            {
                var caption = body.Text("").Color(Theme.Muted);
                var track = new VisualElement { name = "progress-track", pickingMode = PickingMode.Ignore };
                track.style.height = 10f;
                track.style.flexShrink = 0;
                track.style.backgroundColor = Theme.InputBackground;
                body.Add(track);
                var fill = new VisualElement { name = "progress-fill", pickingMode = PickingMode.Ignore };
                fill.style.height = Length.Percent(100f);
                fill.style.backgroundColor = Theme.Accent;
                track.Add(fill);
                int shownPercent = -1;
                body.lifetime.Own(state.Subscribe(value =>
                {
                    float fraction = float.IsNaN(value) ? 0f : Mathf.Clamp01(value / max);
                    fill.style.width = Length.Percent(fraction * 100f);
                    int percent = Mathf.RoundToInt(fraction * 100f);
                    if (percent == shownPercent) return;
                    shownPercent = percent;
                    caption.Text.text = string.IsNullOrEmpty(title) ? percent + "%" : title + " · " + percent + "%";
                }));
            });
            return new UIElement(group.Root, group.lifetime);
        }

        public void Tabs(params UITab[] tabs)
        {
            if (tabs == null || tabs.Length == 0) return;
            var host = new VisualElement();
            var bodies = new VisualElement[tabs.Length];
            var buttons = new UIButton[tabs.Length];
            int previous = -1;
            void Select(int index)
            {
                if (bodies[index] == null)
                {
                    var body = new VisualElement();
                    host.Add(body);
                    var scope = new UILifetime(); lifetime.Own(scope);
                    tabs[index].Build(new UIContainer(body, Theme, scope));
                    bodies[index] = body;
                }
                if (previous >= 0) { bodies[previous].style.display = DisplayStyle.None; buttons[previous].SetSelected(false); }
                bodies[index].style.display = DisplayStyle.Flex;
                buttons[index].SetSelected(true);
                previous = index;
            }
            var nav = Row(row =>
            {
                for (int i = 0; i < tabs.Length; i++)
                {
                    int index = i;
                    buttons[i] = row.Button(tabs[i].Title, () => Select(index));
                }
            });
            UIStyle.Padding(nav.Root, 4);
            nav.Root.style.backgroundColor = Theme.Surface;
            Add(host);
            Select(0);
        }
        public void Code(string code)
        {
            Foldout("调用示例", body =>
            {
                UIStyle.Padding(body.Root, Theme.Padding);
                body.Root.style.backgroundColor = Theme.InputBackground;
                body.Text(code).Color(Theme.Muted).Text.style.fontSize = Mathf.Max(10, Theme.FontSize - 2);
            });
        }

        public UIElement Foldout(string title, System.Action<UIContainer> build, bool expanded = false)
        {
            UIContainer host = null;
            UIButton toggle = null;
            bool built = false;
            bool isExpanded = false;
            void Select(bool next)
            {
                if (next && !built)
                {
                    host.Column(build);
                    built = true;
                }
                isExpanded = next;
                host.Root.style.display = next ? DisplayStyle.Flex : DisplayStyle.None;
                toggle.SetText((next ? "− " : "+ ") + title);
            }
            toggle = Button("+ " + title, () => Select(!isExpanded));
            toggle.Root.name = "foldout-toggle";
            toggle.Root.style.height = toggle.Root.style.minHeight = 32f;
            host = Column(_ => { });
            Select(expanded);
            return toggle;
        }
        public void OnDispose(System.Action cleanup) => lifetime.OnDispose(cleanup);
    }

    internal static class UIStyle
    {
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        internal static Sprite Sprite(string name)
        {
            if (!sprites.TryGetValue(name, out var sprite))
            {
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprite/" + name + ".asset");
                sprites[name] = sprite;
            }
            return sprite;
        }
        internal static void Padding(VisualElement root, int padding)
        { root.style.paddingLeft = root.style.paddingRight = root.style.paddingTop = root.style.paddingBottom = padding; }
        internal static void Tint(VisualElement root, Color color)
        {
            if (root.style.backgroundImage.value.sprite != null) root.style.unityBackgroundImageTintColor = color;
            else root.style.backgroundColor = color;
        }
        internal static void Skin(VisualElement root, string name, Color color)
        {
            var sprite = Sprite(name);
            if (sprite != null)
            {
                root.style.backgroundImage = new StyleBackground(sprite);
                root.style.unitySliceScale = 0.5f;
            }
            Tint(root, color);
        }
        internal static void Button(UnityEngine.UIElements.Button button, UITheme theme)
        {
            button.style.height = theme.ControlHeight;
            button.style.minHeight = theme.ControlHeight;
            button.style.fontSize = theme.FontSize;
            button.style.color = theme.ButtonText;
            button.style.flexGrow = 1;
            button.style.marginLeft = button.style.marginRight = button.style.marginTop = button.style.marginBottom = 0;
            button.style.borderTopWidth = button.style.borderBottomWidth = button.style.borderLeftWidth = button.style.borderRightWidth = 0;
            Padding(button, 6);
            Skin(button, "web_button", theme.Button);
        }
        internal static void Field(VisualElement field, UITheme theme)
        {
            field.style.height = theme.ControlHeight;
            field.style.fontSize = theme.FontSize;
            field.style.marginLeft = field.style.marginRight = field.style.marginTop = field.style.marginBottom = 0;
            var input = field.Q<VisualElement>("unity-text-input");
            if (input == null) return;
            input.style.backgroundColor = theme.InputBackground;
            input.style.color = theme.Text;
            Padding(input, 6);
        }
    }
}
