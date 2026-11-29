using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class TimeLine : MonoBehaviour
{
    public Slider timeLine;
    [SerializeField] TimeCountingController timeCountingController;
    float time;

    [Header("Kanal Dizileri (Inspector'dan Kontrol İçin)")]
    public EylemKomutu[] calistirilacakDiziKanal1;
    public EylemKomutu[] calistirilacakDiziKanal2;
    public EylemKomutu[] calistirilacakDiziKanal3;

    public float maxCount;
    public bool stoping = true;
    public static TimeLine Instance { get; private set; }

    [Header("3 Kanal Listeleri ve Parentları")]
    public List<TimeBlockData> channel1Blocks = new List<TimeBlockData>();
    public List<TimeBlockData> channel2Blocks = new List<TimeBlockData>();
    public List<TimeBlockData> channel3Blocks = new List<TimeBlockData>();

    public GameObject TimeParent1; // 1. Kanal (Yürü / Bekle)
    public GameObject TimeParent2; // 2. Kanal (Zıpla)
    public GameObject TimeParent3; // 3. Kanal (Yerçekimi + / Yerçekimi -)

    public GameObject bekleBlockPrefab;
    public bool silmeModuAktif = false;

    public enum EylemTipi
    {
        Bekle,
        Yuru,
        Zipla,
        YercekimiArti,
        YercekimiEksi,
        BlokItme,
        Atilma
    }

    [System.Serializable]
    public struct EylemKomutu
    {
        public EylemTipi eylem;
        public float sure;
        public float baslangicSaniyesi;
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
        timeLine.maxValue = maxCount;
    }

    void Update()
    {
        if (stoping) return;
        timeLine.value = time;
        if (maxCount > time)
        {
            time += Time.deltaTime;
        }
        else
        {
            Debug.Log("Timeline tamamlandı");
            stoping = true;
            time = 0;
        }
    }

    // İlgili kanalın (0, 1 veya 2) listesini döndüren yardımcı metot
    public List<TimeBlockData> GetChannelList(int channelIndex)
    {
        switch (channelIndex)
        {
            case 0: return channel1Blocks;
            case 1: return channel2Blocks;
            case 2: return channel3Blocks;
            default: return channel1Blocks;
        }
    }

    public GameObject GetChannelParent(int channelIndex)
    {
        switch (channelIndex)
        {
            case 0: return TimeParent1;
            case 1: return TimeParent2;
            case 2: return TimeParent3;
            default: return TimeParent1;
        }
    }

    public void SilmeModunuDegistir()
    {
        silmeModuAktif = !silmeModuAktif;
        Debug.Log("Silme Modu: " + (silmeModuAktif ? "AÇIK" : "KAPALI"));
    }

    public void BloguSil(TimeBlock silinecekBlok)
    {
        if (silinecekBlok == null) return;

        List<TimeBlockData> hedefListe = GetChannelList(silinecekBlok.myData.channelIndex);

        if (hedefListe.Contains(silinecekBlok.myData))
        {
            hedefListe.Remove(silinecekBlok.myData);
        }

        Destroy(silinecekBlok.gameObject);
    }

    public void StartingButtonPressed()
    {
        if (!stoping) return;

        // Yalnızca 1. Kanalın (Yürüme / Bekleme) tamamen dolu olması zorunlu
        if (!TimelineTamamenDoluMu(0))
        {
            Debug.LogWarning("1. Kanal (Yürüme/Bekleme) üzerinde boş alanlar var! Başlatmak için 1. kanalı doldurun.");
            return;
        }
        PlayerMovement.Instance.ResetPlayer();

        stoping = false;

        // 3 kanal için ayrı komut dizileri oluştur
        EylemKomutu[] komutlar1 = EylemDizisiOlustur(0);
        EylemKomutu[] komutlar2 = EylemDizisiOlustur(1);
        EylemKomutu[] komutlar3 = EylemDizisiOlustur(2);
        Debug.Log(komutlar1);
        Debug.Log(komutlar2);
        Debug.Log(komutlar3);


        // 3 Coroutine'i AYNI ANDA başlat
        StartCoroutine(KomutlariUygula(komutlar1, 1));
        StartCoroutine(KomutlariUygula(komutlar2, 2));
        StartCoroutine(KomutlariUygula(komutlar3, 3));
    }

    private IEnumerator KomutlariUygula(EylemKomutu[] komutlar, int kanalNo)
    {
        float gecenZaman = 0f;
        foreach (EylemKomutu komut in komutlar)
        {
            // Burada karakter/fizik yöneticisine eylemi iletebilirsin:
            // Örn: YercekimiArti -> yerçekimini normal/pozitif yap, YercekimiEksi -> yerçekimini tersine çevir
            float boslukSuresi = komut.baslangicSaniyesi - gecenZaman;
            if (boslukSuresi > 0.001f)
            {
                yield return new WaitForSeconds(boslukSuresi);
                gecenZaman += boslukSuresi;
            }
            switch (komut.eylem)
            {
                case EylemTipi.Yuru:
                    PlayerMovement.Instance.ToggleMove();
                    PlayerMovement.Instance.ToggleMoveInDirection(PlayerMovement.Instance.duration);
                    Debug.Log("yürüdü--------------");
                    break;

                case EylemTipi.Bekle:
                    PlayerMovement.Instance.SetWaiting(true);
                    Debug.Log("bekledi---------------");

                    break;

                case EylemTipi.Zipla:
                    PlayerMovement.Instance.StartJump();
                    Debug.Log("Zıpladı--------------------s");

                    break;
                    
                case EylemTipi.YercekimiArti:
                    PlayerMovement.Instance.GravityArti();
                    break;

                case EylemTipi.YercekimiEksi:
                    PlayerMovement.Instance.GravityEksi();
                    break;

                case EylemTipi.BlokItme:
                   // PlayerMovement.Instance.ToggleMove();
                   // PlayerMovement.Instance.ToggleMoveInDirection(PlayerMovement.Instance.duration);
                    PlayerMovement.Instance.SetUsing(true);
                    break;
                case EylemTipi.Atilma:
                    PlayerMovement.Instance.TriggerDash();
                    break;

                default:
                    Debug.LogWarning($"Tanımsız eylem tipi: {komut.eylem}");
                    break;
            }
            Debug.Log($"[Kanal {kanalNo}] Şu an yapılıyor: {komut.eylem} ({komut.sure:F1} sn)");
            
            yield return new WaitForSeconds(komut.sure);
            gecenZaman += komut.sure;
        }

        Debug.Log($"[Kanal {kanalNo}] Tüm komutlar tamamlandı!");
    }
    
    public float getCurrentTime()
    {
        return time;
    }

    public void BlockEkle(GameObject prefab, float duration, float startingMinutes, int channelIndex, EylemTipi eylem = EylemTipi.Bekle)
    {
        GameObject hedefParent = GetChannelParent(channelIndex);
        List<TimeBlockData> hedefListe = GetChannelList(channelIndex);

        GameObject block = Instantiate(prefab, hedefParent.transform);
        TimeBlockData tmData = new TimeBlockData
        {
            channelIndex = channelIndex,
            baslangicSaniyesi = startingMinutes,
            saniye = duration,
            bitisSaniyesi = startingMinutes + duration,
            eylem = eylem
        };

        block.GetComponent<TimeBlock>().myData = tmData;
        hedefListe.Add(tmData);
    }

    public float SonrakiBlokBaslangiciniBul(TimeBlockData mevcutBlok)
    {
        float enYakinSinir = maxCount;
        List<TimeBlockData> hedefListe = GetChannelList(mevcutBlok.channelIndex);

        foreach (TimeBlockData digerBlok in hedefListe)
        {
            if (digerBlok == mevcutBlok) continue;

            if (digerBlok.baslangicSaniyesi >= mevcutBlok.baslangicSaniyesi)
            {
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
        List<TimeBlockData> hedefListe = GetChannelList(mevcutBlok.channelIndex);

        foreach (TimeBlockData digerBlok in hedefListe)
        {
            if (digerBlok == mevcutBlok) continue;

            if (digerBlok.bitisSaniyesi <= mevcutBlok.baslangicSaniyesi)
            {
                if (digerBlok.bitisSaniyesi > enYakinSinir)
                {
                    enYakinSinir = digerBlok.bitisSaniyesi;
                }
            }
        }
        return enYakinSinir;
    }

    public bool AralikUygunMu(float baslangic, float bitis, int channelIndex)
    {
        if (baslangic < -0.001f || bitis > maxCount + 0.001f)
            return false;

        List<TimeBlockData> hedefListe = GetChannelList(channelIndex);

        foreach (TimeBlockData blok in hedefListe)
        {
            if (baslangic < blok.bitisSaniyesi - 0.001f && bitis > blok.baslangicSaniyesi + 0.001f)
            {
                return false;
            }
        }
        return true;
    }

    public bool TimelineTamamenDoluMu(int channelIndex, float izinVerilenMaksimumBosluk = 0.05f)
    {
        List<TimeBlockData> hedefListe = GetChannelList(channelIndex);

        if (hedefListe == null || hedefListe.Count == 0)
            return false;

        var siraliBloklar = hedefListe.OrderBy(b => b.baslangicSaniyesi).ToList();
        float kontrolEdilenZaman = 0f;

        foreach (TimeBlockData blok in siraliBloklar)
        {
            if (blok.baslangicSaniyesi - kontrolEdilenZaman > izinVerilenMaksimumBosluk)
                return false;

            if (blok.bitisSaniyesi > kontrolEdilenZaman)
                kontrolEdilenZaman = blok.bitisSaniyesi;
        }

        if (maxCount - kontrolEdilenZaman > izinVerilenMaksimumBosluk)
            return false;

        return true;
    }

    public EylemKomutu[] EylemDizisiOlustur(int channelIndex)
    {
        List<TimeBlockData> hedefListe = GetChannelList(channelIndex);
        var siraliBloklar = hedefListe.OrderBy(b => b.baslangicSaniyesi).ToList();

        EylemKomutu[] dizi = new EylemKomutu[siraliBloklar.Count];

        for (int i = 0; i < siraliBloklar.Count; i++)
        {
            dizi[i] = new EylemKomutu
            {
                eylem = siraliBloklar[i].eylem,
                baslangicSaniyesi = siraliBloklar[i].baslangicSaniyesi,
                sure = siraliBloklar[i].bitisSaniyesi - siraliBloklar[i].baslangicSaniyesi
            };
        }

        if (channelIndex == 0) calistirilacakDiziKanal1 = dizi;
        else if (channelIndex == 1) calistirilacakDiziKanal2 = dizi;
        else calistirilacakDiziKanal3 = dizi;

        return dizi;
    }
}