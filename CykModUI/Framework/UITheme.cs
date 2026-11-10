using UnityEngine;

namespace CykModUI
{
    /// <summary>Per-page design tokens inherited by all nested containers.</summary>
    public sealed class UITheme
    {
        public Color Background { get; set; } = Palette.WindowBackground;
        public Color ContentBackground { get; set; } = Palette.ContentBackground;
        public Color Surface { get; set; } = Palette.CardBackground;
        public Color Header { get; set; } = Palette.HeaderBackground;
        public Color HeaderText { get; set; } = Palette.StatusText;
        public Color HeadingText { get; set; } = Palette.HeadingText;
        public Color Text { get; set; } = Palette.BodyText;
        public Color Muted { get; set; } = Palette.MutedText;
        public Color Button { get; set; } = Palette.BlueButtonNormal;
        public Color ButtonHover { get; set; } = Palette.BlueButtonHover;
        public Color ButtonPressed { get; set; } = Palette.BlueButtonPressed;
        public Color Selected { get; set; } = Palette.PinkButtonNormal;
        public Color SelectedHover { get; set; } = Palette.PinkButtonHover;
        public Color SelectedPressed { get; set; } = Palette.PinkButtonPressed;
        public Color ButtonText { get; set; } = new Color(0.94f, 0.96f, 0.98f, 1f);
        public Color Accent { get; set; } = new Color(0.36f, 0.54f, 0.72f, 1f);
        public Color InputBackground { get; set; } = Color.white;
        public Color Border { get; set; } = Color.white;
        public Color Selection { get; set; } = new Color(0.66f, 0.82f, 1f, 0.75f);
        public Color Success { get; set; } = Palette.PositiveStatus;
        public Color Warning { get; set; } = Palette.WarningStatus;
        public Color Danger { get; set; } = Palette.DangerStatus;
        public int FontSize { get; set; } = 14;
        public int HeadingSize { get; set; } = 18;
        public int HeaderFontSize { get; set; } = 14;
        public int Padding { get; set; } = 12;
        public float Spacing { get; set; } = 8f;
        public float LineHeight { get; set; } = 24f;
        public float ControlHeight { get; set; } = 34f;
        public float HeaderHeight { get; set; } = 28f;

        internal ColorStyleSetting ButtonStyle(bool selected = false)
        {
            if (selected)
            {
                if (Selected == Palette.PinkButtonNormal && SelectedHover == Palette.PinkButtonHover && SelectedPressed == Palette.PinkButtonPressed)
                    return UIBuilder.KleiPinkStyle();
                return UIBuilder.CreateColorStyle(Selected, SelectedHover, SelectedPressed);
            }
            if (Button == Palette.BlueButtonNormal && ButtonHover == Palette.BlueButtonHover && ButtonPressed == Palette.BlueButtonPressed)
                return UIBuilder.KleiBlueStyle();
            return UIBuilder.CreateColorStyle(Button, ButtonHover, ButtonPressed);
        }
    }
}
