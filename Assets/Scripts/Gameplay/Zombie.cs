using UnityEngine;

namespace Emberline
{
    public enum ZombieKind
    {
        Walker,
        Runner,
        Brute
    }

    public class ZombieHitbox : MonoBehaviour
    {
        public Zombie Owner;
    }

    /// <summary>
    /// 僵尸个体：流场寻路、群体分离、近战前摇、程序化步态、受击闪白、击退与倒地死亡动画。
    /// </summary>
    public class Zombie : MonoBehaviour
    {
        public ZombieKind Kind { get; private set; }
        public bool IsDead { get { return dead; } }
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public float Health01 { get { return MaxHealth > 0f ? Mathf.Clamp01(Health / MaxHealth) : 0f; } }
        public float ScoreValue { get; private set; }
        public float WorldScale { get { return rig != null ? rig.scale : 1f; } }
        public Vector3 HealthBarPosition { get { return transform.position + Vector3.up * (1.98f * WorldScale + 0.38f); } }

        ZombieRig rig;
        FlowField nav;
        PlayerController target;
        WaveDirector waves;
        GameManager gm;
        GameAudio audioMgr;
        FxManager fx;

        float speed;
        float damage;
        float attackRange;
        float attackCooldown;
        float attackWindup;
        float attackCdTimer;
        float windupTimer;
        bool winding;
        bool dead;
        float deadTimer;
        Quaternion deathTargetRotation;
        float phase;
        float seed;
        float flash;
        Color flashColor = Color.white;
        float hitSlow = 1f;
        float walkBlend;
        float groanTimer;
        float spawnTimer;
        Vector3 planarVelocity;
        float knockbackTime;
        float knockbackDuration = 0.12f;
        Vector3 knockbackVelocity;

        public void Init(ZombieKind kind, float healthScale, float damageScale, float speedBonus,
            PlayerController player, FlowField flow, WaveDirector director, GameAudio audioManager,
            FxManager effects, GameManager manager)
        {
            Kind = kind;
            target = player;
            nav = flow;
            waves = director;
            audioMgr = audioManager;
            fx = effects;
            gm = manager;
            seed = Random.Range(0f, 100f);
            gameObject.layer = GameLayers.Zombie;

            float baseHp, baseSpeed, baseDamage, baseWindup, baseCd;
            int baseScore;
            switch (kind)
            {
                case ZombieKind.Runner:
                    baseHp = 42f; baseSpeed = 4.45f; baseDamage = 6f; baseWindup = 0.24f; baseCd = 0.95f; baseScore = 150;
                    break;
                case ZombieKind.Brute:
                    baseHp = 380f; baseSpeed = 1.55f; baseDamage = 22f; baseWindup = 0.55f; baseCd = 1.9f; baseScore = 500;
                    break;
                default:
                    baseHp = 58f; baseSpeed = 2.55f; baseDamage = 9f; baseWindup = 0.32f; baseCd = 1.2f; baseScore = 100;
                    break;
            }

            rig = CharacterFactory.BuildZombie(transform, kind);
            float scale = rig.scale;
            float cap = kind == ZombieKind.Runner ? 6.3f : kind == ZombieKind.Walker ? 3.9f : 2.3f;
            speed = Mathf.Min(cap, baseSpeed + speedBonus * (kind == ZombieKind.Brute ? 0.35f : 1f) + Random.Range(-0.08f, 0.14f) * baseSpeed);
            MaxHealth = Health = baseHp * healthScale;
            damage = baseDamage * damageScale;
            attackRange = (kind == ZombieKind.Brute ? 2.28f : kind == ZombieKind.Runner ? 1.56f : 1.78f) * Mathf.Lerp(0.95f, 1f, scale);
            attackWindup = baseWindup;
            attackCooldown = baseCd;
            attackCdTimer = Random.Range(0.1f, 0.5f);
            ScoreValue = baseScore * (1f + (Mathf.Max(1f, healthScale) - 1f) * 0.5f);
            groanTimer = Random.Range(2f, 9f);
            spawnTimer = 0f;

            // 子弹是水平飞行的，用一整颗胶囊覆盖全身（含头部高度），保证不同身高的僵尸都能被水平枪线命中。
            CapsuleCollider collider = gameObject.AddComponent<CapsuleCollider>();
            collider.isTrigger = true;
            collider.height = 1.86f;
            collider.radius = 0.4f;
            collider.center = new Vector3(0f, 0.93f, 0f);
            ZombieHitbox hitbox = gameObject.AddComponent<ZombieHitbox>();
            hitbox.Owner = this;

            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            rig.ApplyFlash(0f, Color.white);
            rig.visual.localScale = Vector3.one * 0.55f;
            UpdateVisual(0.016f, 0f, false, 0f);
        }

        void Update()
        {
            if (gm == null || rig == null) return;
            float dt = Time.deltaTime;
            if (dead)
            {
                UpdateDead(dt);
                return;
            }
            if (gm.State != GameState.Playing || target == null || !target.Alive)
            {
                flash = Mathf.MoveTowards(flash, 0f, dt * 6f);
                rig.ApplyFlash(flash, flashColor);
                UpdateVisual(dt, 0f, false, 0f);
                return;
            }

            flash = Mathf.MoveTowards(flash, 0f, dt * 7f);
            rig.ApplyFlash(flash, flashColor);
            hitSlow = Mathf.MoveTowards(hitSlow, 1f, dt * 3.5f);
            spawnTimer += dt;

            // 击退位移：带缓出的推动，既不是原地不动，也不是瞬移；遇到不可走格立刻停住。
            if (knockbackTime > 0f)
            {
                float step = Mathf.Min(dt, knockbackTime);
                float progress = 1f - Mathf.Clamp01(knockbackTime / Mathf.Max(0.01f, knockbackDuration));
                float speedScale = Mathf.Lerp(1.75f, 0.25f, progress);
                Vector3 delta = knockbackVelocity * (speedScale * step);
                Vector3 pushed = new Vector3(transform.position.x + delta.x, 0f, transform.position.z + delta.z);
                if (nav == null || nav.IsFreeWithRadius(pushed, 0.3f * rig.scale))
                    transform.position = pushed;
                else
                    knockbackTime = 0f;
                knockbackTime -= dt;
                if (knockbackTime <= 0f)
                {
                    knockbackTime = 0f;
                    knockbackVelocity = Vector3.zero;
                }
            }

            Vector3 pos = transform.position;
            pos.y = 0f;
            transform.position = pos;
            Vector3 toPlayer = target.transform.position - pos;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            Vector3 dirToPlayer = dist > 0.001f ? toPlayer / dist : Vector3.forward;

            // 攻击前摇：抬手蓄力，结束时若玩家仍在范围内则造成伤害。
            if (winding)
            {
                windupTimer -= dt;
                TurnTowards(dirToPlayer, Kind == ZombieKind.Brute ? 220f : 540f, dt);
                float progress = 1f - Mathf.Clamp01(windupTimer / Mathf.Max(0.01f, attackWindup));
                UpdateVisual(dt, 0f, true, progress);
                if (windupTimer <= 0f)
                {
                    winding = false;
                    attackCdTimer = attackCooldown;
                    if (dist <= attackRange + 0.9f)
                    {
                        bool connected = target.Damage(damage, pos, Kind == ZombieKind.Brute);
                        if (connected && fx != null)
                        {
                            Vector3 hitPos = target.transform.position + Vector3.up * 1.0f - dirToPlayer * 0.25f;
                            if (Kind == ZombieKind.Brute) fx.ImpactBurst(target.transform.position + dirToPlayer * 0.2f + Vector3.up * 0.15f, Vector3.up);
                        }
                    }
                }
                return;
            }

            attackCdTimer = Mathf.Max(0f, attackCdTimer - dt);
            if (dist <= attackRange && attackCdTimer <= 0f && knockbackTime <= 0f)
            {
                winding = true;
                windupTimer = attackWindup;
                attackCdTimer = attackWindup + attackCooldown;
                return;
            }

            // 流场寻路 + 群体分离
            Vector3 navDir = nav != null ? nav.GetDirection(pos, target.transform.position) : dirToPlayer;
            Vector3 separation = ComputeSeparation(pos);
            Vector3 desired = navDir + separation * 0.85f;
            if (desired.sqrMagnitude < 0.01f) desired = navDir;
            desired.y = 0f;
            desired.Normalize();

            float stopDist = attackRange * 0.78f;
            float slow = Mathf.Lerp(0.55f, 1f, hitSlow);
            float moveFactor = knockbackTime > 0f ? 0f : 1f;
            if (dist < stopDist + 0.28f)
                moveFactor = Mathf.Clamp01((dist - stopDist * 0.82f) / Mathf.Max(0.05f, stopDist * 0.32f));

            Vector3 velocity = desired * speed * slow * moveFactor;
            Vector3 next = pos + velocity * dt;
            float radius = 0.3f * rig.scale;
            if (nav == null || nav.IsFreeWithRadius(next + desired * 0.12f, radius))
            {
                transform.position = next;
                planarVelocity = velocity;
            }
            else
            {
                Vector3 altVel = navDir * speed * slow * moveFactor;
                Vector3 alt = pos + altVel * dt;
                if (nav.IsFreeWithRadius(alt + navDir * 0.1f, radius * 0.8f))
                {
                    transform.position = alt;
                    planarVelocity = altVel;
                }
                else
                {
                    planarVelocity = Vector3.zero;
                }
            }
            transform.position = new Vector3(transform.position.x, 0f, transform.position.z);

            Vector3 faceDir = dist < 4.2f ? dirToPlayer : (planarVelocity.sqrMagnitude > 0.02f ? planarVelocity.normalized : dirToPlayer);
            TurnTowards(faceDir, Kind == ZombieKind.Brute ? 170f : 420f, dt);
            UpdateVisual(dt, planarVelocity.magnitude, false, 0f);

            // 低吼
            groanTimer -= dt;
            if (groanTimer <= 0f)
            {
                groanTimer = Random.Range(4.8f, 11.5f);
                if (audioMgr != null && dist < 30f) audioMgr.PlayGroan(Kind, dist + (Kind == ZombieKind.Brute ? -4f : 0f));
            }
        }

        Vector3 ComputeSeparation(Vector3 pos)
        {
            if (waves == null) return Vector3.zero;
            Vector3 sum = Vector3.zero;
            var list = waves.Zombies;
            for (int i = 0; i < list.Count; i++)
            {
                Zombie other = list[i];
                if (other == null || other == this || other.dead) continue;
                Vector3 diff = pos - other.transform.position;
                diff.y = 0f;
                float d = diff.magnitude;
                float wanted = (rig.scale + other.rig.scale) * 0.55f;
                if (d < wanted && d > 0.001f)
                {
                    sum += diff / d * (1f - d / wanted);
                }
                else if (d <= 0.001f)
                {
                    sum += new Vector3(Mathf.Sin(seed + i), 0f, Mathf.Cos(seed + i));
                }
            }
            return sum;
        }

        void TurnTowards(Vector3 dir, float degreesPerSecond, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), degreesPerSecond * dt);
        }

        void UpdateVisual(float dt, float planarSpeed, bool attacking, float attackProgress)
        {
            if (dt > 0f)
            {
                float freq = Kind == ZombieKind.Runner ? 1.42f : Kind == ZombieKind.Brute ? 0.8f : 1f;
                phase += dt * Mathf.Lerp(1.1f, 6.8f, Mathf.Clamp01(planarSpeed / 3.6f)) * freq;
            }
            float targetBlend = planarSpeed > 0.15f ? 1f : 0f;
            walkBlend = Mathf.MoveTowards(walkBlend, targetBlend, dt * 8f);
            float swing = Mathf.Sin(phase) * rig.legSwing * walkBlend;
            rig.legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rig.legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            float attackPose = 0f;
            if (attacking)
            {
                // 前 55% 抬手蓄力，后 45% 猛砸下来
                attackPose = attackProgress < 0.55f
                    ? -Mathf.SmoothStep(0f, 1f, attackProgress / 0.55f) * 30f
                    : Mathf.Lerp(-30f, 58f, Mathf.SmoothStep(0f, 1f, (attackProgress - 0.55f) / 0.45f));
            }

            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.04f * walkBlend;
            rig.visual.localPosition = new Vector3(Mathf.Sin(phase * 0.5f + seed) * 0.025f * walkBlend, bob, 0f);
            float grow = Mathf.SmoothStep(0.55f, 1f, Mathf.Clamp01(spawnTimer / 0.28f));
            rig.visual.localScale = Vector3.one * grow;

            float leanBase = Kind == ZombieKind.Runner ? 17f : Kind == ZombieKind.Brute ? 8f : 9f;
            float lean = leanBase + walkBlend * 5f + attackPose * 0.22f;
            rig.torso.localRotation = Quaternion.Euler(lean, Mathf.Sin(phase) * 0.09f * walkBlend, Mathf.Sin(phase * 0.5f + seed) * 0.055f);
            rig.head.localRotation = Quaternion.Euler(
                -6f + Mathf.Sin(phase * 0.5f + seed) * 5f - attackPose * 0.18f,
                Mathf.Sin(Time.time * 0.8f + seed) * 13f,
                Mathf.Sin(Time.time * 0.65f + seed * 1.7f) * 7f);

            float raise = rig.armRaise - attackPose;
            float armSway = Mathf.Sin(phase + seed) * 7f * walkBlend;
            rig.armL.localRotation = Quaternion.Euler(-raise - armSway, 0f, -rig.armSpread - Mathf.Sin(Time.time * 1.2f + seed) * 3f);
            rig.armR.localRotation = Quaternion.Euler(-raise + armSway, 0f, rig.armSpread + Mathf.Sin(Time.time * 1.1f + seed * 1.3f) * 3f);
            float bend = rig.forearmBend + Mathf.Sin(phase + seed) * 5f * walkBlend - attackPose * 0.3f;
            rig.forearmL.localRotation = Quaternion.Euler(-bend, 0f, 0f);
            rig.forearmR.localRotation = Quaternion.Euler(-bend - 4f, 0f, 0f);
        }

        /// <summary>命中判定。amount 已是最终伤害，pellets 表示由几颗弹丸聚合而来。</summary>
        public bool TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection, WeaponDef weapon, int pellets,
            bool headshot = false)
        {
            if (dead) return false;
            amount = Mathf.Max(1f, amount);
            Health -= amount;
            flash = 1f;
            flashColor = headshot ? new Color(1f, 0.86f, 0.42f) : Color.white;
            hitSlow = 0.35f;

            if (fx != null)
            {
                Color numberColor = Color.white;
                float numSize = 29f;
                bool important = false;
                if (weapon.Id == WeaponId.Shotgun) { numberColor = new Color(1f, 0.7f, 0.32f); numSize = 38f; important = true; }
                else if (weapon.Id == WeaponId.Pistol) { numberColor = new Color(1f, 0.9f, 0.55f); numSize = 31f; }
                else { numberColor = new Color(0.9f, 1f, 0.72f); numSize = 28f; }
                if (Kind == ZombieKind.Brute) { numSize += 4f; numberColor = Color.Lerp(numberColor, new Color(1f, 0.55f, 0.2f), 0.4f); important = true; }
                if (headshot) { numberColor = new Color(1f, 0.88f, 0.28f); numSize += 7f; important = true; }
                fx.DamageNumber(hitPoint + Vector3.up * 0.15f, amount, numberColor, numSize, important);
                fx.BloodBurst(hitPoint, hitDirection, Kind == ZombieKind.Brute ? 1.25f : 0.9f);
            }
            if (audioMgr != null) audioMgr.PlayHit();

            // 击退：带缓出的推动；霰弹枪按命中弹丸数放大，重型感染者几乎不后退。
            Vector3 kb = hitDirection;
            kb.y = 0f;
            if (kb.sqrMagnitude > 0.0001f)
            {
                float resist = Kind == ZombieKind.Brute ? 0.1f : Kind == ZombieKind.Runner ? 1.15f : 1f;
                float pelletScale = 1f + Mathf.Max(0, pellets - 1) * weapon.KnockbackPerExtraPellet;
                float distance = weapon.Knockback * resist * pelletScale;
                if (distance > 0.001f)
                {
                    knockbackDuration = Mathf.Max(0.04f, weapon.KnockbackTime);
                    knockbackTime = knockbackDuration;
                    knockbackVelocity = kb.normalized * (distance / knockbackDuration);
                }
            }

            if (Health <= 0f)
            {
                Die(hitDirection);
                return true;
            }
            return false;
        }

        void Die(Vector3 hitDirection)
        {
            dead = true;
            deadTimer = 0f;
            Health = 0f;
            winding = false;
            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
            deathTargetRotation = transform.rotation * Quaternion.Euler(82f, 0f, Random.Range(-26f, 26f));
            phase = 0f;
            Vector3 pos = transform.position;
            if (fx != null)
            {
                fx.BloodBurst(pos + Vector3.up * 0.95f, hitDirection, Kind == ZombieKind.Brute ? 1.5f : 1.15f);
                fx.BloodDecal(pos, rig.scale);
                fx.BloodBurst(pos + Vector3.up * 0.3f, hitDirection, 0.7f);
            }
            if (audioMgr != null) audioMgr.PlayDeath();
            if (waves != null) waves.OnZombieDied(this);
        }

        void UpdateDead(float dt)
        {
            deadTimer += dt;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, deathTargetRotation, 550f * dt);
            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            rig.ApplyFlash(flash, flashColor);
            // 倒下的同时手臂松垂
            float flop = Mathf.Clamp01(deadTimer / 0.35f);
            rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation, Quaternion.Euler(8f, 0f, 0f), flop * dt * 8f);
            rig.legL.localRotation = Quaternion.Slerp(rig.legL.localRotation, Quaternion.Euler(10f, 0f, 0f), flop * dt * 8f);
            rig.legR.localRotation = Quaternion.Slerp(rig.legR.localRotation, Quaternion.Euler(-10f, 0f, 0f), flop * dt * 8f);
            rig.armL.localRotation = Quaternion.Slerp(rig.armL.localRotation, Quaternion.Euler(-32f, 0f, -38f), flop * dt * 7f);
            rig.armR.localRotation = Quaternion.Slerp(rig.armR.localRotation, Quaternion.Euler(-32f, 0f, 38f), flop * dt * 7f);
            rig.forearmL.localRotation = Quaternion.Slerp(rig.forearmL.localRotation, Quaternion.Euler(-15f, 0f, 0f), flop * dt * 7f);
            rig.forearmR.localRotation = Quaternion.Slerp(rig.forearmR.localRotation, Quaternion.Euler(-15f, 0f, 0f), flop * dt * 7f);

            float sink = Mathf.Max(0f, deadTimer - 1.45f) * 0.8f;
            float pop = Mathf.Sin(Mathf.Clamp01(deadTimer / 0.4f) * Mathf.PI) * 0.06f;
            rig.visual.localPosition = new Vector3(0f, pop - sink, 0f);
            if (deadTimer > 1.2f)
            {
                float fade = Mathf.Clamp01(1f - (deadTimer - 1.2f) / 1.6f);
                rig.visual.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, fade);
            }
            if (deadTimer >= 2.85f) Destroy(gameObject);
        }
    }
}
