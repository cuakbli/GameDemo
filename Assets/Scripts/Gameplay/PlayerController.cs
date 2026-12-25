using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 玩家控制：WASD 移动、鼠标瞄准、左键射击、按住右键精确瞄准、R 换弹、Shift 冲刺、1/2/3 换枪。
    /// 输入与表现分离，自动试玩（AutoPilot）可以通过 AutoMode 直接驱动同一套逻辑。
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public const float MaxHealth = 100f;
        public const float MoveSpeed = 6.3f;
        public const float DashSpeed = 16.5f;
        public const float DashDuration = 0.17f;
        public const float DashCooldown = 1.75f;

        public bool AutoMode;
        public Vector2 AutoMove;
        public bool AutoFire;
        public Vector3 AutoAimPoint;
        public bool AutoReload;
        public bool AutoDash;
        public bool AutoAim;

        public float Health { get; private set; } = MaxHealth;
        public float Health01 { get { return Mathf.Clamp01(Health / MaxHealth); } }
        public bool Alive { get { return Health > 0.001f; } }
        public float DamageFlash { get; private set; }
        public float DashCooldown01 { get { return Mathf.Clamp01(1f - dashCooldownTimer / DashCooldown); } }
        public bool IsDashing { get { return dashTime > 0f; } }
        public bool IsInvulnerable { get { return invulnerability > 0f || dashTime > 0f; } }
        public float HealthRegenDelay { get { return timeSinceDamage; } }
        public Vector3 AimPoint { get { return aimPoint; } }
        public Vector3 AimDirection { get { return aimDirection; } }
        public Vector3 PlanarVelocity { get { return planarVelocity; } }
        public float PlanarSpeed { get { return planarVelocity.magnitude; } }
        public PlayerRig Rig { get { return rig; } }
        public WeaponController Weapons { get { return weapons; } }
        public bool IsAiming { get { return isAiming; } }
        public float AimBlend { get { return aimBlend; } }

        PlayerRig rig;
        Camera cam;
        CharacterController controller;
        WeaponController weapons;
        GameAudio audioMgr;
        FxManager fx;
        GameManager gm;

        Vector3 aimPoint;
        Vector3 aimDirection = Vector3.forward;
        Vector3 planarVelocity;
        Vector3 dashDir;
        float dashTime;
        float dashCooldownTimer;
        float invulnerability;
        float timeSinceDamage = 99f;
        float inputLock;
        float damageFlash;
        float currentAimYaw;
        bool wasAutoFire;
        bool isAiming;
        bool recoveringAimPenalty;
        float aimBlend;

        public void Setup(PlayerRig playerRig, Camera playerCamera, CharacterController charController,
            WeaponController weaponController, GameAudio audioManager, FxManager fxManager, GameManager manager)
        {
            rig = playerRig;
            cam = playerCamera;
            controller = charController;
            weapons = weaponController;
            audioMgr = audioManager;
            fx = fxManager;
            gm = manager;
            gameObject.layer = GameLayers.Player;
        }

        public void OnRunStarted()
        {
            transform.position = new Vector3(0f, 0f, 0f);
            transform.rotation = Quaternion.identity;
            if (controller != null) controller.enabled = true;
            Health = MaxHealth;
            aimDirection = Vector3.forward;
            aimPoint = new Vector3(0f, 0f, 9f);
            currentAimYaw = 0f;
            planarVelocity = Vector3.zero;
            dashTime = 0f;
            dashCooldownTimer = 0f;
            invulnerability = 0.4f;
            timeSinceDamage = 99f;
            damageFlash = 0f;
            inputLock = 0.2f;
            wasAutoFire = false;
            isAiming = false;
            recoveringAimPenalty = false;
            aimBlend = 0f;
            AutoAim = false;
        }

        public void Heal(float amount)
        {
            Health = Mathf.Min(MaxHealth, Health + amount);
        }

        public void AddInvulnerability(float seconds)
        {
            invulnerability = Mathf.Max(invulnerability, seconds);
        }

        /// <summary>切换武器时调用：新枪需要从 0 开始重新完成瞄准（各枪瞄准速度不同）。</summary>
        public void ResetAimProgress()
        {
            aimBlend = 0f;
            recoveringAimPenalty = false;
        }

        /// <summary>
        /// 连射达到上限时以及之后每发扫射时调用：从当前瞄准进度中扣除一定比例（默认见 AimRules.AimInterruptPenalty）。
        /// 不归零（除非进度已经很低）；扣除后 AimBlend 小于 1，需松开开火键并重新瞄准至 100% 才恢复爆头。
        /// </summary>
        public void ApplyAimPenalty(float penalty)
        {
            float deduction = Mathf.Max(0f, penalty);
            if (deduction <= 0f) return;
            aimBlend = Mathf.Clamp01(aimBlend - deduction);
            recoveringAimPenalty = true;
        }

        /// <summary>敌人造成伤害。返回是否真正扣血（冲刺/受击无敌期间会免伤）。</summary>
        public bool Damage(float amount, Vector3 sourcePosition, bool heavy = false)
        {
            if (gm == null || gm.State != GameState.Playing) return false;
            if (!Alive || invulnerability > 0f || dashTime > 0f) return false;
            Health = Mathf.Max(0f, Health - amount);
            invulnerability = heavy ? 0.55f : 0.4f;
            timeSinceDamage = 0f;
            damageFlash = 1f;
            if (audioMgr != null) audioMgr.PlayHurt();
            if (gm.CameraRig != null) gm.CameraRig.Shake(heavy ? 0.85f : 0.5f);
            if (fx != null)
            {
                Vector3 dir = (transform.position - sourcePosition);
                dir.y = 0f;
                fx.BloodBurst(transform.position + Vector3.up * 1.2f, dir.normalized, 0.8f);
            }
            if (Health <= 0.001f)
            {
                dashTime = 0f;
                gm.GameOver();
            }
            return true;
        }

        public void AddDamageFlash(float amount)
        {
            damageFlash = Mathf.Max(damageFlash, Mathf.Clamp01(amount));
        }

        Vector3 ComputeAimPoint()
        {
            if (AutoMode) return AutoAimPoint;
            if (cam == null) return transform.position + Vector3.forward * 8f;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            // 只取光标命中的水平位置（x,z）作为瞄准方向；子弹本身始终水平飞出，
            // 不朝光标的 y 高度俯射/仰射，所以低矮掩体后的敌人不会被“斜向地面”的子弹误伤。
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 200f, GameLayers.HitMask, QueryTriggerInteraction.Collide))
            {
                Vector3 projected = hit.point;
                projected.y = 0f;
                return projected;
            }
            if (Mathf.Abs(ray.direction.y) < 0.0001f) return transform.position + Vector3.forward * 8f;
            float t = -ray.origin.y / ray.direction.y;
            if (t <= 0f) return transform.position + Vector3.forward * 8f;
            Vector3 p = ray.origin + ray.direction * t;
            p.y = 0f;
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;
            if (gm == null || rig == null) return;

            if (inputLock > 0f) inputLock -= udt;

            if (gm.State != GameState.Playing)
            {
                planarVelocity = Vector3.zero;
                isAiming = false;
                recoveringAimPenalty = false;
                aimBlend = 0f;
                if (gm.State == GameState.Menu || gm.State == GameState.GameOver) UpdateIdleAim(dt);
                return;
            }

            timeSinceDamage += dt;
            invulnerability = Mathf.Max(0f, invulnerability - dt);
            dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - dt);
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, dt * 2.4f);
            if (timeSinceDamage > 6.5f && Health < MaxHealth) Health = Mathf.Min(MaxHealth, Health + 3.2f * dt);

            // -----------------------------------------------------------------
            // 输入
            // -----------------------------------------------------------------
            Vector2 moveInput;
            bool fireHeld;
            bool reloadPressed;
            bool dashPressed;
            bool aimHeld;
            bool triggerHeld;
            bool switching = false;
            if (AutoMode)
            {
                moveInput = AutoMove;
                fireHeld = AutoFire;
                reloadPressed = AutoReload;
                dashPressed = AutoDash;
                aimHeld = AutoAim;
                triggerHeld = AutoFire;
                AutoReload = false;
                AutoDash = false;
            }
            else
            {
                moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();
                fireHeld = weapons.CurrentDef.Automatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
                reloadPressed = Input.GetKeyDown(KeyCode.R);
                dashPressed = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
                aimHeld = Input.GetMouseButton(1);
                // 半自动武器也必须用“鼠标是否按住”来阻止边开枪边重新瞄准，
                // 否则可以在扩散期间继续开火的同时把准星收回来。
                triggerHeld = Input.GetMouseButton(0);
                switching = true;
            }

            if (inputLock > 0f)
            {
                fireHeld = false;
                reloadPressed = false;
                dashPressed = false;
                aimHeld = false;
                triggerHeld = false;
                switching = false;
            }

            // -----------------------------------------------------------------
            // 精确瞄准（鼠标右键）：输入状态与表现分离；散布/爆头由 AimRules 决定。
            // -----------------------------------------------------------------
            isAiming = aimHeld;
            WeaponDef aimDef = weapons != null ? weapons.CurrentDef : null;
            float aimStep = dt * AimRules.GetAimProgressPerSecond(aimDef);
            if (isAiming)
            {
                // 扣着扳机时无法重新建立瞄准：连续扫射/连发期间准星保持扩散，
                // 必须先松开开火键、继续按住右键，准星才会按瞄准速度收紧。
                if (!triggerHeld)
                {
                    if (recoveringAimPenalty)
                    {
                        // 被打断后的回正走单独的慢速倍率；初始瞄准仍用各枪 AimTime。
                        aimBlend = Mathf.MoveTowards(aimBlend, 1f, dt * AimRules.GetAimRecoveryProgressPerSecond(aimDef));
                        if (aimBlend >= 1f - 0.00001f)
                        {
                            aimBlend = 1f;
                            recoveringAimPenalty = false;
                        }
                    }
                    else
                    {
                        aimBlend = Mathf.MoveTowards(aimBlend, 1f, aimStep);
                    }
                }
            }
            else
            {
                aimBlend = Mathf.MoveTowards(aimBlend, 0f, aimStep);
                recoveringAimPenalty = false;
            }

            // 准星：取相机射线命中点的水平位置（没有命中时退回 y=0 地面），只用于决定水平朝向。
            aimPoint = ComputeAimPoint();
            Vector3 toAim = aimPoint - transform.position;
            toAim.y = 0f;
            if (toAim.sqrMagnitude > 0.04f)
            {
                aimDirection = toAim.normalized;
                currentAimYaw = Mathf.Atan2(aimDirection.x, aimDirection.z) * Mathf.Rad2Deg;
            }

            // 转向（平滑但足够跟手）
            Quaternion targetRot = Quaternion.Euler(0f, currentAimYaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-26f * dt));

            // -----------------------------------------------------------------
            // 移动 / 冲刺
            // -----------------------------------------------------------------
            Vector3 desired = new Vector3(moveInput.x, 0f, moveInput.y);
            if (desired.sqrMagnitude > 1f) desired.Normalize();

            if (dashPressed && dashCooldownTimer <= 0f && dashTime <= 0f && desired.sqrMagnitude > 0.04f)
            {
                dashDir = desired.normalized;
                dashTime = DashDuration;
                dashCooldownTimer = DashCooldown;
                invulnerability = Mathf.Max(invulnerability, DashDuration + 0.08f);
                if (audioMgr != null) audioMgr.PlayDash();
                if (fx != null) fx.DashBurst(transform.position, dashDir);
                if (gm.CameraRig != null) gm.CameraRig.Shake(0.1f);
            }

            Vector3 planarMove;
            if (dashTime > 0f)
            {
                dashTime -= dt;
                planarMove = dashDir * DashSpeed;
                if (dashTime <= 0f)
                {
                    dashTime = 0f;
                    if (fx != null) fx.DashBurst(transform.position, dashDir);
                }
            }
            else
            {
                float speedMultiplier = Mathf.Lerp(1f, AimRules.MoveSpeedMultiplier, aimBlend);
                planarMove = desired * MoveSpeed * speedMultiplier;
            }

            float vertical = controller.isGrounded ? -2.5f : -20f;
            controller.Move((planarMove + Vector3.up * vertical) * dt);
            Vector3 v = controller.velocity;
            planarVelocity = new Vector3(v.x, 0f, v.z);

            // -----------------------------------------------------------------
            // 武器
            // -----------------------------------------------------------------
            if (fireHeld && inputLock <= 0f)
            {
                // 半自动武器由 WeaponController 的冷却控制实际射速；普通输入下只会在按下那一帧进入这里。
                if (weapons.CurrentDef.Automatic || AutoMode || !wasAutoFire || Input.GetMouseButtonDown(0))
                {
                    weapons.TryFire(aimDirection);
                }
            }
            if (reloadPressed) weapons.TryReload();
            if (switching)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) weapons.SwitchTo(WeaponId.Pistol);
                if (Input.GetKeyDown(KeyCode.Alpha2)) weapons.SwitchTo(WeaponId.Rifle);
                if (Input.GetKeyDown(KeyCode.Alpha3)) weapons.SwitchTo(WeaponId.Shotgun);
                float wheel = Input.mouseScrollDelta.y;
                if (Mathf.Abs(wheel) > 0.01f) weapons.CycleWeapon(wheel > 0f ? -1 : 1);
            }
            wasAutoFire = fireHeld;
        }

        void UpdateIdleAim(float dt)
        {
            if (gm.State == GameState.GameOver) return;
            // 主菜单里让角色保持一个自然、面向镜头方向的站姿。
            currentAimYaw = Mathf.LerpAngle(currentAimYaw, 25f, 1f - Mathf.Exp(-3f * dt));
            transform.rotation = Quaternion.Euler(0f, currentAimYaw, 0f);
        }

        void LateUpdate()
        {
            if (rig == null) return;
            float dt = Time.deltaTime;
            Vector3 localMove = transform.InverseTransformDirection(planarVelocity);
            WeaponRig current = weapons != null ? weapons.CurrentRig : null;
            rig.UpdatePose(dt, localMove, planarVelocity.magnitude, dashTime > 0f, current);
        }

    }
}
