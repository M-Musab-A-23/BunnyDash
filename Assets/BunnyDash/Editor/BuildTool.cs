using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BunnyDash.EditorTools
{
    public static class BuildTool
    {
        public const string Exe = "Build/Windows/BunnyDash.exe";

        [MenuItem("Bunny Dash/3. Build Windows EXE", priority = 3)]
        public static void BuildExe()
        {
            BunnyDashSetup.AlwaysIncludedShaders();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BunnyDashSetup.ScenePath, true) };
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            Directory.CreateDirectory(Path.GetDirectoryName(Exe));
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { BunnyDashSetup.ScenePath },
                locationPathName = Exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[BunnyDash] Build {report.summary.result}: {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors -> {Path.GetFullPath(Exe)}");
            if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }

        [MenuItem("Bunny Dash/>> DO EVERYTHING (configure, build scene, build EXE)", priority = 0)]
        public static void Everything()
        {
            Batch();
            EditorUtility.RevealInFinder(Exe);
        }

        [MenuItem("Bunny Dash/Open Game Scene (press Play to test)", priority = 20)]
        public static void OpenScene() { EditorSceneManager.OpenScene(BunnyDashSetup.ScenePath); }

        /// <summary>Command line: Unity.exe -batchmode -projectPath D:\BunnyDash -executeMethod BunnyDash.EditorTools.BuildTool.Batch -quit</summary>
        public static void Batch()
        {
            BunnyDashSetup.Configure();
            BunnyDashSetup.BuildScene();
            BuildExe();
        }
    }
}
