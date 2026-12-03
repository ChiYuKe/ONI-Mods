# 项目索引

本仓库共 37 个 C# 项目，全部已加入 `NOIMods.sln`。保留现有源码目录和项目引用，按用途在此索引中分类。`StorageNetwork` 是储存网络的维护目录。

## 项目与构建状态

2026-11-29 使用本机游戏 Managed 程序集、.NET SDK 10.0.101 执行 `dotnet build NOIMods.sln -c Release --nologo -m:1 --no-restore`：37 个项目全部生成产物，0 个错误。为满足 ILRepack 临时文件写入，本次将 `TEMP`/`TMP` 指向仓库内 `.buildtest/ilrepack-temp`。编译成功不代表游戏内行为已验证。以下状态是本次检查快照；本轮未运行测试。

| 项目入口 | 类型 | 目标框架 | Release 构建 |
|---|---|---|---|
| [AutomaticHarvest](./AutomaticHarvest/AutomaticHarvest.csproj) | 模组 | netstandard2.1 | 通过 |
| [CykModUI](./CykModUI/CykModUI.csproj) | UI 库 | netstandard2.1 | 通过 |
| [CykModUI.Tests](./CykModUI.Tests/CykModUI.Tests.csproj) | 框架验证 | net8.0 | 编译通过（本轮未运行测试） |
| [CykModUIDemo](./CykModUIDemo/CykModUIDemo.csproj) | UI 演示模组 | netstandard2.1 | 通过 |
| [CykModUtils](./CykModUtils/CykModUtils.csproj) | 工具 / 示例 | netstandard2.1 | 通过 |
| [DarkMoonGalaxy](./DarkMoonGalaxyTree/DarkMoonGalaxy.csproj) | 模组 | netstandard2.1 | 通过 |
| [DebugUI](./DebugUI/DebugUI.csproj) | 工具 / 示例 | netstandard2.1 | 通过 |
| [DeepSeekDanmaku](./DeepSeekDanmaku/DeepSeekDanmaku.csproj) | 模组 | netstandard2.1 | 通过 |
| [ElementExpansion](./ElementExpansion/ElementExpansion.csproj) | 模组 | netstandard2.1 | 通过 |
| [EternalDecay](./EternalDecay/EternalDecay.csproj) | 模组 | netstandard2.1 | 通过 |
| [FunnyComponents](./FunnyComponents/FunnyComponents.csproj) | 工具 / 示例 | netstandard2.1 | 通过 |
| [LocalCanvas](./LocalCanvas/LocalCanvas.csproj) | 模组 | netstandard2.1 | 通过 |
| [LogicNetwork](./LogicNetwork/LogicNetwork.csproj) | 模组 | netstandard2.1 | 通过 |
| [MadeInAbyss](./MadeInAbyss/MadeInAbyss.csproj) | 模组 | netstandard2.1 | 通过 |
| [MiniBox](./MiniBox/MiniBox.csproj) | 模组 | netstandard2.1 | 通过 |
| [MinionAge](./MinionAge/MinionAge.csproj) | 模组 | netstandard2.1 | 通过 |
| [MinionAge_DLC](./MinionAge_DLC/MinionAge_DLC.csproj) | 模组 | netstandard2.1 | 通过 |
| [MinionAge_MoreFood](./MoreFood/MinionAge_MoreFood.csproj) | 模组 | netstandard2.1 | 通过 |
| [MusicBox](./MusicBox/MusicBox.csproj) | 模组 | netstandard2.1 | 通过 |
| [NewElementRegistration](./NewElementRegistration/NewElementRegistration.csproj) | 工具 / 示例 | netstandard2.1 | 通过 |
| [NewMap](./NewMap/NewMap.csproj) | 模组 | netstandard2.1 | 通过 |
| [ONIResourceBridge](./ONIResourceBridge/ONIResourceBridge.csproj) | 工具 / 示例 | netstandard2.1 | 通过 |
| [ONIVisualEnhancer](./ONIVisualEnhancer/ONIVisualEnhancer.csproj) | 模组 | netstandard2.1 | 通过 |
| [OxygenConsumingPlant](./OxygenConsumingPlant/OxygenConsumingPlant.csproj) | 模组 | netstandard2.1 | 通过 |
| [RealisticLighting](./RealisticLighting/RealisticLighting.csproj) | 模组 | netstandard2.1 | 通过 |
| [RunningOutOfTime](./RunningOutOfTime/RunningOutOfTime.csproj) | 模组 | netstandard2.1 | 通过 |
| [SN_DuplicantGenetics](./SN_DuplicantGenetics/SN_DuplicantGenetics.csproj) | 工具 / 示例 | netstandard2.1 | 通过 |
| [StorageNetwork.Tests](./StorageNetwork.Tests/StorageNetwork.Tests.csproj) | 验证 | net8.0 | 编译通过（本轮未运行测试） |
| [StorageNetwork](./StorageNetwork/StorageNetwork.csproj) | 模组 | netstandard2.1 | 通过 |
| [StorageNetworkTrading](./StorageNetworkTrading/StorageNetworkTrading.csproj) | 模组 | netstandard2.1 | 通过 |
| [TAccessories](./TAccessories/TAccessories.csproj) | 模组 | netstandard2.1 | 通过 |
| [TestMod](./TestMod/TestMod.csproj) | 工具 / 示例 | netstandard2.1 | 通过 |
| [TestPlanter](./TestPlanter/TestPlanter.csproj) | 工具 / 示例 | netstandard2.1 | 通过 |
| [FoodandFoodBuffTutorialCase](./TutorialCase/FoodandFoodBuffTutorialCase/FoodandFoodBuffTutorialCase.csproj) | 工具 / 示例 | netstandard2.1 | 通过 |
| [VignetteBegone](./VignetteBegone/VignetteBegone.csproj) | 模组 | netstandard2.1 | 通过 |
| [WASDMinionControl](./WASDMinionControl/WASDMinionControl.csproj) | 模组 | netstandard2.1 | 通过 |
| [WireAnywhere](./WireAnywhere/WireAnywhere.csproj) | 模组 | netstandard2.1 | 通过 |

## 本轮修复与剩余事项

本轮修复了此前失败的七个项目：更新过期游戏 API 调用、修正命名空间与类型引用、补上局部网格搜索实现，并为 NewMap 和 MinionAge_DLC 配置正确的项目引用。`ElementExpansion` 原先错误引用了 `OxygenConsumingPlant/bin/Debug/Assembly-CSharp.dll`，已改为本机游戏 Managed 程序集。

| 项目 | 修复或备注 |
|---|---|
| MinionAge / MinionAge_DLC | 现已通过 Release 编译；DLC 项目通过别名引用基础模组 API，避免重复类型冲突。 |
| EternalDecay | 现已通过 Release 编译；以模组内网格搜索替代当前游戏 API 已移除的方法。 |
| OxygenConsumingPlant / TAccessories | 现已通过 Release 编译并使用当前 `Navigator`/`Health` API。睡眠监视器已从当前游戏 API 移除，OxygenConsumingPlant 暂以“不睡眠”回退，植物睡眠行为尚未恢复。 |
| RunningOutOfTime | 现已通过 Release 编译；修正游戏全局 `STRINGS` 的限定。 |
| NewMap | 现已通过 Release 编译；配置 API 来自 StorageNetwork 程序集，使用该模组时需同时启用 StorageNetwork。 |
| 全仓构建警告 | `ElementExpansion` 的旧游戏程序集引用已修正。构建仍有两个 `NU1900` 警告：NuGet 漏洞数据服务不可达；不影响本次编译产物。 |

## 构建与验证

```powershell
dotnet build NOIMods.sln -c Release --nologo -m:1
dotnet build StorageNetwork/StorageNetwork.csproj -c Release --nologo
pwsh -NoProfile -File StorageNetwork.Tests/Verify.ps1
```

Release 产物统一留在各项目 `bin/Release`；`StorageNetwork.Tests` 为 `bin/Release/net8.0`。本轮统一了 MadeInAbyss、MiniBox、MinionAge、MinionAge_DLC、MoreFood、MusicBox、ONIResourceBridge 的 Release 输出。Debug 部署配置保持原有设置。游戏路径可通过项目支持的 `GameManagedDir` 或 `ONIManagedPath` 属性覆盖；旧项目仍有硬编码引用，迁移机器时需逐项确认。

此前的储存网络验证记录（非本轮执行）：4,637 项断言通过，性能日志解析、逻辑材料与交易序列化通过，279 条公共接口签名匹配，76 个 Harmony 目标及 81 个补丁签名通过。完整门禁曾被 `StorageNetwork/UI/Panel/StorageNetworkPanel.Style.cs` 的全局 Sprite 扫描拦截，共两条静态规则失败；游戏内性能基准尚未验收。详见 [验证说明](./StorageNetwork.Tests/README.md) 与 [优化记录](./StorageNetwork.Tests/ALGORITHM_OPTIMIZATION.md)。

## 源码、资源与本地文件

- 模组源码、翻译、项目文件及工具脚本按现有目录维护。
- `ONI源码`、`ONIUnity项目`、`packages`、`.tools` 和 `.buildtest` 为本地参考、资源工程、依赖或验证产物，受忽略规则管理。
- `bin`、`obj`、`.vs` 为生成内容；提交源码时不包含这些目录。
- 多数 `anim` 资源目录被忽略，发布模组时应检查游戏资源是否齐全。

## 本轮提交阶段

1. 储存网络搬运范围、事务内来源查询与性能计数。
2. 对应运行时验证、日志检查、静态检查及优化说明。
3. 全仓 Release 输出整理、完整项目索引与 README 导航。
