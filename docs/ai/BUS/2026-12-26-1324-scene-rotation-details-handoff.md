---
from: scene
type: handoff
affects: Assets/Scripts/Modules/Scene/*, Tuning/README.md, README.md, docs/ai/ART_STYLE.md, docs/scene/*
verify: BuildAndRun.ps1 -NoRun -> EMBERLINE_BUILD_OK; -dev scene -scene-selftest -map street/hospital/store -> layoutHit all True, layout copied=True moved=True roundTrip=True rotated=True ... lightClone=True, camera all True, maps restored=True; 三图 -autopilot -showcase -> passed=True errorCount=0 shots=11 avgFps=48.0
---
## Summary

- **旋转已上线**：设计台选中物品后可 `Q` 左转 / `E` 右转 15°（按住 Shift 则 5°），或布局浮层「左转 / 右转」按钮；选中行实时显示 `YAW`。旋转调用 `SceneLayoutRuntime.SetLocalPose`：更新根 yaw、BoxCollider、FlowField obstacle、子灯光/模型与选择高亮矩形，`yaw` 写入现有 `scene_layout*.json` 的 overrides/copies（**schema 未变**）。副本沿用当前 yaw，可继续旋转；拖动取消（ESC）仍恢复原位置与原 yaw；`RotateSelectedLayout` 也置 dirty。
- **三图写实道具已补充**（`WorldBuilderDetails.cs`，partial WorldBuilder，所有道具已登记布局可点选/移动/旋转/复制）：
  - 街道 +6 组：`BusShelter`（顶棚/玻璃/木长椅/线路板/站牌/暖灯条）、`FireHydrant`、`StreetTrashBin`、`TrafficLight`（红黄绿灯+行人灯）、`UtilityBox`（双门/散热口/警示牌/导管）、`ParkingMeters`（3只）。布局项 33→39。
  - 医院 +6 组：`Ambulance`（车顶红十字/侧十字/警灯/车窗/轮毂，约2.3×4.85m）、`WaitingChairs`（4连候诊椅）、`Wheelchair`、`VendingMachine`（12 商品/键/投币/取货）、`OxygenTanks`（三瓶+阀/黄带）、`CrashCart`（三层抽屉/监护屏/除颤器/红包）。布局项 24→30。
  - 便利店 +7 组：`ShoppingCarts`（两辆套叠）、`BasketStack`（5层红/青篮）、`IceCreamFreezer`（透明玻璃盖+10桶）、`ATM`（屏/键盘/卡口/出钞）、`MagazineRack`（3层15本封面）、`WetFloorSign`、`StoreTrashBin`。布局项 26→33。
- 新道具中有碰撞的走 `ObstacleRoot`（可撞+nav），路灯/红绿灯/停车计时器等细杆和 `RegisterVisual` 仅 trigger 选择框；默认三图仍各 16 刷怪点，`-map`/主菜单地图选择与保存/重载/重置流程不变。新道具小发光面多为静态 HDR 材质，不新增点光源，默认灯光绑定仍街9/2/10、医院4/0/6、店7/0/7；`scene_design*.json` 未改。
- 自测扩展：复制后旋转 20° 并比对 JSON 内存往返 yaw；`layout ... rotated=True`。新增 `-scene-selftest` 近景截图 `scene_details_street/hospital/store.png`（`FocusMapView` 镜头只用于自测，不改变平台默认机位）；原 `scene_design_05_layout_edit` 现显示原物件移动 + 副本旋转20°/复制/选中高亮，全景与各图默认截图同步刷新。
- 文档更新 Scene README、Tuning README、根 README、ART_STYLE；docs/scene 9 张 Scene 预览/近景更新（含 `scene_details_*.png`）。

## Pitfalls

- 旋转只改 root yaw，不要单独转视觉子节点；`SceneLayoutItem`/BoxCollider/FlowField/灯光/highlight 都依赖同一 root。`SetLocalPose(..., rebuildNav=true)` 会清空再按所有布局项（含锁定 FireBarrel）重建障碍。`RemoveCopy` 仍回收克隆灯光；默认空布局下克隆与每个布局项各自在 `LayoutCombined` 下合批，新增布局项计数见 README。
- 测试时注意 `SceneLayoutSelftest` 会把 `layoutOverlayCollapsed` 收起后在结束前恢复；`FocusMapView` 只供自测截图，正式 UI 仍用默认机位/滚轮/右键/全景。Q/E 只在 `GUIUtility.keyboardControl==0` 且非拖动时触发，文本输入不抢键。
- 新道具 id 由 `ObstacleRoot`/`RegisterVisual` 名称生成并写入布局；改名称/删除会让旧用户布局 overrides 被忽略或 copies 来源丢失（warning）。继续加写实道具请放 `WorldBuilderDetails.cs` 并保持唯一名称与登记调用。
- 上一轮 commit `665fb05` 与本轮都因本机代理 `127.0.0.1:10810` 未监听 / 系统代理关闭、直连 GitHub 也失败而未能 push；`origin/main` 仍停在 `74dcb22`，本地 main 待推送（开工前 fetch 也失败）。恢复网络/代理后一次 `git push origin main` 即可推两枚提交；不要重写历史。

## Next / needs

- 规划窗口请同步 `AGENTS.md` §5、`docs/ai/INDEX.md`、`docs/ai/ROADMAP.md` 的 Scene 当前状态；本窗口未抢改规划卡。
- 未做：任意新道具种类 UI 添加、缩放/整体多选/撤销栈叠加、固定建筑/地形布局、逐灯参数、PostFx。建议让用户体验旋转与写实道具，再决定是否继续加种类或做固定布局。
