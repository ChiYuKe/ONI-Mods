using UnityEngine;

namespace RealisticLighting
{
    /// <summary>
    /// 真实光照的玩家设置，通过 PlayerPrefs 持久化（与 VisualEnhancerSettings 同一套模式）。
    /// </summary>
    internal static class RealisticLightingSettings
    {
        private const string Prefix = "RealisticLighting.";
        private const string EnabledKey = Prefix + "Enabled";
        private const string MinBrightnessKey = Prefix + "MinBrightness";
        private const string FullBrightLuxKey = Prefix + "FullBrightLux";
        private const string GammaKey = Prefix + "Gamma";
        private const string SurfaceAlwaysBrightKey = Prefix + "SurfaceAlwaysBright";
        private const string OverlayFullBrightKey = Prefix + "OverlayFullBright";
        private const string DarknessColorKey = Prefix + "DarknessColor";

        /// <summary>总开关：关闭后完全恢复原版画面。</summary>
        public static bool Enabled { get; private set; } = true;

        /// <summary>未照亮区域的最低可见度：0 为纯黑，0.1 为隐约可见轮廓。</summary>
        public static float MinBrightness { get; private set; } = 0f;

        /// <summary>照到多少勒克斯算“全亮”，亮度曲线 1 - exp(-lux / FullBrightLux) 的基准。</summary>
        public static float FullBrightLux { get; private set; } = 800f;

        /// <summary>亮度曲线的 gamma：&lt;1 暗部提亮，&gt;1 更快沉入黑暗。</summary>
        public static float Gamma { get; private set; } = 1f;

        /// <summary>地表永远明亮（不被昼夜与夜晚变黑影响），封闭空间仍然需要灯具。</summary>
        public static bool SurfaceAlwaysBright { get; private set; } = true;

        /// <summary>打开任何 overlay（温度、管道等）时画面整体变亮，方便查看。</summary>
        public static bool OverlayFullBright { get; private set; } = true;

        /// <summary>黑暗处的颜色（预乘前），纯黑以外的深蓝黑可以缓解纯黑压抑感。</summary>
        public static Color DarknessColor { get; private set; } = new Color(0.01f, 0.01f, 0.025f, 1f);

        public static void Load()
        {
            Enabled = PlayerPrefs.GetInt(EnabledKey, 1) == 1;
            MinBrightness = Clamp(PlayerPrefs.GetFloat(MinBrightnessKey, 0f), 0f, 0.6f);
            FullBrightLux = Clamp(PlayerPrefs.GetFloat(FullBrightLuxKey, 800f), 50f, 20000f);
            Gamma = Clamp(PlayerPrefs.GetFloat(GammaKey, 1f), 0.3f, 3f);
            SurfaceAlwaysBright = PlayerPrefs.GetInt(SurfaceAlwaysBrightKey, 1) == 1;
            OverlayFullBright = PlayerPrefs.GetInt(OverlayFullBrightKey, 1) == 1;
            DarknessColor = LoadColor(DarknessColorKey, new Color(0.01f, 0.01f, 0.025f, 1f));
        }

        public static void Save()
        {
            PlayerPrefs.SetInt(EnabledKey, Enabled ? 1 : 0);
            PlayerPrefs.SetFloat(MinBrightnessKey, MinBrightness);
            PlayerPrefs.SetFloat(FullBrightLuxKey, FullBrightLux);
            PlayerPrefs.SetFloat(GammaKey, Gamma);
            PlayerPrefs.SetInt(SurfaceAlwaysBrightKey, SurfaceAlwaysBright ? 1 : 0);
            PlayerPrefs.SetInt(OverlayFullBrightKey, OverlayFullBright ? 1 : 0);
            PlayerPrefs.SetString(
                DarknessColorKey,
                $"{DarknessColor.r:0.####},{DarknessColor.g:0.####},{DarknessColor.b:0.####}");
            PlayerPrefs.Save();
        }

        public static void SetEnabled(bool value)
        {
            Enabled = value;
            Save();
        }

        private static Color LoadColor(string key, Color fallback)
        {
            string raw = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(raw))
            {
                return fallback;
            }

            string[] parts = raw.Split(',');
            if (parts.Length < 3)
            {
                return fallback;
            }

            if (!float.TryParse(parts[0], out float r) ||
                !float.TryParse(parts[1], out float g) ||
                !float.TryParse(parts[2], out float b))
            {
                return fallback;
            }

            return new Color(Clamp(r, 0f, 1f), Clamp(g, 0f, 1f), Clamp(b, 0f, 1f), 1f);
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }
    }
}
