using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CykModUI.UnityPreview
{
    public sealed partial class UIContainer
    {
        public UIList<T> List<T>(UIState<IReadOnlyList<T>> state, Func<T, string> key, System.Action<UIContainer, T> build)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var host = Column(_ => { });
            var list = new UIList<T>(host.Root, Theme, key, build);
            host.OnDispose(list.Dispose);
            host.lifetime.Own(state.Subscribe(list.SetItems));
            return list;
        }

        public UICanvas Canvas(Vector2 size, float height, System.Action<UICanvas> build)
        {
            var viewport = new VisualElement { name = "CanvasViewport" };
            viewport.style.height = height;
            viewport.style.flexShrink = 0;
            viewport.style.overflow = Overflow.Hidden;
            viewport.style.backgroundColor = Theme.Button;
            Add(viewport);
            var canvas = new UICanvas(viewport, size, Theme, lifetime);
            build(canvas);
            canvas.Reset();
            return canvas;
        }
    }

    public sealed class UIList<T> : IDisposable
    {
        private readonly VisualElement host;
        private readonly UITheme theme;
        private readonly Func<T, string> key;
        private readonly System.Action<UIContainer, T> build;
        private readonly Dictionary<string, Row> rows = new Dictionary<string, Row>(StringComparer.Ordinal);
        private readonly HashSet<string> active = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> order = new List<string>();
        private readonly List<string> removed = new List<string>();
        private bool disposed;
        public VisualElement Root => host;

        internal UIList(VisualElement host, UITheme theme, Func<T, string> key, System.Action<UIContainer, T> build)
        {
            this.host = host;
            this.theme = theme;
            this.key = key ?? throw new ArgumentNullException(nameof(key));
            this.build = build ?? throw new ArgumentNullException(nameof(build));
        }

        public void SetItems(IReadOnlyList<T> items)
        {
            if (disposed) return;
            if (items == null) throw new ArgumentNullException(nameof(items));
            active.Clear();
            order.Clear();
            removed.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                string id = key(items[i]);
                if (string.IsNullOrEmpty(id) || !active.Add(id))
                    throw new ArgumentException("List keys must be nonempty and unique.");
                order.Add(id);
            }

            for (int i = 0; i < order.Count; i++)
            {
                var id = order[i];
                if (!rows.TryGetValue(id, out var row) || !EqualityComparer<T>.Default.Equals(row.Item, items[i]))
                {
                    var replacement = new Row(id, items[i]);
                    try { build(new UIContainer(replacement.Root, theme, replacement.Scope), replacement.Item); }
                    catch { replacement.Dispose(); throw; }
                    row?.Dispose();
                    rows[id] = row = replacement;
                }

                if (host.IndexOf(row.Root) != i)
                {
                    row.Root.RemoveFromHierarchy();
                    host.Insert(i, row.Root);
                }
                row.Root.style.marginTop = i == 0 ? 0f : theme.Spacing;
            }

            foreach (var pair in rows)
                if (!active.Contains(pair.Key)) removed.Add(pair.Key);
            foreach (var id in removed)
            {
                var row = rows[id];
                rows.Remove(id);
                row.Dispose();
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            var errors = new List<Exception>();
            foreach (var row in rows.Values)
                try { row.Dispose(); } catch (Exception error) { errors.Add(error); }
            rows.Clear();
            if (errors.Count > 0) throw new AggregateException(errors);
        }

        private sealed class Row : IDisposable
        {
            internal readonly T Item;
            internal readonly VisualElement Root;
            internal readonly UILifetime Scope = new UILifetime();

            internal Row(string id, T item)
            {
                Item = item;
                Root = new VisualElement { name = "Item." + id };
                Root.style.flexShrink = 0;
            }

            public void Dispose()
            {
                try { Scope.Dispose(); }
                finally { Root.RemoveFromHierarchy(); }
            }
        }
    }

    public sealed class UICanvas
    {
        private const float MinZoom = 0.55f;
        private const float MaxZoom = 2f;
        private const float ZoomStep = 0.12f;
        private readonly VisualElement viewport;
        private readonly Vector2 size;
        private readonly UITheme theme;
        private readonly UILifetime lifetime;
        private Vector2 offset;
        private float zoom = 1f;
        private int? pointer;
        public VisualElement Root { get; }

        internal UICanvas(VisualElement viewport, Vector2 size, UITheme theme, UILifetime lifetime)
        {
            this.viewport = viewport;
            this.size = size;
            this.theme = theme;
            this.lifetime = lifetime;

            Root = new VisualElement { name = "CanvasContent", pickingMode = PickingMode.Ignore };
            Root.style.position = Position.Absolute;
            Root.style.width = size.x;
            Root.style.height = size.y;
            Root.style.transformOrigin = new TransformOrigin(0f, 0f, 0f);
            Root.style.backgroundColor = theme.Surface;
            viewport.Add(Root);

            viewport.RegisterCallback<GeometryChangedEvent>(_ => Apply());
            viewport.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || pointer.HasValue) return;
                pointer = e.pointerId;
                viewport.CapturePointer(e.pointerId);
                e.StopPropagation();
            });
            viewport.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (pointer != e.pointerId) return;
                offset += (Vector2)e.deltaPosition;
                Apply();
                e.StopPropagation();
            });
            viewport.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.button != 0 || pointer != e.pointerId) return;
                pointer = null;
                viewport.ReleasePointer(e.pointerId);
                e.StopPropagation();
            });
            viewport.RegisterCallback<PointerCaptureOutEvent>(e =>
            {
                if (pointer == e.pointerId) pointer = null;
            });
            viewport.RegisterCallback<WheelEvent>(e =>
            {
                float next = Mathf.Clamp(zoom * (1f - Mathf.Sign(e.delta.y) * ZoomStep), MinZoom, MaxZoom);
                if (!Mathf.Approximately(e.delta.y, 0f) && next != zoom)
                {
                    Vector2 cursor = e.localMousePosition;
                    offset = cursor - (cursor - offset) * (next / zoom);
                    zoom = next;
                    Apply();
                }
                e.StopPropagation();
            });
        }

        public UIElement Node(string title, Vector2 position, Vector2 size, Color? color = null)
        {
            var label = new Label(title ?? "") { enableRichText = false, pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute;
            label.style.left = position.x;
            label.style.top = -position.y;
            label.style.width = size.x;
            label.style.height = size.y;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.fontSize = theme.FontSize;
            label.style.color = theme.ButtonText;
            label.style.backgroundColor = color ?? theme.Selected;
            UIStyle.Padding(label, 4);
            Root.Add(label);
            return new UIElement(label, lifetime);
        }

        public void Reset()
        {
            if (lifetime.IsDisposed) return;
            offset = Vector2.zero;
            zoom = 1f;
            Apply();
        }

        private void Apply()
        {
            if (lifetime.IsDisposed || float.IsNaN(viewport.layout.width) || float.IsNaN(viewport.layout.height)) return;
            offset.x = ClampAxis(offset.x, viewport.layout.width - size.x * zoom);
            offset.y = ClampAxis(offset.y, viewport.layout.height - size.y * zoom);
            Root.style.left = offset.x;
            Root.style.top = offset.y;
            Root.style.scale = new Scale(new Vector3(zoom, zoom, 1f));
        }

        private static float ClampAxis(float position, float freeSpace)
        {
            return freeSpace >= 0f ? freeSpace * 0.5f : Mathf.Clamp(position, freeSpace, 0f);
        }
    }
}
