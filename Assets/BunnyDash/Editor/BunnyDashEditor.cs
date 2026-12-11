using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BunnyDash.EditorTools
{
    /// <summary>
    /// Editor helpers for Bunny Dash: the "Bunny Dash" menu creates the game scene, plays it and makes
    /// shareable builds. Nothing here changes your other scenes; player settings used for the build
    /// (name, window size, icon) are applied only while building and restored afterwards.
    /// </summary>
    public static class BunnyDashEditor
    {
        const string Root = "Assets/BunnyDash";
        public const string ScenePath = Root + "/Scenes/BunnyDash.unity";
        const string SettingsDir = Root + "/Settings";
        const string LeanPipelinePath = SettingsDir + "/BunnyDash_LeanURP.asset";
        const string LeanRendererPath = SettingsDir + "/BunnyDash_LeanRenderer.asset";
        const string IconPath = Root + "/Art/BunnyDash_Icon.png";

        static string ProjectDir { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); } }
        static string BuildsDir { get { return Path.Combine(ProjectDir, "Builds"); } }
        public static string WindowsDir { get { return Path.Combine(BuildsDir, "BunnyDash-Windows"); } }
        public static string WindowsExe { get { return Path.Combine(WindowsDir, "BunnyDash.exe"); } }
        public static string WindowsZip { get { return Path.Combine(BuildsDir, "BunnyDash-Windows.zip"); } }
        public static string WebGLDir { get { return Path.Combine(BuildsDir, "BunnyDash-WebGL"); } }

        // ================================================================== menu
        [MenuItem("Bunny Dash/Play", false, 0)]
        static void MenuPlay()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Setup();
            if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Bunny Dash/Open Game Scene", false, 1)]
        static void MenuOpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Setup();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Bunny Dash/Build Windows Game (.exe + .zip)", false, 20)]
        static void MenuBuildWindows()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string result = BuildWindows();
            bool ok = result.StartsWith("OK");
            if (EditorUtility.DisplayDialog("Bunny Dash", result, ok ? "Show in Explorer" : "Close", ok ? "Close" : "") && ok)
                EditorUtility.RevealInFinder(WindowsExe);
        }

        [MenuItem("Bunny Dash/Build Web Game (WebGL)", false, 21)]
        static void MenuBuildWebGL()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Bunny Dash", "WebGL Build Support isn't installed for this Unity version.\n\n" +
                    "Unity Hub > Installs > (this version) > Manage > Add modules > WebGL Build Support, then try again.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Bunny Dash", "Building for WebGL switches the project's build target to WebGL " +
                "(Unity re-imports assets, which can take a while) and switches it back afterwards. Continue?", "Build", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string result = BuildWebGL();
            bool ok = result.StartsWith("OK");
            if (EditorUtility.DisplayDialog("Bunny Dash", result, ok ? "Show in Explorer" : "Close", ok ? "Close" : "") && ok)
                EditorUtility.RevealInFinder(Path.Combine(WebGLDir, "index.html"));
        }

        [MenuItem("Bunny Dash/Show Builds Folder", false, 40)]
        static void MenuShowBuilds()
        {
            Directory.CreateDirectory(BuildsDir);
            EditorUtility.RevealInFinder(BuildsDir);
        }

        // ================================================================== automation-safe entry points (never open dialogs)
        /// <summary>Creates (if missing) the game scene, the lean render-pipeline asset and the icon import settings.</summary>
        public static string Setup()
        {
            var lean = EnsureLeanPipeline();
            ConfigureIcon();
            bool created = EnsureScene(lean);
            return "scene " + ScenePath + (created ? " created" : " ok") + ", lean pipeline: " +
                   (lean != null ? AssetDatabase.GetAssetPath(lean) : "not needed");
        }

        public static string OpenGameScene()
        {
            if (SceneManager.GetActiveScene().path == ScenePath) return "already open";
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.isDirty) return "NOT OPENED: scene '" + s.name + "' has unsaved changes";
            }
            Setup();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return "opened " + ScenePath;
        }

        public static string PlayGame()
        {
            string r = OpenGameScene();
            if (r.StartsWith("NOT")) return r;
            EditorApplication.isPlaying = true;
            return r + ", entering play mode";
        }

        public static string OpenScene(string path)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) return "NOT OPENED: unsaved changes";
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            return "opened " + path;
        }

        // ================================================================== scene
        static bool EnsureScene(RenderPipelineAsset lean)
        {
            if (File.Exists(Path.Combine(ProjectDir, ScenePath)))
            {
                AssignLeanPipeline(lean);
                return false;
            }
            Directory.CreateDirectory(Path.Combine(ProjectDir, Path.GetDirectoryName(ScenePath)));

            var active = SceneManager.GetActiveScene();
            bool additive = active.IsValid() && !string.IsNullOrEmpty(active.path);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, additive ? NewSceneMode.Additive : NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);          // new objects go straight into the new scene (your open scene stays untouched)

            var camGo = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.8f, 0.95f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            camGo.AddComponent<AudioListener>();

            var gameGo = new GameObject("Bunny Dash");
            SceneManager.MoveGameObjectToScene(gameGo, scene);
            var game = gameGo.AddComponent<BunnyDashGame>();
            game.leanPipeline = lean;

            EditorSceneManager.SaveScene(scene, ScenePath);
            if (additive)
            {
                SceneManager.SetActiveScene(active);
                EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.Refresh();
            return true;
        }

        /// <summary>Makes sure the game component in the saved scene references the lean pipeline asset.</summary>
        static void AssignLeanPipeline(RenderPipelineAsset lean)
        {
            if (lean == null) return;
            var open = SceneManager.GetSceneByPath(ScenePath);
            if (!open.IsValid() || !open.isLoaded) return;          // only patch the scene when it is already open
            foreach (var root in open.GetRootGameObjects())
            {
                var g = root.GetComponentInChildren<BunnyDashGame>(true);
                if (g != null && g.leanPipeline != lean)
                {
                    g.leanPipeline = lean;
                    EditorUtility.SetDirty(g);
                    EditorSceneManager.SaveScene(open);
                }
            }
        }

        // ================================================================== lean URP settings for builds
        static void SetBool(SerializedObject so, string name, bool v) { var p = so.FindProperty(name); if (p != null) p.boolValue = v; }
        static void SetInt(SerializedObject so, string name, int v) { var p = so.FindProperty(name); if (p != null) p.intValue = v; }
        static void SetFloat(SerializedObject so, string name, float v) { var p = so.FindProperty(name); if (p != null) p.floatValue = v; }

        /// <summary>
        /// Copies the project's URP asset into a stripped-down version (no HDR, MSAA, shadows, SSAO, depth/opaque textures).
        /// The game switches to it in standalone builds only, so the editor and your other scenes keep their settings.
        /// Returns null when the project does not use URP.
        /// </summary>
        static RenderPipelineAsset EnsureLeanPipeline()
        {
            var existing = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(LeanPipelinePath);
            if (existing != null) return existing;

            RenderPipelineAsset src = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
            if (src == null || src.GetType().Name != "UniversalRenderPipelineAsset") return null;

            Directory.CreateDirectory(Path.Combine(ProjectDir, SettingsDir));

            // renderer: same as the project's first renderer, minus renderer features (e.g. SSAO), forward path
            var srcSo = new SerializedObject(src);
            var list = srcSo.FindProperty("m_RendererDataList");
            UnityEngine.Object srcRenderer = (list != null && list.arraySize > 0) ? list.GetArrayElementAtIndex(0).objectReferenceValue : null;
            UnityEngine.Object leanRenderer = null;
            if (srcRenderer != null)
            {
                leanRenderer = UnityEngine.Object.Instantiate(srcRenderer);
                leanRenderer.name = "BunnyDash_LeanRenderer";
                var rso = new SerializedObject(leanRenderer);
                var feats = rso.FindProperty("m_RendererFeatures");
                if (feats != null) feats.ClearArray();
                var map = rso.FindProperty("m_RendererFeatureMap");
                if (map != null && map.isArray) map.ClearArray();
                SetInt(rso, "m_RenderingMode", 0);
                rso.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(leanRenderer, LeanRendererPath);
            }

            var lean = UnityEngine.Object.Instantiate(src);
            lean.name = "BunnyDash_LeanURP";
            AssetDatabase.CreateAsset(lean, LeanPipelinePath);
            var so = new SerializedObject(lean);
            if (leanRenderer != null)
            {
                var l = so.FindProperty("m_RendererDataList");
                if (l != null)
                {
                    l.arraySize = 1;
                    l.GetArrayElementAtIndex(0).objectReferenceValue = leanRenderer;
                }
                SetInt(so, "m_DefaultRendererIndex", 0);
            }
            SetBool(so, "m_SupportsHDR", false);
            SetInt(so, "m_MSAA", 1);
            SetFloat(so, "m_RenderScale", 1f);
            SetBool(so, "m_RequireDepthTexture", false);
            SetBool(so, "m_RequireOpaqueTexture", false);
            SetInt(so, "m_MainLightRenderingMode", 0);
            SetBool(so, "m_MainLightShadowsSupported", false);
            SetInt(so, "m_MainLightShadowmapResolution", 256);
            SetInt(so, "m_AdditionalLightsRenderingMode", 0);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetInt(so, "m_AdditionalLightsShadowmapResolution", 256);
            SetBool(so, "m_SoftShadowsSupported", false);
            SetFloat(so, "m_ShadowDistance", 0f);
            SetBool(so, "m_SupportsLightCookies", false);
            SetBool(so, "m_MixedLightingSupported", false);
            SetBool(so, "m_UseAdaptivePerformance", false);
            SetBool(so, "m_SupportDataDrivenLensFlare", false);
            SetBool(so, "m_SupportScreenSpaceLensFlare", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return lean;
        }

        static void ConfigureIcon()
        {
            var imp = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (imp == null) return;
            if (imp.filterMode == FilterMode.Point && imp.textureCompression == TextureImporterCompression.Uncompressed && !imp.mipmapEnabled) return;
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
        }

        // ================================================================== builds
        /// <summary>Temporarily applies game-specific player settings; restores the project's own values on Dispose.</summary>
        sealed class BuildPlayerSettingsScope : IDisposable
        {
            readonly string productName;
            readonly FullScreenMode fullScreenMode;
            readonly int width, height;
            readonly bool resizable, nativeResolution, runInBackground, splash;
            readonly Texture2D[] icons;
            readonly bool windows, autoGraphicsApis;
            readonly GraphicsDeviceType[] graphicsApis;

            public BuildPlayerSettingsScope(bool windowsBuild)
            {
                windows = windowsBuild;
                productName = PlayerSettings.productName;
                fullScreenMode = PlayerSettings.fullScreenMode;
                width = PlayerSettings.defaultScreenWidth;
                height = PlayerSettings.defaultScreenHeight;
                resizable = PlayerSettings.resizableWindow;
                nativeResolution = PlayerSettings.defaultIsNativeResolution;
                runInBackground = PlayerSettings.runInBackground;
                splash = PlayerSettings.SplashScreen.show;
                icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);

                PlayerSettings.productName = "Bunny Dash";
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultIsNativeResolution = false;
                PlayerSettings.defaultScreenWidth = 1280;
                PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.resizableWindow = true;
                PlayerSettings.runInBackground = false;
                PlayerSettings.SplashScreen.show = false;
                var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
                if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                if (windows)
                {
                    // DirectX 11 runs on every Windows PC and needs less memory than DirectX 12 for a small 2D game
                    autoGraphicsApis = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64);
                    graphicsApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
                    PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
                    PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
                }
            }

            public void Dispose()
            {
                PlayerSettings.productName = productName;
                PlayerSettings.fullScreenMode = fullScreenMode;
                PlayerSettings.defaultIsNativeResolution = nativeResolution;
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.resizableWindow = resizable;
                PlayerSettings.runInBackground = runInBackground;
                PlayerSettings.SplashScreen.show = splash;
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, icons, IconKind.Any);
                if (windows)
                {
                    if (graphicsApis != null && graphicsApis.Length > 0) PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, graphicsApis);
                    PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, autoGraphicsApis);
                }
                AssetDatabase.SaveAssets();
            }
        }

        public static string BuildWindows()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                return "FAILED: Windows Build Support is not installed for this Unity version.";
            Setup();
            try
            {
                if (Directory.Exists(WindowsDir)) Directory.Delete(WindowsDir, true);
                Directory.CreateDirectory(WindowsDir);
            }
            catch (Exception e)
            {
                return "FAILED: couldn't clear " + WindowsDir + " (is the game still running?) - " + e.Message;
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WindowsExe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            BuildReport report;
            using (new BuildPlayerSettingsScope(true)) report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
                return "FAILED: " + summary.result + " (" + summary.totalErrors + " errors) - see the Console for details.";

            long folderBytes = FolderSize(WindowsDir);
            long zipBytes = ZipFolder(WindowsDir, WindowsZip, "BunnyDash");
            return string.Format("OK: built in {0:F0} s.\n{1}  ({2:F1} MB)\n{3}  ({4:F1} MB zip, ready to share or upload)",
                summary.totalTime.TotalSeconds, WindowsExe, folderBytes / 1048576.0, WindowsZip, zipBytes / 1048576.0);
        }

        public static string BuildWebGL()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                return "FAILED: WebGL Build Support is not installed (Unity Hub > Installs > Add modules).";
            Setup();
            var previousTarget = EditorUserBuildSettings.activeBuildTarget;
            var previousGroup = BuildPipeline.GetBuildTargetGroup(previousTarget);
            var compression = PlayerSettings.WebGL.compressionFormat;
            var fallback = PlayerSettings.WebGL.decompressionFallback;
            BuildReport report;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;           // works on any static host (itch.io, GitHub Pages)
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = WebGLDir,
                    target = BuildTarget.WebGL,
                    targetGroup = BuildTargetGroup.WebGL,
                    options = BuildOptions.None
                };
                using (new BuildPlayerSettingsScope(false)) report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
                if (EditorUserBuildSettings.activeBuildTarget != previousTarget)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(previousGroup, previousTarget);
            }
            if (report.summary.result != BuildResult.Succeeded) return "FAILED: " + report.summary.result + " - see the Console.";
            long zipBytes = ZipFolder(WebGLDir, Path.Combine(BuildsDir, "BunnyDash-WebGL.zip"), null);
            return "OK: WebGL build in " + WebGLDir + " (" + (zipBytes / 1048576.0).ToString("F1") + " MB zip for itch.io)";
        }

        /// <summary>Starts the Windows build (used for testing it from the editor).</summary>
        public static string LaunchWindowsBuild()
        {
            if (!File.Exists(WindowsExe)) return "no build at " + WindowsExe;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(WindowsExe) { WorkingDirectory = WindowsDir, UseShellExecute = true });
            return "launched " + WindowsExe;
        }

        /// <summary>Closes running copies of the Windows build (so it can be rebuilt).</summary>
        public static string CloseRunningGame()
        {
            int n = 0;
            foreach (var p in System.Diagnostics.Process.GetProcessesByName("BunnyDash"))
            {
                try { p.Kill(); p.WaitForExit(5000); n++; } catch (Exception e) { return "couldn't close pid " + p.Id + ": " + e.Message; }
            }
            return "closed " + n;
        }

        /// <summary>Memory use of the running Bunny Dash build(s), read with the Windows process API.</summary>
        public static string RunningGameInfo()
        {
            var sb = new StringBuilder();
            foreach (var p in System.Diagnostics.Process.GetProcessesByName("BunnyDash"))
            {
#if UNITY_EDITOR_WIN
                MemCounters c;
                IntPtr h = OpenProcess(0x1000 | 0x0010, false, p.Id);   // QUERY_LIMITED_INFORMATION | VM_READ
                if (h != IntPtr.Zero && GetProcessMemoryInfo(h, out c, (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MemCounters))))
                    sb.AppendFormat("pid {0}: working set {1:F0} MB (peak {2:F0} MB), private {3:F0} MB; ", p.Id,
                        (ulong)c.WorkingSetSize / 1048576.0, (ulong)c.PeakWorkingSetSize / 1048576.0, (ulong)c.PrivateUsage / 1048576.0);
                else sb.Append("pid " + p.Id + ": memory info unavailable; ");
                if (h != IntPtr.Zero) CloseHandle(h);
#else
                sb.Append("pid " + p.Id + " running; ");
#endif
            }
            return sb.Length > 0 ? sb.ToString() : "BunnyDash is not running";
        }

#if UNITY_EDITOR_WIN
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct MemCounters
        {
            public uint cb, PageFaultCount;
            public UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage,
                QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage;
        }
        [System.Runtime.InteropServices.DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(IntPtr process, out MemCounters counters, uint size);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
#endif

        static long FolderSize(string dir)
        {
            long total = 0;
            foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) total += new FileInfo(f).Length;
            return total;
        }

        // ================================================================== zip (tiny self-contained writer, deflate compressed)
        static readonly uint[] CrcTable = BuildCrcTable();

        static uint[] BuildCrcTable()
        {
            var t = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                uint c = n;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                t[n] = c;
            }
            return t;
        }

        static uint Crc32(byte[] data)
        {
            uint c = 0xFFFFFFFFu;
            for (int i = 0; i < data.Length; i++) c = CrcTable[(c ^ data[i]) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFFu;
        }

        /// <summary>Zips <paramref name="dir"/> (skipping Unity's "DoNotShip" debug folders). Returns the zip size in bytes.</summary>
        public static long ZipFolder(string dir, string zipPath, string rootFolderInZip)
        {
            if (File.Exists(zipPath)) File.Delete(zipPath);
            var central = new MemoryStream();
            var cw = new BinaryWriter(central);
            int count = 0;
            DateTime now = DateTime.Now;
            ushort dosTime = (ushort)((now.Hour << 11) | (now.Minute << 5) | (now.Second / 2));
            ushort dosDate = (ushort)(((now.Year - 1980) << 9) | (now.Month << 5) | now.Day);
            using (var fs = new FileStream(zipPath, FileMode.Create, FileAccess.Write))
            using (var w = new BinaryWriter(fs))
            {
                var files = new List<string>(Directory.GetFiles(dir, "*", SearchOption.AllDirectories));
                files.Sort(StringComparer.Ordinal);
                foreach (var file in files)
                {
                    string rel = file.Substring(dir.Length).TrimStart('\\', '/').Replace('\\', '/');
                    if (rel.Contains("DoNotShip")) continue;
                    if (!string.IsNullOrEmpty(rootFolderInZip)) rel = rootFolderInZip + "/" + rel;
                    byte[] name = Encoding.UTF8.GetBytes(rel);
                    byte[] raw = File.ReadAllBytes(file);
                    uint crc = Crc32(raw);
                    byte[] packed;
                    using (var ms = new MemoryStream())
                    {
                        using (var ds = new DeflateStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) ds.Write(raw, 0, raw.Length);
                        packed = ms.ToArray();
                    }
                    bool store = packed.Length >= raw.Length;
                    byte[] data = store ? raw : packed;
                    ushort method = (ushort)(store ? 0 : 8);
                    uint offset = (uint)fs.Position;

                    w.Write(0x04034b50u); w.Write((ushort)20); w.Write((ushort)0x0800); w.Write(method);
                    w.Write(dosTime); w.Write(dosDate); w.Write(crc); w.Write((uint)data.Length); w.Write((uint)raw.Length);
                    w.Write((ushort)name.Length); w.Write((ushort)0); w.Write(name); w.Write(data);

                    cw.Write(0x02014b50u); cw.Write((ushort)20); cw.Write((ushort)20); cw.Write((ushort)0x0800); cw.Write(method);
                    cw.Write(dosTime); cw.Write(dosDate); cw.Write(crc); cw.Write((uint)data.Length); cw.Write((uint)raw.Length);
                    cw.Write((ushort)name.Length); cw.Write((ushort)0); cw.Write((ushort)0); cw.Write((ushort)0); cw.Write((ushort)0);
                    cw.Write(0u); cw.Write(offset); cw.Write(name);
                    count++;
                }
                cw.Flush();
                uint cdOffset = (uint)fs.Position;
                byte[] cd = central.ToArray();
                w.Write(cd);
                w.Write(0x06054b50u); w.Write((ushort)0); w.Write((ushort)0); w.Write((ushort)count); w.Write((ushort)count);
                w.Write((uint)cd.Length); w.Write(cdOffset); w.Write((ushort)0);
            }
            return new FileInfo(zipPath).Length;
        }
    }
}
