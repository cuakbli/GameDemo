# Scene 模块（0.0.5 · AI 合同）

状态：**可用 / 进行中**。12-25 从共享 Art/Core 中抽出场景生成文件，外置「氛围与主光」及「路灯 / 楼宇窗灯 / 霓虹色板与亮度」，并新增可切换的 **医院 / 便利店** 地图（原街道保留）。人类表面：`场景设计平台.bat` / `tools/dev-scene.bat` / `-dev scene`；正常游戏主菜单的「行动地点」或 `-map`。

## 入口 / 地图

- 三张地图：`street` 街道（默认，原布局与默认参数不动）、`hospital` 医院（急诊病区 / 留观床位 / 护士站 / 药柜 / 冷光吊灯与十字招牌）、`store` 便利店（24H 货架卖场 / 收银台 / 冷柜 / 货盘堆头 / 霓虹招牌与条纹雨棚）。
- `Emberline.exe -dev scene`（或 `场景设计平台.bat`）：固定俯视预览 + 左侧设计台；页签行右侧有「街道 / 医院 / 便利店」按钮，点击即在平台内切换并载入该图的独立调参。可选 `-map hospital|store|street` 直接进入指定图的平台。
- 正常游戏：`Emberline.exe -map street|hospital|store` 启动即建对应地图；无 `-map` 默认街道。主菜单右侧「行动地点」也可点选三张图（点击后下个 Update 调 `SceneMapSwitcher.Switch` 重建地图），再点「开始行动」。
- 自测：`-dev scene -scene-selftest -shotDir Build\SceneDesignSelfTest -logFile ...`；播放后截图 `scene_design_01.png`（当前图默认）、`scene_design_02_live.png`（内存灯光预览）、`scene_design_03_hospital.png`、`scene_design_04_store.png`，循环切图后恢复启动时的地图/参数，自动退出。

## 平台表面（用户会用）

- 标题「场景设计台」；左侧实时调、右侧实时街区预览；全景来自当前 `Environment/MapRoot` 的唯一生成实例，不另建副本。
- 页签「氛围 / ATMOSPHERE」可调：雾颜色 / 起始 / 结束、环境光颜色 / 反射强度、月光颜色 / 强度 / 阴影 / 俯角 / 偏航（原 10 项）。
- 页签「灯光 / LIGHTING」可调：路灯暖/冷色 + 亮度；楼宇窗灯暖/青/粉 + 亮度；霓虹粉/青/琥珀 + 亮度（共 11 项）。
- 颜色 `#RRGGBB` 合法即实时生效并按 8-bit 量化；亮度/距离滑块右侧数字框可输入（回车/失焦/点别处提交）。亮度 `0..4`、默认 `1`。
- 地图按钮：当前图高亮；点另一张图立即切换。若当前有未保存修改，弹窗给 **保存并切换 / 放弃并切换 / 取消** 三个选项；「保存并切换」只保存当前图后再加载目标图，「放弃并切换」不写盘，取消则留在原图。
- 按钮：`保存并应用` 写当前图对应文件（Build 与工程根双路径）；`重新载入` 丢弃当前图未保存修改并重读；`重置默认` 恢复代码默认值（未保存，仍属当前图）；`ESC` 返回主菜单并恢复相机/HUD。
- 修改只调用 `SceneDesignTuning.ApplyLive()`：更新 `RenderSettings`/`RenderSettings.sun` 与当前图已绑定的共享材质、`Light.color/intensity`、`FlickerLight.baseIntensity`；不重建地图（切图才重建 `MapRoot`）、不改碰撞/刷怪/布局坐标。

## 独立调参文件

- `Tuning/scene_design.json` = 街道（原 21 个字段保留，不改写）；`Tuning/scene_design_hospital.json` = 医院；`Tuning/scene_design_store.json` = 便利店。三份 schema 完全一致（10 个氛围/主光 + 11 个灯光字段）。
- `SceneDesignTuning.ActiveMap` / `KnownPaths(map)` 决定读写哪份；`Reload(map)` 切图载入；`Save()` 只写当前图文件。旧街道 JSON 缺新灯光字段用默认；新图文件缺省也用代码默认。三图互不覆盖。
- 医院冷光吊灯/十字招牌/监护仪/药柜玻璃用 `LampCool` 通道，便利店顶灯/冷柜/收银屏用 `LampCool`、收银台暖光用 `LampWarm`、24H 招牌及霓虹边用 `Neon*` 通道；受 `lampBrightness` / `neonBrightness` 统一驱动。街道的灯与窗灯用法不变。

## 文件与边界

- `WorldBuilder.cs`（从 `Art/` 移来，原 .meta 保留）：`Build(envRoot, flow, map=Street)` 把地图内容生成到新建的 `Environment/MapRoot`；`MapRoot`/`MapId` 暴露给切图器；保留 `SpawnPoints`、`FireBarrelPosition`、`DynamicRoot`。街道分支仍按原顺序调用 `BuildGround / BuildGroundMarkings / BuildPerimeter / BuildObstacles / BuildStreetLamps / BuildCityBackdrop / BuildAmbientAsh`，RNG 种子、布局坐标、掩体、碰撞、刷怪点不变。`SetupAtmosphere` 仍只创建 `Moonlight` 并应用 SceneDesign；`CreateSpawnPoints` 原逻辑保留。
- `WorldBuilderMaps.cs`（同 partial 类，新文件）：`BuildHospitalMap` / `BuildStoreMap` 及专属道具（病床/隔帘/输液架/护士站/药柜/冷光吊灯/地面十字、H；货架/商品/收银台/冷柜/24H 七段招牌/雨棚/货盘/顶灯）。新图也有自己的 `ObstacleRoot`（碰撞 + `nav.AddObstacleBox`）与地砖、灯具、血渍/水洼。当前医院约 346 个视觉 renderer/27 合批组，便利店约 776/36；均 16 个刷怪点。
- `EnvironmentCombiner.cs`：静态几何按共享材质合批（只视觉 MeshRenderer；collider 独立物体不动）。街道仍 933→53；医院/便利店分别重合并绑定自己的材质。
- `SceneMapCatalog.cs`（新）：`SceneMapId {Street,Hospital,Store}`、显示名 / 英文名、`-map` 解析（`street/hospital/store`，`convenience/mart` 作 store 别名）、每图调参文件名。
- `SceneMapSwitcher.cs`（新）：`Current` / `MapRoot` / `Initialize` / `Switch(gm,map)`。仅 `GameState.Menu` 或 `-dev scene`（仍处 Menu）可切：清 Waves/Fx/Pickups → 停用并销毁旧 `MapRoot`（保留 `Environment/FxRoot` 与 `Pickups` 根）→ `Flow.ClearObstacles()` → `SceneDesignTuning.Reload(map)` → `WorldBuilder.Build` → `EnvironmentCombiner.Combine(new MapRoot)` → `Waves.Setup` 重绑刷怪点与 DynamicRoot → `Player.OnRunStarted()` → `ApplyLive()`。任务进行中拒绝切图。
- `SceneDesignTuning.cs`：原 10 个氛围字段 + 11 个灯光字段；按图读写、`ApplySettings`/`ApplyLive`、`PaletteColor/PaletteBrightness`、范围夹紧（色板 RGB 0..1 alpha=1、三组亮度 0..4；原雾/月光范围不变）；默认灯光色板 `#FFAD66/#80CCFF`、`#FF8533/#40CCE6/#FF338C`、`#FF599E/#4DD9FF/#FF8C33`。
- `SceneLightingPalette.cs`：`SceneLightColor` 枚举 8 通道 + 运行绑定；`Lit/Unlit/PointLight` 创建/取得共享材质/灯、登记并立即按色板相对旧基准派生颜色；`Apply` 改 `_Color/_EmissionColor`、透明光斑 `_Color` alpha、灯颜色/强度与 Flicker 基准。每次 `WorldBuilder.Build` 开头 `BeginBuild` 清旧绑定，切图后重新绑定；不创建/销毁场景对象。
- `SceneDesignMode.cs`：`Open`、相机/HUD/Cursor 保存恢复、两页签 OnGUI、地图按钮、未保存切图弹窗、颜色草稿、`SelfTestRoutine`；切图后 `NormalizeHexColors/FillHexDrafts` 刷新当前图控件。
- 命名空间仍是 **`Emberline.SceneModule`**（避免与 `UnityEngine.SceneManagement.Scene` 冲突）。共享改动：`Core/GameBootstrap.cs`（提前解析 `-map`、初始 `WorldBuilder.Build(...,map)`、`Combine(worldBuilder.MapRoot)`、`SceneMapSwitcher.Initialize`）；`UI/GameHud.cs`（主菜单「行动地点」三按钮，延迟到 Update 切图）；`Gameplay/FlowField.cs` 仅新增 `ClearObstacles()` 清障碍并标脏，不改编路网格/算法。敌人/武器/Gunsmith 内部未动。

## 接入

`GameBootstrap.Boot()`：`Art.Init` 后 `SceneDesignTuning.Reload(mapId)` → 建 `Environment` → `WorldBuilder.Build(envRoot, flow, mapId)`（内部建 `MapRoot`）→ `EnvironmentCombiner.Combine(worldBuilder.MapRoot)` → `FxManager.Init(envRoot)`（FxRoot 与 MapRoot 同级）→ 玩家/管理器 → `Waves.Setup` → `SceneMapSwitcher.Initialize(gm, worldBuilder.MapRoot, mapId)` → `-dev scene` 进 `SceneDesignMode.Open`。`GameManager.EnvironmentRoot` 仍是外层 `Environment`，`PickupRoot` 仍在其下；`GameBootstrap` boot 日志带 `map=...`、`merged=...`，别拿掉。`FxManager`/`GameManager` 引用在切图时保持存活，只换 `MapRoot`。

## 当前范围 / 待继续

- 已外置：三张图的氛围/主光与灯光色板、亮度；三图布局已生成并可切换、可玩、可分别调参。
- 尚未外置：布局/掩体/楼群坐标、病床/货架等逐道具位置与数量、逐灯位置/闪烁参数、PostFx、敌人/波次出生布局仍是代码（新地图生成分支独立；街道坐标未动）。继续外置布局前先登记 schema 并考虑 `FlowField` 重建策略。
- 图片资产仅作为验收预览（`docs/scene/`）；运行时全部程序化生成。碰撞/寻路：新图通过 `ObstacleRoot` 登记 collider + FlowField 障碍，固定 60×60 网格与格边边界不变。

## 验证（当前）

- `BuildAndRun.ps1 -NoRun` → `EMBERLINE_BUILD_OK`，无 `error CS` / warning。
- `-dev scene -scene-selftest`（默认 street；也可加 `-map hospital` / `-map store`）：日志 `[SceneDesign] opened. tuning=...scene_design[_hospital|_store].json`、`[SceneDesignSelftest] ... bindings=<lit>/<unlit>/<lights> map=... loaded=...`、`livePreview litChanged=True lightChanged=True`、`restore lit=True light=True persisted=False`、`map hospital switched=True ...`、`map store switched=True ...`、`maps hospital=True store=True restored=True original=...`；截图 4 张（见入口）。街道路径默认绑定仍 `9/2/10`；医院 `4/0/6`；便利店 `7/0/7`。自测只改内存参数，不写 JSON，切图后恢复原图与原参数。
- 三图 Showcase：默认 street、`-map hospital`、`-map store` 都应为 `AutoPilot] DONE passed=True ... errors=0`、`autopilot_report.json passed=True errorCount=0`。当前实测三图均通过；`EnvironmentCombiner` 分别 933/346/776 renderers 合批 53/27/36 组。
- 主菜单截图确认「行动地点」三按钮与选中态；主菜单点击使用 `SceneMapSwitcher.Switch`（同一路径在 Scene 自测中以切图截图覆盖）。

## 文件

- `WorldBuilder.cs`、`WorldBuilderMaps.cs`、`EnvironmentCombiner.cs`、`SceneMapCatalog.cs`、`SceneMapSwitcher.cs`、`SceneDesignTuning.cs`、`SceneLightingPalette.cs`、`SceneDesignMode.cs`、`README.md`
