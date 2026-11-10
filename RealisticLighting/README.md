# Realistic Lighting（真实光照）

让缺氧的场景回归真实：**未照亮的地方是黑的，只有灯具和阳光照到的地方可见，墙体与山体会遮挡光线。**

## 玩法效果

- 新档初始场景全黑，探索与照明成为真实的生存需求。
- 灯具光照带距离衰减（勒克斯越高越亮），隔墙不透光——游戏自带的光照传播（`DiscreteShadowCaster` 视线遮挡）原样生效。
- 地表默认永远明亮（可配置回真实昼夜）；封闭空间（屋顶下、洞穴深处）没有灯就是黑的。
- 打开任意 overlay（温度、管道、种植等）时画面整体变亮方便操作，关闭后暗度平滑淡回。
- 顶栏新增灯具图标开关（警报按钮旁），绿色为生效；设置持久化保存。

## 光照数据来源（不做自己的光传播计算）

| 数据 | 含义 | 遮挡由谁算好 |
|---|---|---|
| `Grid.LightCount[cell]` | 灯具勒克斯 | `DiscreteShadowCaster` 视线遮挡 |
| `Grid.exposedToSunlight[cell]` | 天空暴露度 0-255 | Sim 阳光投射 |

亮度曲线：`亮度 = min + (1-min) × (1 - exp(-勒克斯 / 全亮勒克斯))^gamma`。

## 渲染原理

游戏渲染链 `baseCamera` 上：`LightBufferCompositor`（合成灯光精灵）→ `CameraRenderTexture`（把场景写入全局纹理 `_LitTex`）→ 本模组的 `DarknessRenderer`（追加在最后）把逐格暗度以预乘 alpha 混合直接画进 `_LitTex`：输出 = 场景 × (1 - 暗度)。UI 与 overlay 相机在 `uiCamera` 阶段才合成，不受暗化影响。

暗化混合复用游戏内置 `Sprites/Default`（`Blend One OneMinusSrcAlpha`），因此**不需要自定义 shader / AssetBundle**。

## 配置项（PlayerPrefs，可用 Mod 配置工具修改）

| 键 | 默认 | 说明 |
|---|---|---|
| `RealisticLighting.Enabled` | 1 | 总开关 |
| `RealisticLighting.MinBrightness` | 0 | 未照亮区域最低可见度（0=纯黑，0.1=隐约可见） |
| `RealisticLighting.FullBrightLux` | 800 | 多少勒克斯算全亮（越小灯光范围越亮） |
| `RealisticLighting.Gamma` | 1 | 亮度曲线 gamma（<1 暗部提亮，>1 更快沉黑） |
| `RealisticLighting.SurfaceAlwaysBright` | 1 | 地表永远明亮；改 0 为真实昼夜（夜晚室外变黑） |
| `RealisticLighting.OverlayFullBright` | 1 | overlay 打开时画面变亮 |
| `RealisticLighting.DarknessColor` | 0.01,0.01,0.025 | 黑暗处颜色（暗蓝黑，纯黑可改 0,0,0） |

## 调参建议

- 觉得太黑看不清基地：`MinBrightness` 0.05～0.1。
- 想要"灯下亮、稍远即暗"：`FullBrightLux` 调大（如 2000）+ `Gamma` 1.2。
- 硬核昼夜：`SurfaceAlwaysBright` 0，夜晚记得给室外留路灯。

## 构建

```powershell
dotnet build RealisticLighting/RealisticLighting.csproj -c Release --nologo
```

Debug 配置直接输出到 `Documents\Klei\OxygenNotIncluded\mods\Dev\RealisticLighting\`，进游戏即生效。

## 后续升级路径

若要彩色环境光、屏幕空间泛光、柔和噪点等效果，可参照 `ONIVisualEnhancer` 的做法：在 `ONIUnity项目` 中编写自定义 shader 并用 BundleBuilder 打包 AssetBundle（`VisualEnhancerShaderLoader` 的加载模式），把本模组的 GL 四边形替换为后处理 blit 即可。
