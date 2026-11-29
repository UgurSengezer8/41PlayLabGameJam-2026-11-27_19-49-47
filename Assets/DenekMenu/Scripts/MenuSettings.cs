using UnityEngine;

namespace DenekMenuKit
{
    // Oyuncu ayarları ve ilerleme. PlayerPrefs'te saklanır (anahtarlar "dn." ile başlar),
    // böylece oyun sahnesi de aynı değerleri okuyabilir. Oyuna bağlama: OYUNA_BAGLAMA.md
    public static class MenuSettings
    {
        // ---- ses (0..10) ----
        public static int Master = 8, Sfx = 7, Ambience = 5, Steps = 7;
        public static bool PauseAudio = true;          // zaman durunca sesler de dursun
        // ---- görüntü ----
        public static bool Fullscreen = true;
        public static int Scale = 0;                   // 0 = otomatik, 1..3 = arayüz ölçeği
        public static bool VSync = true;
        public static bool RimLight = true;            // karakter kenar ışığı
        public static bool FogDust = true;             // sis ve toz katmanları
        // ---- oyun ----
        public static bool Hints = true;               // ipucu ekranları / baloncukları
        public static bool PanelOpen = true;           // bölüm başında timeline paneli açık
        // ---- ilerleme ----
        public static string LastLevel = "";           // Devam Et'in açacağı bölüm (boşsa yok)
        public static string PendingLevel = "";        // menüden seçilen; oyun sahnesi açılırken okunur (ConsumePendingLevel)
        public static bool FreshStart;                 // Yeni Deney ile açıldıysa true (oyun eski oturum verisini silebilir)
        public static string MenuScene = "AnaMenu";    // Esc ile dönülecek menü sahnesi (MenuyeDon bileşeni kullanır)

        static bool loaded;

        public static float Vol(int v) => Mathf.Clamp01(v / 10f);

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Master = PlayerPrefs.GetInt("dn.master", Master);
            Sfx = PlayerPrefs.GetInt("dn.sfx", Sfx);
            Ambience = PlayerPrefs.GetInt("dn.amb", Ambience);
            Steps = PlayerPrefs.GetInt("dn.steps", Steps);
            PauseAudio = PlayerPrefs.GetInt("dn.pauseAudio", PauseAudio ? 1 : 0) == 1;
            Fullscreen = PlayerPrefs.GetInt("dn.full", Fullscreen ? 1 : 0) == 1;
            Scale = PlayerPrefs.GetInt("dn.scale", Scale);
            VSync = PlayerPrefs.GetInt("dn.vsync", VSync ? 1 : 0) == 1;
            RimLight = PlayerPrefs.GetInt("dn.rim", RimLight ? 1 : 0) == 1;
            FogDust = PlayerPrefs.GetInt("dn.fog", FogDust ? 1 : 0) == 1;
            Hints = PlayerPrefs.GetInt("dn.hints", Hints ? 1 : 0) == 1;
            PanelOpen = PlayerPrefs.GetInt("dn.panel", PanelOpen ? 1 : 0) == 1;
            LastLevel = PlayerPrefs.GetString("dn.lastLevel", "");
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("dn.master", Master);
            PlayerPrefs.SetInt("dn.sfx", Sfx);
            PlayerPrefs.SetInt("dn.amb", Ambience);
            PlayerPrefs.SetInt("dn.steps", Steps);
            PlayerPrefs.SetInt("dn.pauseAudio", PauseAudio ? 1 : 0);
            PlayerPrefs.SetInt("dn.full", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("dn.scale", Scale);
            PlayerPrefs.SetInt("dn.vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("dn.rim", RimLight ? 1 : 0);
            PlayerPrefs.SetInt("dn.fog", FogDust ? 1 : 0);
            PlayerPrefs.SetInt("dn.hints", Hints ? 1 : 0);
            PlayerPrefs.SetInt("dn.panel", PanelOpen ? 1 : 0);
            PlayerPrefs.SetString("dn.lastLevel", LastLevel ?? "");
            PlayerPrefs.Save();
        }

        // ses düzeyi ve ekran ayarlarını uygular (her iki sahne de çağırır)
        public static void Apply()
        {
            AudioListener.volume = Vol(Master);
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            if (!Application.isEditor)
            {
                var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                if (Screen.fullScreenMode != mode) Screen.fullScreenMode = mode;
            }
        }

        // pencere / tam ekran değişikliğini hemen uygular (Editor'de pencere değişmez, sadece bilgi yazar)
        public static void ApplyWindowNow()
        {
            if (Application.isEditor) { Debug.Log("[DenekMenu] Pencere ayarı build'de uygulanır: " + (Fullscreen ? "tam ekran" : "pencere")); return; }
            Apply();
        }

        public static void Defaults()
        {
            Master = 8; Sfx = 7; Ambience = 5; Steps = 7; PauseAudio = true;
            Fullscreen = true; Scale = 0; VSync = true; RimLight = true; FogDust = true;
            Hints = true; PanelOpen = true;
        }

        public static void SetLastLevel(string res)
        {
            LastLevel = res ?? "";
            PlayerPrefs.SetString("dn.lastLevel", LastLevel);
            PlayerPrefs.Save();
        }

        public static void ResetProgress() => SetLastLevel("");

        // menü oyunu başlatırken çağırır; sahne değişse de kaybolmasın diye PlayerPrefs'e de yazılır
        public static void SetPendingLevel(string res)
        {
            PendingLevel = res ?? "";
            PlayerPrefs.SetString("dn.pendingLevel", PendingLevel);
            PlayerPrefs.Save();
        }

        // oyun sahnesi açılırken bir kez çağırır: menüden seçilen bölümü verir ve temizler (yoksa boş)
        public static string ConsumePendingLevel()
        {
            string v = !string.IsNullOrEmpty(PendingLevel) ? PendingLevel : PlayerPrefs.GetString("dn.pendingLevel", "");
            PendingLevel = "";
            PlayerPrefs.DeleteKey("dn.pendingLevel");
            return v;
        }

        // ayarların bir kopyası (menüde "Geri" ile vazgeçmek için)
        public struct Snapshot
        {
            public int master, sfx, amb, steps, scale;
            public bool pauseAudio, full, vsync, rim, fog, hints, panel;
        }

        public static Snapshot Take() => new Snapshot
        {
            master = Master, sfx = Sfx, amb = Ambience, steps = Steps, scale = Scale,
            pauseAudio = PauseAudio, full = Fullscreen, vsync = VSync, rim = RimLight, fog = FogDust, hints = Hints, panel = PanelOpen
        };

        public static void Restore(Snapshot s)
        {
            Master = s.master; Sfx = s.sfx; Ambience = s.amb; Steps = s.steps; Scale = s.scale;
            PauseAudio = s.pauseAudio; Fullscreen = s.full; VSync = s.vsync; RimLight = s.rim; FogDust = s.fog; Hints = s.hints; PanelOpen = s.panel;
        }
    }
}
