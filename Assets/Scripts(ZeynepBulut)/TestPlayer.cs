using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class TestPlayer : MonoBehaviour, IPlayerActor
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float jumpForce = 9f;
    [SerializeField] private float dashSpeed = 12f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float waitDuration = 1f;
    [SerializeField] private float killY = -10f;   

    private Rigidbody2D rb;
    private Collider2D col;
    private SpriteRenderer sr;
    private Vector2 spawnPos;

    private int facing = 1;
    private bool isDashing;
    private float dashEnd;
    private float waitEnd;
    private MovableBox pushingBox;

    private string message = "";
    private float messageUntil;
    private GUIStyle style;

    public Rigidbody2D Body => rb;
    public bool IsDashing => isDashing;
    public int Facing => facing;
    public event Action OnDash;

    public void FlipDirection()
    {
        facing = -facing;
        Show("Yön değişti");
    }

    public void Die() => Respawn("Öldün");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        spawnPos = rb.position;
    }

    private void Update()
    {
        if (Pressed(KeyCode.P)) PlaybackState.SetPlaying(!PlaybackState.IsPlaying);
        if (Pressed(KeyCode.R)) Respawn("Reset");

        if (rb.position.y < killY) Die();

        if (isDashing && Time.time >= dashEnd) isDashing = false;
        if (sr != null) sr.flipX = facing < 0;

        if (!PlaybackState.IsPlaying) return;

        if (Pressed(KeyCode.Space) && IsGrounded())
        {
            Vector2 v = rb.linearVelocity;
            v.y = jumpForce;
            rb.linearVelocity = v;
        }
        if (Pressed(KeyCode.LeftShift) && !isDashing) StartDash();
        if (Pressed(KeyCode.F)) FlipDirection();
        if (Pressed(KeyCode.B)) TryWait();
    }

    private void FixedUpdate()
    {
        Vector2 v = rb.linearVelocity;

        if (isDashing)
        {
            v.x = facing * dashSpeed;
            v.y = 0f;
        }
        else if (!PlaybackState.IsPlaying || Time.time < waitEnd)
        {
            v.x = 0f;
        }
        else
        {
            v.x = facing * walkSpeed;
        }

        rb.linearVelocity = v;
    }

    private void StartDash()
    {
        isDashing = true;
        dashEnd = Time.time + dashDuration;
        OnDash?.Invoke();
        Show("Dash");
    }

    private void TryWait()
    {
        if (!CameraZone.CanGiveWaitCommand)
        {
            Show("Kamera görüyor: Bekle verilemez!");
            return;
        }
        waitEnd = Time.time + waitDuration;
        Show("Bekle");
    }

    private void Respawn(string reason)
    {
        StopPushing();
        isDashing = false;
        waitEnd = 0f;
        facing = 1;
        rb.linearVelocity = Vector2.zero;
        rb.position = spawnPos;
        transform.position = spawnPos;
        PlaybackState.ResetMap();
        Show(reason);
    }

//umuttan karakter kodu gelene kdr test için
    private void OnCollisionStay2D(Collision2D c)
    {
        var box = c.collider.GetComponentInParent<MovableBox>();
        if (box == null) return;

        bool inFront = (box.transform.position.x - rb.position.x) * facing > 0f;
        bool sideContact = Mathf.Abs(c.GetContact(0).normal.x) > 0.5f;
        bool walking = PlaybackState.IsPlaying && !isDashing && Time.time >= waitEnd;

        if (inFront && sideContact && walking)
        {
            box.Push(facing);
            pushingBox = box;
        }
        else if (box == pushingBox)
        {
            StopPushing();
        }
    }

    private void OnCollisionExit2D(Collision2D c)
    {
        var box = c.collider.GetComponentInParent<MovableBox>();
        if (box != null && box == pushingBox) StopPushing();
    }

    private void StopPushing()
    {
        if (pushingBox != null) pushingBox.Stop();
        pushingBox = null;
    }

    private bool IsGrounded()
    {
        Bounds b = col.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - 0.05f);
        Vector2 size = new Vector2(b.size.x * 0.9f, 0.1f);
        foreach (var hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            if (hit.isTrigger || hit.attachedRigidbody == rb) continue;
            return true;
        }
        return false;
    }

    private void Show(string msg)
    {
        message = msg;
        messageUntil = Time.time + 1.5f;
        Debug.Log("[TestPlayer] " + msg);
    }

    private void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            style.normal.textColor = Color.white;
        }

        GUI.Box(new Rect(10, 10, 720, Time.time < messageUntil ? 110 : 85), GUIContent.none);
        GUI.Label(new Rect(20, 15, 700, 25), "P: Play/Pause | R: Reset | Space: Zıpla | Shift: Dash | B: Bekle | F: Yön", style);
        GUI.Label(new Rect(20, 40, 700, 25),
            $"IsPlaying: {PlaybackState.IsPlaying}   Facing: {facing}   IsDashing: {isDashing}   Grounded: {IsGrounded()}", style);
        GUI.Label(new Rect(20, 65, 700, 25),
            $"Kamera görüyor: {CameraZone.IsPlayerWatched}   gravityScale: {rb.gravityScale:0.##}", style);
        if (Time.time < messageUntil)
            GUI.Label(new Rect(20, 90, 700, 25), "> " + message, style);
    }

    private static bool Pressed(KeyCode code)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return false;
        Key key;
        switch (code)
        {
            case KeyCode.P: key = Key.P; break;
            case KeyCode.R: key = Key.R; break;
            case KeyCode.Space: key = Key.Space; break;
            case KeyCode.LeftShift: key = Key.LeftShift; break;
            case KeyCode.F: key = Key.F; break;
            case KeyCode.B: key = Key.B; break;
            default: return false;
        }
        return kb[key].wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(code);
#else
        return false;
#endif
    }
}