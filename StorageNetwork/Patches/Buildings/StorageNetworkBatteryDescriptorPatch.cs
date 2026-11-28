using HarmonyLib;
using StorageNetwork.Components;

namespace StorageNetwork.Patches
{
    public static class StorageNetworkBatteryDescriptorPatch
    {
        [HarmonyPatch(typeof(Battery), nameof(Battery.CollectDescriptors))]
        public static class BatteryCollectDescriptorsPatch
        {
            public static bool Prefix(Battery __instance)
            {
                return !(__instance is StorageNetworkPowerOverlayBattery) &&
                    __instance.GetComponent<StorageNetworkPowerInputPortConsumer>() == null;
            }
        }
        [HarmonyPatch(typeof(Battery), nameof(Battery.SetConnectionStatus))]
        public static class BatterySetConnectionStatusPatch
        {
            public static bool Prefix(Battery __instance)
            {
                if (__instance != null && __instance.GetComponent<StorageNetworkPowerInputPortConsumer>() != null)
                {
                    return false;
                }

                return true;
            }
        }
    }
}
