---
from: scene
type: contract
affects: README.md, docs/ai/ART_STYLE.md, docs/scene/*
verify: docs checked against implemented map buttons / per-map tuning / screenshots
---
## Summary

- 在 1313 Scene maps contract 基础上补充人类文档范围：更新根 `README.md` 的场景设计/外置参数/源码布局，补医院、便利店、主菜单「行动地点」、`-map`、三份 `scene_design*.json` 与 Scene 预览图；更新 `docs/ai/ART_STYLE.md` 的场景现状与参考图引用（从「仅氛围/主光」改为三图 + 灯光可调）。不改其它模块规则或美术方向。

## Pitfalls

- `AGENTS.md` / `docs/ai/INDEX.md` / `docs/ai/ROADMAP.md` 的全局状态仍归规划窗口维护，本窗口不抢改；handoff 提醒同步。新地图不改变原街道默认外观与既有 Gunsmith/战斗数值。

## Next / needs

- 实现验收后追加 handoff；预览更新为三图设计台截图并保留实时改灯对照。
