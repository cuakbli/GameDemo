# Gunsmith 模块（0.0.5 · AI 合同）

状态：**可用 / 配件扩展已接入**。人类表面：主菜单「枪匠工坊」、`tools/dev-gunsmith.bat`、`枪械微调平台.bat`。内部实现由本目录文件承担。

## 入口

- 枪匠工坊：`Emberline.exe -dev gunsmith` / `tools/dev-gunsmith.bat`（主菜单也可进）。按当前枪的槽位显示配件目录；点槽位标签切槽，点配件卡安装/卸下，数值实时写回 `WeaponDefs.All`，PlayerPrefs 记选择。
- 枪械微调平台：根目录 `枪械微调平台.bat` / `tools/dev-gun-tuner.bat` / `-dev gunsmith-tune`；普通枪匠里按 `M` 进入。
- 自测：`-gunsmith-selftest`（工坊）、`-gunsmith-tuner-selftest`（平台）；截图/日志到 `-shotDir`，自动退出。

## 按枪槽位与配件目录（12-29）

`GunsmithCatalog.SlotsFor(weapon)` 给出每把枪的显示顺序；旧槽位下标 0/1/2 与旧 PlayerPrefs 键 `EmberlineGunsmith_v1_<weapon>_<slot>` 保持不变，新槽从 3 起：

- **手枪**：0 枪口、1 供弹、3 握把、4 瞄准器、5 枪身、6 下挂、2 经典枪托（旧槽，保留 `stabilizer` / `breacher`）。
- **步枪**：0 枪口、1 供弹、2 枪托、3 瞄准器、4 侧挂、5 下挂。
- **霰弹枪**：0 枪口、1 供弹、2 枪托、3 瞄准器、4 侧挂、5 下挂。

用户清单合计 64 条（手枪 18 / 步枪 26 / 霰弹枪 20）。旧 6 件 `compensator / flashhider / extmag / speedloader / stabilizer / breacher` 仍是 `Mods[0..5]`，原 ID、原效果、原槽位、原调参键全部保留；未出现在新清单里的旧件（如手枪/霰弹枪的稳定枪托、冲击护木、旧快拔套、步枪旧扩容弹匣）仍留在原槽并标记「旧件兼容」。新清单同义件复用旧 ID 与旧效果：枪口补偿器=`compensator`、枪口消焰器=`flashhider`、扩容弹匣=`extmag`、快拔套=`speedloader`。显示名严格使用括号外文字，括号规格不进入游戏文本。

- 废案：`GunsmithModelLibrary.VariantsPerGun=1`，每把枪只保留 01 款（`pistol_r3_01` / `rifle_r1_01` / `shotgun_r1_01`）；02–09 共 24 个变体停用为不可选，旧 build 函数仅留作历史参考。用户 `gunsmith_model_tuning.json` 里旧方案键不删不改。
- 新配件 `Id` 带枪名前缀（如 `pistol_slide_long`、`rifle_foregrip_v`、`shotgun_bullpup`）；显示名/效果见 `GunsmithCatalog.Mods`。配件微调键仍为 `<枪体键>_acc_<id>`。
- 加长套筒 `pistol_slide_long` 让 `rig.muzzle` 前移 0.11m，挂点随枪口的配件（补偿器/消音器）与下挂配件（以枪口位置推导的 `Under*Anchor`）一起移动；每次重算先还原基准再应用，不累积漂移。

## 平台表面（用户会用）

- 顶部 3 个基准集：**手枪·第三轮 / 步枪·第一轮 / 霰弹枪·第一轮**；每把枪只显示唯一 01 款 chip（PlayerPrefs `EmberlineGunsmithModel_v1_<w>` 仍读取，越界钳到 0）。
- 左侧「编辑对象 / TARGET」：`枪体` + 当前枪的槽位（`枪口/供弹/…`）+ 该槽全部配件按钮，按当前枪目录动态生成。
- 中间零件列表：中文名（`GunModelTuning.PartChinese` / `ChinesePartName`，基准、旧件与新配件全部覆盖），选中零件右上同时显示「中文 · English」。
- 右栏：`变换参数` 与 `顶点编辑` 两模式。
  - 变换：整体缩放 X/Y/Z；位置偏移（米，增量）、旋转增量（度）、缩放倍率；滑块右侧全是**可编辑数字框**（`DrawTuneNumber`：回车/失焦/点别处提交）。颜色 hex 可直接设置/恢复原色。`+Z=枪口方向，+Y=上`。
  - 顶点：仅 Cube 或已经 `TunedBox_` 的方盒零件可启用 8 角编辑；顶角顺序为 `后下左/后下右/后上右/后上左/前下左/前下右/前上右/前上左`。坐标显示为厘米（基于当前 `localScale`）。「四棱台预设」把前端四角 x/y 各收窄 70%；可还原/关闭。
  - **删除/隐藏此方块**：`hidden=true`；可恢复显示；隐藏方块不渲染且不进预览包围盒，但在零件列表保留并标记 `[隐]`。枪体与配件零件都能用。用于配件与原枪冲突。
- 左下 `保存并应用` → `GunModelTuning.Save()` 同时写 `Build/Windows/Tuning/` 与工程根 `Tuning/`；`重新载入磁盘` 放弃未保存改值。`ESC` 返回。
- 数字输入、顶点/隐藏等修改在内存里即时 `ShowPreview` 重算；每次重建保留 `tuneYaw`（微调默认不自动旋转，空格可切换，A/D 或方向键每次转15°）。

## 数据

- `Tuning/gunsmith_model_tuning.json`：`models[]`，`id` = 枪体键（`pistol_r3_01` / `rifle_r1_01` / `shotgun_r1_01` 等）或配件键 `<枪体键>_acc_<modId>`（旧 6 件与新配件同规则）。字段见 `Tuning/README.md`。旧方案键（`pistol_r3_05` 等）保留为闲置数据。
- `GunModelTuning.ApplyKey(rig,key)`：按 `parts[].name` 找 transform；`hidden` 先 `SetActive(false)` 跳过；`pos` 加、`rot` 乘、`scale` 乘；颜色用 `MaterialPropertyBlock`；`vertexEdit` → `ApplyBoxVertices` 生成 36 顶点/12 三角面、每面独立法线。`GunModelTuning.Key/AccessoryKey/DefaultCubeVerts/PartChinese` 是公共辅助。
- `GunsmithModelLibrary.Build` → **`BuildRound4`**（`Names4/Notes4`）: P = 第三轮 `BuildPistol2`（01/02/04 枪管齐平）；R/S = 第一轮 `BuildRifle` + `FixGripTilts` / `BuildShotgun` + `FixGripTilts`。当前只构建 variant 0；旧轮次 build 函数保留但不要接回默认；当前总览 `docs/gunsmith/model_candidates_*.png` 只画 01。
- `GunsmithVisuals`：选配件时 `GunsmithAttachments/Attachment_<modId>/<Anchor>` 结构；`Apply(rig, weaponIndex, variant=0)` 给每配件独立根后构建并 `GunModelTuning.ApplyKey`。旧 6 件锚点名保持（`MuzzleCompensatorAnchor`、`MuzzleFlashHiderAnchor`、`MagazineExtendedAnchor`、`SpeedloaderAnchor`、`StabilizerAnchor`、`BreacherSupportAnchor`、`ShotgunShellCarrierAnchor`）；新配件各有锚点（如 `MuzzleSuppressorAnchor`、`PistolGripAnchor`、`SlideLongAnchor`、`StockBullpupAnchor`、`SideLightAnchor`、`UnderLightAnchor`、`ForegripVerticalAnchor`），可在平台整体移动/旋转/缩放。安装整枪托/弹匣/瞄具时会临时隐藏基准对应零件，卸载/切换会自动恢复（遵守用户 JSON hidden）。
- `GunsmithService`：baseline 克隆、按枪槽位选择（PlayerPrefs `EmberlineGunsmith_v1_<weapon>_<slot>`）、`ApplyAll` 从 baseline 重算写回 `WeaponDefs.All` 后 `GameManager.Instance.Weapons.ResetAll()` 与 `GunsmithVisuals.Apply`。不改 `combat.json`。

## 实战接入

- `Art/CharacterFactory.cs` `BuildWeapon` 顶部 `UseTunedGameplayModels=true`：`GunsmithModelLibrary.Build(id,0,gunRoot)` → `root.name="Weapon_<id>"` → `root.localScale=1.15` → `GunModelTuning.Apply(tuned,id,0)` → `AlignGameplayWeaponMarkers`（gripR 跟随 Grip；gripL 跟随手枪 Grip/步枪 Handguard/霰弹 Pump；muzzle/eject/magWell 仍基准）→ 返回。旧 BuildWeapon 原版代码保留为 fallback（false 才走）。日志 `[GameplayModel] <Id> <- 01 / tunedOverride=True`。
- 配件实战显示：需在枪匠工坊安装对应槽位；`GunsmithService.ApplyAll` 的 `GunsmithVisuals.Apply` 用 variant 0 叠加配件 JSON。安装加长套筒后玩家枪的 `muzzle` 也随之前移。
- `ShowPreview`：先清理旧 `Weapon_*` 根 setActive(false)+Destroy；所有模型层 30、无 collider；`!tuneMode` 调 `GunsmithVisuals.Apply(previewModel,w,variant)`，`tuneMode` 且有 `tuneAccessoryId` 时调 `BuildTunerAccessory`；bounds 只统计 `activeInHierarchy` 渲染器并居中/zoom；结束时旋转 `tuneYaw`（普通自动 24° 起始、Update 26°/s）。

## 关键坑/已知边界

- 不要改 `Tuning/combat.json` 的值，不要把 `gunsmith_model_tuning.json` 覆盖掉；平台保存要双路径同时写。
- `GunsmithVisuals.Apply` 的配件根名/锚点名是 AI 合同的一部分；`TunePartNames` 的配件模式只列当前 `modRoot` 的 Anchor + 渲染器。非方盒配件没有顶点编辑。
- 旧 BuildRound1/2/3 的历史模型只作参考，不要再用来覆盖当前 01 款；用户选的 01 款及 JSON 参数是现行事实。
- `GunsmithVisuals` 和 `CharacterFactory.BuildWeapon` 的 marker 改变会影响 IK/开火/抛壳，改前看 `docs/ai/BUS` 最新相关消息。
- `GunsmithAttachmentState` 只记录配件规则临时隐藏的基准零件与基准枪口位置；不要把它写进 JSON。

## 验证（当前期望）

- `-dev gunsmith -gunsmith-selftest`：`catalog pistol=18 rifle=26 shotgun=20 total=64 variants=1`；`slideLong muzzle=True underFollows=True muzzleAccessoryFollows=True deltaZ=0.11`；三枪 `preview weapon=... weaponRoots=1 children=4`；`variants weapon=Pistol/Rifle/Shotgun count=1`；`variants restored ... preview weaponRoots=1`。旧 PlayerPrefs 选择会在日志的 restored 行体现（例如本机旧存档步枪槽 0/1/2 = 0/3/4 时 aim 为改装后值）。
- `-dev gunsmith-tune -gunsmith-tuner-selftest`：`tuner_01..06` + `tuner_new_01..09` 截图；日志 `legacyPrefs checked=... valid=...`、`vertexEdit=True mode=1 vertex=6`、`accessory=compensator parts=5 anchor=True root=True`、`hiddenPart=True listed=True`、`catalog ... total=64 entries=75 models=75 anchors=75 namesOk=True effects=75/75 legacyValid=True crossGunRejected=True`、`slideLong muzzleShifted=True deltaZ=0.11`、`saveRoundtrip=True saved=True paths=2`、`legacyJsonKept=True`（保存时旧方案/旧配件键不丢）、`tuning restored original files=True`（按字节还原原 JSON）。
- `-autopilot -showcase -autoquit 30`：`DONE passed=True errors=0`，三把 `[GameplayModel] ... tunedOverride=True`。

## 文件

- `GunsmithMods.cs` — 按枪槽位表 + 63 个配件定义（旧 6 件 + 57 个新件，覆盖 64 条枪×配件）+ 数值效果
- `GunsmithService.cs` — baseline/选择/ApplyAll/PlayerPrefs 兼容
- `GunsmithDevMode.cs` — 工坊 + 微调平台 UI、输入、自测协程、预览相机
- `GunModelTuning.cs` — JSON 模型覆盖 schema/读写/ApplyKey/顶点/隐藏/中文字典
- `GunsmithModelLibrary.cs` — 当前只构建三把 01 款（`BuildRound4`，variant 0）；旧轮次函数留作参考
- `GunsmithVisuals.cs` — 旧 6 件 + 全部新配件生成器、锚点、临时隐藏恢复与配件微调
