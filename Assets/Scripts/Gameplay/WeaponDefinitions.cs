using System;
using UnityEngine;

namespace Emberline
{
    public enum WeaponId
    {
        Pistol = 0,
        Rifle = 1,
        Shotgun = 2
    }

    [Serializable]
    public class WeaponDef
    {
        public WeaponId Id;
        public string Name;
        public string Code;
        public string Tagline;
        public float Damage;
        public float FireInterval;
        public float Spread;
        /// <summary>按住右键后从 0 到完全瞄准（1）所需秒数；可被 AimRules.AimSpeedMultiplier 整体加速。</summary>
        public float AimTime;
        /// <summary>
        /// 完全瞄准下连续射击多少发后瞄准被打断（准星扩散并失去爆头）。0 表示不会被打断。
        /// 触发扩散的那一发仍然享受爆头，之后必须重新完成瞄准才能再次爆头。
        /// </summary>
        public int AimedShotLimit;
        public float BloomPerShot;
        public float BloomMax;
        public float BloomRecover;
        public int MagSize;
        public int ReserveStart;
        public int ReserveMax;
        /// <summary>弹匣武器：完整换弹耗时；ShellByShell 武器：逐发装填每一发的时间。</summary>
        public float ReloadTime;
        /// <summary>true 表示管式弹仓逐发装填（霰弹枪），false 表示整体更换弹匣。</summary>
        public bool ShellByShell;
        public bool Automatic;
        public int Pellets;
        public float Range;
        /// <summary>命中时施加的击退距离（米，重型感染者按抗性减免）。</summary>
        public float Knockback;
        /// <summary>击退位移完成所需时间；位移带缓出，不是瞬移。</summary>
        public float KnockbackTime;
        /// <summary>每多一颗命中弹丸增加的击退比例（霰弹枪近距离满命中击退更强）。</summary>
        public float KnockbackPerExtraPellet;
        public float MuzzleFlashScale;
        /// <summary>脱手扇形闪光的聚光灯强度/范围/持续时间（光固定在世界空间，不随人物转向）。</summary>
        public float FlashLightIntensity;
        public float FlashLightRange;
        public float FlashLightDuration;
        public float Shake;
        public float Kick;
        public float RecoilAngle;
        public float FalloffStart;
        public float MinDamageFactor;
        public Color TracerColor;
        public int AmmoPickupAmount;
    }

    public static class WeaponDefs
    {
        static WeaponDef[] all;

        /// <summary>
        /// 代码内置默认值/元数据（Name、Tagline、TracerColor 等）。数值调参以 Tuning/combat.json 为准，
        /// 这里的数值只是文件缺失或损坏时的后备；不要在调数值时改这里。
        /// </summary>
        static WeaponDef[] CreateDefaults()
        {
            return new WeaponDef[]
            {
            new WeaponDef
            {
                Id = WeaponId.Pistol,
                Name = "守卫者 M9",
                Code = "SIDEARM / SEMI-AUTO",
                Tagline = "无限备弹 · 精准单发",
                Damage = 26f,
                FireInterval = 0.19f,
                Spread = 0.9f,
                AimTime = 0.10f,
                AimedShotLimit = 0,
                BloomPerShot = 0.5f,
                BloomMax = 2.2f,
                BloomRecover = 6.5f,
                MagSize = 12,
                ReserveStart = -1,
                ReserveMax = -1,
                ReloadTime = 1.0f,
                ShellByShell = false,
                Automatic = false,
                Pellets = 1,
                Range = 34f,
                Knockback = 0.35f,
                KnockbackTime = 0.12f,
                KnockbackPerExtraPellet = 0f,
                MuzzleFlashScale = 0.74f,
                FlashLightIntensity = 3.2f,
                FlashLightRange = 8.5f,
                FlashLightDuration = 0.055f,
                Shake = 0.10f,
                Kick = 0.055f,
                RecoilAngle = 4.5f,
                FalloffStart = 16f,
                MinDamageFactor = 0.75f,
                TracerColor = new Color(1f, 0.82f, 0.45f, 1f),
                AmmoPickupAmount = 0
            },
            new WeaponDef
            {
                Id = WeaponId.Rifle,
                Name = "灰烬 AK-74",
                Code = "ASSAULT RIFLE / AUTO",
                Tagline = "全自动 · 中距离压制",
                Damage = 30f,
                FireInterval = 0.092f,
                Spread = 1.9f,
                AimTime = 0.65f,
                AimedShotLimit = 3,
                BloomPerShot = 0.36f,
                BloomMax = 3.2f,
                BloomRecover = 5.5f,
                MagSize = 30,
                ReserveStart = 150,
                ReserveMax = 270,
                ReloadTime = 1.65f,
                ShellByShell = false,
                Automatic = true,
                Pellets = 1,
                Range = 42f,
                Knockback = 0.45f,
                KnockbackTime = 0.12f,
                KnockbackPerExtraPellet = 0f,
                MuzzleFlashScale = 0.98f,
                FlashLightIntensity = 4.4f,
                FlashLightRange = 11f,
                FlashLightDuration = 0.065f,
                Shake = 0.14f,
                Kick = 0.065f,
                RecoilAngle = 3.2f,
                FalloffStart = 20f,
                MinDamageFactor = 0.72f,
                TracerColor = new Color(0.86f, 1f, 0.55f, 1f),
                AmmoPickupAmount = 32
            },
            new WeaponDef
            {
                Id = WeaponId.Shotgun,
                Name = "清道夫 M12",
                Code = "SHOTGUN / PUMP",
                Tagline = "逐发装填 · 近距离爆发",
                Damage = 16f,
                FireInterval = 0.4f,
                Spread = 7.5f,
                AimTime = 0.55f,
                AimedShotLimit = 1,
                BloomPerShot = 0f,
                BloomMax = 0f,
                BloomRecover = 8f,
                MagSize = 7,
                ReserveStart = 42,
                ReserveMax = 77,
                ReloadTime = 0.51f,
                ShellByShell = true,
                Automatic = false,
                Pellets = 9,
                Range = 20f,
                Knockback = 2.6f,
                KnockbackTime = 0.18f,
                KnockbackPerExtraPellet = 0.045f,
                MuzzleFlashScale = 1.38f,
                FlashLightIntensity = 6.4f,
                FlashLightRange = 13.5f,
                FlashLightDuration = 0.075f,
                Shake = 0.34f,
                Kick = 0.12f,
                RecoilAngle = 9f,
                FalloffStart = 5f,
                MinDamageFactor = 0.38f,
                TracerColor = new Color(1f, 0.62f, 0.28f, 1f),
                AmmoPickupAmount = 8
            }
            };
        }

        public static WeaponDef[] All
        {
            get
            {
                if (all == null) all = CombatTuning.BuildWeapons(CreateDefaults());
                return all;
            }
        }

        public static WeaponDef Get(WeaponId id)
        {
            return All[(int)id];
        }
    }
}
