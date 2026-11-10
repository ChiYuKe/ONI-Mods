# 页面框架

推荐新页面从 `UIPage` 开始。`UIBuilder`、输入控制器和 Unity 组件是底层扩展接口；一般表单无需直接使用它们。

## 可直接复制的页面

```csharp
using CykModUI;

public sealed class SettingsPage : UIPage
{
    private readonly UIState<bool> enabled = new UIState<bool>(true);
    private readonly UIState<float> amount = new UIState<float>(10f);
    private readonly UIState<string> name = new UIState<string>("示例");
    private readonly UIState<string> message = new UIState<string>("等待保存");

    public override string Id => "MyMod.Settings";
    public override string Title => "设置";

    public override void Build(UIContainer ui)
    {
        ui.Section("基础设置", form =>
        {
            form.Toggle("启用", enabled);
            form.Number("数量", amount, 0f, 1000f, integer: true);
            form.TextField("名称", name);
            form.Row(row =>
            {
                row.Button("保存", Save).BindEnabled(enabled);
                row.Button("重置数量", () => amount.Value = 10f);
            });
            form.Text("").Bind(message, value => value);
        });
    }

    private void Save()
    {
        // 将 enabled.Value、amount.Value、name.Value 写入自己的配置。
        message.Value = $"已保存：{name.Value} × {amount.Value}";
    }
}

// 游戏 UI 初始化后，从菜单或回调打开：
// UIHandle handle = UI.Open(new SettingsPage());
// handle.Close();
```

无需自行创建 KScreen、设置锚点、添加 LayoutElement、注册输入控制器，或逐个移除绑定。

## 结构与职责

| 层 | 入口 | 职责 |
| --- | --- | --- |
| 页面 | `UIPage` / `UI.Open` / `UIHandle` | 唯一标识、打开、置前、关闭、输入路由和生命周期 |
| 组合布局 | `UIContainer` | Section、Row、Column、Tabs、Code、List、Canvas |
| 控件 | `Text`、`Button`、`Toggle`、`Number`、`TextField` | 继承主题、默认尺寸、事件封装 |
| 状态 | `UIState<T>` | 值变更通知、控件绑定、双向表单同步 |
| 视觉 | `UITheme` | 页面及其所有分区共用的字号、间距、颜色 |
| 底层扩展 | `UIBuilder`、控件的 `Root` | 特殊 Unity 控件、现有界面接入 |

## 页面生命周期

`UI.Open(page)` 默认使用游戏的 overlay canvas，也可传入 `parent`。同一 `Id` 只打开一个页面；重复调用会将已存在页面置前，不会替换模型或再次执行 Build。Id 使用模组前缀，并在页面生命周期内保持不变。

关闭路径包括标题栏、非编辑状态下的 Esc、`UIHandle.Close()`，以及父节点销毁。框架清理状态订阅和控件事件。`OnOpened()` 在构建和激活后调用，`OnClosed()` 在释放绑定后调用。框架不自动暂停模拟；页面打开期间会消费游戏按键，Unity 控件仍正常接收鼠标事件。

`UIPage` 是可保留的页面定义。关闭后复用同一个实例，可保留其中的状态；每次 `new` 页面则得到新的模型。框架只管理它创建的界面及绑定，不替宿主保存游戏数据。

外部事件、计时器等资源在 Build 中注册后，配对清理：

```csharp
// service.Changed += Refresh;
// ui.OnDispose(() => service.Changed -= Refresh);
```

所有 UI 和状态操作都在 Unity 主线程执行。关闭或构建失败时，已注册资源会按相反顺序清理；某项清理失败不会阻止其他清理项。

## 状态与绑定

带图标的按钮只需一行，尺寸、图标位置和事件清理由框架处理：

```csharp
ui.Button("关闭", Close).Icon("cancel");     // 图标与文字
ui.IconButton("cancel", Close, "关闭");     // 纯图标，附悬停提示
ui.Button("关闭", Close).Icon("cancel", UIIconPosition.Top);   // 上图标下文字
ui.Button("关闭", Close).Icon("cancel", UIIconPosition.Right); // 左文字右图标
ui.Button("关闭", Close).Icon("cancel", UIIconPosition.Bottom); // 上文字下图标
```

`Icon` 与 `IconButton` 都支持游戏图标名称或自己的 `Sprite`。纯图标按钮默认是与主题控件高度相同的方形；图文按钮自动为图标留出文字空间。`Close` 替换为自己的点击方法，图标名称需存在于游戏资源中。

`UIIconPosition.Left` 是默认布局。Top / Bottom 自动将按钮高度增加到至少 64，分别把图标放在文字上方 / 下方；Right 把图标放在文字右边。图标布局只在创建、换布局或绑定文字从有到无时更新，不逐帧重排。演示页「框架概览 → 按钮、排版和状态」按两行展示四种方向。

```csharp
var value = new UIState<float>(10f);
ui.Number("数量", value, 0f, 1000f, integer: true);
ui.Text("").Bind(value, n => $"当前：{n}");
ui.Button("改成 42", () => value.Value = 42f);

var active = new UIState<bool>(true);
ui.Toggle("启用", active);
ui.Button("提交", Save).BindEnabled(active);
ui.Text("启用时才显示").BindVisible(active);
```

绑定立即应用初值；相同值不会重复通知。数字输入和文本输入在失焦时提交。数字绑定会将模型归一化到有效范围（整数模式先将边界收缩到范围内的整数），NaN 回退到最小值。

直接调用 `state.Subscribe(callback)` 返回 `IDisposable`，由调用方清理；通过框架控件建立的绑定会自动清理。列表等引用类型应替换为新值，不能只修改原集合并期待刷新。订阅回调应避免互相矛盾、无限循环地修改同一状态。

## 布局、控件与主题

```csharp
ui.Section("分区标题", section =>
{
    section.Row(row =>
    {
        row.Text("说明");
        row.Button("操作", Save).Width(120f).Tooltip("保存当前配置");
    });
}, description: "分区说明");

ui.Tabs(
    new UITab("常规", tab => tab.Text("常规内容")),
    new UITab("高级", tab => tab.Text("高级内容")));
ui.Code("ui.Button(\"保存\", Save);");
```

纵向布局自动计算文本和嵌套布局的高度；行布局共享宽度。`Height`、`Width`、`Grow`、`Tooltip`、`Visible`、`BindVisible` 是通用控件方法。`Button` 支持 `Primary`、`Enabled`、`BindEnabled`、`BindText`；`Text` 支持 `Color` 和 `Bind`。这些不是 DOM / CSS 布局，仍遵循 Unity 布局规则。

Tabs 只在首次访问某个标签时创建其内容；已访问内容保留，切换时控制可见性，避免重复构建。每次打开从首个标签开始。`Code` 默认显示折叠的「调用示例」入口，首次展开时才创建代码文本。其他高级内容也可用 `ui.Foldout("高级设置", body => { /* 控件 */ });` 按需构建。

```csharp
// 默认沿用储存网络的浅灰窗口、暖灰卡片、紫红标题栏和蓝 / 粉按钮。
var page = new SettingsPage();
page.Theme = new UITheme { FontSize = 15, Spacing = 10f, Padding = 14 };
UI.Open(page);
```

主题用于创建控件，不提供运行时热换肤。布局存储沿用 `IWindowLayoutStore`：把 `page.LayoutStore` 指向宿主实现，页面 Id 即存储键。

## 列表

```csharp
// items: UIState<IReadOnlyList<Item>>
ui.List(items, item => item.Id, (row, item) =>
{
    row.Row(line =>
    {
        line.Text(item.Title);
        line.Button("选择", () => Select(item)).Width(100f);
    });
});
// items.Value = newItems;
```

键必须非空且唯一。未变化条目复用行并更新顺序；发生变化的条目重建行，移除的行释放绑定与事件。数据使用不可变对象，并实现合适的值相等判断；可变对象原地修改不会触发重建。此列表适合一般表单条目，不自带虚拟化；超大列表可使用底层 `VirtualizedRange`。

## 画布

```csharp
var canvas = ui.Canvas(new UnityEngine.Vector2(1100, 420), 240, graph =>
{
    graph.Node("节点", new UnityEngine.Vector2(24, -32),
        new UnityEngine.Vector2(145, 72));
});
ui.Button("重置", canvas.Reset);
```

框架创建裁剪视口、滚轮保护和平移缩放组件。节点坐标从左上角开始，向下使用负 Y。需要特殊效果时可访问 `Root` 接入 Unity 组件；额外订阅通过 `ui.OnDispose` 清理。

## 性能与视觉约定

- 常用界面使用静态背景和边框，不添加持续动画或模糊效果。
- 默认颜色来自储存网络的 Palette。窗口、内容区、卡片和标题栏分层，正文使用深色，标题栏和按钮使用浅色文字；输入框使用白底和蓝色选区。
- `ui.Button("保存", Save).Primary()` 强调主要操作；普通按钮使用储存网络的蓝色，主操作和启用状态使用粉色。`Success`、`Warning`、`Danger` 沿用原面板状态色。
- 状态监听快照在订阅变化时失效，稳定通知路径复用快照；按钮缓存 KButton、KImage 和文字组件。
- 列表复用键集合和移除缓冲区，未变更顺序不重复设置 sibling index。大型列表仍需要虚拟化，普通 List 不会自动限制可见行数。
- 容器在不可见状态下组装完成再激活；隐藏输入框不强制立即布局，文本焦点使用事件处理，避免每个输入框逐帧轮询。
- 标签页和折叠内容按需创建并保留。不可见内容不渲染，但已访问内容仍占内存，其状态订阅仍有效；没有宣称隐藏页面零成本。

.NET 8 检查中，两个固定订阅者、预热后的 10,000 次整数状态通知，通知路径分配为 **0 托管字节**。这不包含字符串格式化、首次绑定或控件创建，也不代表游戏 Mono 运行时的帧耗时已经测量。

## 验证

`dotnet run --project CykModUI.Tests -c Release` 检查状态初值、去重、重入归一化、取消订阅、关闭清理和失败恢复。它不依赖游戏运行时。库和演示模组另行使用本机游戏程序集编译；布局、中文字体、输入焦点和退出存档行为仍需游戏内检查。
