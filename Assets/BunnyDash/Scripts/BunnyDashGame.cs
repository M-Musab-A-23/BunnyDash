using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BunnyDash
{
    /// <summary>
    /// BUNNY DASH - a tiny endless runner. The whole game (art, sound, UI, world) is created by this one
    /// component at runtime, so the scene only needs a camera and a GameObject with this script on it.
    ///
    /// Controls: Space / Up / W / left click / tap = jump (hold = higher, tap again in the air = double jump), Down / S = dive,
    /// P or Esc = pause, M = sound on/off, F = fullscreen, F2 = demo (autopilot), F3 = FPS counter.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Bunny Dash/Bunny Dash Game")]
    public class BunnyDashGame : MonoBehaviour
    {
        [Tooltip("Lightweight render-pipeline settings used by standalone builds (no HDR, shadows or SSAO) so the " +
                 "game needs very little GPU memory. Created automatically by the Bunny Dash menu.")]
        public RenderPipelineAsset leanPipeline;

        [Tooltip("Let the bunny play by itself (the F2 key toggles this at runtime).")]
        public bool startInDemoMode;

        // ------------------------------------------------------------------ tuning (world units, 16 art pixels = 1 unit)
        const float PPU = BunnyArt.PPU;
        const float ViewHalfHeight = 4.5f;          // 9 units = 144 art pixels on screen vertically
        const float GroundY = -2.5f;                // world height of the ground surface
        const float StartSpeed = 7f, MaxSpeed = 15.5f, RampSeconds = 75f;
        const float JumpVelocity = 13.5f, GravityHold = 36f, GravityFall = 78f, GravityDive = 190f;
        const float CoyoteTime = 0.08f, JumpBufferTime = 0.13f;
        const float DoubleJumpVelocity = 12.5f;     // tap again in the air for a second boost: higher and farther
        const float CrowExtraSpeed = 2.2f;
        const float ScorePerUnit = 1.5f;
        const float DayLength = 100f;               // seconds for a full day -> night -> day cycle
        const float BunnyFromLeft = 3.4f;           // bunny distance from the left edge of the screen
        const string BestKey = "BunnyDash.Best", MuteKey = "BunnyDash.Muted";

        enum State { Title, Playing, Dying, GameOver }
        enum Kind { Obstacle, Crow, Carrot, GoldCarrot, Decor, Puff, Sparkle }

        sealed class Actor
        {
            public Kind kind;
            public GameObject go;
            public Transform tr;
            public SpriteRenderer sr;
            public SpriteDef[] frames;
            public int frame;
            public float x, y, baseY, vx, vy, age, life, animTimer, size;
            public Rect hit;                        // hitbox relative to the pivot (bottom centre of the sprite)
            public bool solid, collectible;
            public Rect WorldHit() { return new Rect(x + hit.x, y + hit.y, hit.width, hit.height); }
        }

        sealed class Strip
        {
            public SpriteRenderer[] parts;
            public float width, parallax, y, offset;
        }

        sealed class Cloud
        {
            public SpriteRenderer sr;
            public float x, y, drift, parallax;
        }

        struct Popup
        {
            public string text;
            public Vector3 pos;
            public float age;
            public Color color;
        }

        // ------------------------------------------------------------------ debug / automation hooks
        static BunnyDashGame instance;
        public static bool Autopilot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; Autopilot = false; }

        // ------------------------------------------------------------------ runtime state
        Camera cam;
        BunnyArt art;
        BunnyAudio bank;
        PixelFont font;
        AudioSource sfx, music;
        Shader spriteShader;
        readonly Dictionary<Texture, Material> materials = new Dictionary<Texture, Material>();
        Transform worldRoot, actorRoot;

        State state = State.Title;
        bool paused, muted, showFps;
        float halfWidth = 8f;
        float worldSpeed, runTime, distance, dayClock, stateTimer;
        int score, best, bonus, carrots, nextMilestone;
        bool newBest;

        // bunny
        SpriteRenderer bunnySr;
        Transform bunnyTr;
        float bunnyX, bunnyH, bunnyVy, bunnyGroundY;
        bool grounded = true, holdingJump;
        int airJumps = 1;
        float coyote, jumpBuffer, runAnim, squash = 1f, blinkTimer = 2f, dustTimer, autoHold;
        int runFrame;
        Rect bunnyHit;

        // world
        readonly List<Actor> actors = new List<Actor>();
        readonly Stack<Actor> pool = new Stack<Actor>();
        readonly List<Popup> popups = new List<Popup>();
        Strip stars, farHills, nearHills, ground;
        Cloud[] clouds;
        SpriteRenderer sky, sun, moon;
        float spawnDistance, decorDistance;

        // effects / UI
        float shake, flash, milestoneBlink, toastTimer, fpsTimer, fpsValue;
        int fpsFrames;
        string toast = "";
        Color worldTint = Color.white, actorTint = Color.white;

        static readonly Color Ink = new Color(0.16f, 0.11f, 0.2f, 1f);
        static readonly Color Gold = new Color(1f, 0.86f, 0.42f, 1f);

        // ================================================================== lifecycle
        void Awake()
        {
            instance = this;
            useGUILayout = false;

#if !UNITY_EDITOR
            // Standalone build: switch to the lean pipeline asset and pace frames with v-sync (about 60 fps).
            if (leanPipeline != null) QualitySettings.renderPipeline = leanPipeline;
            int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            QualitySettings.vSyncCount = Mathf.Clamp(Mathf.RoundToInt((hz <= 0 ? 60 : hz) / 60f), 1, 4);
            Application.targetFrameRate = -1;
#endif

            art = new BunnyArt();
            bank = new BunnyAudio();
            font = new PixelFont();

            spriteShader = Shader.Find("Sprites/Default");

            SetupCamera();
            halfWidth = ViewHalfHeight * Mathf.Max(0.5f, cam.aspect);
            SetupAudio();
            BuildWorld();

            best = PlayerPrefs.GetInt(BestKey, 0);
            muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            AudioListener.volume = muted ? 0f : 1f;
            Autopilot = Autopilot || startInDemoMode;
            dayClock = DayLength * 0.08f;

            EnterTitle();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (art != null) art.Dispose();
            if (bank != null) bank.Dispose();
            if (font != null) font.Dispose();
            foreach (var m in materials.Values) if (m != null) Destroy(m);
            materials.Clear();
        }

        void OnApplicationFocus(bool focus)
        {
#if !UNITY_EDITOR
            if (!focus && state == State.Playing && !paused) SetPaused(true);
#endif
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            if (cam.GetComponent<AudioListener>() == null && FindAnyObjectByType<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();
            cam.orthographic = true;
            cam.orthographicSize = ViewHalfHeight;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.8f, 0.95f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
        }

        void SetupAudio()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.clip = bank.Music;
            music.volume = 0.55f;
            music.spatialBlend = 0f;
        }

        void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null && sfx != null) sfx.PlayOneShot(clip, volume);
        }

        // ================================================================== world construction
        SpriteRenderer NewRenderer(string name, Sprite sprite, int order, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            SetSprite(sr, sprite);
            return sr;
        }

        /// <summary>Assigns a sprite together with a material that owns its texture. One material per texture stops
        /// URP from batching sprites that have different textures (which drew them with the wrong image).</summary>
        void SetSprite(SpriteRenderer sr, Sprite sprite)
        {
            if (sr.sprite != sprite) sr.sprite = sprite;
            if (spriteShader == null || sprite == null) return;
            Material m;
            if (!materials.TryGetValue(sprite.texture, out m))
            {
                m = new Material(spriteShader) { name = "BunnyDash_" + sprite.texture.name, hideFlags = HideFlags.DontSave };
                m.mainTexture = sprite.texture;
                materials[sprite.texture] = m;
            }
            if (sr.sharedMaterial != m) sr.sharedMaterial = m;
        }

        Strip MakeStrip(string name, SpriteDef def, float y, float parallax, int order)
        {
            var s = new Strip { width = def.width / PPU, parallax = parallax, y = y };
            int count = Mathf.CeilToInt(ViewHalfHeight * 2f * 4f / s.width) + 2;     // enough for a 4:1 window
            var holder = new GameObject(name).transform;
            holder.SetParent(worldRoot, false);
            s.parts = new SpriteRenderer[count];
            for (int i = 0; i < count; i++) s.parts[i] = NewRenderer(name + " " + i, def.sprite, order, holder);
            return s;
        }

        void BuildWorld()
        {
            worldRoot = new GameObject("World").transform;
            worldRoot.SetParent(transform, false);
            actorRoot = new GameObject("Actors").transform;
            actorRoot.SetParent(worldRoot, false);

            sky = NewRenderer("Sky", art.Sky.sprite, -100, worldRoot);
            stars = MakeStrip("Stars", art.Stars, 0.2f, 0.02f, -95);
            sun = NewRenderer("Sun", art.Sun.sprite, -90, worldRoot);
            moon = NewRenderer("Moon", art.Moon.sprite, -90, worldRoot);

            clouds = new Cloud[5];
            var cloudRoot = new GameObject("Clouds").transform;
            cloudRoot.SetParent(worldRoot, false);
            for (int i = 0; i < clouds.Length; i++)
            {
                var c = new Cloud
                {
                    sr = NewRenderer("Cloud " + i, art.Clouds[i % art.Clouds.Length].sprite, -80, cloudRoot),
                    x = Mathf.Lerp(-10f, 10f, (i + Random.value * 0.6f) / clouds.Length),
                    y = Random.Range(0.7f, 3.7f),
                    drift = Random.Range(0.15f, 0.4f),
                    parallax = Random.Range(0.05f, 0.12f)
                };
                clouds[i] = c;
            }

            farHills = MakeStrip("Far Hills", art.FarHills, GroundY + 5f / PPU, 0.18f, -70);
            nearHills = MakeStrip("Near Hills", art.NearHills, GroundY - 2f / PPU, 0.42f, -60);
            ground = MakeStrip("Ground", art.Ground, GroundY, 1f, -50);

            bunnySr = NewRenderer("Bunny", art.BunnyIdle[0].sprite, 20, worldRoot);
            bunnyTr = bunnySr.transform;
            var d = art.BunnyRun[0];
            float half = d.width * 0.5f;
            bunnyGroundY = GroundY - (d.opaque.yMin + 1) / PPU;              // feet sink 1px into the grass
            // forgiving hitbox: body + head, not the ears or the fluffy tail
            bunnyHit = Rect.MinMaxRect((d.opaque.xMin + 4 - half) / PPU, (d.opaque.yMin + 1) / PPU,
                                       (d.opaque.xMax - 2 - half) / PPU, (d.opaque.yMin + 10) / PPU);
        }

        // ================================================================== state changes
        void ResetRun()
        {
            for (int i = actors.Count - 1; i >= 0; i--)
                if (actors[i].kind != Kind.Decor) Release(i);
            popups.Clear();
            runTime = 0f; distance = 0f; score = 0; bonus = 0; carrots = 0; nextMilestone = 100; newBest = false;
            bunnyH = 0f; bunnyVy = 0f; grounded = true; holdingJump = false; jumpBuffer = 0f; coyote = 0f; autoHold = 0f; airJumps = 1;
            squash = 1f; shake = 0f; flash = 0f; milestoneBlink = 0f;
            spawnDistance = halfWidth + 9f;
            decorDistance = 0f;
        }

        void EnterTitle()
        {
            ResetRun();
            state = State.Title;
            stateTimer = 0f;
            worldSpeed = 0f;
            // a few flowers so the title screen isn't bare
            for (float x = -halfWidth + 1f; x < halfWidth; x += Random.Range(1.2f, 3f)) SpawnDecor(x);
            if (!music.isPlaying) music.Play();
        }

        void StartRun()
        {
            ResetRun();
            state = State.Playing;
            stateTimer = 0f;
            worldSpeed = 0f;
            Play(bank.Start, 0.8f);
            if (!music.isPlaying) music.Play();
        }

        void Die()
        {
            state = State.Dying;
            stateTimer = 0f;
            bunnyVy = 8.5f;
            grounded = false;
            holdingJump = false;
            shake = 0.35f;
            flash = 0.85f;
            Play(bank.Hit);
            music.Stop();
            if (score > best)
            {
                best = score;
                newBest = true;
                PlayerPrefs.SetInt(BestKey, best);
                PlayerPrefs.Save();
            }
        }

        void SetPaused(bool p)
        {
            paused = p;
            AudioListener.pause = p;
        }

        // ================================================================== main loop
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            halfWidth = ViewHalfHeight * Mathf.Max(0.5f, cam.aspect);

            HandleGlobalKeys();
            UpdateFps();
            if (paused)
            {
                PlaceBunny();
                return;
            }

            stateTimer += dt;
            switch (state)
            {
                case State.Title: UpdateTitle(dt); break;
                case State.Playing: UpdatePlaying(dt); break;
                case State.Dying: UpdateDying(dt); break;
                case State.GameOver: UpdateGameOver(); break;
            }

            float dx = worldSpeed * dt;
            UpdateActors(dt, dx);
            UpdateScenery(dt, dx);
            UpdateBunnyVisual(dt);
            UpdateEffects(dt);
        }

        void HandleGlobalKeys()
        {
            if (BunnyInput.MutePressed)
            {
                muted = !muted;
                AudioListener.volume = muted ? 0f : 1f;
                PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
                ShowToast(muted ? "SOUND OFF" : "SOUND ON");
            }
            if (BunnyInput.FpsPressed) showFps = !showFps;
            if (BunnyInput.DemoPressed)
            {
                Autopilot = !Autopilot;
                ShowToast(Autopilot ? "DEMO MODE ON" : "DEMO MODE OFF");
            }
            if (BunnyInput.PausePressed && state == State.Playing) SetPaused(!paused);
#if !UNITY_EDITOR && !UNITY_WEBGL
            if (BunnyInput.FullscreenPressed) Screen.fullScreen = !Screen.fullScreen;
            if (BunnyInput.QuitPressed && (paused || state != State.Playing)) Application.Quit();
#endif
        }

        void UpdateTitle(float dt)
        {
            dayClock += dt;
            if (stateTimer > 0.25f && BunnyInput.ConfirmPressed) StartRun();
            else if (Autopilot && stateTimer > 1.5f) StartRun();
        }

        void UpdatePlaying(float dt)
        {
            runTime += dt;
            dayClock += dt;
            float target = Mathf.Lerp(StartSpeed, MaxSpeed, 1f - Mathf.Exp(-runTime / RampSeconds));
            worldSpeed = Mathf.MoveTowards(worldSpeed, target, 14f * dt);
            distance += worldSpeed * dt;

            UpdateBunnyPhysics(dt);
            UpdateSpawner(worldSpeed * dt);
            CheckCollisions();
            if (state != State.Playing) return;

            score = Mathf.FloorToInt(distance * ScorePerUnit) + bonus;
            if (score >= nextMilestone)
            {
                nextMilestone += 100;
                milestoneBlink = 1f;
                Play(bank.Milestone, 0.8f);
            }

            if (grounded)
            {
                dustTimer -= dt;
                if (dustTimer <= 0f)
                {
                    dustTimer = Random.Range(0.18f, 0.32f);
                    SpawnPuff(bunnyX - 0.3f, bunnyGroundY + 0.1f, 0.6f);
                }
            }
        }

        void UpdateDying(float dt)
        {
            worldSpeed = Mathf.MoveTowards(worldSpeed, 0f, 40f * dt);
            if (!grounded)
            {
                bunnyVy -= GravityFall * dt;
                bunnyH += bunnyVy * dt;
                if (bunnyH <= 0f) { bunnyH = 0f; bunnyVy = 0f; grounded = true; SpawnPuff(bunnyX, bunnyGroundY + 0.1f, 1f); }
            }
            if (stateTimer > 0.9f)
            {
                state = State.GameOver;
                stateTimer = 0f;
                Play(bank.GameOver, 0.9f);
            }
        }

        void UpdateGameOver()
        {
            worldSpeed = 0f;
            if (stateTimer > 0.45f && BunnyInput.ConfirmPressed) StartRun();
            else if (Autopilot && stateTimer > 2.5f) StartRun();
        }

        // ================================================================== bunny
        void UpdateBunnyPhysics(float dt)
        {
            bool pressed, held, dive = false;
            if (Autopilot) AutopilotInput(dt, out pressed, out held);
            else
            {
                pressed = BunnyInput.JumpPressed;
                held = BunnyInput.JumpHeld;
                dive = BunnyInput.DiveHeld;
            }

            jumpBuffer = pressed ? JumpBufferTime : jumpBuffer - dt;
            coyote = grounded ? CoyoteTime : coyote - dt;

            if (jumpBuffer > 0f && coyote > 0f)
            {
                bunnyVy = JumpVelocity;
                grounded = false;
                holdingJump = true;
                jumpBuffer = 0f;
                coyote = 0f;
                airJumps = 1;
                squash = 1.22f;
                Play(bank.Jump, 0.8f);
                SpawnPuff(bunnyX - 0.2f, bunnyGroundY + 0.1f, 0.9f);
            }
            else if (pressed && !grounded && airJumps > 0)
            {
                // double jump: a second tap in the air gives a fresh boost (hold it to go even higher)
                airJumps--;
                bunnyVy = DoubleJumpVelocity;
                holdingJump = true;
                jumpBuffer = 0f;
                squash = 1.18f;
                Play(bank.DoubleJump, 0.8f);
                SpawnPuff(bunnyX - 0.15f, bunnyGroundY + bunnyH + 0.05f, 0.8f);
                SpawnPuff(bunnyX + 0.25f, bunnyGroundY + bunnyH + 0.05f, 0.7f);
            }
            if (!held) holdingJump = false;

            if (!grounded)
            {
                float g = (bunnyVy > 0f && holdingJump) ? GravityHold : GravityFall;
                if (dive) g = GravityDive;
                bunnyVy -= g * dt;
                bunnyH += bunnyVy * dt;
                if (bunnyH <= 0f)
                {
                    bunnyH = 0f;
                    bunnyVy = 0f;
                    grounded = true;
                    airJumps = 1;
                    squash = 0.78f;
                    Play(bank.Land, 0.6f);
                    SpawnPuff(bunnyX - 0.35f, bunnyGroundY + 0.1f, 1f);
                    SpawnPuff(bunnyX + 0.35f, bunnyGroundY + 0.1f, 0.8f);
                }
            }
        }

        void UpdateBunnyVisual(float dt)
        {
            SpriteDef frame;
            if (state == State.Title)
            {
                blinkTimer -= dt;
                if (blinkTimer < -0.14f) blinkTimer = Random.Range(1.8f, 4f);
                frame = art.BunnyIdle[blinkTimer < 0f ? 1 : 0];
            }
            else if (state == State.Dying || state == State.GameOver) frame = art.BunnyDead;
            else if (!grounded) frame = bunnyVy > 1.5f ? art.BunnyJump : art.BunnyFall;
            else
            {
                runAnim += dt;
                float frameTime = Mathf.Clamp(0.85f / Mathf.Max(1f, worldSpeed), 0.055f, 0.12f);
                if (runAnim >= frameTime) { runAnim = 0f; runFrame ^= 1; }
                frame = art.BunnyRun[runFrame];
            }
            SetSprite(bunnySr, frame.sprite);
            bunnySr.color = actorTint;
            squash = Mathf.MoveTowards(squash, 1f, dt * 3.5f);
            PlaceBunny();
        }

        void PlaceBunny()
        {
            bunnyX = -halfWidth + BunnyFromLeft;
            bunnyTr.localPosition = new Vector3(bunnyX, bunnyGroundY + bunnyH, 0f);
            bunnyTr.localScale = new Vector3(2f - squash, squash, 1f);
        }

        Rect BunnyWorldHit(float h)
        {
            return new Rect(bunnyX + bunnyHit.x, bunnyGroundY + h + bunnyHit.y, bunnyHit.width, bunnyHit.height);
        }

        // ================================================================== autopilot (demo mode + automated testing)
        static readonly float[] AutoHolds = { 0f, 0.06f, 0.12f, 0.2f, 0.32f };

        void AutopilotInput(float dt, out bool pressed, out bool held)
        {
            pressed = false;
            held = autoHold > 0f;
            if (held) { autoHold -= dt; return; }
            if (!grounded) return;
            if (SimulateSafe(-1f, 0f, 0.3f)) return;                                   // nothing to jump over yet
            foreach (float h in AutoHolds) if (SimulateSafe(dt * 1.5f, h, 1.4f)) return; // a slightly later jump still works: wait
            foreach (float h in AutoHolds)
                if (SimulateSafe(0f, h, 1.4f)) { pressed = true; held = true; autoHold = h; return; }
            pressed = true; held = true; autoHold = 0.32f;                               // no clean option: best effort
        }

        /// <summary>Simulates the bunny (jumping after <paramref name="delay"/> s, or never if negative) and reports whether it survives.</summary>
        bool SimulateSafe(float delay, float hold, float horizon)
        {
            const float step = 1f / 120f;
            float h = bunnyH, vy = bunnyVy, jumpT = 0f, landT = -1f;
            bool air = !grounded, jumped = false;
            float speed = Mathf.Max(worldSpeed, 1f);
            for (float t = 0f; t <= horizon; t += step)
            {
                if (delay >= 0f && !jumped && !air && t >= delay)
                {
                    vy = JumpVelocity; air = true; jumped = true; jumpT = t;
                }
                if (air)
                {
                    bool holding = jumped && (t - jumpT) < hold;
                    float g = (vy > 0f && holding) ? GravityHold : GravityFall;
                    vy -= g * step;
                    h += vy * step;
                    if (h <= 0f) { h = 0f; vy = 0f; air = false; if (jumped) landT = t; }
                }
                if (CollidesAt(t, h, speed)) return false;
                if (landT >= 0f && t > landT + 0.08f) return true;
            }
            return true;
        }

        bool CollidesAt(float t, float h, float speed)
        {
            Rect b = BunnyWorldHit(h);
            for (int i = 0; i < actors.Count; i++)
            {
                var a = actors[i];
                if (!a.solid) continue;
                float ax = a.x - (speed + (a.kind == Kind.Crow ? CrowExtraSpeed : 0f)) * t;
                var r = new Rect(ax + a.hit.x - 0.06f, a.y + a.hit.y, a.hit.width + 0.12f, a.hit.height + 0.08f);
                if (b.Overlaps(r)) return true;
            }
            return false;
        }

        // ================================================================== spawning
        Actor GetActor(Kind kind, SpriteDef def, int order)
        {
            Actor a;
            if (pool.Count > 0) a = pool.Pop();
            else
            {
                a = new Actor();
                a.sr = NewRenderer("Actor", def.sprite, order, actorRoot);
                a.go = a.sr.gameObject;
                a.tr = a.go.transform;
            }
            a.kind = kind;
            a.frames = null;
            a.frame = 0;
            SetSprite(a.sr, def.sprite);
            a.sr.sortingOrder = order;
            a.sr.color = actorTint;
            a.tr.localScale = Vector3.one;
            a.x = a.y = a.baseY = a.vx = a.vy = a.age = a.animTimer = 0f;
            a.life = 0f;
            a.size = 1f;
            a.solid = a.collectible = false;
            a.hit = new Rect();
            a.go.name = kind.ToString();
            a.go.SetActive(true);
            actors.Add(a);
            return a;
        }

        void Release(int index)
        {
            var a = actors[index];
            actors.RemoveAt(index);
            a.go.SetActive(false);
            pool.Push(a);
        }

        static Rect HitFromOpaque(SpriteDef d, float shrinkX, float shrinkTop, float shrinkBottom)
        {
            float half = d.width * 0.5f;
            return Rect.MinMaxRect((d.opaque.xMin + shrinkX - half) / PPU, (d.opaque.yMin + shrinkBottom) / PPU,
                                   (d.opaque.xMax - shrinkX - half) / PPU, (d.opaque.yMax - shrinkTop) / PPU);
        }

        /// <summary>Places a ground obstacle whose visible left edge is at <paramref name="left"/>. Returns its right edge.</summary>
        float SpawnObstacle(SpriteDef def, float left)
        {
            var a = GetActor(Kind.Obstacle, def, 0);
            float half = def.width * 0.5f;
            a.x = left - (def.opaque.xMin - half) / PPU;
            a.y = GroundY - (def.opaque.yMin + 1) / PPU;
            a.hit = HitFromOpaque(def, 2f, 2f, 0f);
            a.solid = true;
            return a.x + (def.opaque.xMax - half) / PPU;
        }

        float SpawnCrow(float left, bool high)
        {
            var def = art.Crow[0];
            var a = GetActor(Kind.Crow, def, 2);
            a.frames = art.Crow;
            a.hit = HitFromOpaque(def, 3f, 3f, 2f);
            float altitude = high ? 1.3f : 0.32f;                    // height of the hitbox bottom above the ground
            a.x = left - (def.opaque.xMin - def.width * 0.5f) / PPU;
            a.baseY = a.y = GroundY + altitude - a.hit.yMin;
            a.vx = CrowExtraSpeed;
            a.solid = true;
            return a.x + (def.opaque.xMax - def.width * 0.5f) / PPU;
        }

        void SpawnCarrot(float x, float heightAboveGround, bool gold)
        {
            var def = gold ? art.GoldCarrot : art.Carrot;
            var a = GetActor(gold ? Kind.GoldCarrot : Kind.Carrot, def, 5);
            a.x = x;
            a.baseY = a.y = GroundY + heightAboveGround;
            var h = HitFromOpaque(def, 0f, 0f, 0f);
            a.hit = new Rect(h.x - 0.12f, h.y - 0.12f, h.width + 0.24f, h.height + 0.24f);     // generous pickup box
            a.collectible = true;
            a.age = Random.value * 6f;
        }

        void SpawnDecor(float x)
        {
            float r = Random.value;
            var def = r < 0.55f ? art.GrassTuft : (r < 0.8f ? art.FlowerRed : art.FlowerYellow);
            var a = GetActor(Kind.Decor, def, -45);
            a.x = x;
            a.y = GroundY - (def.opaque.yMin + 2) / PPU;
        }

        void SpawnPuff(float x, float y, float size)
        {
            var a = GetActor(Kind.Puff, art.Puff, 15);
            a.x = x; a.y = y;
            a.vx = Random.Range(-0.6f, 0.2f);
            a.vy = Random.Range(0.3f, 0.9f);
            a.life = Random.Range(0.3f, 0.45f);
            a.size = size * Random.Range(0.7f, 1.2f);
        }

        void SpawnSparkles(float x, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var a = GetActor(Kind.Sparkle, art.Sparkle, 16);
                float ang = Random.value * Mathf.PI * 2f;
                a.x = x; a.y = y;
                a.vx = Mathf.Cos(ang) * Random.Range(1f, 2.6f);
                a.vy = Mathf.Sin(ang) * Random.Range(1f, 2.6f) + 1f;
                a.life = Random.Range(0.35f, 0.6f);
                a.size = Random.Range(0.6f, 1.1f);
            }
        }

        void UpdateSpawner(float dx)
        {
            spawnDistance -= dx;
            if (spawnDistance <= 0f)
            {
                float x = halfWidth + 2f + spawnDistance;
                float length = SpawnPattern(x);
                spawnDistance += length + NextGap();
            }
            decorDistance -= dx;
            if (decorDistance <= 0f)
            {
                SpawnDecor(halfWidth + 1f);
                decorDistance = Random.Range(0.7f, 2.8f);
            }
        }

        float NextGap()
        {
            float speed = Mathf.Max(worldSpeed, StartSpeed);
            float difficulty = Mathf.Clamp01(runTime / 90f);
            float minGap = speed * (0.64f + 0.24f) + 1.2f;          // a full jump plus reaction time
            return minGap + speed * Random.Range(0.1f, Mathf.Lerp(1.4f, 0.55f, difficulty));
        }

        /// <summary>Spawns one obstacle pattern starting at <paramref name="x"/> and returns its length.</summary>
        float SpawnPattern(float x)
        {
            float t = runTime;
            float[] w =
            {
                3f,                          // 0 rock
                t > 4f ? 2f : 0f,            // 1 log
                t > 8f ? 2f : 0f,            // 2 stump
                t > 12f ? 1.6f : 0f,         // 3 bush
                t > 16f ? 1.4f : 0f,         // 4 boulder
                t > 22f ? 1.3f : 0f,         // 5 mushroom
                t > 28f ? 1.2f : 0f,         // 6 double rocks
                t > 32f ? 1.1f : 0f,         // 7 low crow
                t > 38f ? 1.0f : 0f,         // 8 high crow
            };
            float total = 0f;
            foreach (var v in w) total += v;
            float pick = Random.value * total;
            int choice = 0;
            for (; choice < w.Length - 1; choice++)
            {
                if (pick < w[choice]) break;
                pick -= w[choice];
            }

            float right;
            SpriteDef def = null;
            switch (choice)
            {
                case 1: def = art.Log; break;
                case 2: def = art.Stump; break;
                case 3: def = art.Bush; break;
                case 4: def = art.Boulder; break;
                case 5: def = art.Mushroom; break;
            }

            if (choice == 6)
            {
                float r1 = SpawnObstacle(art.Rock, x);
                right = SpawnObstacle(art.Rock, r1 + Random.Range(0.35f, 0.9f));
            }
            else if (choice == 7 || choice == 8)
            {
                right = SpawnCrow(x, choice == 8);
                if (choice == 8 && Random.value < 0.5f)
                    for (int i = 0; i < 3; i++) SpawnCarrot(x + 0.5f + i * 0.9f, 0.3f, false);   // run under it!
                return right - x;
            }
            else right = SpawnObstacle(def ?? art.Rock, x);

            // carrots: an arc over the obstacle, or a row in the gap after it
            float roll = Random.value;
            if (roll < 0.45f)
            {
                float cx = (x + right) * 0.5f;
                float[] dxs = { -1.5f, -0.75f, 0f, 0.75f, 1.5f };
                float[] hs = { 1.05f, 1.7f, 2.0f, 1.7f, 1.05f };
                int goldIndex = Random.value < 0.08f ? 2 : -1;
                for (int i = 0; i < dxs.Length; i++) SpawnCarrot(cx + dxs[i], hs[i], i == goldIndex);
            }
            else if (roll < 0.75f)
            {
                int n = Random.Range(3, 6);
                float start = right + Mathf.Max(worldSpeed, StartSpeed) * 0.45f + 1.5f;
                for (int i = 0; i < n; i++) SpawnCarrot(start + i * 0.85f, 0.3f, false);
            }
            return right - x;
        }

        // ================================================================== per-frame updates
        void UpdateActors(float dt, float dx)
        {
            for (int i = actors.Count - 1; i >= 0; i--)
            {
                var a = actors[i];
                a.age += dt;
                switch (a.kind)
                {
                    case Kind.Crow:
                        a.x -= dx + a.vx * dt;
                        a.y = a.baseY + Mathf.Sin(a.age * 5f) * 0.12f;
                        a.animTimer += dt;
                        if (a.animTimer > 0.14f) { a.animTimer = 0f; a.frame ^= 1; SetSprite(a.sr, a.frames[a.frame].sprite); }
                        a.sr.color = actorTint;
                        break;
                    case Kind.Carrot:
                    case Kind.GoldCarrot:
                        a.x -= dx;
                        a.y = a.baseY + Mathf.Sin(a.age * 4f) * 0.07f;
                        a.sr.color = actorTint;
                        break;
                    case Kind.Puff:
                    case Kind.Sparkle:
                    {
                        a.x += a.vx * dt - dx * (a.kind == Kind.Puff ? 0.9f : 0.5f);
                        a.y += a.vy * dt;
                        a.vy -= (a.kind == Kind.Sparkle ? 5f : 0f) * dt;
                        float k = Mathf.Clamp01(a.age / a.life);
                        float s = a.size * (a.kind == Kind.Puff ? Mathf.Lerp(0.6f, 1.3f, k) : (1f - k * 0.5f));
                        a.tr.localScale = new Vector3(s, s, 1f);
                        var c = actorTint;
                        c.a = 1f - k * k;
                        a.sr.color = c;
                        if (a.age >= a.life) { Release(i); continue; }
                        break;
                    }
                    default:
                        a.x -= dx;
                        a.sr.color = actorTint;
                        break;
                }
                if (a.x < -halfWidth - 4f) { Release(i); continue; }
                a.tr.localPosition = new Vector3(a.x, a.y, 0f);
            }
        }

        void CheckCollisions()
        {
            Rect b = BunnyWorldHit(bunnyH);
            for (int i = actors.Count - 1; i >= 0; i--)
            {
                var a = actors[i];
                if (!a.solid && !a.collectible) continue;
                if (!b.Overlaps(a.WorldHit())) continue;
                if (a.collectible)
                {
                    bool gold = a.kind == Kind.GoldCarrot;
                    int points = gold ? 50 : 10;
                    bonus += points;
                    carrots++;
                    Play(gold ? bank.Gold : bank.Carrot, 0.8f);
                    SpawnSparkles(a.x, a.y + 0.45f, gold ? 7 : 3);
                    popups.Add(new Popup { text = "+" + points, pos = new Vector3(a.x, a.y + 1f, 0f), color = gold ? Gold : Color.white });
                    Release(i);
                    continue;
                }
                Die();
                return;
            }
        }

        static float Smooth(float t) { return t * t * (3f - 2f * t); }

        static Color Rgb(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }

        //                                                   day         day         sunset      night       night       dawn        day
        static readonly float[] KeyTime = { 0f, 0.42f, 0.52f, 0.6f, 0.88f, 0.96f, 1f };
        static readonly Color[] KeyTop = { Rgb(82, 176, 238), Rgb(82, 176, 238), Rgb(74, 84, 164), Rgb(14, 18, 46), Rgb(14, 18, 46), Rgb(100, 120, 196), Rgb(82, 176, 238) };
        static readonly Color[] KeyBottom = { Rgb(196, 234, 250), Rgb(196, 234, 250), Rgb(250, 168, 112), Rgb(40, 54, 104), Rgb(40, 54, 104), Rgb(250, 196, 164), Rgb(196, 234, 250) };
        static readonly Color[] KeyTint = { Color.white, Color.white, new Color(1f, 0.84f, 0.76f), new Color(0.5f, 0.56f, 0.8f), new Color(0.5f, 0.56f, 0.8f), new Color(0.92f, 0.84f, 0.88f), Color.white };
        static readonly float[] KeyStars = { 0f, 0f, 0.15f, 1f, 1f, 0.15f, 0f };

        void UpdateScenery(float dt, float dx)
        {
            // ---- time of day
            float p = Mathf.Repeat(dayClock / DayLength, 1f);
            int k = 0;
            while (k < KeyTime.Length - 2 && p > KeyTime[k + 1]) k++;
            float f = Smooth(Mathf.InverseLerp(KeyTime[k], KeyTime[k + 1], p));
            Color top = Color.Lerp(KeyTop[k], KeyTop[k + 1], f);
            Color bottom = Color.Lerp(KeyBottom[k], KeyBottom[k + 1], f);
            worldTint = Color.Lerp(KeyTint[k], KeyTint[k + 1], f);
            actorTint = Color.Lerp(Color.white, worldTint, 0.55f);
            float starAlpha = Mathf.Lerp(KeyStars[k], KeyStars[k + 1], f);

            art.PaintSky(top, bottom);
            cam.backgroundColor = bottom;
            sky.transform.localPosition = new Vector3(0f, 0f, 0f);
            sky.transform.localScale = new Vector3((halfWidth * 2f + 1f) * PPU, (ViewHalfHeight * 2f + 0.5f) * PPU / BunnyArt.SkyTexHeight, 1f);

            // ---- sun and moon arcs
            float sunT = p / 0.58f;
            sun.enabled = sunT <= 1f;
            if (sun.enabled)
            {
                sun.transform.localPosition = new Vector3(Mathf.Lerp(-halfWidth * 0.85f, halfWidth * 0.85f, sunT), GroundY + 1.2f + 4.4f * Mathf.Sin(Mathf.PI * sunT), 0f);
                float low = Mathf.Clamp01((Mathf.Abs(sunT - 0.5f) * 2f - 0.55f) / 0.45f);
                sun.color = Color.Lerp(Color.white, new Color(1f, 0.66f, 0.5f), low);
            }
            float mp = p < 0.1f ? p + 1f : p;
            float moonT = (mp - 0.55f) / 0.5f;
            moon.enabled = moonT >= 0f && moonT <= 1f;
            if (moon.enabled)
                moon.transform.localPosition = new Vector3(Mathf.Lerp(-halfWidth * 0.8f, halfWidth * 0.8f, moonT), GroundY + 1.4f + 4.2f * Mathf.Sin(Mathf.PI * moonT), 0f);

            // ---- clouds
            Color cloudTint = Color.Lerp(Color.Lerp(Color.white, worldTint, 0.85f), bottom, 0.18f);
            for (int i = 0; i < clouds.Length; i++)
            {
                var c = clouds[i];
                c.x -= c.drift * dt + dx * c.parallax;
                if (c.x < -halfWidth - 4f)
                {
                    c.x = halfWidth + Random.Range(1f, 6f);
                    c.y = Random.Range(0.7f, 3.7f);
                    SetSprite(c.sr, art.Clouds[Random.Range(0, art.Clouds.Length)].sprite);
                }
                c.sr.transform.localPosition = new Vector3(c.x, c.y, 0f);
                c.sr.color = cloudTint;
            }

            // ---- parallax strips
            var starColor = Color.white;
            starColor.a = starAlpha;
            ScrollStrip(stars, dx + dt * 0.05f, starColor);
            ScrollStrip(farHills, dx, Color.Lerp(worldTint, bottom, 0.22f));
            ScrollStrip(nearHills, dx, Color.Lerp(worldTint, bottom, 0.08f));
            ScrollStrip(ground, dx, worldTint);
        }

        void ScrollStrip(Strip s, float dx, Color tint)
        {
            s.offset = Mathf.Repeat(s.offset + dx * s.parallax, s.width);
            float left = -halfWidth - s.offset;
            for (int i = 0; i < s.parts.Length; i++)
            {
                var sr = s.parts[i];
                sr.transform.localPosition = new Vector3(left + i * s.width, s.y, 0f);
                sr.color = tint;
                sr.enabled = tint.a > 0.01f;
            }
        }

        void UpdateEffects(float dt)
        {
            shake = Mathf.Max(0f, shake - dt);
            flash = Mathf.Max(0f, flash - dt * 2.5f);
            milestoneBlink = Mathf.Max(0f, milestoneBlink - dt);
            toastTimer = Mathf.Max(0f, toastTimer - dt);
            Vector2 o = shake > 0f ? Random.insideUnitCircle * shake * 0.4f : Vector2.zero;
            cam.transform.position = new Vector3(o.x, o.y, -10f);
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var pp = popups[i];
                pp.age += dt;
                pp.pos.y += dt * 1.2f;
                if (pp.age > 0.8f) popups.RemoveAt(i);
                else popups[i] = pp;
            }
        }

        void UpdateFps()
        {
            fpsFrames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.5f)
            {
                fpsValue = fpsFrames / fpsTimer;
                fpsFrames = 0;
                fpsTimer = 0f;
            }
        }

        void ShowToast(string text)
        {
            toast = text;
            toastTimer = 1.4f;
        }

        // ================================================================== HUD (IMGUI + pixel font)
        float UiScale() { return Mathf.Max(1f, Mathf.Round(Screen.height / 200f)); }

        float Fit(string text, float scale)
        {
            float max = Screen.width - 16f;
            while (scale > 1f && font.Measure(text, scale) > max) scale -= 1f;
            return scale;
        }

        void Center(string text, float y, float scale, Color color, bool outline = false)
        {
            font.DrawCentered(text, Screen.width * 0.5f, y, Fit(text, scale), color, Ink, outline);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || font == null || art == null) return;
            float s = UiScale();
            float pad = s * 4f;
            float big = s * 2f;
            bool blinkOn = Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f;

            // popups (world-space "+10")
            foreach (var pp in popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(pp.pos);
                var c = pp.color;
                c.a = 1f - pp.age / 0.8f;
                var ink = Ink;
                ink.a = c.a;
                font.DrawCentered(pp.text, sp.x, Screen.height - sp.y, s, c, ink);
            }

            if (state != State.Title)
            {
                string sc = score.ToString("00000");
                string hi = "HI " + best.ToString("00000");
                float scoreX = Screen.width - pad - font.Measure(sc, s);
                bool hideScore = milestoneBlink > 0f && Mathf.Repeat(milestoneBlink * 6f, 1f) < 0.5f;
                if (!hideScore) font.DrawShadowed(sc, scoreX, pad, s, Color.white, Ink);
                font.DrawShadowed(hi, scoreX - s * 10f - font.Measure(hi, s), pad, s, Gold, Ink);

                float icon = Mathf.Max(1f, Mathf.Round(s * 0.5f));
                var tex = art.Carrot.texture;
                GUI.DrawTexture(new Rect(pad, pad - icon * 3f, tex.width * icon, tex.height * icon), tex);
                font.DrawShadowed("X" + carrots, pad + tex.width * icon + s * 2f, pad, s, Color.white, Ink);
            }

            switch (state)
            {
                case State.Title:
                {
                    float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 2.2f) * s * 1.5f);
                    float y = Screen.height * 0.13f + bob;
                    Center("BUNNY DASH", y + big, big, new Color(0.98f, 0.55f, 0.68f), true);   // pink drop shadow
                    Center("BUNNY DASH", y, big, Color.white, true);
                    y += font.LineHeight(big) + s * 7f;
                    if (best > 0) Center("BEST " + best.ToString("00000"), y, s, Gold);
                    if (blinkOn) Center("PRESS SPACE OR CLICK TO START", Screen.height * 0.5f, s, Color.white);
                    const string help1 = "SPACE / CLICK: JUMP   AGAIN IN THE AIR: DOUBLE JUMP";
                    const string help2 = "HOLD = HIGHER   DOWN: DIVE   P: PAUSE   M: SOUND";
                    float hs = Mathf.Min(Fit(help1, s), Fit(help2, s));        // same size for both lines
                    float by = Screen.height - pad - font.LineHeight(hs) * 2f - hs * 4f;
                    Center(help1, by, hs, new Color(0.95f, 0.95f, 1f));
                    Center(help2, by + font.LineHeight(hs) + hs * 4f, hs, new Color(0.95f, 0.95f, 1f));
                    break;
                }
                case State.GameOver:
                {
                    float y = Screen.height * 0.2f;
                    Center("GAME OVER", y, big, new Color(1f, 0.5f, 0.55f), true);
                    y += font.LineHeight(big) + s * 8f;
                    Center("SCORE " + score + "    CARROTS " + carrots, y, s, Color.white);
                    y += font.LineHeight(s) + s * 5f;
                    if (newBest) { if (blinkOn) Center("NEW BEST!", y, s, Gold); }
                    else Center("BEST " + best, y, s, Gold);
                    if (stateTimer > 0.45f && blinkOn) Center("PRESS SPACE OR CLICK TO PLAY AGAIN", Screen.height * 0.56f, s, Color.white);
                    break;
                }
            }

            if (paused)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.45f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                Center("PAUSED", Screen.height * 0.35f, big, Color.white, true);
                Center(Application.isEditor ? "PRESS P TO RESUME" : "P: RESUME    Q: QUIT", Screen.height * 0.35f + font.LineHeight(big) + s * 8f, s, Color.white);
            }

            if (flash > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, flash * 0.7f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            if (toastTimer > 0f) Center(toast, Screen.height * 0.42f, s, Color.white);
            if (Autopilot && state != State.Title) font.DrawShadowed("DEMO - F2 TO STOP", pad, Screen.height - pad - font.LineHeight(s), s, Gold, Ink);
            if (showFps) font.DrawShadowed(Mathf.RoundToInt(fpsValue) + " FPS", pad, pad + font.LineHeight(s) + s * 6f, s, Color.white, Ink);
        }

        // ================================================================== debug hooks (used for automated play-testing from the editor)
        public static string DebugStatus()
        {
            var g = instance;
            if (g == null) return "no BunnyDashGame running";
            return "state=" + g.state + " paused=" + g.paused + " score=" + g.score + " best=" + g.best + " carrots=" + g.carrots +
                   " speed=" + g.worldSpeed.ToString("F1") + " runTime=" + g.runTime.ToString("F1") + " actors=" + g.actors.Count +
                   " pool=" + g.pool.Count + " autopilot=" + Autopilot + " fps=" + g.fpsValue.ToString("F0") +
                   " screen=" + Screen.width + "x" + Screen.height + " dayPhase=" + Mathf.Repeat(g.dayClock / DayLength, 1f).ToString("F2");
        }

        public static string DebugAutopilot(string on) { Autopilot = on != "0"; return "autopilot=" + Autopilot; }

        public static string DebugStart()
        {
            if (instance == null) return "no game";
            instance.StartRun();
            return "started";
        }

        public static string DebugDayPhase(string phase)
        {
            if (instance == null) return "no game";
            instance.dayClock = float.Parse(phase, System.Globalization.CultureInfo.InvariantCulture) * DayLength;
            return "dayPhase=" + phase;
        }

        public static string DebugCapture(string path)
        {
            ScreenCapture.CaptureScreenshot(path);
            return "capturing " + path;
        }
    }
}
