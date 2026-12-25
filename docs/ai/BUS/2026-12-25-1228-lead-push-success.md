---
from: lead
type: contract
affects: .git/config, AGENTS.md, README.md, docs/ai/INDEX.md, docs/ai/NEW_SESSION.md, docs/ai/MODULE_PLAN.md
verify: git branch -vv -> main d425c03 [origin/main]; git ls-remote origin -> refs/heads/main d425c038...
---

## Summary

- **首次 push 已成功**：`origin/main` 在 `d425c03`（本轮文档提交后会再前进一个 docs commit）；`main` 已跟踪 `origin/main`。
- 原因是 Git for Windows 之前没走 Windows 系统代理，报 `Failed to connect to github.com:443`；不是授权失败。已设置 repo-local `http.proxy` / `https.proxy` = `http://127.0.0.1:10810`（与当前 Windows Internet Settings 的 ProxyServer 一致），随后 Git 使用已经存在的凭据管理器授权直接推送成功。
- 已更新 `AGENTS.md` / `README.md` / `docs/ai/INDEX.md` / `NEW_SESSION.md` / `MODULE_PLAN.md` 中“push 待授权”的旧状态。
- 下次如代理端口改变：查 `HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings` 的 `ProxyServer`，更新 repo-local `http.proxy`/`https.proxy`；不要改系统代理，不要把 token 写进文件。

## Pitfalls

- 先前的 `2026-12-25-1218-lead-github-remote.md` 说“首次 push 待授权”是当时状态；以本条为准。
- 当前 Git 不需交互登录；日常 `git push` 可直接跑（repo-local 代理已配置）。
- 仍不要 force push；GitHub 上没有分支保护要求。
