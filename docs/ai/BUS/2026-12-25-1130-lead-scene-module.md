---
from: lead
type: contract
affects: Assets/Scripts/Modules/Scene/*, Assets/Scripts/Core/GameBootstrap.cs, Tuning/scene_design.json, docs/ai/INDEX.md, docs/ai/MODULE_PLAN.md
verify: BuildAndRun.ps1 -NoRun -> EMBERLINE_BUILD_OK; -dev scene -scene-selftest -> fogStart=27 fogEnd=76 moon=1.15
---

## Summary

- 场景源码已从共享区搬到 `Assets/Scripts/Modules/Scene/`：`WorldBuilder.cs`、`EnvironmentCombiner.cs`（连同 .meta）。
- 新命名空间是 **`Emberline.SceneModule`**；`Core/GameBootstrap.cs` 加了 `using Emberline.SceneModule;`。
- 新增 `SceneDesignTuning.cs`、`SceneDesignMode.cs`、`Tuning/scene_design.json`、根 `场景设计平台.bat`、`tools/dev-scene.bat`。
- `GameBootstrap` 的 `-dev` 新增 `scene` → `SceneDesignMode.Open(gm, hud, args)`。
- `WorldBuilder.SetupAtmosphere` 现在只创建 `Moonlight` 并设 shadow bias，然后 `SceneDesignTuning.ApplySettings(SceneDesignTuning.Current, light)`；默认值与原 hardcode 相同。
- `-dev scene` 的界面调 fogColor/fogStart/fogEnd、ambientLight/reflectionIntensity、moonColor/moonIntensity/moonShadowStrength/moonPitch/moonYaw；实时改 `RenderSettings` + `RenderSettings.sun`，不重建地图、不改布局/碰撞/刷怪。保存双写 `Build/Windows/Tuning/scene_design.json` 与根 `Tuning/scene_design.json`。
- 当前只外置氛围/主光；其余布局/楼群/路灯/贴花仍在 WorldBuilder。

## Pitfalls

- **不要**把这组文件的 namespace 改成 `Emberline.Scene`：会和 `UnityEngine.SceneManagement.Scene` 类型名冲突（`GameBootstrap.cs` 里 `Scene=...` 编译 `CS0118`）。用 `Emberline.SceneModule`。
- `SceneDesignMode` 借用主相机做全景预览，会临时禁用 `CameraController` 和 `GameHud`；“返回/OnDestroy”会恢复相机 transform/FOV、重开 CameraController `SetMenuMode` 和 HUD。别在模式下删 HUD/相机。
- Color 写回时经过 hex 8-bit 量化（`NormalizeHexColors`），别把初次读取的微小色差当成“用户修改了”；已避免首次打开误标状态。
- `EnvironmentCombiner.Combine(envRoot)` 仍返回 merged（当前 933），别在移动文件后忘了 GameBootstrap 的引用/命名空间。
- 下个窗口改 Scene 前先看 `Modules/Scene/README.md`；继续外置布局参数时先变更 `Tuning/scene_design.json` schema + Scene README + 本 BUS。
