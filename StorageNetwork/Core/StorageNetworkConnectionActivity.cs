using System.Collections.Generic;
using UnityEngine;

namespace StorageNetwork.Core
{
    /// <summary>
    /// Tracks short-lived, runtime-only transfer activity for connection-view endpoints.
    /// </summary>
    public static class StorageNetworkConnectionActivity
    {
        private const float ActiveWindowSeconds = 1.4f;
        private static readonly Dictionary<int, float> LastActivityByComponent = new Dictionary<int, float>();

        public static void Mark(Component component)
        {
            if (component != null)
            {
                LastActivityByComponent[component.GetInstanceID()] = Time.unscaledTime;
            }
        }

        public static bool IsActive(int componentInstanceId)
        {
            if (!LastActivityByComponent.TryGetValue(componentInstanceId, out float lastActivity))
            {
                return false;
            }

            if (Time.unscaledTime - lastActivity <= ActiveWindowSeconds)
            {
                return true;
            }

            LastActivityByComponent.Remove(componentInstanceId);
            return false;
        }

        public static void ResetRuntimeState()
        {
            LastActivityByComponent.Clear();
        }
    }
}
