# ROADMAP · 整体规划窗口维护

> 这是队列，不是历史。当前状态看 `INDEX`/模块 README/BUS；历史看 `git log`。用户改优先级时先改这里，再通知模块窗口。

## 当前

- **Scene · 活跃**（新对话窗口负责实现）：`-dev scene` 的场景设计台目前只外置雾/环境光/月光；`WorldBuilder`（57KB）仍持有布局、楼群、路灯、窗灯/霓虹/贴花颜色等常量。下一步沿“人类能直接看见和调”的方向，一次外置一个切片。
  - **建议下一片（默认，若用户本轮另有指定则以用户为准）**：把 **路灯/楼宇窗灯/霓虹的色板与亮度** 外置到 `Tuning/scene_design.json`，并在现有场景设计台增加颜色/强度控件实时预览。保持旧默认观感。
  - 范围护栏：不碰布局坐标/碰撞/FlowField/敌人/武器；`WorldBuilder` 生成仍要产出 `SpawnPoints`、`DynamicRoot`，`EnvironmentCombiner.Combine` 仍照常。不要动 Gunsmith 的内部或用户调参。
  - 验收：`-dev scene -scene-selftest` 截图 + 日志；正常 `-autopilot -showcase -autoquit 30` 通过；更新 Scene README + `Tuning/README.md`（如 schema 变） + BUS 新消息 + commit/push（按 `GIT_WORKFLOW.md`）。
- **Gunsmith · 暂停**：可用、待用户微调；平台/数据已就绪。除非用户显式切回，不让 Scene 窗口顺手改它。

## 后续候选（先不做，等用户选）

1. Scene：布局/掩体/道具的密度、随机种子或可编辑位置（需要先评估 FlowField 与碰撞重建）。
2. Scene：PostFx 参数（Bloom/Vignette/Saturation）外置并与场景氛围联动。
3. Scene：环境光源组（路灯光强/闪烁）与楼体窗灯再平衡；加更多预览机位。
4. Gunsmith：新增配件/槽位或继续 01 款三枪的配件与模型细节（回到该模块窗口再做）。

## 协作边界

- **规划窗口（lead）**：全局优先级、模块路由、跨模块冲突、文档/BUS 约定；不抢模块实现，除非用户要求；审批共享契约变化。每次规划调整写入本文件 + BUS。
- **模块窗口**：只改自己的模块（以及明确列入影响范围的共享接口）；产出人类可见/可调的结果；按 `GIT_WORKFLOW.md` 验收/提交/推送/BUS。
- **用户**：最终体验/审美裁定；通过平台改 `Tuning/*.json`。任何窗口不得覆盖用户调好的 JSON。
- 新窗口开场只读 `AGENTS.md`、`INDEX.md`、目标模块 README、相关 BUS、本文件；不要重扫全仓库/旧快照。
