using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TimeLine;

public class BlokYerlestirici : MonoBehaviour
{
    [Header("Referanslar")]
    public RectTransform timelineAlani;
    public RectTransform hayaletBlokRect; // Yarı saydam önizleme UI objesi
    public Image hayaletBlokImage;        // Rengini yeşil/kırmızı yapmak için

    [Header("Prefablar")]
    public GameObject yuruPrefab;
    public GameObject beklePrefab;
    public GameObject ziplaPrefab;

    [Header("Ayarlar")]
    public float varsayilanSure = 1f;
    public float snapAdimi = 0.1f;
    public Color uygunRenk = new Color(0.2f, 0.9f, 0.2f, 0.5f);      // Yarı saydam yeşil
    public Color uygunDegilRenk = new Color(0.9f, 0.2f, 0.2f, 0.5f); // Yarı saydam kırmızı

    private GameObject seciliPrefab;
    private EylemTipi seciliEylem;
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

    public void YerlestirmeBaslat(GameObject prefab, EylemTipi eylem)
    {
        seciliPrefab = prefab;
        seciliEylem = eylem;
        yerlestirmeAktif = true;

        hayaletBlokRect.gameObject.SetActive(true);
        hayaletBlokRect.SetAsLastSibling();

        // Hayalet bloğun genişliğini varsayılan süreye göre ayarla
        float genislik = (varsayilanSure / TimeLine.Instance.maxCount) * timelineAlani.rect.width;
        hayaletBlokRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, genislik);
    }

    void Update()
    {
        if (!yerlestirmeAktif) return;

        // Fare cihazı bağlı değilse hata vermemesi için güvenlik kontrolü
        if (Mouse.current == null) return;

        // Sağ tık veya ESC ile yerleştirmeyi iptal et
        bool sagTikBasildi = Mouse.current.rightButton.wasPressedThisFrame;
        bool escBasildi = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        if (sagTikBasildi || escBasildi)
        {
            YerlestirmeyiIptalEt();
            return;
        }

        // Yeni Input System ile farenin ekran pozisyonunu oku
        Vector2 farePozisyonu = Mouse.current.position.ReadValue();

        // 1. Fare timelineAlani dikdörtgeninin içinde mi kontrol et
        bool timelineUzerinde = RectTransformUtility.RectangleContainsScreenPoint(
            timelineAlani,
            farePozisyonu,
            null // Canvas Screen Space - Overlay ise null, Camera ise Camera.main verin
        );

        if (!timelineUzerinde)
        {
            hayaletBlokImage.color = uygunDegilRenk;
            return;
        }

        // 2. Farenin timeline içindeki yerel X konumunu saniyeye çevir
        Vector2 yerelFarePos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            timelineAlani,
            farePozisyonu,
            null,
            out yerelFarePos
        );

        float toplamGenislik = timelineAlani.rect.width;
        float maxDuration = TimeLine.Instance.maxCount;
        float solKenardanMesafe = yerelFarePos.x + (toplamGenislik * timelineAlani.pivot.x);

        // Bloğun tam ortasından tutuyormuş gibi hizalamak için yarım süre çıkar
        float hamBaslangic = ((solKenardanMesafe / toplamGenislik) * maxDuration) - (varsayilanSure * 0.5f);

        // 3. SNAPPING ve Timeline sınırlarına sabitleme
        float kilitliBaslangic = Mathf.Round(hamBaslangic / snapAdimi) * snapAdimi;
        kilitliBaslangic = Mathf.Clamp(kilitliBaslangic, 0f, maxDuration - varsayilanSure);
        float kilitliBitis = kilitliBaslangic + varsayilanSure;

        // 4. Hayalet bloğu farenin olduğu snaped konuma taşı
        float posX = (kilitliBaslangic / maxDuration) * toplamGenislik;
        hayaletBlokRect.anchoredPosition = new Vector2(posX, 0f);

        // 5. Burası uygun mu kontrol et ve rengi güncelle
        bool uygun = TimeLine.Instance.AralikUygunMu(kilitliBaslangic, kilitliBitis);
        hayaletBlokImage.color = uygun ? uygunRenk : uygunDegilRenk;

        // 6. Sol tıklandığında ve yer uygunsa gerçek bloğu oluştur
        if (Mouse.current.leftButton.wasPressedThisFrame && uygun)
        {
            GercekBloguOlustur(kilitliBaslangic, kilitliBitis, posX);
            YerlestirmeyiIptalEt();
        }
    }

    private void GercekBloguOlustur(float baslangic, float bitis, float posX)
    {
        GameObject yeniObj = Instantiate(seciliPrefab, timelineAlani);
        RectTransform rect = yeniObj.GetComponent<RectTransform>();
        TimeBlock tb = yeniObj.GetComponent<TimeBlock>();

        tb.myData = new TimeBlockData
        {
            baslangicSaniyesi = baslangic,
            bitisSaniyesi = bitis,
            saniye = varsayilanSure,
            eylem = seciliEylem
        };
        TimeLine.Instance.blocks.Add(tb.myData);

        float genislik = (varsayilanSure / TimeLine.Instance.maxCount) * timelineAlani.rect.width;
        rect.anchoredPosition = new Vector2(posX, 0f);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, genislik);
    }

    public void YerlestirmeyiIptalEt()
    {
        yerlestirmeAktif = false;
        hayaletBlokRect.gameObject.SetActive(false);
    }
}