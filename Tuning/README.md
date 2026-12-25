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

## `scene_design*.json`

场景氛围/主光、路灯/窗灯/霓虹色板与亮度；由**场景设计台**（`场景设计平台.bat` / `-dev scene`）编辑。三张地图各自独立读写：

| 地图 | 文件 |
|---|---|
| 街道（默认） | `Tuning/scene_design.json` |
| 医院 | `Tuning/scene_design_hospital.json` |
| 便利店 | `Tuning/scene_design_store.json` |

```json
{
  "fogColor": {"r":0.035,"g":0.06,"b":0.075,"a":1.0},
  "fogStart": 27.0, "fogEnd": 76.0,
  "ambientLight": {"r":0.17,"g":0.21,"b":0.27,"a":1.0},
  "reflectionIntensity": 0.35,
  "moonColor": {"r":0.55,"g":0.66,"b":0.95,"a":1.0},
  "moonIntensity": 1.15, "moonShadowStrength": 0.86,
  "moonPitch": 52.0, "moonYaw": -34.0,
  "lampWarmColor": {"r":1.0,"g":0.6784314,"b":0.4,"a":1.0},
  "lampCoolColor": {"r":0.5019608,"g":0.8,"b":1.0,"a":1.0},
  "lampBrightness": 1.0,
  "windowWarmColor": {"r":1.0,"g":0.52156866,"b":0.2,"a":1.0},
  "windowCyanColor": {"r":0.2509804,"g":0.8,"b":0.9019608,"a":1.0},
  "windowPinkColor": {"r":1.0,"g":0.2,"b":0.54901963,"a":1.0},
  "windowBrightness": 1.0,
  "neonPinkColor": {"r":1.0,"g":0.34901962,"b":0.61960787,"a":1.0},
  "neonCyanColor": {"r":0.3019608,"g":0.8509804,"b":1.0,"a":1.0},
  "neonAmberColor": {"r":1.0,"g":0.54901963,"b":0.2,"a":1.0},
  "neonBrightness": 1.0
}
```

- 原 10 个氛围/主光字段含义不变；新增 11 个灯光字段可缺省，缺省按旧观感默认值，已有值不被重置。
- 色板（十六进制便于人看，JSON 存 0..1 RGB）：
  - 路灯：暖色 `#FFAD66`、冷色 `#80CCFF`、亮度倍率 `lampBrightness`；作用于灯罩发光、路灯点光、灯下光斑。
  - 楼宇窗灯：暖色 `#FF8533`、青色 `#40CCE6`、粉色 `#FF338C`、亮度倍率 `windowBrightness`；作用于亮窗材质（含楼顶天线灯）。
  - 霓虹：粉 `#FF599E`、青 `#4DD9FF`、琥珀 `#FF8C33`、亮度倍率 `neonBrightness`；作用于售货亭霓虹、楼体霓虹条与三盏场地边缘霓虹点光。
- 亮度是 `0..4` 倍率（默认 `1.0`），统一乘该组发光强度、点光强度（含闪烁基准）与路灯透明光斑；默认色/倍率下各材质与旧常量一致。售货亭室内暖光、车灯、火焰/余烬、信号锥不在这三组内。
- 新地图也复用这三组：医院的冷光顶灯/招牌十字/监护仪/药柜玻璃用 `lampCoolColor` + `lampBrightness`；便利店冷光顶灯/冷柜/收银屏用路灯冷色组，收银台暖光用路灯暖色组，「24H」招牌/霓虹边用霓虹三色 + `neonBrightness`。街道原有灯与窗灯用法不变。
- `Modules/Scene/SceneDesignTuning.cs` 读写当前地图对应文件并 `ApplySettings` 到 `RenderSettings`/`RenderSettings.sun`；`SceneLightingPalette.cs` 在 `WorldBuilder` 创建时绑定共享材质、点光与 `FlickerLight.baseIntensity`。`SceneDesignMode` 的「灯光」页调整后每次 `ApplyLive()` 就地更新（不重建地图、不改布局/碰撞/刷怪）；保存只写当前地图文件到 Build + 工程根双路径，重新载入/重置默认也覆盖该文件全部 21 个字段。设计台切换地图时若当前有未保存修改，会弹出「保存并切换 / 放弃并切换 / 取消」。
- 三张图互不覆盖：改街道只影响 `scene_design.json`，改医院只影响 `scene_design_hospital.json`，改便利店只影响 `scene_design_store.json`。旧版只有街道单文件时仍可读；新地图缺文件时用代码默认值。

## 验证

```powershell
# 枪械微调
Emberline.exe -dev gunsmith-tune -gunsmith-tuner-selftest -shotDir Build\GunsmithTunerSelfTest -logFile Build\GunsmithTunerSelfTest\player.log
# 场景设计
Emberline.exe -dev scene -scene-selftest -shotDir Build\SceneDesignSelfTest -logFile Build\SceneDesignSelfTest\player.log
```

期望日志：`accessory=compensator parts=5 anchor=True root=True`、`hiddenPart=True listed=True`、`saveRoundtrip=True saved=True paths=2`、`tuning restored original files=True`；`[SceneDesignSelftest] ... fogStart=27 fogEnd=76 moon=1.15 ... bindings=9/2/10 map=street loaded=...scene_design.json`，`livePreview litChanged=True lightChanged=True`、`restore lit=True light=True persisted=False`，以及 `maps hospital=True store=True restored=True original=street`（Scene 自测只在内存中改值并恢复，不写 JSON；切图会分别载入三张图的 tuning 并各截一张图）。
