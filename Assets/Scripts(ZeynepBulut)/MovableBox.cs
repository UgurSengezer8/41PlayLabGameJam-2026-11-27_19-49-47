using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MovableBox : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;

    [Tooltip("Push() bu kadar saniye çağrılmazsa kutu kendiliğinden durur. 0 = kapalı")]
    [SerializeField] private float pushTimeout = 0.1f;

    private Rigidbody2D rb;
    private Vector2 startPos;

    private bool pushing;
    private float lastPushTime;
    private float lastDir = 1f;

    private bool coasting;
    private float coastDir;
    private float coastRemaining;
    private float coastLastX;
    private int coastFrames;

    public bool IsLockedOnPlate { get; private set; }

    public bool CanBePushed => !IsLockedOnPlate && !coasting;

    public bool IsMoving => pushing || coasting;
    public float LastMoveDir => lastDir;
    public Rigidbody2D Body => rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPos = rb.position;
        LockHorizontal(true);
    }

    private void OnEnable() => PlaybackState.OnReset += ResetState;
    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    private void ResetState()
    {
        pushing = false;
        coasting = false;
        IsLockedOnPlate = false;
        rb.linearVelocity = Vector2.zero;
        rb.position = startPos;
        transform.position = startPos;
        LockHorizontal(true);
    }

    public void LockHorizontal(bool locked)
    {
        rb.constraints = locked
            ? RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation
            : RigidbodyConstraints2D.FreezeRotation;
    }

    public void Push(float dirX)
    {
        if (!CanBePushed || Mathf.Approximately(dirX, 0f)) return;
        lastDir = Mathf.Sign(dirX);
        pushing = true;
        lastPushTime = Time.time;
        LockHorizontal(false);
        rb.linearVelocity = new Vector2(lastDir * moveSpeed, rb.linearVelocity.y);
    }

    public void Stop()
    {
        pushing = false;
        if (coasting) return;                      
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        LockHorizontal(true);
    }

    private void FixedUpdate()
    {
        if (pushing && pushTimeout > 0f && Time.time - lastPushTime > pushTimeout) Stop();

        if (coasting)
        {
            float moved = Mathf.Abs(rb.position.x - coastLastX);
            coastLastX = rb.position.x;
            coastRemaining -= moved;
            coastFrames++;
            bool blocked = coastFrames > 2 && moved < 0.0005f;   
            if (coastRemaining <= 0f || blocked) EndCoast();
            else rb.linearVelocity = new Vector2(coastDir * moveSpeed, rb.linearVelocity.y);
        }
    }

    private void EndCoast()
    {
        coasting = false;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        LockHorizontal(true);
    }

    public void SnapToPlate(float bodyX)
    {
        pushing = false;
        coasting = false;
        IsLockedOnPlate = true;
        Vector2 p = rb.position; p.x = bodyX;
        rb.position = p;
        transform.position = new Vector3(bodyX, transform.position.y, transform.position.z);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        LockHorizontal(true);
    }

    public void TeleportTo(Vector2 pos, float dirX, float slideDistance)
    {
        pushing = false;
        IsLockedOnPlate = false;
        rb.position = pos;
        transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        rb.linearVelocity = Vector2.zero;

        if (slideDistance > 0f && !Mathf.Approximately(dirX, 0f))
        {
            coasting = true;
            coastDir = Mathf.Sign(dirX);
            lastDir = coastDir;
            coastRemaining = slideDistance;
            coastLastX = pos.x;
            coastFrames = 0;
            LockHorizontal(false);
            rb.linearVelocity = new Vector2(coastDir * moveSpeed, 0f);
        }
        else
        {
            coasting = false;
            LockHorizontal(true);
        }
    }
}