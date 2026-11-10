using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CykModUI
{
    public static class UI
    {
        private static readonly Dictionary<string, UIPageScreen> open = new Dictionary<string, UIPageScreen>();

        public static UIHandle Open(UIPage page, Transform parent = null)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            if (string.IsNullOrWhiteSpace(page.Id)) throw new ArgumentException("A namespaced page Id is required.");
            if (open.TryGetValue(page.Id, out var existing) && existing != null && !existing.IsClosing)
            {
                existing.transform.SetAsLastSibling();
                return new UIHandle(existing);
            }
            parent = parent != null ? parent : GameScreenManager.Instance?.ssOverlayCanvas?.transform;
            if (parent == null) throw new InvalidOperationException("Open pages after the game UI is initialized.");
            InputIntegration.Install();
            var root = new GameObject(page.Id, typeof(RectTransform));
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            UIBuilder.Stretch(root.GetComponent<RectTransform>());
            root.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.4f);
            var screen = root.AddComponent<UIPageScreen>();
            try
            {
                screen.Initialize(page);
                open[page.Id] = screen;
                root.SetActive(true);
                screen.Activate();
                screen.NotifyOpened();
                return new UIHandle(screen);
            }
            catch
            {
                screen.Close();
                throw;
            }
        }

        internal static void Forget(string id, UIPageScreen screen)
        {
            if (id != null && open.TryGetValue(id, out var current) && current == screen) open.Remove(id);
        }
    }

    public sealed class UIPageScreen : KScreen
    {
        private UIPage page;
        private UIWindow window;
        private readonly UILifetime lifetime = new UILifetime();
        private bool opened;
        public bool IsClosing { get; private set; }

        internal void Initialize(UIPage definition)
        {
            page = definition;
            activateOnSpawn = false;
            ConsumeMouseScroll = true;
            if (page.Theme == null) throw new ArgumentException("Page Theme must not be null.");
            window = UIBuilder.CreateWindow(transform, "Window", page.Title, page.Size,
                page.Id, page.LayoutStore, Close);
            var frame = window.Root.GetComponent<Image>();
            UIBuilder.ApplyOniSprite(frame, "web_box", page.Theme.Background, Image.Type.Sliced, false);
            frame.pixelsPerUnitMultiplier = 2f;
            var header = window.Root.transform.Find("Header");
            header.GetComponent<Image>().color = page.Theme.Header;
            var headerRect = header.GetComponent<RectTransform>();
            headerRect.sizeDelta = new Vector2(-12f, page.Theme.HeaderHeight);
            headerRect.anchoredPosition = new Vector2(0f, -6f);
            window.Scroll.viewport.offsetMax = new Vector2(-8f, -page.Theme.HeaderHeight - 14f);
            window.Scroll.viewport.GetComponent<Image>().color = page.Theme.ContentBackground;
            var title = header.Find("Title").GetComponent<TMPro.TextMeshProUGUI>();
            title.fontSize = page.Theme.HeaderFontSize;
            title.color = page.Theme.HeaderText;
            title.fontStyle = TMPro.FontStyles.Bold;
            var close = header.Find("Close").GetComponent<KImage>();
            close.colorStyleSetting = page.Theme.ButtonStyle();
            close.ColorState = KImage.ColorSelector.Inactive;
            var layout = window.Content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = page.Theme.Spacing;
            layout.padding = new RectOffset(page.Theme.Padding, page.Theme.Padding, page.Theme.Padding, page.Theme.Padding);
            page.Build(new UIContainer(window.Content, page.Theme, lifetime));
        }

        internal void NotifyOpened() { opened = true; page.OnOpened(); }

        public void Close()
        {
            if (IsClosing) return;
            Release();
            if (IsActive()) Deactivate();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Release()
        {
            if (IsClosing) return;
            IsClosing = true;
            UI.Forget(page?.Id, this);
            try
            {
                if (window != null && window.Root != null)
                    WindowDrag.SaveLayout(page.Id, window.Rect, page.LayoutStore);
            }
            catch (Exception error) { Debug.LogException(error); }
            try { lifetime.Dispose(); } catch (Exception error) { Debug.LogException(error); }
            if (opened)
            {
                opened = false;
                try { page.OnClosed(); } catch (Exception error) { Debug.LogException(error); }
            }
        }

        public override void OnKeyDown(KButtonEvent e)
        {
            if (e.Consumed) return;
            if (!InputIntegration.IsTextInputFocused && e.TryConsume(global::Action.Escape)) { Close(); return; }
            // A page is modal. Klei controls still receive Unity pointer events.
            e.Consumed = true;
        }

        public override void OnKeyUp(KButtonEvent e) { e.Consumed = true; }
        protected override void OnForcedCleanUp() { Release(); base.OnForcedCleanUp(); }
        protected override void OnCleanUp() { Release(); base.OnCleanUp(); }
    }
}
