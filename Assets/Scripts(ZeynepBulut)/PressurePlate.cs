using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider2D))]
public class PressurePlate : MonoBehaviour
{
    [Header("Hedefler")]
    [SerializeField] private Door[] doors;
    [Tooltip("IActivatable uygulayan component'ler (ör. PlateToggle). Olmayanlar Inspector'da temizlenir.")]
    [SerializeField] private MonoBehaviour[] targets;

    [Header("Kim basabilir")]
    [SerializeField] private bool acceptPlayer = true;
    [SerializeField] private bool acceptBox = true;
    [Tooltip("Kutu sadece ortası plakanın üstündeyse sayılır (kenarı değince basılmaz)")]
    [SerializeField] private bool boxCenterMustBeOnPlate = true;

    [Header("Davranış")]
    [Tooltip("Bir kez basılınca reset'e kadar basılı kalır")]
    [SerializeField] private bool stayPressed = false;
    [Tooltip("Kutu plakanın ortasına gelince oraya oturur ve reset'e kadar itilemez")]
    [SerializeField] private bool lockBoxOnPlate = true;
    [Tooltip("Kutunun ortası plakanın ortasına bu kadar (birim) yaklaşınca oturur")]
    [SerializeField] private float snapRange = 0.15f;

    [Header("Görsel (opsiyonel)")]
    [SerializeField] private Transform visual;
    [SerializeField] private Vector2 pressedOffset = new Vector2(0f, -0.1f);
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite upSprite;
    [SerializeField] private Sprite downSprite;

    [Header("Olaylar (ses, efekt)")]
    public UnityEvent onPressed;
    public UnityEvent onReleased;

    private Collider2D col;
    private ContactFilter2D filter;
    private readonly List<Collider2D> hits = new List<Collider2D>();
    private readonly Dictionary<MovableBox, float> lastBoxX = new Dictionary<MovableBox, float>();
    private readonly HashSet<MovableBox> seenBoxes = new HashSet<MovableBox>();
    private readonly List<MovableBox> staleBoxes = new List<MovableBox>();
    private bool pressed;
    private Vector3 visualStart;

    public bool IsPressed => pressed;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
        filter = new ContactFilter2D();
        filter.useTriggers = false;          
        if (visual != null) visualStart = visual.localPosition;
        ApplyVisual();
    }

        private void OnValidate()
    {
        if (targets == null) return;
        for (int i = 0; i < targets.Length; i++)
        {
            var t = targets[i];
            if (t == null || t is IActivatable) continue;
            // Obje sürüklenince Unity ilk script'i seçer (ör. DirectionWall). Aynı objedeki IActivatable'ı bul.
            var found = t.GetComponent<IActivatable>() as MonoBehaviour;
            if (found != null) targets[i] = found;
            else
            {
                Debug.LogWarning($"{name}: {t.name} objesinde PlateToggle (IActivatable) yok, hedeflerden çıkarıldı.", this);
                targets[i] = null;
            }
        }
    }

    private void OnEnable() => PlaybackState.OnReset += ResetState;
    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    private void ResetState()
    {
        lastBoxX.Clear();
        if (pressed) SetPressed(false);
    }

    private void FixedUpdate()
    {
        bool occupied = false;
        seenBoxes.Clear();
        hits.Clear();
        col.Overlap(filter, hits);

        foreach (var h in hits)
        {
            if (h == null) continue;
            if (acceptPlayer && h.GetComponentInParent<IPlayerActor>() != null) occupied = true;
            if (!acceptBox) continue;
            var box = h.GetComponentInParent<MovableBox>();
            if (box == null || !seenBoxes.Add(box)) continue;
            if (HandleBox(box, h)) occupied = true;
        }

        staleBoxes.Clear();
        foreach (var b in lastBoxX.Keys) if (!seenBoxes.Contains(b)) staleBoxes.Add(b);
        foreach (var b in staleBoxes) lastBoxX.Remove(b);

        if (occupied && !pressed) SetPressed(true);
        else if (!occupied && pressed && !stayPressed) SetPressed(false);
    }

    
    private bool HandleBox(MovableBox box, Collider2D boxCol)
    {
        float plateX = col.bounds.center.x;
        float x = boxCol.bounds.center.x;
        float offset = x - box.Body.position.x;      

        if (lockBoxOnPlate && !box.IsLockedOnPlate)
        {
            bool crossed = lastBoxX.TryGetValue(box, out float prev) &&
                           Mathf.Sign(prev - plateX) != Mathf.Sign(x - plateX);
            if (Mathf.Abs(x - plateX) <= snapRange || crossed)
            {
                box.SnapToPlate(plateX - offset);
                x = plateX;
            }
            lastBoxX[box] = x;
        }

        if (!boxCenterMustBeOnPlate) return true;
        return Mathf.Abs(x - plateX) <= col.bounds.extents.x;
    }

    private void SetPressed(bool value)
    {
        pressed = value;
        if (doors != null)
            foreach (var d in doors)
            {
                if (d == null) continue;
                if (value) d.Activate(); else d.Deactivate();
            }
        if (targets != null)
            foreach (var t in targets)
            {
                if (t is IActivatable a)
                {
                    if (value) a.Activate(); else a.Deactivate();
                }
            }
        ApplyVisual();
        if (value) onPressed?.Invoke(); else onReleased?.Invoke();
    }

    private void ApplyVisual()
    {
        if (visual != null) visual.localPosition = pressed ? visualStart + (Vector3)pressedOffset : visualStart;
        if (spriteRenderer != null)
        {
            var s = pressed ? downSprite : upSprite;
            if (s != null) spriteRenderer.sprite = s;
        }
    }

    private void OnDrawGizmosSelected()
    {
        var c = GetComponent<Collider2D>();
        if (c == null) return;
        Bounds b = c.bounds;
        Gizmos.color = pressed ? Color.green : Color.yellow;
        Gizmos.DrawWireCube(b.center, b.size);
        if (lockBoxOnPlate)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(new Vector3(b.center.x - snapRange, b.max.y + 0.2f), new Vector3(b.center.x - snapRange, b.min.y));
            Gizmos.DrawLine(new Vector3(b.center.x + snapRange, b.max.y + 0.2f), new Vector3(b.center.x + snapRange, b.min.y));
        }
    }
}