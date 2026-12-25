---
from: scene
type: contract
affects: Assets/Scripts/Modules/Scene/*, Tuning/scene_layout*.json, Tuning/README.md, README.md, docs/ai/ART_STYLE.md, docs/scene/*
verify: pending -> BuildAndRun.ps1 -NoRun; -dev scene -scene-selftest; 主菜单/场景设计台工作流
---
## Summary

- Scene 设计台新增布局编辑：右预览内左键点击可移动物品并拖动（XZ 地面平面），Ctrl+D 或「复制选中」生成副本；副本可拖动、删除；内置物品可「还原位置」。物品根仍保留原 collider / 渲染/灯光子节点；移动后同一帧重建 FlowField 障碍，不改寻路算法。
- 可编辑物品范围：全部 `ObstacleRoot` 道具（街道废车/集装箱/木箱/路障/售货亭/垃圾箱/油桶、医院病床/转运床/护士站/药柜、便利店货架/收银台/冷柜/货盘）、街道路灯、医院招牌/吊灯、便利店 24H 招牌+雨棚/各顶灯；另把轮胎堆、路锥分组为可移动道具。`FireBarrel` 保留为不可选（火粒子/火光不随之复制）；地面/墙/楼群/边界/刷怪与动态根固定。新增物品需用 `ObstacleRoot` 或 `SceneLayoutRuntime.RegisterVisual` 登记。
- 新布局数据与设计调参分离：每图独立文件 `Tuning/scene_layout.json`（街道）、`scene_layout_hospital.json`、`scene_layout_store.json`。`version:1`, `map`, `overrides`（仅相对默认位置改变的内置物品 id/x/z/yaw）与 `copies`（id/source/x/z/yaw）。built-in id 由物品名生成（重复名 `#2`）；副本 id 形如 `<source>_copyN`、`source` 指向内置物品。已有/缺省文件都兼容，缺省为原默认布局。保存只写当前图 Build+工程根双路径；不改 `scene_design*.json`。
- 平台 Save/Reload/Reset 覆盖调参与布局：保存写当前图两份文件；重新载入从盘重载调参+布局并重建当前图；重置默认同时恢复调参默认和默认布局（未保存）并重建当前图；切图未保存提示同样保护布局改动。主菜单读取已保存布局，新布局默认不写盘。
- 视角：`-dev scene` 相机支持鼠标滚轮缩放（沿原观察轴，范围约 0.50x..1.80x 距离；不改变角度）与右键/中键拖动平移；「全景视角」/复位回原机位，关闭平台仍恢复主游戏相机。地图切换保留当前视角参数。
- 共享结构变化只在 Scene 内：`WorldBuilder.Build(..., SceneLayoutData override=null)` / `SceneMapSwitcher.Rebuild` 供平台重载重置；`GameBootstrap` 调用不变（可选参数）。不修改核心/武器/敌人/Gunsmith 或主菜单逻辑。文档更新 Tuning/README、Scene README、根 README、ART_STYLE 与 BUS handoff。

## Pitfalls

- 布局 JSON 与调参 JSON 分开，不要覆盖用户调好的 `scene_design*.json`；首次生成三份空布局文件只为 schema/默认。自测不得写布局盘（或如要写必须完整恢复原文件）。
- 移动/复制必须通过 `SceneLayoutRuntime` 重建 FlowField 障碍，`ObstacleRoot` 的碰撞/寻路都跟着根节点；复制根的原始渲染器在 EnvironmentCombiner 后是 disabled，运行时 Clone 要重新启用克隆的 MeshRenderer 并重绑克隆 Light 的 SceneLightingPalette 通道。
- `FireBarrel` 的粒子/火光在根外，别复制/移动它；固定建筑不登记。左右面板/布局浮层内鼠标事件不能触发选中/拖拽/滚轮缩放。
- 缩放/平移只改 SceneDesignMode 的主相机变换，不改 CameraController 或共享相机脚本；退出恢复 savedCamPos/Rot/Fov。

## Next / needs

- 实现后补 Scene 自测（选中/复制/移动/默认还原、JSON 内存往返、缩放恢复、三图切图），三图 Showcase，更新 README / 截图 / handoff。
