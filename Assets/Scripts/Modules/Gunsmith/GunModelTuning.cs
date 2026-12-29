using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Emberline.Gunsmith
{
    /// <summary>单个零件的微调覆盖值；全部是相对于基准枪模的增量/倍率。</summary>
    [Serializable]
    public class GunPartTune
    {
        public string name = "";
        public Vector3 pos = Vector3.zero;
        public Vector3 rot = Vector3.zero;
        public Vector3 scale = Vector3.one;
        public string color = "";
        public bool vertexEdit = false;
        public Vector3[] verts = new Vector3[0];
        public bool hidden = false;
    }

    /// <summary>单个候选枪型的微调覆盖值。id 形如 pistol_r3_01 / rifle_r1_01 / shotgun_r1_01。</summary>
    [Serializable]
    public class GunModelTune
    {
        public string id = "";
        public Vector3 scale = Vector3.one;
        public GunPartTune[] parts = new GunPartTune[0];
    }

    [Serializable]
    public class GunModelTuneFile
    {
        public int schema = 1;
        public string note = "Emberline 枪械微调平台：pos 为位置偏移（米），rot 为旋转增量（度），scale 为倍率，color 为 #RRGGBB；vertexEdit=true 时 verts 为 8 个顶点（局部网格坐标，Cube 默认 ±0.5，可用平台按厘米编辑）；hidden=true 时隐藏/删除该方块。枪械调参键如 pistol_r3_01，配件调参键为 <枪械键>_acc_<配件id>（如 pistol_r3_01_acc_compensator）。枪匠/微调预览与实战的三把 01 款都会读取本文件；02–09 已停用，旧键保留不删。空值/未出现的 id 使用默认模型。";
        public GunModelTune[] models = new GunModelTune[0];
    }

    /// <summary>
    /// 枪械微调的外部参数存储（Tuning/gunsmith_model_tuning.json）。
    /// GunsmithModelLibrary 只负责基准几何；所有用户手动微调都在这里序列化，
    /// 平台和枪匠预览在 Build 之后调用 Apply(...) 叠加覆盖。
    /// </summary>
    public static class GunModelTuning
    {
        public const string FileName = "gunsmith_model_tuning.json";
        public const string Note = "Emberline 枪械微调平台：pos 为位置偏移（米），rot 为旋转增量（度），scale 为倍率，color 为 #RRGGBB；vertexEdit=true 时 verts 为 8 个顶点（局部网格坐标，Cube 默认 ±0.5，可用平台按厘米编辑）；hidden=true 时隐藏/删除该方块。枪械调参键如 pistol_r3_01，配件调参键为 <枪械键>_acc_<配件id>（如 pistol_r3_01_acc_compensator）。枪匠/微调预览与实战的三把 01 款都会读取本文件；02–09 已停用，旧键保留不删。空值/未出现的 id 使用默认模型。";

        static readonly int[] BoxTris =
        {
            3,6,2, 3,7,6,
            0,5,4, 0,1,5,
            1,6,5, 1,2,6,
            0,7,3, 0,4,7,
            0,2,1, 0,3,2,
            4,5,6, 4,6,7
        };

        /// <summary>Cube 的 8 个角（局部网格坐标 ±0.5）。顺序：后下左、后下右、后上右、后上左、前下左、前下右、前上右、前上左。</summary>
        public static Vector3[] DefaultCubeVerts()
        {
            return new[]
            {
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f),
                new Vector3(0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f),
                new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f),
                new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f)
            };
        }

        public static readonly string[] VertexLabels = { "后下左", "后下右", "后上右", "后上左", "前下左", "前下右", "前上右", "前上左" };

        // 平台/文档/零件列表共用：英文零件名 -> 中文名称（未收录的英文名仍会显示）。
        public static readonly Dictionary<string, string> PartChinese = new Dictionary<string, string>
        {
            {"AutoBarrel","自动枪管"},{"Barrel","枪管"},{"BarrelL","左枪管"},{"BarrelR","右枪管"},{"BarrelDot","枪管点"},{"BarrelRib","枪口肋条"},
            {"Bayonet","刺刀"},{"BayonetHilt","刺刀座"},{"BipodLegL","两脚架左腿"},{"BipodLegR","两脚架右腿"},{"Body","枪身"},{"BoxMag","盒式弹匣"},
            {"BullBody","无托枪身"},{"BullpupBody","无托枪身"},{"ButtPad","托底垫"},{"CarryHandle","提把"},{"CheekPad","贴腮垫"},{"CheekRest","贴腮托"},
            {"Coil1","线圈1"},{"Coil2","线圈2"},{"Coil3","线圈3"},{"CoilA","线圈A"},{"CoilB","线圈B"},{"CoilC","线圈C"},
            {"CompactGripBase","紧凑握把底座"},{"CompactSlide","紧凑滑套"},{"Compensator","补偿器"},
            {"CoolingFinA","散热片A"},{"CoolingFinB","散热片B"},{"CoolingFinC","散热片C"},{"Crown","枪口冠"},
            {"CutRimL","左枪口切环"},{"CutRimR","右枪口切环"},{"Cylinder","转轮弹巢"},{"CylinderBand","转轮带"},{"DrumHub","弹鼓轴盖"},
            {"DrumMag","弹鼓"},{"DrumMagazine","弹鼓"},{"DustCover","防尘盖"},{"EjectorRod","退壳杆"},{"Emitter","发射口"},
            {"EnergyCellL","左能量电池"},{"EnergyCellR","右能量电池"},{"EnergyCore","能量核心"},{"ExtMag","加长弹匣"},{"ExtendedMag","加长弹匣"},
            {"FlushCompRing","齐平补偿环"},{"FlushCompSlot","齐平泄气槽"},{"FlushCrown","齐平枪口冠"},{"FlushMuzzleGlow","齐平枪口辉光"},{"ForeEnd","前护木"},{"Forend","前护木"},
            {"ForeGrip","前握把"},{"Frame","枪身框架"},{"FrontBead","前珠准星"},{"FrontDot","准星亮点"},{"FrontGlow","准星辉光"},{"FrontSight","准星"},
            {"GasBlock","导气箍"},{"GasTube","导气管"},{"GrenadeGuard","榴弹护手"},{"GrenadeRound","榴弹"},{"GrenadeTube","榴弹发射管"},
            {"Grip","握把"},{"GripBand","握把木带"},{"GripBase","握把底座"},{"GripCap","握把底盖"},{"GripGlow","握把辉光"},{"GripLine","握把纹路"},{"GripMedal","握把徽章"},
            {"Hammer","击锤"},{"Handguard","护木"},{"HandguardSlotA","护木槽A"},{"HandguardSlotB","护木槽B"},{"HandguardTop","上护木"},{"HeatShield","隔热罩"},
            {"HeavyBarrel","重枪管"},{"HeavySlide","重型滑套"},{"Lever","杠杆"},{"LeverLoopBottom","杠杆下环"},{"LeverLoopFront","杠杆前环"},{"LeverLoopRear","杠杆后环"},
            {"LighteningSlot","减重槽"},{"LighteningSlot2","减重槽2"},{"LighteningSlotL","左侧减重槽"},{"LighteningSlotR","右侧减重槽"},
            {"LongBarrel","长枪管"},{"LongSlide","长滑套"},{"Mag","弹匣"},{"MagBand","弹匣束带"},{"MagGlow","弹匣辉光"},{"MagTip","弹匣前段"},
            {"MagTube","弹仓管"},{"MatchedRib","双管肋条"},{"Muzzle","枪口"},{"MuzzleBrake","枪口制退器"},{"Optic","光学瞄具"},{"OpticLens","光学镜片"},
            {"PlasmaRingA","等离子环A"},{"PlasmaRingB","等离子环B"},{"PlasmaRingC","等离子环C"},{"Pump","泵动护木"},{"PumpBlock","泵动块"},{"PumpRibA","泵动纹A"},{"PumpRibB","泵动纹B"},
            {"PulseCoilA","脉冲线圈A"},{"PulseCoilB","脉冲线圈B"},{"Rail","导轨"},{"RearSight","照门"},{"Receiver","机匣"},{"RedDot","红点镜"},{"RedDotLens","红点镜片"},
            {"RevolverBarrel","转轮枪管"},{"Rib","肋条"},{"Scope","瞄准镜"},{"ScopeLens","瞄准镜镜头"},{"ScopeRingA","镜环A"},{"ScopeRingB","镜环B"},
            {"ShieldHoleA","隔热罩孔A"},{"ShieldHoleB","隔热罩孔B"},{"ShieldHoleC","隔热罩孔C"},{"ShortBarrel","短枪管"},{"ShortGrip","短握把"},{"ShortHandguard","短护木"},{"ShortSlide","短滑套"},{"Shroud","护罩"},
            {"SideGlow","侧面灯条"},{"SideGlowL","左侧灯条"},{"SideGlowR","右侧灯条"},{"Sight","瞄具"},{"Slide","滑套"},{"SlideStripeA","滑套条纹A"},{"SlideStripeB","滑套条纹B"},
            {"Stock","枪托"},{"StockBarA","托杆A"},{"StockBarB","托杆B"},{"StockBottom","托下梁"},{"StockPad","托垫"},{"StockRodA","托杆A"},{"StockRodB","托杆B"},{"StockTop","托上梁"},{"StockTube","伸缩托管"},
            {"StubBarrelL","左短枪管"},{"StubBarrelR","右短枪管"},{"Suppressor","消音器"},{"SuppressorCollar","消音器卡环"},{"TopOptic","顶部瞄具"},{"TopRail","顶部导轨"},
            {"TrapezoidButtPad","梯形托底垫"},{"TriButtPad","梯形托底垫"},{"Trigger","扳机"},{"TriggerGuard","扳机护圈"},{"TubeMag","管式弹仓"},
            {"TwinTriggerA","左扳机"},{"TwinTriggerB","右扳机"},{"WideShroud","宽护罩"},{"WoodGrip","木握把"},{"TrapezoidStock","梯形枪托"},
            {"MuzzleCompensatorAnchor","补偿器底座"},{"MuzzleFlashHiderAnchor","消焰器底座"},{"ShotgunShellCarrierAnchor","霰弹弹托底座"},{"MagazineExtendedAnchor","扩容弹匣底座"},{"SpeedloaderAnchor","快拔套底座"},{"StabilizerAnchor","稳定枪托底座"},{"BreacherSupportAnchor","冲击护木底座"},
            {"gm_comp_body","补偿器主体"},{"gm_comp_ring","补偿器识别环"},{"gm_comp_port_top","补偿器上泄气口"},{"gm_comp_port_bottom","补偿器下泄气口"},
            {"gm_flash_body","消焰筒"},{"gm_flash_collar","消焰器卡环"},{"gm_flash_prong_top","消焰器上分叉"},{"gm_flash_prong_bottom","消焰器下分叉"},{"gm_flash_prong_left","消焰器左分叉"},{"gm_flash_prong_right","消焰器右分叉"},
            {"gm_ext_shell_carrier","霰弹弹托"},{"gm_ext_shell_0","霰弹1"},{"gm_ext_shell_1","霰弹2"},{"gm_ext_shell_2","霰弹3"},{"gm_ext_shell_3","霰弹4"},{"gm_ext_mag_body","扩容弹匣体"},{"gm_ext_mag_band","扩容弹匣带"},
            {"gm_speed_left","快拔套左片"},{"gm_speed_right","快拔套右片"},{"gm_speed_front","快拔套前片"},
            {"gm_stab_pistol_brace","手枪后托支架"},{"gm_stab_pistol_pad","手枪后托垫"},{"gm_stab_butt","长枪后托体"},{"gm_stab_butt_pad","后托缓冲垫"},{"gm_stab_cheek","贴腮板"},
            {"gm_breacher_guard","冲击护木块"},{"gm_breacher_stripe","冲击护木条"},
            // 新配件锚点（12-29）
            {"MuzzleSuppressorAnchor","普通消音器底座"},{"MuzzleSuppressorHeavyAnchor","加强消音器底座"},{"ShotgunChokeAnchor","霰弹收束器底座"},
            {"MagazineBasepadAnchor","加长底板底座"},{"MagazineLongAnchor","加长弹匣底座"},{"MagazineShortAnchor","短弹匣底座"},{"MagazinePolymerAnchor","塑料弹匣底座"},
            {"PistolGripAnchor","手枪握把底座"},{"PistolFiberSightAnchor","光纤机瞄底座"},
            {"PistolRedDotAnchor","手枪红点镜底座"},{"RifleRedDotAnchor","步枪红点镜底座"},{"RifleHoloAnchor","步枪全息镜底座"},{"RifleScopeAnchor","步枪瞄准镜底座"},{"RiflePrismAnchor","步枪棱镜底座"},
            {"ShotgunRedDotAnchor","霰弹红点镜底座"},{"ShotgunHoloAnchor","霰弹全息镜底座"},{"ShotgunScopeAnchor","霰弹瞄准镜底座"},{"ShotgunPrismAnchor","霰弹棱镜底座"},
            {"SlideWindowAnchor","套筒开窗底座"},{"SlideHandleAnchor","套筒拉柄底座"},{"SlideLongAnchor","加长套筒底座"},
            {"StockButtpadAnchor","枪托垫片底座"},{"StockFoldingAnchor","折叠枪托底座"},{"StockTelescopicAnchor","伸缩枪托底座"},{"StockBullpupAnchor","无托底座"},{"StockSkeletonAnchor","镂空枪托底座"},
            {"SideLightAnchor","侧挂手电底座"},{"SideLaserAnchor","侧挂激光底座"},{"SideLightLaserAnchor","侧挂灯+激光底座"},
            {"UnderLightAnchor","下挂手电底座"},{"UnderLaserAnchor","下挂激光底座"},{"UnderLightLaserAnchor","下挂灯+激光底座"},
            {"HandstopAnchor","阻手器底座"},{"ForegripVerticalAnchor","垂直握把底座"},{"ForegripShortAnchor","垂直短握把底座"},{"ForegripAngledAnchor","斜角握把底座"},{"ForegripErgoAnchor","人体工程握把底座"},{"BayonetAnchor","刺刀底座"},
            // 新配件零件
            {"gm_supp_body","普通消音器筒身"},{"gm_supp_collar","普通消音器卡环"},{"gm_supp_band1","普通消音器识别环"},{"gm_supp_cap","普通消音器端盖"},
            {"gm_supph_body","加强消音器方筒"},{"gm_supph_collar","加强消音器卡环"},{"gm_supph_cap","加强消音器端盖"},
            {"gm_choke_body","收束器主体"},{"gm_choke_ring","收束器识别环"},{"gm_choke_port_top","收束器上泄气口"},{"gm_choke_port_bottom","收束器下泄气口"},
            {"gm_basepad_plate","加长底板"},{"gm_basepad_rib","加长底板防滑条"},{"gm_basepad_grip","加长底板握持块"},
            {"gm_longmag_body","加长弹匣体"},{"gm_longmag_band","加长弹匣带"},{"gm_longmag_cap","加长弹匣底盖"},
            {"gm_shortmag_body","短弹匣体"},{"gm_shortmag_band","短弹匣束带"},{"gm_shortmag_cap","短弹匣底盖"},
            {"gm_polymag_body","塑料弹匣体"},{"gm_polymag_cap","塑料弹匣底盖"},
            {"gm_grip_wood_core","木制握把主体"},{"gm_grip_wood_band_top","木握把上箍"},{"gm_grip_wood_band_mid","木握把中箍"},{"gm_grip_wood_medal","木握把徽章"},{"gm_grip_wood_panel_l","木握把左护片"},{"gm_grip_wood_panel_r","木握把右护片"},
            {"gm_grip_poly_core","塑料握把主体"},{"gm_grip_poly_front","塑料握把前护面"},{"gm_grip_poly_back","塑料握把后护面"},
            {"gm_grip_comp_core","竞技握把主体"},{"gm_grip_comp_beavertail","竞技握把护尾"},{"gm_grip_comp_accent_l","竞技握把左饰条"},{"gm_grip_comp_accent_r","竞技握把右饰条"},{"gm_grip_comp_base","竞技握把底托"},
            {"gm_fiber_front_post","光纤前准星"},{"gm_fiber_front_dot","光纤前点"},{"gm_fiber_rear_base","光纤照门座"},{"gm_fiber_rear_dot_l","光纤左照门点"},{"gm_fiber_rear_dot_r","光纤右照门点"},
            {"gm_reddot_base","红点镜底座"},{"gm_reddot_body","红点镜壳"},{"gm_reddot_lens","红点镜片"},{"gm_reddot_hood","红点镜护罩"},{"gm_reddot_dial","红点镜旋钮"},
            {"gm_holo_base","全息镜底座"},{"gm_holo_body","全息镜壳"},{"gm_holo_lens","全息镜片"},{"gm_holo_hood","全息左护框"},{"gm_holo_hood_r","全息右护框"},{"gm_holo_ring","全息分划环"},
            {"gm_scope_base","瞄准镜底座"},{"gm_scope_ring_a","瞄准镜后环"},{"gm_scope_ring_b","瞄准镜前环"},{"gm_scope_tube","瞄准镜筒身"},{"gm_scope_bell","瞄准镜物镜罩"},{"gm_scope_lens","瞄准镜镜头"},{"gm_scope_turret","瞄准镜旋钮"},{"gm_scope_accent","瞄准镜识别环"},
            {"gm_prism_base","棱镜底座"},{"gm_prism_body","棱镜镜壳"},{"gm_prism_tube","棱镜筒身"},{"gm_prism_lens","棱镜镜片"},{"gm_prism_ridge","棱镜顶脊"},{"gm_prism_knob","棱镜旋钮"},
            {"gm_slidewin_side_l","套筒开窗左护条"},{"gm_slidewin_side_r","套筒开窗右护条"},
            {"gm_slidehandle_base","套筒拉柄座"},{"gm_slidehandle_knob","套筒拉柄"},{"gm_slidehandle_cap","套筒拉柄端帽"},{"gm_slidehandle_serration","套筒拉柄防滑纹"},
            {"gm_slidelong_sleeve","加长套筒套筒体"},{"gm_slidelong_top","加长套筒顶板"},{"gm_slidelong_cut_l","加长套筒左开窗"},{"gm_slidelong_cut_r","加长套筒右开窗"},{"gm_slidelong_rib","加长套筒肋条"},{"gm_slidelong_muzzle_sleeve","加长套筒前端套"},
            {"gm_buttpad_core","枪托垫片主体"},{"gm_buttpad_ridge","枪托垫片缓冲棱"},{"gm_buttpad_soft","枪托垫片软垫"},
            {"gm_fold_hinge","折叠铰链"},{"gm_fold_pin","折叠销轴"},{"gm_fold_top","折叠托上梁"},{"gm_fold_bottom","折叠托下梁"},{"gm_fold_brace","折叠托斜撑"},{"gm_fold_pad","折叠托垫"},
            {"gm_tel_mount","伸缩托座"},{"gm_tel_tube","伸缩托管"},{"gm_tel_rod","伸缩托杆"},{"gm_tel_cheek","伸缩托贴腮"},{"gm_tel_pad","伸缩托垫"},
            {"gm_bull_body","无托枪身"},{"gm_bull_cheek","无托贴腮"},{"gm_bull_pad","无托托垫"},{"gm_bull_accent","无托饰条"},{"gm_bull_vent","无托散热槽"},
            {"gm_skel_top","镂空托上梁"},{"gm_skel_bottom","镂空托下梁"},{"gm_skel_rear","镂空托尾框"},{"gm_skel_diag","镂空托斜撑"},{"gm_skel_pad","镂空托垫"},
            {"gm_sidelight_mount","侧挂手电座"},{"gm_sidelight_body","侧挂手电筒身"},{"gm_sidelight_lens","侧挂手电镜片"},{"gm_sidelight_ring","侧挂手电识别环"},{"gm_sidelight_cap","侧挂手电尾盖"},
            {"gm_sidelaser_mount","侧挂激光座"},{"gm_sidelaser_body","侧挂激光壳体"},{"gm_sidelaser_emitter","侧挂激光发射口"},{"gm_sidelaser_beam","侧挂激光束"},{"gm_sidelaser_switch","侧挂激光开关"},
            {"gm_sidell_mount","侧挂灯+激光座"},{"gm_sidell_body","侧挂灯+激光壳体"},{"gm_sidell_lamp","侧挂灯镜头"},{"gm_sidell_laser","侧挂激光发射口"},{"gm_sidell_beam","侧挂激光束"},{"gm_sidell_accent","侧挂灯+激光饰条"},
            {"gm_underlight_mount","下挂手电座"},{"gm_underlight_body","下挂手电筒身"},{"gm_underlight_lens","下挂手电镜片"},{"gm_underlight_rail","下挂手电导轨"},
            {"gm_underlaser_mount","下挂激光座"},{"gm_underlaser_body","下挂激光壳体"},{"gm_underlaser_emitter","下挂激光发射口"},{"gm_underlaser_beam","下挂激光束"},{"gm_underlaser_switch","下挂激光开关"},
            {"gm_underll_mount","下挂灯+激光座"},{"gm_underll_body","下挂灯+激光壳体"},{"gm_underll_lamp","下挂灯镜头"},{"gm_underll_laser","下挂激光发射口"},{"gm_underll_beam","下挂激光束"},{"gm_underll_accent","下挂灯+激光饰条"},
            {"gm_handstop_rail","阻手器导轨"},{"gm_handstop_block","阻手器块"},{"gm_handstop_stripe","阻手器饰条"},
            {"gm_fgv_rail","垂直握把导轨"},{"gm_fgv_grip","垂直握把体"},{"gm_fgv_band","垂直握把束带"},{"gm_fgv_cap","垂直握把底盖"},
            {"gm_fgs_rail","垂直短握把导轨"},{"gm_fgs_grip","垂直短握把体"},{"gm_fgs_band","垂直短握把束带"},
            {"gm_fga_rail","斜角握把导轨"},{"gm_fga_grip","斜角握把体"},{"gm_fga_band","斜角握把束带"},
            {"gm_fge_rail","人体工程握把导轨"},{"gm_fge_upper","人体工程握把上体"},{"gm_fge_lower","人体工程握把下体"},{"gm_fge_accent_l","人体工程握把左饰条"},{"gm_fge_accent_r","人体工程握把右饰条"},{"gm_fge_thumb","人体工程握把拇指托"},
            {"gm_bayonet_mount","刺刀座"},{"gm_bayonet_guard","刺刀护手"},{"gm_bayonet_blade","刺刀刀身"},{"gm_bayonet_fullering","刺刀血槽"},{"gm_bayonet_tip","刺刀刀尖"}
        };

        public static string ChinesePartName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (PartChinese.TryGetValue(name, out string cn)) return cn;
            // 带序号的重复零件（散热肋/防滑纹等）用前缀兜底，避免列表里只显示英文。
            string suffix = name.Length > 0 && char.IsDigit(name[name.Length - 1]) ? name.Substring(name.Length - 1) : "";
            if (name.StartsWith("gm_supph_rib_top")) return "加强消音器上散热肋" + suffix;
            if (name.StartsWith("gm_supph_rib_side_l")) return "加强消音器左散热肋" + suffix;
            if (name.StartsWith("gm_supph_rib_side")) return "加强消音器右散热肋" + suffix;
            if (name.StartsWith("gm_polymag_rib")) return "塑料弹匣加强肋" + suffix;
            if (name.StartsWith("gm_grip_poly_stipple_l")) return "塑料握把左防滑纹" + suffix;
            if (name.StartsWith("gm_grip_poly_stipple_r")) return "塑料握把右防滑纹" + suffix;
            if (name.StartsWith("gm_grip_comp_rib")) return "竞技握把防滑棱" + suffix;
            if (name.StartsWith("gm_slidewin_dark")) return "套筒开窗孔" + suffix;
            if (name.StartsWith("gm_slidewin_rim_top")) return "套筒开窗上沿" + suffix;
            if (name.StartsWith("gm_slidewin_rim_bottom")) return "套筒开窗下沿" + suffix;
            if (name.StartsWith("gm_tel_notch")) return "伸缩托调节齿" + suffix;
            return name;
        }

        static List<GunModelTune> models;
        static bool loaded;

        public static string LoadedFrom { get; private set; }

        public static string Key(WeaponId id, int variant)
        {
            int v = variant % GunsmithModelLibrary.VariantsPerGun;
            if (v < 0) v += GunsmithModelLibrary.VariantsPerGun;
            string gun = id == WeaponId.Pistol ? "pistol" : id == WeaponId.Rifle ? "rifle" : "shotgun";
            string round = id == WeaponId.Pistol ? "r3" : "r1";
            return gun + "_" + round + "_" + (v + 1).ToString("00");
        }

        /// <summary>配件微调的独立键：同一枪体/方案号下按配件 id 保存，如 pistol_r3_01_acc_compensator。</summary>
        public static string AccessoryKey(WeaponId id, int variant, string accessoryId)
        {
            return Key(id, variant) + "_acc_" + accessoryId;
        }

        static List<string> TuningDirs()
        {
            List<string> dirs = new List<string>();
            string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tuning"));
            string sourceDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Tuning"));
            if (Directory.Exists(buildDir)) dirs.Add(buildDir);
            if (Directory.Exists(sourceDir) && !dirs.Contains(sourceDir)) dirs.Add(sourceDir);
            if (dirs.Count == 0) dirs.Add(buildDir);
            return dirs;
        }

        public static string[] KnownPaths()
        {
            List<string> dirs = TuningDirs();
            string[] paths = new string[dirs.Count];
            for (int i = 0; i < dirs.Count; i++) paths[i] = Path.Combine(dirs[i], FileName);
            return paths;
        }

        public static void EnsureLoaded()
        {
            if (loaded) return;
            Reload();
        }

        public static void Reload()
        {
            models = new List<GunModelTune>();
            loaded = true;
            LoadedFrom = "";
            List<string> dirs = TuningDirs();
            for (int i = 0; i < dirs.Count; i++)
            {
                string path = Path.Combine(dirs[i], FileName);
                if (!File.Exists(path)) continue;
                try
                {
                    string json = File.ReadAllText(path);
                    GunModelTuneFile file = JsonUtility.FromJson<GunModelTuneFile>(json);
                    if (file != null && file.models != null)
                    {
                        for (int m = 0; m < file.models.Length; m++) AddSanitized(file.models[m]);
                    }
                    LoadedFrom = path;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[GunModelTuning] 读取失败，使用空覆盖：" + path + " :: " + e.Message);
                }
                break;
            }
        }

        static void AddSanitized(GunModelTune m)
        {
            if (m == null || string.IsNullOrEmpty(m.id)) return;
            if (m.scale == Vector3.zero) m.scale = Vector3.one;
            if (m.parts == null) m.parts = new GunPartTune[0];
            for (int i = 0; i < m.parts.Length; i++)
            {
                GunPartTune p = m.parts[i];
                if (p == null) continue;
                    if (p.scale == Vector3.zero) p.scale = Vector3.one;
                    if (p.name == null) p.name = "";
                    if (p.color == null) p.color = "";
                    if (p.verts == null) p.verts = new Vector3[0];
                    if (p.vertexEdit && p.verts.Length != 8) p.verts = DefaultCubeVerts();
                    if (!p.vertexEdit) p.verts = new Vector3[0];
            }
            for (int i = 0; i < models.Count; i++)
                if (models[i].id == m.id) { models[i] = m; return; }
            models.Add(m);
        }

        public static GunModelTune Find(string key)
        {
            EnsureLoaded();
            for (int i = 0; i < models.Count; i++)
                if (models[i].id == key) return models[i];
            return null;
        }

        public static GunModelTune GetOrCreate(string key)
        {
            GunModelTune m = Find(key);
            if (m != null) return m;
            m = new GunModelTune { id = key };
            models.Add(m);
            return m;
        }

        public static GunPartTune FindPart(GunModelTune model, string partName)
        {
            if (model == null || model.parts == null || string.IsNullOrEmpty(partName)) return null;
            for (int i = 0; i < model.parts.Length; i++)
                if (model.parts[i] != null && model.parts[i].name == partName) return model.parts[i];
            return null;
        }

        public static GunPartTune GetOrCreatePart(GunModelTune model, string partName)
        {
            GunPartTune p = FindPart(model, partName);
            if (p != null) return p;
            p = new GunPartTune { name = partName };
            List<GunPartTune> list = new List<GunPartTune>(model.parts ?? new GunPartTune[0]);
            list.Add(p);
            model.parts = list.ToArray();
            return p;
        }

        public static void RemovePart(GunModelTune model, string partName)
        {
            if (model == null || model.parts == null) return;
            List<GunPartTune> list = new List<GunPartTune>(model.parts);
            list.RemoveAll(p => p == null || p.name == partName);
            model.parts = list.ToArray();
        }

        public static void RemoveModel(string key)
        {
            EnsureLoaded();
            models.RemoveAll(m => m.id == key);
        }

        static bool Near(Vector3 a, Vector3 b) { return (a - b).sqrMagnitude < 1e-10f; }

        static bool IsDefaultPart(GunPartTune p)
        {
            return p == null || (Near(p.pos, Vector3.zero) && Near(p.rot, Vector3.zero) && Near(p.scale, Vector3.one) && string.IsNullOrEmpty(p.color) && !p.vertexEdit && !p.hidden);
        }

        static bool IsDefaultModel(GunModelTune m)
        {
            if (!Near(m.scale, Vector3.one)) return false;
            if (m.parts == null) return true;
            for (int i = 0; i < m.parts.Length; i++) if (!IsDefaultPart(m.parts[i])) return false;
            return true;
        }

        /// <summary>写回所有运行时可用的 Tuning 目录（Build/Windows/Tuning 与工程根 Tuning 同时保留）。</summary>
        public static bool Save()
        {
            EnsureLoaded();
            try
            {
                List<GunModelTune> keep = new List<GunModelTune>();
                for (int i = 0; i < models.Count; i++)
                    if (!IsDefaultModel(models[i])) keep.Add(models[i]);
                GunModelTuneFile file = new GunModelTuneFile { schema = 1, note = Note, models = keep.ToArray() };
                string json = JsonUtility.ToJson(file, true);
                List<string> dirs = TuningDirs();
                for (int i = 0; i < dirs.Count; i++)
                {
                    Directory.CreateDirectory(dirs[i]);
                    File.WriteAllText(Path.Combine(dirs[i], FileName), json);
                }
                LoadedFrom = Path.Combine(dirs[0], FileName);
                Debug.Log("[GunModelTuning] saved models=" + keep.Count + " -> " + LoadedFrom);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[GunModelTuning] 保存失败：" + e.Message);
                return false;
            }
        }

        public static string SaveSummary()
        {
            EnsureLoaded();
            int count = 0;
            for (int i = 0; i < models.Count; i++) if (!IsDefaultModel(models[i])) count++;
            return "已保存 " + count + " 个改过的型号 → " + (string.IsNullOrEmpty(LoadedFrom) ? "Tuning/" + FileName : LoadedFrom);
        }

        /// <summary>把 JSON 覆盖叠加到刚 Build 出的基准枪模（位置加、旋转乘、缩放乘、颜色用 MaterialPropertyBlock）。</summary>
        public static void Apply(WeaponRig rig, WeaponId id, int variant)
        {
            ApplyKey(rig, Key(id, variant));
        }

        /// <summary>按完整调参键应用（也用于配件微调，配件根由 GunsmithVisuals 构建）。</summary>
        public static void ApplyKey(WeaponRig rig, string key)
        {
            EnsureLoaded();
            GunModelTune model = Find(key);
            if (model == null || rig == null || rig.root == null) return;
            Transform root = rig.root;
            if (!Near(model.scale, Vector3.one)) root.localScale = Vector3.Scale(root.localScale, model.scale);
            if (model.parts == null) return;
            for (int i = 0; i < model.parts.Length; i++)
            {
                GunPartTune part = model.parts[i];
                if (part == null || string.IsNullOrEmpty(part.name)) continue;
                Transform[] all = root.GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < all.Length; j++)
                {
                    Transform t = all[j];
                    if (t == root || t.name != part.name) continue;
                    if (part.hidden)
                    {
                        if (t.gameObject.activeSelf) t.gameObject.SetActive(false);
                        continue;
                    }
                    t.localPosition += part.pos;
                    t.localRotation = t.localRotation * Quaternion.Euler(part.rot);
                    t.localScale = Vector3.Scale(t.localScale, part.scale);
                    if (!string.IsNullOrEmpty(part.color) && ColorUtility.TryParseHtmlString(part.color.StartsWith("#") ? part.color : "#" + part.color, out Color c))
                    {
                        Renderer[] rs = t.GetComponents<Renderer>();
                        for (int r = 0; r < rs.Length; r++)
                        {
                            Renderer rend = rs[r];
                            MaterialPropertyBlock block = new MaterialPropertyBlock();
                            rend.GetPropertyBlock(block);
                            block.SetColor("_Color", c);
                            Material mat = rend.sharedMaterial;
                            if (mat != null && mat.HasProperty("_EmissionColor"))
                            {
                                Color em = mat.GetColor("_EmissionColor");
                                if (em.maxColorComponent > 0.01f) block.SetColor("_EmissionColor", c * em.maxColorComponent);
                            }
                            rend.SetPropertyBlock(block);
                            }
                        }
                        if (part.vertexEdit && part.verts != null && part.verts.Length == 8) ApplyBoxVertices(t, part.verts);
                    }
                }
            }

        /// <summary>把 8 个角做成 36 顶点/12 三角面的实体（每面独立法线，保留当前材质）。</summary>
        static void ApplyBoxVertices(Transform t, Vector3[] corners)
        {
            MeshFilter mf = t.GetComponent<MeshFilter>();
            if (mf == null) return;
            Vector3[] v = new Vector3[36];
            for (int i = 0; i < 12; i++)
            {
                v[i * 3] = corners[BoxTris[i * 3]];
                v[i * 3 + 1] = corners[BoxTris[i * 3 + 1]];
                v[i * 3 + 2] = corners[BoxTris[i * 3 + 2]];
            }
            Mesh mesh = new Mesh();
            mesh.name = "TunedBox_" + t.name;
            mesh.vertices = v;
            int[] tris = new int[36];
            for (int i = 0; i < 36; i++) tris[i] = i;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
        }
    }
}
