using System;
using System.IO;
using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// BUNNY DASH - a 3D endless lane runner. Pip the bunny hops down a three-lane track through four themed
    /// sections, dodging fences, gates, runaway carts and walls, collecting carrots (the currency for the
    /// Carrot Patch shop) and power-ups. Everything (bunny, world, UI and sound) is built by code at startup,
    /// so the scene only needs a camera, a sun and a GameObject with this component.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Bunny Dash/Bunny Dash Game")]
    public sealed class BunnyDashGame : MonoBehaviour
    {
        public const float StartSpeed = 11f, MaxSpeed = 34f, SpeedGain = 0.12f;   // m/s, m/s per second
        public const float RebaseAt = 1000f;
        public const int CarrotPoints = 10, GoldenCarrotValue = 5, SectionBonus = 250;

        enum State { Menu, Shop, Playing, Paused, Resuming, Crashed, GameOver }

        [Tooltip("Directional light used as the sun (found or created automatically when empty).")]
        public Light sun;

        [Tooltip("Start in demo mode: the bunny plays by itself (F2 toggles it).")]
        public bool demoMode;

        const float CountStep = 0.6f;                      // seconds per number of the resume countdown

        State state, shopReturn;
        float countdown, quitArmed;
        Camera cam;
        CameraRig rig;
        Mood mood;
        BunnyRunner bunny;
        TrackSpawner track;
        Bits bits;
        GameUI ui;
        BunnyAudio bank;
        AudioSource sfx, music;
        SaveData save;
        readonly PowerUps power = new PowerUps();
        readonly Autopilot pilot = new Autopilot();
        Transform world;

        static readonly int BendId = Shader.PropertyToID("_BunnyBend"), HeroId = Shader.PropertyToID("_BunnyHeroZ");
        static readonly int FadeId = Shader.PropertyToID("_BunnyFade");
        TrackItem bumped;
        float bumpTimer;
        float speed, distance, score, runTime, invulnerable, crashTimer, inputLock, time;
        int carrots, goldenCarrots, section;
        string crashReason;
        bool newBest, runOpen, demoUsed;

        // command line: -autoplay, -shop, -capture <folder>, -captureEvery <s>, -quitAfter <s>
        string captureDir;
        float captureEvery = 3f, captureTimer, quitAfter = -1f, lifeTime;
        int captureCount;
        bool autoplayArg, shopArg;

        // ================================================================== lifecycle
        void Awake()
        {
#if !UNITY_EDITOR
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
#endif
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 400f;
            if (sun == null)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
                if (sun == null)
                {
                    sun = new GameObject("Sun").AddComponent<Light>();
                    sun.type = LightType.Directional;
                }
            }
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;

            save = SaveData.Load();
            bank = new BunnyAudio();
            sfx = cam.gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            music = cam.gameObject.AddComponent<AudioSource>();
            music.clip = bank.Music;
            music.loop = true;
            music.playOnAwake = false;
            ApplyVolumes();

            world = new GameObject("World").transform;
            track = new TrackSpawner(world);
            bits = new Bits(world);
            bunny = new BunnyRunner();
            bunny.model.ApplyOutfit(Outfit.All[save.outfit]);
            rig = new CameraRig(cam);
            mood = new Mood(cam, sun);

            ui = new GameUI();
            ui.onPlay = StartRun;
            ui.onShop = OpenShop;
            ui.onQuit = QuitGame;
            ui.onResume = () => SetPaused(false);
            ui.onRestart = Restart;
            ui.onMenu = EnterMenu;
            ui.onBack = CloseShop;
            ui.onBuyUpgrade = BuyUpgrade;
            ui.onOutfit = PickOutfit;
            ui.onSettings = () => ui.ShowSettings(true, save);
            ui.onSettingsClose = () => ui.ShowSettings(false, save);
            ui.onFullscreen = ToggleFullscreen;
            ui.onMusic = d => ChangeVolume(ref save.musicLevel, d);
            ui.onSfx = d => ChangeVolume(ref save.sfxLevel, d);
            ui.SetSound(save.muted);

            ParseCommandLine();
            EnterMenu();
            music.Play();
            if (autoplayArg) { demoMode = true; StartRun(); }
            else if (shopArg) OpenShop();
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (bank != null) bank.Dispose();
        }

        void OnApplicationFocus(bool focus)
        {
#if !UNITY_EDITOR
            if (!focus && (state == State.Playing || state == State.Resuming) && !autoplayArg) SetPaused(true);
#endif
        }

        void ParseCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                string next = i + 1 < args.Length ? args[i + 1] : null;
                if (a == "-autoplay") autoplayArg = true;
                else if (a == "-shop") shopArg = true;
                else if (a == "-capture" && next != null) { captureDir = next; i++; }
                else if (a == "-captureevery" && next != null) { float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out captureEvery); i++; }
                else if (a == "-quitafter" && next != null) { float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out quitAfter); i++; }
            }
            if (!string.IsNullOrEmpty(captureDir)) Directory.CreateDirectory(captureDir);
        }

        // ================================================================== states
        void ResetWorld()
        {
            Time.timeScale = 1f;
            world.position = Vector3.zero;
            track.originShift = 0f;
            track.Reset(0f, Environment.TickCount);
            bits.Clear();
            bunny.ResetAt(0f);
            power.ClearAll();
            UpdatePowerVisuals();
            mood.Snap(Theme.All[0]);
            distance = 0f; score = 0f; runTime = 0f; carrots = 0; goldenCarrots = 0; section = 0;
            speed = 0f; invulnerable = 0f;
            track.Tick(0f, StartSpeed, 0f, time);
        }

        void EnterMenu()
        {
            BankRun();
            ResetWorld();
            state = State.Menu;
            rig.SetRunning(false, true);
            ui.ShowMenu(save, demoMode);
            music.pitch = 1f;
            if (!music.isPlaying) music.Play();
        }

        void OpenShop()
        {
            if (state != State.Menu && state != State.GameOver) return;
            shopReturn = state;
            state = State.Shop;
            ui.ShowShop(save);
        }

        void CloseShop()
        {
            if (state != State.Shop) return;
            if (shopReturn != State.GameOver) { EnterMenu(); return; }
            state = State.GameOver;
            crashTimer = 0f;
            ShowResults();
        }

        void BuyUpgrade(int i)
        {
            var p = (PowerUpType)i;
            if (save.BuyUpgrade(p)) Play(bank.Buy); else Play(bank.Denied);
            ui.RefreshShop(save);
        }

        void PickOutfit(int i)
        {
            if (save.BuyOrWear(i))
            {
                Play(bank.Buy);
                bunny.model.ApplyOutfit(Outfit.All[save.outfit]);
                bits.Burst(bunny.Position + Vector3.up * 0.8f, Outfit.All[i].scarf, 18, 3f, 0.14f, 0.8f, 3f);
            }
            else Play(bank.Denied);
            ui.RefreshShop(save);
        }

        void StartRun()
        {
            if (state != State.Menu) ResetWorld();
            state = State.Playing;
            runOpen = true;
            demoUsed = false;
            speed = StartSpeed;
            inputLock = 0.15f;
            newBest = false;
            crashReason = null;
            rig.SetRunning(true, false);
            ui.ShowHud(save.bestScore);
            var th = Theme.All[0];
            ui.Banner(th.name, th.tagline);
            Play(bank.Start);
            music.pitch = 1f;
            if (!music.isPlaying) music.Play();
        }

        void Restart()
        {
            BankRun();
            ResetWorld();
            rig.SetRunning(true, true);
            state = State.Menu;     // so StartRun does not reset twice
            StartRun();
        }

        void SetPaused(bool on)
        {
            if (on && (state == State.Playing || state == State.Resuming))
            {
                state = State.Paused;
                Time.timeScale = 0f;
                music.Pause();
                ui.Countdown(0);
                ui.ShowPause(true);
            }
            else if (!on && state == State.Paused)
            {
                state = State.Resuming;
                countdown = CountStep * 3f;
                ui.ShowPause(false);
            }
        }

        void TickCountdown(float udt)
        {
            if (BunnyInput.Pause) { SetPaused(true); return; }
            countdown -= udt;
            if (countdown > 0f) { ui.Countdown(Mathf.CeilToInt(countdown / CountStep)); return; }
            ui.Countdown(0);
            state = State.Playing;
            Time.timeScale = 1f;
            music.UnPause();
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ================================================================== frame
        void Update()
        {
            float dt = Time.deltaTime, udt = Time.unscaledDeltaTime;
            time += dt;
            lifeTime += udt;
            quitArmed -= udt;
            BunnyInput.Tick();
            GlobalKeys();

            switch (state)
            {
                case State.Menu:
                    bunny.model.Idle(dt, time);
                    track.Tick(bunny.Z, 0f, dt, time);
                    if (SettingsInput()) break;
                    if (BunnyInput.Confirm) StartRun();
                    else if (BunnyInput.Shop) OpenShop();
#if !UNITY_EDITOR
                    else if (BunnyInput.Quit)
                    {
                        if (quitArmed > 0f) QuitGame();
                        else { quitArmed = 2f; ui.Toast("Press Q again to quit", Color.white); }
                    }
#endif
                    break;
                case State.Shop:
                    bunny.model.Idle(dt, time);
                    track.Tick(bunny.Z, 0f, dt, time);
                    if (BunnyInput.Back || BunnyInput.Shop) CloseShop();
                    break;
                case State.Playing:
                    if (BunnyInput.Pause && !autoplayArg) { SetPaused(true); break; }
                    TickRun(dt);
                    break;
                case State.Paused:
                    if (SettingsInput()) break;
                    if (BunnyInput.Pause) SetPaused(false);
                    else if (BunnyInput.Restart) Restart();
                    else if (BunnyInput.Quit) EnterMenu();
                    break;
                case State.Resuming:
                    TickCountdown(udt);
                    break;
                case State.Crashed:
                    crashTimer += udt;
                    bunny.TickCrash(dt);
                    track.Tick(bunny.Z, 0f, dt, time);
                    if (crashTimer > 0.5f) Time.timeScale = Mathf.MoveTowards(Time.timeScale, 1f, udt * 2f);
                    if (crashTimer > 1.5f) EnterGameOver();
                    break;
                case State.GameOver:
                    bunny.model.Idle(dt, time);
                    track.Tick(bunny.Z, 0f, dt, time);
                    if (BunnyInput.Confirm || BunnyInput.Restart || (autoplayArg && crashTimer > 3.5f)) Restart();
                    else if (BunnyInput.Shop) OpenShop();
                    else if (BunnyInput.Back) EnterMenu();
                    crashTimer += udt;
                    break;
            }

            bits.Tick(dt);
            mood.Tick(dt);
            // the far track curves away, and things never block the view during a run
            bool running = state != State.Menu && state != State.Shop;
            Shader.SetGlobalFloat(BendId, 0.00045f);
            Shader.SetGlobalFloat(HeroId, running ? bunny.Z : -100000f);
            Shader.SetGlobalFloat(FadeId, running ? 1f : 0f);
            if (state != State.Paused && state != State.Resuming) rig.Tick(dt, bunny.Position, Mathf.InverseLerp(StartSpeed, MaxSpeed, speed));
            ui.Tick(udt);
            Capture(udt);
        }

        void GlobalKeys()
        {
            if (BunnyInput.Mute)
            {
                save.muted = !save.muted;
                AudioListener.volume = save.muted ? 0f : 1f;
                ui.SetSound(save.muted);
                save.Save();
            }
            if (BunnyInput.Fullscreen) ToggleFullscreen();
            if (BunnyInput.Demo)
            {
                demoMode = !demoMode;
                if (state == State.Menu) ui.ShowMenu(save, demoMode);
                if (state == State.Playing) ui.Toast(demoMode ? "Demo mode on" : "Demo mode off", Color.white);
            }
        }

        // ================================================================== running
        void TickRun(float dt)
        {
            runTime += dt;
            demoUsed |= demoMode;
            speed = Mathf.Min(MaxSpeed, StartSpeed + runTime * SpeedGain);
            inputLock -= dt;
            bool super = power.Has(PowerUpType.BouncePaws);

            if (demoMode)
            {
                switch (pilot.Decide(bunny, track.items, speed, super, dt))
                {
                    case Autopilot.Action.Left: Lane(-1); break;
                    case Autopilot.Action.Right: Lane(1); break;
                    case Autopilot.Action.Jump: DoJump(super); break;
                    case Autopilot.Action.Slide: DoSlide(); break;
                }
            }
            else if (inputLock <= 0f)
            {
                if (BunnyInput.Left) Lane(-1);
                if (BunnyInput.Right) Lane(1);
                if (BunnyInput.Jump || BunnyInput.Tap) DoJump(super);
                if (BunnyInput.Slide) DoSlide();
            }

            bool landed = bunny.Tick(dt);
            if (landed)
            {
                Play(bank.Land, 0.6f);
                bits.Burst(bunny.Position + new Vector3(0f, 0.05f, 0.2f), Theme.For(distance).track, 6, 1.5f, 0.1f, 0.45f, 1.5f);
            }
            float dz = speed * dt;
            bunny.Z += dz;
            distance += dz;
            score += dz * Multiplier;
            bunny.model.Run(dt, speed, bunny.Grounded, bunny.Sliding, bunny.VY, bunny.Lateral, time);
            bunny.Sync();

            track.Tick(bunny.Z, speed, dt, time);
            invulnerable -= dt;
            bumpTimer -= dt;
            Collide(dz, dt);
            if (state != State.Playing) return;

            int expired = power.Tick(dt);
            if (expired >= 0)
            {
                Play(bank.PowerDown, 0.7f);
                ui.Toast(PowerUps.Name((PowerUpType)expired) + " wore off", new Color(1f, 1f, 1f, 0.9f));
            }
            UpdatePowerVisuals();
            ui.SetDemo(demoMode);

            int s = Mathf.FloorToInt(distance / Theme.SectionLength);
            if (s != section)
            {
                section = s;
                var th = Theme.For(distance);
                mood.BlendTo(th, 2.5f);
                int bonus = SectionBonus * Multiplier;
                score += bonus;
                int lap = s / Theme.All.Length + 1;
                ui.Banner(lap > 1 ? th.name + "  -  Lap " + lap : th.name, th.tagline + "   +" + bonus + " bonus");
                Play(bank.Milestone);
            }

            if (bunny.Z > RebaseAt) Rebase(-RebaseAt);

            music.pitch = 1f + Mathf.InverseLerp(StartSpeed, MaxSpeed, speed) * 0.1f;
            ui.UpdateHud(Mathf.FloorToInt(score), carrots, distance, Multiplier > 1, power, Theme.For(distance).name);
        }

        int Multiplier { get { return power.Has(PowerUpType.LuckyClover) ? 2 : 1; } }

        void Lane(int dir)
        {
            if (bunny.MoveLane(dir)) Play(bank.Swish, 0.8f);
            else { Play(bank.Bump, 0.5f); rig.Shake(0.25f); bunny.model.Wobble(); }
        }

        void DoJump(bool super)
        {
            if (bunny.Jump(super))
            {
                Play(super ? bank.DoubleJump : bank.Jump, 0.8f);
                if (super) bits.Burst(bunny.Position, PowerUps.Tint(PowerUpType.BouncePaws), 10, 2f, 0.1f, 0.5f, 1f, Look.Glow);
            }
        }

        void DoSlide()
        {
            if (bunny.Slide()) Play(bank.Slide, 0.7f);
        }

        void Rebase(float dz)
        {
            bunny.Z += dz;
            bunny.Sync();
            track.Shift(dz);
            bits.Shift(dz);
            var p = cam.transform.position;
            cam.transform.position = new Vector3(p.x, p.y, p.z + dz);
        }

        void UpdatePowerVisuals()
        {
            bunny.model.SetPowerVisuals(power.Has(PowerUpType.WhiskerPull), power.Has(PowerUpType.BurrowBubble),
                                        power.Has(PowerUpType.LuckyClover), power.Has(PowerUpType.BouncePaws));
        }

        // ================================================================== collisions
        void Collide(float dz, float dt)
        {
            Vector3 b = bunny.Position;
            Vector3 centre = b + Vector3.up * (bunny.Height * 0.5f);
            float h = bunny.Height;
            bool magnet = power.Has(PowerUpType.WhiskerPull);
            var items = track.items;

            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (i >= items.Count) continue;
                var it = items[i];
                Vector3 q = it.transform.position;
                switch (it.type)
                {
                    case ItemType.Obstacle:
                    {
                        if (it.flung || invulnerable > 0f || (it == bumped && bumpTimer > 0f)) break;
                        if (Mathf.Abs(q.z - b.z) > it.halfZ + BunnyRunner.HalfDepth) break;
                        if (Mathf.Abs(q.x - b.x) > it.halfX + BunnyRunner.HalfWidth) break;
                        if (b.y >= it.yMax || b.y + h <= it.yMin) break;

                        // came in from the side? bounce back instead of crashing
                        bool side = bunny.ChangingLane && (b.z - (q.z - it.halfZ)) > 0.45f && !it.rolling;
                        if (side)
                        {
                            bunny.BounceBack();
                            bumped = it;
                            bumpTimer = 0.25f;
                            Play(bank.Bump);
                            rig.Shake(0.5f);
                            break;
                        }
                        if (power.Has(PowerUpType.BurrowBubble))
                        {
                            power.Clear(PowerUpType.BurrowBubble);
                            invulnerable = 1f;
                            Fling(it);
                            Play(bank.ShieldPop);
                            rig.Shake(0.6f);
                            ui.Toast("Burrow Bubble saved you!", PowerUps.Tint(PowerUpType.BurrowBubble));
                            bits.Burst(centre, PowerUps.Tint(PowerUpType.BurrowBubble), 24, 5f, 0.14f, 0.8f, 3f, Look.Glow);
                            break;
                        }
                        Crash(it);
                        return;
                    }
                    case ItemType.Carrot:
                    {
                        Vector3 d = q - centre;
                        if (d.sqrMagnitude < 1.25f * 1.25f)
                        {
                            int value = it.golden ? GoldenCarrotValue : 1;
                            carrots += value;
                            if (it.golden) goldenCarrots++;
                            score += CarrotPoints * value * Multiplier;
                            Play(it.golden ? bank.Gold : bank.Carrot, 0.55f);
                            bits.Burst(q, it.golden ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.6f, 0.15f), it.golden ? 14 : 5, 2.5f, 0.09f, 0.4f, 2f, it.golden ? Look.Glow : Look.Matte);
                            if (it.golden) ui.Toast("Golden carrot! +" + value, new Color(1f, 0.86f, 0.3f));
                            track.Remove(it);
                        }
                        else if (magnet && d.z > -1f && d.z < 16f && Mathf.Abs(d.x) < 8f)
                        {
                            it.magnetized = true;
                        }
                        if (it.magnetized && it.gameObject.activeSelf)
                            it.transform.position = Vector3.MoveTowards(q, centre, (speed + 22f) * dt);
                        break;
                    }
                    case ItemType.PowerUp:
                    {
                        if ((q - centre).sqrMagnitude < 1.5f * 1.5f)
                        {
                            power.Give(it.power, save.upgrades[(int)it.power]);
                            Play(bank.PowerUp, 0.8f);
                            var tint = PowerUps.Tint(it.power);
                            ui.Toast(PowerUps.Name(it.power) + "!  " + PowerUps.Blurb(it.power), tint);
                            bits.Burst(q, tint, 20, 4f, 0.12f, 0.7f, 2f, Look.Glow);
                            track.Remove(it);
                            UpdatePowerVisuals();
                        }
                        break;
                    }
                }
            }
        }

        void Fling(TrackItem it)
        {
            it.flung = true;
            it.flingVelocity = new Vector3(UnityEngine.Random.Range(-3f, 3f) + (it.transform.position.x >= 0f ? 6f : -6f), 9f, speed + 6f);
            it.flingSpin = new Vector3(UnityEngine.Random.Range(-300f, 300f), UnityEngine.Random.Range(-300f, 300f), UnityEngine.Random.Range(-300f, 300f));
        }

        void Crash(TrackItem it)
        {
            state = State.Crashed;
            crashReason = it.label;
            crashTimer = 0f;
            Time.timeScale = 0.4f;
            bunny.BeginCrash();
            Play(bank.Hit);
            rig.Shake(1f);
            bits.Burst(bunny.Position + Vector3.up * 0.8f, Outfit.All[save.outfit].fur, 16, 4f, 0.12f, 0.9f, 3f);
            bits.Burst(it.transform.position + Vector3.up, Theme.For(distance).curb, 10, 4f, 0.15f, 0.9f, 3f);
            music.Stop();
        }

        void EnterGameOver()
        {
            Time.timeScale = 1f;
            state = State.GameOver;
            crashTimer = 0f;
            newBest = BankRun();
            ShowResults();
            Play(bank.GameOver);
        }

        /// <summary>
        /// Adds the current run to the save data, once. Called on a crash and also when a run is left early
        /// (restart, main menu or closing the game), so nothing collected is lost. True for a new high score.
        /// </summary>
        bool BankRun()
        {
            if (!runOpen) return false;
            runOpen = false;
            if (demoUsed) return false;
            int finalScore = Mathf.FloorToInt(score);
            bool best = finalScore > save.bestScore;
            if (best) save.bestScore = finalScore;
            save.bestDistance = Mathf.Max(save.bestDistance, Mathf.FloorToInt(distance));
            save.carrots += carrots;
            save.totalCarrots += carrots;
            save.runs++;
            save.Save();
            return best;
        }

        void OnApplicationQuit() { BankRun(); }

        void ShowResults()
        {
            ui.ShowGameOver(crashReason, Mathf.FloorToInt(score), Mathf.FloorToInt(distance), carrots, goldenCarrots, save.bestScore, newBest, save.carrots, demoUsed);
        }

        void ApplyVolumes()
        {
            music.volume = 0.45f * save.musicLevel / SaveData.VolumeSteps;
            sfx.volume = (float)save.sfxLevel / SaveData.VolumeSteps;
        }

        void ToggleFullscreen()
        {
            if (Application.isEditor) return;
            if (Screen.fullScreen) Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            else Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
        }

        void ChangeVolume(ref int level, int step)
        {
            level = Mathf.Clamp(level + step, 0, SaveData.VolumeSteps);
            save.Save();
            ApplyVolumes();
            ui.ShowSettings(true, save);
            Play(bank.Carrot, 0.55f);
        }

        /// <summary>Keyboard handling while the settings panel is up. True when it swallowed this frame.</summary>
        bool SettingsInput()
        {
            if (ui.SettingsOpen)
            {
                if (BunnyInput.Back || BunnyInput.Settings) ui.ShowSettings(false, save);
                return true;
            }
            if (!BunnyInput.Settings) return false;
            ui.ShowSettings(true, save);
            return true;
        }

        void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null) sfx.PlayOneShot(clip, volume);
        }

        // ================================================================== screenshots for store pages and testing
        void Capture(float udt)
        {
            if (quitAfter > 0f && lifeTime > quitAfter) { QuitGame(); return; }
            if (string.IsNullOrEmpty(captureDir)) return;
            captureTimer += udt;
            if (captureTimer < captureEvery) return;
            captureTimer = 0f;
            ScreenCapture.CaptureScreenshot(Path.Combine(captureDir, string.Format("shot_{0:000}.png", captureCount++)));
        }
    }
}
