using System;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CykModUI
{
    /// <summary>Optional ONI integration. Install once from the host mod's OnLoad.</summary>
    public static class InputIntegration
    {
        private const string HarmonyId = "CykModUI.Input";
        private static bool installed;

        public static bool IsTextInputFocused
        {
            get
            {
                if (TextInputGuard.IsAnyFocused || NumberInputField.IsAnyEditing) return true;
                var eventSystem = UnityEngine.EventSystems.EventSystem.current;
                var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
                var input = selected != null ? selected.GetComponentInParent<TMP_InputField>() : null;
                return input != null && input.isFocused && InputPatchSupport.IsLibraryInput(input);
            }
        }

        public static void Install()
        {
            if (installed) return;
            var harmony = new Harmony(HarmonyId);
            try
            {
                harmony.CreateClassProcessor(typeof(CaretPatch)).Patch();
                harmony.CreateClassProcessor(typeof(MaskPatch)).Patch();
                harmony.CreateClassProcessor(typeof(PlayerKeyDownPatch)).Patch();
                harmony.CreateClassProcessor(typeof(PlayerKeyUpPatch)).Patch();
                harmony.CreateClassProcessor(typeof(DetailsKeyUpPatch)).Patch();
                harmony.CreateClassProcessor(typeof(OverlayKeyUpPatch)).Patch();
                installed = true;
            }
            catch
            {
                harmony.UnpatchAll(HarmonyId);
                throw;
            }
        }

        private static bool AllowGameInput(KButtonEvent e)
        {
            if (e == null) return true;
            bool blockScroll = ScrollWheelBlocker.IsPointerOverBlocker &&
                (e.IsAction(global::Action.ZoomIn) || e.IsAction(global::Action.ZoomOut));
            if (!blockScroll && !IsTextInputFocused) return true;
            e.Consumed = true;
            return false;
        }

        [HarmonyPatch]
        private static class CaretPatch
        {
            private static MethodBase TargetMethod() => AccessTools.Method(typeof(TMP_InputField), "AssignPositioningIfNeeded");
            private static bool Prefix(TMP_InputField __instance, RectTransform ___caretRectTrans, TMP_Text ___m_TextComponent)
            {
                try { return !InputPatchSupport.TryStartCaretResize(__instance, ___caretRectTrans, ___m_TextComponent); }
                catch (Exception e) { Debug.LogWarning("[CykModUI] Failed to align input caret: " + e); return true; }
            }
        }

        [HarmonyPatch(typeof(TMP_InputField), "OnEnable")]
        private static class MaskPatch
        {
            private static void Postfix(TMP_InputField __instance, TMP_Text ___m_TextComponent, Scrollbar ___m_VerticalScrollbar)
            {
                if (!InputPatchSupport.IsLibraryInput(__instance)) return;
                try { InputPatchSupport.ApplyRectMaskFix(___m_TextComponent, ___m_VerticalScrollbar); }
                catch (Exception e) { Debug.LogWarning("[CykModUI] Failed to apply input mask fix: " + e); }
            }
        }

        [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.OnKeyDown))]
        private static class PlayerKeyDownPatch { private static bool Prefix(KButtonEvent e) => AllowGameInput(e); }
        [HarmonyPatch(typeof(PlayerController), nameof(PlayerController.OnKeyUp))]
        private static class PlayerKeyUpPatch { private static bool Prefix(KButtonEvent e) => AllowGameInput(e); }
        [HarmonyPatch(typeof(DetailsScreen), nameof(DetailsScreen.OnKeyUp))]
        private static class DetailsKeyUpPatch { private static bool Prefix(KButtonEvent e) => AllowGameInput(e); }
        [HarmonyPatch(typeof(OverlayMenu), nameof(OverlayMenu.OnKeyUp))]
        private static class OverlayKeyUpPatch { private static bool Prefix(KButtonEvent e) => AllowGameInput(e); }
    }
}
