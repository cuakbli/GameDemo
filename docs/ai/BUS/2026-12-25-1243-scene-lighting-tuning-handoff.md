---
from: scene
type: handoff
affects: Assets/Scripts/Modules/Scene/*, Tuning/scene_design.json, Tuning/README.md, docs/scene/scene_design_preview.png, docs/scene/scene_design_live_preview.png
verify: BuildAndRun.ps1 -NoRun -> EMBERLINE_BUILD_OK; -dev scene -scene-selftest -> bindings=9/2/10, livePreview litChanged=True lightChanged=True, restore lit=True light=True persisted=False; -autopilot -showcase -autoquit 30 -> DONE passed=True errors=0
---
## Summary

- 完成 Scene 默认下一片：路灯（暖/冷）、楼宇窗灯（暖/青/粉）、霓虹（粉/青/琥珀）的色板 + 三组统一亮度倍率已外置到 `Tuning/scene_design.json`（与 1237 contract 一致，新增 11 个可选平铺字段；原 10 个字段值未改）。
- `-dev scene` 打开默认「灯光 / LIGHTING」页，7 个 hex 色板控件 + 3 个亮度控件；原氛围/主光 10 项移到「氛围 / ATMOSPHERE」页，保存/重新载入/重置默认同时覆盖全部 21 项。
- 新增 `SceneLightingPalette.cs`：创建时绑定 9 个 Lit 材质、2 个 Unlit 路灯光斑、10 盏点光（路灯 6、售货亭霓虹 1、边缘霓虹 3）；`ApplyLive()` 就地改材质 `_Color/_EmissionColor`、光斑 alpha、`Light.color/intensity` 与 `FlickerLight.baseIntensity`，不重建地图/不改布局碰撞。
- 色板默认值取旧相关颜色的分量上界（`#FFAD66/#80CCFF`、`#FF8533/#40CCE6/#FF338C`、`#FF599E/#4DD9FF/#FF8C33`），各发光/基底/光斑色相对默认色板派生；亮度默认 1，范围 0..4。默认下 `env_lamp_warm._EmissionColor` 仍为 (3.200,1.920,0.768)，首盏暖灯 flickerBase=2.7；默认截图与改前基线对比，窗灯/霓虹静态区域最大差 1/255（街灯/火焰/飘灰是时序动画）。
- 自测扩展为只读磁盘：截图 `scene_design_01.png`（默认灯光页）→ 内存改色/亮度并截图 `scene_design_02_live.png`（三组均可见变化）→ 恢复并校验材质/灯值，不调用 `Save()`。截图已更新到 `docs/scene/scene_design_preview.png` 与 `docs/scene/scene_design_live_preview.png`。
- 回归：`EnvironmentCombiner` 仍 `merged 933 renderers into 53 meshes (53 material groups)`；Showcase 12 张截图、`passed=True finished=True errorCount=0 shots=11`。

## Pitfalls

- 新增受控发光材质/点光必须通过 `SceneLightingPalette.Lit/Unlit/PointLight` 注册，否则 `ApplyLive` 不会更新它；`SceneLightingPalette.BeginBuild()` 在 `WorldBuilder.Build` 开头清旧绑定，别删。`FlickerLight.Update` 会覆盖 `Light.intensity`，所以必须同时改 `baseIntensity`（已做）。
- 三组默认色板是旧配色分量的上界，不是把旧灯罩色直接当默认；关联表面按旧权重从色板派生，别把默认色改成单一材质色，否则默认观感会变。
- 霓虹组包含售货亭粉霓虹 + 楼体霓虹条 + 三盏边缘彩光；售货亭室内暖光、车灯、火焰/余烬、信号锥有意不在范围内。路灯/霓虹的逐灯位置/数量/闪烁参数、布局、PostFx 仍未外置。
- 当前根与 `Build/Windows/Tuning/scene_design.json` 相同；原 10 项保留，仅追加新字段。`Tuning/combat.json`、`Tuning/gunsmith_model_tuning.json` 未改，Gunsmith 未改。

## Next / needs

- 规划窗口可同步 `AGENTS.md` / `docs/ai/INDEX.md` / `docs/ai/ART_STYLE.md` 的 Scene 状态文字（本窗口只维护 Scene README、Tuning README 和 Scene 预览图）。
- 后续候选仍是布局/掩体、PostFx、逐灯位置与闪烁参数；继续外置前按契约先登记 schema。
