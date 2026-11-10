using System;
using System.Collections.Generic;

namespace CykModUI
{
    internal sealed class UILifetime : IDisposable
    {
        private readonly List<IDisposable> resources = new List<IDisposable>();
        public bool IsDisposed { get; private set; }

        public void Own(IDisposable resource)
        {
            if (resource == null) throw new ArgumentNullException(nameof(resource));
            if (IsDisposed) resource.Dispose();
            else resources.Add(resource);
        }

        public void OnDispose(System.Action action) => Own(new Cleanup(action));

        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            var errors = new List<Exception>();
            for (int i = resources.Count - 1; i >= 0; i--)
                try { resources[i].Dispose(); } catch (Exception error) { errors.Add(error); }
            resources.Clear();
            if (errors.Count > 0) throw new AggregateException(errors);
        }

        private sealed class Cleanup : IDisposable
        {
            private System.Action action;
            public Cleanup(System.Action action) { this.action = action ?? throw new ArgumentNullException(nameof(action)); }
            public void Dispose() { var callback = action; action = null; callback?.Invoke(); }
        }
    }
}
