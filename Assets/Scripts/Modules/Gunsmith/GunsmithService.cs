using UnityEngine;

namespace Emberline.Gunsmith
{
    /// <summary>
    /// 枪匠工坊的运行时状态与生效入口（0.0.5 原型）：
    /// - baseline：启动时从 Tuning/combat.json 载入并获得的三把枪基础值（不随后续改装改变）；
    /// - selection：每把枪每个槽位选中的配件索引（-1 = 未安装），持久化到 PlayerPrefs；
    /// - ApplyAll：从 baseline 克隆副本、叠加配件效果，再把结果写回 WeaponDefs.All 的对象。
    /// WeaponController 持有的是同一组 WeaponDef 引用，所以写回后通过 ResetAll() 让弹匣/备弹按新值重置。
    /// </summary>
    public static class GunsmithService
    {
        public const int WeaponCount = 3;
        /// <summary>所有枪共用同一个最大槽位下标空间；每把枪实际有哪些槽看 GunsmithCatalog.SlotsFor。</summary>
        public const int MaxSlots = GunsmithCatalog.MaxSlotCount;
        public const string PrefPrefix = "EmberlineGunsmith_v1_";

        static bool initialized;
        static WeaponDef[] baseline;
        static readonly int[,] selection = new int[WeaponCount, MaxSlots];

        public static bool Initialized { get { return initialized; } }

        static void ResetSelection()
        {
            for (int w = 0; w < WeaponCount; w++)
                for (int s = 0; s < MaxSlots; s++)
                    selection[w, s] = -1;
        }

        static WeaponDef CloneDef(WeaponDef src)
        {
            // WeaponDef 全部是值类型/字符串/Color，JsonUtility 克隆可保留 Id 与 TracerColor。
            return JsonUtility.FromJson<WeaponDef>(JsonUtility.ToJson(src));
        }

        /// <summary>在武器首次 Setup 之后调用一次。捕获基础值并应用已保存的配件方案。</summary>
        public static void Initialize()
        {
            if (initialized) return;
            initialized = true;

            baseline = new WeaponDef[WeaponCount];
            for (int w = 0; w < WeaponCount; w++) baseline[w] = CloneDef(WeaponDefs.All[w]);

            ResetSelection();
            for (int w = 0; w < WeaponCount; w++)
            {
                for (int s = 0; s < MaxSlots; s++)
                {
                    int mod = PlayerPrefs.GetInt(PrefKey(w, s), -1);
                    // 旧槽 0/1/2 的键和值未变：旧 6 件仍是 Mods[0..5]，因此旧存档直接可用。
                    selection[w, s] = IsValidModForSlot(mod, w, s) ? mod : -1;
                }
            }
            ApplyAll(true);
        }

        public static void ResetStatics()
        {
            initialized = false;
            baseline = null;
            ResetSelection();
        }

        static string PrefKey(int weapon, int slot)
        {
            return PrefPrefix + weapon + "_" + slot;
        }

        static bool IsValidModForSlot(int modIndex, int weapon, int slot)
        {
            return GunsmithCatalog.IsValidModForSlot(modIndex, weapon, slot);
        }

        public static int GetSelection(int weapon, int slot)
        {
            if (weapon < 0 || weapon >= WeaponCount || slot < 0 || slot >= MaxSlots) return -1;
            return selection[weapon, slot];
        }

        /// <summary>按配件 Id 取当前选择（不存在/未安装返回 -1），供自测/UI 做稳定查找。</summary>
        public static int GetSelectionByModId(int weapon, string modId)
        {
            if (weapon < 0 || weapon >= WeaponCount) return -1;
            int modIndex = GunsmithCatalog.FindModIndex((WeaponId)weapon, modId);
            if (modIndex < 0) return -1;
            int slot = GunsmithCatalog.Mods[modIndex].Slot;
            return selection[weapon, slot] == modIndex ? modIndex : -1;
        }

        public static WeaponDef GetBaseline(int weapon)
        {
            if (baseline == null || weapon < 0 || weapon >= WeaponCount) return null;
            return baseline[weapon];
        }

        /// <summary>安装/卸下一个槽位的配件（modIndex=-1 表示卸下）。</summary>
        public static void SetMod(int weapon, int slot, int modIndex, bool persist = true)
        {
            if (!initialized) Initialize();
            if (weapon < 0 || weapon >= WeaponCount || slot < 0 || slot >= MaxSlots) return;
            if (modIndex >= 0 && !IsValidModForSlot(modIndex, weapon, slot)) return;

            selection[weapon, slot] = modIndex;
            if (persist)
            {
                PlayerPrefs.SetInt(PrefKey(weapon, slot), modIndex);
                PlayerPrefs.Save();
            }
            ApplyAll(true);
        }

        public static void ClearWeapon(int weapon, bool persist = true)
        {
            if (!initialized) Initialize();
            if (weapon < 0 || weapon >= WeaponCount) return;
            for (int s = 0; s < MaxSlots; s++)
            {
                selection[weapon, s] = -1;
                if (persist) PlayerPrefs.SetInt(PrefKey(weapon, s), -1);
            }
            if (persist) PlayerPrefs.Save();
            ApplyAll(true);
        }

        /// <summary>从基础副本重新计算三把枪的实际值，并写回 WeaponDefs.All 的现有对象。</summary>
        public static void ApplyAll(bool resetWeapons)
        {
            if (!initialized) return;
            WeaponDef[] live = WeaponDefs.All;
            for (int w = 0; w < WeaponCount; w++)
            {
                WeaponDef next = CloneDef(baseline[w]);
                for (int s = 0; s < MaxSlots; s++)
                {
                    int mod = selection[w, s];
                    if (IsValidModForSlot(mod, w, s)) GunsmithCatalog.ApplyMod(next, mod);
                }
                // 写回同一个对象：WeaponController.defs 持有 WeaponDefs.All 的引用。
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(next), live[w]);
            }

            if (resetWeapons)
            {
                GameManager gm = GameManager.Instance;
                if (gm != null && gm.Weapons != null) gm.Weapons.ResetAll();
            }

            // 数值之外：把同一套配件选择也反映到玩家手里的三把枪模型上。
            // 预览模型由 GunsmithDevMode 单独调用 GunsmithVisuals.Apply。
            GameManager game = GameManager.Instance;
            if (game != null && game.Weapons != null)
            {
                for (int w = 0; w < WeaponCount; w++)
                    GunsmithVisuals.Apply(game.Weapons.GetWeaponRig(w), w);
            }
        }
    }
}
