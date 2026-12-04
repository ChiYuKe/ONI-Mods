using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using StorageNetwork.Core;
using UnityEngine;
using Loc = StorageNetwork.STRINGS;

namespace StorageNetwork.UI.Overlays
{
    /// <summary>
    /// Registers the connection view in the game's overlay menu and draws explicit
    /// storage-server associations while that view is active.
    /// </summary>
    public static class StorageNetworkConnectionOverlay
    {
        public const string ModeId = "StorageNetworkConnections";
        public static readonly HashedString Mode = new HashedString(ModeId);

        private static readonly Color InputConnectionColor = new Color32(151, 229, 104, 255);
        private static readonly Color OutputConnectionColor = new Color32(72, 220, 255, 255);
        private static readonly StorageNetworkConnectionOverlayView View = new StorageNetworkConnectionOverlayView(
            InputConnectionColor,
            OutputConnectionColor);

        public static void ResetRuntimeState()
        {
            View.Reset();
        }

        public sealed class ModeInstance : OverlayModes.Mode
        {
            public override HashedString ViewMode()
            {
                return Mode;
            }

            public override string GetSoundName()
            {
                return string.Empty;
            }

            public override void Enable()
            {
                View.SetActive(true);
            }

            public override void Update()
            {
                View.Update();
            }

            public override void Disable()
            {
                View.SetActive(false);
            }

            public override List<LegendEntry> GetCustomLegendData()
            {
                return new List<LegendEntry>
                {
                    new LegendEntry(
                        Loc.Get(Loc.UI.STORAGE_NETWORK.CONNECTION_VIEW_INPUT_LEGEND),
                        Loc.Get(Loc.UI.STORAGE_NETWORK.CONNECTION_VIEW_INPUT_LEGEND_TOOLTIP),
                        InputConnectionColor,
                        null,
                        null,
                        true),
                    new LegendEntry(
                        Loc.Get(Loc.UI.STORAGE_NETWORK.CONNECTION_VIEW_OUTPUT_LEGEND),
                        Loc.Get(Loc.UI.STORAGE_NETWORK.CONNECTION_VIEW_OUTPUT_LEGEND_TOOLTIP),
                        OutputConnectionColor,
                        null,
                        null,
                        true)
                };
            }
        }

        [HarmonyPatch(typeof(OverlayMenu), "InitializeToggles")]
        public static class OverlayMenuInitializeTogglesPatch
        {
            public static void Postfix(OverlayMenu __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                List<KIconToggleMenu.ToggleInfo> toggles = Traverse.Create(__instance)
                    .Field<List<KIconToggleMenu.ToggleInfo>>("overlayToggleInfos")
                    .Value;
                if (toggles == null)
                {
                    return;
                }

                Type toggleType = AccessTools.Inner(typeof(OverlayMenu), "OverlayToggleInfo");
                if (toggleType == null)
                {
                    return;
                }

                string iconName = StorageNetworkSprites.GetOverviewIcon() != null
                    ? "storage_network_overlay"
                    : "overlay_logic";
                object toggle = Activator.CreateInstance(
                    toggleType,
                    Loc.Get(Loc.UI.STORAGE_NETWORK.CONNECTION_VIEW),
                    iconName,
                    Mode,
                    string.Empty,
                    global::Action.NumActions,
                    Loc.Get(Loc.UI.STORAGE_NETWORK.CONNECTION_VIEW_TOOLTIP),
                    Loc.Get(Loc.UI.STORAGE_NETWORK.CONNECTION_VIEW));
                if (toggle is KIconToggleMenu.ToggleInfo toggleInfo)
                {
                    toggles.Add(toggleInfo);
                }
            }
        }

        [HarmonyPatch(typeof(OverlayScreen), "RegisterModes")]
        public static class OverlayScreenRegisterModesPatch
        {
            public static void Postfix(OverlayScreen __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                MethodInfo registerMode = AccessTools.Method(typeof(OverlayScreen), "RegisterMode");
                registerMode?.Invoke(__instance, new object[] { new ModeInstance() });
            }
        }

        [HarmonyPatch(typeof(SimDebugView), "OnPrefabInit")]
        public static class SimDebugViewOnPrefabInitPatch
        {
            public static void Postfix(SimDebugView __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                Dictionary<HashedString, Func<SimDebugView, int, Color>> colorFunctions = Traverse.Create(__instance)
                    .Field<Dictionary<HashedString, Func<SimDebugView, int, Color>>>("getColourFuncs")
                    .Value;
                if (colorFunctions != null)
                {
                    colorFunctions[Mode] = GetTransparentCellColor;
                }
            }

            private static Color GetTransparentCellColor(SimDebugView view, int cell)
            {
                return Color.clear;
            }
        }

        [HarmonyPatch(typeof(OverlayLegend), "OnSpawn")]
        public static class OverlayLegendOnSpawnPatch
        {
            public static void Postfix(OverlayLegend __instance)
            {
                if (__instance == null)
                {
                    return;
                }

                List<OverlayLegend.OverlayInfo> overlays = Traverse.Create(__instance)
                    .Field<List<OverlayLegend.OverlayInfo>>("overlayInfoList")
                    .Value;
                if (overlays == null || overlays.Exists(info => info != null && info.mode == Mode))
                {
                    return;
                }

                overlays.Add(new OverlayLegend.OverlayInfo
                {
                    name = Loc.Get(Loc.UI.STORAGE_NETWORK.CONNECTION_VIEW),
                    mode = Mode,
                    infoUnits = null,
                    diagrams = null,
                    isProgrammaticallyPopulated = true
                });
            }
        }
    }
}
