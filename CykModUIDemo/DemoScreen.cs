using System.Collections.Generic;
using CykModUI;

namespace CykModUIDemo
{
    internal static class DemoScreen
    {
        private static readonly GalleryPage page = new GalleryPage { LayoutStore = new SessionLayoutStore() };
        public static void Show() => UI.Open(page);

        private sealed class SessionLayoutStore : IWindowLayoutStore
        {
            private readonly Dictionary<string, WindowLayout> values = new Dictionary<string, WindowLayout>();
            public bool TryLoad(string key, out WindowLayout layout) => values.TryGetValue(key, out layout);
            public void Save(string key, WindowLayout layout) => values[key] = layout;
        }
    }
}
