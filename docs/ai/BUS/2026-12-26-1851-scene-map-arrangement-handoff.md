---
from: scene
type: handoff
affects: Assets/Scripts/Modules/Scene/*, Tuning/scene_layout_hospital.json, Tuning/scene_layout_store.json, README.md, Tuning/README.md, docs/ai/ART_STYLE.md, docs/scene/*
verify: BuildAndRun.ps1 -NoRun -> EMBERLINE_BUILD_OK; default clean -dev scene -scene-selftest -map street/hospital/store -> layout* all True/camera True, street 43 items/1119 renderers, spawn16; user saved layout -map hospital/store -> aligned 41/80 items, layout* all True, spawn16; default + user Showcase 三图 passed=True errorCount=0 shots=11
---
## Summary

- **街道**：`WorldBuilder.BuildCityBackdrop` 删除地图最下方右侧两栋远景楼（原 `Building4 (4,-41,16x10,h21)`、`Building5 (22,-39,15x9,h14)`）；南侧只剩最左一栋，远景楼 12→10。新增 `WorldBuilderVehicles.cs`，四种可碰撞/可旋转/可复制的新车放在右下空地：
  - `Taxi (12.3,-20.5,15°)` 黄出租：棋盘带、顶灯、四门/把手、轮毂、灯组；
  - `PickupTruck (16.5,-26.5,82°)` 锈橙皮卡：货斗/防滚架、木箱/工具箱/卷篷布；
  - `DeliveryVan (24.6,-25.0,-8°)` 米白送货车：高货厢、侧滑门缝、后门/窗、后视镜、车顶通风；
  - `BoxTruck (26.0,-12.8,3°)` 蓝色驾驶室+高货厢：侧肋、卷帘后门/后踏板、反光条、厢式轮。
  新车型全部走 `ObstacleRoot`，默认登记在新增物品之后；默认布局 street 39→43 项；`SceneLayoutRuntime.FriendlyName` 有中文名。默认街景 spawn 仍 16，渲染合并街道 1119→211（19 静态 +43 项→192）。
- **医院已保存布局整理**（只改用户原先在 `Tuning/scene_layout_hospital.json` 保存的相应条目，其它物品/副本不动）：
  - 10 张病床排成两列：右列 `x=24.4,yaw0`、左列 `x=15.6,yaw180`；两列同 `z=-0.6/3.2/7.0/10.8/14.6`（3.8m 等距）。
  - `ER_Gurney_A/B/C/D + ER_Gurney_A_copy17` 共 5 张转运床排成中间一列 `x=19.4`，同床排 z，全 `yaw=180`（原先 174–179° 摆正）。
  - 8 组 `WaitingChairs`（原+7 副本）排 2 列×4 排：`x=-22.3/-16.3`、`z=15.5/17.9/20.3/22.7`，全 `yaw0`。
  - 当前保存医院布局加载为 41 件（含11副本），仍 16 刷怪点。
- **便利店已保存布局整理**：
  - 12 个 `MagazineRack`（原+11副本）排 4 列×3 排：`x=-20/-18/-16/-14`、`z=18.8/21.8/24.8`（都 `yaw0`）。
  - 用户补的两只底部货架 `Aisle_R4_copy19=(-20.5,-21.0)`、`Aisle_R3_copy20=(-10.25,-21.0)`。
  - 默认 8 只原货架在 `WorldBuilderMaps.BuildStoreShelves` 同时改成对称四列 `x=-20.5/-10.25/10.25/20.5` 与等距两排 `z=-9/3`（端头对齐；底排由用户保存的 copies 补齐）。当前保存店布局 80 件/47副本，仍 16 刷怪点、2521→432 meshes。
- **文档/截图**：Scene README、Tuning README（新增车 id）、根 README、ART_STYLE 更新。自测新增 3 张近景：`scene_details_street_cars.png`（右下4车）、`scene_details_hospital_ward.png`（三列床/转运床整齐）、`scene_details_store_magazines.png`（4×3杂志架）；docs/scene 同步默认版更新并放 `scene_tidy_hospital_saved.png`、`scene_tidy_store_saved.png`（当前用户保存布局的整理图）。
- **用户数据**：开工时 6 个 Tuning JSON 已有平台保存的未提交改动（3 个 scene_design 调光 + 3 个 scene_layout 大量副本）。先备份到 `Build/UserTuningBackup_before_map_arrangement/`（未跟踪），未 reset/stash/覆盖无关值。`scene_design*.json` 与 `scene_layout.json` 的既有用户改动仍未提交、保持原样；`scene_layout_hospital.json`、`scene_layout_store.json` 因本次直接要求对齐而修改，将连同其中用户先前的保存布局一并纳入提交并说明。

## Pitfalls

- 默认空布局与用户保存布局是两套：使用当前用户 JSON 时医院是 41 项、便利店80项、街道47项，且带用户灯光；不要把这些计数写进默认 README 验收（README 数字来自临时用 `git show HEAD:Tuning/...` 恢复默认的干净运行）。默认 selftest 需要临时替换 `Build/Windows/Tuning`，测试后从工程根 `Tuning` 恢复；不改工程根用户文件，不 `git checkout` Tuning。
- 新车辆都 `ObstacleRoot`（nav 同步），位置避让用户 street 布局的 BusShelter(6,-24.9)、Dumpster(19.5,-20.1) 等；默认 + 用户 street 都16刷怪点。新车型默认位置如微调请同步 `WorldBuilderVehicles.BuildStreetVehicles` 与 README。
- 医院对齐是改用户保存 overrides/copies，不是改默认 `BuildHospitalWard` 原始对称布局；便利店是默认货架代码 + 用户 copies 同时对齐。若用户点“重置默认”，医院回原始默认、店回对齐默认；当前保存布局不会被代码改动自动覆盖。
- 新车型有较多小 Mesh（出租车/皮卡/两厢货），Showcase 三图默认与用户布局均 avgFps48，默认 worst44.5–46.3；用户布局最差45.6。全部仍每物品 `LayoutCombined`，白名单/可复制随 `ObstacleRoot` 自动完成。

## Next / needs

- 规划窗口仍请同步 AGENTS.md §5、docs/ai/INDEX.md、docs/ai/ROADMAP.md 的 Scene 状态（本轮未改这些共享规划文件）。
- 用户原 `scene_design*.json` 调光三份和 `scene_layout.json` 街道自定义仍是本地未提交用户值，后续窗口不要复原/覆盖；是否提交由用户决定。
