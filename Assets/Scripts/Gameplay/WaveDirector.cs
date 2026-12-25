using System.Collections.Generic;
using UnityEngine;

namespace Emberline
{
    /// <summary>
    /// 波次导演：无限波次、逐波提升数量/血量/速度，第 4 波起加入重型感染者；负责生成、掉落与波次结算。
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        public readonly List<Zombie> Zombies = new List<Zombie>();

        GameManager gm;
        FlowField nav;
        PlayerController player;
        GameAudio audioMgr;
        FxManager fx;
        readonly List<Vector3> spawnPoints = new List<Vector3>();
        readonly List<ZombieKind> pending = new List<ZombieKind>();
        Transform zombieRoot;

        float intermissionTimer;
        float spawnTimer;
        float spawnInterval;
        int wave;
        int totalThisWave;
        int killedThisWave;
        int maxAlive;
        bool waveInProgress;
        float healthScale = 1f;
        float damageScale = 1f;
        float speedBonus;

        public int Wave { get { return wave; } }
        public bool WaveInProgress { get { return waveInProgress; } }
        public int TotalThisWave { get { return totalThisWave; } }
        public int KilledThisWave { get { return killedThisWave; } }
        public int PendingCount { get { return pending.Count; } }
        public int RemainingThisWave { get { return pending.Count + Zombies.Count; } }
        public float IntermissionTimer { get { return intermissionTimer; } }

        public void Setup(GameManager manager, FlowField flow, PlayerController target, List<Vector3> points,
            Transform parent, FxManager effects, GameAudio audioManager)
        {
            gm = manager;
            nav = flow;
            player = target;
            fx = effects;
            audioMgr = audioManager;
            spawnPoints.Clear();
            if (points != null) spawnPoints.AddRange(points);
            if (spawnPoints.Count == 0)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI * 2f / 16f;
                    Vector3 p = nav.NearestWalkable(new Vector3(Mathf.Cos(a) * 24f, 0f, Mathf.Sin(a) * 24f));
                    p.y = 0f;
                    if (nav.IsWalkable(p)) spawnPoints.Add(p);
                }
            }
            zombieRoot = Art.Empty("Zombies", parent).transform;
        }

        public void StartRun()
        {
            ClearAll();
            wave = 0;
            waveInProgress = false;
            intermissionTimer = 2.5f;
            spawnTimer = 0f;
            totalThisWave = 0;
            killedThisWave = 0;
            pending.Clear();
        }

        public void ClearAll()
        {
            if (zombieRoot != null)
            {
                for (int i = zombieRoot.childCount - 1; i >= 0; i--)
                    Destroy(zombieRoot.GetChild(i).gameObject);
            }
            Zombies.Clear();
            pending.Clear();
        }

        void Update()
        {
            if (gm == null || gm.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            if (nav != null && player != null) nav.UpdateField(player.transform.position, dt);
            if (!waveInProgress)
            {
                intermissionTimer -= dt;
                if (intermissionTimer <= 0f) BeginWave(wave + 1);
                return;
            }

            if (pending.Count > 0)
            {
                spawnTimer -= dt;
                if (spawnTimer <= 0f && Zombies.Count < maxAlive)
                {
                    SpawnNext();
                    spawnTimer = spawnInterval;
                }
            }
            else if (Zombies.Count == 0)
            {
                EndWave();
            }
        }

        void BeginWave(int nextWave)
        {
            wave = nextWave;
            waveInProgress = true;
            totalThisWave = 0;
            killedThisWave = 0;
            pending.Clear();

            int total = 5 + wave * 3;
            int brutes = wave >= 4 ? 1 + (wave - 4) / 2 : 0;
            float runnerChance = Mathf.Clamp(0.12f + (wave - 1) * 0.045f, 0f, 0.38f);
            int runners = Mathf.RoundToInt(total * runnerChance);
            int walkers = Mathf.Max(1, total - brutes - runners);
            for (int i = 0; i < walkers; i++) pending.Add(ZombieKind.Walker);
            for (int i = 0; i < runners; i++) pending.Add(ZombieKind.Runner);
            for (int i = 0; i < brutes; i++) pending.Add(ZombieKind.Brute);
            // 洗牌，让重型感染者不会总是最后出场
            for (int i = pending.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                ZombieKind tmp = pending[i];
                pending[i] = pending[j];
                pending[j] = tmp;
            }
            totalThisWave = pending.Count;
            maxAlive = Mathf.Min(11 + wave * 2, 34);
            spawnInterval = Mathf.Max(0.34f, 1.05f - wave * 0.06f);
            healthScale = 1f + (wave - 1) * 0.11f;
            damageScale = 1f + (wave - 1) * 0.055f;
            speedBonus = Mathf.Min(wave * 0.04f, 0.6f);
            spawnTimer = 0.35f;

            string title = wave == 4
                ? "第 4 波 · 重型感染者出现"
                : "第 " + wave + " 波 · 尸潮来袭";
            gm.Announce(title, new Color(0.91f, 1f, 0.45f), 2.7f);
            if (audioMgr != null) audioMgr.PlayWaveStart();
        }

        void EndWave()
        {
            waveInProgress = false;
            intermissionTimer = 4.2f;
            int bonus = 100 + wave * 25;
            gm.AddScoreDirect(bonus);
            gm.Announce("第 " + wave + " 波 · 区域肃清  +" + bonus, new Color(0.45f, 0.95f, 0.85f), 2.8f);
            if (player != null) player.Heal(12f);
        }

        void SpawnNext()
        {
            if (pending.Count == 0 || spawnPoints.Count == 0) return;
            ZombieKind kind = pending[0];
            pending.RemoveAt(0);

            Vector3 playerPos = player != null ? player.transform.position : Vector3.zero;
            List<Vector3> candidates = new List<Vector3>(4);
            float farthest = -1f;
            Vector3 fallback = spawnPoints[0];
            for (int i = 0; i < spawnPoints.Count; i++)
            {
                float d = (spawnPoints[i] - playerPos).sqrMagnitude;
                if (d > farthest) { farthest = d; fallback = spawnPoints[i]; }
                if (d > 10f * 10f) candidates.Add(spawnPoints[i]);
            }
            Vector3 chosen = candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : fallback;
            Vector3 jitter = new Vector3(Random.Range(-1.3f, 1.3f), 0f, Random.Range(-1.3f, 1.3f));
            Vector3 pos = nav.NearestWalkable(chosen + jitter);
            pos.y = 0f;
            if (!nav.IsFreeWithRadius(pos, kind == ZombieKind.Brute ? 0.75f : 0.45f))
                pos = nav.NearestWalkable(chosen);
            if (!nav.IsWalkable(pos)) return;

            GameObject go = new GameObject("Zombie_" + kind);
            go.transform.SetParent(zombieRoot, false);
            go.transform.position = pos;
            Zombie z = go.AddComponent<Zombie>();
            z.Init(kind, healthScale, damageScale, speedBonus, player, nav, this, audioMgr, fx, gm);
            Zombies.Add(z);

            if (fx != null)
            {
                Color tint = kind == ZombieKind.Brute ? new Color(1f, 0.45f, 0.15f)
                    : kind == ZombieKind.Runner ? new Color(0.95f, 0.25f, 0.2f) : new Color(0.55f, 0.8f, 0.5f);
                fx.SpawnBurst(pos + Vector3.up * 0.15f, tint);
            }
        }

        public void OnZombieDied(Zombie zombie)
        {
            if (zombie == null) return;
            if (Zombies.Remove(zombie)) killedThisWave++;
            if (gm == null) return;

            Vector3 pos = zombie.transform.position;
            int earned = gm.AddKill(Mathf.RoundToInt(zombie.ScoreValue), wave);
            if (fx != null)
            {
                fx.WorldText(pos + Vector3.up * (2.15f * zombie.WorldScale), "+" + earned, new Color(0.86f, 1f, 0.4f), 25f, 0.95f);
            }

            // 掉落
            float medChance = kindChanceMed(zombie.Kind);
            if (player != null && player.Health < 55f) medChance *= 1.8f;
            bool droppedAmmo = false;
            if (Random.value < medChance)
            {
                gm.SpawnPickup(PickupType.Medkit, pos + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f)));
            }
            if (player != null && player.Weapons != null && player.Weapons.CanCollectAmmo && Random.value < kindChanceAmmo(zombie.Kind))
            {
                droppedAmmo = true;
                gm.SpawnPickup(PickupType.Ammo, pos + new Vector3(Random.Range(-0.5f, 0.5f), 0f, Random.Range(-0.5f, 0.5f)));
            }
            if (zombie.Kind == ZombieKind.Brute)
            {
                if (Random.value > medChance) gm.SpawnPickup(PickupType.Medkit, pos + new Vector3(0.8f, 0f, 0.3f));
                if (!droppedAmmo) gm.SpawnPickup(PickupType.Ammo, pos + new Vector3(-0.8f, 0f, -0.3f));
            }
        }

        static float kindChanceMed(ZombieKind kind)
        {
            return kind == ZombieKind.Brute ? 0.65f : kind == ZombieKind.Runner ? 0.06f : 0.075f;
        }

        static float kindChanceAmmo(ZombieKind kind)
        {
            return kind == ZombieKind.Brute ? 0.85f : kind == ZombieKind.Runner ? 0.13f : 0.12f;
        }
    }
}
