---
from: scene
type: contract
affects: Assets/Scripts/Modules/Scene/*, Assets/Scripts/Core/GameBootstrap.cs, Assets/Scripts/UI/GameHud.cs, Assets/Scripts/Gameplay/FlowField.cs, Tuning/scene_design*.json, Tuning/README.md, docs/scene/*
verify: pending -> BuildAndRun.ps1 -NoRun; -dev scene -scene-selftest; -autopilot -showcase -autoquit 30 (default + hospital + store); -map hospital/store launch
---
## Summary

- 新增 Scene 地图目录：`street`（现有街道，默认/布局与视觉不动）、`hospital`（医院急诊病区）、`store`（便利店）。`WorldBuilder.Build(envRoot, flow, map)` 在地图专属 `MapRoot` 下生成；`SpawnPoints`、`DynamicRoot`、`FireBarrelPosition` 合同保留，新图每张都登记自己的 collider / FlowField obstacles / spawn points。
- 启动参数 `-map street|hospital|store` 在 `GameBootstrap` 首次建图前选择；无参数仍 `street`。主菜单新增地图选择按钮；`SceneMapSwitcher.Switch(gm,map)` 只在 Menu/dev 预览状态工作：清瞬时 Fx/敌人/掉落，销毁旧 MapRoot，`FlowField.ClearObstacles()` 后重建新图、重绑 WaveDirector 刷怪点、重建合批与 SceneLightingPalette，不切场景、不重建 GameManager/Player/Weapon/Gunsmith。
- 为隔离三张图的微调，保留 `Tuning/scene_design.json` = 街道（不改用户当前值）；新增 `Tuning/scene_design_hospital.json`、`Tuning/scene_design_store.json`，schema 与原文件完全一致。`SceneDesignTuning` 按当前地图读写对应文件；`Save()` 只写当前地图的工程根 + Build 副本。场景设计台保存/重新载入/重置只作用于当前地图；切换地图时若当前有未保存修改，平台提供「保存并切换 / 放弃并切换 / 取消」。
- `-dev scene` 页签行增加 街道 / 医院 / 便利店 切换；切换后载入该图 tuning 并实时重绘同一预览相机，不退出平台。原氛围/灯光控件继续可用。
- 共享文件仅：`Core/GameBootstrap.cs`（map 参数/初始建图入口/初始化切换器）、`UI/GameHud.cs`（主菜单地图按钮）、`Gameplay/FlowField.cs`（仅新增清空障碍方法，寻路算法/网格常量/敌人行为不变）。不动武器、Gunsmith、`combat.json`、`gunsmith_model_tuning.json`。

## Pitfalls

- 街道布局、碰撞、RNG 顺序、外圈刷怪点与默认调参必须保持；新增内容仅进入 hospital/store 分支和新的 `MapRoot` 包装层。
- 地图切换只允许主菜单或 `-dev scene`（GameState.Menu）；任务进行中禁止切换，避免玩家/波次/掉落状态错位。切换须保留 `Environment/FxRoot` 与 `Pickups` 根（FxManager 与 GameManager 持有引用），只替换 `MapRoot`。
- 新地图灯光材质如要受平台控件实时驱动，必须走 `SceneLightingPalette.Lit/Unlit/PointLight`；`BeginBuild` 每次重建清旧绑定。默认街道 `bindings=9/2/10` 不变。
- 医院/便利店的三张 JSON 各自独立；不要把新默认值写回街道文件，不要覆盖用户已有 `scene_design.json`。

## Next / needs

- 实现后按地图跑 Scene 自测、三图 Showcase、主菜单/设计台切换，并降级记 handoff；Scene README、Tuning README、主菜单/新地图预览图一并更新。
