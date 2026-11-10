using System;

namespace CykModUI
{
    // Main-thread lazy construction. Failed factories may be retried without caching partial output.
    internal sealed class UILazyValue<T>
    {
        private Func<T> factory;
        private T value;
        public bool IsCreated { get; private set; }
        public UILazyValue(Func<T> factory) { this.factory = factory ?? throw new ArgumentNullException(nameof(factory)); }
        public T Value
        {
            get
            {
                if (!IsCreated)
                {
                    value = factory();
                    IsCreated = true;
                    factory = null;
                }
                return value;
            }
        }
    }
}
