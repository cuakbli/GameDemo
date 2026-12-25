using System;
using UnityEngine;

namespace Emberline.SceneModule
{
    public enum SceneMapId
    {
        Street = 0,
        Hospital = 1,
        Store = 2
    }

    /// <summary>Scene 地图的人类名称、启动参数与各自独立的调参文件名。</summary>
    public static class SceneMapCatalog
    {
        public static readonly SceneMapId[] All = { SceneMapId.Street, SceneMapId.Hospital, SceneMapId.Store };

        public static string MapId(SceneMapId map)
        {
            switch (map)
            {
                case SceneMapId.Hospital: return "hospital";
                case SceneMapId.Store: return "store";
                default: return "street";
            }
        }

        public static string DisplayName(SceneMapId map)
        {
            switch (map)
            {
                case SceneMapId.Hospital: return "医院";
                case SceneMapId.Store: return "便利店";
                default: return "街道";
            }
        }

        public static string EnglishName(SceneMapId map)
        {
            switch (map)
            {
                case SceneMapId.Hospital: return "HOSPITAL";
                case SceneMapId.Store: return "24H MART";
                default: return "STREET";
            }
        }

        public static string TuningFileName(SceneMapId map)
        {
            switch (map)
            {
                case SceneMapId.Hospital: return "scene_design_hospital.json";
                case SceneMapId.Store: return "scene_design_store.json";
                default: return SceneDesignTuning.FileName;
            }
        }

        public static bool TryParse(string raw, out SceneMapId map)
        {
            map = SceneMapId.Street;
            if (string.IsNullOrEmpty(raw)) return false;
            switch (raw.Trim().ToLowerInvariant())
            {
                case "street": map = SceneMapId.Street; return true;
                case "hospital": map = SceneMapId.Hospital; return true;
                case "store":
                case "convenience":
                case "convenience-store":
                case "mart": map = SceneMapId.Store; return true;
                default: return false;
            }
        }

        public static SceneMapId FromArgs(string[] args, SceneMapId fallback = SceneMapId.Street)
        {
            if (args == null) return fallback;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], "-map", StringComparison.OrdinalIgnoreCase)) continue;
                if (TryParse(args[i + 1], out SceneMapId map)) return map;
                Debug.LogWarning("[SceneMap] 未知 -map 参数：" + args[i + 1] + "（可用：street、hospital、store），使用 " + MapId(fallback));
                return fallback;
            }
            return fallback;
        }
    }
}
