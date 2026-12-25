using UnityEngine;

namespace Emberline.SceneModule
{
    /// <summary>
    /// 在主菜单或场景设计台内切换地图：只替换 Environment/MapRoot，保留 FxRoot/Pickups 与游戏管理器。
    /// 任务进行中禁止切换；所有共享引用（FlowField、刷怪点、灯光绑定）在原对象上重建/重绑。
    /// </summary>
    public static class SceneMapSwitcher
    {
        public static SceneMapId Current { get; private set; } = SceneMapId.Street;
        public static Transform MapRoot { get; private set; }

        public static void Initialize(GameManager gm, Transform mapRoot, SceneMapId map)
        {
            Current = map;
            MapRoot = mapRoot;
        }

        public static bool Switch(GameManager gm, SceneMapId map)
        {
            if (gm == null) return false;
            if (gm.State != GameState.Menu)
            {
                Debug.LogWarning("[SceneMap] 任务进行中禁止切换地图。");
                return false;
            }
            if (map == Current && MapRoot != null) return true;
            if (gm.EnvironmentRoot == null || gm.Flow == null || gm.Player == null)
            {
                Debug.LogWarning("[SceneMap] 缺少 EnvironmentRoot/Flow/Player，无法切换地图。");
                return false;
            }

            if (gm.Waves != null) gm.Waves.ClearAll();
            if (gm.Fx != null)
            {
                gm.Fx.ResetTransient();
                gm.Fx.ClearAllDecals();
            }
            Pickup.ClearAll();

            if (MapRoot != null)
            {
                MapRoot.gameObject.SetActive(false);
                Object.Destroy(MapRoot.gameObject);
                MapRoot = null;
            }

            // 同一 FlowField 对象被 Player/WaveDirector/GameManager 持有：清旧障碍后按新图重建。
            gm.Flow.ClearObstacles();
            SceneDesignTuning.Reload(map);

            WorldBuilder builder = new WorldBuilder();
            builder.Build(gm.EnvironmentRoot, gm.Flow, map);
            int merged = EnvironmentCombiner.Combine(builder.MapRoot);
            if (gm.Waves != null)
                gm.Waves.Setup(gm, gm.Flow, gm.Player, builder.SpawnPoints, builder.DynamicRoot, gm.Fx, gm.Audio);
            gm.Player.OnRunStarted();

            MapRoot = builder.MapRoot;
            Current = map;
            SceneDesignTuning.ApplyLive();
            Debug.Log("[SceneMap] switched map=" + SceneMapCatalog.MapId(map) + " spawnPoints=" + builder.SpawnPoints.Count
                + " merged=" + merged + " tuning=" + SceneDesignTuning.LoadedFrom);
            return true;
        }
    }
}
