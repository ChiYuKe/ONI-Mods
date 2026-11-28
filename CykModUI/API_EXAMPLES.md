# CykModUI 函数调用示例

本文是底层控件接入文档。新页面优先使用 [页面框架](FRAMEWORK.md)，无需逐项配置 Unity 布局和输入组件。

所有界面示例在游戏 UI 已初始化后、主线程中调用。`parent` 是已有 KScreen / Canvas 下的 UI 节点；不要在 `OnLoad` 中创建窗口。示例之间的变量按需独立使用。

```csharp
using CykModUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
```

## 1. 初始化与窗口

在模组的 `UserMod2.OnLoad(Harmony harmony)` 内调用：

```csharp
base.OnLoad(harmony);
InputIntegration.Install(); // 重复调用安全；输入焦点、光标及滚轮保护
```

在宿主屏幕中创建窗口：

```csharp
UIWindow window = UIBuilder.CreateWindow(
    parent,                    // Transform，宿主 UI 节点
    "MyMod.Settings",          // 对象名
    "设置",                    // 标题
    new Vector2(760f, 680f));   // 宽、高，Canvas 单位

Transform content = window.Content;  // 添加业务控件的位置
window.Scroll.verticalNormalizedPosition = 1f; // 滚动至顶部
window.Rect.anchoredPosition = Vector2.zero;    // 窗口居中
// window.Close(); // 销毁窗口视图
```

`UIWindow` 是视图；宿主负责 `KScreen.Activate/Deactivate`、Esc、遮罩和自身销毁。标题栏关闭按钮只销毁窗口视图，宿主可检查 `window.Root == null` 后退出。完整生命周期示例见 `CykModUIDemo/DemoScreen.cs`。

## 2. 文本、背景与布局

```csharp
var box = UIBuilder.CreateBox("Section", content, Palette.ContentBackground);
UIBuilder.AddVerticalContainer(box,
    spacing: 8f, left: 12, right: 12, top: 8, bottom: 8);

TextMeshProUGUI label = UIBuilder.CreateText(
    "Description", box.transform, "说明文字", 14, TextAlignmentOptions.MidlineLeft);
label.color = Palette.BodyText;
label.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
```

`AddVerticalContainer` 添加纵向布局；父布局用 `LayoutElement` 确定孩子的尺寸。`CreateBox`、`CreateText` 和按钮工厂不自动添加 `LayoutElement`。

对于不由布局组管理、需要铺满父节点的文本或图像：

```csharp
UIBuilder.Stretch(rect, horizontal: 10f, vertical: 4f);
// rect 是 RectTransform；四边分别预留横向 10、纵向 4 个单位。
```

## 3. 按钮、图标与交互状态

```csharp
var button = UIBuilder.CreateGameButton(
    "Apply", content, "应用", () => Debug.Log("已应用"));
button.AddComponent<LayoutElement>().preferredHeight = 34f;

// 自定义配色按钮
var pink = UIBuilder.CreateStyledButton(
    "Enabled", content, "已启用", () => Debug.Log("切换"), UIBuilder.KleiPinkStyle());
pink.AddComponent<LayoutElement>().preferredHeight = 34f;

// 切换现有按钮样式
KImage image = button.GetComponent<KImage>();
image.colorStyleSetting = UIBuilder.KleiPinkStyle();
image.ColorState = KImage.ColorSelector.Inactive;

// 禁用：交互与视觉一起设置
button.GetComponent<KButton>().isInteractable = false;
image.ColorState = KImage.ColorSelector.Disabled;

// 恢复
button.GetComponent<KButton>().isInteractable = true;
image.ColorState = KImage.ColorSelector.Inactive;

// 图标按钮与关闭按钮；尺寸需按宿主布局设置
Sprite icon = Assets.GetSprite("cancel");
var iconButton = UIBuilder.CreateIconOnlyButton("Icon", content, icon, () => Debug.Log("图标"));
iconButton.AddComponent<LayoutElement>().preferredHeight = 32f;
var close = UIBuilder.CreateCloseIconButton("Close", content, () => window.Close());
close.AddComponent<LayoutElement>().preferredHeight = 32f;
```

自定义样式：`UIBuilder.CreateColorStyle(normal, hover, pressed)`，三个参数均为 `Color`。`KleiBlueStyle()`、`KleiPinkStyle()` 返回缓存的共享样式；不要直接修改它们的颜色字段。

## 4. 数字输入框

```csharp
KInputTextField input = InputBuilder.CreateKNumberInput(
    content, "Amount", "10",                 // 父节点、对象名、初始文本
    260f, 34f, 14,                           // 宽、高、字号
    TextAlignmentOptions.MidlineLeft,         // 对齐方式
    Color.white, Palette.BodyText,            // 内部背景、文字色
    new Vector2(6f, 2f), true);               // 文本内边距、是否添加焦点描边

NumberInputField number = input.gameObject.AddComponent<NumberInputField>();
number.Configure(input, min: 0f, max: 1000f, integer: true);
number.SetAmount(10f); // 规范化并更新显示值
number.onStartEdit += () => Debug.Log("开始编辑");
number.onEndEdit += () => Debug.Log("提交数值：" + number.currentValue);

// 小数模式：Configure(..., integer: false)
// number.SetDisplayValue("自定义显示"); 仅改显示，不更新 currentValue
```

`NumberInputField` 在失焦时解析输入、限制范围，并触发无参数的 `onEndEdit`。需要结果时从 `currentValue` 读取。输入框工厂本身只创建外观和 TMP 输入，不自动添加数值控制器。

## 5. 文本输入框

```csharp
var text = InputBuilder.CreateKNumberInput(
    content, "Name", "初始文本", 300f, 34f, 14,
    TextAlignmentOptions.MidlineLeft, Color.white, Palette.BodyText,
    new Vector2(6f, 2f), true);
text.contentType = TMP_InputField.ContentType.Standard;
text.characterLimit = 80;
text.gameObject.AddComponent<TextInputGuard>().Configure(
    text, text.GetComponent<Image>(), text.GetComponent<Outline>());
text.onEndEdit.AddListener(value => Debug.Log("提交文本：" + value));

bool editing = InputIntegration.IsTextInputFocused; // 本库输入框是否正在编辑
```

文本输入不添加 `NumberInputField`。同一输入框选择 `TextInputGuard` 或 `NumberInputField` 中的一种，避免重复管理焦点。

## 6. 配色与滑块皮肤

```csharp
label.color = Palette.HeadingText; // 标题
label.color = Palette.BodyText;    // 正文
label.color = Palette.MutedText;   // 次要说明
var stateColor = Palette.GetEnabledStatusColor(true);
// 其他：PositiveStatus、WarningStatus、NeutralStatus、DangerStatus
// 背景：WindowBackground、HeaderBackground、ContentBackground、RowBackground

// 已有 Slider 的各个 Image，可分别使用原版皮肤。
UIBuilder.ApplyOniSliderFrame(frameImage);
UIBuilder.ApplyOniSliderFill(fillImage);
UIBuilder.ApplyOniSliderFillCap(capImage);
UIBuilder.ApplyOniSliderHandle(handleImage);
```

这些函数只设置外观，不创建 Slider，也不绑定数值。`frameImage` 等参数均为已有的 `UnityEngine.UI.Image`。

## 7. 列表行复用

界面创建时保留一个缓存实例：

```csharp
var cache = new KeyedRowCache(listParent, maxInactiveEntries: 32, maxInactiveGenerations: 3);
```

每次刷新按顺序执行 `Begin → Use → Commit`：

```csharp
cache.Begin();
for (int i = 0; i < 20; i++)
{
    int index = i;
    GameObject row = cache.Use("item-" + index, () =>
    {
        var created = UIBuilder.CreateBox("Row", listParent, Palette.RowBackground);
        created.AddComponent<LayoutElement>().preferredHeight = 30f;
        return created;
    });
    // 在这里更新 row 的文字和状态；工厂仅在缓存缺失时运行。
}
cache.Commit(); // 隐藏本轮未使用的行并淘汰过期项
// 界面销毁且不再使用缓存时：cache.ClearDestroy();
```

键值应唯一、稳定。重建某项可调用 `cache.Use(key, factory, recreate: true)`。

## 8. 平移与缩放画布

```csharp
var viewport = UIBuilder.CreateBox("Viewport", content, Palette.BlueButtonNormal);
viewport.AddComponent<LayoutElement>().preferredHeight = 220f;
viewport.AddComponent<RectMask2D>();
viewport.AddComponent<ScrollWheelBlocker>();

var canvas = UIBuilder.CreateBox("CanvasContent", viewport.transform, Palette.RowBackground);
RectTransform contentRect = canvas.GetComponent<RectTransform>();
contentRect.anchorMin = contentRect.anchorMax = contentRect.pivot = new Vector2(0f, 1f);
contentRect.sizeDelta = new Vector2(1100f, 420f);
// 把节点添加到 canvas.transform，使用各自的位置和尺寸。

var panZoom = viewport.AddComponent<PanZoom>();
panZoom.Configure(viewport.GetComponent<RectTransform>(), contentRect);

// 重置
contentRect.anchoredPosition = Vector2.zero;
panZoom.Configure(viewport.GetComponent<RectTransform>(), contentRect);
```

`Configure` 重置缩放为 1 并限制位置。拖动和滚轮由组件自动处理。视口需要可接收射线的 Image；`InputIntegration.Install()` 配合 `ScrollWheelBlocker` 阻止游戏镜头跟随滚轮缩放。

## 9. 拖动和布局存储

已有窗口可以单独挂拖动组件：

```csharp
header.gameObject.AddComponent<WindowDrag>().Configure(
    targetRect: windowRect,
    key: "MyMod.Main",
    dragEnded: rect => Debug.Log(rect.anchoredPosition),
    store: store);
WindowDrag.ClampToScreen(windowRect, visibleMargin: 48f);
WindowDrag.SaveLayout("MyMod.Main", windowRect, store);
WindowDrag.TryApplyLayout("MyMod.Main", windowRect,
    minSize: new Vector2(320f, 200f),
    maxSize: new Vector2(1200f, 900f), store: store);
```

`store` 实现 `IWindowLayoutStore`；示例为内存存储，可替换成宿主自己的配置文件：

```csharp
public sealed class LayoutStore : IWindowLayoutStore
{
    private readonly System.Collections.Generic.Dictionary<string, WindowLayout> values =
        new System.Collections.Generic.Dictionary<string, WindowLayout>();

    public bool TryLoad(string key, out WindowLayout layout) => values.TryGetValue(key, out layout);
    public void Save(string key, WindowLayout layout) => values[key] = layout;
}
```

`CreateWindow(..., layoutKey: "MyMod.Main", layoutStore: store)` 已自动配置拖动和恢复；无需再次添加 `WindowDrag`。同一个存储实例要保留到下次打开；上述内存示例不会跨游戏进程保存。

## 10. 虚拟列表与刷新辅助

```csharp
var range = VirtualizedRange.Calculate(
    totalCount: 1000, virtualizationThreshold: 100, overscan: 2,
    rowHeight: 30f, spacing: 4f, verticalPadding: 8f,
    scrollOffset: 300f, viewportHeight: 500f);
for (int i = range.First; i < range.LastExclusive; i++)
{
    // 创建或更新第 i 项。完整内容高度与可见行的位置由宿主维护。
}

var debounce = new DebounceGate(0.2f); // 此实例保存在宿主字段中
debounce.Request();                   // 内容变更时请求，重复请求重新计时
// 在 Update 中：if (debounce.Advance(Time.unscaledDeltaTime)) Refresh();

var queue = new FrameWorkQueue();     // 保存在宿主字段中
queue.Enqueue(() => Debug.Log("更新一行"),
    alive: () => window.Root != null,
    ready: () => window.Root.activeInHierarchy);
// 每帧调用：单次任务不可中断，时间预算是协作式限制。
queue.Run(maxItems: 8, milliseconds: 2.0);
// 取消剩余工作：queue.Clear();

var history = new FixedRingBuffer<float>(60);
history.Add(12.5f);                   // 超过容量时覆盖最早记录
if (history.TryGetLast(out float latest)) Debug.Log(latest);
history.Clear();
```

## 11. 清理

宿主退出时清理自己持有的缓存、任务和 KScreen。窗口视图可调用 `window.Close()`，或随父屏幕一起销毁。

`UIBuilder.ClearStyleCache()` 会销毁库的共享样式，只能在所有使用它们的窗口关闭后调用。多个模组共用本库时，不要在关闭一个演示窗口时清除共享样式。
## 单选与进度条

```csharp
var mode = new UIState<int>(1);       // 默认选中第二项
var stored = new UIState<float>(25f);

ui.Choice("分拣模式", mode, "手动", "自动", "暂停");
ui.Progress("仓库容量", stored, max: 100f);

stored.Value = 75f;                   // 自动显示 75%
```

`Choice` 的索引从 0 开始。点击会写回状态，程序也可以修改状态来切换选项；越界索引表示未选中。`Progress` 会把显示限制在 0–100%，不修改传入的状态。
