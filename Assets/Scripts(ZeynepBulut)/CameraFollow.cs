using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;

    [Header("Takip")]
    [Tooltip("Karakterin ekrandaki konumu (pozitif X = karakter biraz solda kalır, önü daha çok görünür)")]
    [SerializeField] private Vector2 offset = new Vector2(2f, 1.5f);
    [Tooltip("Ne kadar çabuk yetişsin (büyük = sıkı takip)")]
    [SerializeField] private float followSpeed = 6f;
    [Tooltip("Karakter bu kadar yukarı/aşağı gitmeden kamera dikeyde kıpırdamaz")]
    [SerializeField] private float verticalDeadZone = 1f;

    [Header("Harita sınırları (kamera bunların dışını göstermez)")]
    [SerializeField] private bool useBounds = true;
    [SerializeField] private Vector2 boundsMin = new Vector2(-1f, -3f);
    [SerializeField] private Vector2 boundsMax = new Vector2(61f, 10f);

    [Header("Pixel art")]
    [Tooltip("Kamerayı piksel ızgarasına oturtur, sprite'lar titremez")]
    [SerializeField] private bool pixelSnap = true;
    [SerializeField] private float pixelsPerUnit = 32f;

    private Camera cam;
    private float targetY;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void OnEnable() => PlaybackState.OnReset += SnapToTarget;
    private void OnDisable() => PlaybackState.OnReset -= SnapToTarget;

    private void Start() => SnapToTarget();

    public void SnapToTarget()
    {
        if (target == null) return;
        targetY = target.position.y + offset.y;
        Vector3 p = Clamp(new Vector3(target.position.x + offset.x, targetY, transform.position.z));
        transform.position = Snap(p);
    }

    private void LateUpdate()
    {
        if (target == null) return;

        float wantY = target.position.y + offset.y;
        if (Mathf.Abs(wantY - targetY) > verticalDeadZone)
            targetY = wantY - Mathf.Sign(wantY - targetY) * verticalDeadZone;

        Vector3 want = Clamp(new Vector3(target.position.x + offset.x, targetY, transform.position.z));
        float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        Vector3 cur = transform.position;
        Vector3 p = new Vector3(Mathf.Lerp(cur.x, want.x, t), Mathf.Lerp(cur.y, want.y, t), cur.z);
        transform.position = Snap(p);
    }

    private Vector3 Clamp(Vector3 p)
    {
        if (!useBounds || cam == null) return p;
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        float minX = boundsMin.x + halfW, maxX = boundsMax.x - halfW;
        float minY = boundsMin.y + halfH, maxY = boundsMax.y - halfH;
        p.x = minX > maxX ? (boundsMin.x + boundsMax.x) * 0.5f : Mathf.Clamp(p.x, minX, maxX);
        p.y = minY > maxY ? (boundsMin.y + boundsMax.y) * 0.5f : Mathf.Clamp(p.y, minY, maxY);
        return p;
    }

    private Vector3 Snap(Vector3 p)
    {
        if (!pixelSnap || pixelsPerUnit <= 0f) return p;
        p.x = Mathf.Round(p.x * pixelsPerUnit) / pixelsPerUnit;
        p.y = Mathf.Round(p.y * pixelsPerUnit) / pixelsPerUnit;
        return p;
    }

    private void OnDrawGizmosSelected()
    {
        if (!useBounds) return;
        Gizmos.color = Color.green;
        Vector3 c = new Vector3((boundsMin.x + boundsMax.x) * 0.5f, (boundsMin.y + boundsMax.y) * 0.5f, 0f);
        Vector3 s = new Vector3(boundsMax.x - boundsMin.x, boundsMax.y - boundsMin.y, 0f);
        Gizmos.DrawWireCube(c, s);
    }
}