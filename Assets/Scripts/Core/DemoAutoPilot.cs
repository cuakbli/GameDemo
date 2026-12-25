using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 自动试玩脚本（仅在命令行带 -autopilot 时启用）：
    /// 自动开始、绕场走位、瞄准最近僵尸、轮换三把武器、风筝与冲刺，并按时间截图、输出 JSON 报告、自动退出。
    /// 这是给构建产物做冒烟测试和验收截图用的，不影响正常游玩。
    /// </summary>
    public class DemoAutoPilot : MonoBehaviour
    {
        [Serializable]
        public class AutoReport
        {
            public bool finished;
            public bool started;
            public string finalState;
            public int wave;
            public int totalWavesReached;
            public int kills;
            public int score;
            public float elapsedSeconds;
            public float health;
            public string currentWeapon;
            public float averageFps;
            public float worstFps;
            public int shotsFired;
            public int aimedShots;
            public int headshotShots;
            public int headshotHits;
            public int magazinesDropped;
            public int shotgunShellsLoaded;
            public int aimBreaks;
            public float aimHoldSeconds;
            public bool showcase;
            public int errorCount;
            public string firstError;
            public List<string> screenshots = new List<string>();
            public string note;
            public bool passed;
        }

        GameManager gm;
        PlayerController player;
        WaveDirector waves;
        WeaponController weapons;
        GameHud hud;

        string shotDir;
        string reportDir;
        string reportPath;
        float duration = 60f;
        float elapsed;
        float runStartedAt = -1f;
        float startDelay = 2.4f;
        float lastRealTime;
        float gameOverAt = -1f;
        bool gameOverShotTaken;
        bool menuShotTaken;
        bool finished;
        bool started;
        bool logHooked;
        bool uiTour;
        bool noFire;
        float shotEvery;
        bool showcase;
        bool showcaseStarted;
        bool helpOpened;
        bool helpShotTaken;
        bool helpClosed;
        bool tourPauseDone;
        float pauseStartedAt = -1f;
        bool pauseShotTaken;
        bool aimShotTaken;
        int shotCounter;
        int errorCount;
        string firstError = "";
        float totalFrameTime;
        int frameCount;
        float worstFrameDelta;
        float lastShotTime = -999f;
        float aimHoldSeconds;
        float nextPeriodicShot;

        readonly List<float> pendingShotTimes = new List<float>();
        int pendingShotCursor;
        readonly List<string> screenshots = new List<string>();
        readonly AutoReport report = new AutoReport();

        readonly Vector3[] waypoints =
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(7f, 0f, 0.5f),
            new Vector3(7f, 0f, 5.2f),
            new Vector3(0f, 0f, 5.2f),
            new Vector3(-7f, 0f, 5.2f),
            new Vector3(-7f, 0f, 0.5f)
        };
        int waypointIndex;
        float nextWeaponSwitch = 11f;

        public void Init(GameManager manager, string[] args)
        {
            gm = manager;
            player = gm.Player;
            waves = gm.Waves;
            weapons = gm.Weapons;
            hud = FindFirstObjectByType<GameHud>();
            if (hud == null) hud = gameObject.AddComponent<GameHud>();

            shotDir = ArgValue(args, "-shotDir", Path.Combine(Application.dataPath, "..", "screenshots"));
            reportDir = ArgValue(args, "-reportDir", shotDir);
            duration = ArgFloat(args, "-autoquit", 60f);
            uiTour = HasArg(args, "-uitour");
            noFire = HasArg(args, "-nofire");
            shotEvery = ArgFloat(args, "-shotEvery", 0f);
            nextPeriodicShot = 1.0f;
            showcase = HasArg(args, "-showcase");
            Directory.CreateDirectory(shotDir);
            Directory.CreateDirectory(reportDir);
            reportPath = Path.Combine(reportDir, "autopilot_report.json");
            startDelay = showcase ? 1.8f : uiTour ? 3.4f : 2.4f;
            lastRealTime = Time.realtimeSinceStartup;
            for (int i = 0; i < 8; i++)
            {
                float t = 1.8f + i * 7.2f;
                if (t < duration) pendingShotTimes.Add(t);
            }
            if (player != null) player.AutoMode = true;
            Application.logMessageReceived += OnLog;
            logHooked = true;
            Debug.Log("[AutoPilot] Init. duration=" + duration + "s, uiTour=" + uiTour + ", noFire=" + noFire + ", shots=" + shotDir + ", report=" + reportPath);
        }

        void OnDestroy()
        {
            if (logHooked) Application.logMessageReceived -= OnLog;
        }

        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errorCount++;
                if (string.IsNullOrEmpty(firstError)) firstError = condition;
            }
        }

        static string ArgValue(string[] args, string key, string fallback)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return fallback;
        }

        static float ArgFloat(string[] args, string key, float fallback)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                {
                    float v;
                    if (float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) return v;
                }
            }
            return fallback;
        }

        static bool HasArg(string[] args, string key)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        void Update()
        {
            if (gm == null || finished) return;
            // 首帧/加载帧的 unscaledDeltaTime 可能是十几秒，直接使用会让 AutoPilot 的整条时间线瞬间跑完；
            // 这里基于真实时间并钳制单帧步长，保证菜单、帮助、暂停、战斗截图都能按顺序出现。
            float now = Time.realtimeSinceStartup;
            float udt = Mathf.Clamp(now - lastRealTime, 0f, 0.1f);
            lastRealTime = now;
            elapsed += udt;
            if (runStartedAt >= 0f)
            {
                // 跳过开局前三秒的加载抖动，统计稳定的战斗帧率
                if (elapsed - runStartedAt > 3f)
                {
                    totalFrameTime += udt;
                    frameCount++;
                    if (udt > worstFrameDelta) worstFrameDelta = udt;
                }
            }
            if (gm.Audio != null) gm.Audio.StartAmbient();

            if (!menuShotTaken && elapsed >= 1.5f)
            {
                menuShotTaken = true;
                TakeShot("01_main_menu");
            }
            if (uiTour && menuShotTaken)
            {
                if (!helpOpened && elapsed >= 1.85f)
                {
                    if (hud != null) hud.ShowHelpForTour();
                    helpOpened = true;
                }
                if (helpShotTaken && !helpClosed && elapsed >= 2.8f)
                {
                    if (hud != null) hud.CloseHelp();
                    helpClosed = true;
                }
                else if (helpOpened && !helpShotTaken && elapsed >= 2.35f)
                {
                    TakeShot("02_ui_help");
                    helpShotTaken = true;
                }
            }
            if (!started && elapsed >= startDelay)
            {
                started = true;
                runStartedAt = elapsed;
                gm.StartRun();
                Debug.Log("[AutoPilot] Run started.");
            }
            if (!started) return;

            if (showcase)
            {
                if (!showcaseStarted)
                {
                    showcaseStarted = true;
                    StartCoroutine(ShowcaseRoutine());
                }
                return;
            }

            float runElapsed = elapsed - runStartedAt;
            if (gm.State == GameState.Playing)
            {
                Drive(runElapsed);
                if (player != null && player.IsAiming) aimHoldSeconds += Time.deltaTime;
                if (uiTour && !tourPauseDone && runElapsed >= 3.3f)
                {
                    tourPauseDone = true;
                    pauseStartedAt = elapsed;
                    pauseShotTaken = false;
                    gm.Pause();
                    Debug.Log("[AutoPilot] UI tour: paused for pause-menu screenshot.");
                    return;
                }
                if (pendingShotCursor < pendingShotTimes.Count && runElapsed >= pendingShotTimes[pendingShotCursor] && elapsed - lastShotTime >= 0.3f)
                {
                    TakeShot("gameplay_" + (pendingShotCursor + 2).ToString("D2"));
                    pendingShotCursor++;
                }
                if (shotEvery > 0f && runElapsed >= nextPeriodicShot)
                {
                    nextPeriodicShot += shotEvery;
                    TakeShot("sample");
                }
                // 专门留一张“按住右键精确瞄准”的验收截图，显示收紧后的准星
                if (!aimShotTaken && player.IsAiming && player.AimBlend >= 0.999f && runElapsed > 1.5f
                    && elapsed - lastShotTime >= 0.35f)
                {
                    aimShotTaken = true;
                    TakeShot("aim_shrink");
                }
                if (runElapsed >= duration)
                {
                    if (uiTour)
                    {
                        Debug.Log("[AutoPilot] UI tour: forcing game over to capture the result screen.");
                        gm.GameOver();
                    }
                    else
                    {
                        TakeShot("99_final");
                        Finish("Survived full autopilot duration.");
                    }
                }
            }
            else if (gm.State == GameState.Paused)
            {
                ClearInputs();
                if (uiTour && pauseStartedAt >= 0f)
                {
                    if (!pauseShotTaken && elapsed - pauseStartedAt >= 0.4f)
                    {
                        pauseShotTaken = true;
                        TakeShot("03_ui_pause");
                    }
                    if (pauseShotTaken && elapsed - pauseStartedAt >= 0.9f)
                    {
                        gm.Resume();
                        Debug.Log("[AutoPilot] UI tour: resumed.");
                    }
                }
            }
            else if (gm.State == GameState.GameOver)
            {
                ClearInputs();
                if (gameOverAt < 0f)
                {
                    gameOverAt = elapsed;
                    Debug.Log("[AutoPilot] Player died at run time " + runElapsed.ToString("0.0") + "s.");
                }
                if (!gameOverShotTaken && elapsed - gameOverAt > 0.95f)
                {
                    gameOverShotTaken = true;
                    TakeShot("99_game_over");
                }
                if (gameOverShotTaken && elapsed - gameOverAt > 1.65f)
                {
                    Finish("Player died; game-over screen captured.");
                }
            }
        }

        void ClearInputs()
        {
            if (player == null) return;
            player.AutoMove = Vector2.zero;
            player.AutoFire = false;
            player.AutoAim = false;
            player.AutoDash = false;
        }

        /// <summary>
        /// 仅用于视觉验收的固定脚本（-showcase）：传送到黑暗角落，依次展示右键准星变化、
        /// 三把枪的枪口火光/扇形照明、手枪与步枪空弹匣掉落、霰弹枪逐发装填。
        /// </summary>
        IEnumerator ShowcaseRoutine()
        {
            yield return new WaitForSeconds(0.35f);
            if (gm.Waves != null)
            {
                gm.Waves.enabled = false;
                gm.Waves.ClearAll();
            }
            Pickup.ClearAll();
            if (player == null || weapons == null) yield break;
            player.AutoMode = true;
            player.AutoMove = Vector2.zero;
            player.AutoFire = false;
            player.AutoDash = false;
            player.AddInvulnerability(600f);

            Vector3 spot = gm.Flow != null ? gm.Flow.NearestWalkable(new Vector3(-20f, 0f, -20f)) : new Vector3(-20f, 0f, -20f);
            spot.y = 0f;
            player.transform.position = spot;
            // 瞄准目标取地面点：枪线只有水平方向，不再朝地面的 y 坐标俯射。
            Vector3 target = spot + new Vector3(0f, 0f, 8f);
            player.AutoAimPoint = target;
            yield return new WaitForSeconds(1.35f);

            // 腰射准星 vs 按住右键后的准星，同一目标点便于对比
            player.AutoAim = false;
            yield return StartCoroutine(WaitForHip());
            TakeShot("showcase_crosshair_hip");
            yield return null;
            player.AutoAim = true;
            yield return StartCoroutine(WaitForFullAim());
            TakeShot("showcase_crosshair_aim");
            yield return null;

            yield return StartCoroutine(ShowcaseWeapon(WeaponId.Pistol, "pistol", target));
            yield return StartCoroutine(ShowcaseWeapon(WeaponId.Rifle, "rifle", target));
            yield return StartCoroutine(ShowcaseWeapon(WeaponId.Shotgun, "shotgun", target));
            yield return StartCoroutine(ShowcaseRifleBurst(target));
            yield return new WaitForSeconds(0.2f);
            Finish("Feature showcase finished.");
        }

        /// <summary>步枪在完全瞄准下打满当前 AimedShotLimit（来自 Tuning/combat.json）截断瞄准状态，再按住自动扫射若干发截逐发累计扣除后的状态。</summary>
        IEnumerator ShowcaseRifleBurst(Vector3 target)
        {
            if (weapons.CurrentIndex != (int)WeaponId.Rifle) weapons.SwitchTo(WeaponId.Rifle);
            player.AutoAim = true;
            player.AutoAimPoint = target;
            yield return null;
            yield return StartCoroutine(WaitForFullAim());
            while (weapons.SwitchLock > 0f) yield return null;

            int aimedLimit = weapons.CurrentDef.AimedShotLimit;
            if (aimedLimit < 1) aimedLimit = 1;
            for (int i = 0; i < aimedLimit; i++)
            {
                weapons.TryFire(player.AimDirection);
                if (i < aimedLimit - 1) yield return new WaitForSeconds(0.14f);
            }
            TakeShot("showcase_rifle_burst_spread");
            // 继续按住开火键扫射：打断后每发还会继续扣 AimInterruptPenalty 对应的瞄准进度；
            // 截取累计扣除后的状态（不应回升到满瞄准）。
            player.AutoFire = true;
            yield return new WaitForSeconds(0.42f);
            player.AutoFire = false;
            TakeShot("showcase_rifle_spray_penalty");
            yield return new WaitForSeconds(0.2f);
        }

        IEnumerator ShowcaseWeapon(WeaponId id, string label, Vector3 target)
        {
            if (weapons.CurrentIndex != (int)id) weapons.SwitchTo(id);
            player.AutoAim = true;
            player.AutoAimPoint = target;
            yield return null;
            yield return StartCoroutine(WaitForFullAim());
            while (weapons.SwitchLock > 0f) yield return null;

            weapons.TryFire(player.AimDirection);
            TakeShot("showcase_flash_" + label);
            yield return new WaitForSeconds(0.3f);

            if (id == WeaponId.Shotgun)
            {
                // 先打掉三发，留出逐发装填的展示空间
                yield return new WaitForSeconds(0.5f);
                weapons.TryFire(player.AimDirection);
                yield return new WaitForSeconds(0.75f);
                weapons.TryFire(player.AimDirection);
                yield return new WaitForSeconds(0.75f);
                weapons.TryReload();
                yield return new WaitForSeconds(0.22f);
                TakeShot("showcase_shellreload_a");
                yield return new WaitForSeconds(0.55f);
                TakeShot("showcase_shellreload_b");
                yield return new WaitForSeconds(0.5f);
            }
            else
            {
                weapons.TryReload();
                yield return new WaitForSeconds(0.25f);
                TakeShot("showcase_magdrop_" + label);
                yield return new WaitForSeconds(weapons.CurrentDef.ReloadTime + 0.2f);
            }
        }

        /// <summary>等待当前武器完成瞄准（AimBlend 到 1）；各武器 AimTime 不同。</summary>
        IEnumerator WaitForFullAim()
        {
            float timeout = 2f;
            float t = 0f;
            while (t < timeout && player != null && !AimRules.AllowsHeadshot(player))
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>等待退出瞄准（准星恢复腰射尺寸）。</summary>
        IEnumerator WaitForHip()
        {
            float timeout = 2f;
            float t = 0f;
            while (t < timeout && player != null && (player.IsAiming || player.AimBlend > 0.001f))
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        void Drive(float runElapsed)
        {
            if (player == null || waves == null || weapons == null) return;
            Vector3 pp = player.transform.position;
            pp.y = 0f;
            Zombie nearest = null;
            float nearestDist = float.MaxValue;
            for (int i = 0; i < waves.Zombies.Count; i++)
            {
                Zombie z = waves.Zombies[i];
                if (z == null || z.IsDead) continue;
                float d = Vector3.Distance(pp, z.transform.position);
                if (d < nearestDist)
                {
                    nearest = z;
                    nearestDist = d;
                }
            }

            // 瞄准与开火
            if (nearest != null)
            {
                float range = Mathf.Min(weapons.CurrentDef.Range * 0.86f, 12.5f);
                bool canShoot = nearestDist <= range && !noFire;
                // 中远距离按住右键完成瞄准后再开火（完全瞄准后命中即爆头）；贴脸时改为腰射，避免降低移速被咬。
                bool holdAim = canShoot && !weapons.IsReloading && nearestDist >= 3.4f;
                player.AutoAim = holdAim;
                player.AutoAimPoint = nearest.transform.position;
                bool aimReady = player.AimBlend >= 0.999f;
                // 换弹中松开扳机：霰弹枪逐发装填时不会被自动试玩立刻打断，能完整走完装填流程。
                player.AutoFire = canShoot && !weapons.IsReloading && (!holdAim || aimReady);
            }
            else
            {
                player.AutoAim = false;
                player.AutoAimPoint = pp + player.AimDirection * 9f;
                player.AutoFire = false;
            }

            // 安全时轮换武器
            if (runElapsed > nextWeaponSwitch && nearestDist > 8f && !weapons.IsReloading && weapons.SwitchLock <= 0f)
            {
                weapons.CycleWeapon(1);
                nextWeaponSwitch = runElapsed + UnityEngine.Random.Range(7f, 10f);
            }

            // 目标点：优先去捡有用的补给，否则沿安全区内的六边形路线巡逻
            Vector3 goal = waypoints[waypointIndex];
            Pickup pickup = FindUsefulPickup(pp);
            bool goingToPickup = pickup != null;
            if (goingToPickup) goal = pickup.transform.position;
            else if (nearest != null && nearestDist > 7.5f) goal = nearest.transform.position;
            else if ((goal - pp).sqrMagnitude < 1.2f * 1.2f) waypointIndex = (waypointIndex + 1) % waypoints.Length;
            goal.y = 0f;

            Vector3 toGoal = goal - pp;
            toGoal.y = 0f;
            Vector3 desired = toGoal.sqrMagnitude > 0.01f ? toGoal.normalized * 0.72f : Vector3.zero;

            // 近身风筝：远离最近僵尸并横向绕行
            if (nearest != null && nearestDist < 5.6f)
            {
                Vector3 away = pp - nearest.transform.position;
                away.y = 0f;
                away = away.sqrMagnitude > 0.001f ? away.normalized : Vector3.back;
                Vector3 tangent = Vector3.Cross(Vector3.up, away);
                if (Vector3.Dot(tangent, toGoal) < -0.2f) tangent = -tangent;
                desired = away * 0.9f + tangent * 0.5f;
                if (nearestDist < 2.7f && player.DashCooldown01 >= 0.999f)
                {
                    player.AutoDash = true;
                }
            }
            else
            {
                player.AutoDash = false;
            }

            // 始终留在中央安全走廊内，避免自动试玩撞进掩体死角
            Vector3 fix = Vector3.zero;
            if (pp.x > 8.6f) fix.x -= (pp.x - 8.6f) * 1.4f + 0.5f;
            if (pp.x < -8.6f) fix.x += (-8.6f - pp.x) * 1.4f + 0.5f;
            if (pp.z > 8.2f) fix.z -= (pp.z - 8.2f) * 1.4f + 0.5f;
            if (pp.z < -3.2f) fix.z += (-3.2f - pp.z) * 1.4f + 0.5f;
            desired += fix * 1.8f;
            desired.y = 0f;
            if (desired.sqrMagnitude > 0.005f) desired.Normalize();
            player.AutoMove = new Vector2(desired.x, desired.z);
        }

        Pickup FindUsefulPickup(Vector3 pp)
        {
            Pickup best = null;
            float bestDist = 9f * 9f;
            for (int i = 0; i < Pickup.All.Count; i++)
            {
                Pickup p = Pickup.All[i];
                if (p == null) continue;
                if (p.Type == PickupType.Medkit && player.Health > 92f) continue;
                if (p.Type == PickupType.Ammo && !weapons.CanCollectAmmo) continue;
                Vector3 d = p.transform.position - pp;
                d.y = 0f;
                float sq = d.sqrMagnitude;
                if (sq < bestDist)
                {
                    bestDist = sq;
                    best = p;
                }
            }
            return best;
        }

        void TakeShot(string baseName)
        {
            // 同一帧不要连续截两张图
            if (elapsed - lastShotTime < 0.25f) return;
            lastShotTime = elapsed;
            shotCounter++;
            string file = (shotCounter + "_" + baseName + ".png").Replace(" ", "_");
            string full = Path.Combine(shotDir, file);
            screenshots.Add(file);
            ScreenCapture.CaptureScreenshot(full);
            Debug.Log("[AutoPilot] Screenshot -> " + full);
            WriteReport(false);
        }

        void Finish(string note)
        {
            if (finished) return;
            finished = true;
            // 给最后一张截图留一点落盘时间
            Invoke(nameof(CompleteAfterDelay), 0.45f);
            report.note = note;
        }

        void CompleteAfterDelay()
        {
            ClearInputs();
            FillReport(note: string.IsNullOrEmpty(report.note) ? "Finished." : report.note);
            WriteReport(true);
            Debug.Log("[AutoPilot] DONE passed=" + report.passed + " wave=" + report.wave + " kills=" + report.kills +
                      " score=" + report.score + " state=" + report.finalState + " errors=" + report.errorCount);
            Application.Quit();
        }

        void FillReport(string note)
        {
            report.started = started;
            report.finalState = gm != null ? gm.State.ToString() : "Unknown";
            report.wave = gm != null ? gm.Wave : 0;
            report.totalWavesReached = gm != null ? gm.Wave : 0;
            report.kills = gm != null ? gm.Kills : 0;
            report.score = gm != null ? gm.Score : 0;
            report.elapsedSeconds = runStartedAt >= 0f ? elapsed - runStartedAt : 0f;
            report.health = player != null ? player.Health : 0f;
            report.currentWeapon = weapons != null ? weapons.CurrentDef.Name : "";
            report.averageFps = frameCount > 0 ? frameCount / Mathf.Max(0.001f, totalFrameTime) : 0f;
            report.worstFps = worstFrameDelta > 0.0001f ? 1f / worstFrameDelta : 0f;
            report.shotsFired = weapons != null ? weapons.ShotsFired : 0;
            report.aimedShots = weapons != null ? weapons.AimedShots : 0;
            report.headshotShots = weapons != null ? weapons.HeadshotShots : 0;
            report.headshotHits = weapons != null ? weapons.HeadshotHits : 0;
            report.magazinesDropped = weapons != null ? weapons.MagazinesDropped : 0;
            report.shotgunShellsLoaded = weapons != null ? weapons.ShotgunShellsLoaded : 0;
            report.aimBreaks = weapons != null ? weapons.AimBreaks : 0;
            report.aimHoldSeconds = aimHoldSeconds;
            report.showcase = showcase;
            report.errorCount = errorCount;
            report.firstError = firstError;
            report.screenshots = new List<string>(screenshots);
            report.note = note;
            report.passed = started && screenshots.Count >= 2 && errorCount == 0 && gm != null && (gm.Kills > 0 || showcase);
        }

        void WriteReport(bool finishedFlag)
        {
            FillReport(report.note);
            report.finished = finishedFlag || finished;
            try
            {
                File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            }
            catch (Exception e)
            {
                Debug.LogError("[AutoPilot] Could not write report: " + e.Message);
            }
        }
    }
}
