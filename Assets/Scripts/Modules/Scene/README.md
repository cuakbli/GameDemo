# Scene 模块（0.0.5 · AI 合同）

状态：**可用 / 进行中**。12-25 从共享 Art/Core 中抽出场景生成文件并加入第一个可调表面（氛围与主光）。人类表面：`场景设计平台.bat` / `tools/dev-scene.bat` / `-dev scene`。

## 入口

- `Emberline.exe -dev scene`（或 `场景设计平台.bat`）：主相机切到固定俯视街区视角，左侧叠加设计台。
- 自测：`-dev scene -scene-selftest -shotDir Build\SceneDesignSelfTest -logFile ...`；约 0.5s 后截图 `scene_design_01.png`，日志 `[SceneDesignSelftest] ...`，自动退出。

## 平台表面（用户会用）

- 标题「场景设计台」；左侧实时调、右侧实时街区预览；全景来自已生成的同一个 `Environment` 根，不另建副本。
- 可调：
  - 浓雾颜色（hex）、雾起始距离、雾结束距离；
  - 环境光颜色（hex）、反射强度；
  - 月光颜色（hex）、月光强度、阴影强度、月光俯角、月光偏航。
- 滑块右侧数字框可直接输入（`DrawNumberField`：回车/失焦/点别处提交）；hex 合法即实时生效。
- 按钮：`保存并应用` → `SceneDesignTuning.Save()`；`重新载入`（丢弃未保存）；`重置默认`；`ESC` 返回主菜单并恢复相机/HUD。
- 修改只调用 `SceneDesignTuning.ApplyLive()`（改 `RenderSettings` + `RenderSettings.sun` 月光灯），**不重建地图、不改碰撞/刷怪/布局**。保存后写 `Build/Windows/Tuning/scene_design.json` 与工程根 `Tuning/scene_design.json`；重启或重新构建后保留。

## 文件与边界

- `WorldBuilder.cs`（从 `Assets/Scripts/Art/` 移来，原 .meta 保留）：生成地面/街道/围栏/掩体/废车/集装箱/路灯/远景楼群/飘灰/出生点，登记 `FlowField`，暴露 `SpawnPoints`、`FireBarrelPosition`、`DynamicRoot`。当前 `SetupAtmosphere` 已改读 `SceneDesignTuning`，其余布局/颜色仍是代码常量。
- `EnvironmentCombiner.cs`（同移来）：静态几何按材质合批，`GameBootstrap` 调 `EnvironmentCombiner.Combine(envRoot)`，返回合并数量（当前 933）。
- `SceneDesignTuning.cs`：`SceneDesign` 数据（fogColor/fogStart/fogEnd/ambientLight/reflectionIntensity/moonColor/moonIntensity/moonShadowStrength/moonPitch/moonYaw），`Current` 懒加载、`KnownPaths` 双路径、`Reload/Save/ResetDefaults`、`ApplySettings(SceneDesign,Light)` / `ApplyLive()`；范围夹紧（fogStart 2..160，fogEnd ≥ fogStart+2，reflection/moonShadow 0..1，moonIntensity 0..4，moonPitch -90..90，moonYaw -180..180）。
- `SceneDesignMode.cs`：`Open(gm,hud,args)`；保存/恢复主相机 transform 与 FOV、禁用/恢复 `CameraController`、禁用/恢复 `GameHud`；`OnGUI` 画设计台；`SelfTestRoutine`。
- 命名空间：**`Emberline.SceneModule`**（不是 `Emberline.Scene`：会和 `UnityEngine.SceneManagement.Scene` 类型名冲突，已踩过坑）。`Core/GameBootstrap.cs` 有 `using Emberline.SceneModule;`；`GameBootstrap` 中 `WorldBuilder`、`EnvironmentCombiner` 原引用无需改类名。`PostFx` 仍留 `Core/`，暂属共享后处理。

## 接入

`Core/GameBootstrap.cs` 启动时仍是 `WorldBuilder.Build(envRoot,flow)` → `EnvironmentCombiner.Combine(envRoot)` → `FxManager.Init(envRoot)`；`-dev scene` 分支在 boot 尾部 `SceneDesignMode.Open(gm,hud,args)`。场景氛围默认值现在来自 `Tuning/scene_design.json`（默认与旧 `SetupAtmosphere` 的数值一致：雾色 #090F13、27→76、环境光 #2B3645、反射 .35、月光 #8CA8F2、1.15、阴影 .86、俯角52、偏航-34）。`WorldBuilder.SetupAtmosphere` 只创建 `Moonlight` 并设 shadow bias，然后 `SceneDesignTuning.ApplySettings`。`GameBootstrap` 的 boot 日志会带 `merged=...`，别拿掉。

## 当前范围 / 待继续

- 仅外置**氛围与主光**。布局（掩体/楼群坐标）、路灯色温/闪烁、地面/涂装/窗灯/霓虹配色、PostFx 参数、敌人/波次出生布局都仍在代码或别模块；要继续外置时先在 `Tuning/README.md` + 本卡登记 schema，并给平台加控件。
- 没有独立场景模块自测对照图；`docs/scene/scene_design_preview.png` 是当前设计台实机截图。
- 无碰撞/寻路改动：`EnvironmentCombiner` 只合批视觉 MeshRenderer，collider 独立物体不动（参照 `EnvironmentCombiner.cs`）。

## 验证（当前）

- `BuildAndRun.ps1 -NoRun` → `EMBERLINE_BUILD_OK`。
- `-dev scene -scene-selftest` → 日志 `[SceneDesign] opened. tuning=...Build\Windows\Tuning\scene_design.json`、`[SceneDesignSelftest] dir=... fogStart=27 fogEnd=76 moon=1.15 loaded=...`，截图 `scene_design_01.png`。
- 正常 `-autopilot -showcase -autoquit 30` → `DONE passed=True errors=0`（场景/玩法没有回归；当前三枪仍走 Gunsmith 01 款）。

## 文件

- `WorldBuilder.cs`、`EnvironmentCombiner.cs`、`SceneDesignTuning.cs`、`SceneDesignMode.cs`、`README.md`
