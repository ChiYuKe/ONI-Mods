# CykModUI 页面框架演示模组

独立的游戏内演示，只引用 `CykModUI`，无需仓储网络。当前版本 0.3.5，演示代码已使用页面框架。

## 安装与打开

```powershell
dotnet build CykModUIDemo/CykModUIDemo.csproj -c Release
```

将 `bin/Release/netstandard2.1` 内的 `CykModUIDemo.dll`、`CykModUI.dll`、`mod.yaml`、`mod_info.yaml` 放到同一模组目录，例如 `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\Local\CykModUIDemo`。随附的 `FRAMEWORK.md`、`API_EXAMPLES.md` 是调用文档，不影响加载。

启用「CykModUI 控件演示」并按游戏提示重启，进入存档后点击顶部「UI 演示」。每个标签页都提供可展开的调用代码；标签内容首次访问才创建。

## 视觉与性能

默认沿用储存网络的浅灰窗口、暖灰卡片、紫红标题栏、深色正文和原版按钮皮肤。普通按钮为蓝色，主要保存操作和启用状态为粉色，代码默认折叠，减少首屏内容和初始创建量。没有加入持续动画或模糊效果。

## 演示内容

| 标签页 | 可操作内容 | 框架能力 |
| --- | --- | --- |
| 框架概览 | 计数、重置、禁用按钮、图标四方向 | UIPage、Section、Row、状态驱动文字 |
| 容器布局 | 基础设置、左右按钮、说明与按钮纵向排列 | Section / Row / Column，与聊天中的结构示意对应 |
| 表单与绑定 | 数字、文本、开关、保存、代码改值 | 双向绑定、启用与可见性绑定 |
| 列表与状态 | 5 / 20 项切换、反转、选择 | 稳定键复用、自动重排、删除清理 |
| 画布与主题 | 平移、缩放、重置、配色 | 画布封装和页面主题继承 |

框架管理 KScreen、窗口、遮罩、Esc、输入路由与订阅释放。页面不自动暂停游戏。演示只改变自身模型，不修改存档或建筑。

演示复用一个页面对象，关闭重开会保留本次游戏运行中的模型和窗口位置；点击「恢复默认」可重置模型。标签页每次打开从首页开始。退出游戏后不保存演示状态。

## 调用与结构

新页面优先阅读 [页面框架调用文档](../CykModUI/FRAMEWORK.md)。特殊控件接入参考 [底层函数](../CykModUI/API_EXAMPLES.md)。

- `ModEntry.cs`：加载输入补丁。
- `ManagementMenuPatch.cs`：添加顶部入口。
- `DemoScreen.cs`：页面定义 `DemoPage`、状态模型 `DemoModel`、布局存储适配。
- `CykModUI/Framework`：框架实现，演示项目不自行实现 KScreen 或逐项操作 Unity 布局。

构建可用 `-p:GameManagedDir=...` 指定游戏程序集位置。默认输出留在仓库内。

## 验证范围

Release 编译通过。状态绑定和生命周期资源管理有独立检查：

```powershell
dotnet run --project CykModUI.Tests -c Release
```

11 项检查通过，覆盖订阅、关闭释放、重入归一化、惰性构建和稳定通知路径分配；.NET 8 下 10,000 次整数通知 / 两个固定订阅者分配为 0 托管字节。游戏内帧耗时尚未测量。游戏程序集版本冲突警告仍存在。尚未在游戏中实测；需要检查中文字体、标签页尺寸、编辑焦点、列表重排、关闭重开和退出存档时的清理。
