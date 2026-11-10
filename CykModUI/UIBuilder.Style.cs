using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CykModUI
{
    public static partial class UIBuilder
    {
        private static readonly Dictionary<ColorStyleKey, ColorStyleSetting> colorStyleCache =
            new Dictionary<ColorStyleKey, ColorStyleSetting>();
        private static ColorStyleSetting kleiBlueStyle;
        private static ColorStyleSetting kleiPinkStyle;

        private static void ApplyThinButtonSprite(KImage image)
        {
            if (image == null)
            {
                return;
            }

            Sprite sprite = GetSpriteByName("web_button");
            if (sprite == null)
            {
                return;
            }

            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            image.fillCenter = true;
        }

        private static void ApplyThinBoxSprite(Image image)
        {
            if (image == null)
            {
                return;
            }

            Sprite sprite = GetSpriteByName("web_box");
            if (sprite == null)
            {
                return;
            }

            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            image.fillCenter = true;
        }



        public static ColorStyleSetting KleiBlueStyle()
        {
            if (kleiBlueStyle == null)
            {
                kleiBlueStyle = ScriptableObject.CreateInstance<ColorStyleSetting>();
                kleiBlueStyle.activeColor = Palette.BlueButtonPressed;
                kleiBlueStyle.inactiveColor = Palette.BlueButtonNormal;
                kleiBlueStyle.hoverColor = Palette.BlueButtonHover;
                kleiBlueStyle.disabledColor = new Color(0.4156863f, 0.4117647f, 0.4f);
                kleiBlueStyle.disabledActiveColor = new Color(0.625f, 0.6158088f, 0.5882353f);
                kleiBlueStyle.disabledhoverColor = new Color(0.5f, 0.4898898f, 0.4595588f);
            }

            return kleiBlueStyle;
        }

        private static Color OniPinkInactive()
        {
            return Palette.PinkButtonNormal;
        }

        private static Color OniPinkHover()
        {
            return Palette.PinkButtonHover;
        }

        private static Color OniPinkActive()
        {
            return Palette.PinkButtonPressed;
        }

        public static ColorStyleSetting KleiPinkStyle()
        {
            if (kleiPinkStyle == null)
            {
                kleiPinkStyle = ScriptableObject.CreateInstance<ColorStyleSetting>();
                kleiPinkStyle.activeColor = OniPinkActive();
                kleiPinkStyle.inactiveColor = OniPinkInactive();
                kleiPinkStyle.hoverColor = OniPinkHover();
                kleiPinkStyle.disabledColor = new Color(0.4156863f, 0.4117647f, 0.4f);
                kleiPinkStyle.disabledActiveColor = Color.clear;
                kleiPinkStyle.disabledhoverColor = new Color(0.5f, 0.5f, 0.5f);
            }

            return kleiPinkStyle;
        }

        public static ColorStyleSetting CreateColorStyle(Color normal, Color hover, Color pressed)
        {
            ColorStyleKey key = new ColorStyleKey(normal, hover, pressed);
            if (colorStyleCache.TryGetValue(key, out ColorStyleSetting cached) && cached != null)
            {
                return cached;
            }

            ColorStyleSetting style = ScriptableObject.CreateInstance<ColorStyleSetting>();
            style.inactiveColor = normal;
            style.hoverColor = hover;
            style.activeColor = pressed;
            style.disabledColor = Darken(normal, 0.08f);
            style.disabledActiveColor = style.disabledColor;
            style.disabledhoverColor = style.disabledColor;
            colorStyleCache[key] = style;
            return style;
        }



        private readonly struct ColorStyleKey : System.IEquatable<ColorStyleKey>
        {
            private readonly Color32 normal;
            private readonly Color32 hover;
            private readonly Color32 pressed;

            public ColorStyleKey(Color normal, Color hover, Color pressed)
            {
                this.normal = normal;
                this.hover = hover;
                this.pressed = pressed;
            }

            public bool Equals(ColorStyleKey other)
            {
                return normal.Equals(other.normal) &&
                       hover.Equals(other.hover) &&
                       pressed.Equals(other.pressed);
            }

            public override bool Equals(object obj)
            {
                return obj is ColorStyleKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hashCode = normal.GetHashCode();
                    hashCode = (hashCode * 397) ^ hover.GetHashCode();
                    hashCode = (hashCode * 397) ^ pressed.GetHashCode();
                    return hashCode;
                }
            }
        }

        public static Color Lighten(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r + amount),
                Mathf.Clamp01(color.g + amount),
                Mathf.Clamp01(color.b + amount),
                color.a);
        }

        public static Color Darken(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r - amount),
                Mathf.Clamp01(color.g - amount),
                Mathf.Clamp01(color.b - amount),
                color.a);
        }
        private static Sprite GetSpriteByName(string name) => Assets.GetSprite(name);
        // Call after destroying all windows using these shared styles.
        public static void ClearStyleCache()
        {
            foreach (var style in colorStyleCache.Values)
                if (style != null) UnityEngine.Object.Destroy(style);
            colorStyleCache.Clear();
            if (kleiBlueStyle != null) UnityEngine.Object.Destroy(kleiBlueStyle);
            if (kleiPinkStyle != null) UnityEngine.Object.Destroy(kleiPinkStyle);
            kleiBlueStyle = null;
            kleiPinkStyle = null;
        }    }
}
