---
from: gunsmith
type: note
affects: Assets/Scripts/Modules/Gunsmith/GunsmithDevMode.cs, Assets/Scripts/Modules/Gunsmith/README.md, docs/ai/ART_STYLE.md
verify: BuildAndRun.ps1 -NoRun OK; -dev gunsmith-tune -gunsmith-tuner-selftest legacyPrefs checked=9 valid=9, legacyJsonKept=True, tuning restored original files=True
---
## Summary

- 追加只读兼容回归：微调平台自测检查本机旧 `EmberlineGunsmith_v1_<weapon>_<slot>`（槽 0/1/2）9 个键全部仍对新目录有效（`legacyPrefs checked=9 valid=9`）。
- 平台保存后检查旧方案/旧配件键仍在写出的 JSON 中（`legacyJsonKept=True`，以自测前原文件含有的 `pistol_r3_05` / `pistol_r3_02` / `shotgun_r1_01_acc_extmag` 为依据）；随后仍按字节恢复用户原文件（`tuning restored original files=True`）。
- `docs/ai/ART_STYLE.md` 的枪模总览引用从“27 套”改为“三把 01 款”；Gunsmith README 验证行同步新日志。

## Pitfalls

- 这些检查只读 + 内存，不写用户 JSON；微型测试临时保存后立即恢复双路径原文件。
- 旧的 02–09 方案 JSON 键会继续在平台保存时原样写回，不要做清理脚本删它们。

## Next / needs

- 无共享接口变化；用户 6 个 Tuning JSON 仍未提交。
