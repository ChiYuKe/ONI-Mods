using System;
using System.Collections.Generic;

namespace CykModUI
{
    /// <summary>A value shared by controls. Subscribe returns an owned, removable binding.</summary>
    public sealed class UIState<T>
    {
        private T value;
        private readonly List<Subscription> listeners = new List<Subscription>();
        private Subscription[] snapshot;
        private bool notifying;
        private int revision;

        public UIState(T initial) { value = initial; }

        public T Value
        {
            get => value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(this.value, value)) return;
                this.value = value;
                revision++;
                if (notifying) return;
                notifying = true;
                try
                {
                    int currentRevision;
                    do
                    {
                        currentRevision = revision;
                        T currentValue = this.value;
                        var currentListeners = snapshot ?? (snapshot = listeners.ToArray());
                        for (int i = 0; i < currentListeners.Length; i++)
                        {
                            var listener = currentListeners[i];
                            if (listener.IsActive) listener.Callback(currentValue);
                            if (revision != currentRevision) break;
                        }
                    } while (revision != currentRevision);
                }
                finally { notifying = false; }
            }
        }

        public IDisposable Subscribe(System.Action<T> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            var subscription = new Subscription(this, listener);
            listeners.Add(subscription);
            snapshot = null;
            try { listener(value); }
            catch { subscription.Dispose(); throw; }
            return subscription;
        }

        private sealed class Subscription : IDisposable
        {
            private UIState<T> owner;
            public System.Action<T> Callback { get; }
            public bool IsActive => owner != null;
            public Subscription(UIState<T> owner, System.Action<T> callback) { this.owner = owner; Callback = callback; }
            public void Dispose()
            {
                if (owner == null) return;
                owner.listeners.Remove(this);
                owner.snapshot = null;
                owner = null;
            }
        }
    }
}
