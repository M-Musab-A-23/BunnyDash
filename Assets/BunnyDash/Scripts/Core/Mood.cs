using UnityEngine;
using UnityEngine.Rendering;

namespace BunnyDash
{
    /// <summary>Sky, fog, sun and ambient light for the current section, blended smoothly when a new section starts.</summary>
    public sealed class Mood
    {
        struct State
        {
            public Color skyTop, skyHorizon, fog, sun, ambient;
            public float sunIntensity, pitch, yaw, fogStart, fogEnd, exposure;

            public static State From(Theme t)
            {
                return new State
                {
                    skyTop = t.skyTop, skyHorizon = t.skyHorizon, fog = t.fog, sun = t.sun, ambient = t.ambient,
                    sunIntensity = t.sunIntensity, pitch = t.sunPitch, yaw = t.sunYaw, fogStart = t.fogStart, fogEnd = t.fogEnd,
                    exposure = t.skyExposure,
                };
            }

            public static State Lerp(State a, State b, float k)
            {
                return new State
                {
                    skyTop = Color.Lerp(a.skyTop, b.skyTop, k), skyHorizon = Color.Lerp(a.skyHorizon, b.skyHorizon, k),
                    fog = Color.Lerp(a.fog, b.fog, k), sun = Color.Lerp(a.sun, b.sun, k), ambient = Color.Lerp(a.ambient, b.ambient, k),
                    sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, k), pitch = Mathf.Lerp(a.pitch, b.pitch, k),
                    yaw = Mathf.LerpAngle(a.yaw, b.yaw, k), fogStart = Mathf.Lerp(a.fogStart, b.fogStart, k),
                    fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, k), exposure = Mathf.Lerp(a.exposure, b.exposure, k),
                };
            }
        }

        readonly Camera cam;
        readonly Light sun;
        readonly Material sky;
        State from, to, now;
        float t = 1f, duration = 1f;

        static readonly int SkyTint = Shader.PropertyToID("_SkyTint"), GroundColor = Shader.PropertyToID("_GroundColor");
        static readonly int Exposure = Shader.PropertyToID("_Exposure"), Thickness = Shader.PropertyToID("_AtmosphereThickness");

        public Mood(Camera cam, Light sun)
        {
            this.cam = cam;
            this.sun = sun;
            var template = Resources.Load<Material>("Mats/Sky");
            if (template != null) sky = new Material(template);
            else
            {
                var sh = Shader.Find("Skybox/Procedural");
                if (sh != null) sky = new Material(sh);
            }
            if (sky != null)
            {
                RenderSettings.skybox = sky;
                cam.clearFlags = CameraClearFlags.Skybox;
            }
            else cam.clearFlags = CameraClearFlags.SolidColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = AmbientMode.Flat;
        }

        public void Snap(Theme theme)
        {
            from = to = now = State.From(theme);
            t = 1f;
            Apply();
        }

        public void BlendTo(Theme theme, float seconds)
        {
            from = now;
            to = State.From(theme);
            t = 0f;
            duration = Mathf.Max(0.01f, seconds);
        }

        public void Tick(float dt)
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + dt / duration);
            float k = t * t * (3f - 2f * t);
            now = State.Lerp(from, to, k);
            Apply();
        }

        void Apply()
        {
            cam.backgroundColor = now.fog;
            RenderSettings.fogColor = now.fog;
            RenderSettings.fogStartDistance = now.fogStart;
            RenderSettings.fogEndDistance = now.fogEnd;
            if (sky != null)
            {
                sky.SetColor(SkyTint, now.skyTop);
                sky.SetColor(GroundColor, now.fog);
                sky.SetFloat(Exposure, now.exposure);
                sky.SetFloat(Thickness, 0.7f);
            }
            if (sun != null)
            {
                sun.color = now.sun;
                sun.intensity = now.sunIntensity;
                sun.transform.rotation = Quaternion.Euler(now.pitch, now.yaw, 0f);
            }
            RenderSettings.ambientLight = now.ambient;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(now.ambient);
            // a touch of sky colour from above so tops of things read brighter than undersides
            sh.AddDirectionalLight(Vector3.up, now.skyHorizon * 0.35f, 1f);
            RenderSettings.ambientProbe = sh;
        }
    }
}
