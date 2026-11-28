using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;

public class BlockUzat : MonoBehaviour ,IBeginDragHandler, IDragHandler   
{
    [Header("Referanslar")]
    public RectTransform blokRect;       // Uzatılacak ana blok (Parent)
    public RectTransform timelineAlani;
    [Header("Zaman ve Snapping Ayarları")]
    public float maxDuration = 1f;      // Timeline'ın toplam süresi (saniye)
    public float snapAdimi = 1f;         // Kaçar saniyeye kilitleneceği (Örn: 1f veya 0.5f)
    public float minimumSure = 1f;
    public void OnBeginDrag(PointerEventData eventData)
    {
        // Uzatırken bloğun diğer blokların üstünde görünmesi için en öne al
        blokRect.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        // 1. Farenin timelineAlani içindeki yerel (local) X koordinatını bul
        Vector2 yerelFarePos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            timelineAlani,
            eventData.position,
            eventData.pressEventCamera,
            out yerelFarePos
        );
        // 2. Timeline'ın toplam genişliğini al ve farenin sol kenardan ne kadar uzakta olduğunu bul
        float toplamGenislik = timelineAlani.rect.width;
        float solKenardanMesafe = yerelFarePos.x + (toplamGenislik * timelineAlani.pivot.x);

        // 3. Piksel mesafesini saniyeye çevir
        float hamSaniye = (solKenardanMesafe / toplamGenislik) * maxDuration;
        // 4. SNAPPING: En yakın snapAdimi katına yuvarla (Örn: 3.38 -> 3.0 veya 3.5)
        float kilitliBitisSaniyesi = Mathf.Round(hamSaniye / snapAdimi) * snapAdimi;
        Debug.Log(kilitliBitisSaniyesi);

        TimeBlock tb = transform.parent.GetComponent<TimeBlock>();
        float ustSinir = TimeLine.Instance.SonrakiBlokBaslangiciniBul(tb.myData);

        // 5. Sınır Kontrolü: Minimum süreden küçük olamaz ve maxDuration'ı geçemez
        kilitliBitisSaniyesi = Mathf.Clamp(
        kilitliBitisSaniyesi,
        tb.myData.baslangicSaniyesi + minimumSure,
        ustSinir
    );
        Debug.Log("kbs"+kilitliBitisSaniyesi);
        // 6. Yeni süreyi kaydet ve bloğun genişliğini güncelle
        tb.myData.bitisSaniyesi = kilitliBitisSaniyesi;
        float yeniSure = kilitliBitisSaniyesi - tb.myData.baslangicSaniyesi;
        float yeniPikselGenisligi = (yeniSure / maxDuration) * toplamGenislik;

        blokRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, yeniPikselGenisligi);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        minimumSure = 0.5f;    
        timelineAlani = GameObject.FindGameObjectWithTag("Time").GetComponent<RectTransform>();
        blokRect = gameObject.transform.parent as RectTransform;
        maxDuration = TimeLine.Instance.maxCount;
        snapAdimi = /*(0.1f * (timelineAlani.rect.width)) / maxDuration*/ 0.1f;
        Debug.Log("snap" + snapAdimi);

    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
