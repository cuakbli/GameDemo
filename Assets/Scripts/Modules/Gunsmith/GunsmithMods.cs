using System.Collections.Generic;
using UnityEngine;

namespace Emberline.Gunsmith
{
    /// <summary>枪匠工坊配件数据。0.0.5 原型：3 个槽位 × 2 个二选一配件，仅做数值改装（不改模型）。</summary>
    public sealed class GunModDef
    {
        public int Index;
        public string Id;
        public string Name;
        public string Summary;
        public int Slot;
        public string EffectText;
    }

    /// <summary>
    /// 静态配件目录和效果。所有效果都作用在 GunsmithService 的副本上，
    /// 不能直接改 WeaponDefinitions.cs / Tuning JSON。
    /// </summary>
    public static class GunsmithCatalog
    {
        public const int SlotCount = 3;
        public const int ModsPerSlot = 2;
        public static readonly string[] SlotNames = { "枪口", "供弹", "枪托" };

        public static readonly GunModDef[] Mods =
        {
            new GunModDef { Index = 0, Id = "compensator", Name = "补偿器", Summary = "枪口制退 · 中距离更稳", Slot = 0, EffectText = "散布 -18% · 后坐力 -20%" },
            new GunModDef { Index = 1, Id = "flashhider", Name = "消焰器", Summary = "压低枪口火光与照明", Slot = 0, EffectText = "火光 -35% · 照明 -20%" },
            new GunModDef { Index = 2, Id = "extmag", Name = "扩容弹匣", Summary = "更多子弹，但装填更慢", Slot = 1, EffectText = "弹匣 +30% · 装填 +12%" },
            new GunModDef { Index = 3, Id = "speedloader", Name = "快拔套", Summary = "缩短换弹/逐发装填时间", Slot = 1, EffectText = "装填时间 -22%" },
            new GunModDef { Index = 4, Id = "stabilizer", Name = "稳定枪托", Summary = "更快进入完全瞄准", Slot = 2, EffectText = "瞄准时间 -18% · 散布 -12%" },
            new GunModDef { Index = 5, Id = "breacher", Name = "冲击护木", Summary = "更强的命中击退", Slot = 2, EffectText = "击退 +25% · 瞄准时间 +8%" }
        };

        static readonly int[][] slotMods = BuildSlotMods();

        static int[][] BuildSlotMods()
        {
            int[][] result = new int[SlotCount][];
            for (int s = 0; s < SlotCount; s++)
            {
                var list = new List<int>();
                for (int i = 0; i < Mods.Length; i++)
                    if (Mods[i].Slot == s) list.Add(i);
                result[s] = list.ToArray();
            }
            return result;
        }

        public static int[] ModsForSlot(int slot)
        {
            return slotMods[slot];
        }

        /// <summary>把单个配件效果作用到 def 上。调用方保证 def 已经是可写的副本/当前 WeaponDef。</summary>
        public static void ApplyMod(WeaponDef def, int modIndex)
        {
            if (def == null || modIndex < 0 || modIndex >= Mods.Length) return;
            switch (Mods[modIndex].Id)
            {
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
            }
        }
    }
}
