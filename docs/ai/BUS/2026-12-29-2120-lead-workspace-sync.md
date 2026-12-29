---
from: lead
type: note
affects: AGENTS.md, docs/ai/GIT_WORKFLOW.md
verify: origin/main = 72c5a19 (then this docs commit); git branch -vv shows [origin/main]; user Tuning dirty remains untouched
---

## Summary

- 用户 12-29 切回 Gunsmith；规划窗口已同步 Scene 12-26 后状态到 `AGENTS.md §5`、`INDEX`、`NEW_SESSION`、`ROADMAP`，并登记 Gunsmith 新配件任务：`docs/ai/tasks/2026-12-29-gunsmith-accessories.md`。
- `72c5a19 docs(planning): queue Gunsmith accessory expansion` 已连同 Scene 的 `1d6d5e6 feat(scene): enrich street vehicles and tidy saved layouts` 推送到 `origin/main`。此前本地未推的 Scene 提交现已同步。
- 网络：12-29 Windows 系统代理关闭（`ProxyEnable=0`）；repo-local `http.proxy`/`https.proxy` 已清除并直连推送成功。不要固定认为 10810 可用；按 `GIT_WORKFLOW.md` 的连接/代理节检查当前 `ProxyEnable/ProxyServer` 再设 repo-local（不要改系统设置）。
- **用户 6 个 Tuning JSON 仍未提交且未被触碰**（`gunsmith_model_tuning.json`、3 个 `scene_design*.json`、`scene_layout*.json` 等）；新的 Gunsmith 窗口不要 reset/stash/checkout/覆盖，也不要 `git add -A`。

## Pitfalls

- 当前 `git status` 仍有 6 个 `M Tuning/*.json`；这是预期的用户数据，不是要清理的脏区。
- 不要把 Scene 的提交回退；不要在代理关闭时保留死代理 local config。
