using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BunnyDash.EditorTools
{
    /// <summary>Project configuration: URP pipeline, template materials, post FX, player settings and the game scene.</summary>
    public static class BunnyDashSetup
    {
        public const string Root = "Assets/BunnyDash";
        public const string Res = Root + "/Resources";
        public const string ScenePath = Root + "/Scenes/BunnyDash.unity";

        [MenuItem("Bunny Dash/1. Configure Project (URP, materials, player)", priority = 1)]
        public static void Configure()
        {
            Dir(Res + "/Mats"); Dir(Root + "/Settings"); Dir(Root + "/Scenes");
            SetupURP();
            TemplateMaterials();
            PostFX();
            Player();
            AssetDatabase.SaveAssets();
            Debug.Log("[BunnyDash] Project configured.");
        }

        [MenuItem("Bunny Dash/2. Build Game Scene", priority = 2)]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 400f;
            camGo.transform.position = new Vector3(0f, 3.2f, -7.2f);
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.3f;
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Res + "/PostFX.asset");

            var gameGo = new GameObject("BunnyDash");
            var game = gameGo.AddComponent<BunnyDashGame>();
            game.sun = sun;

            // lighting: flat ambient and linear fog (the fog shader variants are only kept if a scene uses fog)
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.72f, 0.8f, 0.88f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 165f;
            RenderSettings.fogColor = new Color(0.79f, 0.91f, 0.98f);
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Res + "/Mats/Sky.mat");
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.sun = sun;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[BunnyDash] Scene built: " + ScenePath);
        }

        public static void Dir(string p)
        {
            if (AssetDatabase.IsValidFolder(p)) return;
            var parent = Path.GetDirectoryName(p).Replace('\\', '/');
            Dir(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(p));
        }

        static void SetupURP()
        {
            string rPath = Root + "/Settings/BunnyDashRenderer.asset", aPath = Root + "/Settings/BunnyDashURP.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Root + "/Settings/BunnyDashRenderer_Renderer.asset")
                  ?? AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rPath);
            if (rd == null)
            {
                // URP's own factory fills in the post-processing resources
                var m = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (m != null)
                {
                    try
                    {
                        var ps = m.GetParameters();
                        var args = new object[ps.Length];
                        args[0] = rPath;
                        for (int i = 1; i < ps.Length; i++) args[i] = ps[i].ParameterType.IsEnum ? Enum.ToObject(ps[i].ParameterType, 1) : (ps[i].HasDefaultValue ? ps[i].DefaultValue : null);
                        rd = m.Invoke(null, args) as UniversalRendererData;
                    }
                    catch (Exception e) { Debug.LogWarning("[BunnyDash] CreateRendererAsset failed: " + e.Message); }
                }
                if (rd == null)
                {
                    rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rd, rPath);
                }
            }
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(aPath);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(asset, aPath);
            }
            var lso = new SerializedObject(asset);
            var list = lso.FindProperty("m_RendererDataList");
            if (list != null)
            {
                if (list.arraySize == 0) list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = rd;
                var idx = lso.FindProperty("m_DefaultRendererIndex"); if (idx != null) idx.intValue = 0;
                lso.ApplyModifiedPropertiesWithoutUndo();
            }
            asset.supportsHDR = true;
            asset.renderScale = 1f;
            asset.shadowDistance = 70f;
            asset.shadowCascadeCount = 2;
            asset.msaaSampleCount = 4;
            var aso = new SerializedObject(asset);
            void SetB(string n, bool v) { var p = aso.FindProperty(n); if (p != null) p.boolValue = v; }
            void SetI(string n, int v) { var p = aso.FindProperty(n); if (p != null) p.intValue = v; }
            SetB("m_SupportsSoftShadows", true); SetB("m_MainLightShadowsSupported", true); SetI("m_MainLightShadowmapResolution", 2048);
            SetB("m_RequireDepthTexture", false); SetB("m_AdditionalLightShadowsSupported", false);
            aso.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
            GraphicsSettings.defaultRenderPipeline = asset;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = asset; }
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        static void TemplateMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Mat("Lit", lit, m => { m.SetFloat("_Smoothness", 0.18f); });
            Mat("LitGlow", lit, m =>
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            });
            Mat("Glass", lit, m =>
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = 3000;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetFloat("_ZWrite", 0);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_Smoothness", 0.9f);
                m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.25f));
            });
            Mat("Sky", Shader.Find("Skybox/Procedural"), m =>
            {
                m.SetFloat("_SunSize", 0.035f);
                m.SetFloat("_AtmosphereThickness", 0.7f);
                m.SetColor("_SkyTint", new Color(0.37f, 0.71f, 0.95f));
                m.SetColor("_GroundColor", new Color(0.79f, 0.91f, 0.98f));
                m.SetFloat("_Exposure", 1.25f);
            });
        }

        static void Mat(string name, Shader sh, Action<Material> cfg)
        {
            string p = Res + "/Mats/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh;
            cfg(m);
            m.enableInstancing = name != "Sky";
            EditorUtility.SetDirty(m);
        }

        static void PostFX()
        {
            string p = Res + "/PostFX.asset";
            var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(p);
            if (prof == null) { prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, p); }
            T Add<T>() where T : VolumeComponent
            {
                if (!prof.TryGet<T>(out var c)) { c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); }
                return c;
            }
            var tm = Add<Tonemapping>(); tm.mode.Override(TonemappingMode.Neutral);
            var bl = Add<Bloom>(); bl.intensity.Override(0.7f); bl.threshold.Override(1.0f); bl.scatter.Override(0.6f);
            var ca = Add<ColorAdjustments>(); ca.postExposure.Override(0.15f); ca.contrast.Override(10f); ca.saturation.Override(14f);
            var vg = Add<Vignette>(); vg.intensity.Override(0.22f); vg.smoothness.Override(0.45f);
            EditorUtility.SetDirty(prof);
        }

        /// <summary>Built-in shaders used by uGUI text and the procedural sky must be in the build.</summary>
        public static void AlwaysIncludedShaders()
        {
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var arr = gs.FindProperty("m_AlwaysIncludedShaders");
            var names = new[] { "UI/Default", "UI/Default Font", "Sprites/Default", "Hidden/VideoDecode", "Skybox/Procedural" };
            var have = new System.Collections.Generic.HashSet<Shader>();
            arr.ClearArray();
            foreach (var n in names)
            {
                var sh = Shader.Find(n);
                if (sh == null || have.Contains(sh) || (sh.hideFlags & HideFlags.DontSave) != 0) continue;
                arr.arraySize++;
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
                have.Add(sh);
            }
            gs.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        static void Player()
        {
            AlwaysIncludedShaders();
            PlayerSettings.companyName = "Muhammad Musab Abdullah";
            PlayerSettings.productName = "Bunny Dash";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = false;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.visibleInBackground = false;
            // DirectX 11 only, same as Deadeye: works on low-VRAM GPUs
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/BunnyDash_Icon.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }
    }
}
