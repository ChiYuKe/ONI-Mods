using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace RealisticLighting
{
    /// <summary>
    /// 顶栏灯具图标开关（克隆警报按钮，模式与 VignetteBegone 一致）。
    /// 绿色 = 真实光照生效，灰色 = 原版画面。
    /// </summary>
    internal static class LightingToggleButton
    {
        private const string RedAlertButtonField = "RedAlertButton";
        private const int EnabledState = 1;
        private const int DisabledState = 0;
        private const string TooltipText = "真实光照：未照亮区域全黑，灯具与阳光照亮场景，墙体遮挡光线。\n点击开关";

        private static readonly Color EnabledColor = new Color(0.85f, 0.75f, 0.25f, 1f);
        private static readonly string[] IconCandidates = { "icon_category_lights", "icon_category_lights_disabled" };

        private static MultiToggle toggleButton;

        public static void Create(MeterScreen meterScreen)
        {
            MultiToggle redAlertButton = Traverse.Create(meterScreen)
                .Field(RedAlertButtonField)
                .GetValue<MultiToggle>();

            if (redAlertButton == null)
            {
                Debug.LogError("[RealisticLighting] 没有找到 RedAlertButton，开关按钮创建失败。");
                return;
            }

            Transform buttonTransform = Util.KInstantiateUI(
                redAlertButton.gameObject,
                redAlertButton.transform.parent.gameObject,
                true).transform;

            buttonTransform.SetSiblingIndex(redAlertButton.transform.GetSiblingIndex() + 1);
            SetIcon(buttonTransform);
            ConfigureButton(buttonTransform);
            ConfigureTooltip(buttonTransform);
            UpdateVisual(RealisticLightingSettings.Enabled);
        }

        public static void UpdateVisual(bool enabled)
        {
            toggleButton?.ChangeState(enabled ? EnabledState : DisabledState);
        }

        private static void Toggle()
        {
            bool next = !RealisticLightingSettings.Enabled;
            RealisticLightingSettings.SetEnabled(next);
            UpdateVisual(next);
        }

        private static void SetIcon(Transform buttonTransform)
        {
            Transform foreground = buttonTransform.Find("FG");
            Image image = foreground == null ? null : foreground.GetComponent<Image>();
            if (image == null)
            {
                return;
            }

            foreach (string iconName in IconCandidates)
            {
                Sprite sprite = Assets.GetSprite(iconName);
                if (sprite != null)
                {
                    image.sprite = sprite;
                    return;
                }
            }
        }

        private static void ConfigureButton(Transform buttonTransform)
        {
            if (!buttonTransform.TryGetComponent(out MultiToggle button))
            {
                return;
            }

            button.onClick = (System.Action)System.Delegate.Combine(button.onClick, new System.Action(Toggle));
            toggleButton = button;
            ConfigureEnabledState(button);
        }

        private static void ConfigureEnabledState(MultiToggle button)
        {
            if (button.states == null || button.states.Length <= EnabledState)
            {
                return;
            }

            button.states[EnabledState].color = EnabledColor;
            button.states[EnabledState].color_on_hover = EnabledColor;
            button.states[EnabledState].use_color_on_hover = true;
        }

        private static void ConfigureTooltip(Transform buttonTransform)
        {
            if (buttonTransform.TryGetComponent(out ToolTip tooltip))
            {
                tooltip.SetSimpleTooltip(TooltipText);
            }
        }
    }
}
