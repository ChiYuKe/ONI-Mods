using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using StorageNetwork.Core;
using UnityEngine;
using UnityEngine.UI;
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
        private const string DirectionSwitchName = "StorageNetworkDirectionSwitch";
        private static readonly StorageNetworkConnectionOverlayView View = new StorageNetworkConnectionOverlayView(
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

        [HarmonyPatch(typeof(OverlayLegend), "PopulateGeneratedLegend")]
        public static class OverlayLegendDirectionSwitchesPatch
        {
            public static void Postfix(OverlayLegend.OverlayInfo info, List<GameObject> ___activeUnitObjs)
            {
                if (info == null || info.mode != Mode || ___activeUnitObjs == null || ___activeUnitObjs.Count < 2)
                {
                    return;
                }

                int rowCount = ___activeUnitObjs.Count;
                BindDirectionSwitch(___activeUnitObjs[rowCount - 2], StorageNetworkConnectionFlow.IntoNetwork, InputConnectionColor);
                BindDirectionSwitch(___activeUnitObjs[rowCount - 1], StorageNetworkConnectionFlow.OutOfNetwork, OutputConnectionColor);
            }
        }

        [HarmonyPatch(typeof(OverlayLegend), "RemoveActiveObjects")]
        public static class OverlayLegendReleaseDirectionSwitchesPatch
        {
            public static void Prefix(List<GameObject> ___activeUnitObjs)
            {
                if (___activeUnitObjs == null)
                {
                    return;
                }

                // The game pools these rows and can reuse them in another overlay's legend.
                foreach (GameObject row in ___activeUnitObjs)
                {
                    Transform switchRoot = row != null ? row.transform.Find(DirectionSwitchName) : null;
                    if (switchRoot != null)
                    {
                        switchRoot.gameObject.SetActive(false);
                    }
                }
            }
        }

        private static void BindDirectionSwitch(GameObject row, StorageNetworkConnectionFlow flow, Color enabledColor)
        {
            Transform switchRoot = row.transform.Find(DirectionSwitchName);
            Toggle toggle = switchRoot != null ? switchRoot.GetComponent<Toggle>() : CreateDirectionSwitch(row.transform);
            Image track = toggle.transform.Find("Track").GetComponent<Image>();
            Image thumb = track.transform.Find("Thumb").GetComponent<Image>();
            toggle.onValueChanged.RemoveAllListeners();

            void UpdateAppearance(bool enabled)
            {
                track.color = enabled ? enabledColor : (Color)new Color32(80, 84, 96, 255);
                thumb.color = enabled ? Color.white : (Color)new Color32(205, 210, 219, 255);
                thumb.rectTransform.anchoredPosition = new Vector2(enabled ? 10f : -10f, 0f);
            }

            bool isEnabled = View.IsDirectionFilterEnabled(flow);
            toggle.SetIsOnWithoutNotify(isEnabled);
            UpdateAppearance(isEnabled);
            toggle.onValueChanged.AddListener(enabled =>
            {
                View.SetDirectionFilter(flow, enabled);
                UpdateAppearance(enabled);
            });
            toggle.gameObject.SetActive(true);
        }

        private static Toggle CreateDirectionSwitch(Transform row)
        {
            GameObject switchObject = new GameObject(DirectionSwitchName, typeof(RectTransform));
            switchObject.SetActive(false);
            RectTransform rect = (RectTransform)switchObject.transform;
            rect.SetParent(row, false);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-8f, 0f);
            rect.sizeDelta = new Vector2(44f, 20f);
            switchObject.AddComponent<LayoutElement>().ignoreLayout = true;

            Image frame = switchObject.AddComponent<Image>();
            frame.color = new Color32(24, 27, 34, 255);
            Image track = CreateSwitchPart("Track", rect, new Vector2(40f, 16f));
            CreateSwitchPart("Thumb", track.rectTransform, new Vector2(16f, 12f));

            Toggle toggle = switchObject.AddComponent<Toggle>();
            toggle.targetGraphic = frame;
            toggle.transition = Selectable.Transition.None;
            switchObject.AddComponent<ToolTip>().SetSimpleTooltip(
                Loc.Get(Loc.UI.STORAGE_NETWORK.CONNECTION_VIEW_FILTER_TOOLTIP));
            return toggle;
        }

        private static Image CreateSwitchPart(string name, RectTransform parent, Vector2 size)
        {
            GameObject part = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)part.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;

            Image image = part.AddComponent<Image>();
            image.raycastTarget = false;
            return image;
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
