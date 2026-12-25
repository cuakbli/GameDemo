---
from: scene
type: handoff
affects: Assets/Scripts/Modules/Scene/*, Tuning/scene_layout*.json, Tuning/README.md, README.md, docs/ai/ART_STYLE.md, docs/scene/*
verify: BuildAndRun.ps1 -NoRun -> EMBERLINE_BUILD_OK; -dev scene -scene-selftest (street/hospital/store) -> layoutHit obstacle=True lightTrigger=True dragMapping=True dragDirty=True; layout copied=True moved=True roundTrip=True sourceMoved=True sourceRestored=True deleted=True lightClone=True; camera zoomPanned=True reset=True wholeMap=True; maps hospital=True store=True restored=True; 三图 Showcase passed=True errorCount=0 shots=11
---
## Summary

- **布局编辑已上线**：`-dev scene` 右预览左键点可移动物品 → LineRenderer 高亮 + 布局浮层显示选中 id/X/Z → 左键拖 XZ（Shift 吸附 0.25m，松手重建 FlowField 障碍）；`Ctrl+D` 或「复制选中」生成 `<source>_copyN` 副本；副本可「删除副本」（回收克隆灯光绑定）；内置物品可「还原位置」；布局浮层可「收起/展开」。预览内左/右浮层上的输入不触发布局操作（`PointerOverDevUi`）。
- **新布局文件**：`Tuning/scene_layout.json`（street）、`scene_layout_hospital.json`、`scene_layout_store.json`，均 `{version:1,map,overrides[],copies[]}`，默认空数组。`overrides={id,x,z,yaw}`；`copies={id,source,x,z,yaw}`。`SceneLayoutTuning.cs` 按图双路径读写；`SceneDesignTuning`/`scene_design*.json` 未改。
- **运行时**：`SceneLayoutRuntime.cs` 的 `SceneLayoutItem` 组件 + 静态运行表。`ObstacleRoot` 自动 `RegisterObstacle`（包含不可选 FireBarrel，用于 nav 重建），`RegisterVisual` 给路灯/灯牌/吊灯/顶灯/轮胎堆/路锥加 Default 层 trigger 选择框（不挡角色/子弹）。`WorldBuilder.Build` 完成默认物品后 `SceneLayoutRuntime.ApplyLayout(nav)`：套覆盖 → 克隆副本（保留随根移动的 LayoutCombined 或兜底启用 renderer、`SceneLightingPalette.BindClonedLights` 重绑灯）→ `nav.ClearObstacles` 按最终 collider 重建障碍 → `CreateSpawnPoints`。`DuplicateItem/RemoveCopy/RestoreBuiltIn/SetLocalPose/RebuildNavigation/Snapshot/SaveCurrent`。
- **可动物品**：街道 `ObstacleRoot` 全道具 + StreetLamp0..5 + TireStack0..4 + Cone0..8（共33布局项）；医院 WardBed/ER_Gurney/NurseStation/MedicineCabinet/HospitalLight/HospitalSign（共24）；便利店 Aisles/CheckoutCounter/DrinkFridge/StoreLight/CheckoutWarmLight/StoreSign(含雨棚)/PromoPallet（共26）。**`EnvironmentCombiner` 已改为静态全局合批 + 每个可动物品根单独合到 `LayoutCombined` 子网格**：默认空布局合批 renderer 总数仍 933/346/776，合批 mesh 现为街道135（19 静态材质组 +33项→116）、医院127（7+24→120）、便利店135（9+26→126）；三图 Showcase avgFps≈48 未降。16 刷怪点。FireBarrel 锁定（火粒子/火光不在根内），地面/墙/楼群/边界/动态/固定建筑不可动。
- **平台 Save/Reload/Reset 覆盖两份**：Save 写当前图 scene_design + scene_layout 双路径；Reload 重读两份 + `SceneMapSwitcher.Rebuild` 重建当前图；Reset 恢复调参默认 + 空布局（未保存）并重建当前图；切图弹窗「保存并切换」会保存调参+布局。`SceneMapSwitcher` 新增 `Rebuild(gm,map,reloadDesignTuning,layoutOverride)`，`Switch` 改用之；`GameBootstrap`/`GameHud`/FlowField 本轮无需再改（沿用上轮 ClearObstacles）。
- **视角**：`SceneDesignMode` 预览内滚轮按原观察轴缩放距离 0.50–1.80x，右键/中键拖动基于地面点差平移（±32m）；顶部条「全景地图」置1.8x + 向左平移到右侧可见区域中心（同时自动收起布局浮层，可展开）、「复位」回原机位。切图保留视角；关闭恢复 savedCamPos/Rot/Fov；不改 CameraController/共享相机。
- **文档/截图**：Scene README、Tuning README（新增 scene_layout 节）、根 README、ART_STYLE；docs/scene 更新原4张 + 新增 `scene_layout_edit.png`（副本+高亮）、`scene_whole_map.png`（全景收起工具），主菜单图沿用。BUS 另有 0218 contract。

## Pitfalls

- **最容易踩的坑**：合批后原 sub-renderer 是 disabled，若直接移动根只会动碰撞/寻路，原位置还留着全局合批幽灵。现在由 `EnvironmentCombiner.CombineLayoutItems` 给每个可动物品根建 `LayoutCombined` 子网格（随根移动），全局静态合批跳过带 `SceneLayoutItem` 的 renderer。因此运行时复制是在合批之后 clone：源根有启用的 LayoutCombined，`CloneItem` 只有完全找不到启用 renderer 时才启用原件，**不要无条件启用克隆内所有 MeshRenderer**，否则会原件+合批双绘。克隆内 Light 用相对子节点序号重绑通道，别复制原 LightBinding 引用。删除副本必须 `RemoveClonedLights`，否则绑定表累积已销毁 Light（`test lightClone=True` 覆盖）。
- 移动/复制后的 FlowField 必须 `ClearObstacles` 后遍历所有布局项（含锁定的 FireBarrel）重建；`CreateSpawnPoints` 要在 ApplyLayout 之后。碰撞/选择依赖 root collider（Environment 非 trigger 或 visual Default trigger）；视觉子物体无 collider。`RegisterVisual` 必须在渲染器 enabled 时（Combine 前）调用；街道灯透明 QuadGlow 已挂灯根下并放 RegisterVisual 之后，避免选择框被光斑撑大/移动后光斑留原地。
- `FireBarrel` 的粒子/光在根外，不要让它可编辑/复制；`SceneMapSwitcher.Rebuild` 只允许 Menu/dev。`Reset` 用空 `SceneLayoutData` 作为 `layoutOverride`，不是直接删磁盘。`SceneLayoutTuning.Load` 优先 Build/Tuning 再工程根；Save 双写。别把布局字段混回 scene_design JSON。
- 自测会临时复制/移动/删除副本并恢复，且对用户已保存的 override 做 restore 时回到「启动时位置」而非代码默认，最后内存状态/磁盘不变。`SceneLayoutRuntime.ItemCount` 包含锁定的 FireBarrel（street 33 而非32）。
- UI 输入区域靠逻辑分辨率 824 左侧面板 + 布局浮层/视角条矩形判断；移动/改名这些浮层时同步改 `PointerOverDevUi/LayoutOverlayRect/ViewControlRect/LayoutCollapsedRect`，否则点击浮层会穿透到场景。`layoutOverlayCollapsed` 只由全景/收起/展开改，自测截全景后恢复 false。

## Next / needs

- 规划窗口请同步 `AGENTS.md` §5、`docs/ai/INDEX.md`、`docs/ai/ROADMAP.md` 的 Scene 当前状态（仍停在“只外置氛围/主光、下一步路灯”）；本窗口只维护 Scene/Tuning/root README + ART_STYLE。
- 未做：任意新道具种类添加、缩放/旋转 UI、多选/撤销栈、吸附步长自定义、固定建筑布局、逐灯参数、PostFx。建议先让用户用三图布局拖动/复制和全景检查实际喜爱地图，再决定下一片。
