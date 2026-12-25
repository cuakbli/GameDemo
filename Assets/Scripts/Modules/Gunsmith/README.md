# Gunsmith 模块（0.0.5 · AI 合同）

状态：**可用 / 暂停待用户微调**。人类表面：主菜单「枪匠工坊」、`tools/dev-gunsmith.bat`、`枪械微调平台.bat`。内部实现由本目录文件承担。

## 入口

- 枪匠工坊：`Emberline.exe -dev gunsmith` / `tools/dev-gunsmith.bat`（主菜单也可进）。3 槽 × 2 配件（枪口/供弹/枪托），点击安装/卸下，数值实时写回 `WeaponDefs.All`，PlayerPrefs 记选择。
- 枪械微调平台：根目录 `枪械微调平台.bat` / `tools/dev-gun-tuner.bat` / `-dev gunsmith-tune`；普通枪匠里按 `M` 进入。
- 自测：`-gunsmith-selftest`（工坊）、`-gunsmith-tuner-selftest`（平台）；截图/日志到 `-shotDir`，自动退出。

## 平台表面（用户会用）

- 顶部 3 个基准集：**手枪·第三轮 / 步枪·第一轮 / 霰弹枪·第一轮**，各 9 个方案 chips（`modelVariant[3]` 存 PlayerPrefs `EmberlineGunsmithModel_v1_<w>`，默认 0=01）。
- 左侧「编辑对象 / TARGET」：`枪体` + 6 配件：`补偿器/消焰器/扩容弹匣/快拔套/稳定枪托/冲击护木`。选配件时在枪体上只显示当前那一个配件（`GunsmithVisuals.BuildTunerAccessory`）。
- 中间零件列表：中文名（`GunModelTuning.PartChinese` / `ChinesePartName`，基准与配件全部覆盖），选中零件右上同时显示「中文 · English」。
- 右栏：`变换参数` 与 `顶点编辑` 两模式。
  - 变换：整体缩放 X/Y/Z；位置偏移（米，增量）、旋转增量（度）、缩放倍率；滑块右侧全是**可编辑数字框**（`DrawTuneNumber`：回车/失焦/点别处提交）。颜色 hex 可直接设置/恢复原色。`+Z=枪口方向，+Y=上`。
  - 顶点：仅 Cube 或已经 `TunedBox_` 的方盒零件可启用 8 角编辑；顶角顺序为 `后下左/后下右/后上右/后上左/前下左/前下右/前上右/前上左`。坐标显示为厘米（基于当前 `localScale`）。「四棱台预设」把前端四角 x/y 各收窄 70%；可还原/关闭。
  - **删除/隐藏此方块**：`hidden=true`；可恢复显示；隐藏方块不渲染且不进预览包围盒，但在零件列表保留并标记 `[隐]`。枪体与配件零件都能用。用于配件与原枪冲突。
- 左下 `保存并应用` → `GunModelTuning.Save()` 同时写 `Build/Windows/Tuning/` 与工程根 `Tuning/`；`重新载入磁盘` 放弃未保存改值。`ESC` 返回。
- 数字输入、顶点/隐藏等修改在内存里即时 `ShowPreview` 重算；每次重建保留 `tuneYaw`（微调默认不自动旋转，空格可切换，A/D 或方向键每次转15°）。

## 数据

- `Tuning/gunsmith_model_tuning.json`：`models[]`，`id` = 枪体键（`pistol_r3_01` / `rifle_r1_01` / `shotgun_r1_01` 等）或配件键 `<枪体键>_acc_<modId>`（`compensator/flashhider/extmag/speedloader/stabilizer/breacher`）。字段见 `Tuning/README.md`。
- `GunModelTuning.ApplyKey(rig,key)`：按 `parts[].name` 找 transform；`hidden` 先 `SetActive(false)` 跳过；`pos` 加、`rot` 乘、`scale` 乘；颜色用 `MaterialPropertyBlock`；`vertexEdit` → `ApplyBoxVertices` 生成 36 顶点/12 三角面、每面独立法线。`GunModelTuning.Key/AccessoryKey/DefaultCubeVerts/PartChinese` 是公共辅助。
- `GunsmithModelLibrary.Build` → **`BuildRound4`**（`Names4/Notes4`）: P = 第三轮 `BuildPistol2`（01/02/04 枪管齐平）；R/S = 第一轮 `BuildRifle` + `FixGripTilts` / `BuildShotgun` + `FixGripTilts`。旧轮次 build 函数保留但不要接回默认；当前总览 `docs/gunsmith/model_candidates_*.png`。
- `GunsmithVisuals`：选配件时 `GunsmithAttachments/Attachment_<modId>/<Anchor>` 结构；`Apply(rig, weaponIndex, variant=0)` 给每配件独立根后构建并 `GunModelTuning.ApplyKey`。各配件有 `Anchor`（如 `MuzzleCompensatorAnchor`、`MagazineExtendedAnchor`、`StabilizerAnchor`、`ShotgunShellCarrierAnchor`）可在平台整体移动/旋转/缩放。
- `GunsmithService`：baseline 克隆、槽位选择（PlayerPrefs `EmberlineGunsmith_v1_<weapon>_<slot>`）、`ApplyAll` 从 baseline 重算写回 `WeaponDefs.All` 后 `GameManager.Instance.Weapons.ResetAll()` 与 `GunsmithVisuals.Apply`。不改 `combat.json`。

## 实战接入

- `Art/CharacterFactory.cs` `BuildWeapon` 顶部 `UseTunedGameplayModels=true`：`GunsmithModelLibrary.Build(id,0,gunRoot)` → `root.name="Weapon_<id>"` → `root.localScale=1.15` → `GunModelTuning.Apply(tuned,id,0)` → `AlignGameplayWeaponMarkers`（gripR 跟随 Grip；gripL 跟随手枪 Grip/步枪 Handguard/霰弹 Pump；muzzle/eject/magWell 仍基准）→ 返回。旧 BuildWeapon 原版代码保留为 fallback（false 才走）。日志 `[GameplayModel] <Id> <- 01 / tunedOverride=True`。
- 配件实战显示：需在枪匠工坊安装对应槽位；`GunsmithService.ApplyAll` 的 `GunsmithVisuals.Apply` 用 variant 0 叠加配件 JSON。当前用户 loadout 为空（全槽 -1）。
- `ShowPreview`：先清理旧 `Weapon_*` 根 setActive(false)+Destroy；所有模型层 30、无 collider；`!tuneMode` 调 `GunsmithVisuals.Apply(previewModel,w,variant)`，`tuneMode` 且有 `tuneAccessoryId` 时调 `BuildTunerAccessory`；bounds 只统计 `activeInHierarchy` 渲染器并居中/zoom；结束时旋转 `tuneYaw`（普通自动 24° 起始、Update 26°/s）。

## 关键坑/已知边界

- 不要改 `Tuning/combat.json` 的值，不要把 `gunsmith_model_tuning.json` 覆盖掉；平台保存要双路径同时写。
- `GunsmithVisuals.Apply` 的配件根名/锚点名是 AI 合同的一部分；`TunePartNames` 的配件模式只列当前 `modRoot` 的 Anchor + 渲染器。非方盒配件没有顶点编辑。
- 旧 BuildRound1/2/3 的历史模型只作参考，不要再用来覆盖当前 01 款；用户选的 01 款及 JSON 参数是现行事实。
- `GunsmithVisuals` 和 `CharacterFactory.BuildWeapon` 的 marker 改变会影响 IK/开火/抛壳，改前看 `docs/ai/BUS` 最新相关消息。

## 验证（当前期望）

- `-dev gunsmith -gunsmith-selftest`：`restored rifle mag=30 aim=0.65 pass=True`；三枪 `preview weapon=... weaponRoots=1 children=4`；`variants weapon=Pistol/Rifle/Shotgun count=9`；`variants restored ... preview weaponRoots=1`。
- `-dev gunsmith-tune -gunsmith-tuner-selftest`：六张 `tuner_01..06`；日志 `vertexEdit=True mode=1 vertex=6`、`accessory=compensator parts=5 anchor=True root=True`、`hiddenPart=True listed=True`、`saveRoundtrip=True saved=True paths=2`、`tuning restored original files=True`（按字节还原原 JSON）。
- `-autopilot -showcase -autoquit 30`：`DONE passed=True errors=0`，三把 `[GameplayModel] ... tunedOverride=True`。

## 文件

- `GunsmithMods.cs` — 配件目录/数值效果（6 mod，槽位）
- `GunsmithService.cs` — baseline/选择/ApplyAll/PlayerPrefs
- `GunsmithDevMode.cs` — 工坊 + 微调平台 UI、输入、自测协程、预览相机
- `GunModelTuning.cs` — JSON 模型覆盖 schema/读写/ApplyKey/顶点/隐藏/中文字典
- `GunsmithModelLibrary.cs` — 27 套模型生成器（`BuildRound4` 当前）
- `GunsmithVisuals.cs` — 6 个配件生成器 + `Attachment_<id>` 子根 + 配件微调
