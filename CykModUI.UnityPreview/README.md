# Unity 编辑器预览

目标工程：`E:\Unity\NOI1018\ExportedProject`（Unity 6000.3.5f2）。

安装位置：`Assets/CykModUI`。

## 打开

用 Unity 打开 `ExportedProject`，等待编译，然后选择：

- **Tools → CykModUI → 打开控件预览**：容器、按钮四方向、表单双向绑定。
- **Tools → CykModUI → 打开空面板**：只保留窗口和标题。

不需要启动游戏、不需要进入存档，也不用点击 Play。窗口支持停靠、滚动、交互和重新构建。修改 `Editor/EmptyPanelPage.cs` 即可开始写自己的面板，编译完成后重新打开空面板。

```csharp
using CykModUI.UnityPreview;

public sealed class MyPanel : UIPage
{
    public override string Id => "MyMod.Panel";
    public override string Title => "我的面板";
    public override void Build(UIContainer ui)
    {
        ui.Section("基础设置", panel =>
        {
            panel.Button("按钮", () => UnityEngine.Debug.Log("点击了"));
            panel.Button("上图标下文字", () => {}).Icon("cancel", CykModUI.UIIconPosition.Top);
        });
    }
}
// 在自己的 Unity 编辑器菜单回调中：UI.Open(new MyPanel());
```

## 与游戏版的关系

这是 **Unity 编辑器预览适配层**：共享游戏版的 Palette、UITheme 参数、UIState、图标方向和清理逻辑，布局使用一致的调用写法；图标及按钮皮肤直接读取此源码工程的 `Assets/Sprite`。

编辑器使用 UI Toolkit，游戏模组使用 UGUI / Klei UI，渲染后端不同，因此预览用于布局、风格、数据绑定和交互检查，不是游戏运行时的逐像素截图。这里不加载游戏 DLL、Harmony 或游戏单例，不改现有游戏源码及场景。

此适配层目前覆盖页面、文本、按钮、图标、Row / Column / Section、Tabs、Code、输入与状态绑定；游戏版 List / Canvas 不在本次编辑器适配范围内。新页面使用 `CykModUI.UnityPreview` 命名空间；移到模组时改用游戏版 `CykModUI`，并检查所用 API。

## 文件

- `Editor/PreviewFramework.cs`：EditorWindow 与布局/控件适配。
- `Editor/GalleryPage.cs`：可运行的容器、按钮和表单示例。
- `Editor/EmptyPanelPage.cs`：可直接修改的空面板。
- `Editor/Shared`：从游戏版同步的状态、主题、配色等共用代码。
- `Editor/PreviewValidation.cs`：Unity 编辑器批量验证入口。

重新安装 / 同步共享代码：在 NOIMods 仓库中执行 `CykModUI.UnityPreview/Install-UnityPreview.ps1`。安装器只复制这个独立文件夹，不清空目标目录，不覆盖已有 `.meta`。

## 当前验证情况

已使用该工程现有的 Unity 6000.3.5f2 编译参数和本机 Unity 编译器，独立编译此编辑器模块，通过。主工程原有源码和场景没有修改。

工程已经在 Unity 中打开，独立批处理实例未能进入验证；尚未执行 `PreviewValidation.Run` 的编辑器交互检查。该检查入口保留供后续运行，不将它作为已通过的结果。
