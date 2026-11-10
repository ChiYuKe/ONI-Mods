using System;

namespace CykModUI
{
    [Serializable]
    public struct WindowLayout
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;
    }

    // The host owns persistence and key namespacing. No dependency on mod configuration.
    public interface IWindowLayoutStore
    {
        bool TryLoad(string key, out WindowLayout layout);
        void Save(string key, WindowLayout layout);
    }
}
