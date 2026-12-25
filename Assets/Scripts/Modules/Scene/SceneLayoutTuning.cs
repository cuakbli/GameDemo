using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Emberline.SceneModule
{
    [Serializable]
    public class SceneLayoutOverride
    {
        public string id;
        public float x;
        public float z;
        public float yaw;
    }

    [Serializable]
    public class SceneLayoutCopy
    {
        public string id;
        public string source;
        public float x;
        public float z;
        public float yaw;
    }

    /// <summary>单张地图的物品布局：内置物品的覆盖位置 + 用户副本。写入 Tuning/scene_layout*.json。</summary>
    [Serializable]
    public class SceneLayoutData
    {
        public int version = 1;
        public string map = "street";
        public List<SceneLayoutOverride> overrides = new List<SceneLayoutOverride>();
        public List<SceneLayoutCopy> copies = new List<SceneLayoutCopy>();

        public void EnsureLists()
        {
            if (overrides == null) overrides = new List<SceneLayoutOverride>();
            if (copies == null) copies = new List<SceneLayoutCopy>();
            version = 1;
        }
    }

    /// <summary>按地图读写布局文件；与场景调参分离，不碰 scene_design*.json。</summary>
    public static class SceneLayoutTuning
    {
        public static string FileName(SceneMapId map)
        {
            switch (map)
            {
                case SceneMapId.Hospital: return "scene_layout_hospital.json";
                case SceneMapId.Store: return "scene_layout_store.json";
                default: return "scene_layout.json";
            }
        }

        static string[] KnownPaths(SceneMapId map)
        {
            List<string> dirs = new List<string>();
            string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tuning"));
            string sourceDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Tuning"));
            if (Directory.Exists(buildDir)) dirs.Add(buildDir);
            if (Directory.Exists(sourceDir) && !dirs.Contains(sourceDir)) dirs.Add(sourceDir);
            if (dirs.Count == 0) dirs.Add(buildDir);
            string fileName = FileName(map);
            string[] paths = new string[dirs.Count];
            for (int i = 0; i < dirs.Count; i++) paths[i] = Path.Combine(dirs[i], fileName);
            return paths;
        }

        public static SceneLayoutData Load(SceneMapId map)
        {
            SceneLayoutData data = new SceneLayoutData { version = 1, map = SceneMapCatalog.MapId(map) };
            string[] paths = KnownPaths(map);
            for (int i = 0; i < paths.Length; i++)
            {
                if (!File.Exists(paths[i])) continue;
                try
                {
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(paths[i]), data);
                    data.EnsureLists();
                    data.version = 1;
                    data.map = SceneMapCatalog.MapId(map);
                    return data;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[SceneLayout] 读取失败：" + paths[i] + " :: " + e.Message);
                }
            }
            return data;
        }

        public static bool Save(SceneMapId map, SceneLayoutData data)
        {
            if (data == null) return false;
            data.EnsureLists();
            data.version = 1;
            data.map = SceneMapCatalog.MapId(map);
            try
            {
                string json = JsonUtility.ToJson(data, true);
                string[] paths = KnownPaths(map);
                for (int i = 0; i < paths.Length; i++)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(paths[i]));
                    File.WriteAllText(paths[i], json);
                }
                Debug.Log("[SceneLayout] saved map=" + SceneMapCatalog.MapId(map) + " overrides=" + data.overrides.Count
                    + " copies=" + data.copies.Count + " -> " + paths[0]);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SceneLayout] 保存失败：" + e.Message);
                return false;
            }
        }
    }
}
