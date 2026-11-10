using CykModUI;

namespace CykModUI.UnityPreview
{
    public sealed class GalleryPage : UIPage
    {
        private readonly UIState<string> name = new UIState<string>("我的仓库");
        private readonly UIState<string> status = new UIState<string>("编辑器预览已就绪，无需 Play");
        private readonly UIState<int> clicks = new UIState<int>(0);
        private readonly UIState<bool> enabled = new UIState<bool>(true);
        private readonly UIState<float> amount = new UIState<float>(10f);
        public override string Id => "CykModUI.EditorGallery";
        public override string Title => "CykModUI · 储存网络风格预览";

        public override void Build(UIContainer ui)
        {
            ui.Heading("容器与控件");
            ui.Text("").Bind(status, value => value).Color(ui.Theme.Success);
            ui.Tabs(new UITab("容器布局", Containers), new UITab("按钮与图标", Buttons), new UITab("表单绑定", Form));
        }

        private void Containers(UIContainer ui)
        {
            ui.Section("基础设置", section =>
            {
                section.Column(column =>
                {
                    column.TextField("名称", name);
                    column.Button("保存", () => status.Value = "已保存：" + name.Value).Primary();
                });
                section.Code("ui.Section(\"基础设置\", section => {\n" +
                    "    section.Column(column => {\n" +
                    "        column.TextField(\"名称\", name);\n" +
                    "        column.Button(\"保存\", Save).Primary();\n    });\n});");
            }, "Section：背景与标题；Column：控件从上到下排列。");
            ui.Section("横向排列 · Row", section =>
            {
                section.Row(row =>
                {
                    row.Button("左侧按钮", () => status.Value = "点击了左侧按钮");
                    row.Button("右侧按钮", () => status.Value = "点击了右侧按钮");
                });
                section.Code("ui.Row(row => {\n    row.Button(\"左侧按钮\", LeftClick);\n    row.Button(\"右侧按钮\", RightClick);\n});");
            });
            ui.Section("纵向排列 · Column", section =>
            {
                section.Column(column =>
                {
                    column.Text("这是一段说明文字");
                    column.Button("下面的按钮", () => status.Value = "点击了下面的按钮");
                });
                section.Code("ui.Column(column => {\n    column.Text(\"这是一段说明文字\");\n    column.Button(\"下面的按钮\", Click);\n});");
            });
        }

        private void Buttons(UIContainer ui)
        {
            ui.Section("普通与强调按钮", section =>
            {
                section.Row(row =>
                {
                    row.Button("普通按钮", () => clicks.Value++);
                    row.Button("强调按钮", () => status.Value = "点击了强调按钮").Primary();
                    row.Button("禁用按钮", () => { }).Enabled(false);
                });
                section.Text("").Bind(clicks, count => "已点击 " + count + " 次");
            });
            ui.Section("图标四方向", section =>
            {
                section.Row(row =>
                {
                    row.Button("左图标右文字", () => status.Value = "Left").Icon("cancel", UIIconPosition.Left);
                    row.Button("左文字右图标", () => status.Value = "Right").Icon("cancel", UIIconPosition.Right);
                });
                section.Row(row =>
                {
                    row.Button("上图标下文字", () => status.Value = "Top").Icon("cancel", UIIconPosition.Top);
                    row.Button("上文字下图标", () => status.Value = "Bottom").Icon("cancel", UIIconPosition.Bottom);
                });
                section.IconButton("cancel", () => status.Value = "点击了纯图标按钮", "图标按钮");
                section.Code("ui.Button(\"关闭\", Close).Icon(\"cancel\", UIIconPosition.Left);\n" +
                    "ui.Button(\"关闭\", Close).Icon(\"cancel\", UIIconPosition.Right);\n" +
                    "ui.Button(\"关闭\", Close).Icon(\"cancel\", UIIconPosition.Top);\n" +
                    "ui.Button(\"关闭\", Close).Icon(\"cancel\", UIIconPosition.Bottom);");
            });
        }

        private void Form(UIContainer ui)
        {
            ui.Section("状态与双向绑定", section =>
            {
                section.Toggle("启用功能", enabled);
                section.Number("数量（0～1000）", amount, 0, 1000, true);
                section.TextField("名称", name);
                section.Text("").Bind(amount, value => "当前数量：" + value);
                section.Text("").Bind(name, value => "当前名称：" + value);
                section.Row(row =>
                {
                    row.Button("保存", () => status.Value = "已保存：" + name.Value + " × " + amount.Value).Primary().BindEnabled(enabled);
                    row.Button("设为 42", () => amount.Value = 42);
                });
                section.Text("启用时显示的内容").BindVisible(enabled);
            });
        }
    }
}
