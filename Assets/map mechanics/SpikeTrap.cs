using UnityEngine;

public class SpikeTrap : MonoBehaviour
{
    public enum Mode { Timed, Trigger }
    public enum State { Closed, Armed, Open, Retracting }

    [SerializeField] private Mode mode = Mode.Timed;

    [Header("Timed mode (saniye)")]
    [SerializeField] private float closedDuration = 2f;
    [SerializeField] private float warningDuration = 0.5f;   
    [SerializeField] private float openDuration = 1.5f;
    [SerializeField] private float startOffset = 0f;         
    [SerializeField] private bool startOpen = false;

    [Header("Trigger mode")]
    [SerializeField] private Vector2 detectionSize = new Vector2(3f, 2f);
    [SerializeField] private Vector2 detectionOffset = new Vector2(0f, 1f);
    [SerializeField] private bool retractInTriggerMode = false;
    [SerializeField] private float retractAfter = 1.5f;

    [Header("Extend")]
    [SerializeField] private Transform visual;
    [SerializeField] private Collider2D hazard;
    [SerializeField] private Vector2 extendOffset = new Vector2(0f, 0.6f);
    [SerializeField] private float extendSpeed = 12f;

    [Header("State Visual")]
    [SerializeField] private SpriteRenderer spikeSprite;          
    [SerializeField] private Color closedColor = new Color(0.5f, 0.5f, 0.5f);
    [SerializeField] private Color armedColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color openColor = new Color(1f, 0.2f, 0.2f);
    [SerializeField] private Sprite closedSprite;                 
    [SerializeField] private Sprite openSprite;                   
    [SerializeField] private bool hideWhenClosed = false;

    private Vector3 retractedPos, extendedPos;
    private State state;
    private float stateTimer;

    public State CurrentState => state;
    public bool IsOpen => state == State.Open;

    private void Awake()
    {
        if (visual == null) visual = transform;
        if (spikeSprite == null) spikeSprite = visual.GetComponentInChildren<SpriteRenderer>();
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
        if (mode == Mode.Timed && startOpen)
        {
            visual.localPosition = extendedPos;
            SetState(State.Open);
        }
        else
        {
            visual.localPosition = retractedPos;
            SetState(State.Closed);
        }
        if (mode == Mode.Timed) stateTimer = startOffset;
    }

    private void Update()
    {
        if (!PlaybackState.IsPlaying) return;
        stateTimer += Time.deltaTime;

        switch (state)
        {
            case State.Closed:
                bool shouldArm = mode == Mode.Timed ? stateTimer >= closedDuration : PlayerInZone();
                if (shouldArm) SetState(State.Armed);
                break;

            case State.Armed:
                float delay = mode == Mode.Timed ? warningDuration : 0.1f;
                if (stateTimer < delay) break;
                if (MoveVisual(extendedPos)) SetState(State.Open);
                break;

            case State.Open:
                if (hazard != null && CheckHazard()) return;
                bool shouldClose = mode == Mode.Timed
                    ? stateTimer >= openDuration
                    : retractInTriggerMode && stateTimer >= retractAfter;
                if (shouldClose) SetState(State.Retracting);
                break;

            case State.Retracting:
                if (MoveVisual(retractedPos)) SetState(State.Closed);
                break;
        }
    }

    private bool MoveVisual(Vector3 target)
    {
        visual.localPosition = Vector3.MoveTowards(visual.localPosition, target, extendSpeed * Time.deltaTime);
        return (visual.localPosition - target).sqrMagnitude < 0.0001f;
    }

    private void SetState(State s)
    {
        state = s;
        stateTimer = 0f;
        if (hazard != null) hazard.enabled = s == State.Open;

        if (spikeSprite == null) return;
        bool closedLook = s == State.Closed || s == State.Retracting;
        spikeSprite.enabled = !(hideWhenClosed && s == State.Closed);
        spikeSprite.color = closedLook ? closedColor : s == State.Armed ? armedColor : openColor;
        Sprite sp = s == State.Open ? openSprite : closedSprite;
        if (sp != null) spikeSprite.sprite = sp;
    }

    private bool PlayerInZone()
    {
        Vector2 center = (Vector2)transform.position + detectionOffset;
        foreach (var h in Physics2D.OverlapBoxAll(center, detectionSize, 0f))
            if (h.GetComponentInParent<IPlayerActor>() != null) return true;
        return false;
    }

    private bool CheckHazard()
    {
        Bounds b = hazard.bounds;
        foreach (var h in Physics2D.OverlapBoxAll(b.center, b.size, 0f))
        {
            var player = h.GetComponentInParent<IPlayerActor>();
            if (player != null && !player.IsDashing)
            {
                player.Die();
                return true;
            }
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        if (mode != Mode.Trigger) return;
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireCube((Vector2)transform.position + detectionOffset, detectionSize);
    }
}