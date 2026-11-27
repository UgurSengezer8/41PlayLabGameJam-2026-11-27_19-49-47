using UnityEngine;
//dikende 

public class SpikeTrap : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private Vector2 detectionSize = new Vector2(3f, 2f);
    [SerializeField] private Vector2 detectionOffset = new Vector2(0f, 1f);

    [Header("Extend")]
    [SerializeField] private Transform visual;
    [SerializeField] private Collider2D hazard;
    [SerializeField] private Vector2 extendOffset = new Vector2(0f, 0.6f);
    [SerializeField] private float extendDelay = 0.1f;
    [SerializeField] private float extendSpeed = 12f;
    [SerializeField] private bool retract = false;
    [SerializeField] private float retractAfter = 1.5f;

    private Vector3 retractedPos, extendedPos;
    private bool triggered, extended;
    private float triggerTime, extendedTime;

    private void Awake()
    {
        if (visual == null) visual = transform;
        retractedPos = visual.localPosition;
        extendedPos = retractedPos + (Vector3)extendOffset;
        if (hazard != null) hazard.isTrigger = true;
    }

    private void OnEnable()
    {
        PlaybackState.OnReset += ResetState;
        ResetState();
    }

    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    private void ResetState()
    {
        triggered = extended = false;
        visual.localPosition = retractedPos;
        if (hazard != null) hazard.enabled = false;
    }

    private void Update()
    {
        if (!PlaybackState.IsPlaying) return;

        if (!triggered)
        {
            if (PlayerInZone())
            {
                triggered = true;
                triggerTime = Time.time;
            }
            return;
        }

        if (Time.time - triggerTime < extendDelay) return;

        Vector3 target = (retract && extended && Time.time - extendedTime > retractAfter)
            ? retractedPos : extendedPos;

        visual.localPosition = Vector3.MoveTowards(visual.localPosition, target, extendSpeed * Time.deltaTime);

        bool atExtended = (visual.localPosition - extendedPos).sqrMagnitude < 0.0001f;
        if (!extended && atExtended)
        {
            extended = true;
            extendedTime = Time.time;
            if (hazard != null) hazard.enabled = true;
        }
        else if (extended && retract && (visual.localPosition - retractedPos).sqrMagnitude < 0.0001f)
        {
            ResetState();
        }
    }

    private bool PlayerInZone()
    {
        Vector2 center = (Vector2)transform.position + detectionOffset;
        var hits = Physics2D.OverlapBoxAll(center, detectionSize, 0f);
        foreach (var h in hits)
            if (h.GetComponentInParent<IPlayerActor>() != null) return true;
        return false;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!extended) return;
        var player = other.GetComponentInParent<IPlayerActor>();
        if (player != null && !player.IsDashing) player.Die();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireCube((Vector2)transform.position + detectionOffset, detectionSize);
    }
}
