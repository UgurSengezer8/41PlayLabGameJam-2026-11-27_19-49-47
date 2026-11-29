using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DenekMenuKit
{
    // Ana menü sahnesi: timeline editörü tarzı. Monitörde yavaş paralaks laboratuvar, altta klip olarak menü.
    // Ayarlar aynı ekranda "Proje Ayarları" penceresi olarak açılır.
    // Sahnede tek bileşen olarak durur; kamera, ses ve çizimi kendisi kurar. Kurulum: README.md
    public class MenuController : MonoBehaviour
    {
        [Header("Oyun bağlantısı")]
        [Tooltip("Yeni Deney / Devam Et ile açılacak oyun sahnesinin adı (Build Settings'te olmalı)")]
        public string gameScene = "Level01";
        [Tooltip("Yeni Deney'in oyuna ileteceği ilk bölüm kimliği (oyun MenuSettings.ConsumePendingLevel() ile okur)")]
        public string firstLevel = "Level01";

        const int W = 480, H = 270;
        const int MX = 92, MY = 24, MW = 296, MH = 134;     // monitör
        const int TY = 170;                                  // timeline üstü

        MenuCanvas cBase, cOver;
        Texture2D bgTex, gpTex, fogTex, fgTex, shaftTex, vigTex, white;
        AudioSource amb, sfx; AudioClip renderClip, stepClip, uiClick, uiMove, uiBack;
        float t0, fadeOut = -1f, fadeIn = 1f; Action afterFade;
        int s = 1, ox, oy;                                   // ekran ölçeği ve kayması

        // ---- ana menü ----
        struct Clip { public string label, col; public int row, x, w, action; }
        readonly Clip[] clips =
        {
            new Clip { label = "YENİ DENEY", col = "sand", row = 0, x = 80, w = 120, action = 0 },
            new Clip { label = "DEVAM ET", col = "teal", row = 0, x = 210, w = 90, action = 1 },
            new Clip { label = "AYARLAR", col = "sky", row = 1, x = 80, w = 100, action = 2 },
            new Clip { label = "ÇIKIŞ", col = "rust", row = 1, x = 190, w = 64, action = 3 },
        };
        int sel;
        bool inSettings;
        RectInt renderBtn;

        // ---- ayarlar ----
        class Row
        {
            public string kind, label, key; public string[] opts;
            public Func<int> get; public Action<int> set; public int max;
        }
        static readonly string[] TabNames = { "SES", "GÖRÜNTÜ", "OYUN", "KONTROLLER" };
        static readonly string[] TabCols = { "sand", "sky", "moss", "teal" };
        List<Row>[] tabs;
        int tab, row; MenuSettings.Snapshot snap;
        float resetAsk = -1f, resetDone = -1f;
        struct Hit { public RectInt r; public Action a; public Hit(RectInt r, Action a) { this.r = r; this.a = a; } }
        readonly List<Hit> hits = new List<Hit>();

        static readonly Dictionary<string, (string c, string ink)> PAL = new Dictionary<string, (string, string)>
        {
            { "sand", ("#e0c890", "#2a2214") }, { "teal", ("#5ab8c4", "#13282b") }, { "moss", ("#9ac47a", "#18220f") },
            { "sky", ("#8cb8e0", "#0e2436") }, { "rust", ("#d87a5a", "#2c120a") },
        };
        static Color32 X(string h, byte a = 255) => MenuCanvas.Hex(h, a);

        // parallax tozu (sabit tohum)
        readonly float[] dustX = new float[20], dustY = new float[20];

        // =====================================================================
        void Awake()
        {
            MenuSettings.Load(); MenuSettings.Apply();
            Application.targetFrameRate = 120;
            cBase = new MenuCanvas(W, H); cOver = new MenuCanvas(W, H);
            bgTex = L("DenekMenu/bg"); gpTex = L("DenekMenu/gameplay"); fogTex = L("DenekMenu/fog");
            fgTex = L("DenekMenu/menu_fg"); shaftTex = L("DenekMenu/menu_shaft"); vigTex = L("DenekMenu/menu_vignette");
            white = Texture2D.whiteTexture;
            var r = new System.Random(3);
            for (int i = 0; i < 20; i++) { dustX[i] = (float)(r.NextDouble() * MW * 2); dustY[i] = (float)(r.NextDouble() * MH); }

            // kamera: yalnızca ekranı temizler, çizim OnGUI'de
            var cam = new GameObject("MenuCamera").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = X("#15181d"); cam.cullingMask = 0; cam.orthographic = true;
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            AudioListener.pause = false;
            amb = gameObject.AddComponent<AudioSource>(); amb.loop = true; amb.playOnAwake = false;
            amb.clip = Resources.Load<AudioClip>("DenekMenu/sfx/ortam_lab_loop"); if (amb.clip != null) amb.Play();
            sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.ignoreListenerPause = true;
            renderClip = Resources.Load<AudioClip>("DenekMenu/sfx/render_baslat");
            stepClip = Resources.Load<AudioClip>("DenekMenu/sfx/adim_1");
            uiClick = Resources.Load<AudioClip>("DenekMenu/sfx/ui_tikla");
            uiMove = Resources.Load<AudioClip>("DenekMenu/sfx/ui_gezin");
            uiBack = Resources.Load<AudioClip>("DenekMenu/sfx/ui_geri");
            UpdateAmbVolume();

            BuildRows();
            RefreshSave();
            sel = HasSave ? 1 : 0;              // kayıt varsa Devam Et seçili gelir
            t0 = Time.unscaledTime;
        }

        static Texture2D L(string n) { var tx = Resources.Load<Texture2D>(n); if (tx != null) { tx.filterMode = FilterMode.Point; tx.wrapMode = TextureWrapMode.Clamp; } return tx; }

        void UpdateAmbVolume() { if (amb != null) amb.volume = 0.05f * MenuSettings.Vol(MenuSettings.Ambience); }

        // arayüz sesleri: aynı karede yalnızca bir tane çalar (fare tıkı + eylemin kendi sesi üst üste binmesin)
        int uiFrame = -1;
        void Ui(AudioClip c, float v)
        {
            if (c == null || sfx == null || uiFrame == Time.frameCount) return;
            uiFrame = Time.frameCount;
            sfx.PlayOneShot(c, v * MenuSettings.Vol(MenuSettings.Sfx));
        }
        void UiClick() => Ui(uiClick, 0.11f);
        void UiMove() => Ui(uiMove, 0.13f);
        void UiBack() => Ui(uiBack, 0.09f);

        bool HasSave;
        void RefreshSave() => HasSave = !string.IsNullOrEmpty(MenuSettings.LastLevel);

        static Row Sl(string l, Func<int> g, Action<int> st) => new Row { kind = "slider", label = l, get = g, set = st, max = 10 };
        static Row Tg(string l, Func<bool> g, Action<bool> st) => new Row { kind = "toggle", label = l, get = () => g() ? 1 : 0, set = v => st(v != 0), max = 1 };
        static Row Ch(string l, string[] o, Func<int> g, Action<int> st) => new Row { kind = "choice", label = l, opts = o, get = g, set = st, max = o.Length - 1 };
        static Row Ky(string l, string k) => new Row { kind = "key", label = l, key = k };

        void BuildRows()
        {
            tabs = new[]
            {
                new List<Row>
                {
                    Sl("Ana ses", () => MenuSettings.Master, v => MenuSettings.Master = v),
                    Sl("Efektler", () => MenuSettings.Sfx, v => MenuSettings.Sfx = v),
                    Sl("Ortam sesleri", () => MenuSettings.Ambience, v => MenuSettings.Ambience = v),
                    Sl("Adım sesleri", () => MenuSettings.Steps, v => MenuSettings.Steps = v),
                    Tg("Sesler zamanla dursun", () => MenuSettings.PauseAudio, v => MenuSettings.PauseAudio = v),
                },
                new List<Row>
                {
                    Ch("Pencere", new[] { "TAM EKRAN", "PENCERE" }, () => MenuSettings.Fullscreen ? 0 : 1, v => MenuSettings.Fullscreen = v == 0),
                    Ch("Arayüz ölçeği", new[] { "OTOMATİK", "1x", "2x", "3x" }, () => MenuSettings.Scale, v => MenuSettings.Scale = v),
                    Tg("Dikey senkron", () => MenuSettings.VSync, v => MenuSettings.VSync = v),
                    Tg("Kenar ışığı", () => MenuSettings.RimLight, v => MenuSettings.RimLight = v),
                    Tg("Sis ve toz", () => MenuSettings.FogDust, v => MenuSettings.FogDust = v),
                },
                new List<Row>
                {
                    Tg("İpucu ekranları", () => MenuSettings.Hints, v => MenuSettings.Hints = v),
                    Ch("Panel başlangıçta", new[] { "AÇIK", "KAPALI" }, () => MenuSettings.PanelOpen ? 0 : 1, v => MenuSettings.PanelOpen = v == 0),
                    new Row { kind = "button", label = "İlerlemeyi sıfırla" },
                },
                new List<Row>
                {
                    Ky("Render / durdur", "SPACE"),
                    Ky("Paneli aç / kapat", "TAB"),
                    Ky("Bloğu sil", "DELETE / SAĞ TIK"),
                    Ky("Başa sar", "HOME"),
                    Ky("Kare kare ilerle", "SOL / SAĞ OK"),
                    Ky("Menüye dön", "ESC"),
                    Ky("Blok sürükle", "FARE SOL"),
                },
            };
        }

        // =====================================================================
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (fadeIn > 0) fadeIn = Mathf.Max(0, fadeIn - dt * 3f);
            if (fadeOut >= 0)
            {
                fadeOut += dt * 3f;
                if (amb != null) amb.volume *= 0.9f;
                if (fadeOut >= 1f) { var a = afterFade; afterFade = null; fadeOut = 2f; a?.Invoke(); }
                return;
            }
            Layout();
            var p = MenuInput.MousePosition;
            Vector2Int mp = new Vector2Int(Mathf.FloorToInt((p.x - ox) / s), Mathf.FloorToInt((Screen.height - p.y - oy) / s));
            int pSel = sel, pTab = tab, pRow = row; bool pIn = inSettings;
            if (inSettings) UpdateSettings(mp); else UpdateMain(mp);
            if (pIn == inSettings && (pSel != sel || pTab != tab || pRow != row)) UiMove();
            if (resetAsk > 0 && Time.unscaledTime > resetAsk) resetAsk = -1f;
        }

        void Layout()
        {
            s = Mathf.Max(1, Mathf.Min(Screen.width / W, Screen.height / H));
            ox = (Screen.width - W * s) / 2; oy = (Screen.height - H * s) / 2;
        }

        static bool Pressed(params MenuKey[] keys)
        {
            foreach (var k in keys) if (MenuInput.Down(k)) return true;
            return false;
        }

        static bool In(RectInt r, Vector2Int p) => p.x >= r.x && p.x < r.x + r.width && p.y >= r.y && p.y < r.y + r.height;
        static RectInt R(int x0, int y0, int x1, int y1) => new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);

        // ---------------------------- ana menü ----------------------------
#if UNITY_WEBGL && !UNITY_EDITOR
        bool Enabled(int i) => (clips[i].action != 1 || HasSave) && clips[i].action != 3;   // tarayıcıda oyun kendini kapatamaz: Çıkış sönük
#else
        bool Enabled(int i) => clips[i].action != 1 || HasSave;
#endif
        int RowY(int r) => TY + 16 + r * 24;
        RectInt ClipRect(int i) { var c = clips[i]; int y = RowY(c.row); return R(c.x, y + 1, c.x + c.w, y + 19); }

        void Move(int d)
        {
            for (int k = 0; k < clips.Length; k++)
            {
                sel = (sel + d + clips.Length * 4) % clips.Length;
                if (Enabled(sel)) return;
                d = d > 0 ? 1 : -1;
            }
        }

        void UpdateMain(Vector2Int mp)
        {
            if (!Enabled(sel)) Move(1);
            if (Pressed(MenuKey.RightArrow, MenuKey.D)) Move(1);
            if (Pressed(MenuKey.LeftArrow, MenuKey.A)) Move(-1);
            if (Pressed(MenuKey.DownArrow, MenuKey.S)) Move(2);
            if (Pressed(MenuKey.UpArrow, MenuKey.W)) Move(-2);
            if (Pressed(MenuKey.Enter, MenuKey.NumpadEnter, MenuKey.Space)) Activate(sel);
            bool click = MenuInput.MouseDown, moved = MenuInput.MouseMoved;
            for (int i = 0; i < clips.Length; i++)
                if (Enabled(i) && In(ClipRect(i), mp))
                {
                    if (moved || click) sel = i;
                    if (click) { Activate(i); return; }
                }
            if (click && In(renderBtn, mp)) Activate(sel);
        }

        void Activate(int i)
        {
            if (!Enabled(i)) return;
            UiClick();
            switch (clips[i].action)
            {
                case 0: StartGame(firstLevel); break;
                case 1: StartGame(MenuSettings.LastLevel); break;
                case 2: inSettings = true; tab = 0; row = 0; snap = MenuSettings.Take(); resetAsk = -1; break;
                case 3:
                    FadeThen(() =>
                    {
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
#else
                        Application.Quit();
#endif
                    });
                    break;
            }
        }

        void StartGame(string level)
        {
            MenuSettings.FreshStart = level == firstLevel;
            MenuSettings.SetPendingLevel(level);
            if (renderClip != null) sfx.PlayOneShot(renderClip, 0.14f * MenuSettings.Vol(MenuSettings.Sfx));
            FadeThen(() => LoadGame());
        }

        void LoadGame()
        {
            // 41PlayLab: bölüm kimliği bir sahne adıysa (Level01, Level02...) doğrudan o sahneyi aç; Devam Et son bölümden açar
            string lvl = MenuSettings.PendingLevel;
            if (!string.IsNullOrEmpty(lvl) && Application.CanStreamedLevelBeLoaded(lvl)) { SceneManager.LoadScene(lvl); return; }
            if (Application.CanStreamedLevelBeLoaded(gameScene)) SceneManager.LoadScene(gameScene);
            else { Debug.LogError("[DenekMenu] Oyun sahnesi bulunamadı: '" + gameScene + "'. Build Settings'e ekleyin ya da MenuController > Game Scene alanını düzeltin."); fadeOut = -1f; fadeIn = 1f; UpdateAmbVolume(); }
        }

        void FadeThen(Action a) { afterFade = a; fadeOut = 0f; }

        // ---------------------------- ayarlar ----------------------------
        float lastPreview;
        void Changed() { Changed(null); }
        void Changed(Row r)
        {
            MenuSettings.Apply();
            UpdateAmbVolume();
            if (r == null) return;
            if (r.label == "Pencere") MenuSettings.ApplyWindowNow();
            // ses ayarı değişince o kanalın sesini yeni seviyede çal: fark hemen duyulsun
            if (Time.unscaledTime - lastPreview < 0.12f) return;
            lastPreview = Time.unscaledTime;
            if (r.label == "Adım sesleri" && stepClip != null) sfx.PlayOneShot(stepClip, 0.12f * MenuSettings.Vol(MenuSettings.Steps));
            else if ((r.label == "Efektler" || r.label == "Ana ses") && renderClip != null) sfx.PlayOneShot(renderClip, 0.14f * MenuSettings.Vol(MenuSettings.Sfx));
        }
        static bool IsAudioPreview(Row r) => r != null && (r.label == "Adım sesleri" || r.label == "Efektler" || r.label == "Ana ses");
        static bool AppliesInGame(Row r) => r != null && (r.label == "Arayüz ölçeği" || r.label == "Kenar ışığı" || r.label == "Sis ve toz" || r.label == "İpucu ekranları" || r.label == "Panel başlangıçta");

        void Step(Row r, int d)
        {
            if (r.get == null) return;
            int v = r.get();
            int nv = r.kind == "toggle" ? 1 - v : Mathf.Clamp(v + d, 0, r.max);
            if (nv != v) { r.set(nv); Changed(r); if (!IsAudioPreview(r)) UiClick(); }
        }

        void Act(Row r)
        {
            if (r.kind == "toggle") Step(r, 1);
            else if (r.kind == "button")
            {
                UiClick();
                if (resetAsk > 0) { MenuSettings.ResetProgress(); RefreshSave(); resetAsk = -1f; resetDone = Time.unscaledTime + 2f; }
                else resetAsk = Time.unscaledTime + 3f;
            }
        }

        void Apply() { UiClick(); MenuSettings.Save(); inSettings = false; }
        void Back() { UiBack(); bool w = MenuSettings.Fullscreen; MenuSettings.Restore(snap); Changed(); if (w != MenuSettings.Fullscreen) MenuSettings.ApplyWindowNow(); inSettings = false; }
        void Defaults() { UiClick(); MenuSettings.Defaults(); Changed(); }

        void UpdateSettings(Vector2Int mp)
        {
            var rows = tabs[tab];
            if (Pressed(MenuKey.Escape, MenuKey.Backspace)) { Back(); return; }
            if (Pressed(MenuKey.Q)) { tab = (tab + 3) % 4; row = 0; }
            if (Pressed(MenuKey.E, MenuKey.Tab)) { tab = (tab + 1) % 4; row = 0; }
            rows = tabs[tab];
            if (Pressed(MenuKey.DownArrow, MenuKey.S)) row = (row + 1) % rows.Count;
            if (Pressed(MenuKey.UpArrow, MenuKey.W)) row = (row + rows.Count - 1) % rows.Count;
            row = Mathf.Clamp(row, 0, rows.Count - 1);
            var cur = rows[row];
            if (Pressed(MenuKey.RightArrow, MenuKey.D)) Step(cur, 1);
            if (Pressed(MenuKey.LeftArrow, MenuKey.A)) Step(cur, -1);
            if (Pressed(MenuKey.Enter, MenuKey.NumpadEnter, MenuKey.Space))
            {
                if (cur.kind == "toggle" || cur.kind == "button") Act(cur); else { Apply(); return; }
            }
            if (MenuInput.MouseDown)
                foreach (var h in hits) if (In(h.r, mp)) { h.a(); UiClick(); break; }
        }

        // =====================================================================
        // çizim: CPU tuvali (arayüz) + OnGUI (paralaks katmanları, ekran pikselinde akıcı)
        void LateUpdate()
        {
            float t = Time.unscaledTime - t0;
            hits.Clear();
            if (inSettings) DrawSettings(t); else DrawMain(t);
            cBase.Upload(); cOver.Upload();
        }

        void TopBar(MenuCanvas c)
        {
            c.Rect(0, 0, W - 1, 15, X("#0e1014"));
            c.Text(6, 2, "DENEK: TIMELINE", X("#d8dde4"));
            c.Text(120, 2, "Dosya   Düzen   Render   Yardım", X("#7a828c"));
            c.Text(W - 6 - MenuCanvas.TW("proje_denek.dnk"), 2, "proje_denek.dnk", X("#5a626c"));
        }

        void DrawMain(float t)
        {
            var c = cBase; c.Clear(X("#15181d"));
            TopBar(c);
            c.Rect(MX - 2, MY - 2, MX + MW + 1, MY + MH + 1, X("#0a0b0e"));
            c.Hole(MX, MY, MX + MW - 1, MY + MH - 1);       // monitör içi saydam: paralaks altta görünür
            holeOn = true;

            // timeline
            c.Rect(0, TY, W - 1, H - 1, X("#1c2026")); c.Line(0, TY, W - 1, TY, X("#2c323a"));
            for (int x = 70; x < W; x += 20)
            {
                bool major = (x - 70) % 80 == 0;
                c.Line(x, TY + 2, x, major ? TY + 9 : TY + 6, X("#4a525c"));
                if (major) c.Text(x + 3, TY + 2, ((x - 70) / 80) + "s", X("#5a626c"));
            }
            string[] rowNames = { "Hareket", "Sistem" };
            for (int r = 0; r < 2; r++)
            {
                int y = RowY(r);
                c.Rect(0, y, 66, y + 20, X("#23282f")); c.Text(6, y + 4, rowNames[r], X("#9aa3ad"));
                c.Line(66, y + 21, W - 1, y + 21, X("#2a3038"));
            }
            for (int i = 0; i < clips.Length; i++)
            {
                var k = clips[i]; int y = RowY(k.row); bool on = i == sel; bool en = Enabled(i);
                var pal = PAL[k.col];
                var fill = en ? X(pal.c) : X("#2c323a"); var ink = en ? X(pal.ink) : X("#5a626c");
                c.Rect(k.x, y + 1, k.x + k.w, y + 19, fill);
                c.Box(k.x, y + 1, k.x + k.w, y + 19, on ? X("#ffffff") : ink);
                if (en) c.Rect(k.x + 1, y + 2, k.x + k.w - 1, y + 3, X("#ffffff", 90));
                c.Text(k.x + 6, y + 4, k.label, ink);
                if (on) c.Box(k.x - 1, y, k.x + k.w + 1, y + 20, X("#ffffff"));
            }
            // oynatma çizgisi seçili klibe kayar (yumuşak)
            float target = clips[sel].x + 4;
            playX = playX < 0 ? target : Mathf.Lerp(playX, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
            int ph = Mathf.RoundToInt(playX);
            c.Line(ph, TY + 2, ph, TY + 64, X("#e04a3a"));
            c.Poly(new[] { new Vector2(ph - 3, TY + 1), new Vector2(ph + 3, TY + 1), new Vector2(ph, TY + 5) }, X("#e04a3a"));

            int bx = W - 132, by = H - 30;
            renderBtn = R(bx, by, W - 10, H - 10);
            bool blink = ((int)(t / 0.6f)) % 2 == 0;
            c.RectOut(bx, by, W - 10, H - 10, X(blink ? "#d8742c" : "#b85e20"), X("#3a1806"));
            c.Poly(new[] { new Vector2(bx + 9, by + 5), new Vector2(bx + 9, by + 15), new Vector2(bx + 15, by + 10) }, X("#2a1206"));
            c.Text(bx + 20, by + 4, "RENDER  [SPACE]", X("#2a1206"));
            c.Text(8, H - 22, "[YÖN] klip seç    [ENTER] çalıştır", X("#5a626c"));

            // monitörün üstündekiler
            var o = cOver; o.Clear(new Color32(0, 0, 0, 0));
            o.Text(MX + MW / 2 - MenuCanvas.TW("DENEK", 3) / 2, MY + 12, "DENEK", X("#f2e9dc"), 3, X("#0a0b0e"));
            o.Text(MX + MW / 2 - MenuCanvas.TW("T I M E L I N E") / 2, MY + 52, "T I M E L I N E", X("#d8742c"), 1, X("#0a0b0e"));
            bool rec = ((int)(t / 0.5f)) % 2 == 0;
            o.Text(MX + 4, MY + MH - 13, string.Format("00:{0:00}:{1:00}", (int)t % 60, (int)(t * 24) % 24), X(rec ? "#e04a3a" : "#80302a"));
            o.Disc(MX + MW - 34, MY + MH - 10, MX + MW - 28, MY + MH - 4, X(rec ? "#e04a3a" : "#5a2a26"));
            o.Text(MX + MW - 4 - MenuCanvas.TW("REC"), MY + MH - 13, "REC", X(rec ? "#e04a3a" : "#5a2a26"));
        }
        float playX = -1f;

        bool holeOn;

        void DrawSettings(float t)
        {
            holeOn = false;
            var c = cBase; c.Clear(X("#15181d"));
            cOver.Clear(new Color32(0, 0, 0, 0));
            TopBar(c);
            int x0 = 20, y0 = 28, x1 = W - 20, y1 = H - 40;   // içerik pencereden taşmasın: geniş pencere
            c.RectOut(x0, y0, x1, y1, X("#1c2026"), X("#2c323a"));
            c.Rect(x0 + 1, y0 + 1, x1 - 1, y0 + 16, X("#23282f")); c.Text(x0 + 8, y0 + 3, "Proje Ayarları", X("#d8dde4"));
            c.Box(x1 - 14, y0 + 4, x1 - 6, y0 + 12, X("#5a626c"));
            c.Line(x1 - 12, y0 + 6, x1 - 8, y0 + 10, X("#9aa3ad")); c.Line(x1 - 8, y0 + 6, x1 - 12, y0 + 10, X("#9aa3ad"));
            hits.Add(new Hit(R(x1 - 14, y0 + 4, x1 - 6, y0 + 12), Back));

            int tx = x0 + 1, tw = 84;
            c.Rect(tx, y0 + 17, tx + tw, y1 - 1, X("#181b21")); c.Line(tx + tw, y0 + 17, tx + tw, y1 - 1, X("#2c323a"));
            for (int i = 0; i < 4; i++)
            {
                int yy = y0 + 26 + i * 24; bool on = i == tab; var pal = PAL[TabCols[i]];
                if (on)
                {
                    c.Rect(tx + 6, yy, tx + tw - 6, yy + 18, X(pal.c)); c.Rect(tx + 7, yy + 1, tx + tw - 7, yy + 2, X("#ffffff", 90));
                    c.Text(tx + 12, yy + 4, TabNames[i], X(pal.ink));
                }
                else { c.Rect(tx + 6, yy, tx + 9, yy + 18, X(pal.c)); c.Text(tx + 14, yy + 4, TabNames[i], X("#8a929c")); }
                int ti = i; hits.Add(new Hit(R(tx + 6, yy, tx + tw - 6, yy + 18), () => { tab = ti; row = 0; }));
            }

            int px = tx + tw + 12, pw = x1 - 12;
            var tp = PAL[TabCols[tab]]; var tc = X(tp.c); var tink = X(tp.ink);
            var rows = tabs[tab];
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i]; int yy = y0 + 26 + i * 24; bool on = i == row; int ri = i;
                if (on)
                {
                    c.Rect(px - 6, yy - 2, pw + 4, yy + 18, X("#262b33"));
                    c.Line(px - 6, yy - 4, px - 6, yy + 20, X("#e04a3a"));
                    c.Poly(new[] { new Vector2(px - 9, yy - 5), new Vector2(px - 3, yy - 5), new Vector2(px - 6, yy - 1) }, X("#e04a3a"));
                }
                c.Text(px, yy + 2, r.label, on ? X("#d8dde4") : X("#9aa3ad"));
                int cx = px + 128;
                hits.Add(new Hit(R(px - 6, yy - 2, cx - 4, yy + 18), () => row = ri));
                switch (r.kind)
                {
                    case "slider":
                        {
                            int v = r.get(), bw = 120, fillX = cx + 1 + (bw - 2) * v / 10;
                            c.RectOut(cx, yy + 3, cx + bw, yy + 13, X("#101317"), X("#2c323a"));
                            if (v > 0) { c.Rect(cx + 1, yy + 4, fillX, yy + 12, tc); c.Rect(cx + 1, yy + 4, fillX, yy + 5, X("#ffffff", 90)); }
                            for (int k = 1; k < 10; k++) c.Line(cx + k * bw / 10, yy + 10, cx + k * bw / 10, yy + 12, tink);
                            c.Poly(new[] { new Vector2(fillX, yy), new Vector2(fillX + 4, yy + 8), new Vector2(fillX, yy + 16), new Vector2(fillX - 4, yy + 8) },
                                   on ? X("#ffffff") : X("#d8dde4"), X("#0e1014"));
                            c.Text(cx + bw + 10, yy + 2, "%" + (v * 10), X("#d8dde4"));
                            int scx = cx;
                            hits.Add(new Hit(R(cx - 4, yy, cx + bw + 4, yy + 16), () =>
                            {
                                row = ri;
                                float nx = (MenuInput.MousePosition.x - ox) / s;
                                int nv = Mathf.Clamp(Mathf.RoundToInt((nx - scx) / bw * 10f), 0, 10);
                                if (nv != r.get()) { r.set(nv); Changed(r); }
                            }));
                            break;
                        }
                    case "toggle":
                        {
                            bool v = r.get() != 0;
                            c.RectOut(cx, yy + 2, cx + 26, yy + 14, v ? tc : X("#2c323a"), X("#0e1014"));
                            int kx = v ? cx + 15 : cx + 2; c.Rect(kx, yy + 4, kx + 9, yy + 12, X("#f2f4f6"));
                            c.Text(cx + 34, yy + 2, v ? "AÇIK" : "KAPALI", v ? X("#d8dde4") : X("#7a828c"));
                            hits.Add(new Hit(R(cx, yy, cx + 70, yy + 16), () => { row = ri; Step(r, 1); }));
                            break;
                        }
                    case "choice":
                        {
                            int v = r.get(), xx = cx;
                            for (int j = 0; j < r.opts.Length; j++)
                            {
                                int w = MenuCanvas.TW(r.opts[j]) + 12; int oj = j;
                                c.RectOut(xx, yy + 1, xx + w, yy + 15, j == v ? tc : X("#23282f"), X("#0e1014"));
                                c.Text(xx + 6, yy + 2, r.opts[j], j == v ? tink : X("#8a929c"));
                                hits.Add(new Hit(R(xx, yy + 1, xx + w, yy + 15), () => { row = ri; if (r.get() != oj) { r.set(oj); Changed(r); if (!IsAudioPreview(r)) UiClick(); } }));
                                xx += w + 3;
                            }
                            break;
                        }
                    case "key":
                        {
                            int w = MenuCanvas.TW(r.key) + 14;
                            c.RectOut(cx, yy, cx + w, yy + 16, X("#2c323a"), X("#0e1014"));
                            c.Line(cx + 1, yy + 1, cx + w - 1, yy + 1, X("#4a525c")); c.Line(cx + 1, yy + 15, cx + w - 1, yy + 15, X("#0a0c10"));
                            c.Text(cx + 7, yy + 2, r.key, X("#e8ecf0"));
                            break;
                        }
                    case "button":
                        {
                            bool ask = resetAsk > 0, done = resetDone > Time.unscaledTime;
                            string lab = done ? "SIFIRLANDI" : ask ? "EMİN MİSİN?" : "SIFIRLA";
                            int w = MenuCanvas.TW(lab) + 16;
                            c.RectOut(cx, yy, cx + w, yy + 16, X(ask ? "#8a3a2a" : "#5a2a22"), X("#d87a5a"));
                            c.Text(cx + 8, yy + 2, lab, X("#ffd8c8"));
                            c.Text(cx + w + 10, yy + 2, ask ? "tekrar bas: onayla" : HasSave ? "Devam Et kaydı silinir" : "kayıt yok", X("#5a626c"));
                            hits.Add(new Hit(R(cx, yy, cx + w, yy + 16), () => { row = ri; Act(r); }));
                            break;
                        }
                }
            }

            c.Rect(0, H - 32, W - 1, H - 1, X("#1c2026")); c.Line(0, H - 32, W - 1, H - 32, X("#2c323a"));
            var curRow = tabs[tab][Mathf.Clamp(row, 0, tabs[tab].Count - 1)];
            if (AppliesInGame(curRow)) c.Text(10, H - 22, "Bu ayar oyunun içinde uygulanır", X("#8cc4ff"));
            else c.Text(10, H - 22, "[YÖN] gez   [Q/E] sekme", X("#5a626c"));
            int bx = W - 10;
            var btns = new (string lab, string col, string txt, Action a)[]
            {
                ("UYGULA  [ENTER]", "#d8742c", "#2a1206", Apply), ("GERİ  [ESC]", "#2c323a", "#d8dde4", Back), ("VARSAYILAN", "#23282f", "#9aa3ad", Defaults),
            };
            foreach (var b in btns)
            {
                int w = MenuCanvas.TW(b.lab) + 16; bx -= w;
                c.RectOut(bx, H - 26, bx + w, H - 8, X(b.col), X("#0e1014")); c.Text(bx + 8, H - 23, b.lab, X(b.txt));
                hits.Add(new Hit(R(bx, H - 26, bx + w, H - 8), b.a));
                bx -= 6;
            }
        }

        // =====================================================================
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || cBase == null) return;
            float t = Time.unscaledTime - t0;
            var full = new Rect(ox, oy, W * s, H * s);
            GUI.color = Color.white;
            GUI.DrawTexture(full, cBase.Tex, ScaleMode.StretchToFill, true);
            if (holeOn) DrawParallax(t);
            GUI.DrawTexture(full, cOver.Tex, ScaleMode.StretchToFill, true);
            float fade = Mathf.Max(fadeIn, Mathf.Clamp01(fadeOut));
            if (fade > 0) { GUI.color = new Color(0, 0, 0, fade); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white); }
            GUI.color = Color.white;
        }

        // monitör içi paralaks: kamera 16 sn'lik döngüde yavaşça süzülür; uzak katman yavaş, yakın katman hızlı.
        // Konumlar ekran pikselinde (alt piksel) hesaplanır, bu yüzden yavaş kayma da akıcıdır.
        void DrawParallax(float t)
        {
            float k = (1f - Mathf.Cos(2f * Mathf.PI * t / 16f)) / 2f;
            GUI.BeginGroup(new Rect(ox + MX * s, oy + MY * s, MW * s, MH * s));
            float y0 = -(240 - MH) * s;
            if (bgTex != null) { GUI.color = new Color(0.55f, 0.55f, 0.55f, 1f); GUI.DrawTexture(new Rect(-(200f + k * 50f) * s, y0, bgTex.width * s, bgTex.height * s), bgTex); }
            if (fogTex != null && MenuSettings.FogDust)
            {
                GUI.color = new Color(1, 1, 1, 0.45f);
                Wrap(fogTex, t * 3f, MH - 62, 592, 30);
            }
            if (gpTex != null) { GUI.color = new Color(0.8f, 0.8f, 0.8f, 1f); GUI.DrawTexture(new Rect(-(220f + k * 100f) * s, y0, gpTex.width * s, gpTex.height * s), gpTex); }
            if (shaftTex != null)
                for (int i = 0; i < 2; i++)
                {
                    float lx = (i == 0 ? 60f : 190f) - k * 30f;
                    GUI.color = new Color(1, 1, 1, (20f + 5f * Mathf.Sin(t / 1.5f + i)) / 255f);
                    GUI.DrawTexture(new Rect((lx - 16f) * s, 0, 60 * s, MH * s), shaftTex);
                }
            if (fgTex != null) { GUI.color = Color.white; Wrap(fgTex, 300f + k * 170f, 0, fgTex.width, fgTex.height); }
            if (MenuSettings.FogDust)
            {
                for (int j = 0; j < 20; j++)
                {
                    float z = j % 2 == 1 ? 0.3f : 1f;
                    float x = Mod(dustX[j] - k * 60f * z - t * 1.5f * z, MW), y = Mod(dustY[j] - t * 1f * z, MH);
                    GUI.color = new Color(0.847f, 0.784f, 0.659f, (70f + 90f * z) / 255f);
                    GUI.DrawTexture(new Rect(x * s, y * s, s, s), white);
                }
                if (fogTex != null) { GUI.color = new Color(1, 1, 1, 0.5f); Wrap(fogTex, t * 5f + k * 40f, MH - 30, 592, 40); }
            }
            if (vigTex != null) { GUI.color = Color.white; GUI.DrawTexture(new Rect(0, 0, MW * s, MH * s), vigTex); }
            GUI.color = Color.white;
            GUI.EndGroup();
        }

        static float Mod(float a, float m) { float r = a % m; return r < 0 ? r + m : r; }

        // yatayda sarmalı çizim: off kadar sola kaymış, w genişliğinde tekrarlanan şerit
        void Wrap(Texture2D tex, float off, float y, float w, float h)
        {
            float x = -Mod(off, w);
            for (; x < MW; x += w) GUI.DrawTexture(new Rect(x * s, y * s, w * s, h * s), tex);
        }

        void OnDestroy()
        {
            if (cBase != null) Destroy(cBase.Tex);
            if (cOver != null) Destroy(cOver.Tex);
        }
    }
}
