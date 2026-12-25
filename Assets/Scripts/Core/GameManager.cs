using UnityEngine;

namespace Emberline
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// 游戏总控：主菜单 / 战斗 / 暂停 / 结算四态切换，分数、连杀、波次播报、最高分与补给生成。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Menu;
        public Camera MainCamera { get; private set; }
        public CameraController CameraRig { get; private set; }
        public PlayerController Player { get; private set; }
        public WeaponController Weapons { get; private set; }
        public WaveDirector Waves { get; private set; }
        public GameAudio Audio { get; private set; }
        public FxManager Fx { get; private set; }
        public FlowField Flow { get; private set; }
        public Transform EnvironmentRoot { get; private set; }
        public Transform PickupRoot { get; private set; }

        public int Score { get; private set; }
        public int Kills { get; private set; }
        public int BestScore { get; private set; }
        public bool NewBest { get; private set; }
        public int Combo { get; private set; }
        public float ComboTimer { get; private set; }
        public float RunTime { get; private set; }
        public float ComboMultiplier { get { return Combo <= 1 ? 1f : 1f + Mathf.Min(Combo - 1, 10) * 0.1f; } }
        public float ComboTime01 { get { return Mathf.Clamp01(ComboTimer / 3.0f); } }
        public int Wave { get { return Waves != null ? Waves.Wave : 0; } }

        public string AnnouncementText { get; private set; } = "";
        public Color AnnouncementColor { get; private set; } = Color.white;
        public float AnnouncementTimer { get; private set; }
        public float AnnouncementDuration { get; private set; } = 1f;
        public float AnnouncementProgress { get { return AnnouncementDuration > 0f ? Mathf.Clamp01(AnnouncementTimer / AnnouncementDuration) : 0f; } }

        public string ToastText { get; private set; } = "";
        public Color ToastColor { get; private set; } = Color.white;
        public float ToastTimer { get; private set; }

        GameHud hud;

        public void Setup(Camera mainCamera, CameraController cameraRig, PlayerController player, WeaponController weapons,
            WaveDirector waves, GameAudio audioManager, FxManager fxManager, FlowField flowField, GameHud gameHud,
            Transform environmentRoot)
        {
            Instance = this;
            MainCamera = mainCamera;
            CameraRig = cameraRig;
            Player = player;
            Weapons = weapons;
            Waves = waves;
            Audio = audioManager;
            Fx = fxManager;
            Flow = flowField;
            hud = gameHud;
            EnvironmentRoot = environmentRoot;
            PickupRoot = Art.Empty("Pickups", environmentRoot).transform;
            BestScore = PlayerPrefs.GetInt("EmberlineBestScore", 0);
            State = GameState.Menu;
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (CameraRig != null) CameraRig.SetMenuMode();
        }

        public void StartRun()
        {
            Time.timeScale = 1f;
            if (Fx != null) { Fx.ResetTransient(); Fx.ClearAllDecals(); }
            Pickup.ClearAll();
            if (Waves != null)
            {
                Waves.ClearAll();
                Waves.StartRun();
            }
            if (Player != null) Player.OnRunStarted();
            if (Weapons != null) Weapons.ResetAll();
            Score = 0;
            Kills = 0;
            Combo = 0;
            ComboTimer = 0f;
            RunTime = 0f;
            NewBest = false;
            ToastTimer = 0f;
            AnnouncementTimer = 0f;
            State = GameState.Playing;
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.None;
            if (CameraRig != null) CameraRig.SetFollowMode();
            Announce("活下去。", new Color(0.88f, 1f, 0.42f), 1.9f);
        }

        public void RestartRun()
        {
            StartRun();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            State = GameState.Playing;
            Time.timeScale = 1f;
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.None;
            if (Player != null) Player.AddInvulnerability(0.2f);
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            Pickup.ClearAll();
            if (Waves != null) Waves.ClearAll();
            if (Fx != null) Fx.ResetTransient();
            if (Player != null) Player.OnRunStarted();
            if (Weapons != null) Weapons.ResetAll();
            Score = 0;
            Kills = 0;
            Combo = 0;
            ComboTimer = 0f;
            RunTime = 0f;
            NewBest = false;
            ToastTimer = 0f;
            AnnouncementTimer = 0f;
            State = GameState.Menu;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (CameraRig != null) CameraRig.SetMenuMode();
        }

        public void GameOver()
        {
            if (State != GameState.Playing) return;
            State = GameState.GameOver;
            Time.timeScale = 1f;
            if (Score > BestScore)
            {
                BestScore = Score;
                NewBest = true;
                PlayerPrefs.SetInt("EmberlineBestScore", BestScore);
                PlayerPrefs.Save();
            }
            else
            {
                NewBest = false;
            }
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (CameraRig != null) CameraRig.SetGameOverMode();
            if (Audio != null) Audio.PlayGameOver();
        }

        public int AddKill(int basePoints, int waveNumber)
        {
            Kills++;
            Combo = ComboTimer > 0f ? Combo + 1 : 1;
            ComboTimer = 3.0f;
            int points = Mathf.RoundToInt(basePoints * ComboMultiplier);
            Score += points;
            return points;
        }

        public void AddScoreDirect(int points)
        {
            Score += Mathf.Max(0, points);
        }

        public void Announce(string text, Color color, float duration)
        {
            AnnouncementText = text;
            AnnouncementColor = color;
            AnnouncementDuration = Mathf.Max(0.1f, duration);
            AnnouncementTimer = AnnouncementDuration;
        }

        public void Toast(string text, Color color)
        {
            ToastText = text;
            ToastColor = color;
            ToastTimer = 2.4f;
        }

        public Pickup SpawnPickup(PickupType type, Vector3 position)
        {
            if (Flow != null)
            {
                Vector3 snapped = Flow.NearestWalkable(position);
                position = snapped;
            }
            position.y = 0f;
            GameObject go = new GameObject("Pickup_" + type);
            go.transform.SetParent(PickupRoot, false);
            go.transform.position = position;
            Pickup pickup = go.AddComponent<Pickup>();
            pickup.Init(type, this, Player);
            return pickup;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (State == GameState.Playing)
            {
                RunTime += dt;
                if (ComboTimer > 0f)
                {
                    ComboTimer -= dt;
                    if (ComboTimer <= 0f)
                    {
                        ComboTimer = 0f;
                        Combo = 0;
                    }
                }
            }
            if (AnnouncementTimer > 0f) AnnouncementTimer = Mathf.Max(0f, AnnouncementTimer - dt);
            if (ToastTimer > 0f) ToastTimer = Mathf.Max(0f, ToastTimer - dt);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && State == GameState.Playing)
            {
                // 自动试玩时窗口可能不在前台，此时不要自动暂停。
                if (Player != null && Player.AutoMode) return;
                Pause();
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
