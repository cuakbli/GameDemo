# Scene 模块（0.0.5 · AI 合同）

状态：**可用 / 进行中**。12-25 抽出场景生成文件并外置氛围、灯光；12-26 新增可切换的 **医院 / 便利店**，加入三张图的 **可移动/复制/旋转道具布局**、地图专属布局文件与设计台缩放/平移；12-26 下午给三图补写实道具（街道 6 组、医院 6 组、便利店 7 组），晚上删掉街道最下方右侧两栋远景楼、加入 4 种新车型并让默认四列货架对齐。人类表面：`场景设计平台.bat` / `tools/dev-scene.bat` / `-dev scene`；正常游戏主菜单的「行动地点」或 `-map`。

## 入口 / 地图

- 三张地图：`street` 街道（默认，原布局与默认参数不动）、`hospital` 医院（急诊病区 / 留观床位 / 护士站 / 药柜 / 冷光吊灯与十字招牌）、`store` 便利店（24H 货架卖场 / 收银台 / 冷柜 / 货盘堆头 / 霓虹招牌与条纹雨棚）。
- `Emberline.exe -dev scene`（或 `场景设计平台.bat`）：俯视预览 + 左侧设计台；页签行右侧有「街道 / 医院 / 便利店」按钮，点击即在平台内切换并载入该图的独立调参与布局。可选 `-map hospital|store|street` 直接进入指定图的平台。
- 正常游戏：`Emberline.exe -map street|hospital|store` 启动即建对应地图；无 `-map` 默认街道。主菜单右侧「行动地点」也可点选三张图（点击后下个 Update 调 `SceneMapSwitcher.Switch` 重建地图），再点「开始行动」。
- 自测：`-dev scene -scene-selftest -shotDir Build\SceneDesignSelfTest -logFile ...`；播放后截图 `scene_design_01.png`（当前图默认）、`scene_design_02_live.png`（内存灯光预览）、`scene_design_05_layout_edit.png`（内存复制+移动+旋转20°+高亮）、`scene_design_06_whole_map.png`（全景，布局工具自动收起）、`scene_design_03_hospital.png`、`scene_design_04_store.png`、`scene_details_street/hospital/store.png`（写实道具近景）、`scene_details_street_cars.png`（右下新车型近景）、`scene_details_hospital_ward.png`（病床/转运床排列近景）、`scene_details_store_magazines.png`（杂志架排列近景），循环切图后恢复启动时的地图/参数/布局，自动退出。

## 平台表面（用户会用）

- 标题「场景设计台」；左侧实时调、右侧实时街区预览；全景来自当前 `Environment/MapRoot` 的唯一生成实例，不另建副本。
- 页签「氛围 / ATMOSPHERE」可调：雾颜色 / 起始 / 结束、环境光颜色 / 反射强度、月光颜色 / 强度 / 阴影 / 俯角 / 偏航（原 10 项）。
- 页签「灯光 / LIGHTING」可调：路灯暖/冷色 + 亮度；楼宇窗灯暖/青/粉 + 亮度；霓虹粉/青/琥珀 + 亮度（共 11 项）。
- 颜色 `#RRGGBB` 合法即实时生效并按 8-bit 量化；亮度/距离滑块右侧数字框可输入（回车/失焦/点别处提交）。亮度 `0..4`、默认 `1`。
- **布局编辑**：右侧预览左键点可移动物品 → 高亮边框（`LineRenderer`）+「已选」信息（含 X/Z/YAW）；按住左键在 y=0 地面拖 XZ（`Shift` 吸附 0.25m），松开立即把 collider/nav 对应到新位置并重建 FlowField 障碍。`Ctrl+D` 或「复制选中」在 +1.8m,+1.8m 生成 `<source>_copyN` 副本（自动夹在可玩边界并选中）；**旋转**：`Q` 左转 / `E` 右转 15°（按住 `Shift` 则 5°），或浮层「左转 / 右转」按钮；旋转根节点并即时更新 collider、FlowField、灯光与高亮框，角度写入 yaw。副本可「删除副本」（回收克隆灯光绑定），内置物品可「还原位置」；「取消选择」清除。`ESC` 拖动中先取消本次拖动恢复原位，否则返回主菜单。
- **布局浮层**：预览内左下角显示物品数/副本数/当前选中 id 与 X/Z/YAW；可「收起」成小条 /「展开」。可编辑种类：`ObstacleRoot` 道具（车/集装箱/木箱/路障/售货亭/垃圾箱/油桶/病床/转运床/护士站/药柜/货架/收银台/冷柜/货盘）、路灯、医院招牌/吊灯、便利店 24H 招牌+雨棚/顶灯/收银暖灯，轮胎堆和路锥，以及新增的写实道具（见下）；`FireBarrel` 锁定不可选（火粒子/火光不随根重建），地面、墙、楼群、边界、刷怪点、DynamicRoot 固定。不在预览内按左键/滚轮或指针在左右浮层上时不触发布局/相机操作。
- **视角**：预览内滚轮沿原观察轴缩放距离 `0.50..1.80x`（角度不变），右键或中键拖动按地面点平移（±32m 范围）；`全景地图` 置 1.8x 并把地图中心对到左侧面板之外的可见区域中心（同时自动收起布局工具，可点「展开」恢复）；`复位` 回原机位。`ESC` 关闭恢复 `savedCamPos/Rot/Fov`；切图保留当前缩放/平移。相机只改当前 `cam.transform` 与 FOV，不改 `CameraController`。
- 地图按钮：当前图高亮；点另一张图立即切换。若当前有未保存修改（调参或布局），弹窗给 **保存并切换 / 放弃并切换 / 取消**；「保存并切换」先把当前图调参 + 布局两份写入磁盘再加载目标图，「放弃并切换」不写盘，取消留在原图。
- 按钮：`保存并应用` 写当前图的 `scene_design*.json` + `scene_layout*.json`（各写 Build 与工程根双路径）；`重新载入` 丢弃当前图未保存调参与布局，重读两份并重建当前图；`重置默认` 同时恢复代码默认调参与空布局（未保存）并重建当前图；`ESC` 返回主菜单并恢复相机/HUD。
- 调参修改调用 `SceneDesignTuning.ApplyLive()`：更新 `RenderSettings`/`RenderSettings.sun` 与当前图已绑定共享材质、`Light.color/intensity`、`FlickerLight.baseIntensity`；调参本身不重建地图。布局修改走 `SceneLayoutRuntime.SetLocalPosition/SetLocalPose/RebuildNavigation`（拖动/旋转）或 `DuplicateItem/RemoveCopy/RestoreBuiltIn`，原地图根保留（只有切图/重载/重置才整体重建 `MapRoot`）。

## 独立调参文件

- `Tuning/scene_design.json` = 街道（原 21 个字段保留，不改写）；`Tuning/scene_design_hospital.json` = 医院；`Tuning/scene_design_store.json` = 便利店。三份 schema 完全一致（10 个氛围/主光 + 11 个灯光字段）。
- `SceneDesignTuning.ActiveMap` / `KnownPaths(map)` 决定读写哪份；`Reload(map)` 切图载入；`Save()` 只写当前图文件。旧街道 JSON 缺新灯光字段用默认；新图文件缺省也用代码默认。三图互不覆盖。
- 医院冷光吊灯/十字招牌/监护仪/药柜玻璃用 `LampCool` 通道，便利店顶灯/冷柜/收银屏用 `LampCool`、收银台暖光用 `LampWarm`、24H 招牌及霓虹边用 `Neon*` 通道；受 `lampBrightness` / `neonBrightness` 统一驱动。街道的灯与窗灯用法不变。

## 布局数据与运行时（scene_layout*.json）

- `Tuning/scene_layout.json` = 街道，`Tuning/scene_layout_hospital.json` = 医院，`Tuning/scene_layout_store.json` = 便利店；schema 同为 `{version:1, map, overrides[], copies[]}`。默认三份均为空数组（原布局）。与 `scene_design*.json` 完全分离。
- `overrides` 项 `{id,x,z,yaw}`：仅被移动/旋转过的内置物品，按根节点局部坐标；`copies` 项 `{id,source,x,z,yaw}`：`source` 指内置 id，`id` 唯一（UI 生成 `<source>_copyN`）。内置 id 取登记时物品名（重名 `#2`），例如 `ShippingContainer` / `Barrier_A` / `Crates` / `Crates#2` / `WardBed_R0` / `Aisle_R1` / `StoreLight0` / `Ambulance` / `ShoppingCarts`。`WorldBuilder` 默认顺序确定 id，改物品名/顺序会让旧布局项被忽略（会打 warning）。
- `SceneLayoutTuning.cs`：`Load(map)`（先 Build/Tuning，再工程根 Tuning，坏/缺文件回默认）、`Save(map,data)`（双路径）、`FileName(map)`。`SceneDesignTuning` 仍只管 scene_design 文件，互不覆盖。
- `SceneLayoutRuntime.cs`：`SceneLayoutItem` 组件存 `id/sourceId/displayName/isCopy/editable/obstacleHalf/footprint/radius/defaultLocalPosition/defaultYaw`。`RegisterObstacle`（`ObstacleRoot` 调，包含锁定的 FireBarrel）与 `RegisterVisual`（自动加 Default 层 trigger 包围盒，不挡角色/子弹；用于路灯/灯牌/轮锥）登记。`ApplyLayout` 在全部默认物品建完后：先套 overrides，再按 copies 克隆（保留原 LayoutCombined 或兜底启用 renderer、`SceneLightingPalette.BindClonedLights` 重绑克隆内的灯），最后 `RebuildNavigation`（ClearObstacles 后按所有最终物品的 obstacleHalf 加回）。`Snapshot` 只写非默认可移动内置 + 副本；`SaveCurrent` 写当前图。`DuplicateItem/RemoveCopy/RestoreBuiltIn/SetLocalPose/SetLocalPosition/ClampToPlayable`。
- 物品移动/复制/旋转**不改变物品尺寸/形状/种类**；复制沿用当前 yaw，之后可继续 Q/E 或按钮旋转；旋转不改变 root 局部 XZ，只改 yaw，同时影响 BoxCollider、FlowField obstacle、朝向子灯光/模型、选择高亮矩形（`SetLocalPose` 重建 nav）。复制是原视觉/灯光/碰撞/寻路一起克隆。克隆后绑定表会新增灯项（副本删除回收），默认街道空布局仍 `9/2/10`。`EnvironmentCombiner` 给每个可动物品根另合出自己的 `LayoutCombined` 子网格，因此移动/复制根时视觉、碰撞、灯光一起走，不会在原位置留下合批幽灵，也不会双重绘制原始子 renderer。

## 文件与边界

- `WorldBuilder.cs`（从 `Art/` 移来，原 .meta 保留）：`Build(envRoot, flow, map=Street, layoutOverride=null)` 建 `MapRoot`、载入/套用布局、生成地图内容；`MapRoot`/`MapId` 暴露给切图器；保留 `SpawnPoints`、`FireBarrelPosition`、`DynamicRoot`。街道分支仍按原顺序调用原方法，RNG 种子/布局坐标/默认轮廓不变（新增只是把轮胎堆、路锥、路灯、灯牌登记进布局系统；默认空布局下位置与外观一致）。`ObstacleRoot` 加 optional `editable`，创建 collider + nav + `RegisterObstacle`。`SetupAtmosphere` 仍只创建 `Moonlight` 并应用 SceneDesign；`CreateSpawnPoints` 原逻辑保留且在 `ApplyLayout` 最终 nav 之后运行。
- `WorldBuilderMaps.cs`（同 partial 类）：`BuildHospitalMap` / `BuildStoreMap` 及原有专属道具（病床/隔帘/输液架/护士站/药柜/冷光吊灯/地面十字、H；货架/商品/收银台/冷柜/24H 七段招牌/雨棚/货盘/顶灯）。新图也有自己的 `ObstacleRoot`（碰撞 + nav obstacle + 布局登记）、地砖、灯具、血渍/水洼。默认空布局 mesh 计数见下方 EnvironmentCombiner；布局项医院30/便利店33/街道43；均 16 个默认刷怪点（布局改动后自动按新 nav 重新生成）。便利店默认 8 个原货架按对称四列 `x=-20.5/-10.25/10.25/20.5`、两排 `z=-9/3` 摆齐（用户保存的两只底部补位货架在 `z=-21` 对齐）。
- `WorldBuilderDetails.cs`（同 partial 类，12-26 下午新增）：三图写实补充道具，全部登记布局（`ObstacleRoot` 多数可撞，细杆/交通灯等 `RegisterVisual`）。街道：公交候车亭（顶棚/玻璃/长椅/线路板/站牌/灯带）、消防栓、街边垃圾桶、红绿灯（红黄绿灯+行人灯）、配电箱（双门/散热口/警示牌/导管）、三只停车计时器；医院：救护车（顶灯/车顶红十字/侧十字/警灯/车窗/轮毂）、四连候诊椅、轮椅、自动售货机（12 商品+按键/投币/取货口）、三瓶供氧架（瓶肩/阀/黄带/链条）、红色抢救车（三层抽屉/监护屏/除颤器/急救包）；便利店：两辆套叠购物车、五层红/青购物篮堆、带透明玻璃盖的冰激凌冷柜（10 桶）、ATM（屏/键盘/卡口/出钞口）、三层杂志架（15 本封面）、小心地滑 A 字牌、金属垃圾桶。默认空布局布局项 street43 / hospital30 / store33；仍各 16 默认刷怪点。
- `WorldBuilderVehicles.cs`（同 partial 类，12-26 晚新增）：街道右下 4 种可动物件，默认位置 `Taxi(12.3,-20.5,15°)`、`PickupTruck(16.5,-26.5,82°)`、`DeliveryVan(24.6,-25.0,-8°)`、`BoxTruck(26.0,-12.8,3°)`。出租车有黄漆/棋盘带/顶灯；皮卡有货斗/货箱/卷篷布/货架；送货车有货厢滑门/后门/后视镜/车顶通风；厢式小货车有独立驾驶室/高货厢/侧肋/卷帘后门/厢式轮；都带轮毂、玻璃、灯组、保险杠，走 `ObstacleRoot`，可点选/拖动/旋转/复制。`WorldBuilder.cs` 的 `BuildCityBackdrop` 现在只有 10 栋远景楼：移除了地图最下方右侧两栋（原 `Building4` `(4,-41)`、`Building5` `(22,-39)`），南侧只保留最左一栋。默认布局总计 street43 个物品。
- `EnvironmentCombiner.cs`：静态几何按共享材质合批成全局 `CombinedEnvironment`（只视觉 MeshRenderer；collider 独立物体不动）；每个可动物品根把自己的不透明 renderer 再合到 `LayoutCombined` 子网格并禁用原 sub-renderer（透明光斑/粒子仍单独，跟随根）。**12-26 晚空布局实测**：总合批 renderer 街道1119→211 meshes（19 静态材质组 +43 布局项→192 movable meshes）；医院477→166（7+30→159）；便利店945→172（9+33→163）。三图仍 16 刷怪点；副本作为新的布局项在 Build 时同样各自合批；运行时复制继承原 `LayoutCombined`。
- `SceneMapCatalog.cs`（新）：`SceneMapId {Street,Hospital,Store}`、显示名 / 英文名、`-map` 解析（`street/hospital/store`，`convenience/mart` 作 store 别名）、每图调参文件名。
- `SceneMapSwitcher.cs`：`Current` / `MapRoot` / `Initialize` / `Switch(gm,map)` / `Rebuild(gm,map,reloadDesignTuning,layoutOverride)`。仅 `GameState.Menu` 或 `-dev scene`（仍处 Menu）可切/重建：清 Waves/Fx/Pickups → 停用并销毁旧 `MapRoot`（保留 `Environment/FxRoot` 与 `Pickups` 根）→ `Flow.ClearObstacles()` → 可选 `SceneDesignTuning.Reload(map)` → `WorldBuilder.Build(...,layoutOverride)` → `EnvironmentCombiner.Combine(new MapRoot)` → `Waves.Setup` 重绑刷怪点与 DynamicRoot → `Player.OnRunStarted()` → `ApplyLive()`。`Switch` 重载该图调参与磁盘布局；`Rebuild` 被重载/重置按钮用于重建当前图（`layoutOverride` 非空用于重置空布局）。任务进行中拒绝。
- `SceneDesignTuning.cs`：原 10 个氛围字段 + 11 个灯光字段；按图读写、`ApplySettings`/`ApplyLive`、`PaletteColor/PaletteBrightness`、范围夹紧（色板 RGB 0..1 alpha=1、三组亮度 0..4；原雾/月光范围不变）；默认灯光色板 `#FFAD66/#80CCFF`、`#FF8533/#40CCE6/#FF338C`、`#FF599E/#4DD9FF/#FF8C33`。
- `SceneLightingPalette.cs`：`SceneLightColor` 8 通道 + 运行绑定；`Lit/Unlit/PointLight` 创建/取得共享材质/灯、登记并立即按色域相对旧基准派生；`Apply` 改 `_Color/_EmissionColor`、透明光斑 alpha、灯颜色/强度与 Flicker 基准；`BindClonedLights(source,clone)` 按相对子节点序号为克隆的灯登记同一通道，`RemoveClonedLights(root)` 在删除副本前清绑定。每次 `WorldBuilder.Build` 开头 `BeginBuild` 清旧绑定；切图后重新绑定。
- `SceneDesignMode.cs`：`Open`、相机/HUD/Cursor 保存恢复、`ResetCameraView/ApplyCameraView/FitWholeMapView/FocusMapView`、鼠标滚轮缩放/右键或中键平移、`HandleLayoutPointer/StartLayoutDrag/UpdateLayoutDrag/FinishLayoutDrag/CancelLayoutDrag`、`RotateSelectedLayout`（Q/E/按钮，Shift 细调）、`TryPickLayoutItem` 射线选择（Environment 障碍 + Default trigger）、高亮 `LineRenderer`、布局浮层/视角条、复制/删除副本/还原、重载/重置/保存当前图调参与布局、未保存切图弹窗、两页签、颜色草稿、`SelfTestRoutine`（含写实道具近景截图）。点击 UI/浮层不触发场景点选/缩放（`PointerOverDevUi`）。
- 命名空间仍是 **`Emberline.SceneModule`**（避免与 `UnityEngine.SceneManagement.Scene` 冲突）。共享改动：`Core/GameBootstrap.cs`（提前解析 `-map`、初始 `WorldBuilder.Build(...,map)`、`Combine(worldBuilder.MapRoot)`、`SceneMapSwitcher.Initialize`）；`UI/GameHud.cs`（主菜单「行动地点」三按钮，延迟到 Update 切图）；`Gameplay/FlowField.cs` 仅新增 `ClearObstacles()` 清障碍并标脏，不改编路网格/算法。敌人/武器/Gunsmith 内部未动。

## 接入

`GameBootstrap.Boot()`：`Art.Init` 后 `SceneDesignTuning.Reload(mapId)` → 建 `Environment` → `WorldBuilder.Build(envRoot, flow, mapId)`（内部建 `MapRoot`、载入布局并 `ApplyLayout` 再生成刷怪点）→ `EnvironmentCombiner.Combine(worldBuilder.MapRoot)` → `FxManager.Init(envRoot)`（FxRoot 与 MapRoot 同级）→ 玩家/管理器 → `Waves.Setup` → `SceneMapSwitcher.Initialize(gm, worldBuilder.MapRoot, mapId)` → `-dev scene` 进 `SceneDesignMode.Open`。`GameManager.EnvironmentRoot` 仍是外层 `Environment`，`PickupRoot` 仍在其下；`GameBootstrap` boot 日志带 `map=...`、`merged=...`，别拿掉。`FxManager`/`GameManager` 引用在切图时保持存活，只换 `MapRoot`。

## 当前范围 / 待继续

- 已外置：三图氛围/主光与灯光色板/亮度；**可动物品的选中/拖动/旋转/复制/删除副本/还原 + 独立布局文件**；三图可切换可玩可分别调参调布局；三图各有 6–7 组新的写实道具。
- 仍固定/未做：新增任意道具种类的 UI 添加（只能复制现有内置物品）；缩放 UI、多选/框选、撤销重做栈、吸附步长自定义；地面/墙/楼群/边界/固定建筑的布局，逐灯闪烁参数，PostFx，敌人/波次出生布局仍代码。`FireBarrel` 不可移动（火粒子/火光挂在根外）。新写实道具的小发光面（灯箱/屏幕/招牌灯）大多是静态 HDR 材质，不新增点光源；继续加可动物品需用 `ObstacleRoot` 或 `RegisterVisual` 登记并确保默认位置/ID稳定。
- 图片资产仅作为验收预览（`docs/scene/`）；运行时全部程序化生成。碰撞/寻路：新图通过 `ObstacleRoot` 登记 collider + FlowField 障碍，固定 60×60 网格与格边边界不变。

## 验证（当前）

- `BuildAndRun.ps1 -NoRun` → `EMBERLINE_BUILD_OK`，无 `error CS` / warning。
- `-dev scene -scene-selftest`（默认 street；也可加 `-map hospital` / `-map store`）：日志 `[SceneDesign] opened. tuning=...scene_design[_hospital|_store].json`、`[SceneDesignSelftest] ... bindings=<lit>/<unlit>/<lights> map=... layoutItems=43 loaded=...`、`livePreview litChanged=True lightChanged=True`、`restore lit=True light=True persisted=False`；布局自测 `layoutHit obstacle=True lightTrigger=True dragMapping=True dragDirty=True dragDelta=(1.25,0,0)`（真实相机射线点选障碍/灯 trigger + 屏幕拖动映射到地面，dirty 置位）、`layout copied=True moved=True roundTrip=True rotated=True sourceMoved=True sourceRestored=True deleted=True lightClone=True`（克隆可见、移动、旋转20°写入JSON内存往返、克隆灯绑定+回收、内置还原、删除副本）；`camera zoomPanned=True reset=True wholeMap=True`（缩放/平移、复位、全景预设）；`map hospital switched=True ...`、`map store switched=True ...`、`maps hospital=True store=True restored=True original=...`。截图 12 张（见入口）。街道默认绑定仍 `9/2/10`；医院 `4/0/6`；便利店 `7/0/7`；默认布局项 43/30/33。自测只在内存改调参/布局并恢复，不写盘（测试后会恢复临时副本与内置物品原态），切图后恢复启动图与参数。
- 三图 Showcase：默认 street、`-map hospital`、`-map store` 都应为 `AutoPilot] DONE passed=True ... errors=0`、`autopilot_report.json passed=True errorCount=0`。当前实测三图均通过；`EnvironmentCombiner` 总 renderer 1119/477/945、合批 mesh 211/166/172（静态+每物品，见上），三图 avgFps 约 48、worstFps 44.5–46.3。
- 主菜单截图确认「行动地点」三按钮与选中态；主菜单点击使用 `SceneMapSwitcher.Switch`（同一路径在 Scene 自测中以切图截图覆盖）。

## 文件

- `WorldBuilder.cs`、`WorldBuilderMaps.cs`、`WorldBuilderDetails.cs`、`WorldBuilderVehicles.cs`、`EnvironmentCombiner.cs`、`SceneMapCatalog.cs`、`SceneMapSwitcher.cs`、`SceneLayoutTuning.cs`、`SceneLayoutRuntime.cs`、`SceneDesignTuning.cs`、`SceneLightingPalette.cs`、`SceneDesignMode.cs`、`README.md`
