using System;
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
                Check(window.rootVisualElement.Query<Image>().ToList().Count == 4, "Four project icon sprites loaded");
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
                window.SetPage(new EmptyPanelPage());
                page.Amount.Value = 99;
                Check(number.value == 7, "Rebuild releases prior bindings");
                Check(window.rootVisualElement.Q<FloatField>() == null, "Empty page has no content controls");
                window.SetPage(new GalleryPage());
                Check(window.rootVisualElement.Query<Foldout>().ToList().Count == 3, "Container examples and code are present");
                string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../PreviewDiagnostics/CykModUI"));
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "validation.txt"), "PASS: editor assembly, actual project icons, four layouts, two-way binding, cleanup, empty page, container gallery.\nNo game bootstrap or play mode used.\n");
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
            }
        }
    }
}
