using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TimeLine;

public class BlokYerlestirici : MonoBehaviour
{
    [Header("3 Kanal Referansları")]
    public RectTransform timelineAlani1; // 1. Kanal (Üst - Yürüme & Bekleme)
    public RectTransform timelineAlani2; // 2. Kanal (Orta - Zıplama)
    public RectTransform timelineAlani3; // 3. Kanal (Alt - Yerçekimi + / Yerçekimi -)
    public RectTransform hayaletBlokRect; // Yarı saydam önizleme UI objesi
    public Image hayaletBlokImage;        // Rengini yeşil/kırmızı yapmak için

    [Header("Prefablar")]
    public GameObject yuruPrefab;
    public GameObject beklePrefab;
    public GameObject ziplaPrefab;
    public GameObject yercekimiArtiPrefab;
    public GameObject yercekimiEksiPrefab;
    public GameObject blokItmePrefab;
    public GameObject atilmaPrefab;

    [Header("Ayarlar")]
    public float varsayilanSure = 1f;
    public float snapAdimi = 0.1f;
    public Color uygunRenk = new Color(0.2f, 0.9f, 0.2f, 0.5f);      // Yarı saydam yeşil
    public Color uygunDegilRenk = new Color(0.9f, 0.2f, 0.2f, 0.5f); // Yarı saydam kırmızı

    private GameObject seciliPrefab;
    private EylemTipi seciliEylem;
    private int hedefKanalIndex; // 0, 1 veya 2
    private bool yerlestirmeAktif = false;

    void Start()
    {
        if (hayaletBlokRect != null)
            hayaletBlokRect.gameObject.SetActive(false);
    }

    // --- BUTONLARIN ONCLICK OLAYLARINA BUNLARI BAĞLA ---
    public void YuruSec() => YerlestirmeBaslat(yuruPrefab, EylemTipi.Yuru);
    public void BekleSec() => YerlestirmeBaslat(beklePrefab, EylemTipi.Bekle);
    public void ZiplaSec() => YerlestirmeBaslat(ziplaPrefab, EylemTipi.Zipla);
    public void YercekimiArtiSec() => YerlestirmeBaslat(yercekimiArtiPrefab, EylemTipi.YercekimiArti);
    public void YercekimiEksiSec() => YerlestirmeBaslat(yercekimiEksiPrefab, EylemTipi.YercekimiEksi);
    public void BlokItmeSec() => YerlestirmeBaslat(blokItmePrefab, EylemTipi.BlokItme);
    public void AtilmaSec() => YerlestirmeBaslat(atilmaPrefab, EylemTipi.Atilma);

    // Hangi eylemin hangi kanala gideceğini belirleyen kural
    private int EylemHangiKanalaAit(EylemTipi eylem)
    {
        switch (eylem)
        {
            case EylemTipi.Yuru:
            case EylemTipi.Bekle:
            case EylemTipi.BlokItme:
                return 0; // 1. Kanal
            case EylemTipi.Zipla:
            case EylemTipi.Atilma:
                return 1; // 2. Kanal
            case EylemTipi.YercekimiArti:
            case EylemTipi.YercekimiEksi:
                return 2; // 3. Kanal
            default:
                return 0;
        }
    }

    private RectTransform GetKanalAlani(int kanalIndex)
    {
        switch (kanalIndex)
        {
            case 0: return timelineAlani1;
            case 1: return timelineAlani2;
            case 2: return timelineAlani3;
            default: return timelineAlani1;
        }
    }

    public void YerlestirmeBaslat(GameObject prefab, EylemTipi eylem)
    {
        seciliPrefab = prefab;
        seciliEylem = eylem;
        hedefKanalIndex = EylemHangiKanalaAit(eylem);
        yerlestirmeAktif = true;

        RectTransform hedefAlan = GetKanalAlani(hedefKanalIndex);

        hayaletBlokRect.SetParent(hedefAlan, false);
        hayaletBlokRect.gameObject.SetActive(true);
        hayaletBlokRect.SetAsLastSibling();

        float genislik = (varsayilanSure / TimeLine.Instance.maxCount) * hedefAlan.rect.width;
        hayaletBlokRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, genislik);
    }

    void Update()
    {
        if (!yerlestirmeAktif) return;
        if (Mouse.current == null) return;

        bool sagTikBasildi = Mouse.current.rightButton.wasPressedThisFrame;
        bool escBasildi = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        if (sagTikBasildi || escBasildi)
        {
            YerlestirmeyiIptalEt();
            return;
        }

        Vector2 farePozisyonu = Mouse.current.position.ReadValue();
        RectTransform aktifAlan = GetKanalAlani(hedefKanalIndex);

        // Fare bu bloğun ait olduğu doğru kanalın üzerinde mi kontrol et
        bool dogruKanalUzerinde = RectTransformUtility.RectangleContainsScreenPoint(aktifAlan, farePozisyonu, null);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            aktifAlan,
            farePozisyonu,
            null,
            out Vector2 yerelFarePos
        );

        float toplamGenislik = aktifAlan.rect.width;
        float maxDuration = TimeLine.Instance.maxCount;
        float solKenardanMesafe = yerelFarePos.x + (toplamGenislik * aktifAlan.pivot.x);

        float hamBaslangic = ((solKenardanMesafe / toplamGenislik) * maxDuration) - (varsayilanSure * 0.5f);

        // SNAPPING ve Timeline sınırlarına sabitleme
        float kilitliBaslangic = Mathf.Round(hamBaslangic / snapAdimi) * snapAdimi;
        kilitliBaslangic = Mathf.Clamp(kilitliBaslangic, 0f, maxDuration - varsayilanSure);
        float kilitliBitis = kilitliBaslangic + varsayilanSure;

        // Hayalet bloğu farenin olduğu snaped konuma taşı
        float posX = (kilitliBaslangic / maxDuration) * toplamGenislik;
        hayaletBlokRect.anchoredPosition = new Vector2(posX, 0f);

        // Hem doğru kanalın üzerindeyse hem de o kanalda boş yer varsa uygun kabul et
        bool aralikBos = TimeLine.Instance.AralikUygunMu(kilitliBaslangic, kilitliBitis, hedefKanalIndex);
        bool uygun = dogruKanalUzerinde && aralikBos;

        hayaletBlokImage.color = uygun ? uygunRenk : uygunDegilRenk;

        // Sol tıklandığında ve yer uygunsa gerçek bloğu oluştur
        if (Mouse.current.leftButton.wasPressedThisFrame && uygun)
        {
            GercekBloguOlustur(kilitliBaslangic, kilitliBitis, posX, hedefKanalIndex, aktifAlan);
            YerlestirmeyiIptalEt();
        }
    }

    private void GercekBloguOlustur(float baslangic, float bitis, float posX, int kanalIndex, RectTransform hedefAlan)
    {
        GameObject yeniObj = Instantiate(seciliPrefab, hedefAlan);
        RectTransform rect = yeniObj.GetComponent<RectTransform>();
        TimeBlock tb = yeniObj.GetComponent<TimeBlock>();

        tb.myData = new TimeBlockData
        {
            channelIndex = kanalIndex,
            baslangicSaniyesi = baslangic,
            bitisSaniyesi = bitis,
            saniye = varsayilanSure,
            eylem = seciliEylem
        };

        TimeLine.Instance.GetChannelList(kanalIndex).Add(tb.myData);

        float genislik = (varsayilanSure / TimeLine.Instance.maxCount) * hedefAlan.rect.width;
        rect.anchoredPosition = new Vector2(posX, 0f);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, genislik);
    }

    public void YerlestirmeyiIptalEt()
    {
        yerlestirmeAktif = false;
        hayaletBlokRect.gameObject.SetActive(false);
    }
}