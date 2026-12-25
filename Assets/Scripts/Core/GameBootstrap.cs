using System;
using Emberline.Gunsmith;
using Emberline.SceneModule;
using UnityEngine;
using UnityEngine.SceneManagement;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Emberline
{
    /// <summary>
    /// 入口：不依赖手工摆放的场景对象。载入任意场景后，清空默认物体并由代码构建整局游戏。
    /// 这样 Main.unity 可以保持为空场景，所有内容都在运行时确定性生成。
    /// </summary>
    public static class GameBootstrap
    {
        static bool booted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            booted = false;
            Pickup.All.Clear();
            UiKit.Reset();
            Art.ResetStatics();
            AimRules.ResetModifiers();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (booted) return;
            if (GameManager.Instance != null) return;
            Boot();
        }

        public static GameManager Boot()
        {
            if (booted && GameManager.Instance != null) return GameManager.Instance;
            booted = true;

            // 清理模板场景自带的相机、灯光等物体
            Scene scene = SceneManager.GetActiveScene();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null) UnityEngine.Object.DestroyImmediate(roots[i]);
            }

            Application.runInBackground = true;
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
            QualitySettings.pixelLightCount = 8;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 48f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.antiAliasing = 2;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            Physics.queriesHitTriggers = false;

            Stopwatch sw = Stopwatch.StartNew();
            string[] args = Environment.GetCommandLineArgs();
            SceneMapId mapId = SceneMapCatalog.FromArgs(args);
            Art.Init();
            SceneDesignTuning.Reload(mapId);
            long tArt = sw.ElapsedMilliseconds;

            GameObject root = new GameObject("Emberline");
            GameManager gm = root.AddComponent<GameManager>();

            // 环境
            Transform envRoot = Art.Empty("Environment", root.transform).transform;
            FlowField flow = new FlowField();
            WorldBuilder worldBuilder = new WorldBuilder();
            worldBuilder.Build(envRoot, flow, mapId);
            int merged = EnvironmentCombiner.Combine(worldBuilder.MapRoot);
            long tWorld = sw.ElapsedMilliseconds;

            // 管理器组件
            GameAudio audioMgr = root.AddComponent<GameAudio>();
            audioMgr.Init();
            long tAudio = sw.ElapsedMilliseconds;
            FxManager fx = root.AddComponent<FxManager>();
            fx.Init(envRoot);
            long tFx = sw.ElapsedMilliseconds;

            // 相机
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(root.transform, false);
            Camera cam = cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
            CameraController cameraController = cameraGo.AddComponent<CameraController>();
            PostFx postFx = cameraGo.AddComponent<PostFx>();

            // 玩家
            PlayerRig playerRig = CharacterFactory.BuildPlayer(root.transform);
            GameObject playerGo = playerRig.root.gameObject;
            playerGo.transform.position = new Vector3(0f, 0f, 0f);
            playerGo.transform.rotation = Quaternion.identity;
            CharacterController controller = playerGo.AddComponent<CharacterController>();
            controller.height = 1.84f;
            controller.radius = 0.42f;
            controller.center = new Vector3(0f, 0.92f, 0f);
            controller.stepOffset = 0.28f;
            controller.slopeLimit = 45f;
            controller.skinWidth = 0.035f;
            controller.minMoveDistance = 0f;
            WeaponController weapons = playerGo.AddComponent<WeaponController>();
            PlayerController player = playerGo.AddComponent<PlayerController>();

            WaveDirector waves = root.AddComponent<WaveDirector>();
            GameHud hud = root.AddComponent<GameHud>();

            player.Setup(playerRig, cam, controller, weapons, audioMgr, fx, gm);
            cameraController.Setup(cam, player, gm);

            gm.Setup(cam, cameraController, player, weapons, waves, audioMgr, fx, flow, hud, envRoot);
            weapons.Setup(player, playerRig, fx, audioMgr);
            GunsmithService.Initialize();
            waves.Setup(gm, flow, player, worldBuilder.SpawnPoints, worldBuilder.DynamicRoot, fx, audioMgr);
            SceneMapSwitcher.Initialize(gm, worldBuilder.MapRoot, mapId);
            postFx.Setup(gm);
            hud.Init();
            player.OnRunStarted();
            if (hud != null) hud.RefreshCursor();

            audioMgr.StartAmbient();
            long tReady = sw.ElapsedMilliseconds;

            bool autoPilotArg = HasArg(args, "-autopilot");
            if (autoPilotArg)
            {
                DemoAutoPilot pilot = root.AddComponent<DemoAutoPilot>();
                pilot.Init(gm, args);
            }
            else if (HasArg(args, "-autostart"))
            {
                gm.StartRun();
            }

            if (!autoPilotArg)
            {
                string devMode = GetArgValue(args, "-dev");
                if (!string.IsNullOrEmpty(devMode))
                {
                    if (string.Equals(devMode, "gunsmith", StringComparison.OrdinalIgnoreCase))
                    {
                        GunsmithDevMode.Open(gm, hud, args);
                    }
                    else if (string.Equals(devMode, "gunsmith-tune", StringComparison.OrdinalIgnoreCase))
                    {
                        GunsmithDevMode.OpenTuner(gm, hud, args);
                    }
                    else if (string.Equals(devMode, "scene", StringComparison.OrdinalIgnoreCase))
                    {
                        SceneDesignMode.Open(gm, hud, args);
                    }
                    else
                    {
                        Debug.LogWarning("[Emberline] 未知 -dev 模式：" + devMode + "（当前可用：gunsmith、gunsmith-tune、scene）");
                    }
                }
            }

            Debug.Log("[Emberline] Bootstrap complete. Scene=" + scene.name + ", map=" + SceneMapCatalog.MapId(mapId) + ", wave spawn points=" + worldBuilder.SpawnPoints.Count +
                      ", merged=" + merged + ", ms(art=" + tArt + ", world=" + tWorld + ", audio=" + tAudio + ", fx=" + tFx + ", ready=" + tReady + ")");
            return gm;
        }

        static bool HasArg(string[] args, string key)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static string GetArgValue(string[] args, string key)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }
    }
}
