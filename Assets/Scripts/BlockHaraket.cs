using UnityEngine;
using UnityEngine.EventSystems;

public class BlockHareket : MonoBehaviour, IBeginDragHandler, IDragHandler, IPointerClickHandler
{
    [Header("Referanslar")]
    public RectTransform blokRect;       // Hareket ettirilecek ana blok (Parent)
    public RectTransform timelineAlani;

    [Header("Zaman ve Snapping Ayarları")]
    public float maxDuration = 1f;
    public float snapAdimi = 0.1f;

    private TimeBlock tb;
    private float tutmaFarkiSaniye; // Farenin tıklandığı noktanın bloğun sol ucuna olan saniye farkı

    void Start()
    {
        timelineAlani = GameObject.FindGameObjectWithTag("Time").GetComponent<RectTransform>();
        blokRect = transform.parent as RectTransform;
        tb = transform.parent.GetComponent<TimeBlock>();

        maxDuration = TimeLine.Instance.maxCount;
        snapAdimi = 0.1f;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (TimeLine.Instance.silmeModuAktif) return;
        // Sürüklerken bloğu en öne al
        blokRect.SetAsLastSibling();

        // Tıklanan noktanın saniyesini bulup bloğun başlangıcından çıkar (tuttuğumuz yerden kaymasın)
        float fareSaniyesi = FarePozisyonunuSaniyeyeCevir(eventData);
        tutmaFarkiSaniye = fareSaniyesi - tb.myData.baslangicSaniyesi;
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        // Silme modu açıksa bloğu sil ve işlemi bitir
        if (TimeLine.Instance.silmeModuAktif)
        {
            TimeLine.Instance.BloguSil(tb);
        }
    }   

    public void OnDrag(PointerEventData eventData)
    {
        if (TimeLine.Instance.silmeModuAktif) return;

        float toplamGenislik = timelineAlani.rect.width;
        float blokSuresi = tb.myData.bitisSaniyesi - tb.myData.baslangicSaniyesi;

        // 1. Farenin yeni konumundan tutma farkını çıkararak yeni başlangıç saniyesini bul
        float fareSaniyesi = FarePozisyonunuSaniyeyeCevir(eventData);
        float hamBaslangic = fareSaniyesi - tutmaFarkiSaniye;

        // 2. SNAPPING: En yakın snapAdimi katına yuvarla
        float kilitliBaslangic = Mathf.Round(hamBaslangic / snapAdimi) * snapAdimi;

        // 3. SINIR KONTROLÜ (Sol komşunun bitişi ile sağ komşunun başlangıcı arası)
        float altSinir = TimeLine.Instance.OncekiBlokBitisiniBul(tb.myData);
        float ustSinir = TimeLine.Instance.SonrakiBlokBaslangiciniBul(tb.myData) - blokSuresi;

        kilitliBaslangic = Mathf.Clamp(kilitliBaslangic, altSinir, ustSinir);

        // 4. Veriyi güncelle (Süre sabit, sadece başlangıç ve bitiş kayıyor)
        tb.myData.baslangicSaniyesi = kilitliBaslangic;
        tb.myData.bitisSaniyesi = kilitliBaslangic + blokSuresi;

        // 5. Bloğun UI pozisyonunu güncelle (Width değişmez, sadece X kayar)
        float yeniPosX = (kilitliBaslangic / maxDuration) * toplamGenislik;
        blokRect.anchoredPosition = new Vector2(yeniPosX, blokRect.anchoredPosition.y);
    }

    private float FarePozisyonunuSaniyeyeCevir(PointerEventData eventData)
    {

        Vector2 yerelFarePos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            timelineAlani,
            eventData.position,
            eventData.pressEventCamera,
            out yerelFarePos
        );

        float toplamGenislik = timelineAlani.rect.width;
        float solKenardanMesafe = yerelFarePos.x + (toplamGenislik * timelineAlani.pivot.x);
        return (solKenardanMesafe / toplamGenislik) * maxDuration;
    }
}
