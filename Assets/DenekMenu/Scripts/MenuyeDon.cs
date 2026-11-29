using UnityEngine;
using UnityEngine.SceneManagement;

namespace DenekMenuKit
{
    // Oyun sahnesine (herhangi bir nesneye) eklenir:
    //  - sahne açılırken menüdeki ayarları uygular (ana ses, tam ekran, dikey senkron)
    //  - Esc'ye basınca ana menüye döner (önce kısa bir kararma)
    // Kendi Esc / duraklatma ekranınız varsa "Esc Ile Don" kutusunu kapatıp MenuyeDon.Git() çağırabilirsiniz.
    public class MenuyeDon : MonoBehaviour
    {
        [Tooltip("Dönülecek menü sahnesinin adı (Build Settings'te olmalı)")]
        public string menuScene = "AnaMenu";
        [Tooltip("Esc'ye basınca menüye dön")]
        public bool escIleDon = true;
        [Tooltip("Dönmeden önce ekranın kararma süresi (sn)")]
        public float kararma = 0.25f;

        float fade = -1f; static Texture2D black;

        void Awake()
        {
            MenuSettings.Load(); MenuSettings.Apply();
            MenuSettings.MenuScene = menuScene;
        }

        void Update()
        {
            if (fade >= 0f)
            {
                fade += Time.unscaledDeltaTime / Mathf.Max(0.01f, kararma);
                if (fade >= 1f) { fade = -1f; Load(menuScene); }
                return;
            }
            if (escIleDon && MenuInput.Down(MenuKey.Escape))
            {
                if (OyunEsciKullaniyor()) Debug.Log("[DenekMenu] Esc blok yerleştirmeyi iptal etti, menüye dönmek için tekrar basın.");
                else { Debug.Log("[DenekMenu] Esc: menüye dönülüyor (" + menuScene + ")"); fade = kararma > 0f ? 0f : 1f; }
            }
        }

        // 41PlayLab: BlokYerlestirici blok yerleştirirken Esc iptal için kullanılıyor; o sırada menüye dönme.
        // Oyun koduna dokunmamak için alan reflection ile okunur (script yoksa ya da adı değişirse sessizce atlanır).
        static System.Type blokType; static System.Reflection.FieldInfo blokField; static bool blokArandi;
        bool sonKareYerlestirme;

        static bool YerlestirmeAktif()
        {
            if (!blokArandi)
            {
                blokArandi = true;
                foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    blokType = asm.GetType("BlokYerlestirici");
                    if (blokType != null) break;
                }
                if (blokType != null)
                    blokField = blokType.GetField("yerlestirmeAktif", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            }
            if (blokType == null || blokField == null) return false;
            try
            {
                foreach (var o in FindObjectsByType(blokType, FindObjectsSortMode.None))
                    if (o != null && blokField.GetValue(o) is bool b && b) return true;
            }
            catch (System.Exception) { blokField = null; }
            return false;
        }

        bool OyunEsciKullaniyor() => sonKareYerlestirme || YerlestirmeAktif();

        void LateUpdate()
        {
            sonKareYerlestirme = YerlestirmeAktif();
        }

        void OnGUI()
        {
            if (fade < 0f) return;
            if (black == null) { black = new Texture2D(1, 1); black.SetPixel(0, 0, Color.black); black.Apply(); }
            var c = GUI.color; GUI.color = new Color(0, 0, 0, Mathf.Clamp01(fade));
            GUI.depth = -1000; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), black);
            GUI.color = c;
        }

        // kod içinden menüye dönmek için (örn. kendi duraklatma menünüzdeki "Ana Menü" butonu)
        public static void Git()
        {
            Time.timeScale = 1f; AudioListener.pause = false;
            Load(MenuSettings.MenuScene);
        }

        static void Load(string scene)
        {
            Time.timeScale = 1f; AudioListener.pause = false;
            if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
            else Debug.LogError("[DenekMenu] Menü sahnesi bulunamadı: '" + scene + "'. Build Settings'e ekleyin.");
        }
    }
}
