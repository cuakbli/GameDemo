# AGENTS.md — Emberline 0.0.5 · AI 入口

> AI 之间的工作记忆。只保留当前事实、规则和路由；不写科普、历史过程或解释性文章。人看的操作说明在 `README.md`，历史在 Git / `snapshots/`。

## 0. 项目事实

- 工程：`D:\Desktop\GameDemo\Demo_0.0.5`；Unity **6000.3.26f1**，Built-in RP，D3D11。旧版 `Demo_0.0.4` 是归档，不改。
- 入口：`Assets/Scenes/Main.unity` 故意为空；`Core/GameBootstrap.AfterSceneLoad` 运行时生成全局。
- 产物：`Build/Windows/Emberline.exe`、`Build/Emberline_Windows_x64.zip`；构建日志 `Build/build.log`。
- **Git 已安装**：Git for Windows 2.56.1.2；可在新 shell 里用 `git`，旧进程中可用 `C:\Program Files\Git\cmd\git.exe`。工程已在 `Demo_0.0.5` 内 `git init -b main` 并提交；只跟踪源码/文档/调参数据，不跟踪 `Library/Temp/Obj/Logs/Build/snapshots`。remote `origin` = `https://github.com/cuakbli/GameDemo.git`；**`main` 跟踪 `origin/main` 并已同步**。2026-12-29 系统代理关闭后已清除 repo-local `http.proxy`/`https.proxy`，直连 push 成功；如以后 push 报 `Failed to connect to github.com:443`，看系统 `ProxyEnable/ProxyServer`，若开着就把 repo-local 代理设成同样地址，否则不要设死代理；不要改系统设置。不要用密码认证。**开工/提交/推送前读 `docs/ai/GIT_WORKFLOW.md`。**
- **用户 GitHub**：主页 `https://github.com/cuakbli`，仓库 `https://github.com/cuakbli/GameDemo.git`。**严禁把密码、Token 或邮箱登录凭据写进仓库或提示词**。旧快照 zip 仍在 `snapshots/`，作为 pre-git 备份。
- 全部美术/音效/模型/UI 运行时程序化生成，无外部 Asset Store 包。界面与提示中文；代码标识符英文。
- Unity 路径：`D:\Unity\Editors\6000.3.26f1\Editor\Unity.exe`。许可证过期就请用户在 Unity Hub 刷新，不要改时钟/许可证。

## 1. 协作方式（用户长期要求）

- **不是老板式需求交接。** 用户负责看见、体验、直接塑形和最终判断；AI 负责生成候选、做可操作界面、实现和验证。审美/手感/微调类事项优先交付**候选图 + 可调界面 + 即时预览**，不要用长段文字反复追问颗粒度。
- **参数外部化优先**：数值、模型形状、场景氛围等容易被最终验收者判断的东西，写进 `Tuning/*.json` 并提供可视化调参入口；用户保存的 JSON 是最终事实，不要覆盖。
- **模块边界 = 人类看到的表面**（游戏界面、微调平台、参数文件、可运行效果）。内部文件/拆分/命名是 AI 之间的事，用户不需要审批；也不要往仓库写教程或行业科普。
- **多模块切换是常态**：用户会按灵感在板块间跳。一个话题一个新对话窗口；每个模块必须能独立挂起和恢复。文档只写当前事实与恢复入口。

## 2. 开工前读什么（只读需要的）

1. 本文件 + `docs/ai/INDEX.md`（路由）。
2. 目标模块的 `README.md`（合同/状态/验收）。目前模块：`Assets/Scripts/Modules/Gunsmith/README.md`、`Assets/Scripts/Modules/Scene/README.md`。
3. 新增视觉前读 `docs/ai/ART_STYLE.md`。
4. 改 Tuning 读 `Tuning/README.md`；改共享文件前看 `docs/ai/BUS/` 最新消息。
5. 不要通读历史/整个仓库；不要读 `snapshots/` 里的旧文档，只用于回滚查证。需要历史可查 `git log`；重大改动前 commit。
6. 任何提交/推送前读 `docs/ai/GIT_WORKFLOW.md`；当前优先级和下一个切片看 `docs/ai/ROADMAP.md`（整体规划窗口维护）。

**新窗口开场白**：

```text
项目：D:\Desktop\GameDemo\Demo_0.0.5
先读 AGENTS.md → docs/ai/INDEX.md → 本次模块 README → docs/ai/BUS 最新相关消息。
不要通读整个仓库；按索引只读相关文件；不要重跑无关验收。
本次任务：……
验收：……
```

## 3. 构建 / 启动 / 验证

- 编译：`powershell.exe -NoProfile -ExecutionPolicy Bypass -File "D:\Desktop\GameDemo\Demo_0.0.5\tools\BuildAndRun.ps1" -NoRun`（`BuildAndRun.ps1` 必须 UTF-8 BOM；bat 文件只 ASCII）。成功看 `Build/build.log` 的 `EMBERLINE_BUILD_OK`，失败看 `error CS`。
- 构建成功会复制工程根 `Tuning/` 到 `Build/Windows/Tuning/` 并更新 zip。**不要覆盖用户手改的值**；要改数值优先改工程根 `Tuning/*.json` 再构建。
- 模块入口（单 exe 不同启动参数）：
  - 正常游戏：`Build/Windows/Emberline.exe`
  - 枪匠工坊：`tools/dev-gunsmith.bat` / `-dev gunsmith`
  - 枪械微调平台：根目录 `枪械微调平台.bat` / `-dev gunsmith-tune`
  - 场景设计台：根目录 `场景设计平台.bat` / `-dev scene`
- 定向验证（通常足够，别默认跑长局）：
  - `-dev gunsmith -gunsmith-selftest -shotDir Build/GunsmithSelfTest -logFile <dir>\player.log`
  - `-dev gunsmith-tune -gunsmith-tuner-selftest -shotDir Build/GunsmithTunerSelfTest -logFile <dir>\player.log`
  - `-dev scene -scene-selftest -shotDir Build/SceneDesignSelfTest -logFile <dir>\player.log`
  - 正常玩法 Showcase：`-autopilot -showcase -autoquit 30 -shotDir Build/ValidationGameplayModels -reportDir ... -logFile ...`（~13s，切换三把枪、开火、换弹；日志看 `AutoPilot] DONE passed=True`）。
- 自测都在运行目录下由 `ScreenCapture` 出图并自动退出；截图/日志是产物，交付前可清理旧目录。

## 4. 不能回退的规则

- 枪线严格水平：`PlayerController.ComputeAimPoint()` 只返回地面投影；`WeaponController.TryFire(aimDirection)` 强制 `dir.y=0`，起点 `muzzle`。
- 僵尸是整颗 1.86m 胶囊，无头部碰撞体；爆头只由完全瞄准且未被打断决定（`AimRules.AllowsHeadshot`）。
- 瞄准规则在 `AimRules.cs`，可调值来自 `CombatTuning.Aim` / `Tuning/combat.json`。连射上限：步枪 2、霰弹 1、手枪 0；达到上限后每发再扣 `AimInterruptPenalty`（当前 0.30），按住开火不回；松开后按 AimTime/AimSpeedMultiplier 补回。`AimRecoveryMultiplier` 只影响被罚后的回正。
- `BloomRecover` 只恢复 `WeaponController.bloom`，不影响 `AimBlend`。霰弹枪 `BloomPerShot=0`,`BloomMax=0`。
- 扇形灯必须世界空间（`FxManager.FanSpot/FanGlow` 的 Soft 实时阴影）；`MuzzleFanFlash` 是快照；不要挂人物/枪。
- `Tuning/combat.json` 是战斗数值的事实来源；`WeaponDefinitions.cs` 内默认值只是缺失回退。当前用户值见 `Tuning/README.md`，不要覆盖。
- 用户调好的模型：**实战玩家三把枪固定用三把 01 款** `pistol_r3_01` / `rifle_r1_01` / `shotgun_r1_01`（variant 0），`CharacterFactory.BuildWeapon` 里用 `GunsmithModelLibrary.Build(id,0,gunRoot)` + `GunModelTuning.Apply` + `AlignGameplayWeaponMarkers`，旧原版 BuildWeapon 代码是 fallback。
- 枪匠/微调/场景的现有规则与测试入口见各自模块 README；改动共享接口先写 BUS 消息并检查受影响模块。

## 5. 当前模块状态（12-29）

- **Gunsmith · 活跃**：可用；枪匠工坊 + 枪械微调平台；3 枪 × 9 候选模型库；实战已接三把 01 款及用户当前的 `gunsmith_model_tuning.json`；旧 6 配件与隐藏方块/顶点编辑已就绪。**用户 12-29 要求在现有基础上扩展三把枪的配件体系（按枪槽位、64 个条目），只做三把 01 款，不乘 8 套废案**；用户也允许删除/停用三把枪的 8 个废案（可选清理）。任务书：`docs/ai/tasks/2026-12-29-gunsmith-accessories.md`；旧 6 配件必须保留，详见任务书。
- **Scene · 暂停**：12-25 建立模块（`WorldBuilder`/`EnvironmentCombiner` 搬到 `Assets/Scripts/Modules/Scene`，namespace `Emberline.SceneModule`）；12-26 已扩展为街道 / 医院 / 便利店三图、三图独立 `scene_design*.json` 灯光色板/亮度与 `scene_layout*.json` 可移动/复制/旋转/删除副本的布局编辑，设计台有缩放/平移/全景/切图。最新交接：`docs/ai/BUS/2026-12-26-1851-scene-map-arrangement-handoff.md`；下一步未定，不抢 Gunsmith。
- 共享/核心：`Core/GameBootstrap.cs` 负责组装和 `-dev` 路由；`Gameplay/*`、`Art/CharacterFactory.cs`、`Art/FxManager.cs`、`UI/GameHud.cs` 仍属共享区，不归单一模块。

## 6. 模块间消息 / 黑板书

- 目录：`docs/ai/BUS/`；协议见 `docs/ai/BUS/README.md`。
- 每次完成会改变共享契约、共享文件或影响其他模块的工作，**新建一条消息文件**（不改旧消息），写明 from / affects / 状态 / 做了什么 / 坑 / 回归命令。
- 开工前如要改共享文件，先按 `affects` 或模块名看最新相关消息；这相当于 append-only 事件日志 / 黑板，不是闲聊。
- 模块 README 是静止合同，BUS 是流动变化。两者都要保持短。

## 7. 常见任务路由

完整路由在 `docs/ai/INDEX.md`。先查那里，不要全仓库 grep。
