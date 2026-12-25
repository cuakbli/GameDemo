---
from: scene
type: contract
affects: Tuning/scene_design.json, Tuning/README.md, Assets/Scripts/Modules/Scene/*, Assets/Scripts/Modules/Scene/README.md
verify: pending implementation -> BuildAndRun.ps1 -NoRun; -dev scene -scene-selftest; -autopilot -showcase -autoquit 30
---
## Summary

- 本轮只扩展现有 Scene 的 `Tuning/scene_design.json`：原 10 个字段/含义不变，新增 11 个可选平铺字段；旧 JSON 缺新字段仍用原观感默认值，已有值不重置。
- 路灯：`lampWarmColor`（默认 #FFAD66）、`lampCoolColor`（#80CCFF）、`lampBrightness`（1.0）。驱动暖/冷灯罩发光、路灯点光与地面光斑。
- 楼宇窗灯：`windowWarmColor`（#FF8533）、`windowCyanColor`（#40CCE6）、`windowPinkColor`（#FF338C）、`windowBrightness`（1.0）。驱动楼体亮窗材质（含天线灯）。
- 霓虹：`neonPinkColor`（#FF599E）、`neonCyanColor`（#4DD9FF）、`neonAmberColor`（#FF8C33）、`neonBrightness`（1.0）。驱动售货亭粉霓虹、楼体霓虹条与三盏场地边缘彩色霓虹点光。
- 颜色为 0..1 RGB、alpha 固定 1；亮度为统一倍率 0..4（默认 1）。各材质的旧基础色/发光强度按原色相对权重派生，默认色下与旧常量一致。售货亭室内暖光、车灯、火焰/余烬、信号锥不在三组内。
- `-dev scene` 增加「灯光」页（颜色 hex、亮度滑块/数字框；另一页保留原氛围控件），实时改动已注册的共享材质、灯光及 `FlickerLight.baseIntensity`，不重建地图；保存/重新载入/重置默认同时覆盖新旧字段。

## Pitfalls

- 这是 schema 变更通知，不动 `combat.json`、`gunsmith_model_tuning.json`，不覆盖用户已保存旧值；`lampBrightness` 等统一乘旧强度，勿额外二次乘系数。
- 不修改布局/碰撞/FlowField/敌人/武器，不新增或替换场景几何；`SpawnPoints`、`DynamicRoot`、`EnvironmentCombiner` 保持原行为。

## Next / needs

- 实现与验收后追加 note/handoff，更新 Scene README 与 Tuning/README。
