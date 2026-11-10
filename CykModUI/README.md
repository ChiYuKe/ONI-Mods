# CykModUI

从仓储网络 UI 独立复制、去除业务依赖的 ONI 界面库。目标框架 `netstandard2.1`，命名空间 `CykModUI`，产物 `CykModUI.dll`。

新页面推荐使用 [页面框架](FRAMEWORK.md)：继承 `UIPage`，在 `Build(UIContainer ui)` 中组合分区、行、标签页和控件，使用 `UIState<T>` 驱动界面，再通过 `UI.Open(page)` 打开。框架统一处理 KScreen、默认布局、主题、双向表单、按键和关闭清理。默认沿用储存网络的浅灰窗口、暖灰卡片、紫红标题栏和蓝 / 粉按钮风格；标签页和代码示例按需创建，状态通知和列表刷新复用缓存。

需要直接在游戏中查看控件时，构建相邻的 [CykModUIDemo 演示模组](../CykModUIDemo/README.md)，进入存档后从顶部「UI 演示」打开。

需要在 Unity 中直接写界面、不启动游戏时，使用 [Unity 编辑器预览](../CykModUI.UnityPreview/README.md)。已安装到 `E:\Unity\NOI1018\ExportedProject\Assets\CykModUI`，入口为 `Tools → CykModUI`。

框架调用见 [页面框架](FRAMEWORK.md)。已有 UI 接入及底层控件参数见 [底层函数调用示例](API_EXAMPLES.md)。演示界面展示框架写法。

库依赖游戏自带的 Unity、TextMeshPro、Klei UI 和 Harmony，不引用 `StorageNetwork.dll`，也不读取仓储网络的配置、翻译、库存或订单数据。原模组继续使用原有 UI；本次没有将其切换到新库。

## 包含内容

| 入口 | 用途 |
| --- | --- |
| `UI.Open` / `UIPage` / `UIHandle` | 页面声明、唯一实例、打开关闭、屏幕与订阅生命周期 |
| `UIContainer` | Section / Row / Column / Tabs / Code / List / Canvas 组合布局 |
| `UIState<T>` / `UITheme` | 状态绑定、表单双向同步、统一视觉参数 |
| `UIBuilder.CreateWindow` / `UIWindow` | 标题栏、关闭按钮、窗口拖动、可滚动内容区 |
| `UIBuilder` | 文本、背景、布局、普通按钮、图标按钮、关闭按钮、原版输入框及滑块皮肤 |
| `Palette` | 仓储网络的窗口、正文、状态、蓝色和粉色按钮配色 |
| `InputBuilder` | TMP / Klei 数字输入框的底层构建 |
| `NumberInputField` | 数字解析、范围限制、整数模式、编辑事件 |
| `TextInputGuard` | Klei 输入框焦点、全选、高亮和键盘事件处理 |
| `InputIntegration` | 输入光标和遮罩修复，编辑时拦截游戏快捷键 |
| `WindowDrag` / `IWindowLayoutStore` | 拖动、可见范围限制、接入宿主的窗口布局存储 |
| `PanZoom` | 拖动画布和鼠标位置缩放 |
| `ScrollWheelBlocker` | 与输入补丁配合，阻止 UI 滚动触发游戏镜头缩放 |
| `KeyedRowCache` / `VirtualizedRange` | 行对象复用、虚拟列表可见区计算 |
| `DebounceGate` / `FrameWorkQueue` / `FixedRingBuffer<T>` | 刷新防抖、分帧任务、有限历史记录 |
| `Examples.ExamplePanel.Create` | 可直接在游戏 UI 中调用的示例窗口 |

没有复制仓储网络库存行、订单、生产设置、世界筛选和扩展注册表，也没有注册仓储网络快捷键。窗口是宿主屏幕下的视图；屏幕注册、暂停、弹窗遮罩、Esc 和右键关闭策略由宿主负责。

## 构建

```powershell
dotnet build CykModUI/CykModUI.csproj -c Release
```

自动查找项目中约定的 C / D 盘游戏路径；其他位置通过构建参数指定：

```powershell
dotnet build CykModUI/CykModUI.csproj -c Release '-p:GameManagedDir=E:\SteamLibrary\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed'
```

输出位于 `bin/Release/netstandard2.1/CykModUI.dll`，不会自动部署到游戏目录。

## 接入模组

在宿主项目中加入引用：

```xml
<ItemGroup>
  <ProjectReference Include="..\CykModUI\CykModUI.csproj" />
</ItemGroup>
```

发布时将 `CykModUI.dll` 随宿主模组一起提供。游戏自身的 DLL 不需要复制。多个模组使用本库时保持相同版本，避免加载同名不同版本程序集。

需要输入框或滚动区域时，在宿主 `UserMod2.OnLoad` 内调用一次：

```csharp
CykModUI.InputIntegration.Install();
```

调用有重复保护，只安装本库的输入补丁。宿主的 `PatchAll()` 不会自动扫描本库程序集。界面控件需在游戏 UI 初始化完成后创建，父节点应位于有效 Canvas / KScreen 下。

```csharp
using CykModUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// parent 是宿主已有屏幕中的 UI 节点。
var window = UIBuilder.CreateWindow(parent, "MyMod.Settings", "设置", new Vector2(520f, 360f));
var label = UIBuilder.CreateText("Description", window.Content, "自定义内容", 14,
    TextAlignmentOptions.MidlineLeft);
label.color = Palette.BodyText;
label.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
var button = UIBuilder.CreateGameButton("Apply", window.Content, "应用", () => Debug.Log("Applied"));
button.AddComponent<LayoutElement>().preferredHeight = 32f;

// 或直接打开包含数字输入和按钮的示例。
// var window = CykModUI.Examples.ExamplePanel.Create(parent);
```

`InputBuilder.CreateKNumberInput` 负责外观和底层输入框；需要数值规范化时，在同一对象添加 `NumberInputField` 并调用 `Configure` 和 `SetAmount`，详见 `Examples/ExamplePanel.cs`。读取规范化结果可订阅 `number.onEndEdit` 并读取 `number.currentValue`。

文本输入可复用 Klei 输入框工厂，然后设置 `contentType = TMP_InputField.ContentType.Standard`、合适的 `characterLimit`，再添加并配置 `TextInputGuard`。同一输入框选择一种编辑控制组件，避免重复处理焦点。

## 窗口存储和生命周期

宿主实现 `IWindowLayoutStore.TryLoad/Save`，把 `WindowLayout` 保存进自己的配置。在 `CreateWindow` 中传入稳定、带模组前缀的 `layoutKey` 和 `layoutStore` 即可恢复位置、大小，并在拖动结束后保存。不传存储接口时不持久化。宿主主动改变窗口大小后可调用 `WindowDrag.SaveLayout`。

宿主关闭时调用 `window.Close()`，或直接销毁父屏幕。若缓存了 `KeyedRowCache`，随所属界面一起清理。`UIBuilder.ClearStyleCache()` 只能在所有使用共享样式的窗口销毁之后调用；多个模组共用库时，不要在关闭某个窗口时清除全局样式。

## 验证范围

本机游戏程序集下 Release 编译通过。游戏程序集引入了两项系统程序集版本冲突警告（`System.IO.Compression`、`System.Net.Http`）。尚未进行游戏内验证。

接入后检查：窗口打开/关闭、缩放界面后的拖动、滚动内容时游戏镜头不缩放、数字输入失焦提交、输入时游戏快捷键拦截、关闭编辑中的窗口后快捷键恢复，以及保存并重新打开后的布局恢复。
