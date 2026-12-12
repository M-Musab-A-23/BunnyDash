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

        static readonly int Top = Shader.PropertyToID("_Top"), Horizon = Shader.PropertyToID("_Horizon");
        static readonly int SunColor = Shader.PropertyToID("_SunColor"), SunDir = Shader.PropertyToID("_SunDir");
        static readonly int Clouds = Shader.PropertyToID("_Clouds"), Stars = Shader.PropertyToID("_Stars");
        static readonly int GSun = Shader.PropertyToID("_BunnySun"), GSky = Shader.PropertyToID("_BunnySky");
        static readonly int GGround = Shader.PropertyToID("_BunnyGround"), GRim = Shader.PropertyToID("_BunnyRim");

        public Mood(Camera cam, Light sun)
        {
            this.cam = cam;
            this.sun = sun;
            var shader = Resources.Load<Shader>("Shaders/Sky");
            if (shader != null) sky = new Material(shader);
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
            if (sun != null)
            {
                sun.color = now.sun;
                sun.intensity = now.sunIntensity;
                sun.transform.rotation = Quaternion.Euler(now.pitch, now.yaw, 0f);
            }
            RenderSettings.ambientLight = now.ambient;

            // light for the toon shader
            float night = 1f - Mathf.Clamp01(now.exposure);          // the caverns have a dark sky
            Vector4 sunLight = (Vector4)now.sun.linear * (now.sunIntensity * 0.62f);
            Color amb = now.ambient.linear;
            Shader.SetGlobalVector(GSun, sunLight);
            Shader.SetGlobalVector(GSky, (Vector4)amb * (0.7f + 0.35f * night));
            Shader.SetGlobalVector(GGround, (Vector4)amb * (0.45f + 0.3f * night));
            Shader.SetGlobalVector(GRim, (Vector4)now.skyHorizon.linear * (0.7f + 0.5f * night));

            if (sky != null && sun != null)
            {
                sky.SetColor(Top, now.skyTop);
                sky.SetColor(Horizon, now.fog);
                sky.SetColor(SunColor, now.sun);
                // the drawn sun sits low ahead so it can be seen; the light itself comes from the theme angle
                sky.SetVector(SunDir, new Vector4(0.45f, 0.2f, 0.87f, 0f));
                sky.SetFloat(Clouds, Mathf.Lerp(0.55f, 0f, night * 2f));
                sky.SetFloat(Stars, Mathf.Clamp01(night * 2f - 0.4f));
            }
        }
    }
}
