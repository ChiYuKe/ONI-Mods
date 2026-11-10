using HarmonyLib;

namespace RealisticLighting.Patches
{
    [HarmonyPatch(typeof(MeterScreen), "OnSpawn")]
    public static class MeterScreenPatch
    {
        public static void Postfix(MeterScreen __instance)
        {
            LightingToggleButton.Create(__instance);
        }
    }
}
