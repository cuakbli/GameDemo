---
from: gunsmith
type: handoff
affects: Assets/Scripts/Modules/Gunsmith/*, Tuning/README.md, docs/gunsmith/model_candidates_*.png, Tuning/gunsmith_model_tuning.json (仅读取，未改)
verify: BuildAndRun.ps1 -NoRun OK; -dev gunsmith -gunsmith-selftest passed; -dev gunsmith-tune -gunsmith-tuner-selftest passed; -autopilot -showcase passed
---
## Summary

- 按枪槽位目录已落地：`GunsmithCatalog.SlotsFor(weapon)`；旧槽 0/1/2 下标与 PlayerPrefs 键 `EmberlineGunsmith_v1_<weapon>_<slot>` 不变，新槽 3–6。手枪槽：枪口/供弹/握把/瞄准器/枪身/下挂 + 经典枪托兼容槽（旧槽 2）；步枪/霰弹枪：枪口/供弹/枪托/瞄准器/侧挂/下挂。
- 用户清单 64 条（手枪18/步枪26/霰弹20）全部有稳定 Id、模型、锚点、可安装与效果；旧 6 件 `Mods[0..5]` 的 Id/效果/旧微调键原样保留，并作为旧件兼容项出现在原槽（含手枪经典枪托槽的稳定枪托/冲击护木）。新清单同义件复用旧 Id：枪口补偿器=compensator、枪口消焰器=flashhider、扩容弹匣=extmag、快拔套=speedloader。括号内规格未进入任何 UI 文本。
- 废案停用：`GunsmithModelLibrary.VariantsPerGun=1`，只保留三把 01 款；旧 build 函数保留但无 UI 入口；`docs/gunsmith/model_candidates_*.png` 已改成只画 01；`-gunsmith-selftest` 的 variants 期望为 `count=1`。用户 `gunsmith_model_tuning.json` 未删除/改旧键（平台自测按字节还原）。
- 新增 57 个配件定义（63 个 catalog 定义 = 旧 6 + 新 57），`GunsmithVisuals.BuildMod` 全部有程序化模型与锚点；`GunModelTuning.PartChinese` 覆盖新锚点/零件。安装整枪托/弹匣/瞄具/握把时会临时隐藏基准对应零件，卸载/切换自动恢复，且尊重 JSON hidden。
- 加长套筒 `pistol_slide_long` 前移 `rig.muzzle` 0.11m，枪口配件与下挂锚点随动；每次重算先还原基准再应用。微调平台「编辑对象」改为按当前枪槽位+配件目录动态生成。
- 实测本机旧 PlayerPrefs 选择（步枪槽 0/1/2 = 0/3/4、霰弹槽1=2）仍能正确读回并恢复；工坊自测 restored rifle aim=0.533（旧稳定枪托仍生效），mag=30。

## Pitfalls

- 用户 6 个 Tuning JSON 仍是脏文件，未纳入本次提交；不要 `git add -A`。
- `GunsmithModelLibrary` 的 9 套旧 build/数组仍在源码里但不可选；以后清理死代码时注意保留 `Names4[0]` 与三把 01 调参键。
- 新配件模型只在 01 款坐标上设计；不要再为 02–09 生成配件。
- 微调平台保存仍会写全部已加载 models（包括旧 02–09 无 UI 键）；不要手动删旧键。

## Next / needs

- 本轮切片已交付；下一步可做：真实点击工坊/平台的人工截图验收、更多配件造型细化、用户反馈的数值微调。未改 Scene / combat.json / CharacterFactory。
