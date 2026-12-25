using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Emberline.SceneModule
{
    /// <summary>场景氛围与主光的外部参数（Tuning/scene_design.json）。</summary>
    [Serializable]
    public class SceneDesign
    {
        public Color fogColor = new Color(0.035f, 0.06f, 0.075f, 1f);
        public float fogStart = 27f;
        public float fogEnd = 76f;
        public Color ambientLight = new Color(0.17f, 0.21f, 0.27f, 1f);
        public float reflectionIntensity = 0.35f;
        public Color moonColor = new Color(0.55f, 0.66f, 0.95f, 1f);
        public float moonIntensity = 1.15f;
        public float moonShadowStrength = 0.86f;
        public float moonPitch = 52f;
        public float moonYaw = -34f;
    }

    /// <summary>Scene 模块的外部化场景氛围参数：读 workspace/Build 的 Tuning/scene_design.json。</summary>
    public static class SceneDesignTuning
    {
        public const string FileName = "scene_design.json";
        static SceneDesign current;
        static bool loaded;

        public static string LoadedFrom { get; private set; }

        public static SceneDesign Current { get { EnsureLoaded(); return current; } }

        static List<string> TuningDirs()
        {
            List<string> dirs = new List<string>();
            string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tuning"));
            string sourceDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Tuning"));
            if (Directory.Exists(buildDir)) dirs.Add(buildDir);
            if (Directory.Exists(sourceDir) && !dirs.Contains(sourceDir)) dirs.Add(sourceDir);
            if (dirs.Count == 0) dirs.Add(buildDir);
            return dirs;
        }

        public static string[] KnownPaths()
        {
            List<string> dirs = TuningDirs();
            string[] paths = new string[dirs.Count];
            for (int i = 0; i < dirs.Count; i++) paths[i] = Path.Combine(dirs[i], FileName);
            return paths;
        }

        public static void EnsureLoaded() { if (!loaded) Reload(); }

        public static void Reload()
        {
            current = new SceneDesign();
            loaded = true;
            LoadedFrom = "";
            string[] paths = KnownPaths();
            for (int i = 0; i < paths.Length; i++)
            {
                if (!File.Exists(paths[i])) continue;
                try
                {
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(paths[i]), current);
                    LoadedFrom = paths[i];
                }
                catch (Exception e) { Debug.LogWarning("[SceneDesign] 读取失败：" + paths[i] + " :: " + e.Message); }
                break;
            }
            Sanitize(current);
        }

        static void Sanitize(SceneDesign d)
        {
            if (d == null) return;
            d.fogStart = Mathf.Clamp(d.fogStart, 2f, 160f);
            d.fogEnd = Mathf.Clamp(d.fogEnd, d.fogStart + 2f, 240f);
            d.reflectionIntensity = Mathf.Clamp01(d.reflectionIntensity);
            d.moonIntensity = Mathf.Clamp(d.moonIntensity, 0f, 4f);
            d.moonShadowStrength = Mathf.Clamp01(d.moonShadowStrength);
            d.moonPitch = Mathf.Clamp(d.moonPitch, -90f, 90f);
            d.moonYaw = Mathf.Clamp(d.moonYaw, -180f, 180f);
        }

        public static void ResetDefaults()
        {
            current = new SceneDesign();
            loaded = true;
        }

        public static bool Save()
        {
            EnsureLoaded();
            Sanitize(current);
            try
            {
                string json = JsonUtility.ToJson(current, true);
                string[] paths = KnownPaths();
                for (int i = 0; i < paths.Length; i++)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(paths[i]));
                    File.WriteAllText(paths[i], json);
                }
                LoadedFrom = paths[0];
                Debug.Log("[SceneDesign] saved -> " + LoadedFrom);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SceneDesign] 保存失败：" + e.Message);
                return false;
            }
        }

        /// <summary>把当前参数应用到运行中的 RenderSettings / 月光灯（不重建地图）。</summary>
        public static void ApplyLive()
        {
            EnsureLoaded();
            ApplySettings(current, RenderSettings.sun);
        }

        /// <summary>WorldBuilder 建月光灯后调用；同时写入 RenderSettings。</summary>
        public static void ApplySettings(SceneDesign d, Light moonLight)
        {
            if (d == null) return;
            Sanitize(d);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = d.fogColor;
            RenderSettings.fogStartDistance = d.fogStart;
            RenderSettings.fogEndDistance = d.fogEnd;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = d.ambientLight;
            RenderSettings.reflectionIntensity = d.reflectionIntensity;
            RenderSettings.skybox = null;
            if (moonLight != null)
            {
                moonLight.color = d.moonColor;
                moonLight.intensity = d.moonIntensity;
                moonLight.shadows = LightShadows.Soft;
                moonLight.shadowStrength = d.moonShadowStrength;
                moonLight.transform.rotation = Quaternion.Euler(d.moonPitch, d.moonYaw, 0f);
                RenderSettings.sun = moonLight;
            }
        }
    }
}
