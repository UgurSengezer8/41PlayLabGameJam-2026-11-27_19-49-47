using UnityEngine;

public class TimeBlock : MonoBehaviour
{
    public TimeBlockData myData;
    float width;
    public RectTransform Parent;

    void Start()
    {
        Parent = GameObject.FindGameObjectWithTag("Time").GetComponent<RectTransform>();
        if (myData!=null)
        {

            ResizeWidth(TimeLine.Instance.maxCount, myData);
            Debug.Log("çalıştı");

        }


    }

    public void ResizeWidth(float maxSecond,TimeBlockData tmData)
    {
        Debug.Log("saniye = "+tmData.saniye);
        Debug.Log("max = " + maxSecond);

        Debug.Log("oran = " + maxSecond / myData.saniye);

        RectTransform rectTransform = GetComponent<RectTransform>();
        rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Parent.rect.width*(myData.saniye/maxSecond));
        rectTransform.anchoredPosition = new Vector2(Parent.rect.width * (myData.baslangicSaniyesi / maxSecond), rectTransform.anchoredPosition.y);
        /*
        float baslangicOrani = tmData.baslangicSaniyesi / maxSecond;
        float bitisOrani = (tmData.baslangicSaniyesi + tmData.saniye) / maxSecond;
        rectTransform.anchorMin = new Vector2(baslangicOrani, 0f);
        rectTransform.anchorMax = new Vector2(bitisOrani, 1f);
        rectTransform.offsetMin = Vector2.zero; // Left = 0, Bottom = 0
        rectTransform.offsetMax = Vector2.zero;*/
        Debug.Log(Parent.rect.width);
    }

}
