using UnityEngine;

namespace CykModUI
{
    /// <summary>One page definition; the framework owns the KScreen and its bindings.</summary>
    public abstract class UIPage
    {
        public abstract string Id { get; }
        public abstract string Title { get; }
        public virtual Vector2 Size => new Vector2(760f, 680f);
        public UITheme Theme { get; set; } = new UITheme();
        public IWindowLayoutStore LayoutStore { get; set; }
        public abstract void Build(UIContainer ui);
        public virtual void OnOpened() { }
        public virtual void OnClosed() { }
    }

    public sealed class UIHandle
    {
        private readonly UIPageScreen screen;
        internal UIHandle(UIPageScreen screen) { this.screen = screen; }
        public bool IsOpen => screen != null && !screen.IsClosing;
        public void Close() { if (screen != null) screen.Close(); }
    }
}
