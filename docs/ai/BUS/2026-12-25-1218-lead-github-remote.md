---
from: lead
type: contract
affects: .git/config, AGENTS.md, README.md, docs/ai/INDEX.md, docs/ai/NEW_SESSION.md, docs/ai/MODULE_PLAN.md
verify: git remote -v shows origin; git ls-remote origin exit 0; push pending auth
---

## Summary

- 用户确认公开仓库：`https://github.com/cuakbli/GameDemo.git`（之前只给了主页）。
- 已设置 `origin` 为该 URL；`git ls-remote origin` 成功且无输出（远端当前为空）。
- 尝试了非交互 `git push -u origin main`，Git Credential Manager 提示需要在浏览器完成 GitHub 登录；避免挂起已停止该尝试。**push 尚未成功**，也没有写入任何密码/token。
- 已把仓库 URL 更新到 `AGENTS.md`、`README.md`、`docs/ai/INDEX.md`、`NEW_SESSION.md`、`MODULE_PLAN.md` 并提交（当前本地 main 领先 origin/尚未建 upstream）。
- 用户要推送时：在本机终端运行 `git -C "D:\Desktop\GameDemo\Demo_0.0.5" push -u origin main`，在浏览器完成 GitHub 登录授权（不要输入到聊天/仓库密码）。

## Pitfalls

- 不要用用户之前误发的登录密码；GitHub HTTPS push 需要 OAuth/credential manager 或 PAT。
- 仍不要提交 `Library/Build/snapshots/logs`；remote 为空，无需强推。
