using System.Collections.Generic;
using UnityEngine;

namespace Emberline.Gunsmith
{
    /// <summary>单把枪的一个槽位：Index 是持久化/兼容用的槽位下标；SlotsFor 返回的数组顺序是 UI 显示顺序。</summary>
    public sealed class GunSlotDef
    {
        public int Index;
        public string Id;
        public string Name;
        public bool LegacyCompat;
    }

    /// <summary>一个可安装配件。Id 全局唯一；旧 6 件保持 Index=0..5、原 Id / 原效果不变。</summary>
    public sealed class GunModDef
    {
        public int Index;
        public string Id;
        public string Name;
        public string Summary;
        public string EffectText;
        public int Slot;
        public int Weapon;      // -1 = 三把枪通用（旧 6 件），否则 0/1/2
        public int NewListMask; // 位掩码：该件出现在对应枪的 12-29 用户清单里
        public bool Legacy;     // 旧 6 件
    }

    /// <summary>
    /// 静态配件目录和效果。所有效果都作用在 GunsmithService 的 baseline 副本上，
    /// 不能直接改 WeaponDefinitions.cs / Tuning JSON。
    /// </summary>
    public static class GunsmithCatalog
    {
        public const int MaxSlotCount = 7;

        // 旧 6 件顺序必须保持 0..5：旧 PlayerPrefs 存的就是这个下标。
        // 新配件 Id 带枪名前缀，避免跨枪重名；显示名严格使用任务清单括号外文字。
        public static readonly GunModDef[] Mods =
        {
            new GunModDef { Index = 0, Id = "compensator", Name = "枪口补偿器", Summary = "枪口制退 · 中距离更稳", Slot = 0, Weapon = -1, NewListMask = 3, Legacy = true, EffectText = "散布 -18% · 后坐力 -20%" },
            new GunModDef { Index = 1, Id = "flashhider", Name = "枪口消焰器", Summary = "压低枪口火光与照明", Slot = 0, Weapon = -1, NewListMask = 3, Legacy = true, EffectText = "火光 -35% · 照明 -20%" },
            new GunModDef { Index = 2, Id = "extmag", Name = "扩容弹匣", Summary = "更多子弹，但装填更慢", Slot = 1, Weapon = -1, NewListMask = 5, Legacy = true, EffectText = "弹匣 +30% · 装填 +12%" },
            new GunModDef { Index = 3, Id = "speedloader", Name = "快拔套", Summary = "缩短换弹/逐发装填时间", Slot = 1, Weapon = -1, NewListMask = 2, Legacy = true, EffectText = "装填时间 -22%" },
            new GunModDef { Index = 4, Id = "stabilizer", Name = "稳定枪托", Summary = "更快进入完全瞄准", Slot = 2, Weapon = -1, NewListMask = 0, Legacy = true, EffectText = "瞄准时间 -18% · 散布 -12%" },
            new GunModDef { Index = 5, Id = "breacher", Name = "冲击护木", Summary = "更强的命中击退", Slot = 2, Weapon = -1, NewListMask = 0, Legacy = true, EffectText = "击退 +25% · 瞄准时间 +8%" },

            // 手枪（槽位：0 枪口 / 1 供弹 / 3 握把 / 4 瞄准器 / 5 枪身 / 6 下挂）
            new GunModDef { Index = 6, Id = "pistol_suppressor", Name = "普通消音器", Summary = "圆筒消音器，压低火光与后坐", Slot = 0, Weapon = 0, NewListMask = 1, EffectText = "散布 -14% · 火光 -55% · 后坐 -10%" },
            new GunModDef { Index = 7, Id = "pistol_suppressor_heavy", Name = "加强消音器", Summary = "方形重型消音器，更稳但略笨重", Slot = 0, Weapon = 0, NewListMask = 1, EffectText = "散布 -20% · 后坐 -18% · 瞄准 +6%" },
            new GunModDef { Index = 8, Id = "pistol_basepad", Name = "加长底板", Summary = "加长弹匣底板，加快换弹", Slot = 1, Weapon = 0, NewListMask = 1, EffectText = "装填时间 -12%" },
            new GunModDef { Index = 9, Id = "pistol_longmag", Name = "加长弹匣", Summary = "更大弹匣，装填略慢", Slot = 1, Weapon = 0, NewListMask = 1, EffectText = "弹匣 +50% · 装填 +8%" },
            new GunModDef { Index = 10, Id = "pistol_grip_wood", Name = "木制握把", Summary = "原装木握把，手感均衡", Slot = 3, Weapon = 0, NewListMask = 1, EffectText = "瞄准时间 -4% · 后坐 -5%" },
            new GunModDef { Index = 11, Id = "pistol_grip_polymer", Name = "塑料握把", Summary = "轻量聚合物握把", Slot = 3, Weapon = 0, NewListMask = 1, EffectText = "瞄准时间 -6% · 散布 -5%" },
            new GunModDef { Index = 12, Id = "pistol_grip_comp", Name = "竞技握把", Summary = "竞技握把更稳，但稍慢", Slot = 3, Weapon = 0, NewListMask = 1, EffectText = "散布 -12% · 后坐 -14% · 瞄准 +4%" },
            new GunModDef { Index = 13, Id = "pistol_sight_fiber", Name = "光纤机瞄", Summary = "光纤准星更快锁定", Slot = 4, Weapon = 0, NewListMask = 1, EffectText = "瞄准时间 -8% · 散布 -4%" },
            new GunModDef { Index = 14, Id = "pistol_sight_reddot", Name = "红点瞄准镜", Summary = "红点瞄具快速瞄准", Slot = 4, Weapon = 0, NewListMask = 1, EffectText = "瞄准时间 -12% · 散布 -8%" },
            new GunModDef { Index = 15, Id = "pistol_slide_window", Name = "套筒开窗", Summary = "开窗减重，回正更快", Slot = 5, Weapon = 0, NewListMask = 1, EffectText = "后坐 -14% · 散布回复 +15%" },
            new GunModDef { Index = 16, Id = "pistol_slide_handle", Name = "套筒拉柄", Summary = "拉柄让换弹更顺手", Slot = 5, Weapon = 0, NewListMask = 1, EffectText = "装填时间 -8% · 瞄准时间 -3%" },
            new GunModDef { Index = 17, Id = "pistol_slide_long", Name = "加长套筒", Summary = "加长套筒提升精度，枪口与下挂随之前移", Slot = 5, Weapon = 0, NewListMask = 1, EffectText = "散布 -12% · 后坐 -14% · 瞄准时间 -5%" },
            new GunModDef { Index = 18, Id = "pistol_under_light", Name = "战术手电", Summary = "下挂手电照明目标", Slot = 6, Weapon = 0, NewListMask = 1, EffectText = "瞄准时间 -5% · 散布 -2%" },
            new GunModDef { Index = 19, Id = "pistol_under_laser", Name = "激光指示器", Summary = "激光指示器收紧散布", Slot = 6, Weapon = 0, NewListMask = 1, EffectText = "散布 -14% · 瞄准时间 -3%" },
            new GunModDef { Index = 20, Id = "pistol_under_lightlaser", Name = "灯+激光一体模块", Summary = "照明与激光一体模块", Slot = 6, Weapon = 0, NewListMask = 1, EffectText = "散布 -12% · 瞄准时间 -7%" },

            // 步枪（槽位：0 枪口 / 1 供弹 / 2 枪托 / 3 瞄准器 / 4 侧挂 / 5 下挂）
            new GunModDef { Index = 21, Id = "rifle_suppressor", Name = "普通消音器", Summary = "圆筒消音器，压低火光与后坐", Slot = 0, Weapon = 1, NewListMask = 2, EffectText = "散布 -12% · 火光 -55% · 后坐 -10%" },
            new GunModDef { Index = 22, Id = "rifle_suppressor_heavy", Name = "加强消音器", Summary = "方形重型消音器，更稳但略笨重", Slot = 0, Weapon = 1, NewListMask = 2, EffectText = "散布 -18% · 后坐 -18% · 瞄准 +5%" },
            new GunModDef { Index = 23, Id = "rifle_shortmag", Name = "短弹匣", Summary = "短弹匣换弹更快，容量更小", Slot = 1, Weapon = 1, NewListMask = 2, EffectText = "弹匣 -33% · 装填 -16% · 瞄准时间 -4%" },
            new GunModDef { Index = 24, Id = "rifle_polymag", Name = "塑料弹匣", Summary = "轻量塑料弹匣", Slot = 1, Weapon = 1, NewListMask = 2, EffectText = "装填 -10% · 散布 -3%" },
            new GunModDef { Index = 25, Id = "rifle_longmag", Name = "加长弹匣", Summary = "更大弹匣，装填略慢", Slot = 1, Weapon = 1, NewListMask = 2, EffectText = "弹匣 +50% · 装填 +10% · 瞄准 +3%" },
            new GunModDef { Index = 26, Id = "rifle_buttpad", Name = "枪托垫片", Summary = "缓冲垫片降低后坐", Slot = 2, Weapon = 1, NewListMask = 2, EffectText = "后坐 -12% · 散布 -4%" },
            new GunModDef { Index = 27, Id = "rifle_folding", Name = "折叠枪托", Summary = "折叠枪托便于携行", Slot = 2, Weapon = 1, NewListMask = 2, EffectText = "瞄准时间 -6% · 装填 -4% · 后坐 +4%" },
            new GunModDef { Index = 28, Id = "rifle_telescopic", Name = "伸缩枪托", Summary = "伸缩枪托改善贴腮与稳定", Slot = 2, Weapon = 1, NewListMask = 2, EffectText = "瞄准 -8% · 散布 -6% · 后坐 -6%" },
            new GunModDef { Index = 29, Id = "rifle_bullpup", Name = "无托", Summary = "无托布局缩短全枪，重心更靠后", Slot = 2, Weapon = 1, NewListMask = 2, EffectText = "瞄准 -10% · 散布 -8% · 装填 +4%" },
            new GunModDef { Index = 30, Id = "rifle_skeleton", Name = "镂空枪托", Summary = "镂空骨架枪托，后坐更低", Slot = 2, Weapon = 1, NewListMask = 2, EffectText = "后坐 -14% · 散布 -5% · 瞄准 -3%" },
            new GunModDef { Index = 31, Id = "rifle_reddot", Name = "红点瞄准器", Summary = "红点瞄具快速瞄准", Slot = 3, Weapon = 1, NewListMask = 2, EffectText = "瞄准 -14% · 散布 -6%" },
            new GunModDef { Index = 32, Id = "rifle_holo", Name = "全息瞄准器", Summary = "全息瞄具兼顾速度与精度", Slot = 3, Weapon = 1, NewListMask = 2, EffectText = "瞄准 -12% · 散布 -8% · 散布回复 +8%" },
            new GunModDef { Index = 33, Id = "rifle_scope", Name = "望远瞄准镜", Summary = "望远瞄准镜，精度高但起镜稍慢", Slot = 3, Weapon = 1, NewListMask = 2, EffectText = "散布 -20% · 瞄准时间 +6%" },
            new GunModDef { Index = 34, Id = "rifle_prism", Name = "棱镜式瞄准器", Summary = "棱镜瞄具，中近距离更快", Slot = 3, Weapon = 1, NewListMask = 2, EffectText = "瞄准 -12% · 散布 -12%" },
            new GunModDef { Index = 35, Id = "rifle_side_light", Name = "战术手电", Summary = "侧挂手电照明目标", Slot = 4, Weapon = 1, NewListMask = 2, EffectText = "瞄准时间 -5% · 散布 -2%" },
            new GunModDef { Index = 36, Id = "rifle_side_laser", Name = "激光指示器", Summary = "侧挂激光收紧散布", Slot = 4, Weapon = 1, NewListMask = 2, EffectText = "散布 -14% · 瞄准时间 -3%" },
            new GunModDef { Index = 37, Id = "rifle_side_lightlaser", Name = "灯+激光一体模块", Summary = "照明与激光一体模块", Slot = 4, Weapon = 1, NewListMask = 2, EffectText = "散布 -12% · 瞄准时间 -7%" },
            new GunModDef { Index = 38, Id = "rifle_handstop", Name = "阻手器", Summary = "阻手器帮助控枪", Slot = 5, Weapon = 1, NewListMask = 2, EffectText = "后坐 -10% · 散布 -3%" },
            new GunModDef { Index = 39, Id = "rifle_foregrip_v", Name = "垂直握把", Summary = "垂直握把降低后坐", Slot = 5, Weapon = 1, NewListMask = 2, EffectText = "后坐 -18% · 散布 -8% · 瞄准 +3%" },
            new GunModDef { Index = 40, Id = "rifle_foregrip_short", Name = "垂直短握把", Summary = "短握把兼顾机动与稳定", Slot = 5, Weapon = 1, NewListMask = 2, EffectText = "后坐 -12% · 瞄准 -3%" },
            new GunModDef { Index = 41, Id = "rifle_foregrip_angled", Name = "斜角握把", Summary = "斜角握把加快举枪", Slot = 5, Weapon = 1, NewListMask = 2, EffectText = "散布 -10% · 瞄准 -6% · 后坐 -6%" },
            new GunModDef { Index = 42, Id = "rifle_foregrip_ergo", Name = "共振人体工程握把", Summary = "人体工程握把全面稳定", Slot = 5, Weapon = 1, NewListMask = 2, EffectText = "后坐 -14% · 瞄准 -10% · 散布 -6%" },
            new GunModDef { Index = 43, Id = "rifle_bayonet", Name = "刺刀", Summary = "刺刀增强近身击退", Slot = 5, Weapon = 1, NewListMask = 2, EffectText = "击退 +15% · 瞄准 -2%" },

            // 霰弹枪（槽位：0 枪口 / 1 供弹 / 2 枪托 / 3 瞄准器 / 4 侧挂 / 5 下挂）
            new GunModDef { Index = 44, Id = "shotgun_choke", Name = "霰弹收束器", Summary = "收束弹丸，散布更集中", Slot = 0, Weapon = 2, NewListMask = 4, EffectText = "散布 -20% · 射程 +10%" },
            new GunModDef { Index = 45, Id = "shotgun_suppressor", Name = "普通消音器", Summary = "圆筒消音器，压低火光与后坐", Slot = 0, Weapon = 2, NewListMask = 4, EffectText = "散布 -10% · 火光 -55% · 后坐 -8%" },
            new GunModDef { Index = 46, Id = "shotgun_suppressor_heavy", Name = "加强消音器", Summary = "方形重型消音器，更稳但略笨重", Slot = 0, Weapon = 2, NewListMask = 4, EffectText = "散布 -16% · 后坐 -16% · 瞄准 +5%" },
            new GunModDef { Index = 47, Id = "shotgun_buttpad", Name = "枪托垫片", Summary = "缓冲垫片降低后坐", Slot = 2, Weapon = 2, NewListMask = 4, EffectText = "后坐 -15%" },
            new GunModDef { Index = 48, Id = "shotgun_folding", Name = "折叠枪托", Summary = "折叠枪托便于携行", Slot = 2, Weapon = 2, NewListMask = 4, EffectText = "瞄准时间 -6% · 装填 -5% · 后坐 +4%" },
            new GunModDef { Index = 49, Id = "shotgun_telescopic", Name = "伸缩枪托", Summary = "伸缩枪托改善贴腮与稳定", Slot = 2, Weapon = 2, NewListMask = 4, EffectText = "瞄准 -8% · 散布 -6% · 后坐 -6%" },
            new GunModDef { Index = 50, Id = "shotgun_bullpup", Name = "无托", Summary = "无托布局缩短全枪，重心更靠后", Slot = 2, Weapon = 2, NewListMask = 4, EffectText = "瞄准 -10% · 散布 -8% · 装填 +4%" },
            new GunModDef { Index = 51, Id = "shotgun_reddot", Name = "红点瞄准器", Summary = "红点瞄具快速瞄准", Slot = 3, Weapon = 2, NewListMask = 4, EffectText = "瞄准 -14% · 散布 -6%" },
            new GunModDef { Index = 52, Id = "shotgun_holo", Name = "全息瞄准器", Summary = "全息瞄具兼顾速度与精度", Slot = 3, Weapon = 2, NewListMask = 4, EffectText = "瞄准 -12% · 散布 -8% · 散布回复 +8%" },
            new GunModDef { Index = 53, Id = "shotgun_scope", Name = "望远瞄准镜", Summary = "望远瞄准镜，精度高但起镜稍慢", Slot = 3, Weapon = 2, NewListMask = 4, EffectText = "散布 -20% · 瞄准时间 +6%" },
            new GunModDef { Index = 54, Id = "shotgun_prism", Name = "棱镜式瞄准器", Summary = "棱镜瞄具，中近距离更快", Slot = 3, Weapon = 2, NewListMask = 4, EffectText = "瞄准 -12% · 散布 -12%" },
            new GunModDef { Index = 55, Id = "shotgun_side_light", Name = "战术手电", Summary = "侧挂手电照明目标", Slot = 4, Weapon = 2, NewListMask = 4, EffectText = "瞄准时间 -5% · 散布 -2%" },
            new GunModDef { Index = 56, Id = "shotgun_side_laser", Name = "激光指示器", Summary = "侧挂激光收紧散布", Slot = 4, Weapon = 2, NewListMask = 4, EffectText = "散布 -14% · 瞄准时间 -3%" },
            new GunModDef { Index = 57, Id = "shotgun_side_lightlaser", Name = "灯+激光一体模块", Summary = "照明与激光一体模块", Slot = 4, Weapon = 2, NewListMask = 4, EffectText = "散布 -12% · 瞄准时间 -7%" },
            new GunModDef { Index = 58, Id = "shotgun_handstop", Name = "阻手器", Summary = "阻手器帮助控枪", Slot = 5, Weapon = 2, NewListMask = 4, EffectText = "后坐 -10% · 散布 -3%" },
            new GunModDef { Index = 59, Id = "shotgun_foregrip_v", Name = "垂直握把", Summary = "垂直握把降低后坐", Slot = 5, Weapon = 2, NewListMask = 4, EffectText = "后坐 -18% · 散布 -8% · 瞄准 +3%" },
            new GunModDef { Index = 60, Id = "shotgun_foregrip_short", Name = "垂直短握把", Summary = "短握把兼顾机动与稳定", Slot = 5, Weapon = 2, NewListMask = 4, EffectText = "后坐 -12% · 瞄准 -3%" },
            new GunModDef { Index = 61, Id = "shotgun_foregrip_angled", Name = "斜角握把", Summary = "斜角握把加快举枪", Slot = 5, Weapon = 2, NewListMask = 4, EffectText = "散布 -10% · 瞄准 -6% · 后坐 -6%" },
            new GunModDef { Index = 62, Id = "shotgun_foregrip_ergo", Name = "共振人体工程握把", Summary = "人体工程握把全面稳定", Slot = 5, Weapon = 2, NewListMask = 4, EffectText = "后坐 -14% · 瞄准 -10% · 散布 -6%" }
        };

        // 显示顺序（不是槽位下标顺序）：旧槽 0/1/2 保持原下标，新槽 3+ 追加。
        static readonly GunSlotDef[][] SlotsByWeapon =
        {
            new[]
            {
                new GunSlotDef { Index = 0, Id = "muzzle", Name = "枪口", LegacyCompat = true },
                new GunSlotDef { Index = 1, Id = "feed", Name = "供弹", LegacyCompat = true },
                new GunSlotDef { Index = 3, Id = "grip", Name = "握把" },
                new GunSlotDef { Index = 4, Id = "optic", Name = "瞄准器" },
                new GunSlotDef { Index = 5, Id = "body", Name = "枪身" },
                new GunSlotDef { Index = 6, Id = "underbarrel", Name = "下挂" },
                new GunSlotDef { Index = 2, Id = "stock", Name = "经典枪托", LegacyCompat = true }
            },
            new[]
            {
                new GunSlotDef { Index = 0, Id = "muzzle", Name = "枪口", LegacyCompat = true },
                new GunSlotDef { Index = 1, Id = "feed", Name = "供弹", LegacyCompat = true },
                new GunSlotDef { Index = 2, Id = "stock", Name = "枪托", LegacyCompat = true },
                new GunSlotDef { Index = 3, Id = "optic", Name = "瞄准器" },
                new GunSlotDef { Index = 4, Id = "side", Name = "侧挂" },
                new GunSlotDef { Index = 5, Id = "underbarrel", Name = "下挂" }
            },
            new[]
            {
                new GunSlotDef { Index = 0, Id = "muzzle", Name = "枪口", LegacyCompat = true },
                new GunSlotDef { Index = 1, Id = "feed", Name = "供弹", LegacyCompat = true },
                new GunSlotDef { Index = 2, Id = "stock", Name = "枪托", LegacyCompat = true },
                new GunSlotDef { Index = 3, Id = "optic", Name = "瞄准器" },
                new GunSlotDef { Index = 4, Id = "side", Name = "侧挂" },
                new GunSlotDef { Index = 5, Id = "underbarrel", Name = "下挂" }
            }
        };

        static readonly Dictionary<string, int> modIndexById = new Dictionary<string, int>();
        static readonly int[][][] slotMods = new int[3][][];

        static GunsmithCatalog()
        {
            for (int i = 0; i < Mods.Length; i++)
            {
                Mods[i].Index = i;
                modIndexById[Mods[i].Id] = i;
            }
            for (int w = 0; w < 3; w++)
            {
                slotMods[w] = new int[MaxSlotCount][];
                for (int s = 0; s < MaxSlotCount; s++) slotMods[w][s] = new int[0];
                GunSlotDef[] slots = SlotsByWeapon[w];
                for (int si = 0; si < slots.Length; si++)
                {
                    GunSlotDef slot = slots[si];
                    List<int> list = new List<int>();
                    for (int i = 0; i < Mods.Length; i++)
                    {
                        GunModDef m = Mods[i];
                        if (m.Slot != slot.Index) continue;
                        if (m.Weapon >= 0 && m.Weapon != w) continue;
                        list.Add(i);
                    }
                    slotMods[w][slot.Index] = list.ToArray();
                }
            }
        }

        public static GunSlotDef[] SlotsFor(WeaponId weapon)
        {
            return SlotsByWeapon[(int)weapon];
        }

        public static GunSlotDef GetSlot(WeaponId weapon, int slotIndex)
        {
            GunSlotDef[] slots = SlotsFor(weapon);
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].Index == slotIndex) return slots[i];
            return null;
        }

        public static int[] ModsForSlot(int weapon, int slot)
        {
            if (weapon < 0 || weapon >= 3 || slot < 0 || slot >= MaxSlotCount) return new int[0];
            return slotMods[weapon][slot];
        }

        public static int FindModIndex(WeaponId weapon, string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            int index;
            if (!modIndexById.TryGetValue(id, out index)) return -1;
            int w = (int)weapon;
            GunModDef m = Mods[index];
            if (m.Weapon >= 0 && m.Weapon != w) return -1;
            return index;
        }

        public static GunModDef FindMod(WeaponId weapon, string id)
        {
            int index = FindModIndex(weapon, id);
            return index >= 0 ? Mods[index] : null;
        }

        public static string ModName(WeaponId weapon, string id)
        {
            GunModDef m = FindMod(weapon, id);
            return m != null ? m.Name : id;
        }

        public static int SlotOfMod(WeaponId weapon, string id)
        {
            GunModDef m = FindMod(weapon, id);
            return m != null ? m.Slot : -1;
        }

        public static bool IsValidModForSlot(int modIndex, int weapon, int slot)
        {
            if (modIndex < 0 || modIndex >= Mods.Length) return false;
            if (weapon < 0 || weapon >= 3 || slot < 0 || slot >= MaxSlotCount) return false;
            GunModDef m = Mods[modIndex];
            if (m.Slot != slot) return false;
            if (m.Weapon >= 0 && m.Weapon != weapon) return false;
            return GetSlot((WeaponId)weapon, slot) != null;
        }

        /// <summary>某把枪的 12-29 用户清单条目数（不含旧件兼容额外项）；期望 18 / 26 / 20。</summary>
        public static int CountNewList(WeaponId weapon)
        {
            int w = (int)weapon;
            int count = 0;
            for (int i = 0; i < Mods.Length; i++)
            {
                GunModDef m = Mods[i];
                if ((m.NewListMask & (1 << w)) == 0) continue;
                if (m.Weapon >= 0 && m.Weapon != w) continue;
                if (GetSlot(weapon, m.Slot) == null) continue;
                count++;
            }
            return count;
        }

        public static int CountLegacyExtras(WeaponId weapon)
        {
            int w = (int)weapon;
            int count = 0;
            for (int i = 0; i < Mods.Length; i++)
            {
                GunModDef m = Mods[i];
                if (!m.Legacy) continue;
                if ((m.NewListMask & (1 << w)) != 0) continue;
                count++;
            }
            return count;
        }

        /// <summary>把单个配件效果作用到 def 上。调用方保证 def 已经是可写的副本/当前 WeaponDef。</summary>
        public static void ApplyMod(WeaponDef def, int modIndex)
        {
            if (def == null || modIndex < 0 || modIndex >= Mods.Length) return;
            string id = Mods[modIndex].Id;
            switch (id)
            {
                // 旧 6 件：数值效果保持原样。
                case "compensator":
                    def.Spread *= 0.82f;
                    def.RecoilAngle *= 0.80f;
                    def.Kick *= 0.80f;
                    break;
                case "flashhider":
                    def.MuzzleFlashScale *= 0.65f;
                    def.FlashLightIntensity *= 0.80f;
                    break;
                case "extmag":
                    def.MagSize = Mathf.Max(1, Mathf.CeilToInt(def.MagSize * 1.30f));
                    def.ReloadTime *= 1.12f;
                    break;
                case "speedloader":
                    def.ReloadTime *= 0.78f;
                    break;
                case "stabilizer":
                    def.AimTime *= 0.82f;
                    def.Spread *= 0.88f;
                    def.RecoilAngle *= 0.85f;
                    break;
                case "breacher":
                    def.Knockback *= 1.25f;
                    def.AimTime *= 1.08f;
                    break;

                // 手枪
                case "pistol_suppressor":
                    def.Spread *= 0.86f; def.MuzzleFlashScale *= 0.45f; def.FlashLightIntensity *= 0.55f; def.Kick *= 0.90f;
                    break;
                case "pistol_suppressor_heavy":
                    def.Spread *= 0.80f; def.MuzzleFlashScale *= 0.25f; def.FlashLightIntensity *= 0.35f; def.Kick *= 0.82f; def.AimTime *= 1.06f;
                    break;
                case "pistol_basepad":
                    def.ReloadTime *= 0.88f;
                    break;
                case "pistol_longmag":
                    def.MagSize = Mathf.Max(1, Mathf.CeilToInt(def.MagSize * 1.50f)); def.ReloadTime *= 1.08f;
                    break;
                case "pistol_grip_wood":
                    def.AimTime *= 0.96f; def.RecoilAngle *= 0.95f;
                    break;
                case "pistol_grip_polymer":
                    def.AimTime *= 0.94f; def.Spread *= 0.95f;
                    break;
                case "pistol_grip_comp":
                    def.Spread *= 0.88f; def.RecoilAngle *= 0.86f; def.Kick *= 0.88f; def.AimTime *= 1.04f;
                    break;
                case "pistol_sight_fiber":
                    def.AimTime *= 0.92f; def.Spread *= 0.96f;
                    break;
                case "pistol_sight_reddot":
                    def.AimTime *= 0.88f; def.Spread *= 0.92f;
                    break;
                case "pistol_slide_window":
                    def.RecoilAngle *= 0.85f; def.Kick *= 0.86f; def.BloomRecover *= 1.15f;
                    break;
                case "pistol_slide_handle":
                    def.ReloadTime *= 0.92f; def.AimTime *= 0.97f;
                    break;
                case "pistol_slide_long":
                    def.Spread *= 0.88f; def.RecoilAngle *= 0.86f; def.AimTime *= 0.95f;
                    break;
                case "pistol_under_light":
                    def.AimTime *= 0.95f; def.Spread *= 0.98f;
                    break;
                case "pistol_under_laser":
                    def.Spread *= 0.86f; def.AimTime *= 0.97f;
                    break;
                case "pistol_under_lightlaser":
                    def.Spread *= 0.88f; def.AimTime *= 0.93f;
                    break;

                // 步枪
                case "rifle_suppressor":
                    def.Spread *= 0.88f; def.MuzzleFlashScale *= 0.45f; def.FlashLightIntensity *= 0.55f; def.Kick *= 0.90f;
                    break;
                case "rifle_suppressor_heavy":
                    def.Spread *= 0.82f; def.MuzzleFlashScale *= 0.25f; def.FlashLightIntensity *= 0.35f; def.Kick *= 0.82f; def.AimTime *= 1.05f;
                    break;
                case "rifle_shortmag":
                    def.MagSize = Mathf.Max(1, Mathf.CeilToInt(def.MagSize * 0.67f)); def.ReloadTime *= 0.84f; def.AimTime *= 0.96f;
                    break;
                case "rifle_polymag":
                    def.ReloadTime *= 0.90f; def.Spread *= 0.97f;
                    break;
                case "rifle_longmag":
                    def.MagSize = Mathf.Max(1, Mathf.CeilToInt(def.MagSize * 1.50f)); def.ReloadTime *= 1.10f; def.AimTime *= 1.03f;
                    break;
                case "rifle_buttpad":
                    def.RecoilAngle *= 0.88f; def.Kick *= 0.88f; def.Spread *= 0.96f;
                    break;
                case "rifle_folding":
                    def.AimTime *= 0.94f; def.ReloadTime *= 0.96f; def.RecoilAngle *= 1.04f;
                    break;
                case "rifle_telescopic":
                    def.AimTime *= 0.92f; def.Spread *= 0.94f; def.RecoilAngle *= 0.94f;
                    break;
                case "rifle_bullpup":
                    def.AimTime *= 0.90f; def.Spread *= 0.92f; def.ReloadTime *= 1.04f;
                    break;
                case "rifle_skeleton":
                    def.RecoilAngle *= 0.86f; def.Kick *= 0.86f; def.Spread *= 0.95f; def.AimTime *= 0.97f;
                    break;
                case "rifle_reddot":
                    def.AimTime *= 0.86f; def.Spread *= 0.94f;
                    break;
                case "rifle_holo":
                    def.AimTime *= 0.88f; def.Spread *= 0.92f; def.BloomRecover *= 1.08f;
                    break;
                case "rifle_scope":
                    def.Spread *= 0.80f; def.AimTime *= 1.06f;
                    break;
                case "rifle_prism":
                    def.AimTime *= 0.88f; def.Spread *= 0.88f;
                    break;
                case "rifle_side_light":
                    def.AimTime *= 0.95f; def.Spread *= 0.97f;
                    break;
                case "rifle_side_laser":
                    def.Spread *= 0.86f; def.AimTime *= 0.97f;
                    break;
                case "rifle_side_lightlaser":
                    def.Spread *= 0.88f; def.AimTime *= 0.93f;
                    break;
                case "rifle_handstop":
                    def.RecoilAngle *= 0.90f; def.Kick *= 0.90f; def.Spread *= 0.97f;
                    break;
                case "rifle_foregrip_v":
                    def.RecoilAngle *= 0.82f; def.Kick *= 0.84f; def.Spread *= 0.92f; def.AimTime *= 1.03f;
                    break;
                case "rifle_foregrip_short":
                    def.RecoilAngle *= 0.88f; def.Kick *= 0.90f; def.AimTime *= 0.97f;
                    break;
                case "rifle_foregrip_angled":
                    def.Spread *= 0.90f; def.AimTime *= 0.94f; def.Kick *= 0.94f;
                    break;
                case "rifle_foregrip_ergo":
                    def.RecoilAngle *= 0.86f; def.Kick *= 0.86f; def.AimTime *= 0.90f; def.Spread *= 0.94f;
                    break;
                case "rifle_bayonet":
                    def.Knockback *= 1.15f; def.AimTime *= 0.98f;
                    break;

                // 霰弹枪
                case "shotgun_choke":
                    def.Spread *= 0.80f; def.Range *= 1.10f;
                    break;
                case "shotgun_suppressor":
                    def.Spread *= 0.90f; def.MuzzleFlashScale *= 0.45f; def.FlashLightIntensity *= 0.55f; def.Kick *= 0.92f;
                    break;
                case "shotgun_suppressor_heavy":
                    def.Spread *= 0.84f; def.MuzzleFlashScale *= 0.25f; def.FlashLightIntensity *= 0.35f; def.Kick *= 0.84f; def.AimTime *= 1.05f;
                    break;
                case "shotgun_buttpad":
                    def.RecoilAngle *= 0.85f; def.Kick *= 0.85f;
                    break;
                case "shotgun_folding":
                    def.AimTime *= 0.94f; def.ReloadTime *= 0.95f; def.RecoilAngle *= 1.04f;
                    break;
                case "shotgun_telescopic":
                    def.AimTime *= 0.92f; def.Spread *= 0.94f; def.RecoilAngle *= 0.94f;
                    break;
                case "shotgun_bullpup":
                    def.AimTime *= 0.90f; def.Spread *= 0.92f; def.ReloadTime *= 1.04f;
                    break;
                case "shotgun_reddot":
                    def.AimTime *= 0.86f; def.Spread *= 0.94f;
                    break;
                case "shotgun_holo":
                    def.AimTime *= 0.88f; def.Spread *= 0.92f; def.BloomRecover *= 1.08f;
                    break;
                case "shotgun_scope":
                    def.Spread *= 0.82f; def.AimTime *= 1.06f;
                    break;
                case "shotgun_prism":
                    def.AimTime *= 0.88f; def.Spread *= 0.88f;
                    break;
                case "shotgun_side_light":
                    def.AimTime *= 0.95f; def.Spread *= 0.97f;
                    break;
                case "shotgun_side_laser":
                    def.Spread *= 0.86f; def.AimTime *= 0.97f;
                    break;
                case "shotgun_side_lightlaser":
                    def.Spread *= 0.88f; def.AimTime *= 0.93f;
                    break;
                case "shotgun_handstop":
                    def.RecoilAngle *= 0.90f; def.Kick *= 0.90f; def.Spread *= 0.97f;
                    break;
                case "shotgun_foregrip_v":
                    def.RecoilAngle *= 0.82f; def.Kick *= 0.84f; def.Spread *= 0.92f; def.AimTime *= 1.03f;
                    break;
                case "shotgun_foregrip_short":
                    def.RecoilAngle *= 0.88f; def.Kick *= 0.90f; def.AimTime *= 0.97f;
                    break;
                case "shotgun_foregrip_angled":
                    def.Spread *= 0.90f; def.AimTime *= 0.94f; def.Kick *= 0.94f;
                    break;
                case "shotgun_foregrip_ergo":
                    def.RecoilAngle *= 0.86f; def.Kick *= 0.86f; def.AimTime *= 0.90f; def.Spread *= 0.94f;
                    break;
            }
        }
    }
}
