using System.Collections.Generic;
using System.Linq;
using CykModUI;
using UnityEngine;

#if UNITY_EDITOR
namespace CykModUI.UnityPreview
#else
namespace CykModUIDemo
#endif
{
    internal sealed class GalleryPage : UIPage
    {
        private readonly DemoModel model = new DemoModel();
        public override string Id => "CykModUIDemo.Gallery";
        public override string Title => "CykModUI · 页面框架演示";
        public override Vector2 Size => new Vector2(820f, 740f);

        public override void Build(UIContainer ui)
        {
            ui.Heading("面板、表单与数据视图");
            ui.Text("选择标签体验交互，展开「调用示例」查看实现。").Color(ui.Theme.Muted);
            ui.Text("").Bind(model.Status, value => value).Color(ui.Theme.Success);
            ui.Tabs(new UITab("框架概览", Overview), new UITab("容器布局", Containers), new UITab("表单与绑定", Form),
                new UITab("列表与状态", Collections), new UITab("画布与主题", Canvas));
        }

        private void Containers(UIContainer ui)
        {
            ui.Section("基础设置", section =>
            {
                section.Column(column =>
                {
                    column.TextField("名称", model.Name);
                    column.Button("保存", () => model.Status.Value = "已保存：" + model.Name.Value).Primary();
                });
                section.Code("ui.Section(\"基础设置\", section => {\n" +
                    "    section.Column(column => {\n" +
                    "        column.TextField(\"名称\", name);\n" +
                    "        column.Button(\"保存\", Save).Primary();\n" +
                    "    });\n});");
            }, "Section 提供标题和背景；内部使用 Column 纵向放置控件。");
            ui.Section("横向排列 · Row", section =>
            {
                section.Row(row =>
                {
                    row.Button("左侧按钮", () => model.Status.Value = "点击了 Row 中的左侧按钮");
                    row.Button("右侧按钮", () => model.Status.Value = "点击了 Row 中的右侧按钮");
                });
                section.Code("ui.Row(row => {\n" +
                    "    row.Button(\"左侧按钮\", LeftClick);\n" +
                    "    row.Button(\"右侧按钮\", RightClick);\n});");
            }, "同一个 Row 内的控件从左到右排列。");
            ui.Section("纵向排列 · Column", section =>
            {
                section.Column(column =>
                {
                    column.Text("这是一段说明文字");
                    column.Button("下面的按钮", () => model.Status.Value = "点击了 Column 中的按钮");
                });
                section.Code("ui.Column(column => {\n" +
                    "    column.Text(\"这是一段说明文字\");\n" +
                    "    column.Button(\"下面的按钮\", Click);\n});");
            }, "同一个 Column 内的控件从上到下排列。");
        }

        private void Overview(UIContainer ui)
        {
            ui.Section("统一的页面结构", section =>
            {
                section.Text("UI.Open(page) → UIPage.Build(ui) → Section / Row / 控件");
                section.Text("打开同一 Id 会复用已有页面。标题栏、Esc、屏幕遮罩和关闭后的订阅释放由框架处理。");
                section.Code("class SettingsPage : UIPage\n{\n" +
                    "    public override string Id => \"MyMod.Settings\";\n" +
                    "    public override string Title => \"设置\";\n" +
                    "    public override void Build(UIContainer ui)\n    {\n" +
                    "        ui.Section(\"基础设置\", form =>\n" +
                    "            form.Button(\"保存\", () => Save()));\n    }\n" +
                    "    void Save() { /* 保存你的配置 */ }\n}\nUI.Open(new SettingsPage());");
            });
            ui.Section("按钮、排版和状态", section =>
            {
                section.Row(row =>
                {
                    row.Button("点击计数", () => model.Clicks.Value++);
                    row.Button("恢复默认", model.Reset);
                    row.Button("禁用按钮", () => { }).Enabled(false);
                });
                section.Text("").Bind(model.Clicks, count => "已点击 " + count + " 次");
                section.Text("图标位置：左 / 右 / 上 / 下");
                section.Row(row =>
                {
                    row.Button("左图标右文字", () => model.Status.Value = "点击了左侧图标按钮").Icon("cancel", UIIconPosition.Left);
                    row.Button("左文字右图标", () => model.Status.Value = "点击了右侧图标按钮").Icon("cancel", UIIconPosition.Right);
                });
                section.Row(row =>
                {
                    row.Button("上图标下文字", () => model.Status.Value = "点击了顶部图标按钮").Icon("cancel", UIIconPosition.Top);
                    row.Button("上文字下图标", () => model.Status.Value = "点击了底部图标按钮").Icon("cancel", UIIconPosition.Bottom);
                });
                section.IconButton("cancel", () => model.Status.Value = "点击了图标按钮", "图标按钮演示");
                section.Code("ui.Button(\"关闭\", Close).Icon(\"cancel\");\n" +
                    "ui.Button(\"关闭\", Close).Icon(\"cancel\", UIIconPosition.Top);\n" +
                    "ui.Button(\"关闭\", Close).Icon(\"cancel\", UIIconPosition.Right);\n" +
                    "ui.Button(\"关闭\", Close).Icon(\"cancel\", UIIconPosition.Bottom);\n" +
                    "ui.IconButton(\"cancel\", Close, \"关闭\");");
                section.Code("var clicks = new UIState<int>(0);\n" +
                    "ui.Row(row => {\n    row.Button(\"点击\", () => clicks.Value++);\n" +
                    "    row.Button(\"禁用\", () => {}).Enabled(false);\n});\n" +
                    "ui.Text(\"\").Bind(clicks, n => $\"已点击 {n} 次\");");
            });
        }

        private readonly UIState<int> mode = new UIState<int>(1);
        private readonly UIState<float> capacity = new UIState<float>(25f);

        private void Form(UIContainer ui)
        {
            ui.Section("选项与进度", section =>
            {
                section.Choice("分拣模式", mode, "手动", "自动", "暂停");
                section.Text("").Bind(mode, index => "当前模式：" + (index == 0 ? "手动" : index == 1 ? "自动" : "暂停"));
                section.Progress("仓库容量", capacity);
                section.Row(row =>
                {
                    row.Button("增加 25%", () => capacity.Value = Mathf.Min(100f, capacity.Value + 25f));
                    row.Button("重置", () => { mode.Value = 0; capacity.Value = 25f; });
                });
                section.Code("var mode = new UIState<int>(1);\n" +
                    "var capacity = new UIState<float>(25f);\n" +
                    "ui.Choice(\"分拣模式\", mode, \"手动\", \"自动\", \"暂停\");\n" +
                    "ui.Progress(\"仓库容量\", capacity);\n" +
                    "capacity.Value = 75f;");
            }, "点击模式切换选项，增加容量查看进度。");
            ui.Section("双向绑定表单", form =>
            {
                form.Toggle("启用功能", model.Enabled);
                form.Number("数量（0～1000，整数）", model.Amount, 0f, 1000f, integer: true);
                form.TextField("名称（最多 80 字符）", model.Name);
                form.Text("").Bind(model.Amount, value => "当前数量：" + value);
                form.Text("").Bind(model.Name, value => "当前名称：" + value);
                form.Row(row =>
                {
                    row.Button("保存表单", () => model.Status.Value = "已保存：" + model.Name.Value + " × " + model.Amount.Value).Primary()
                        .BindEnabled(model.Enabled);
                    row.Button("用代码设为 42", () => model.Amount.Value = 42f);
                });
                form.Text("仅在启用时显示的提示").BindVisible(model.Enabled);
            }, "输入失焦后提交到模型；改变模型也会自动刷新输入框、文字和按钮。");
            ui.Code("var enabled = new UIState<bool>(true);\nvar amount = new UIState<float>(10f);\n" +
                "var name = new UIState<string>(\"示例\");\n" +
                "ui.Toggle(\"启用\", enabled);\nui.Number(\"数量\", amount, 0f, 1000f, integer: true);\n" +
                "ui.TextField(\"名称\", name);\nui.Button(\"保存\", Save).BindEnabled(enabled);\n" +
                "ui.Text(\"\").Bind(amount, n => $\"数量：{n}\");\namount.Value = 42f; // 自动刷新");
        }

        private void Collections(UIContainer ui)
        {
            ui.Section("按稳定键更新列表", section =>
            {
                section.Row(row =>
                {
                    row.Button("显示 5 项", () => model.SetItemCount(5));
                    row.Button("显示 20 项", () => model.SetItemCount(20));
                    row.Button("反转顺序", () => model.Items.Value = model.Items.Value.Reverse().ToArray());
                });
                section.Text("").Bind(model.Items, items => "当前条目：" + items.Count);
                section.List(model.Items, item => item.Id, (row, item) =>
                    row.Row(line =>
                    {
                        line.Text(item.Title);
                        line.Button("选择", () => model.Status.Value = "选中：" + item.Title).Width(100f);
                    }));
            }, "模型替换后自动刷新；未变化的键复用行，删除的行自动释放订阅。");
            ui.Code("var items = new UIState<IReadOnlyList<Item>>(initialItems);\n" +
                "ui.List(items, item => item.Id, (row, item) => {\n" +
                "    row.Text(item.Title);\n    row.Button(\"选择\", () => Select(item));\n});\n" +
                "items.Value = nextItems; // 新增、删除、排序统一处理");
        }

        private void Canvas(UIContainer ui)
        {
            ui.Section("可拖动与缩放的画布", section =>
            {
                var canvas = section.Canvas(new Vector2(1100f, 420f), 240f, graph =>
                {
                    for (int i = 0; i < 6; i++)
                        graph.Node("示例节点 " + (i + 1), new Vector2(24f + i * 175f, -32f - i % 2 * 150f),
                            new Vector2(145f, 72f), i % 2 == 0 ? Palette.PositiveStatus : Theme.Selected);
                });
                section.Button("重置视图", canvas.Reset);
                section.Code("var canvas = ui.Canvas(new Vector2(1100, 420), 240, graph => {\n" +
                    "    graph.Node(\"开始\", new Vector2(24, -32), new Vector2(145, 72));\n});\n" +
                    "ui.Button(\"重置\", canvas.Reset);");
            }, "在画布中拖动、滚轮缩放。视口、裁剪和滚轮保护由框架配置。");
            ui.Section("继承页面主题", section =>
            {
                section.Text("字号、间距、卡片背景、按钮和选中颜色都取自同一份 UITheme。");
                section.Row(row =>
                {
                    row.Text("正文");
                    row.Text("成功").Color(Theme.Success);
                    row.Text("警告").Color(Theme.Warning);
                    row.Text("危险").Color(Theme.Danger);
                });
                section.Code("page.Theme = new UITheme { FontSize = 15, Spacing = 10f };\nUI.Open(page);");
            });
        }

        public override void OnOpened() => model.Status.Value = "准备就绪 · 所有操作仅影响演示数据";
    }

    internal sealed class DemoModel
    {
        public UIState<int> Clicks { get; } = new UIState<int>(0);
        public UIState<bool> Enabled { get; } = new UIState<bool>(true);
        public UIState<float> Amount { get; } = new UIState<float>(10f);
        public UIState<string> Name { get; } = new UIState<string>("示例名称");
        public UIState<string> Status { get; } = new UIState<string>("");
        public UIState<IReadOnlyList<DemoItem>> Items { get; } = new UIState<IReadOnlyList<DemoItem>>(CreateItems(5));
        public void SetItemCount(int count) => Items.Value = CreateItems(count);
        public void Reset()
        {
            Clicks.Value = 0; Enabled.Value = true; Amount.Value = 10f;
            Name.Value = "示例名称"; SetItemCount(5); Status.Value = "已恢复默认状态";
        }
        private static DemoItem[] CreateItems(int count) => Enumerable.Range(1, count)
            .Select(index => new DemoItem(index.ToString(), "演示项目 " + index)).ToArray();
    }

    internal sealed class DemoItem : System.IEquatable<DemoItem>
    {
        public string Id { get; }
        public string Title { get; }
        public DemoItem(string id, string title) { Id = id; Title = title; }
        public bool Equals(DemoItem other) => other != null && Id == other.Id && Title == other.Title;
        public override bool Equals(object other) => Equals(other as DemoItem);
        public override int GetHashCode() => Id.GetHashCode();
    }
}
