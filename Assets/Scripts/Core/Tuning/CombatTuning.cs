using System;
using System.IO;
using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 瞄准规则的集中调参数据。来自 Tuning/combat.json 的 Aim 节；代码内置值只作文件缺失/损坏时的后备。
    /// </summary>
    [Serializable]
    public class AimTuning
    {
        public float MoveSpeedMultiplier = 0.58f;
        public float SpreadMultiplier = 0.4f;
        public float HeadshotDamageMultiplier = 1.75f;
        public float AimInterruptPenalty = 0.20f;
        /// <summary>惩罚后回正速度倍率（1=与正常瞄准同速；0.35=只以 35% 速度回正；仅作用于被扣过 AimBlend 后的恢复）。</summary>
        public float AimRecoveryMultiplier = 0.35f;
    }

    /// <summary>
    /// 战斗调参统一入口（0.05 的瞄准/武器试点）：
    /// 1. 读取 exe 同目录（Editor 下是工程根）的 Tuning/combat.json；
    /// 2. Aim 节覆盖 AimRules 的规则值；Pistol/Rifle/Shotgun 节覆盖 WeaponDefs 的数值字段；
    /// 3. 文件缺失或解析失败时回退到代码内置默认值并打印警告。
    /// 以后扩大调参面时，按同一模式增加 Player/Camera/Enemy/Wave 等节；不要把所有局部变量都塞进来。
    /// </summary>
    public static class CombatTuning
    {
        public const string RelativePath = "Tuning/combat.json";

        static bool loaded;
        static string rawJson;
        static string loadedPath;
        static AimTuning aim = new AimTuning();

        public static AimTuning Aim
        {
            get
            {
                EnsureLoaded();
                return aim;
            }
        }

        public static string LoadedPath
        {
            get
            {
                EnsureLoaded();
                return loadedPath;
            }
        }

        static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;

            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tuning", "combat.json"));
            if (!File.Exists(path))
            {
                Debug.LogWarning("[CombatTuning] 未找到外部调参文件，使用内置默认值：" + path);
                return;
            }

            try
            {
                string json = File.ReadAllText(path);
                var dto = new CombatTuningFile { Aim = new AimTuning() };
                JsonUtility.FromJsonOverwrite(json, dto);
                if (dto.Aim == null) throw new InvalidDataException("Aim 节为空");
                SanitizeAim(dto.Aim);
                aim = dto.Aim;
                rawJson = json;
                loadedPath = path;
                Debug.Log("[CombatTuning] 已加载外部调参：" + path);
            }
            catch (Exception ex)
            {
                rawJson = null;
                aim = new AimTuning();
                Debug.LogError("[CombatTuning] 读取外部调参失败，已回退内置默认值：" + ex.Message);
            }
        }

        /// <summary>
        /// WeaponDefs 的静态数据入口。先取得代码内置的元数据/数值后备，再用 JSON 覆盖；
        /// 只覆盖 JSON 中出现的字段，因此文件可以只写想调的键。
        /// </summary>
        public static WeaponDef[] BuildWeapons(WeaponDef[] defaults)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(rawJson)) return defaults;

            try
            {
                var dto = new CombatTuningFile
                {
                    Aim = new AimTuning(),
                    Pistol = defaults[(int)WeaponId.Pistol],
                    Rifle = defaults[(int)WeaponId.Rifle],
                    Shotgun = defaults[(int)WeaponId.Shotgun]
                };
                JsonUtility.FromJsonOverwrite(rawJson, dto);
                if (dto.Pistol == null || dto.Rifle == null || dto.Shotgun == null)
                    throw new InvalidDataException("缺少 Pistol/Rifle/Shotgun 节");

                dto.Pistol.Id = WeaponId.Pistol;
                dto.Rifle.Id = WeaponId.Rifle;
                dto.Shotgun.Id = WeaponId.Shotgun;
                SanitizeWeapon(dto.Pistol, "Pistol");
                SanitizeWeapon(dto.Rifle, "Rifle");
                SanitizeWeapon(dto.Shotgun, "Shotgun");
                return new[] { dto.Pistol, dto.Rifle, dto.Shotgun };
            }
            catch (Exception ex)
            {
                Debug.LogError("[CombatTuning] 应用武器调参失败，回退内置默认值：" + ex.Message);
                return defaults;
            }
        }

        [Serializable]
        class CombatTuningFile
        {
            public AimTuning Aim = new AimTuning();
            public WeaponDef Pistol;
            public WeaponDef Rifle;
            public WeaponDef Shotgun;
        }

        static void SanitizeAim(AimTuning a)
        {
            a.MoveSpeedMultiplier = ClampFinite(a.MoveSpeedMultiplier, 0.05f, 1f, "Aim.MoveSpeedMultiplier");
            a.SpreadMultiplier = ClampFinite(a.SpreadMultiplier, 0.05f, 2f, "Aim.SpreadMultiplier");
            a.HeadshotDamageMultiplier = ClampFinite(a.HeadshotDamageMultiplier, 1f, 10f, "Aim.HeadshotDamageMultiplier");
            a.AimInterruptPenalty = ClampFinite(a.AimInterruptPenalty, 0f, 1f, "Aim.AimInterruptPenalty");
            a.AimRecoveryMultiplier = ClampFinite(a.AimRecoveryMultiplier, 0.05f, 2f, "Aim.AimRecoveryMultiplier");
        }

        static void SanitizeWeapon(WeaponDef w, string key)
        {
            w.Damage = ClampFinite(w.Damage, 0f, 10000f, key + ".Damage");
            w.FireInterval = ClampFinite(w.FireInterval, 0.02f, 30f, key + ".FireInterval");
            w.Spread = ClampFinite(w.Spread, 0f, 90f, key + ".Spread");
            w.AimTime = ClampFinite(w.AimTime, 0.02f, 10f, key + ".AimTime");
            w.AimedShotLimit = Mathf.Max(0, Mathf.Min(999, w.AimedShotLimit));
            w.BloomPerShot = ClampFinite(w.BloomPerShot, 0f, 100f, key + ".BloomPerShot");
            w.BloomMax = ClampFinite(w.BloomMax, 0f, 100f, key + ".BloomMax");
            w.BloomRecover = ClampFinite(w.BloomRecover, 0.01f, 1000f, key + ".BloomRecover");
            w.MagSize = Mathf.Max(1, Mathf.Min(999, w.MagSize));
            w.ReserveStart = Mathf.Max(-1, Mathf.Min(99999, w.ReserveStart));
            w.ReserveMax = Mathf.Max(-1, Mathf.Min(99999, w.ReserveMax));
            w.ReloadTime = ClampFinite(w.ReloadTime, 0.02f, 30f, key + ".ReloadTime");
            w.Pellets = Mathf.Max(1, Mathf.Min(200, w.Pellets));
            w.Range = ClampFinite(w.Range, 1f, 500f, key + ".Range");
            w.Knockback = ClampFinite(w.Knockback, 0f, 100f, key + ".Knockback");
            w.KnockbackTime = ClampFinite(w.KnockbackTime, 0.01f, 5f, key + ".KnockbackTime");
            w.KnockbackPerExtraPellet = ClampFinite(w.KnockbackPerExtraPellet, 0f, 100f, key + ".KnockbackPerExtraPellet");
            w.MuzzleFlashScale = ClampFinite(w.MuzzleFlashScale, 0.05f, 10f, key + ".MuzzleFlashScale");
            w.FlashLightIntensity = ClampFinite(w.FlashLightIntensity, 0f, 100f, key + ".FlashLightIntensity");
            w.FlashLightRange = ClampFinite(w.FlashLightRange, 0.1f, 100f, key + ".FlashLightRange");
            w.FlashLightDuration = ClampFinite(w.FlashLightDuration, 0.005f, 2f, key + ".FlashLightDuration");
            w.Shake = ClampFinite(w.Shake, 0f, 10f, key + ".Shake");
            w.Kick = ClampFinite(w.Kick, 0f, 5f, key + ".Kick");
            w.RecoilAngle = ClampFinite(w.RecoilAngle, 0f, 90f, key + ".RecoilAngle");
            w.FalloffStart = ClampFinite(w.FalloffStart, 0f, 500f, key + ".FalloffStart");
            w.MinDamageFactor = ClampFinite(w.MinDamageFactor, 0f, 1f, key + ".MinDamageFactor");
            w.AmmoPickupAmount = Mathf.Max(0, Mathf.Min(999, w.AmmoPickupAmount));
        }

        static float ClampFinite(float value, float min, float max, string key)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                Debug.LogWarning("[CombatTuning] " + key + " 非有限数，已回退为 " + min);
                return min;
            }
            if (value < min || value > max)
            {
                float clamped = Mathf.Clamp(value, min, max);
                Debug.LogWarning("[CombatTuning] " + key + "=" + value + " 超出 [" + min + "," + max + "]，已夹紧为 " + clamped);
                return clamped;
            }
            return value;
        }
    }
}
