using System.Collections.Generic;
using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// Pip, the Bunny Dash runner: a round, cream-coloured bunny with lavender ear tips and a striped scarf,
    /// built from simple shapes and animated procedurally (hopping run, super-hop flip, slide, tumble, idle).
    /// Faces +Z; the root sits between the feet.
    /// </summary>
    public sealed class BunnyModel
    {
        readonly Transform root, pose, body, head, earL, earR, footL, footR, pawL, pawR, scarfTail, eyeL, eyeR;
        readonly Transform bubble, whisker, clover, springs;
        readonly List<Renderer> furParts = new List<Renderer>(), bellyParts = new List<Renderer>(), tipParts = new List<Renderer>();
        readonly List<Renderer> innerParts = new List<Renderer>(), scarfParts = new List<Renderer>(), stripeParts = new List<Renderer>();

        float runPhase, blink = 2.5f, blinkTime, squash, flip, tumble, idleTime, wobble;
        Vector3 scale = Vector3.one;
        bool flipping;

        static readonly Color Eye = new Color(0.17f, 0.11f, 0.2f), Nose = new Color(1f, 0.48f, 0.64f), Cheek = new Color(1f, 0.76f, 0.82f);

        public BunnyModel(Transform parent)
        {
            root = Shapes.Group(parent, "Pip", Vector3.zero);
            pose = Shapes.Group(root, "Pose", Vector3.zero);
            body = Shapes.Group(pose, "Body", Vector3.zero);
            var o = Outfit.All[0];

            // body and belly
            Fur(Shapes.Part(body, Shape.Sphere, new Vector3(0f, 0.55f, 0f), new Vector3(0.78f, 0.72f, 0.86f), o.fur));
            Add(bellyParts, Shapes.Part(body, Shape.Sphere, new Vector3(0f, 0.5f, 0.2f), new Vector3(0.56f, 0.52f, 0.5f), o.belly));
            Add(bellyParts, Shapes.Part(body, Shape.Sphere, new Vector3(0f, 0.55f, -0.42f), new Vector3(0.3f, 0.3f, 0.3f), o.belly)); // cotton tail

            // head
            head = Shapes.Group(body, "Head", new Vector3(0f, 1.0f, 0.22f));
            Fur(Shapes.Part(head, Shape.Sphere, Vector3.zero, new Vector3(0.66f, 0.58f, 0.6f), o.fur));
            Fur(Shapes.Part(head, Shape.Sphere, new Vector3(0f, -0.08f, 0.2f), new Vector3(0.36f, 0.26f, 0.28f), o.fur)); // muzzle
            eyeL = Shapes.Part(head, Shape.Sphere, new Vector3(-0.15f, 0.06f, 0.25f), new Vector3(0.1f, 0.13f, 0.07f), Eye, Look.Shiny);
            eyeR = Shapes.Part(head, Shape.Sphere, new Vector3(0.15f, 0.06f, 0.25f), new Vector3(0.1f, 0.13f, 0.07f), Eye, Look.Shiny);
            Shapes.Part(eyeL, Shape.Sphere, new Vector3(0.18f, 0.22f, 0.4f), Vector3.one * 0.35f, Color.white, Look.Matte, default, false);
            Shapes.Part(eyeR, Shape.Sphere, new Vector3(0.18f, 0.22f, 0.4f), Vector3.one * 0.35f, Color.white, Look.Matte, default, false);
            Shapes.Part(head, Shape.Sphere, new Vector3(0f, -0.02f, 0.33f), new Vector3(0.09f, 0.065f, 0.06f), Nose);
            Shapes.Part(head, Shape.Cube, new Vector3(0f, -0.13f, 0.32f), new Vector3(0.07f, 0.06f, 0.02f), Color.white, Look.Matte, default, false); // buck tooth
            Shapes.Part(head, Shape.Sphere, new Vector3(-0.22f, -0.07f, 0.2f), new Vector3(0.12f, 0.08f, 0.06f), Cheek, Look.Matte, default, false);
            Shapes.Part(head, Shape.Sphere, new Vector3(0.22f, -0.07f, 0.2f), new Vector3(0.12f, 0.08f, 0.06f), Cheek, Look.Matte, default, false);

            // ears: long, with pink insides and lavender tips
            earL = Ear(new Vector3(-0.14f, 0.22f, -0.04f), -8f, o);
            earR = Ear(new Vector3(0.14f, 0.22f, -0.04f), 8f, o);

            // scarf with a fluttering tail
            Add(scarfParts, Shapes.Part(body, Shape.Cylinder, new Vector3(0f, 0.82f, 0.08f), new Vector3(0.62f, 0.07f, 0.6f), o.scarf));
            Add(stripeParts, Shapes.Part(body, Shape.Cylinder, new Vector3(0f, 0.82f, 0.08f), new Vector3(0.64f, 0.025f, 0.62f), o.scarfStripe));
            scarfTail = Shapes.Group(body, "ScarfTail", new Vector3(0.12f, 0.82f, -0.2f));
            Add(scarfParts, Shapes.Part(scarfTail, Shape.Cube, new Vector3(0f, 0f, -0.22f), new Vector3(0.14f, 0.04f, 0.46f), o.scarf));
            Add(stripeParts, Shapes.Part(scarfTail, Shape.Cube, new Vector3(0f, 0f, -0.38f), new Vector3(0.15f, 0.045f, 0.06f), o.scarfStripe));

            // paws and feet
            pawL = Shapes.Part(body, Shape.Sphere, new Vector3(-0.28f, 0.5f, 0.32f), new Vector3(0.17f, 0.24f, 0.17f), o.fur); Fur(pawL);
            pawR = Shapes.Part(body, Shape.Sphere, new Vector3(0.28f, 0.5f, 0.32f), new Vector3(0.17f, 0.24f, 0.17f), o.fur); Fur(pawR);
            footL = Shapes.Group(body, "FootL", new Vector3(-0.2f, 0.26f, 0f));
            footR = Shapes.Group(body, "FootR", new Vector3(0.2f, 0.26f, 0f));
            Fur(Shapes.Part(footL, Shape.Sphere, new Vector3(0f, -0.15f, 0.1f), new Vector3(0.25f, 0.2f, 0.44f), o.fur));
            Fur(Shapes.Part(footR, Shape.Sphere, new Vector3(0f, -0.15f, 0.1f), new Vector3(0.25f, 0.2f, 0.44f), o.fur));

            // power-up visuals
            bubble = Shapes.Part(root, Shape.Sphere, new Vector3(0f, 0.75f, 0f), Vector3.one * 2.1f, new Color(0.45f, 0.78f, 1f, 0.28f), Look.Glass);
            whisker = Shapes.Group(root, "WhiskerPull", new Vector3(0f, 1.95f, 0f));
            var wc = PowerUps.Tint(PowerUpType.WhiskerPull);
            Shapes.Part(whisker, Shape.Cube, new Vector3(-0.16f, 0f, 0f), new Vector3(0.1f, 0.34f, 0.1f), wc, Look.Glow, default, false);
            Shapes.Part(whisker, Shape.Cube, new Vector3(0.16f, 0f, 0f), new Vector3(0.1f, 0.34f, 0.1f), wc, Look.Glow, default, false);
            Shapes.Part(whisker, Shape.Cube, new Vector3(0f, -0.17f, 0f), new Vector3(0.42f, 0.1f, 0.1f), wc, Look.Glow, default, false);
            clover = Shapes.Group(root, "LuckyClover", new Vector3(0f, 0.7f, 0f));
            var cc = PowerUps.Tint(PowerUpType.LuckyClover);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Shapes.Part(clover, Shape.Sphere, new Vector3(Mathf.Cos(a) * 0.85f, 0f, Mathf.Sin(a) * 0.85f), Vector3.one * 0.16f, cc, Look.Glow, default, false);
            }
            springs = Shapes.Group(root, "BouncePaws", Vector3.zero);
            var bc = PowerUps.Tint(PowerUpType.BouncePaws);
            Shapes.Part(springs, Shape.Cylinder, new Vector3(-0.2f, 0.04f, 0.1f), new Vector3(0.28f, 0.03f, 0.4f), bc, Look.Glow, default, false);
            Shapes.Part(springs, Shape.Cylinder, new Vector3(0.2f, 0.04f, 0.1f), new Vector3(0.28f, 0.03f, 0.4f), bc, Look.Glow, default, false);
            SetPowerVisuals(false, false, false, false);
        }

        Transform Ear(Vector3 pos, float roll, Outfit o)
        {
            var pivot = Shapes.Group(head, "Ear", pos);
            pivot.localEulerAngles = new Vector3(-12f, 0f, roll);
            Fur(Shapes.Part(pivot, Shape.Capsule, new Vector3(0f, 0.32f, 0f), new Vector3(0.17f, 0.32f, 0.1f), o.fur));
            Add(innerParts, Shapes.Part(pivot, Shape.Capsule, new Vector3(0f, 0.3f, 0.045f), new Vector3(0.09f, 0.24f, 0.03f), o.innerEar));
            Add(tipParts, Shapes.Part(pivot, Shape.Sphere, new Vector3(0f, 0.58f, 0f), new Vector3(0.17f, 0.16f, 0.105f), o.earTip));
            return pivot;
        }

        void Fur(Transform t) { Add(furParts, t); }
        static void Add(List<Renderer> list, Transform t) { list.Add(t.GetComponent<Renderer>()); }

        public void ApplyOutfit(Outfit o)
        {
            Paint(furParts, o.fur); Paint(bellyParts, o.belly); Paint(tipParts, o.earTip);
            Paint(innerParts, o.innerEar); Paint(scarfParts, o.scarf); Paint(stripeParts, o.scarfStripe);
        }

        static void Paint(List<Renderer> list, Color c)
        {
            var m = MaterialBank.Get(c);
            foreach (var r in list) if (r != null) r.sharedMaterial = m;
        }

        public void SetPowerVisuals(bool magnet, bool shield, bool lucky, bool bounce)
        {
            bubble.gameObject.SetActive(shield);
            whisker.gameObject.SetActive(magnet);
            clover.gameObject.SetActive(lucky);
            springs.gameObject.SetActive(bounce);
        }

        public void ResetPose()
        {
            flip = 0f; flipping = false; tumble = 0f; squash = 0f; wobble = 0f;
            scale = Vector3.one;
            pose.localRotation = Quaternion.identity;
            pose.localPosition = Vector3.zero;
            body.localScale = Vector3.one;
        }

        public void OnJump(bool super) { flipping = super; flip = 0f; squash = -0.15f; }
        public void OnLand() { squash = 0.22f; flipping = false; flip = 0f; }
        public void Wobble() { wobble = 1f; }

        /// <summary>Animates the run cycle. lateral is the sideways speed (m/s), vy the vertical speed.</summary>
        public void Run(float dt, float speed, bool grounded, bool sliding, float vy, float lateral, float time)
        {
            runPhase += dt * (7f + speed * 0.42f);
            float s = Mathf.Sin(runPhase), hop = Mathf.Abs(s);
            Vector3 targetScale = Vector3.one;
            float pitch, bodyY = 0f, earPitch, footA, footB, headPitch = 0f;

            if (sliding)
            {
                targetScale = new Vector3(1.15f, 0.55f, 1.2f);
                pitch = 14f; earPitch = -95f; footA = footB = -70f; headPitch = -10f;
            }
            else if (!grounded)
            {
                float stretch = Mathf.Clamp(vy * 0.014f, -0.08f, 0.14f);
                targetScale = new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f - stretch * 0.5f);
                pitch = Mathf.Clamp(-vy * 1.8f, -15f, 20f);
                earPitch = Mathf.Clamp(-30f - vy * 3f, -80f, 10f);
                footA = footB = 35f;
                if (flipping) { flip = Mathf.Min(360f, flip + dt * 520f); pitch += flip; }
            }
            else
            {
                bodyY = hop * 0.14f;
                pitch = 7f + Mathf.Cos(runPhase) * 4f;
                earPitch = -28f - hop * 18f;
                footA = s * 50f; footB = -s * 50f;
                headPitch = -Mathf.Cos(runPhase) * 4f;
            }

            squash = Mathf.MoveTowards(squash, 0f, dt * 1.6f);
            targetScale.y *= 1f - squash;
            targetScale.x *= 1f + squash * 0.5f;
            targetScale.z *= 1f + squash * 0.5f;
            scale = Vector3.Lerp(scale, targetScale, 1f - Mathf.Exp(-22f * dt));
            body.localScale = scale;

            wobble = Mathf.MoveTowards(wobble, 0f, dt * 2.5f);
            float roll = Mathf.Clamp(-lateral * 2.2f, -25f, 25f) + Mathf.Sin(time * 40f) * wobble * 18f;
            pose.localPosition = new Vector3(0f, bodyY, 0f);
            pose.localRotation = Quaternion.Euler(pitch, 0f, roll);
            head.localRotation = Quaternion.Euler(headPitch, 0f, 0f);

            float flop = Mathf.Sin(runPhase * 0.5f + 1f) * 6f;
            earL.localRotation = Quaternion.Euler(earPitch + flop, 0f, -10f - hop * 6f);
            earR.localRotation = Quaternion.Euler(earPitch - flop, 0f, 10f + hop * 6f);
            footL.localRotation = Quaternion.Euler(footA, 0f, 0f);
            footR.localRotation = Quaternion.Euler(footB, 0f, 0f);
            pawL.localRotation = Quaternion.Euler(-footA * 0.6f, 0f, 0f);
            pawR.localRotation = Quaternion.Euler(-footB * 0.6f, 0f, 0f);
            scarfTail.localRotation = Quaternion.Euler(-10f - Mathf.Min(speed, 30f) * 0.8f + Mathf.Sin(time * 18f) * 14f, Mathf.Sin(time * 11f) * 18f, 0f);

            Blink(dt);
            AnimatePowerVisuals(time);
        }

        /// <summary>Menu pose: breathing, glancing around and twitching ears.</summary>
        public void Idle(float dt, float time)
        {
            idleTime += dt;
            float breathe = Mathf.Sin(idleTime * 2.2f) * 0.025f;
            scale = new Vector3(1f - breathe * 0.5f, 1f + breathe, 1f - breathe * 0.5f);
            body.localScale = scale;
            pose.localPosition = Vector3.zero;
            pose.localRotation = Quaternion.identity;
            head.localRotation = Quaternion.Euler(Mathf.Sin(idleTime * 0.7f) * 5f, Mathf.Sin(idleTime * 0.45f) * 22f, Mathf.Sin(idleTime * 0.6f) * 6f);
            float twitch = Mathf.PerlinNoise(idleTime * 1.3f, 0.3f) > 0.72f ? Mathf.Sin(idleTime * 40f) * 8f : 0f;
            earL.localRotation = Quaternion.Euler(-6f + twitch, 0f, -12f);
            earR.localRotation = Quaternion.Euler(-6f, 0f, 12f + Mathf.Sin(idleTime * 1.1f) * 5f);
            footL.localRotation = footR.localRotation = Quaternion.identity;
            pawL.localRotation = Quaternion.Euler(Mathf.Sin(idleTime * 2.2f) * 8f, 0f, 0f);
            pawR.localRotation = Quaternion.Euler(Mathf.Sin(idleTime * 2.2f + 0.5f) * 8f, 0f, 0f);
            scarfTail.localRotation = Quaternion.Euler(-60f + Mathf.Sin(idleTime * 1.6f) * 6f, Mathf.Sin(idleTime) * 10f, 0f);
            Blink(dt);
            AnimatePowerVisuals(time);
        }

        /// <summary>Crash: tumble head over heels with flailing ears.</summary>
        public void Tumble(float dt)
        {
            tumble += dt * 600f;
            pose.localRotation = Quaternion.Euler(-tumble, tumble * 0.25f, Mathf.Sin(tumble * 0.05f) * 30f);
            float f = Mathf.Sin(tumble * 0.08f) * 40f;
            earL.localRotation = Quaternion.Euler(-60f + f, 0f, -30f);
            earR.localRotation = Quaternion.Euler(-60f - f, 0f, 30f);
            body.localScale = Vector3.Lerp(body.localScale, Vector3.one, dt * 10f);
            eyeL.localScale = eyeR.localScale = new Vector3(0.13f, 0.03f, 0.07f);   // squeezed shut
        }

        void Blink(float dt)
        {
            blink -= dt;
            if (blink <= 0f) { blinkTime = 0.12f; blink = Random.Range(2f, 4.5f); }
            blinkTime -= dt;
            float y = blinkTime > 0f ? 0.02f : 0.13f;
            eyeL.localScale = eyeR.localScale = new Vector3(0.1f, y, 0.07f);
        }

        void AnimatePowerVisuals(float time)
        {
            if (bubble.gameObject.activeSelf) bubble.localScale = Vector3.one * (2.1f + Mathf.Sin(time * 5f) * 0.06f);
            if (whisker.gameObject.activeSelf) { whisker.localRotation = Quaternion.Euler(0f, time * 180f, 0f); whisker.localPosition = new Vector3(0f, 1.95f + Mathf.Sin(time * 4f) * 0.06f, 0f); }
            if (clover.gameObject.activeSelf) clover.localRotation = Quaternion.Euler(0f, time * 240f, 0f);
        }
    }
}
