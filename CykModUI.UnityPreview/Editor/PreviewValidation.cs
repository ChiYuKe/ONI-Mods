using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CykModUI.UnityPreview
{
    public static class PreviewValidation
    {
        public static void Run()
        {
            UIPreviewWindow window = null;
            try
            {
                var page = new ValidationPage();
                window = UI.Open(page);
                Check(page.Buttons.Length == 4 && page.Buttons.All(button => button != null), "Four buttons constructed");
                Check(page.Buttons.All(button => button.Root.Q<Image>("Icon")?.sprite != null), "Four project icon sprites loaded");
                Check(page.Buttons[0].Root.style.flexDirection.value == FlexDirection.Row, "Left layout");
                Check(page.Buttons[1].Root.style.flexDirection.value == FlexDirection.Row, "Right layout");
                Check(page.Buttons[2].Root.style.flexDirection.value == FlexDirection.Column, "Top layout");
                Check(page.Buttons[3].Root.style.flexDirection.value == FlexDirection.Column, "Bottom layout");
                var number = window.rootVisualElement.Q<FloatField>();
                Check(number != null && number.value == 10, "Initial number binding");
                page.Amount.Value = 42;
                Check(number.value == 42, "Model updates editor control");
                number.value = 7;
                Check(page.Amount.Value == 7, "Editor control updates model");
                var original = page.Rows.Root.Q("Item.B");
                page.Items.Value = new[] { "B", "C" };
                Check(ReferenceEquals(page.Rows.Root[0], original), "List preserves unchanged rows when reordered");
                Check(page.Rows.Root.childCount == 2 && page.Rows.Root.Q("Item.A") == null, "List removes old rows");
                Check(page.Canvas.Root.Q<Label>().text == "开始", "Canvas node built");
                window.SetPage(new EmptyPanelPage());
                page.Amount.Value = 99;
                Check(number.value == 7, "Rebuild releases prior bindings");
                Check(window.rootVisualElement.Q<FloatField>() == null, "Empty page has no content controls");
                window.SetPage(new GalleryPage());
                var labels = window.rootVisualElement.Query<Label>().ToList().Select(label => label.text).ToArray();
                var tabs = new[] { "框架概览", "容器布局", "表单与绑定", "列表与状态", "画布与主题" };
                Check(tabs.All(labels.Contains), "All five game demo tabs are present");
                Check(window.rootVisualElement.Query<Button>("foldout-toggle").ToList().Count == 3, "Overview code examples are present");
                string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../PreviewDiagnostics/CykModUI"));
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "validation.txt"), "PASS: game demo gallery tabs, icons, layouts, bindings, keyed rows, canvas node, cleanup and empty page.\n");
                Debug.Log("CYKMODUI_PREVIEW_VALIDATION_PASS");
            }
            finally { if (window != null) window.Close(); }
        }

        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("CykModUI preview: " + message); Debug.Log("CYKMODUI_CHECK " + message); }

        private sealed class ValidationPage : UIPage
        {
            public readonly UIState<float> Amount = new UIState<float>(10);
            public readonly UIButton[] Buttons = new UIButton[4];
            public readonly UIState<IReadOnlyList<string>> Items = new UIState<IReadOnlyList<string>>(new[] { "A", "B" });
            public UIList<string> Rows { get; private set; }
            public UICanvas Canvas { get; private set; }
            public override string Id => "CykModUI.Validation";
            public override string Title => "Validation";
            public override void Build(UIContainer ui)
            {
                ui.Row(row =>
                {
                    var positions = new[] { UIIconPosition.Left, UIIconPosition.Right, UIIconPosition.Top, UIIconPosition.Bottom };
                    for (int i = 0; i < positions.Length; i++) Buttons[i] = row.Button(positions[i].ToString(), () => { }).Icon("cancel", positions[i]);
                });
                ui.Number("Number", Amount, 0, 1000, true);
                Rows = ui.List(Items, item => item, (row, item) => row.Text(item));
                Canvas = ui.Canvas(new Vector2(1100f, 420f), 240f,
                    graph => graph.Node("开始", new Vector2(24f, -32f), new Vector2(145f, 72f)));
            }
        }
    }
}
