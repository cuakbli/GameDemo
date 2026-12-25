# 模块化 / 多窗口协作规则（现行）

> 不是教程。这里只定义边界、共享文件和切换协议。

## 1. 形式

- 一个 Unity 工程、一个 exe；模块通过启动参数进入（`-dev ...`），不开分 exe、不拆工程。
- **模块表面 = 用户能看见/操作/改写的部分**（游戏 UI、调参平台、`Tuning/*.json`、构建产物）。内部目录/类可以随任务调整，用户不审批内部实现。
- 模块内部文件只做 AI-to-AI 工作记忆：入口、契约、schema、不变量、测试、已知坑。**不写教程、科普、历史争论。** 术语问答留在对话记录。
- 当前模块：`Gunsmith`、`Scene`。`Core`、`Gameplay`、`Art`、`UI` 是共享区，改动需查 BUS 并回归受影响模块。

## 2. 归属

- `Assets/Scripts/Modules/Gunsmith/` → Gunsmith 模块；`Assets/Scripts/Modules/Scene/` → Scene 模块；各自另有 `README.md`。
- 共享写入点（要改先在 `docs/ai/BUS/` 写 `contract` 消息）：
  - `Core/GameBootstrap.cs`：组件组装、`-dev` 分支、`Tuning` 读取、模块开关。
  - `Art/CharacterFactory.cs`：角色/玩家枪模（当前 Gunsmith 的 01 款接入点）、`AlignGameplayWeaponMarkers`。
  - `Art/FxManager.cs`、`UI/GameHud.cs`、`UI/UiKit.cs`、`Gameplay/*`：战斗/反馈共享，Gunsmith/Scene 不直接改。
- 模块可以读共享契约，不应直接写另一个模块目录。跨模块业务通过 `GunsmithService` / `WeaponController` / `GameManager` / `SceneDesignTuning` 等公开入口或新增小接口。

## 3. 运行接线

- `Core/GameBootstrap.AfterSceneLoad`：先 `Art.Init` → 环境 `WorldBuilder.Build` + `EnvironmentCombiner.Combine` → 管理器/相机/玩家/武器 → `weapons.Setup` → `GunsmithService.Initialize()` → HUD → `-dev` 分支：
  - `gunsmith` → `GunsmithDevMode.Open`
  - `gunsmith-tune` → `GunsmithDevMode.OpenTuner`（附加 `-gunsmith-tuner`）
  - `scene` → `SceneDesignMode.Open`
- 场景当前仍由 `WorldBuilder` 在启动时整张生成；`SceneDesignMode` 仅调氛围/主光，不重建地图。
- 枪匠和场景的 tuning 数据都由各自模块的 static 类懒加载；首次访问发生在 boot，读 `Build/Windows/Tuning/*.json`。

## 4. 多模块切换协议

1. 切走前：模块可构建/自测通过；在 BUS 写一条 `handoff` 消息（当前状态 + 下一步 + 任何未提交/没写的改动）。
2. 新话题开新窗口：只读 `AGENTS.md` → `docs/ai/INDEX.md` → 目标模块 README → 相关 BUS。不要把上一模块聊天记录带进来。
3. 回来后：读模块 README + 现行 `Tuning/*.json` + BUS，不重读历史。
4. 共享文件如有变化，由改动者写 BUS `contract` 消息并标 `affects`；其他模块在自己任务开始时先检查。
5. Git 已安装并初始化在 `Demo_0.0.5`（`main`，origin `https://github.com/cuakbli/GameDemo.git`；用户 GitHub `https://github.com/cuakbli`）。切换/大改前 `git status` + commit；首次 push 待 GitHub 登录授权。pre-git 的 `snapshots/*.zip` 只是旧备份，不删。不要把密码/Token 写进仓库。

## 5. BUS（append-only 黑板书）

- 目录：`docs/ai/BUS/`；协议见 `docs/ai/BUS/README.md`。
- 每条新消息一个文件，不改旧消息；文件名 `YYYY-MM-DD-HHMM-<from>-<topic>.md`。这是黑板/事件日志，不是 pub-sub 服务，也不是完整历史。
- 消息字段：`from`、`type`（note/contract/bug/handoff）、`affects`（文件/模块）、`summary`、`pitfalls`、`verify`。
- 读法：按文件名倒序看最近 5–10 条，筛 `affects` 与你将改文件有交集的消息。

## 6. 当前边界债（已知，下一步）

- `WorldBuilder` 仍有大量场景设计常量（布局坐标、楼群、灯、材质、雾等）留在 57KB 文件；当前只外置了雾/环境光/月光。继续外置前先在 Scene README/BUS 记录 schema。
- `CharacterFactory` 里仍保留旧原版 BuildWeapon 大段 fallback；`UseTunedGameplayModels=true` 时不会用，不要无意切回。
- `Gunsmith` 与 `Scene` 都在 `GameBootstrap` 有自己的启动分支；新增模块按同形式加 `-dev <name>` 并在本文件/INDEX 登记。
- 没有单元测试项目；验证靠自测模式 + 日志/截图 + Showcase。改了共享行为至少跑相关自测。
