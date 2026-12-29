# AI 路由索引

只按任务读需要的文件；不要全仓库扫描。入口：`AGENTS.md`。

| 任务 | 读什么 | 入口 / 产物 |
|---|---|---|
| 构建、运行、启动参数 | `AGENTS.md` §3、`tools/BuildAndRun.ps1` | `Build/Windows/Emberline.exe`、`Build/build.log` |
| 枪匠 / 枪械微调 | `Assets/Scripts/Modules/Gunsmith/README.md` | `枪械微调平台.bat`、`tools/dev-gunsmith.bat`、`Build/GunsmithTunerSelfTest` |
| 场景设计 | `Assets/Scripts/Modules/Scene/README.md` | `场景设计平台.bat`、`tools/dev-scene.bat`、`Build/SceneDesignSelfTest` |
| 美术 / 视觉新增 | `docs/ai/ART_STYLE.md` | `docs/gunsmith/*.png`、`docs/scene/scene_design_preview.png` |
| 参数 / 外置 JSON | `Tuning/README.md`、`docs/ai/TUNING_PLAN.md` | `Tuning/combat.json`、`gunsmith_model_tuning.json`、`scene_design.json` |
| 模块边界 / 共享文件 | `docs/ai/MODULE_PLAN.md`、`docs/ai/BUS/` | 新 BUS 消息写在 `docs/ai/BUS/` |
| 当前优先级 / 下一步切片 | `docs/ai/ROADMAP.md` | 整体规划窗口维护；Scene 下一个默认切片在这里 |
| 当前任务书（Gunsmith 配件扩展 12-29） | `docs/ai/tasks/2026-12-29-gunsmith-accessories.md` | 逐字需求、槽位差异、旧件兼容与验收 |
| Git 提交 / 拉取 / 推送 / 代理 | `docs/ai/GIT_WORKFLOW.md` | 所有窗口共用同一个 `main` 工作区 |
| 开局/新窗口 | `AGENTS.md` §2、`docs/ai/NEW_SESSION.md` | — |
| 历史/回滚 | 本工程已有 Git（`git log`）；pre-git 备份 `snapshots/*.zip` | origin `https://github.com/cuakbli/GameDemo.git`；main 已推送并跟踪 origin/main |

## 当前模块（12-29）

| 模块 | 状态 | 人类表面入口 | 内部主目录 |
|---|---|---|---|
| Gunsmith | **活跃：配件体系扩展（任务书 12-29）**；旧功能可用 | 主菜单枪匠工坊 / `枪械微调平台.bat` | `Assets/Scripts/Modules/Gunsmith/` |
| Scene | 可用（三图、灯光色板、布局编辑）；暂停 | `场景设计平台.bat` / `-dev scene` | `Assets/Scripts/Modules/Scene/` |

共享：`Core/`（启动、管理器、相机、后处理、Tuning 读取）、`Gameplay/`、`Art/`、`UI/`。

## 关键文件

- 入口：`Core/GameBootstrap.cs`（构建全局 + `-dev` 路由：gunsmith / gunsmith-tune / scene）
- 战斗数值：`Tuning/combat.json`（`Core/Tuning/CombatTuning.cs` 读取，`Gameplay/WeaponDefinitions.cs` 的 fallback 只在缺文件/坏文件时用）
- 枪模：`Modules/Gunsmith/GunsmithModelLibrary.cs`（当前 `BuildRound4`：P 第三轮、R/S 第一轮），`GunModelTuning.cs`（JSON 覆盖+顶点+隐藏），`GunsmithVisuals.cs`（配件），`GunsmithDevMode.cs`（工坊+微调平台）
- 实战枪模接入：`Art/CharacterFactory.cs` 的 `BuildWeapon` 顶部 `UseTunedGameplayModels`、`AlignGameplayWeaponMarkers`
- 场景：`Modules/Scene/README.md` 有完整文件表；三图 `WorldBuilder*.cs`、`SceneDesignTuning.cs` / `SceneLightingPalette.cs`、`SceneLayout*.cs`、`SceneMapSwitcher.cs`、`SceneDesignMode.cs`
- 共享 UI：`UI/UiKit.cs`、`UI/GameHud.cs`；角色/枪模型工厂：`Art/CharacterFactory.cs`；特效：`Art/FxManager.cs`

## 常用命令

```powershell
# 只编译
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "D:\Desktop\GameDemo\Demo_0.0.5\tools\BuildAndRun.ps1" -NoRun

# 定向自测（各自自动退出，截图在目录内）
Emberline.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -dev gunsmith-tune -gunsmith-tuner-selftest -shotDir Build\GunsmithTunerSelfTest -logFile Build\GunsmithTunerSelfTest\player.log
Emberline.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -dev gunsmith -gunsmith-selftest -shotDir Build\GunsmithSelfTest -logFile Build\GunsmithSelfTest\player.log
Emberline.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -dev scene -scene-selftest -shotDir Build\SceneDesignSelfTest -logFile Build\SceneDesignSelfTest\player.log
Emberline.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -autopilot -showcase -autoquit 30 -shotDir Build\ValidationGameplayModels -reportDir Build\ValidationGameplayModels -logFile Build\ValidationGameplayModels\player.log
```

## 文档规则（现行）

- `AGENTS.md` / 模块 README / 本索引是 AI-to-AI 的事实与合同，不写科普、教程、方案论证、历史过程。
- 用户看的只有实际模块表面（`README.md` 的快捷说明 + 程序/工具/JSON）。通用概念问题留在对话历史，不进仓库。
- 共享改动前的经验写入 `docs/ai/BUS/`（每条消息一个新文件），不修改别人写过的消息。
