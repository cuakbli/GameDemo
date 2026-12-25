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

## 场景氛围现状

- `Tuning/scene_design.json`：fogColor/fogStart/fogEnd、ambientLight/reflectionIntensity、moonColor/moonIntensity/moonShadowStrength/moonPitch/moonYaw。
- 默认：雾 27→76，雾色约 #090F13；环境光约 #2B3645；月光约 #8CA8F2、强度 1.15、阴影 0.86、俯角 52°、偏航 -34°。可调界面见 `场景设计平台.bat`。
- 其余布局/建筑、灯、贴花颜色目前仍写在 `Modules/Scene/WorldBuilder.cs` 内（待继续外置）。

## 参考图（先看这些，勿重扫全部截图）

- 当前枪械 27 套基线总览：`docs/gunsmith/model_candidates_{pistol,rifle,shotgun}.png`
- 平台界面/调参：`docs/gunsmith/tuner_preview_*.png`、`tuner_accessory_compensator.png`、`tuner_hidden_part.png`、`tuner_vertex_frustum.png`
- 实战主菜单：`docs/gunsmith/gameplay_tuned_mainmenu.png`；Showcase 抽样：`Build/ValidationGameplayModels/*.png`
- 场景设计台：`docs/scene/scene_design_preview.png`

## 新视觉的完成定义

- 有至少一张截图/总览可被人直接看见；有新参数则进 `Tuning/` + 平台可调；
- 不改 `Tuning/combat.json` 的伤害/射速规则，不改 `PlayerController/WeaponController` 的枪线和命中逻辑；
- 过相关模块的定向自测并写一条 BUS 消息（如果有共享接口变化）。
