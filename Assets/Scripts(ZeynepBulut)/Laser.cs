using UnityEngine;
//lazerde

[RequireComponent(typeof(Collider2D))]
public class Laser : MonoBehaviour
{
    [Header("Timing (saniye)")]
    [SerializeField] private float openDuration = 2f;
    [SerializeField] private float closedDuration = 1f;
    [SerializeField] private float startOffset = 0f;   
    [SerializeField] private bool startOpen = true;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer beamSprite; 

    private Collider2D col;
    private float timer;
    private bool isOpen;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
        if (beamSprite == null) beamSprite = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        PlaybackState.OnReset += ResetState;
        ResetState();
    }

    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    private void ResetState()
    {
        isOpen = startOpen;
        timer = 0f;
        Apply();
        Advance(startOffset);
    }

    private void Update()
    {
        if (!PlaybackState.IsPlaying) return;
        Advance(Time.deltaTime);
    }

    private void Advance(float dt)
    {
        timer += dt;
        while (true)
        {
            float limit = isOpen ? openDuration : closedDuration;
            if (limit <= 0f || timer < limit) break;
            timer -= limit;
            isOpen = !isOpen;
            Apply();
        }
    }

    private void Apply()
    {
        col.enabled = isOpen;
        if (beamSprite != null) beamSprite.enabled = isOpen;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!isOpen) return;
        var player = other.GetComponentInParent<IPlayerActor>();
        if (player != null) player.Die();
    }
}
