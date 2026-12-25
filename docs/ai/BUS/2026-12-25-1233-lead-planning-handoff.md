---
from: lead
type: handoff
affects: AGENTS.md, docs/ai/GIT_WORKFLOW.md, docs/ai/ROADMAP.md, docs/ai/INDEX.md, docs/ai/NEW_SESSION.md, docs/ai/BUS/README.md
verify: git status clean; pushed to origin/main
---

## Summary

- 规划窗口（lead）开始负责全局优先级/模块路由/共享契约协调；`docs/ai/ROADMAP.md` 是队列的单一入口。
- 已补全 Git 工作流：`docs/ai/GIT_WORKFLOW.md`（开工 pull、验收、commit 格式、push、禁止 force/amend、代理排障、回滚与用户数据保护）；AGENTS/INDEX/NEW_SESSION/BUS README 已链接。
- 修正 `BUS/README.md` 的旧“remote 未设置”文字为 `origin/main` 已推送。
- **Scene 下一个默认切片**：把路灯/楼宇窗灯/霓虹的色板与亮度外置到 `Tuning/scene_design.json`，在 `-dev scene` 场景设计台加对应控件并实时预览；保持旧默认观感，不碰布局/碰撞/FlowField/敌人/武器，不动 Gunsmith 或用户 JSON。若用户另有指定，以用户为准。
- 新 Scene 窗口只读：`AGENTS.md` → `docs/ai/INDEX.md` → `Modules/Scene/README.md` → `docs/ai/ROADMAP.md` → `docs/ai/GIT_WORKFLOW.md` → 相关 BUS；不要通读全仓库/旧快照。

## Pitfalls

- 开工前 `git pull --ff-only origin main`；多窗口不能同时改共享文件，动前在 BUS 说。
- 当前 Git 使用 repo-local 代理；push 连不上看 GIT_WORKFLOW 的代理节，不要改系统设置/不要使用密码。
