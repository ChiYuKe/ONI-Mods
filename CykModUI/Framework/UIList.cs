using System;
using System.Collections.Generic;
using UnityEngine;

namespace CykModUI
{
    public sealed partial class UIContainer
    {
        public UIList<T> List<T>(UIState<IReadOnlyList<T>> state, Func<T, string> key, System.Action<UIContainer, T> build)
        {
            var column = Column(_ => { });
            var list = new UIList<T>(column, key, build);
            Lifetime.Own(list);
            Lifetime.Own(state.Subscribe(list.SetItems));
            return list;
        }
    }

    /// <summary>Stable keys preserve unchanged rows; changed/removed rows release their bindings.</summary>
    public sealed class UIList<T> : IDisposable
    {
        private readonly UIContainer container;
        private readonly Func<T, string> key;
        private readonly System.Action<UIContainer, T> build;
        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
        private readonly List<string> keys = new List<string>();
        private readonly HashSet<string> active = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> removed = new List<string>();
        private bool disposed;

        internal UIList(UIContainer container, Func<T, string> key, System.Action<UIContainer, T> build)
        {
            this.container = container;
            this.key = key ?? throw new ArgumentNullException(nameof(key));
            this.build = build ?? throw new ArgumentNullException(nameof(build));
        }

        public void SetItems(IReadOnlyList<T> items)
        {
            if (disposed) return;
            if (items == null) throw new ArgumentNullException(nameof(items));
            keys.Clear();
            active.Clear();
            removed.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                string id = key(items[i]);
                if (string.IsNullOrEmpty(id) || !active.Add(id)) throw new ArgumentException("List keys must be nonempty and unique.");
                keys.Add(id);
            }
            for (int i = 0; i < items.Count; i++)
            {
                var id = keys[i];
                if (!entries.TryGetValue(id, out var entry) || !EqualityComparer<T>.Default.Equals(entry.Item, items[i]))
                {
                    var scope = new UILifetime();
                    var root = new GameObject("Item." + id, typeof(RectTransform));
                    root.SetActive(false);
                    root.transform.SetParent(container.Root, false);
                    UIBuilder.AddVerticalContainer(root, container.Theme.Spacing, 0, 0, 0, 0);
                    try { build(new UIContainer(root.transform, container.Theme, scope), items[i]); }
                    catch { try { scope.Dispose(); } finally { UnityEngine.Object.Destroy(root); } throw; }
                    entry?.Dispose();
                    entry = new Entry(items[i], root, scope);
                    entries[id] = entry;
                    root.SetActive(true);
                }
                if (entry.Root.transform.GetSiblingIndex() != i) entry.Root.transform.SetSiblingIndex(i);
            }
            foreach (var pair in entries)
                if (!active.Contains(pair.Key)) { pair.Value.Dispose(); removed.Add(pair.Key); }
            foreach (var id in removed) entries.Remove(id);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            var errors = new List<Exception>();
            foreach (var entry in entries.Values)
                try { entry.Dispose(); } catch (Exception error) { errors.Add(error); }
            entries.Clear();
            if (errors.Count > 0) throw new AggregateException(errors);
        }

        private sealed class Entry : IDisposable
        {
            public T Item { get; }
            public GameObject Root { get; }
            private readonly UILifetime lifetime;
            public Entry(T item, GameObject root, UILifetime lifetime) { Item = item; Root = root; this.lifetime = lifetime; }
            public void Dispose() { try { lifetime.Dispose(); } finally { if (Root != null) { Root.SetActive(false); UnityEngine.Object.Destroy(Root); } } }
        }
    }
}
