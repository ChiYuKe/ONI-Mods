using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace CykModUI
{
    public static partial class UIBuilder
    {
        public static void AddVerticalContainer(GameObject gameObject, float spacing, int left, int right, int top, int bottom)
        {
            VerticalLayoutGroup layout = gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(left, right, top, bottom);
            layout.spacing = spacing;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
        }

        public static GameObject CreatePlainImage(string name, Transform parent, Color color)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.AddComponent<RectTransform>();
            Image image = gameObject.AddComponent<Image>();
            image.color = color;
            image.type = Image.Type.Sliced;
            return gameObject;
        }

        public static void ApplyOniInputSlotStyle(Image image)
        {
            ApplyOniSprite(image, "web_box", Color.white, Image.Type.Sliced, preserveAspect: false);
        }

        public static void ApplyOniSliderFrame(Image image)
        {
            ApplyOniSprite(image, "build_menu_scrollbar_frame_horizontal", Color.white, Image.Type.Sliced, preserveAspect: false);
        }

        public static void ApplyOniSliderFill(Image image)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = null;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = OniPinkInactive();
        }

        public static void ApplyOniSliderFillCap(Image image)
        {
            ApplyOniSprite(image, "build_menu_scrollbar_inner_horizontal", OniPinkInactive(), Image.Type.Simple, preserveAspect: false);
        }

        public static void ApplyOniSliderHandle(Image image)
        {
            ApplyOniSprite(image, "game_speed_selected_med", Color.white, Image.Type.Simple, preserveAspect: true);
        }

        public static void ApplyOniSprite(Image image, string spriteName, Color color, Image.Type type, bool preserveAspect)
        {
            if (image == null)
            {
                return;
            }

            Sprite sprite = GetSpriteByName(spriteName);
            if (sprite == null)
            {
                image.color = color;
                return;
            }

            image.sprite = sprite;
            image.type = type;
            image.color = color;
            image.preserveAspect = preserveAspect;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = 1f;
        }

        public static GameObject CreateBox(string name, Transform parent, Color color)
        {
            GameObject box = new GameObject(name);
            box.transform.SetParent(parent, false);
            box.AddComponent<RectTransform>();
            Image image = box.AddComponent<Image>();
            image.color = color;
            image.type = Image.Type.Sliced;
            return box;
        }

        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, int size, TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            TextMeshProUGUI textComponent = textObject.AddComponent<TextMeshProUGUI>();
            textComponent.text = text;
            textComponent.fontSize = size;
            textComponent.alignment = alignment;
            textComponent.color = Color.white;
            textComponent.raycastTarget = false;
            return textComponent;
        }

        public static void Stretch(RectTransform rect, float horizontal = 0f, float vertical = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontal, vertical);
            rect.offsetMax = new Vector2(-horizontal, -vertical);
        }    }
}
