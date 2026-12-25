# Tuning / 外部化参数 — 现行实现

> 只记项目事实和接口。字段说明复用 `Tuning/README.md`。没有行业科普、方案比较或历史。

## 1. 事实来源与路径

- 工程根 `Tuning/` 是唯一可编辑源；构建成功后 `EmberBuild.CopyTuning()` 复制到 `Build/Windows/Tuning/`。运行时优先读 `Build/Windows/Tuning/`（`Application.dataPath/../Tuning/`）。
- 用户会用微调平台改并**同时写两份**（`GunsmithModelTuning.Save`、`SceneDesignTuning.Save`）；不要覆盖用户的 JSON。
- 想只改数值不重编：改 `Build/Windows/Tuning/*.json` 后重启 exe 即可；改源要重新构建才会复制。

## 2. 文件清单

### `Tuning/combat.json`
`Aim` + `Pistol` / `Rifle` / `Shotgun`。`Core/Tuning/CombatTuning.cs` 读取；`WeaponDefinitions.CreateDefaults()` 只是缺失/坏文件的后备。
当前关键值（用户手改，勿回退）：`AimInterruptPenalty=0.30`、`AimRecoveryMultiplier=0.35`、`MoveSpeedMultiplier=0.58`、`SpreadMultiplier=0.4`、`HeadshotDamageMultiplier=1.75`；Rifle `AimedShotLimit=2`、`BloomRecover=3`、`AimTime=0.65`；Shotgun `FireInterval=0.4`、`ReloadTime=0.51`、`AimTime=0.55`、`BloomRecover=1`、`AimedShotLimit=1`、`Pellets=9`；Pistol `AimTime=0.10`、`AimedShotLimit=0`、无限备弹。

### `Tuning/gunsmith_model_tuning.json`
`models[]`；每项 `id`：
- 枪体：`pistol_r3_01..09` / `rifle_r1_01..09` / `shotgun_r1_01..09`（平台当前基线：第三轮手枪、第一轮步枪、第一轮霰弹枪）。
- 配件：`<枪体键>_acc_<配件id>`（id：`compensator/flashhider/extmag/speedloader/stabilizer/breacher`）。微调编辑器里配件按当前方案号存。
- 顶层 `scale` = 整体缩放。`parts[]`（`GunPartTune`）：`name`、`pos`（米，增量）、`rot`（度，增量）、`scale`（倍率）、`color`（`#RRGGBB`）、`vertexEdit` + `verts`（8 个局部网格坐标，Cube 默认 ±0.5）、`hidden`（隐藏方块）。
- 应用：`GunModelTuning.Apply/ApplyKey` 在 `GunsmithModelLibrary.Build` 之后叠加；颜色用 `MaterialPropertyBlock`；隐藏 `SetActive(false)`；顶点用 `ApplyBoxVertices` 生成 36 顶点网格（支持原始 Cube 或已编辑过的零件）。
- **实战接入**：`CharacterFactory.BuildWeapon` 固定用 variant 0，`GunsmithModelLibrary.Build(id,0,root)` → `root.localScale=1.15` → `GunModelTuning.Apply(id,0)` → `AlignGameplayWeaponMarkers`（gripR 跟随 Grip；gripL 跟随手枪 Grip / 步枪 Handguard / 霰弹 Pump；muzzle/eject/magWell 仍基准）。旧原版 BuildWeapon 是 `UseTunedGameplayModels=false` 的 fallback。
- 配件：`GunsmithVisuals.Apply(rig, weaponIndex, variant=0)` 按当前配件槽位建 `GunsmithAttachments/Attachment_<id>/<Anchor>` 并 `ApplyKey`；`BuildTunerAccessory(...)` 只建当前选中配件。`Anchor`（如 `MuzzleCompensatorAnchor`、`StabilizerAnchor`、`ShotgunShellCarrierAnchor`）也是可调零件，可整体移动配件。

### `Tuning/scene_design.json`
`SceneDesign`：`fogColor`（RGBA）、`fogStart`、`fogEnd`、`ambientLight`（RGBA）、`reflectionIntensity`、`moonColor`（RGBA）、`moonIntensity`、`moonShadowStrength`、`moonPitch`、`moonYaw`。
`SceneDesignTuning` 读取/保存并 `ApplySettings` 到 `RenderSettings` + `RenderSettings.sun`。`WorldBuilder.SetupAtmosphere` 用它；`SceneDesignMode` 在 `-dev scene` 里实时改 `ApplyLive()`。只影响氛围，不重建地图、不改布局/碰撞/刷怪。

## 3. 代码路径

- 构建复制：`Assets/Editor/EmberBuild.cs` `CopyTuning()`。
- 数值加载：`Core/Tuning/CombatTuning.cs` → `Gameplay/WeaponDefinitions.cs`（`WeaponDefs.All` 懒加载）→ `AimRules.cs` / `WeaponController.cs`。
- 模型/配件：`Modules/Gunsmith/GunModelTuning.cs`、`GunsmithModelLibrary.cs`、`GunsmithVisuals.cs`、`GunsmithDevMode.cs`、`Art/CharacterFactory.cs`。
- 场景：`Modules/Scene/SceneDesignTuning.cs`、`SceneDesignMode.cs`、`WorldBuilder.cs`。

## 4. 外部化工作的约定

- 只把“最终验收者靠看见/体验判断”的东西外置：数值、造型、氛围、配色、镜头等。规则性/结构性逻辑留在代码里。
- 外置必须同时给**人可操作的表面**：滑块要有可直接输入的数字框；颜色要 hex；结构变更要预览/可保存。`GunsmithDevMode` / `SceneDesignMode` 是参考实现。
- 别覆盖用户保存的 JSON；新增字段要兼容旧 JSON（缺失字段用默认值；`JsonUtility.FromJsonOverwrite` 到带默认值的对象）。
- 只有必要时才改 C# 默认值；改 JSON schema 时同步更新本文件和模块 README，并写 BUS 消息。

## 5. 定向验证

- `-dev gunsmith-tune -gunsmith-tuner-selftest`：日志 `accessory=compensator parts=5 anchor=True root=True`、`hiddenPart=True listed=True`、`saveRoundtrip=True saved=True paths=2`、`tuning restored original files=True`。
- `-dev gunsmith -gunsmith-selftest`：`variants weapon=... count=9` ×3、`weaponRoots=1`、`restored rifle mag=30 ... pass=True`。
- `-dev scene -scene-selftest`：日志 `[SceneDesignSelftest] ... fogStart=27 fogEnd=76 moon=1.15 loaded=...`，截图 `Build/SceneDesignSelfTest/scene_design_01.png`。
- 正常模式：`-autopilot -showcase -autoquit 30`（`passed=True errors=0`），日志 `[GameplayModel] Pistol/Rifle/Shotgun <- 01 tunedOverride=True`。
