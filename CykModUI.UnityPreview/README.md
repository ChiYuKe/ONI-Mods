# Unity 编辑器预览

目标工程：`E:\Unity\NOI1018\ExportedProject`（Unity 6000.3.5f2）。

安装位置：`Assets/CykModUI`。

## 打开

用 Unity 打开 `ExportedProject`，等待编译，然后选择：

- **Tools → CykModUI → 打开控件预览**：与游戏演示 Mod 共用页面。五个标签依次是框架概览、容器布局、表单与绑定、列表与状态、画布与主题。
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

游戏演示 Mod 编译时直接引用 `Editor/GalleryPage.cs`，两个入口使用同一份标签、控件、默认值和交互代码。修改演示内容时编辑这一个文件，再重新编译 Mod 并同步预览。图标、窗口和按钮皮肤取自源码工程的 `Assets/Sprite`，配色和布局参数使用同一套主题。

编辑器使用 UI Toolkit，游戏使用 UGUI 和 Klei UI。字体渲染、输入框细节和窗口外壳可能有差别。预览支持列表增删和排序，以及画布拖动、滚轮缩放和重置。新页面使用 `CykModUI.UnityPreview` 命名空间，移到模组时改用 `CykModUI`。

## 文件

- `Editor/PreviewFramework.cs`：EditorWindow 与布局/控件适配。
- `Editor/GalleryPage.cs`：游戏与编辑器共用的完整演示页面。
- `Editor/PreviewDataViews.cs`：列表和画布的编辑器适配。
- `Editor/EmptyPanelPage.cs`：可直接修改的空面板。
- `Editor/Shared`：从游戏版同步的状态、主题、配色等共用代码。
- `Editor/PreviewValidation.cs`：Unity 编辑器批量验证入口。

重新安装 / 同步共享代码：在 NOIMods 仓库中执行 `CykModUI.UnityPreview/Install-UnityPreview.ps1`。安装器只复制这个独立文件夹，不清空目标目录，不覆盖已有 `.meta`。

## 当前验证情况

已使用该工程现有的 Unity 6000.3.5f2 编译参数和本机 Unity 编译器，独立编译此编辑器模块，通过。主工程原有源码和场景没有修改。

工程已经在 Unity 中打开，独立批处理实例未能进入验证；尚未执行 `PreviewValidation.Run` 的编辑器交互检查。该检查入口保留供后续运行，不将它作为已通过的结果。
