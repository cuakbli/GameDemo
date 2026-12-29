# Git / 多窗口工作流（现行）

> 所有对话窗口共用 `D:\Desktop\GameDemo\Demo_0.0.5` 的同一个工作区、同一个 `main`。没有分支隔离，所以按下面的顺序做。

## 每次开工

1. `git status --short --branch`：
   - 如果脏区是用户保存的 `Tuning/*.json`（12-29 当前有 6 个：`gunsmith_model_tuning.json`、3 个 `scene_design*.json`、`scene_layout*.json` 等），这是已知的用户数据：**不要 reset/stash/checkout/覆盖，也不要 `git add -A` 把它们带进你的提交**；继续你的模块，只 `git add <你本次改的源码/文档文件>`。
   - 其它未知的未提交源码/文档改动：停，不要 stash/reset/覆盖；先问/写 BUS。
2. `git pull --ff-only origin main`：拉下其他窗口已推送的提交。分叉了不要 `merge/rebase/force` 擅自动共享历史，先停下协调。
3. 只读需要的：`AGENTS.md` → `docs/ai/INDEX.md` → 模块 README → `docs/ai/BUS` 最近相关消息 → 源码。
4. 一个窗口只负责一个模块的编辑；要动共享文件（`Core/GameBootstrap.cs`、`Art/CharacterFactory.cs` 等）先在 BUS 写 `contract` 消息，并在改动后再写 `note/handoff`。

## 提交前

- 编译：`powershell.exe -NoProfile -ExecutionPolicy Bypass -File "D:\Desktop\GameDemo\Demo_0.0.5\tools\BuildAndRun.ps1" -NoRun`，确认 `Build/build.log` 有 `EMBERLINE_BUILD_OK` 且无 `error CS`。
- 跑与你改动对应的最小验收（模块 README 有）；动了共享启动/输入/场景至少跑 `-autopilot -showcase`。
- 若有行为/契约/状态变化，更新模块 README，并在 `docs/ai/BUS/` 新建一条消息（不改旧消息，见 BUS/README）。
- 检查 `git status --short` 与 `git diff --stat`：不提交 `Build/`、`Library/`、`Temp/`、`Obj/`、`Logs/`、`snapshots/`、日志、IDE 文件或任何凭据。`.gitignore` 已覆盖这些，不要 `add -f`。
- **用户通过平台保存的 `Tuning/*.json` 是用户数据**：不要 revert/覆盖；如果它出现在 diff 里，确定是否该纳入这次提交并在消息里说明，拿不准先问。

## Commit / Push

- 提交前先看 `git diff`。提交信息：`type(scope): summary`；`type` = `feat/fix/docs/chore/test`；`scope` = `scene/gunsmith/core/docs`。例如 `feat(scene): expose lamp palette tuning`。
- 只提交本次任务相关文件；小步提交。不要 `commit --amend`、`rebase`、`reset --hard` 或 `push --force` 共享 `main`；不要回滚其他窗口的提交。
- 验收通过后默认执行 `git push`，确认 `git status -sb` 的 `main...origin/main` 没有 ahead。推不上时先报告，不要重写历史。
- 远端：`origin` = `https://github.com/cuakbli/GameDemo.git`；`main` 跟踪 `origin/main`；用户主页 `https://github.com/cuakbli`。**禁止把密码/Token/邮箱凭据写入任何文件或提示词。**

## 连接/代理（本机）

- Git for Windows 2.56.1.2；新 shell 里有 `git`，旧进程用 `C:\Program Files\Git\cmd\git.exe`。
- 2026-12-29：Windows 系统代理关闭（`ProxyEnable=0`），repo-local `http.proxy`/`https.proxy` 已清除，Git 直连 push 成功。不要假设固定代理端口一直有效。若 push/ls-remote 报 `Failed to connect to github.com:443`：看 `HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings` 的 `ProxyEnable`/`ProxyServer`；若系统代理开启，再把本仓库这两个 local config 设成该地址（或临时 `git -c http.proxy=... -c https.proxy=... push`），若代理关闭则清掉 local config 走直连。**不要修改系统代理设置**。不要用密码认证，Credential Manager 已授权。

## 回滚

- 已提交的：优先 `git revert <commit>`（保留历史），不要硬重置共享 main。
- 未提交的自己的改动可以丢弃前先确认；pre-git 的 `snapshots/2026-12-25_*.zip` 只是旧备份，不要删。
