# 美术风格卡（项目事实，不是教程）

## 风格

- 夜城末日、低多边形/程序化几何；深蓝黑底 + 冷青/冷蓝光 + 少量琥珀/洋红/危险黄高光。
- 枪械：块面硬朗，钢/暗聚合物/木/黄铜；青与琥珀只做识别点，不大面积铺色。木握把/木护木是暖棕色，不是橙色塑料。
- UI：`UiKit` 深青黑面板（`PanelDark/PanelMid`），酸性绿 `UiKit.Accent`（#D7FF4F）做强调，`UiKit.Teal` 做辅助，`UiKit.Amber` 做暖提示，`UiKit.Muted` 次要文字。中文标签为主、英文 ID/小标题为辅。

## 坐标与尺度

- 枪：枪管 +Z、+Y 上、+X 右；基准模型 root 朝前，muzzle 是发射/曳光起点；`gripL/gripR` 给玩家双臂 IK，`magWell` 给换弹，`ejectPort` 给抛壳。
- 枪匠候选：`WeaponRig.root` 不带位移、局部单位约 1（预览会用包围盒自动居中/缩放）。实战 `BuildWeapon` 把 root.localScale 设为 `1.15`。
- 场景：地面约 61x61m；世界中心 (0,0,0)，玩家在原点附近，掩体/动态物与 `FlowField` 的避障登记在 `WorldBuilder`。

## 代码里的基本构件

- 几何：`Art.Prim(PrimitiveType.Cube/Cylinder/Sphere, name, parent, localPos, localScale, material, optionalEuler)`；`Art.CylinderX(...)` 是沿 +Z 的圆柱（内部统一旋转）；`Art.Empty` 建空挂点；`Art.Prim` 会移除 collider。
- 材质：`Art.SharedLit(key, color, metallic, smoothness, rim?, emission?)` 缓存共享；发光用 `Art.Hdr(color, intensity)` 作为 emission；贴图材质 `Art.TexturedLit`；不要为每个实例 `new Material`。
- 自定义楔形/棱柱：`GunsmithModelLibrary.Wedge/TrapezoidStock`（真实网格、平直法线）。
- 灯光：`FxManager.FanSpot/FanGlow` 必须世界空间；`FxManager` 的枪口/枪声/弹壳统一走事件，不往枪下挂灯。
- 动态 UI：IMGUI + `UiKit`；`UiKit.EnsureReady/Init` 只在 OnGUI 里用；`ScreenCapture.CaptureScreenshot` + `WaitForEndOfFrame`。

## 场景氛围与地图现状

- 三张地图：`street` 街道（默认，夜城废墟马路 + 公交候车亭/消防栓/红绿灯/配电箱/停车计时器/垃圾桶 + 出租车/皮卡/厢式送货车/厢式小货车；最下方右侧两栋远景楼已移除）、`hospital` 医院急诊病区（冷青地砖 + 十字地面标 + 护士站/病床/输液架/冷光吊灯 + 救护车/候诊椅/轮椅/售货机/氧气瓶架/抢救车）、`store` 便利店 24H 卖场（蓝绿/米黄棋盘砖 + 彩色货架商品 + 冷柜 + 24H 霓虹招牌/条纹雨棚 + 购物车/购物篮/冰激凌冷柜/ATM/杂志架/小心地滑牌/垃圾桶）。主菜单「行动地点」与 `-map` 可切；`场景设计平台.bat` 页签行右侧地图按钮可预览切换。
- 三图各自调参：`Tuning/scene_design.json`（街道，未改原值）、`scene_design_hospital.json`、`scene_design_store.json`；均含雾/环境光/月光 + 路灯/窗灯/霓虹色板与亮度（21 字段）。可调界面见 `场景设计平台.bat`。
- 三图各自布局：`Tuning/scene_layout.json`、`scene_layout_hospital.json`、`scene_layout_store.json` 保存被移动/旋转的内置道具 `overrides` 与复制品 `copies`（id/source/x/z/yaw）；场景设计台可点选、拖动、**Q/E 或左右转按钮旋转 15°（Shift=5°）**、Ctrl+D 复制、删除副本/还原位置，并随 collider/FlowField 实时同步；`FireBarrel`、地面/墙/楼群固定。平台还支持滚轮缩放、右键/中键平移与「全景地图」（自动收起布局工具）。当前用户保存布局（非默认）为街道47件/4副本、医院41件/11副本、便利店80件/47副本：医院病床两列、转运床一列、候诊椅2列×4排已对齐；便利店杂志架4列×3排、底部两只补位货架已对齐。
- 默认街道：雾 27→76，雾色约 #090F13；环境光约 #2B3645；月光约 #8CA8F2、强度 1.15、阴影 0.86、俯角 52°、偏航 -34°。医院用冷光通道（LampCool）驱动顶灯/十字招牌/监护仪；便利店冷光/暖光 + 霓虹三色招牌。
- 物品默认位置/尺寸、地面/墙/楼群/逐灯位置/闪烁仍写在 `Modules/Scene/WorldBuilder*.cs`（写实补充道具在 `WorldBuilderDetails.cs`，4 种新车型在 `WorldBuilderVehicles.cs`）；可移动性由默认位置 + 布局 JSON 覆盖/副本驱动。新写实道具的小灯箱/屏幕/招牌灯多为静态 HDR 材质，不额外增加点光源。默认 8 个便利店货架为对称四列、两排等距。

## 参考图（先看这些，勿重扫全部截图）

- 当前枪械三把 01 款基线总览：`docs/gunsmith/model_candidates_{pistol,rifle,shotgun}.png`
- 平台界面/调参：`docs/gunsmith/tuner_preview_*.png`、`tuner_accessory_compensator.png`、`tuner_hidden_part.png`、`tuner_vertex_frustum.png`；新配件截图在 `Build/GunsmithTunerSelfTest/tuner_new_*.png`（自测产物，可按需复跑）
- 实战主菜单：`docs/gunsmith/gameplay_tuned_mainmenu.png`；Showcase 抽样：`Build/ValidationGameplayModels/*.png`
- 场景设计台 / 地图选择：`docs/scene/scene_design_preview.png`、`scene_design_live_preview.png`、`scene_design_hospital.png`、`scene_design_store.png`、`scene_layout_edit.png`（复制+移动+旋转高亮）、`scene_whole_map.png`（全景）、`scene_details_street/hospital/store.png`（写实道具近景）、`scene_details_street_cars.png`（新车型近景）、`scene_tidy_hospital_saved.png` / `scene_tidy_store_saved.png`（当前保存布局的院区/杂志架整理）、`map_select_mainmenu.png`

## 新视觉的完成定义

- 有至少一张截图/总览可被人直接看见；有新参数则进 `Tuning/` + 平台可调；
- 不改 `Tuning/combat.json` 的伤害/射速规则，不改 `PlayerController/WeaponController` 的枪线和命中逻辑；
- 过相关模块的定向自测并写一条 BUS 消息（如果有共享接口变化）。
