using UnityEngine;
using UnityEngine.SceneManagement;

namespace DenekMenuKit
{
    // 41PlayLab: Level ile başlayan her sahneye (Level01, Level02, ...) MenuyeDon bileşenini oyun açılınca kendisi ekler.
    // Böylece sahne dosyalarına (Umut/Uğur'un düzenlediği .unity'ler) hiç dokunmak gerekmez.
    // Ayrıca o bölümü "son oynanan" olarak kaydeder, menüdeki DEVAM ET oradan açar.
    public static class MenuyeDonOtomatik
    {
        const string Onek = "Level";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Kur()
        {
            SceneManager.sceneLoaded -= SahneAcildi;
            SceneManager.sceneLoaded += SahneAcildi;
        }

        // Play doğrudan bir Level sahnesinde başlatılınca sceneLoaded kaçabilir; sahne yüklendikten sonra bir kez daha kontrol et
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void IlkSahne() => SahneAcildi(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        static void SahneAcildi(Scene sahne, LoadSceneMode mod)
        {
            if (mod != LoadSceneMode.Single) return;
            if (!sahne.name.StartsWith(Onek)) return;
            Debug.Log("[DenekMenu] '" + sahne.name + "' açıldı, Esc ile menüye dönüş ve oyun sesleri hazırlanıyor.");

            MenuSettings.ConsumePendingLevel();      // menüden gelen bölüm bilgisi işlendi
            MenuSettings.SetLastLevel(sahne.name);   // DEVAM ET bu bölümü açsın

            if (Object.FindAnyObjectByType<MenuyeDon>() == null)   // sahnede zaten varsa ekleme
            {
                var go = new GameObject("MenuyeDon (otomatik)");
                SceneManager.MoveGameObjectToScene(go, sahne);
                go.AddComponent<MenuyeDon>();
            }
            if (Object.FindAnyObjectByType<OyunSesleri>() == null)
            {
                var ses = new GameObject("OyunSesleri (otomatik)");
                SceneManager.MoveGameObjectToScene(ses, sahne);
                ses.AddComponent<OyunSesleri>();
            }
        }
    }
}
