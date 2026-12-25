---
from: gunsmith
type: handoff
affects: Assets/Scripts/Modules/Gunsmith/*, Tuning/gunsmith_model_tuning.json, Tuning/README.md
verify: -dev gunsmith -gunsmith-selftest passed; -dev gunsmith-tune -gunsmith-tuner-selftest passed; showcase passed
---

## Summary

- Gunsmith 模块当前可用并暂停。平台 `枪械微调平台.bat` / `-dev gunsmith-tune`：左侧「编辑对象」= 枪体 + 6 配件（compensator/flashhider/extmag/speedloader/stabilizer/breacher）；右栏可切变换/顶点，有删除/隐藏方块（`hidden:true`）。
- 平台基准：`BuildRound4` = 第三轮手枪 9、第一轮步枪 9、第一轮霰弹枪 9；`pistol_r3_01`/`rifle_r1_01`/`shotgun_r1_01`（variant 0）已是实战玩家三把枪的模型，读取与平台同一份 JSON。
- `Tuning/gunsmith_model_tuning.json` 当前用户数据不要覆盖；build/source hash 一致（7FD65C31…，32697 bytes，2026-12-25）。当前用户 loadout 槽位全 -1，无已装备配件；配件只在枪匠工坊装上槽位后才在实战显示。
- 当前用户 JSON 含 `pistol_r3_05`、`pistol_r3_02` 的其它预览微调，以及用户三把 01 的改动；平台的所有设置遵循 `Tuning/README.md`。
- 上一轮已把空 JSON 测试/覆盖测试恢复；`-gunsmith-tuner-selftest` 的 `saveRoundtrip=True`、`tuning restored original files=True`。

## Pitfalls

- 平台“保存并应用”写两份 JSON；别只改一份。
- 顶点编辑只支持原始 Cube（或已 `TunedBox_`）零件；非方盒显示禁用信息。隐藏组件保存在同一个 `parts[]`。
- `GunsmithVisuals.Apply` 每个已选配件建 `Attachment_<id>` 子根并 `ApplyKey`；selections 全 -1 时不建附件，`GunsmithTuner` 的配件预览是独立 `BuildTunerAccessory` 路径。
- 实战 `BuildWeapon` 走 `UseTunedGameplayModels=true` 路径；旧原版代码是 fallback。改 marker 先看模块 README。

## Next / needs

- 等用户继续微调 3 把 01 枪或配件；如要加新配件/数值外置，先扩展 `GunsmithCatalog`/`GunsmithVisuals`/平台和 BUS。
