using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CykModUI
{
    public sealed class UITab
    {
        public string Title { get; }
        internal System.Action<UIContainer> Build { get; }
        public UITab(string title, System.Action<UIContainer> build)
        { Title = title; Build = build ?? throw new ArgumentNullException(nameof(build)); }
    }

    /// <summary>Layout, theme and lifetime are inherited by nested containers.</summary>
    public sealed partial class UIContainer
    {
        public Transform Root { get; }
        public UITheme Theme { get; }
        internal UILifetime Lifetime { get; }
        internal UIContainer(Transform root, UITheme theme, UILifetime lifetime)
        { Root = root; Theme = theme; Lifetime = lifetime; }

        public UIText Text(string value)
        {
            var text = UIBuilder.CreateText("Text", Root, value ?? "", Theme.FontSize, TextAlignmentOptions.MidlineLeft);
            text.color = Theme.Text;
            text.richText = false;
            var layout = text.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = Theme.LineHeight;
            layout.flexibleWidth = 1f;
            return new UIText(text, Lifetime);
        }

        public UIText Heading(string value)
        {
            var label = Text(value);
            label.Text.fontSize = Theme.HeadingSize;
            label.Text.fontStyle = FontStyles.Bold;
            label.Text.color = Theme.HeadingText;
            return label;
        }

        public UIButton Button(string title, System.Action onClick)
        {
            var root = UIBuilder.CreateStyledButton("Button", Root, string.IsNullOrEmpty(title) ? " " : title,
                null, Theme.ButtonStyle());
            var label = root.GetComponentInChildren<TextMeshProUGUI>();
            label.fontSize = Theme.FontSize;
            label.color = Theme.ButtonText;
            label.richText = false;
            var layout = root.AddComponent<LayoutElement>();
            layout.preferredHeight = Theme.ControlHeight;
            layout.flexibleWidth = 1f;
            var button = root.GetComponent<KButton>();
            System.Action action = () => { if (!Lifetime.IsDisposed) onClick?.Invoke(); };
            button.onClick += action;
            Lifetime.OnDispose(() => { if (button != null) button.onClick -= action; });
            return new UIButton(root, Theme, Lifetime);
        }

        public UIButton IconButton(string icon, System.Action onClick, string tooltip = null)
        {
            return CreateIconButton(onClick, tooltip, button => button.Icon(icon));
        }

        public UIButton IconButton(Sprite icon, System.Action onClick, string tooltip = null)
        {
            return CreateIconButton(onClick, tooltip, button => button.Icon(icon));
        }

        private UIButton CreateIconButton(System.Action onClick, string tooltip, System.Action<UIButton> configure)
        {
            UIButton result = null;
            Row(row =>
            {
                result = row.Button(" ", onClick);
                configure(result);
                result.Width(Theme.ControlHeight);
                if (!string.IsNullOrEmpty(tooltip)) result.Tooltip(tooltip);
            });
            return result;
        }

        public UIButton Toggle(string title, UIState<bool> state)
        {
            var button = Button(title, () => state.Value = !state.Value);
            Lifetime.Own(state.Subscribe(value =>
            {
                if (button.Root == null) return;
                button.Selected(value);
                button.SetText(title + (value ? "：开启" : "：关闭"));
            }));
            return button;
        }

        public UIContainer Column(System.Action<UIContainer> build) => Group(false, 0, null, build);
        public UIContainer Row(System.Action<UIContainer> build) => Group(true, 0, null, build);
        public UIContainer Section(string title, System.Action<UIContainer> build, string description = null)
        {
            return Group(false, Theme.Padding, Theme.Surface, section =>
            {
                section.Heading(title);
                if (!string.IsNullOrEmpty(description))
                {
                    var caption = section.Text(description).Color(Theme.Muted);
                    caption.Text.fontSize = Mathf.Max(12, Theme.FontSize - 1);
                }
                build(section);
            });
        }

        private UIContainer Group(bool horizontal, int padding, Color? background, System.Action<UIContainer> build)
        {
            var root = new GameObject(horizontal ? "Row" : "Column", typeof(RectTransform));
            root.SetActive(false);
            root.transform.SetParent(Root, false);
            if (background.HasValue)
            {
                var image = root.AddComponent<Image>();
                image.color = background.Value;
                image.raycastTarget = false;
            }
            var layout = horizontal ? (HorizontalOrVerticalLayoutGroup)root.AddComponent<HorizontalLayoutGroup>()
                : root.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = Theme.Spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = !horizontal;
            layout.childForceExpandHeight = false;
            root.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var scope = new UILifetime();
            Lifetime.Own(scope);
            var container = new UIContainer(root.transform, Theme, scope);
            try { build(container); }
            catch
            {
                try { scope.Dispose(); } finally { UnityEngine.Object.Destroy(root); }
                throw;
            }
            root.SetActive(true);
            return container;
        }

        public void Code(string code)
        {
            Foldout("调用示例", body => body.Group(false, Theme.Padding, Theme.InputBackground, block =>
            {
                var text = block.Text(code);
                text.Text.fontSize = Mathf.Max(10, Theme.FontSize - 2);
                text.Color(Theme.Muted);
            }));
        }

        public UIElement Foldout(string title, System.Action<UIContainer> build, bool expanded = false)
        {
            UILazyValue<UIContainer> body = null;
            UIContainer host = null;
            bool isExpanded = false;
            UIButton toggle = null;
            void Select(bool next)
            {
                if (next)
                {
                    _ = body.Value;
                }
                if (host.Root.gameObject.activeSelf != next) host.Root.gameObject.SetActive(next);
                isExpanded = next;
                toggle.SetText((next ? "− " : "+ ") + title);
            }
            toggle = Button("+ " + title, () => Select(!isExpanded));
            // Reserve a hidden sibling so late construction keeps document order.
            host = Column(_ => { });
            host.Root.gameObject.SetActive(false);
            body = new UILazyValue<UIContainer>(() => host.Column(build));
            toggle.Height(32f);
            if (expanded) Select(true);
            return toggle;
        }

        public void Tabs(params UITab[] tabs)
        {
            if (tabs == null || tabs.Length == 0) return;
            for (int i = 0; i < tabs.Length; i++)
                if (tabs[i] == null) throw new ArgumentException("Tabs must not contain null entries.");
            var selected = new UIState<int>(0);
            var buttons = new UIButton[tabs.Length];
            Group(true, 4, Theme.Surface, nav =>
            {
                for (int i = 0; i < tabs.Length; i++)
                {
                    int index = i;
                    buttons[i] = nav.Button(tabs[i].Title, () => selected.Value = index);
                }
            });
            var host = Column(_ => { });
            var bodies = new UILazyValue<UIContainer>[tabs.Length];
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                bodies[i] = new UILazyValue<UIContainer>(() => host.Column(tabs[index].Build));
            }
            int previous = -1;
            Lifetime.Own(selected.Subscribe(index =>
            {
                // Construct successfully before hiding the previous page.
                UIContainer body;
                try { body = bodies[index].Value; }
                catch { if (previous >= 0) selected.Value = previous; throw; }
                if (previous >= 0 && previous != index)
                {
                    bodies[previous].Value.Root.gameObject.SetActive(false);
                    buttons[previous].Selected(false);
                }
                if (!body.Root.gameObject.activeSelf) body.Root.gameObject.SetActive(true);
                buttons[index].Selected(true);
                previous = index;
            }));
        }

        public UIElement Number(string title, UIState<float> state, float min = 0f, float max = 1000f, bool integer = false)
        {
            if (float.IsNaN(min) || float.IsNaN(max) || float.IsInfinity(min) || float.IsInfinity(max) || min > max)
                throw new ArgumentException("Number range must be finite and ordered.");
            if (integer)
            {
                min = Mathf.Ceil(min);
                max = Mathf.Floor(max);
                if (min > max) throw new ArgumentException("Number range contains no integers.");
            }
            Text(title).Color(Theme.Muted);
            var input = CreateInput("Number", "");
            var number = input.gameObject.AddComponent<NumberInputField>();
            number.Configure(input, min, max, integer);
            input.caretColor = Theme.Text;
            input.selectionColor = Theme.Selection;
            Lifetime.Own(state.Subscribe(value =>
            {
                if (input == null) return;
                number.SetAmount(float.IsNaN(value) ? min : value);
                state.Value = number.currentValue;
            }));
            System.Action commit = () => { if (!Lifetime.IsDisposed) state.Value = number.currentValue; };
            number.onEndEdit += commit;
            Lifetime.OnDispose(() => { if (number != null) number.onEndEdit -= commit; });
            return new UIElement(input.gameObject, Lifetime);
        }

        public UIElement TextField(string title, UIState<string> state, int maxLength = 80)
        {
            if (maxLength <= 0) throw new ArgumentOutOfRangeException(nameof(maxLength));
            Text(title).Color(Theme.Muted);
            var input = CreateInput("TextField", "");
            input.contentType = TMP_InputField.ContentType.Standard;
            input.characterLimit = maxLength;
            var guard = input.gameObject.AddComponent<TextInputGuard>();
            guard.Configure(input, outline: input.GetComponent<Outline>());
            guard.SetSelectionColor(Theme.Selection);
            input.caretColor = Theme.Text;
            Lifetime.Own(state.Subscribe(value =>
            {
                if (input == null) return;
                string normalized = value ?? "";
                if (normalized.Length > maxLength) normalized = normalized.Substring(0, maxLength);
                input.SetTextWithoutNotify(normalized);
                state.Value = normalized;
            }));
            UnityEngine.Events.UnityAction<string> commit = value => { if (!Lifetime.IsDisposed) state.Value = value; };
            input.onEndEdit.AddListener(commit);
            Lifetime.OnDispose(() => { if (input != null) input.onEndEdit.RemoveListener(commit); });
            return new UIElement(input.gameObject, Lifetime);
        }

        private KInputTextField CreateInput(string name, string value)
        {
            var input = InputBuilder.CreateKNumberInput(Root, name, value, 260f, Theme.ControlHeight,
                Theme.FontSize, TextAlignmentOptions.MidlineLeft, Theme.Border, "web_box",
                Theme.InputBackground, Theme.Text, new Vector2(10f, 4f), true);
            input.GetComponent<Outline>().effectColor = Theme.Accent;
            return input;
        }

        public void OnDispose(System.Action cleanup) => Lifetime.OnDispose(cleanup);
    }
}
