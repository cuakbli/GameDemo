# Tuning · 外部可调参数

用户可以直接改工程根 `Tuning/*.json`（或通过各平台保存）。构建成功会复制到 `Build/Windows/Tuning/`；运行时优先读那里。**不要把用户改过的值改回。** 没有热重载：改完重启 exe。

## `combat.json`

`Aim` 节 + `Pistol` / `Rifle` / `Shotgun` 节。`Core/Tuning/CombatTuning.cs` 读取；`Gameplay/WeaponDefinitions.cs` 的 `CreateDefaults()` 只在文件缺失/坏掉时兜底。

当前用户值要点：`AimInterruptPenalty=0.30`、`AimRecoveryMultiplier=0.35`、`Aim.MoveSpeedMultiplier=0.58`、`Aim.SpreadMultiplier=0.4`、`Aim.HeadshotDamageMultiplier=1.75`；Rifle `AimedShotLimit=2`、`BloomRecover=3`、`AimTime=0.65`；Shotgun `FireInterval=0.4`、`ReloadTime=0.51`、`AimTime=0.55`、`BloomRecover=1`、`AimedShotLimit=1`；Pistol `AimTime=0.10`、`AimedShotLimit=0`、无限备弹。其它数值以文件为准。

- `BloomRecover` 只恢复 `WeaponController.bloom`；瞄准回正 `AimBlend` 由 AimTime/AimSpeedMultiplier +（惩罚后的）`AimRecoveryMultiplier` 控制。霰弹枪 `BloomPerShot=0`、`BloomMax=0`。
- 连射上限达上限那发仍爆头，之后每发再扣 `AimInterruptPenalty`；按住开火不回升。规则在 `Gameplay/AimRules.cs`。
- 读入时会做范围校验/夹紧；坏了/缺了回退默认并打日志 `[CombatTuning]`。

## `gunsmith_model_tuning.json`

枪械/配件的逐零件微调；由**枪械微调平台**（`枪械微调平台.bat` / `-dev gunsmith-tune`）编辑，也可手改。

- `models[]` 每项：`id`（枪体 `pistol_r3_01` / `rifle_r1_01` / `shotgun_r1_01` 等；配件 `<枪体键>_acc_<id>`）、`scale`（整体倍率）、`parts[]`。
- `parts[]`：`name`（英文零件名，中文名仅 UI 显示）、`pos`（米，增量）、`rot`（度，增量）、`scale`（倍率）、`color`（`#RRGGBB`）、`vertexEdit` + `verts`（8 个局部网格坐标，Cube 默认 ±0.5；平台按厘米显示）、`hidden`（删除/隐藏方块）。
- 缺省 id / 缺字段 = 基准；`hidden:true` 不渲染且不进预览包围盒；颜色用 MaterialPropertyBlock。
- **实战当前只用三把 01 款**：`pistol_r3_01` / `rifle_r1_01` / `shotgun_r1_01`（variant 0），`CharacterFactory.BuildWeapon` 里 `GunsmithModelLibrary.Build(id,0,root)` → `GunModelTuning.Apply`。其它候选只用于枪匠/微调预览。
- 配件只装配到枪匠槽位后在实战出现；`GunsmithVisuals.Apply` 会按 `variant=0` 叠加 `*_acc_*` 键；标准枪匠预览用当前 variant。
- 平台保存同时写 `Build/Windows/Tuning/` 与工程根 `Tuning/`；`重新载入磁盘` 放弃未保存改动。

## `scene_design.json`

场景氛围/主光；由**场景设计台**（`场景设计平台.bat` / `-dev scene`）编辑。

```json
{
  "fogColor": {"r":0.035,"g":0.06,"b":0.075,"a":1.0},
  "fogStart": 27.0, "fogEnd": 76.0,
  "ambientLight": {"r":0.17,"g":0.21,"b":0.27,"a":1.0},
  "reflectionIntensity": 0.35,
  "moonColor": {"r":0.55,"g":0.66,"b":0.95,"a":1.0},
  "moonIntensity": 1.15, "moonShadowStrength": 0.86,
  "moonPitch": 52.0, "moonYaw": -34.0
}
```

`Modules/Scene/SceneDesignTuning.cs` 读/写并 `ApplySettings` 到 `RenderSettings` 和 `RenderSettings.sun`；`WorldBuilder.SetupAtmosphere` 用它，`SceneDesignMode` 里每次修改实时 `ApplyLive()`（不重建地图、不改布局/碰撞/刷怪）。只影响氛围；布局、楼群、路灯等仍在 `WorldBuilder.cs` 内。

## 验证

```powershell
# 枪械微调
Emberline.exe -dev gunsmith-tune -gunsmith-tuner-selftest -shotDir Build\GunsmithTunerSelfTest -logFile Build\GunsmithTunerSelfTest\player.log
# 场景设计
Emberline.exe -dev scene -scene-selftest -shotDir Build\SceneDesignSelfTest -logFile Build\SceneDesignSelfTest\player.log
```

期望日志：`accessory=compensator parts=5 anchor=True root=True`、`hiddenPart=True listed=True`、`saveRoundtrip=True saved=True paths=2`、`tuning restored original files=True`；`[SceneDesignSelftest] ... fogStart=27 fogEnd=76 moon=1.15 loaded=...`。
