using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// Chase camera: sits behind and above the bunny, leans with lane changes, widens its view with speed and
    /// shakes on bumps. On the title screen it frames the bunny from the front instead, and blends between the two.
    /// </summary>
    public sealed class CameraRig
    {
        readonly Camera cam;
        float shake, blend, time, smoothX, smoothY;
        bool running;

        public CameraRig(Camera cam) { this.cam = cam; }

        public void Shake(float amount) { shake = Mathf.Max(shake, amount); }
        public void SetRunning(bool run, bool snap)
        {
            running = run;
            if (snap) blend = run ? 1f : 0f;
        }

        public void Tick(float dt, Vector3 bunny, float speed01)
        {
            time += dt;
            blend = Mathf.MoveTowards(blend, running ? 1f : 0f, dt * 0.9f);
            float b = blend * blend * (3f - 2f * blend);

            float k = 1f - Mathf.Exp(-7f * dt);
            smoothX = Mathf.Lerp(smoothX, bunny.x, k);
            smoothY = Mathf.Lerp(smoothY, bunny.y, 1f - Mathf.Exp(-5f * dt));

            Vector3 runPos = new Vector3(smoothX * 0.6f, 3.2f + smoothY * 0.45f, bunny.z - 7.2f);
            Vector3 runLook = new Vector3(smoothX * 0.75f, 1.1f + smoothY * 0.4f, bunny.z + 8f);

            Vector3 menuPos = bunny + new Vector3(0.9f + Mathf.Sin(time * 0.35f) * 0.4f, 1.25f, 4.3f);
            Vector3 menuLook = bunny + new Vector3(1.45f, 0.8f, 0f);

            // swing up and around the bunny instead of passing through it
            Vector3 pos = Vector3.Lerp(menuPos, runPos, b);
            float arc = Mathf.Sin(b * Mathf.PI);
            pos += new Vector3(arc * 4.5f, arc * 2.5f, 0f);
            Vector3 look = Vector3.Lerp(menuLook, runLook, Mathf.Sqrt(b));

            shake = Mathf.MoveTowards(shake, 0f, dt * 2.2f);
            if (shake > 0f)
            {
                float s = shake * shake * 0.5f;
                pos += new Vector3(Mathf.PerlinNoise(time * 30f, 1f) - 0.5f, Mathf.PerlinNoise(2f, time * 30f) - 0.5f, 0f) * s;
            }

            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            cam.fieldOfView = Mathf.Lerp(50f, Mathf.Lerp(60f, 72f, speed01), b);
        }
    }
}
