using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SlidingDoor : MonoBehaviour, IActivatable
{
    [Tooltip("Sırayla: door_0 (kapalı) ... door_4 (açık)")]
    [SerializeField] private Sprite[] frames;
    [Tooltip("Saniyede kaç kare (açılma/kapanma hızı)")]
    [SerializeField] private float fps = 12f;
    [Tooltip("Kaç plaka aynı anda basılı olmalı")]
    [SerializeField] private int requiredActivations = 1;
    [Tooltip("Kapı bu kareye gelince geçilebilir olur (0'dan sayılır). Boş bırakırsan son kare.")]
    [SerializeField] private int passableFromFrame = -1;
    [Tooltip("Boşsa bu objedeki Collider2D kullanılır")]
    [SerializeField] private Collider2D blocker;

    private SpriteRenderer sr;
    private int activations;
    private float frame;      
    private float targetFrame;

    public bool IsOpen => activations >= requiredActivations;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (blocker == null) blocker = GetComponent<Collider2D>();
        Snap(0f);
    }

    private void OnEnable() => PlaybackState.OnReset += ResetState;
    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    public void Activate() { activations++; UpdateTarget(); }
    public void Deactivate() { activations = Mathf.Max(0, activations - 1); UpdateTarget(); }

    private void ResetState()
    {
        activations = 0;
        Snap(0f);
    }

    private void UpdateTarget()
    {
        targetFrame = IsOpen ? LastFrame : 0f;
        if (!IsOpen && blocker != null) blocker.enabled = true;
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        if (frame == targetFrame) return;
        frame = Mathf.MoveTowards(frame, targetFrame, fps * Time.deltaTime);
        Show();
    }

    private void Snap(float f)
    {
        frame = targetFrame = f;
        Show();
    }

    private void Show()
    {
        if (frames == null || frames.Length == 0) return;
        int i = Mathf.Clamp(Mathf.FloorToInt(frame + 0.0001f), 0, frames.Length - 1);
        if (frames[i] != null) sr.sprite = frames[i];
        int passFrom = passableFromFrame < 0 ? frames.Length - 1 : Mathf.Min(passableFromFrame, frames.Length - 1);
        if (blocker != null) blocker.enabled = !(IsOpen && i >= passFrom);
    }

    private float LastFrame => frames == null || frames.Length == 0 ? 0f : frames.Length - 1;
}