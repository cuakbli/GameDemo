---
from: lead
type: contract
affects: docs/ai/tasks/2026-12-29-gunsmith-accessories.md, docs/ai/ROADMAP.md, AGENTS.md, docs/ai/NEW_SESSION.md
verify: docs updated; user Tuning JSON untouched
---

## Summary

- **用户修正范围（12-29）**：新增配件只做三把枪的 **01 款**（`pistol_r3_01` / `rifle_r1_01` / `shotgun_r1_01`，variant 0）。64 个条目是 3 把枪 × 各自清单，**不要为 02–09 各做 64 套**。
- **可选清理**：用户允许删除/停用三把枪的另外 8 个废案（共 24 个变体）。如果有助于按枪槽位/新配件 UI 简化，建议删除或至少隐藏不可选；如果删除就同步调整 `GunsmithModelLibrary` 选择、`GunsmithDevMode` 方案 chips、`docs/gunsmith/model_candidates_*.png`、README、`gunsmith-selftest` 的 `variants ... count=9` 期望值及 02–09 的预览/测试入口，不能留坏入口。
- 不要删除用户 `gunsmith_model_tuning.json` 里旧方案（`pistol_r3_05` / `pistol_r3_02` 等）已有键；旧 6 配件、旧 ID、旧值、01 三把调参仍全部保留。
- 已同步 `docs/ai/tasks/2026-12-29-gunsmith-accessories.md`（§0、§3 新“废案”节、§5 验收）和 `ROADMAP.md` / `AGENTS.md` / `NEW_SESSION.md`。
