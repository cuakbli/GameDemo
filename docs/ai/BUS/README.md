# BUS · 模块对话窗口之间的黑板

这是一个 **append-only 的项目事件日志 / 黑板**（不是 pub-sub 服务，也不替代对话历史）。

## 规则

- 每条新消息新建一个文件：`YYYY-MM-DD-HHMM-<from>-<topic>.md`；**不改旧消息**，不改别人文件，避免多窗口覆盖。
- 只写“当前事实 / 改动 / 坑 / 影响 / 回归”。不写教学、寒暄、完整历史。
- 字段：

```markdown
---
from: gunsmith | scene | core | docs | lead
type: note | contract | bug | handoff
affects: Assets/Scripts/... or module names
verify: command / result if any
---
## Summary
## Pitfalls
## Next / needs
```

## 怎么用

1. 开始任务先看 `docs/ai/BUS` 最近 5–10 个文件（按文件名/时间倒序），筛 `affects` 与你将改的文件/模块有交集的。
2. 改了共享文件（`Core/GameBootstrap.cs`、`Art/CharacterFactory.cs`、`Gameplay/*`、`UI/GameHud.cs`、`Tuning/*.json` schema 等）→ 写一条 `contract` 或 `handoff` 消息。
3. 踩到会坑下个窗口的坑 → 写一条 `bug` 或 `note`，包括复现/不变量/修改点。
4. 工程已安装 Git 并推送到 `origin/main`（`https://github.com/cuakbli/GameDemo.git`）。开工/提交/推送按 `docs/ai/GIT_WORKFLOW.md`：先 `git pull --ff-only origin main`，验收后 commit + push；pre-git 的 `snapshots/` zip 留作旧备份。BUS 负责告诉下一个人发生过什么；每条新变化仍要写文件，不改旧消息。

最近消息是最老版本的历史；归档/旧长文档不在当前目录，在 `snapshots/2026-12-25_before_scene_module.zip`。
