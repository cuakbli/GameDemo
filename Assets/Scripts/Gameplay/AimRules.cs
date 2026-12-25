using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 精确瞄准（按住鼠标右键）的规则入口：移速、散布、瞄准速度与爆头判定都在这里统一处理。
    /// PlayerController / WeaponController 只读取本类，不自行硬编码倍率：
    /// - 每把枪的瞄准收敛时间放在 WeaponDef.AimTime；
    /// - 后续技能卡提升“总体瞄准速度”时，只需修改 AimSpeedMultiplier；
    /// - 后续把“瞄准可爆头”技能化时，只需替换 AllowsHeadshot 的判定来源。
    /// </summary>
    public static class AimRules
    {
        /// <summary>精确瞄准时的移动速度倍率（Tuning/combat.json 的 Aim.MoveSpeedMultiplier）。</summary>
        public static float MoveSpeedMultiplier { get { return CombatTuning.Aim.MoveSpeedMultiplier; } }

        /// <summary>完全瞄准后的散布倍率（Tuning/combat.json 的 Aim.SpreadMultiplier）。</summary>
        public static float SpreadMultiplier { get { return CombatTuning.Aim.SpreadMultiplier; } }

        /// <summary>爆头伤害倍率（Tuning/combat.json 的 Aim.HeadshotDamageMultiplier）。</summary>
        public static float HeadshotDamageMultiplier { get { return CombatTuning.Aim.HeadshotDamageMultiplier; } }

        /// <summary>
        /// 瞄准连射达到武器上限时，以及打断后在瞄准状态下继续扫射时，每一发从当前瞄准进度中扣除的比例。
        /// 由 Tuning/combat.json 的 Aim.AimInterruptPenalty 提供（当前 0.20 = 每发 20 个百分点，最低 0）；
        /// GameHud 帮助文案会从同一值动态显示百分比。AimBlend 小于 1 时无法爆头。
        /// 按住开火键期间 PlayerController 不允许进度回升，需松开开火键后重新瞄准。
        /// </summary>
        public static float AimInterruptPenalty { get { return CombatTuning.Aim.AimInterruptPenalty; } }

        /// <summary>
        /// 触发瞄准惩罚后，重新补满 AimBlend 的速度倍率（Tuning/combat.json 的 Aim.AimRecoveryMultiplier）。
        /// 只影响“被打断后松手回正”，不影响初始瞄准速度和正常瞄准（未受惩罚）的收敛。
        /// </summary>
        public static float AimRecoveryMultiplier { get { return CombatTuning.Aim.AimRecoveryMultiplier; } }

        /// <summary>
        /// 总体瞄准速度倍率：1 = 各武器基础瞄准速度；技能卡以后修改这个值（例如 1.25 = 快 25%）。
        /// 它同时作用于进入瞄准和退出瞄准，并会自动影响准星收紧速度与“瞄准到底”所需时间。
        /// </summary>
        public static float AimSpeedMultiplier { get; set; } = 1f;

        /// <summary>进入/退出完全瞄准所需的秒数（已乘总体瞄准速度倍率）。</summary>
        public static float GetAimDuration(WeaponDef def)
        {
            float baseTime = def != null ? def.AimTime : 0.25f;
            float speed = Mathf.Max(0.05f, AimSpeedMultiplier);
            return Mathf.Max(0.02f, baseTime / speed);
        }

        /// <summary>每秒钟推进的瞄准进度（0~1），由 PlayerController 使用。</summary>
        public static float GetAimProgressPerSecond(WeaponDef def)
        {
            return 1f / GetAimDuration(def);
        }

        /// <summary>瞄准被打断（AimBlend 被扣）之后，松手恢复时每秒推进的瞄准进度。</summary>
        public static float GetAimRecoveryProgressPerSecond(WeaponDef def)
        {
            return GetAimProgressPerSecond(def) * Mathf.Max(0.05f, AimRecoveryMultiplier);
        }

        /// <summary>
        /// 是否满足爆头条件。当前版本不要求准星压在僵尸头上：
        /// 鼠标右键按住并完成瞄准（AimBlend 到 1）后，对僵尸的命中即按爆头结算。
        /// 后续技能化时，把这里改成技能/天赋判定即可，武器命中流程无需改动。
        /// </summary>
        public static bool AllowsHeadshot(PlayerController player)
        {
            return player != null && player.IsAiming && player.AimBlend >= 0.999f;
        }

        /// <summary>关闭 Domain Reload 时清理静态倍率，避免上一局的技能加成泄漏到下一局。</summary>
        public static void ResetModifiers()
        {
            AimSpeedMultiplier = 1f;
        }
    }
}
