# Scene 模块（0.0.5 · AI 合同）

状态：**可用 / 进行中**。12-25 从共享 Art/Core 中抽出场景生成文件，并外置「氛围与主光」及「路灯 / 楼宇窗灯 / 霓虹色板与亮度」。人类表面：`场景设计平台.bat` / `tools/dev-scene.bat` / `-dev scene`。

## 入口

- `Emberline.exe -dev scene`（或 `场景设计平台.bat`）：主相机切到固定俯视街区视角，左侧叠加设计台；打开默认在「灯光」页。
- 自测：`-dev scene -scene-selftest -shotDir Build\SceneDesignSelfTest -logFile ...`；播放默认截图 `scene_design_01.png`、临时内存改灯截图 `scene_design_02_live.png`，日志 `[SceneDesignSelftest] ...`，自动退出。

## 平台表面（用户会用）

- 标题「场景设计台」；左侧实时调、右侧实时街区预览；全景来自已生成的同一个 `Environment` 根，不另建副本。
- 页签「氛围 / ATMOSPHERE」可调：
  - 浓雾颜色（hex）、雾起始距离、雾结束距离；
  - 环境光颜色（hex）、反射强度；
  - 月光颜色（hex）、月光强度、阴影强度、月光俯角、月光偏航。
- 页签「灯光 / LIGHTING」可调：
  - 路灯：暖色、冷色（hex）与统一亮度倍率 `lampBrightness`；
  - 楼宇窗灯：暖色、青色、粉色（hex）与统一亮度倍率 `windowBrightness`；
  - 霓虹：粉色、青色、琥珀色（hex）与统一亮度倍率 `neonBrightness`。
- 颜色写成 `#RRGGBB`，合法即按 8-bit 量化实时生效；亮度/距离滑块右侧数字框可直接输入（`DrawNumberField`：回车/失焦/点别处提交）。亮度范围 `0..4`、默认 `1`。
- 按钮：`保存并应用` → `SceneDesignTuning.Save()`（写全部新旧字段）；`重新载入`（丢弃未保存）；`重置默认`；`ESC` 返回主菜单并恢复相机/HUD。
- 修改只调用 `SceneDesignTuning.ApplyLive()`：更新 `RenderSettings`/`RenderSettings.sun`，并就地更新绑定的共享材质、`Light.color/intensity` 与 `FlickerLight.baseIntensity`；**不重建地图、不改碰撞/刷怪/布局**。共享材质也供 `EnvironmentCombiner` 合批网格引用，所以合批后的灯仍实时变。
- 保存后写 `Build/Windows/Tuning/scene_design.json` 与工程根 `Tuning/scene_design.json`；重启或重新构建后保留。

## 文件与边界

- `WorldBuilder.cs`（从 `Assets/Scripts/Art/` 移来，原 .meta 保留）：生成地面/街道/围栏/掩体/废车/集装箱/路灯/远景楼群/飘灰/出生点，登记 `FlowField`，暴露 `SpawnPoints`、`FireBarrelPosition`、`DynamicRoot`。`Build` 开头 `SceneLightingPalette.BeginBuild()`；路灯、窗灯、霓虹的发光材质/光斑/点光改走 `SceneLightingPalette.Lit/Unlit/PointLight`。布局坐标、碰撞、点光位置、旧强度基数和闪烁参数不改；售货亭室内暖光、车灯、火焰/余烬、信号锥仍未外置。
- `EnvironmentCombiner.cs`：静态几何按材质合批，`GameBootstrap` 调 `Combine`，当前返回 933（53 组 / 53 个合批网格）。
- `SceneDesignTuning.cs`：`SceneDesign` 数据含原 10 个氛围字段 + 11 个灯光字段（`lampWarmColor`/`lampCoolColor`/`lampBrightness`、`windowWarmColor`/`windowCyanColor`/`windowPinkColor`/`windowBrightness`、`neonPinkColor`/`neonCyanColor`/`neonAmberColor`/`neonBrightness`）；`Current` 懒加载、`KnownPaths` 双路径、`Reload/Save/ResetDefaults`、`ApplySettings(SceneDesign,Light)` / `ApplyLive()`、`PaletteColor/PaletteBrightness`。旧 JSON 缺新字段用原观感默认值，已有值不重置。范围夹紧：原氛围范围不变；色板 RGB 0..1、alpha=1，三组亮度 0..4。默认色板取旧色分量的上界并按 hex 存（`#FFAD66/#80CCFF`、`#FF8533/#40CCE6/#FF338C`、`#FF599E/#4DD9FF/#FF8C33`）。
- `SceneLightingPalette.cs`：`SceneLightColor` 枚举 8 个通道 + 绑定运行表（当前 **9 个 Lit 材质、2 个 Unlit 路灯光斑、10 盏 PointLight**）。`Lit/Unlit/PointLight` 创建或取得共享材质/灯、登记绑定并立即应用；旧硬编码色存为基准，按「当前色板 / 默认色板」相对派生，默认值下与旧模式逐通道一致。`Apply(SceneDesign)` 改 `_Color`/`_EmissionColor`、透明光斑 `_Color` alpha、灯颜色/强度与 Flicker 基准；不创建/销毁对象，不改网格。
- `SceneDesignMode.cs`：`Open(gm,hud,args)`；保存/恢复主相机 transform 与 FOV、禁用/恢复 `CameraController`、禁用/恢复 `GameHud`；`OnGUI` 两页签设计台；`SelfTestRoutine`。颜色输入框用 `ref` 草稿，重载/重置会刷新。
- 命名空间：**`Emberline.SceneModule`**（不是 `Emberline.Scene`：会和 `UnityEngine.SceneManagement.Scene` 类型名冲突）。`Core/GameBootstrap.cs` 有 `using Emberline.SceneModule;`；`GameBootstrap` 中 `WorldBuilder`、`EnvironmentCombiner` 原引用无需改类名。`PostFx` 仍留 `Core/`，暂属共享后处理。

## 接入

`Core/GameBootstrap.cs` 启动时仍是 `WorldBuilder.Build(envRoot,flow)` → `EnvironmentCombiner.Combine(envRoot)` → `FxManager.Init(envRoot)`；`-dev scene` 分支在 boot 尾部 `SceneDesignMode.Open(gm,hud,args)`。场景氛围默认值来自 `Tuning/scene_design.json`（与旧 `SetupAtmosphere` 一致：雾色 #090F13、27→76、环境光 #2B3645、反射 .35、月光 #8CA8F2、1.15、阴影 .86、俯角52、偏航-34）。`WorldBuilder.SetupAtmosphere` 只创建 `Moonlight`、设 shadow bias，然后 `SceneDesignTuning.ApplySettings`；灯由 `WorldBuilder` 创建时从同一 `SceneDesign` 取色板。`GameBootstrap` boot 日志仍带 `merged=...`，别拿掉。

## 当前范围 / 待继续

- 已外置：氛围/主光、路灯（暖/冷 + 亮度）、楼宇窗灯（三色 + 亮度）、霓虹（三色 + 亮度）。
- 未外置：布局/掩体/楼群坐标、路灯与霓虹的逐灯位置/数量/闪烁参数、PostFx 参数、售货亭室内暖光/车灯/火焰/信号锥配色、敌人/波次出生布局。继续外置前先在 `Tuning/README.md` + 本卡登记 schema，并给平台加控件。
- 无碰撞/寻路改动：`EnvironmentCombiner` 只合批视觉 MeshRenderer，collider 独立物体不动；`SpawnPoints`/`DynamicRoot` 仍由 `WorldBuilder` 产出。

## 验证（当前）

- `BuildAndRun.ps1 -NoRun` → `EMBERLINE_BUILD_OK`，无 `error CS`。
- `-dev scene -scene-selftest` → 日志 `[SceneDesign] opened. tuning=...Build\Windows\Tuning\scene_design.json`、`[SceneDesignSelftest] ... bindings=9/2/10 loaded=...`（默认色板应显示 #FFAD66/#80CCFF/#FF8533/#40CCE6/#FF338C/#FF599E/#4DD9FF/#FF8C33，三个亮度=1）、`livePreview litChanged=True lightChanged=True ...`、`restore lit=True light=True persisted=False`；截图 `scene_design_01.png`（默认灯光页）与 `scene_design_02_live.png`（仅内存临时改色/亮度，随后恢复，不写 JSON）。提交的预览对照：`docs/scene/scene_design_preview.png`、`docs/scene/scene_design_live_preview.png`。
- 正常 `-autopilot -showcase -autoquit 30` → `DONE passed=True errors=0`（场景/玩法没有回归；三枪仍走 Gunsmith 01 款）。

## 文件

- `WorldBuilder.cs`、`EnvironmentCombiner.cs`、`SceneDesignTuning.cs`、`SceneLightingPalette.cs`、`SceneDesignMode.cs`、`README.md`
