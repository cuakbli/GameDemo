using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Emberline.EditorTools
{
    /// <summary>
    /// 编辑器工具：应用项目设置、重建空场景、一键构建 Windows 64 位版本。
    /// 命令行：Unity.exe -batchmode -quit -projectPath ... -executeMethod Emberline.EditorTools.EmberBuild.BuildWindowsBatch
    /// </summary>
    public static class EmberBuild
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        public const string BuildDir = "Build/Windows";
        public const string ExeName = "Emberline.exe";

        [MenuItem("Emberline/应用项目设置")]
        public static void ApplySettings()
        {
            PlayerSettings.companyName = "Emberline Studio";
            PlayerSettings.productName = "Emberline";
            PlayerSettings.bundleVersion = "0.0.5";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.usePlayerLog = true;
            // 内置渲染管线在 D3D11 下最稳定，也避免首次启动时的 D3D12 PSO 编译卡顿
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[EmberBuild] Project settings applied.");
        }

        [MenuItem("Emberline/重新生成主场景（空场景）")]
        public static void RecreateMainScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[EmberBuild] Main scene recreated: " + ScenePath);
        }

        [MenuItem("Emberline/构建 Windows Demo")]
        public static void BuildWindowsMenu()
        {
            BuildInternal();
        }

        /// <summary>供命令行 -executeMethod 调用的入口。</summary>
        public static void BuildWindowsBatch()
        {
            try
            {
                BuildInternal();
            }
            catch (Exception e)
            {
                Debug.LogError("[EmberBuild] BUILD_FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        static void BuildInternal()
        {
            if (!File.Exists(ScenePath))
            {
                RecreateMainScene();
            }
            ApplySettings();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            }
            if (Directory.Exists(BuildDir)) Directory.Delete(BuildDir, true);
            Directory.CreateDirectory(BuildDir);
            string exePath = Path.Combine(BuildDir, ExeName);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception("BuildPlayer failed: " + report.summary.result + " errors=" + report.summary.totalErrors);
            }
            CopyTuning();
            Debug.Log("[EmberBuild] EMBERLINE_BUILD_OK -> " + exePath + " size=" + report.summary.totalSize + " time=" + report.summary.totalTime);
        }

        /// <summary>把工程根 Tuning/ 复制到 Build/Windows/Tuning/：改 JSON 后重新构建会在新 exe 旁生效；也可直接改发布目录里的副本后重启 exe。</summary>
        static void CopyTuning()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string src = Path.Combine(projectRoot, "Tuning");
            if (!Directory.Exists(src))
            {
                Debug.LogWarning("[EmberBuild] Tuning directory not found: " + src);
                return;
            }
            string dst = Path.Combine(projectRoot, BuildDir, "Tuning");
            if (Directory.Exists(dst)) Directory.Delete(dst, true);
            Directory.CreateDirectory(dst);
            foreach (string file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(src.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string dest = Path.Combine(dst, rel);
                string dir = Path.GetDirectoryName(dest);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.Copy(file, dest, true);
            }
            Debug.Log("[EmberBuild] Tuning copied -> " + dst);
        }
    }
}
