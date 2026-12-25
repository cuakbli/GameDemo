# 新窗口开场（AI-to-AI）

1. 工作目录：`D:\Desktop\GameDemo\Demo_0.0.5`。
2. 只读入口：`AGENTS.md` → `docs/ai/INDEX.md` → 目标模块 README → `docs/ai/ROADMAP.md` → `docs/ai/GIT_WORKFLOW.md` → 相关 BUS 最新消息 → 相关源码。
3. 不要默认读整个仓库、旧版 README/HANDOFF 或 `snapshots/`；不要重跑无关验收。
4. 改共享文件前先看 `docs/ai/BUS/` 中 `affects` 相关的最新消息；完成后新写一条 BUS 消息。
5. 开工先 `git status --short --branch`；若干净，`git pull --ff-only origin main`；完成验收后 commit + push，确认 `main...origin/main` 不领先。

## 当前模块状态（一句话）

- **Gunsmith**：可用、暂停待用户微调。平台 `枪械微调平台.bat` / `-dev gunsmith-tune`；实战玩家三把枪已用 `pistol_r3_01` / `rifle_r1_01` / `shotgun_r1_01` + 用户 JSON；六配件与隐藏方块已进平台。
- **Scene**：可用（氛围与主光；布局/建模尚未继续外置）。`场景设计平台.bat` / `-dev scene`；场景源码已搬到 `Modules/Scene`（namespace `Emberline.SceneModule`）。

## 多模块切换

- 切换前：当前模块已构建通过并 `git commit`（工程已安装并初始化 Git；`git status` 应干净；origin `https://github.com/cuakbli/GameDemo.git`，main 已推送并设置 upstream）。新任务新建一个对话窗口。
- 回来时：读该模块 README + 当前 JSON，不需要旧聊天记录。
