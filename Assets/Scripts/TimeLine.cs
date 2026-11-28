using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Android.Gradle;
using UnityEngine;
using UnityEngine.UI;

public class TimeLine : MonoBehaviour
{
    public Slider timeLine;
    [SerializeField]
    TimeCountingController timeCountingController;
    float time;
    public EylemKomutu[] calistirilacakDizi;
    public float maxCount;
    public bool stoping;
    public static TimeLine Instance { get; private set; }
    public List<TimeBlockData> blocks = new List<TimeBlockData>();
    public GameObject bekleBlockPrefab;
    public GameObject TimeParent;
    public bool silmeModuAktif = false;
    public enum EylemTipi
    {
        Bekle,
        Yuru,
        Zipla,
    }
    public struct EylemKomutu
    {
        public EylemTipi eylem;
        public float sure; 
    }
    public void SilmeModunuDegistir()
    {
        silmeModuAktif = !silmeModuAktif;

        
        Debug.Log("Silme Modu: " + (silmeModuAktif ? "AÇIK" : "KAPALI"));
    }
    public void BloguSil(TimeBlock silinecekBlok)
    {
        if (silinecekBlok == null) return;

        // 1. Önce veri listesinden çıkar
        if (blocks.Contains(silinecekBlok.myData))
        {
            blocks.Remove(silinecekBlok.myData);
        }

        // 2. Sahnedeki görsel GameObject'i yok et
        Destroy(silinecekBlok.gameObject);

    }
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }
    private void Start()
    {
        BlockEkle(bekleBlockPrefab, 0.5f, 0);
        BlockEkle(bekleBlockPrefab, 0.5f, 3);

        timeLine.maxValue = maxCount;
    }
    void Update()
    {
        if (stoping) return;
        timeLine.value = time;
        if (maxCount > time)
        {
            time += Time.deltaTime;
            Debug.Log(time);
        }
        else
        {
            Debug.Log("çalıştı");
            stoping = true;
            time = 0;


        }

        
    }
    public void StartingButtonPressed()
    {
        if (stoping==false)
        {
            return;
        }
        if (!TimelineTamamenDoluMu())
        {
            Debug.LogWarning("Timeline üzerinde boş alanlar var!");
            return;
        }

        // 1. Sıralı diziyi üret
        EylemKomutu[] komutlar = EylemDizisiOlustur();

        // 2. Konsolda sırayı doğrula
        for (int i = 0; i < komutlar.Length; i++)
        {
            Debug.Log($"{i + 1}. Sıra -> Eylem: {komutlar[i].eylem}, Süre: {komutlar[i].sure:F1} sn");
        }

        // 3. Karakter script'ine gönder veya Coroutine ile sırayla çalıştır
        StartCoroutine(KomutlariUygula(komutlar));


    }
    private IEnumerator KomutlariUygula(EylemKomutu[] komutlar)
    {
        foreach (EylemKomutu komut in komutlar)
        {
            // Burada karakterin ilgili hareketini başlat (Örn: karakter.HareketEt(komut.eylem);)
            Debug.Log($"Şu an yapılıyor: {komut.eylem} ({komut.sure} saniye boyunca)");

            // Bloğun süresi kadar bekle, bitince otomatik sıradaki dizi elemanına geçer
            yield return new WaitForSeconds(komut.sure);
        }

        Debug.Log("Tüm timeline tamamlandı!");
    }
    public float getCurrentTime()
    {
        return time;
    }
    public void BlockEkle(GameObject prefab,float duration,float startingMinutes)
    {
        
        GameObject block = GameObject.Instantiate(prefab, TimeParent.transform);
        TimeBlockData tmData1 = new TimeBlockData();
        tmData1.baslangicSaniyesi = startingMinutes;
        tmData1.saniye = duration;
        tmData1.bitisSaniyesi = startingMinutes+duration;
        tmData1.eylem = EylemTipi.Bekle;
        block.GetComponent<TimeBlock>().myData = tmData1;
        blocks.Add(tmData1);
    }
    public float SonrakiBlokBaslangiciniBul(TimeBlockData mevcutBlok)
    {
        float enYakinSinir = maxCount;

        foreach (TimeBlockData digerBlok in blocks)
        {
            // Kendisini kontrol etmeyi atla
            if (digerBlok == mevcutBlok) continue;

            // Diğer blok bizim bloğumuzdan sonra (veya tam bittiği yerde) başlıyorsa
            if (digerBlok.baslangicSaniyesi >= mevcutBlok.baslangicSaniyesi)
            {
                // Şimdiye kadar bulduğumuz en yakın sınırdan daha soldaysa güncelle
                if (digerBlok.baslangicSaniyesi < enYakinSinir)
                {
                    enYakinSinir = digerBlok.baslangicSaniyesi;
                }
            }
        }

        return enYakinSinir;
    }
    public float OncekiBlokBitisiniBul(TimeBlockData mevcutBlok)
    {
        float enYakinSinir = 0f;

        foreach (TimeBlockData digerBlok in blocks)
        {
            // Kendisini kontrol etmeyi atla
            if (digerBlok == mevcutBlok) continue;

            // Diğer blok bizim bloğumuzdan önce (veya tam başladığı yerde) bitiyorsa
            if (digerBlok.bitisSaniyesi <= mevcutBlok.baslangicSaniyesi)
            {
                // Şimdiye kadar bulduğumuz en yakın sınırdan daha sağdaysa güncelle
                if (digerBlok.bitisSaniyesi > enYakinSinir)
                {
                    enYakinSinir = digerBlok.bitisSaniyesi;
                }
            }
        }

        return enYakinSinir;
    }
    public bool AralikUygunMu(float baslangic, float bitis)
    {
        // Timeline sınırlarının dışına taşıyorsa uygun değildir
        if (baslangic < -0.001f || bitis > maxCount + 0.001f)
            return false;

        foreach (TimeBlockData blok in blocks)
        {
            // İki aralığın çakışma kontrolü (Sıfır boşlukla yan yana gelmeye izin verir)
            if (baslangic < blok.bitisSaniyesi - 0.001f && bitis > blok.baslangicSaniyesi + 0.001f)
            {
                return false; // Çakışma var!
            }
        }

        return true; // Tamamen boş ve uygun
    }
    public bool TimelineTamamenDoluMu(float izinVerilenMaksimumBosluk = 0.05f)
    {
        // 1. Hiç blok yoksa kesinlikle boştur
        if (blocks == null || blocks.Count == 0)
            return false;

        // 2. Blokları başlangıç saniyesine göre soldan sağa sırala
        var siraliBloklar = blocks.OrderBy(b => b.baslangicSaniyesi).ToList();

        float kontrolEdilenZaman = 0f;

        foreach (TimeBlockData blok in siraliBloklar)
        {
            // Kontrol ettiğimiz nokta ile sıradaki bloğun başlangıcı arasında boşluk var mı?
            if (blok.baslangicSaniyesi - kontrolEdilenZaman > izinVerilenMaksimumBosluk)
            {
                return false; // Arada boşluk bulundu!
            }

            // Kontrol noktasını bu bloğun bitişine ilerlet
            if (blok.bitisSaniyesi > kontrolEdilenZaman)
            {
                kontrolEdilenZaman = blok.bitisSaniyesi;
            }
        }

        // 3. Son bloktan sonra timeline sonuna (maxCount) kadar boşluk kalmış mı?
        if (maxCount - kontrolEdilenZaman > izinVerilenMaksimumBosluk)
        {
            return false; // Sonda boşluk kaldı!
        }

        // Hiçbir yerde boşluk yok, timeline tamamen dolu!
        return true;
    }
    public EylemKomutu[] EylemDizisiOlustur()
    {
        // 1. Blokları başlangıç saniyesine göre küçükten büyüğe (soldan sağa) sırala
        var siraliBloklar = blocks.OrderBy(b => b.baslangicSaniyesi).ToList();

        // 2. Blok sayısı kadar elemanlı dizi oluştur
        EylemKomutu[] dizi = new EylemKomutu[siraliBloklar.Count];

        // 3. Her bloğun eylem tipini ve net süresini diziye aktar
        for (int i = 0; i < siraliBloklar.Count; i++)
        {
            dizi[i] = new EylemKomutu
            {
                eylem = siraliBloklar[i].eylem,
                // Uzatma/taşıma sonrası en güncel süreyi garantilemek için farkı alıyoruz
                sure = siraliBloklar[i].bitisSaniyesi - siraliBloklar[i].baslangicSaniyesi
            };
        }

        calistirilacakDizi = dizi;
        return dizi;
    }


}
