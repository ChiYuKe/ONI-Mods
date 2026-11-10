using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CykModUI.Examples
{
    /// <summary>Call from an existing KScreen under the game's UI canvas.</summary>
    public static class ExamplePanel
    {
        public static UIWindow Create(Transform parent)
        {
            var window = UIBuilder.CreateWindow(parent, "CykModUIExample", "UI 库示例", new Vector2(480f, 320f));
            var heading = UIBuilder.CreateText("Heading", window.Content, "通用控件示例", 16, TextAlignmentOptions.MidlineLeft);
            heading.color = Palette.HeadingText;
            heading.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            var input = InputBuilder.CreateKNumberInput(window.Content, "Amount", "10", 180f, 32f, 14,
                TextAlignmentOptions.MidlineRight, Color.white, Palette.BodyText, new Vector2(6f, 2f), true);
            var number = input.gameObject.AddComponent<NumberInputField>();
            number.Configure(input, 0f, 1000f, true);
            number.SetAmount(10f);
            var button = UIBuilder.CreateGameButton("Confirm", window.Content, "读取数值", () =>
            {
                heading.text = "当前数值：" + number.currentValue;
            });
            button.AddComponent<LayoutElement>().preferredHeight = 32f;
            return window;
        }
    }
}
