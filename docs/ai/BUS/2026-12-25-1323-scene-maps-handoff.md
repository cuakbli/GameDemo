---
from: scene
type: handoff
affects: Assets/Scripts/Modules/Scene/*, Assets/Scripts/Core/GameBootstrap.cs, Assets/Scripts/UI/GameHud.cs, Assets/Scripts/Gameplay/FlowField.cs, Tuning/scene_design*.json, Tuning/README.md, README.md, docs/ai/ART_STYLE.md, docs/scene/*
verify: BuildAndRun.ps1 -NoRun -> EMBERLINE_BUILD_OK; -dev scene -scene-selftest -> maps hospital=True store=True restored=True original=street; -map street/hospital/store -autopilot -showcase -autoquit 30 -> 三图均 passed=True finished=True errorCount=0 shots=11
---
## Summary

- 三张 Scene 地图：**street 街道**（默认，原布局/碰撞/街道默认 JSON 保留）、**hospital 医院急诊病区**（346 renderers→27 组、16 刷怪点：病床/隔帘/输液架/中央四张转运床、护士站监护仪、药柜、冷光吊灯、地面带白边急诊十字与 H、正面发光十字招牌）、**store 便利店 24H 卖场**（776→36 组、16 刷怪点：8 排双面货架 + 彩色商品、收银台/屏幕、两侧冷柜、24H 七段霓虹招牌 + 条纹雨棚、货盘堆头、冷/暖顶灯）。新图内容在 `WorldBuilderMaps.cs`（`WorldBuilder` 改 partial），街道分支代码和 RNG 顺序未改。
- `WorldBuilder.Build(envRoot, flow, map)` 建 `Environment/MapRoot`；`-map street|hospital|store` 可选（`convenience/mart` 作 store 别名；无参 street）。`SceneMapSwitcher.Switch(gm,map)` 仅 Menu/dev 可用：保留 `FxRoot`/`Pickups`，清 Waves/Fx/Pickups、停用销毁旧 MapRoot、`Flow.ClearObstacles()`、`SceneDesignTuning.Reload(map)`、重建地图+合批、`Waves.Setup` 重绑刷怪点/DynamicRoot、`Player.OnRunStarted()`、`ApplyLive()`；任务中拒绝切换。
- 主菜单右侧新增「行动地点」三按钮（选中态高亮，延迟到下一次 Update 调 Switch）；`-dev scene` 页签行新增「地图」三按钮，同一帧切图并刷新当前图调参控件。平台 / 主菜单都有未保存保护：设计台有未保存修改时点另一图弹「保存并切换 / 放弃并切换 / 取消」；主菜单无需保存。
- 每图独立 tuning（同一 21 字段 schema）：街道 `Tuning/scene_design.json` **未改**（diff 为空），新增 `scene_design_hospital.json`、`scene_design_store.json`（初值同默认）。`SceneDesignTuning.ActiveMap/KnownPaths(map)/Reload(map)` 按图读写；`Save()` 只写当前图 Build+根双路径，重载/重置也仅当前图。医院冷光吊灯/十字招牌/监护仪/药柜玻璃用 LampCool；便利店冷顶灯/冷柜/收银屏用 LampCool、收银暖光用 LampWarm、24H 招牌与霓虹边用 Neon 三色；均纳入实时预览。
- 新文件名/新增：`SceneMapCatalog.cs`、`SceneMapSwitcher.cs`、`WorldBuilderMaps.cs`（及 Unity 自动 .meta）、两份新 tuning。共享改动仅 `GameBootstrap.cs`（早期 `-map` + Reload、mapId 建图、Combine MapRoot、Initialize switcher、boot 日志 map）、`GameHud.cs`（主菜单地点按钮 + 延迟 Update 切换）、`FlowField.cs`（仅 `ClearObstacles`）。Gunsmith、武器、敌人、`combat.json`、`gunsmith_model_tuning.json` 未改。
- 文档 / 图：更新 Scene README、Tuning README、根 README、ART_STYLE；`docs/scene/` 新增/更新 `scene_design_hospital.png`、`scene_design_store.png`、`map_select_mainmenu.png` 并刷新街道默认/实时改灯预览。BUS 另有 1313 maps contract、1322 docs contract。

## Pitfalls

- `WorldBuilder.Build` 现在开头的 `envRoot` 是新的 `MapRoot`（供 builder 内部用）；外层 `Environment` 仍由 GameBootstrap/GameManager/FxManager 持有。切图只替换 MapRoot：不要把 FxRoot、Pickups 或任何跨图管理器挂到 MapRoot 下。
- 新图内容必须通过 `ObstacleRoot` 登记 collider + FlowField obstacle；naked `Art.Prim` 仅用装饰/接地面。改布局后看日志 `spawnPoints=16` 且 selftest/Showcase 不报；`FlowField.ClearObstacles` 只清障碍并标脏，网格 60×60、边界与 UpdateField 算法没动。
- `Waves.Setup` 持有旧刷怪点和旧 DynamicRoot；切图后必须重调它（已做）。`FxManager.worldRoot = Environment/FxRoot`、`GameManager.PickupRoot = Environment/Pickups` 是 MapRoot 的兄弟，别销毁。切图只能 Menu/dev，任务中不重建。
- 新图灯具/招牌若要被设计台实时控制，必须用 `SceneLightingPalette.Lit/Unlit/PointLight`；新地图目前医院 bindings=4/0/6，便利店=7/0/7，街道仍9/2/10。`BeginBuild` 每次构建清旧绑定；重绑发生在切图构建，`ApplyLive` 再更新当前表。
- `SceneDesignTuning.Save()` 写的是 `ActiveMap` 对应文件；不要在别处直接调用 `Reload()` 而不先切 ActiveMap（`Switch`/`GameBootstrap` 用 `Reload(map)`）。街道 `scene_design.json` 这轮逐项未改，别用新图初值覆盖用户已经调好的任何一份。
- 自测默认 street 后会依次切 hospital、store 再恢复启动图，只在内存改灯、不写 JSON；新增图后保持此流程可同时验收切图绑定与刷新。医院/便利店截图如觉得过亮/偏色，优先在各自 JSON `lampBrightness`、`fogColor`、`ambientLight` 调，不动街道。

## Next / needs

- **规划窗口请同步** `AGENTS.md` §5、`docs/ai/INDEX.md`、`docs/ai/ROADMAP.md` 的 Scene 状态（目前仍写“只外置氛围/主光、下一步路灯…”；实际已三图 + 三份独立 tuning + 地图切换）。本窗口按契约未抢改规划卡。
- 三图目前可玩、可设计台实时调光；布局坐标/道具逐项/逐灯参数仍未外置，若要“在设计台摆放/调密度”需另开 schema 与 FlowField 重建设计。建议下一步先让用户在三图平台微调，再决定下一片。
