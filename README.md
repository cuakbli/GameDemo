# Emberline 0.0.5 · 余烬防线

俯视角波次生存射击 Demo。Unity 6000.3.26f1 / Built-in RP；场景、枪械、角色、音效全部运行时程序化生成。主入口是单个 exe 里的多个“模块表面”。

## 直接运行

- 游戏：`Build/Windows/Emberline.exe`
- 重新编译：双击 `一键编译并运行.bat`（仅编译加 `-NoRun`），或 `构建Windows版.bat`
- 日志：`Build/build.log`；成功标记 `EMBERLINE_BUILD_OK`

## 当前模块表面

### 游戏本体

主菜单「开始行动」进入正常对局；右侧「行动地点」可切 **街道 / 医院 / 便利店**（也可用 `-map street|hospital|store` 启动）。`WASD` 移动、鼠标瞄准、左键开火、右键精确瞄准、`1/2/3` 换枪、`R` 换弹、`Shift` 冲刺、`Esc` 暂停。

### 枪匠 / 枪械微调

- **枪匠工坊**：主菜单按钮，或 `tools/dev-gunsmith.bat`（`-dev gunsmith`）。3 槽 × 2 配件，点击安装/卸下，数值实时生效，PlayerPrefs 记住选择。
- **枪械微调平台**：双击 **`枪械微调平台.bat`**，或 `tools/dev-gun-tuner.bat` / `-dev gunsmith-tune`。
  - 基准：第三轮手枪 9 款、第一轮步枪 9 款、第一轮霰弹枪 9 款。
  - 左侧「编辑对象」可在 **枪体** 与 **补偿器 / 消焰器 / 扩容弹匣 / 快拔套 / 稳定枪托 / 冲击护木** 间切换。
  - 零件列表中文名；滑块右侧数字框可直接输入；支持整体缩放、位置、旋转、缩放、颜色、顶点编辑。
  - 右栏 **删除/隐藏此方块**（`hidden:true`）用于配件与原枪冲突；被测零件列表保留 `[隐]`，可恢复。
  - 保存写 `Tuning/gunsmith_model_tuning.json` 与 `Build/Windows/Tuning/gunsmith_model_tuning.json`。
  - **实战玩家三把枪已接 `pistol_r3_01` / `rifle_r1_01` / `shotgun_r1_01`**（variant 0 + 同一份 JSON）；配件要装上槽位才会在实战手中出现。
  - 界面图：`docs/gunsmith/tuner_preview_*.png`、`tuner_accessory_compensator.png`、`tuner_hidden_part.png`、`tuner_vertex_frustum.png`；当前模型总览 `docs/gunsmith/model_candidates_*.png`。

### 场景设计

- **场景设计台**：双击 **`场景设计平台.bat`**，或 `tools/dev-scene.bat` / `-dev scene`。
  - 三张地图实时切换：**街道 / 医院（急诊病区）/ 便利店（24H 货架卖场）**；页签行右侧「地图」按钮即可切换，`-map hospital` / `-map store` 也可直接打开对应图的设计台。切图只重建当前地图预览，不重启平台；有未保存修改时可选「保存并切换 / 放弃并切换 / 取消」。
  - 「氛围 / ATMOSPHERE」页：**浓雾颜色 / 雾起始 / 雾结束 / 环境光颜色 / 反射强度 / 月光颜色 / 月光强度 / 阴影强度 / 月光俯角 / 月光偏航**。
  - 「灯光 / LIGHTING」页：**路灯暖/冷色 + 亮度、楼宇窗灯暖/青/粉 + 亮度、霓虹粉/青/琥珀 + 亮度**；`#RRGGBB` 合法即生效，亮度可拖滑块或输入数字（0..4，默认 1）。
  - **布局编辑**：右侧预览左键点击物品选中（高亮边框）→ 按住左键拖动；`Q` / `E` 或浮层「左转 / 右转」旋转 15°（`Shift` 时 5°）；`Ctrl+D` /「复制选中」复制副本；浮层可「还原位置」（内置物品）/「删除副本」/「取消选择」。拖动/旋转会同步 collider/FlowField；`Shift` 拖动吸附 0.25m。可动物品包括车、箱、路障、轮胎堆、路锥、病床、转运床、护士站、药柜、货架、收银台、冷柜、货盘、路灯、灯牌等；地面/墙/楼群固定，燃烧火桶锁定不可选。
  - **写实补充**：街道新增公交候车亭、消防栓、红绿灯、配电箱、停车计时器、垃圾桶，以及出租车、皮卡、厢式送货车、厢式小货车 4 种新车型；医院新增救护车、候诊椅、轮椅、自动售货机、供氧瓶架、抢救车；便利店新增购物车、购物篮、冰激凌冷柜、ATM、杂志架、小心地滑牌、垃圾桶——都可选中、拖动、旋转与复制。街道最下方右侧两栋远景楼已移除，右下街景更开阔；便利店默认货架按对称四列、等距排对齐。
  - **视角**：预览内滚轮缩放（约 0.5–1.8x 距离），右键或中键拖动平移；`全景地图` 自动拉远并收起布局工具以完整观看地图，`复位` 回默认机位。关闭平台恢复主游戏相机。
  - 三张图各自保存独立调参与布局：街道 `Tuning/scene_design.json` + `scene_layout.json`、医院 `scene_design_hospital.json` + `scene_layout_hospital.json`、便利店 `scene_design_store.json` + `scene_layout_store.json`。`保存并应用` 同时写当前图调参与布局到工程根和 `Build/Windows/Tuning/`；`重新载入` 丢弃当前图未保存修改并重读两份；`重置默认` 同时恢复当前图默认调参与空布局（未保存）。
  - 界面图：`docs/scene/scene_design_preview.png`（街道默认）、`scene_design_live_preview.png`（仅内存临时改灯）、`scene_design_hospital.png`、`scene_design_store.png`、`scene_layout_edit.png`（复制/拖动/旋转）、`scene_whole_map.png`（全景）、`scene_details_street/hospital/store.png`（写实道具近景）、`scene_details_street_cars.png`（新车型近景）、`scene_tidy_hospital_saved.png` / `scene_tidy_store_saved.png`（当前已保存布局中的院区/杂志架整理）。主菜单「行动地点」见 `docs/scene/map_select_mainmenu.png`。

## 外置参数文件（不要随意覆盖用户调过的值）

- `Tuning/combat.json` — 战斗数值（瞄准规则 + 三把枪）。
- `Tuning/gunsmith_model_tuning.json` — 枪体 / 配件的逐零件参数与顶点、颜色、隐藏。
- `Tuning/scene_design.json` / `scene_design_hospital.json` / `scene_design_store.json` — 三图各自的雾、环境光、月光、路灯/窗灯/霓虹色板与亮度。
- `Tuning/scene_layout.json` / `scene_layout_hospital.json` / `scene_layout_store.json` — 三图各自可移动道具的覆盖位置/旋转与副本（`overrides[]`/`copies[]`，含 `yaw`）。

详细字段与读写规则见 `Tuning/README.md` 和 `docs/ai/TUNING_PLAN.md`。

## 源码布局

```text
Assets/Scripts/
├─ Core/        GameBootstrap、GameManager、CameraController、PostFx、Tuning…
├─ Gameplay/    PlayerController、WeaponController、WaveDirector、WeaponDefinitions…
├─ Art/         CharacterFactory、FxManager、Art 原语/材质工厂…
├─ UI/          GameHud、UiKit
└─ Modules/
   ├─ Gunsmith/  枪匠工坊 + 枪械微调平台（模型库、GunsmithVisuals、GunModelTuning、GunsmithDevMode）
   └─ Scene/     WorldBuilder（+Maps）、SceneLayoutTuning/Runtime（布局）、EnvironmentCombiner、SceneMapCatalog/Switcher、SceneDesignTuning、SceneLightingPalette、SceneDesignMode
```

每个模块的 AI 合同在同目录 `README.md`。构建、入口、约束和给下一个对话窗口的启动方式见 `AGENTS.md` 与 `docs/ai/INDEX.md`。模块间消息在 `docs/ai/BUS/`。

## Git 与账号

本机已安装 Git，工程已在 `Demo_0.0.5` 初始化 `main` 分支并提交，且已推送到 GitHub。GitHub 主页：https://github.com/cuakbli ，仓库：https://github.com/cuakbli/GameDemo.git 。旧版基线 zip 仍在 `snapshots/`：`before_scene_module`（旧长文档也在其中）、`after_scene_module`。
