using System.Collections.Generic;
using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 武器系统：三把枪的弹匣/备弹、射速、散射、换弹、切枪、枪口火光、后坐力与命中聚合。
    /// 使用射线检测（hitscan），霰弹枪一次发射 9 颗弹丸并按僵尸聚合伤害。
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        class HitAggregate
        {
            public Zombie zombie;
            public float damage;
            public Vector3 point;
            public Vector3 direction;
            public int pellets;
            public bool headshot;
        }

        PlayerController owner;
        PlayerRig rig;
        FxManager fx;
        GameAudio audioMgr;
        GameManager gm;

        readonly WeaponDef[] defs = WeaponDefs.All;
        readonly int[] mag = new int[3];
        readonly int[] reserve = new int[3];
        readonly Dictionary<Zombie, HitAggregate> aggregates = new Dictionary<Zombie, HitAggregate>();
        readonly List<HitAggregate> aggregateList = new List<HitAggregate>();

        int currentIndex = 1;
        float cooldown;
        float switchLock;
        float bloom;
        float recoil;
        float reloadTimer;
        float reloadDuration;
        float reloadTilt;
        bool reloading;
        float autoReloadTimer;
        int aimedStreak;

        public WeaponDef CurrentDef { get { return defs[currentIndex]; } }
        public WeaponRig CurrentRig { get { return rig != null ? rig.weapons[currentIndex] : null; } }
        /// <summary>枪匠配件外观同步用：按 WeaponId 取玩家手挂点上的武器模型。只读引用，不替换模型。</summary>
        public WeaponRig GetWeaponRig(int index)
        {
            if (rig == null || rig.weapons == null || index < 0 || index >= rig.weapons.Length) return null;
            return rig.weapons[index];
        }
        public int CurrentIndex { get { return currentIndex; } }
        public int AmmoInMag { get { return mag[currentIndex]; } }
        public int ReserveAmmo { get { return reserve[currentIndex]; } }
        public bool IsReloading { get { return reloading; } }
        public bool IsShellByShell { get { return CurrentDef.ShellByShell; } }
        public float ReloadProgress { get { return reloading && reloadDuration > 0f ? Mathf.Clamp01(reloadTimer / reloadDuration) : 0f; } }
        public float Bloom { get { return bloom; } }
        public float SwitchLock { get { return switchLock; } }
        public bool IsInfiniteReserve { get { return defs[currentIndex].ReserveMax < 0; } }
        /// <summary>
        /// 当前实际散布（度）：完全瞄准时只使用“基础散布 × 瞄准倍率”，连射扩散不再撑开准星；
        /// 未完全瞄准时在腰射散布（基础 + 扩散）和瞄准散布之间随 AimBlend 平滑过渡。
        /// </summary>
        public float CurrentSpread
        {
            get
            {
                float aimBlend = owner != null ? owner.AimBlend : 0f;
                float hipSpread = CurrentDef.Spread + bloom;
                float aimedSpread = CurrentDef.Spread * AimRules.SpreadMultiplier;
                return Mathf.Lerp(hipSpread, aimedSpread, aimBlend);
            }
        }

        // 供自动验收读取的战斗统计（每次开局在 ResetAll 里清零）。
        public int ShotsFired { get; private set; }
        public int AimedShots { get; private set; }
        public int HeadshotShots { get; private set; }
        public int HeadshotHits { get; private set; }
        public int MagazinesDropped { get; private set; }
        public int ShotgunShellsLoaded { get; private set; }
        public int AimBreaks { get; private set; }

        public void Setup(PlayerController player, PlayerRig playerRig, FxManager fxManager, GameAudio audioManager)
        {
            owner = player;
            rig = playerRig;
            fx = fxManager;
            audioMgr = audioManager;
            gm = GameManager.Instance;
            ResetAll();
        }

        public void ResetAll()
        {
            for (int i = 0; i < 3; i++)
            {
                mag[i] = defs[i].MagSize;
                reserve[i] = defs[i].ReserveStart;
            }
            currentIndex = 1;
            cooldown = 0f;
            switchLock = 0f;
            bloom = 0f;
            recoil = 0f;
            reloadTimer = 0f;
            reloading = false;
            reloadTilt = 0f;
            autoReloadTimer = 0f;
            ShotsFired = 0;
            AimedShots = 0;
            HeadshotShots = 0;
            HeadshotHits = 0;
            MagazinesDropped = 0;
            ShotgunShellsLoaded = 0;
            AimBreaks = 0;
            aimedStreak = 0;
            ShowOnly(currentIndex);
            ApplyGunTransform(0f);
        }

        void ShowOnly(int index)
        {
            for (int i = 0; i < rig.weapons.Length; i++)
                rig.weapons[i].root.gameObject.SetActive(i == index);
        }

        public void SwitchTo(WeaponId id)
        {
            int index = (int)id;
            if (index == currentIndex || switchLock > 0f) return;
            reloading = false;
            reloadTimer = 0f;
            currentIndex = index;
            switchLock = 0.24f;
            bloom = 0f;
            autoReloadTimer = 0f;
            aimedStreak = 0;
            if (owner != null) owner.ResetAimProgress();
            ShowOnly(currentIndex);
            if (audioMgr != null) audioMgr.PlaySwitch();
        }

        public void CycleWeapon(int direction)
        {
            if (switchLock > 0f) return;
            int next = (currentIndex + direction + 3) % 3;
            SwitchTo((WeaponId)next);
        }

        public bool CanCollectAmmo
        {
            get
            {
                bool rifleFull = reserve[1] >= defs[1].ReserveMax;
                bool shotgunFull = reserve[2] >= defs[2].ReserveMax;
                return !(rifleFull && shotgunFull);
            }
        }

        /// <summary>拾取弹药箱：同时补充步枪与霰弹枪备弹，返回实际补充的总额。</summary>
        public int AddAmmoPickup(out int rifleAdded, out int shotgunAdded)
        {
            int r = Mathf.Min(30, Mathf.Max(0, defs[1].ReserveMax - reserve[1]));
            int s = Mathf.Min(8, Mathf.Max(0, defs[2].ReserveMax - reserve[2]));
            reserve[1] += r;
            reserve[2] += s;
            rifleAdded = r;
            shotgunAdded = s;
            return r + s;
        }

        public void TryReload()
        {
            if (reloading || switchLock > 0f || owner == null) return;
            WeaponDef def = CurrentDef;
            if (mag[currentIndex] >= def.MagSize) return;
            if (def.ReserveMax >= 0 && reserve[currentIndex] <= 0) return;
            reloading = true;
            reloadTimer = 0f;
            reloadDuration = def.ReloadTime;
            autoReloadTimer = 0f;
            // 弹匣武器在换弹开始时把空弹匣丢掉；霰弹枪是管式弹仓逐发装填，不产生弹匣。
            if (!def.ShellByShell) DropEmptyMagazine(def);
            if (audioMgr != null) audioMgr.PlayReloadStart(def.Id);
        }

        void CompleteReload()
        {
            WeaponDef def = CurrentDef;
            int need = def.MagSize - mag[currentIndex];
            if (def.ReserveMax < 0)
            {
                mag[currentIndex] = def.MagSize;
            }
            else
            {
                int take = Mathf.Min(need, reserve[currentIndex]);
                mag[currentIndex] += take;
                reserve[currentIndex] -= take;
            }
            reloading = false;
            reloadTimer = 0f;
            if (audioMgr != null) audioMgr.PlayReloadEnd(CurrentDef.Id);
        }

        /// <summary>霰弹枪逐发装填：每完成一发就装进一发，装满或备弹耗尽才结束；否则继续下一发。</summary>
        void CompleteShellLoad()
        {
            WeaponDef def = CurrentDef;
            if (mag[currentIndex] < def.MagSize && (def.ReserveMax < 0 || reserve[currentIndex] > 0))
            {
                mag[currentIndex]++;
                if (def.ReserveMax >= 0) reserve[currentIndex]--;
                ShotgunShellsLoaded++;
                if (audioMgr != null) audioMgr.PlayShellInsert();
            }
            if (mag[currentIndex] >= def.MagSize || (def.ReserveMax >= 0 && reserve[currentIndex] <= 0))
            {
                reloading = false;
                reloadTimer = 0f;
                if (audioMgr != null) audioMgr.PlayReloadEnd(def.Id);
            }
            else
            {
                reloadTimer = Mathf.Max(0f, reloadTimer - reloadDuration);
            }
        }

        void DropEmptyMagazine(WeaponDef def)
        {
            if (def.ShellByShell || owner == null) return;
            WeaponRig weaponRig = CurrentRig;
            if (fx != null && weaponRig != null && weaponRig.magWell != null)
            {
                Vector3 right = Vector3.Cross(Vector3.up, owner.AimDirection);
                fx.DropMagazine(weaponRig.magWell.position, owner.AimDirection, right, def.Id);
            }
            MagazinesDropped++;
            if (audioMgr != null) audioMgr.PlayMagDrop();
        }

        public void TryFire(Vector3 aimDirection)
        {
            if (owner == null || owner.gameObject == null) return;
            if (gm == null) gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return;
            if (switchLock > 0f || cooldown > 0f) return;

            WeaponDef def = CurrentDef;

            // 霰弹枪逐发装填时，只要弹仓里已经有一发，就可以打断装填立刻开火；
            // 弹匣武器、以及空仓正在装第一发的霰弹枪，必须先完成换弹。
            if (reloading)
            {
                if (!def.ShellByShell || mag[currentIndex] <= 0) return;
                reloading = false;
                reloadTimer = 0f;
                autoReloadTimer = 0f;
            }

            if (mag[currentIndex] <= 0)
            {
                if (audioMgr != null) audioMgr.PlayEmpty();
                cooldown = 0.2f;
                if (def.ReserveMax < 0 || reserve[currentIndex] > 0) TryReload();
                return;
            }

            WeaponRig weaponRig = CurrentRig;
            Vector3 muzzlePos = weaponRig.muzzle.position;
            // 真正的射线/曳光起点就是枪口；但方向只在水平面内：
            // 即使准星压在脚边/地面/矮掩体上，子弹也平行于地面飞出，不产生任何垂直分量。
            Vector3 dir = aimDirection;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = owner.AimDirection;
            dir.y = 0f;
            dir.Normalize();

            mag[currentIndex]--;
            cooldown = def.FireInterval;
            recoil = Mathf.Min(1.25f, recoil + 1f);
            // 瞄准越完整，连射扩散越小；完全瞄准时不再累积扩散，持续扫射也不会把准星撑开。
            bloom = Mathf.Min(def.BloomMax, bloom + def.BloomPerShot * (1f - owner.AimBlend));
            if (mag[currentIndex] <= 0) autoReloadTimer = 0.18f;
            ShotsFired++;
            if (owner.IsAiming) AimedShots++;

            Vector3 right = Vector3.Cross(Vector3.up, dir);
            if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
            right.Normalize();

            if (fx != null)
            {
                fx.MuzzleFlash(muzzlePos, dir, def.MuzzleFlashScale, def.TracerColor);
                fx.EjectCasing(weaponRig.ejectPort.position, dir, right);
            }
            if (audioMgr != null) audioMgr.PlayGun(def.Id);
            if (gm.CameraRig != null) gm.CameraRig.Shake(def.Shake);
            // 扇形闪光用世界空间灯光（由 FxManager 维护）：开火瞬间摆到人物前方，
            // 之后不跟随人物/枪口转动，下一发才重新定位。
            if (fx != null)
            {
                float angle = def.Id == WeaponId.Shotgun ? 90f : 78f;
                fx.MuzzleFanFlash(owner.transform.position, dir, def.FlashLightIntensity, def.FlashLightRange,
                    def.FlashLightDuration, angle);
            }

            // 把同一枪里的多颗弹丸按僵尸聚合，避免霰弹枪一枪刷出 9 个伤害数字。
            aggregates.Clear();
            aggregateList.Clear();
            float totalSpread = CurrentSpread;
            bool allowHeadshot = AimRules.AllowsHeadshot(owner);
            int headHitsThisShot = 0;
            for (int p = 0; p < def.Pellets; p++)
            {
                float angle = Random.Range(-totalSpread, totalSpread);
                Vector3 pelletDir = Quaternion.Euler(0f, angle, 0f) * dir;
                Vector3 endPoint = muzzlePos + pelletDir * def.Range;
                RaycastHit hit;
                if (Physics.Raycast(muzzlePos, pelletDir, out hit, def.Range, GameLayers.HitMask, QueryTriggerInteraction.Collide))
                {
                    endPoint = hit.point;
                    ZombieHitbox hitbox = hit.collider.GetComponent<ZombieHitbox>();
                    if (hitbox != null && hitbox.Owner != null && !hitbox.Owner.IsDead)
                    {
                        float falloff = 1f;
                        if (hit.distance > def.FalloffStart)
                        {
                            float k = Mathf.InverseLerp(def.FalloffStart, def.Range, hit.distance);
                            falloff = Mathf.Lerp(1f, def.MinDamageFactor, k);
                        }
                        float pelletDamage = def.Damage * falloff * Random.Range(0.92f, 1.08f);
                        // 爆头不再依赖命中头部碰撞体：完全瞄准后，命中僵尸的子弹直接按爆头结算。
                        bool headshot = allowHeadshot;
                        if (headshot)
                        {
                            pelletDamage *= AimRules.HeadshotDamageMultiplier;
                            headHitsThisShot++;
                        }
                        HitAggregate agg;
                        if (!aggregates.TryGetValue(hitbox.Owner, out agg))
                        {
                            agg = new HitAggregate { zombie = hitbox.Owner, point = hit.point, direction = pelletDir };
                            aggregates[hitbox.Owner] = agg;
                            aggregateList.Add(agg);
                        }
                        agg.damage += pelletDamage;
                        agg.pellets++;
                        if (headshot) agg.headshot = true;
                    }
                    else if (hit.collider.gameObject.layer == GameLayers.Environment && fx != null)
                    {
                        fx.ImpactBurst(hit.point, hit.normal);
                    }
                }
                if (fx != null) fx.Tracer(muzzlePos, endPoint, def.TracerColor, def.Id == WeaponId.Shotgun ? 0.028f : 0.036f);
            }

            if (headHitsThisShot > 0)
            {
                HeadshotShots++;
                HeadshotHits += headHitsThisShot;
            }

            bool anyKill = false;
            bool anyHit = false;
            bool anyHeadshot = false;
            for (int i = 0; i < aggregateList.Count; i++)
            {
                HitAggregate agg = aggregateList[i];
                if (agg.zombie == null || agg.zombie.IsDead) continue;
                bool killed = agg.zombie.TakeDamage(agg.damage, agg.point, agg.direction, def, agg.pellets, agg.headshot);
                anyHit = true;
                if (agg.headshot) anyHeadshot = true;
                if (killed) anyKill = true;
            }
            if (anyHit && fx != null)
            {
                float baseStrength = def.Id == WeaponId.Shotgun ? 1.05f : 0.85f;
                float strength = anyKill ? 1.2f : baseStrength;
                if (anyHeadshot) strength = Mathf.Max(strength, anyKill ? 1.3f : 1.12f);
                fx.HitConfirm(anyKill, strength, anyHeadshot);
            }

            // 连射上限与扫射扣进度：
            // - 完全瞄准下达到 AimedShotLimit 的那发仍按爆头结算；随后瞄准被打断并扣 AimRules.AimInterruptPenalty。
            // - 打断后继续瞄准扫射：每开一枪都再扣同一比例，直到松开开火键后重新补满瞄准。
            // - 按住开火键期间 PlayerController 不会让 AimBlend 回升。
            if (def.AimedShotLimit > 0)
            {
                if (allowHeadshot)
                {
                    aimedStreak++;
                    if (aimedStreak >= def.AimedShotLimit)
                    {
                        aimedStreak = 0;
                        AimBreaks++;
                        owner.ApplyAimPenalty(AimRules.AimInterruptPenalty);
                    }
                }
                else if (owner.IsAiming)
                {
                    // 尚未回满瞄准（包括刚按下右键就边瞄边射）时，每发继续扣同一比例。
                    owner.ApplyAimPenalty(AimRules.AimInterruptPenalty);
                }
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (gm == null) gm = GameManager.Instance;
            if (gm == null || rig == null) return;

            if (gm.State != GameState.Playing)
            {
                if (gm.State == GameState.Paused) return;
                ApplyGunTransform(dt);
                return;
            }

            // 松开右键、切换武器、瞄准被打断等任何原因导致不再完全瞄准时，重新计算连续瞄准射击数。
            if (aimedStreak > 0 && (owner == null || !owner.IsAiming || owner.AimBlend < 0.999f))
                aimedStreak = 0;

            cooldown = Mathf.Max(0f, cooldown - dt);
            switchLock = Mathf.Max(0f, switchLock - dt);
            bloom = Mathf.MoveTowards(bloom, 0f, CurrentDef.BloomRecover * dt);
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 10f);

            if (reloading)
            {
                reloadTimer += dt;
                if (reloadTimer >= reloadDuration)
                {
                    if (CurrentDef.ShellByShell) CompleteShellLoad();
                    else CompleteReload();
                }
            }
            else if (autoReloadTimer > 0f)
            {
                autoReloadTimer -= dt;
                if (autoReloadTimer <= 0f && mag[currentIndex] <= 0)
                {
                    autoReloadTimer = 0f;
                    TryReload();
                }
            }

            ApplyGunTransform(dt);
        }

        void ApplyGunTransform(float dt)
        {
            if (rig == null || rig.gunRoot == null) return;
            float targetTilt = reloading ? 24f : 0f;
            reloadTilt = Mathf.MoveTowards(reloadTilt, targetTilt, Mathf.Max(dt, 0f) * 190f);
            float switchT = switchLock > 0f ? Mathf.Sin(Mathf.Clamp01(switchLock / 0.24f) * Mathf.PI) * 14f : 0f;
            float kick = recoil * CurrentDef.Kick;
            rig.gunRoot.localPosition = rig.gunBaseLocalPos + new Vector3(0f, -reloadTilt * 0.0018f, -kick);
            rig.gunRoot.localRotation = Quaternion.Euler(-recoil * CurrentDef.RecoilAngle + reloadTilt + switchT, 0f, 0f);
        }
    }
}
