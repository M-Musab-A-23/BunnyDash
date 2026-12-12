using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BunnyDash
{
    /// <summary>
    /// All screens, built in code: title menu, Carrot Patch shop, in-game HUD, pause, game over,
    /// plus section banners and pop-up toasts.
    /// </summary>
    public sealed class GameUI
    {
        public Action onPlay, onShop, onQuit, onResume, onRestart, onMenu, onBack, onSettings, onFullscreen, onSettingsClose;
        public Action<int> onMusic, onSfx;
        public Action<int> onBuyUpgrade, onOutfit;

        readonly GameObject menu, shop, hud, pause, over, settings;
        readonly Text musicText, sfxText;
        readonly Text menuStats, menuDemo;
        readonly Text scoreText, carrotText, distText, bestText, sectionText, multText, demoTag;
        readonly Text bannerTitle, bannerSub, toastText, hintText, soundText, countText;
        readonly CanvasGroup bannerGroup, toastGroup, hintGroup;
        readonly Image[] barFill = new Image[PowerUps.Count];
        readonly GameObject[] barRow = new GameObject[PowerUps.Count];
        readonly Text overTitle, overReason, overScore, overDist, overCarrots, overBest, overNew, overWallet;
        readonly Text shopWallet;
        readonly Text[] upgradeInfo = new Text[PowerUps.Count];
        readonly Image[][] upgradePips = new Image[PowerUps.Count][];
        readonly Button[] upgradeButtons = new Button[PowerUps.Count];
        readonly Button[] outfitButtons = new Button[Outfit.All.Length];
        readonly Button playButton, resumeButton, againButton, shopBack;

        float hudBest;
        float bannerT = 99f, toastT = 99f, hintT = 99f, newPulse;
        static readonly Vector2 C = new Vector2(0.5f, 0.5f);

        static readonly Color Green = new Color(0.3f, 0.74f, 0.36f), Blue = new Color(0.27f, 0.55f, 0.95f);
        static readonly Color Plum = new Color(0.55f, 0.36f, 0.78f), Red = new Color(0.9f, 0.36f, 0.36f), Grey = new Color(0.45f, 0.42f, 0.5f);

        public GameUI()
        {
            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var root = canvasGo.transform;

            // ------------------------------------------------------------ title menu
            menu = UIKit.Fill(root, "Menu").gameObject;
            var mt = menu.transform;
            UIKit.Label(mt, "BUNNY", 150, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(120f, -170f), new Vector2(800f, 160f));
            UIKit.Label(mt, "DASH", 150, UIKit.CarrotOrange, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(150f, -310f), new Vector2(800f, 160f));
            UIKit.Label(mt, "Hop, slide and dodge through four wild worlds", 32, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(126f, -420f), new Vector2(900f, 50f));
            menuStats = UIKit.Label(mt, "", 30, new Color(1f, 0.88f, 0.55f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(126f, -475f), new Vector2(900f, 50f));
            playButton = UIKit.Button(mt, "RUN!   [Space]", Green, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(126f, -580f), new Vector2(480f, 100f), () => onPlay?.Invoke(), 42);
            UIKit.Button(mt, "Carrot Patch Shop   [C]", UIKit.CarrotOrange * 0.92f, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(126f, -695f), new Vector2(480f, 84f), () => onShop?.Invoke(), 32);
            UIKit.Button(mt, "Settings   [O]", Blue, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(126f, -795f), new Vector2(480f, 76f), () => onSettings?.Invoke(), 30);
            UIKit.Button(mt, "Quit   [Q]", Grey, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(126f, -890f), new Vector2(480f, 76f), () => onQuit?.Invoke(), 30);

            var controls = UIKit.Box(mt, "Controls", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 50f), new Vector2(660f, 250f), UIKit.Panel).transform;
            UIKit.Label(controls, "HOW TO PLAY", 28, UIKit.CarrotOrange, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(600f, 40f));
            UIKit.Label(controls,
                "Left / Right or A / D   switch lanes\n" +
                "Up / W / Space   jump        Down / S   slide\n" +
                "Swipe with mouse or finger, tap to jump\n" +
                "Esc / P   pause      M   sound      F   fullscreen",
                24, UIKit.Cream, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -66f), new Vector2(600f, 180f), false, FontStyle.Normal).lineSpacing = 1.2f;
            menuDemo = UIKit.Label(mt, "F2: watch the demo", 22, new Color(1f, 1f, 1f, 0.7f), TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 30f), new Vector2(600f, 30f), true, FontStyle.Normal);

            // ------------------------------------------------------------ shop
            shop = UIKit.Fill(root, "Shop").gameObject;
            var st = shop.transform;
            var sp = UIKit.Box(st, "Panel", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(1120f, 960f), UIKit.Panel).transform;
            UIKit.Label(sp, "CARROT PATCH", 64, UIKit.CarrotOrange, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(40f, -60f), new Vector2(700f, 80f));
            UIKit.Box(sp, "WalletIcon", new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-250f, -60f), new Vector2(42f, 56f), Color.white, UIKit.CarrotIcon);
            shopWallet = UIKit.Label(sp, "0", 50, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(-236f, -60f), new Vector2(220f, 60f));
            UIKit.Label(sp, "Spend the carrots you collect on longer power-ups and new looks for Pip.", 24, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(42f, -118f), new Vector2(1000f, 40f), false, FontStyle.Normal);
            UIKit.Label(sp, "POWER-UP UPGRADES", 28, new Color(1f, 0.88f, 0.55f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(42f, -170f), new Vector2(600f, 40f));
            for (int i = 0; i < PowerUps.Count; i++)
            {
                int idx = i;
                var p = (PowerUpType)i;
                float y = -230f - i * 100f;
                UIKit.Box(sp, "Icon", new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(42f, y), new Vector2(70f, 70f), PowerUps.Tint(p), UIKit.Circle);
                UIKit.Label(sp, PowerUps.Name(p), 32, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(130f, y + 16f), new Vector2(400f, 40f));
                upgradeInfo[i] = UIKit.Label(sp, "", 22, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(132f, y - 20f), new Vector2(460f, 30f), false, FontStyle.Normal);
                upgradePips[i] = new Image[SaveData.MaxUpgrade];
                for (int k = 0; k < SaveData.MaxUpgrade; k++)
                    upgradePips[i][k] = UIKit.Box(sp, "Pip", new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(580f + k * 44f, y), new Vector2(34f, 34f), Grey, UIKit.Circle);
                upgradeButtons[i] = UIKit.Button(sp, "", UIKit.CarrotOrange * 0.92f, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-40f, y), new Vector2(240f, 70f), () => onBuyUpgrade?.Invoke(idx), 28);
            }
            UIKit.Label(sp, "OUTFITS", 28, new Color(1f, 0.88f, 0.55f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(42f, -640f), new Vector2(600f, 40f));
            for (int i = 0; i < Outfit.All.Length; i++)
            {
                int idx = i;
                var o = Outfit.All[i];
                float x = 42f + i * 210f;
                UIKit.Box(sp, "Swatch", new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(x, -700f), new Vector2(190f, 40f), o.fur);
                UIKit.Box(sp, "Scarf", new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(x + 20f, -700f), new Vector2(60f, 28f), o.scarf);
                UIKit.Box(sp, "Tip", new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(x + 120f, -700f), new Vector2(40f, 28f), o.earTip, UIKit.Circle);
                outfitButtons[i] = UIKit.Button(sp, "", Plum, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(x, -775f), new Vector2(190f, 90f), () => onOutfit?.Invoke(idx), 24);
            }
            shopBack = UIKit.Button(sp, "Back   [Esc]", Grey, new Vector2(0.5f, 0f), C, new Vector2(0f, 70f), new Vector2(360f, 76f), () => onBack?.Invoke(), 30);

            // ------------------------------------------------------------ HUD
            hud = UIKit.Fill(root, "HUD").gameObject;
            var ht = hud.transform;
            UIKit.Label(ht, "SCORE", 26, new Color(1f, 0.88f, 0.55f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -26f), new Vector2(300f, 34f));
            scoreText = UIKit.Label(ht, "0", 72, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -54f), new Vector2(500f, 80f));
            multText = UIKit.Label(ht, "x2", 46, PowerUps.Tint(PowerUpType.LuckyClover), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -140f), new Vector2(200f, 60f));
            UIKit.Box(ht, "CarrotIcon", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-250f, -36f), new Vector2(46f, 62f), Color.white, UIKit.CarrotIcon);
            carrotText = UIKit.Label(ht, "0", 60, Color.white, TextAnchor.UpperLeft, new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(-236f, -32f), new Vector2(220f, 70f));
            distText = UIKit.Label(ht, "0 m", 40, UIKit.Cream, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -110f), new Vector2(400f, 50f));
            bestText = UIKit.Label(ht, "", 24, new Color(1f, 0.88f, 0.55f), TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -162f), new Vector2(400f, 34f));
            sectionText = UIKit.Label(ht, "", 26, UIKit.Cream, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 34f));
            demoTag = UIKit.Label(ht, "DEMO MODE  -  F2 to take over", 28, UIKit.CarrotOrange, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(700f, 40f));
            for (int i = 0; i < PowerUps.Count; i++)
            {
                var p = (PowerUpType)i;
                var row = UIKit.Rect(ht, "Power" + i, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f + i * 70f), new Vector2(420f, 60f));
                UIKit.Box(row, "Back", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(420f, 60f), UIKit.Panel);
                UIKit.Box(row, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(42f, 42f), PowerUps.Tint(p), UIKit.Circle);
                UIKit.Label(row, PowerUps.Name(p), 24, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64f, 10f), new Vector2(300f, 30f));
                UIKit.Box(row, "BarBack", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64f, -14f), new Vector2(336f, 12f), new Color(1f, 1f, 1f, 0.15f));
                var fill = UIKit.Box(row, "Bar", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64f, -14f), new Vector2(336f, 12f), PowerUps.Tint(p));
                barFill[i] = fill;
                barRow[i] = row.gameObject;
            }
            hintText = UIKit.Label(ht, "Left / Right to switch lanes  -  Up to jump  -  Down to slide", 30, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), C, new Vector2(0f, 120f), new Vector2(1400f, 50f));
            hintGroup = hintText.gameObject.AddComponent<CanvasGroup>();

            // ------------------------------------------------------------ banner and toast (shared)
            var banner = UIKit.Rect(root, "Banner", new Vector2(0.5f, 0.83f), C, Vector2.zero, new Vector2(1200f, 150f));
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerTitle = UIKit.Label(banner, "", 62, Color.white, TextAnchor.MiddleCenter, C, C, new Vector2(0f, 24f), new Vector2(1200f, 100f));
            bannerSub = UIKit.Label(banner, "", 28, new Color(1f, 0.9f, 0.65f), TextAnchor.MiddleCenter, C, C, new Vector2(0f, -30f), new Vector2(1200f, 50f));
            toastText = UIKit.Label(root, "", 36, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.71f), C, Vector2.zero, new Vector2(1200f, 60f));
            toastGroup = toastText.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            soundText = UIKit.Label(root, "Sound off (M)", 22, new Color(1f, 1f, 1f, 0.75f), TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 20f), new Vector2(300f, 30f), true, FontStyle.Normal);

            countText = UIKit.Label(root, "", 220, Color.white, TextAnchor.MiddleCenter, C, C, new Vector2(0f, 80f), new Vector2(600f, 260f));

            // ------------------------------------------------------------ pause
            pause = UIKit.Fill(root, "Pause").gameObject;
            var shadeP = UIKit.Box(pause.transform, "Shade", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.08f, 0.05f, 0.14f, 0.55f), null);
            shadeP.rectTransform.anchorMax = Vector2.one;
            shadeP.sprite = null;
            shadeP.type = Image.Type.Simple;
            UIKit.Label(pause.transform, "PAUSED", 110, Color.white, TextAnchor.MiddleCenter, C, C, new Vector2(0f, 200f), new Vector2(900f, 130f));
            resumeButton = UIKit.Button(pause.transform, "Resume   [Esc]", Green, C, C, new Vector2(0f, 40f), new Vector2(460f, 90f), () => onResume?.Invoke(), 36);
            UIKit.Button(pause.transform, "Restart   [R]", Blue, C, C, new Vector2(0f, -70f), new Vector2(460f, 80f), () => onRestart?.Invoke(), 32);
            UIKit.Button(pause.transform, "Main menu   [Q]", Grey, C, C, new Vector2(0f, -260f), new Vector2(460f, 80f), () => onMenu?.Invoke(), 32);
            UIKit.Button(pause.transform, "Settings   [O]", Plum, C, C, new Vector2(0f, -165f), new Vector2(460f, 80f), () => onSettings?.Invoke(), 32);

            // ------------------------------------------------------------ game over
            over = UIKit.Fill(root, "GameOver").gameObject;
            var op = UIKit.Box(over.transform, "Panel", C, C, new Vector2(0f, -20f), new Vector2(820f, 820f), UIKit.Panel).transform;
            overTitle = UIKit.Label(op, "OOF!", 110, UIKit.CarrotOrange, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), C, new Vector2(0f, -95f), new Vector2(800f, 130f));
            overReason = UIKit.Label(op, "", 30, UIKit.Cream, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), C, new Vector2(0f, -180f), new Vector2(800f, 40f), false, FontStyle.Normal);
            overScore = StatRow(op, "Score", -260f);
            overDist = StatRow(op, "Distance", -320f);
            overCarrots = StatRow(op, "Carrots", -380f);
            overBest = StatRow(op, "High score", -440f);
            overWallet = UIKit.Label(op, "", 26, new Color(1f, 0.88f, 0.55f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), C, new Vector2(0f, -500f), new Vector2(800f, 36f), false, FontStyle.Normal);
            overNew = UIKit.Label(op, "NEW HIGH SCORE!", 48, new Color(1f, 0.86f, 0.3f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), C, new Vector2(0f, -560f), new Vector2(800f, 60f));
            againButton = UIKit.Button(op, "Run again   [Space]", Green, new Vector2(0.5f, 0f), C, new Vector2(0f, 160f), new Vector2(520f, 90f), () => onRestart?.Invoke(), 36);
            UIKit.Button(op, "Shop   [C]", UIKit.CarrotOrange * 0.92f, new Vector2(0.5f, 0f), C, new Vector2(-135f, 62f), new Vector2(250f, 76f), () => onShop?.Invoke(), 30);
            UIKit.Button(op, "Menu   [Esc]", Grey, new Vector2(0.5f, 0f), C, new Vector2(135f, 62f), new Vector2(250f, 76f), () => onMenu?.Invoke(), 30);

            // ------------------------------------------------------------ settings (drawn over menu or pause)
            settings = UIKit.Fill(root, "Settings").gameObject;
            var dim = UIKit.Box(settings.transform, "Shade", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.08f, 0.05f, 0.14f, 0.85f), null);
            dim.rectTransform.anchorMax = Vector2.one;
            dim.sprite = null;
            dim.type = Image.Type.Simple;
            dim.raycastTarget = true;                       // swallow clicks meant for the screen underneath
            var gp = UIKit.Box(settings.transform, "Panel", C, C, Vector2.zero, new Vector2(820f, 620f), UIKit.Panel).transform;
            UIKit.Label(gp, "SETTINGS", 72, UIKit.CarrotOrange, TextAnchor.MiddleCenter, C, C, new Vector2(0f, 230f), new Vector2(700f, 90f));
            musicText = VolumeRow(gp, "Music", 100f, d => onMusic?.Invoke(d));
            sfxText = VolumeRow(gp, "Sounds", -10f, d => onSfx?.Invoke(d));
            UIKit.Button(gp, "Fullscreen / window   [F]", Blue, C, C, new Vector2(0f, -120f), new Vector2(520f, 80f), () => onFullscreen?.Invoke(), 30);
            UIKit.Button(gp, "Back   [Esc]", Grey, C, C, new Vector2(0f, -225f), new Vector2(360f, 76f), () => onSettingsClose?.Invoke(), 30);
            settings.SetActive(false);

            ShowOnly(null);
        }

        static Text VolumeRow(Transform parent, string name, float y, Action<int> step)
        {
            UIKit.Label(parent, name, 40, UIKit.Cream, TextAnchor.MiddleLeft, C, new Vector2(0f, 0.5f), new Vector2(-330f, y), new Vector2(240f, 60f));
            UIKit.Button(parent, "-", Plum, C, C, new Vector2(-40f, y), new Vector2(80f, 80f), () => step(-1), 48);
            var value = UIKit.Label(parent, "", 40, Color.white, TextAnchor.MiddleCenter, C, C, new Vector2(100f, y), new Vector2(170f, 60f));
            UIKit.Button(parent, "+", Plum, C, C, new Vector2(240f, y), new Vector2(80f, 80f), () => step(1), 48);
            return value;
        }

        public bool SettingsOpen { get { return settings.activeSelf; } }

        public void ShowSettings(bool on, SaveData save)
        {
            settings.SetActive(on);
            Deselect();
            if (!on) return;
            musicText.text = save.musicLevel == 0 ? "Off" : new string('|', save.musicLevel * 2);
            sfxText.text = save.sfxLevel == 0 ? "Off" : new string('|', save.sfxLevel * 2);
        }

        static Text StatRow(Transform parent, string name, float y)
        {
            UIKit.Label(parent, name, 34, UIKit.Cream, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(-300f, y), new Vector2(300f, 50f), false, FontStyle.Normal);
            return UIKit.Label(parent, "", 40, Color.white, TextAnchor.MiddleRight, new Vector2(0.5f, 1f), new Vector2(1f, 0.5f), new Vector2(300f, y), new Vector2(300f, 50f));
        }

        void ShowOnly(GameObject screen)
        {
            settings.SetActive(false);
            menu.SetActive(screen == menu);
            shop.SetActive(screen == shop);
            hud.SetActive(screen == hud || screen == pause);
            pause.SetActive(screen == pause);
            over.SetActive(screen == over);
            if (screen != hud && screen != pause) { bannerT = toastT = 99f; bannerGroup.alpha = toastGroup.alpha = 0f; }
        }

        static void Select(Button b)
        {
            var es = EventSystem.current;
            if (es != null && b != null) es.SetSelectedGameObject(b.gameObject);
        }

        static void Deselect()
        {
            var es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(null);
        }

        // ------------------------------------------------------------ screens
        public void ShowMenu(SaveData save, bool demo)
        {
            ShowOnly(menu);
            menuStats.text = string.Format("High score {0:N0}   -   Best run {1:N0} m   -   {2:N0} carrots", save.bestScore, save.bestDistance, save.carrots);
            menuDemo.text = demo ? "Demo mode ON (F2)" : "F2: watch the demo";
            Deselect();
        }

        public void ShowShop(SaveData save)
        {
            ShowOnly(shop);
            RefreshShop(save);
            Deselect();
        }

        public void RefreshShop(SaveData save)
        {
            shopWallet.text = save.carrots.ToString("N0");
            for (int i = 0; i < PowerUps.Count; i++)
            {
                var p = (PowerUpType)i;
                int lvl = save.upgrades[i];
                upgradeInfo[i].text = string.Format("{0}  -  lasts {1:0} s", PowerUps.Blurb(p), PowerUps.DurationFor(p, lvl));
                for (int k = 0; k < SaveData.MaxUpgrade; k++) upgradePips[i][k].color = k < lvl ? PowerUps.Tint(p) : new Color(1f, 1f, 1f, 0.18f);
                int cost = save.UpgradeCost(p);
                UIKit.SetButtonText(upgradeButtons[i], cost < 0 ? "MAXED" : cost.ToString("N0") + " carrots");
                upgradeButtons[i].interactable = cost >= 0 && save.carrots >= cost;
            }
            for (int i = 0; i < Outfit.All.Length; i++)
            {
                var o = Outfit.All[i];
                string state = save.outfit == i ? "Wearing" : save.Owns(i) ? "Wear" : o.cost.ToString("N0") + " c";
                UIKit.SetButtonText(outfitButtons[i], o.name + "\n" + state);
                outfitButtons[i].interactable = save.outfit != i && (save.Owns(i) || save.carrots >= o.cost);
            }
        }

        public void ShowHud(float best)
        {
            ShowOnly(hud);
            hudBest = best;
            bestText.text = best > 0 ? "Best " + best.ToString("N0") : "";
            hintT = 0f;
            hintText.gameObject.SetActive(true);
            Deselect();
        }

        public void ShowPause(bool on)
        {
            ShowOnly(on ? pause : hud);
            hintText.gameObject.SetActive(!on);
            if (on) Select(resumeButton); else Deselect();
        }

        public void ShowGameOver(string reason, int score, int distance, int carrots, int golden, int best, bool newBest, int wallet, bool demo)
        {
            ShowOnly(over);
            overTitle.text = newBest ? "WHOA!" : "OOF!";
            overReason.text = string.IsNullOrEmpty(reason) ? "" : "Pip bumped into " + reason + ".";
            overScore.text = score.ToString("N0");
            overDist.text = distance.ToString("N0") + " m";
            overCarrots.text = golden > 0 ? string.Format("{0:N0}  ({1} golden)", carrots, golden) : carrots.ToString("N0");
            overBest.text = best.ToString("N0");
            overWallet.text = demo ? "Demo run - nothing was saved" : "Carrot wallet: " + wallet.ToString("N0") + "  -  spend them in the shop";
            overNew.gameObject.SetActive(newBest);
            newPulse = 0f;
            Deselect();
        }

        public void SetSound(bool muted) { soundText.gameObject.SetActive(muted); }

        public void SetDemo(bool on) { if (demoTag.gameObject.activeSelf != on) demoTag.gameObject.SetActive(on); }

        public void Countdown(int n) { countText.text = n > 0 ? n.ToString() : ""; }

        public void Banner(string title, string sub)
        {
            bannerTitle.text = title;
            bannerSub.text = sub;
            bannerT = 0f;
        }

        public void Toast(string text, Color color)
        {
            toastText.text = text;
            toastText.color = color;
            toastT = 0f;
        }

        public void UpdateHud(int score, int carrots, float distance, bool doubled, PowerUps power, string section)
        {
            scoreText.text = score.ToString("N0");
            carrotText.text = carrots.ToString("N0");
            if (hudBest > 0 && score > hudBest && !demoTag.gameObject.activeSelf) bestText.text = "NEW BEST!";
            distText.text = Mathf.FloorToInt(distance).ToString("N0") + " m";
            multText.gameObject.SetActive(doubled);
            sectionText.text = section;
            for (int i = 0; i < PowerUps.Count; i++)
            {
                bool on = power.Has((PowerUpType)i);
                if (barRow[i].activeSelf != on) barRow[i].SetActive(on);
                if (on) barFill[i].rectTransform.sizeDelta = new Vector2(Mathf.Max(12f, 336f * power.Fraction((PowerUpType)i)), 12f);
            }
        }

        public void Tick(float dt)
        {
            bannerT += dt;
            bannerGroup.alpha = bannerT < 0.3f ? bannerT / 0.3f : Mathf.Clamp01((3f - bannerT) / 0.6f);
            bannerGroup.transform.localScale = Vector3.one * (1f + Mathf.Max(0f, 0.3f - bannerT) * 0.6f);
            toastT += dt;
            toastGroup.alpha = toastT < 0.15f ? toastT / 0.15f : Mathf.Clamp01((1.6f - toastT) / 0.4f);
            toastText.rectTransform.anchoredPosition = new Vector2(0f, toastT * 24f);
            hintT += dt;
            hintGroup.alpha = Mathf.Clamp01((7f - hintT) / 1f);
            if (over.activeSelf && overNew.gameObject.activeSelf)
            {
                newPulse += dt;
                overNew.transform.localScale = Vector3.one * (1f + Mathf.Sin(newPulse * 6f) * 0.06f);
            }
        }
    }
}
