---
from: lead
type: handoff
affects: docs/ai/tasks/2026-12-29-gunsmith-accessories.md, docs/ai/ROADMAP.md, AGENTS.md, docs/ai/INDEX.md, docs/ai/NEW_SESSION.md, docs/ai/GIT_WORKFLOW.md
verify: task brief exists; docs committed; user Tuning JSON untouched
---

## Summary

- 用户 12-29 将活跃模块切到 **Gunsmith**：在现有基础上扩展三把枪配件，逐字清单与约束见 `docs/ai/tasks/2026-12-29-gunsmith-accessories.md`。
- 规格：64 个枪×配件条目（手枪18/步枪26/霰弹20）；槽位按枪不同（手枪有握把/枪身；步枪/霰弹有侧托/侧挂/下挂等）；括号只是工作说明，不进游戏文本；“已有则保留”包括旧 6 配件、旧 ID/数值/调参，尤其旧 `stabilizer`/`breacher`。
- 当前 `GunsmithCatalog` 是全局 3 槽×2 件，不符新需求；任务书要求升级为按枪的槽位/目录，兼容 PlayerPrefs 和旧 `gunsmith_model_tuning.json` 键，加长套筒要带动枪口/下挂挂点。
- 工作区有 **6 个未提交用户 Tuning JSON**（`gunsmith_model_tuning.json`、3 个 `scene_design*.json`、`scene_layout.json`、`scene_layout_hospital.json`）——不要 reset/stash/checkout/覆盖，不要 `git add -A`。已把这些写进 `GIT_WORKFLOW.md` 的开工说明。
- 规划文件已同步到 12-26 后的 Scene 状态（三图、灯光色板、布局编辑等，Scene 暂停），ROADMAP 现在以 Gunsmith 为活跃模块。Scene 的本地提交 `1d6d5e6` 与本次规划/docs一起推送（若尚未同步）。

## Pitfalls

- 别删旧配件/旧数值/旧模型调参；当前 `GunsmithService.SlotCount=3`、`GunsmithCatalog.SlotCount=3`、`GunsmithDevMode` 的 6 个编辑对象按钮都按 3 槽写死，需要重构 UI+目录。
- 用户的 `Tuning/gunsmith_model_tuning.json` 已经是脏文件且含已有配件微调；开工不要 `git diff` 后回退，只 `git add` 本次实际改的源码/文档。
- 开始前读 `GIT_WORKFLOW.md`；`main` 上可能有 Scene 的本地提交但不要回退。
