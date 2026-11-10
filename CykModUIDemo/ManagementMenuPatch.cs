using System;
using CykModUI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace CykModUIDemo
{
    [HarmonyPatch(typeof(ManagementMenu), "OnPrefabInit")]
    internal static class ManagementMenuPatch
    {
        private static void Postfix(ManagementMenu __instance)
        {
            if (__instance == null) return;
            try
            {
                var parent = Traverse.Create(__instance).Field("toggleParent").GetValue<Transform>();
                if (parent == null)
                {
                    Debug.LogWarning("[CykModUIDemo] Management menu button container was not found.");
                    return;
                }
                if (parent.Find("CykModUIDemoButton") != null) return;
                var button = UIBuilder.CreateGameButton("CykModUIDemoButton", parent, "UI 演示", DemoScreen.Show);
                var layout = button.AddComponent<LayoutElement>();
                layout.preferredWidth = 100f;
                layout.preferredHeight = 30f;
                layout.minWidth = 100f;
                button.AddComponent<ToolTip>().SetSimpleTooltip("打开 CykModUI 控件演示");
            }
            catch (Exception exception)
            {
                Debug.LogError("[CykModUIDemo] Failed to create demo entry: " + exception);
            }
        }
    }
}
