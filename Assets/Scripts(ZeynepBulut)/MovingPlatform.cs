using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class MovingPlatform : MonoBehaviour
{
    public enum Axis { Horizontal, Vertical }

    [SerializeField] private Axis axis = Axis.Horizontal;
    [SerializeField] private float range = 3f;          
    [SerializeField] private float maxSpeed = 10f;       
    [SerializeField] private bool onlyWhilePlaying = true;
    [SerializeField] private Camera cam;                 

    [Header("Hover / Drag görseli (opsiyonel)")]
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private Color hoverColor = new Color(1f, 1f, 0.7f);
    [SerializeField] private Color dragColor = new Color(1f, 0.85f, 0.4f);

    private Rigidbody2D rb;
    private Collider2D col;
    private Vector2 startPos;
    private Color normalColor = Color.white;

    private bool dragging;
    private float grabOffset;     
    private float targetCoord;     

    private readonly List<Rigidbody2D> riders = new List<Rigidbody2D>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        startPos = rb.position;
        if (cam == null) cam = Camera.main;
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) normalColor = sprite.color;
    }

    private void OnEnable() => PlaybackState.OnReset += ResetState;
    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    private void ResetState()
    {
        dragging = false;
        riders.Clear();
        rb.position = startPos;
        transform.position = startPos;
        SetColor(normalColor);
    }

    private void Update()
    {
        bool canControl = !onlyWhilePlaying || PlaybackState.IsPlaying;
        if (!canControl) { StopDrag(); return; }
        if (cam == null) return;

        Vector2 mouseWorld = MouseWorld();
        bool overPlatform = col.OverlapPoint(mouseWorld);

        if (!dragging && MouseDown() && overPlatform)
        {
            dragging = true;
            grabOffset = Coord(rb.position) - Coord(mouseWorld);
        }
        else if (dragging && !MouseHeld())
        {
            StopDrag();
        }

        if (dragging)
        {
            float min = Coord(startPos) - range;
            float max = Coord(startPos) + range;
            targetCoord = Mathf.Clamp(Coord(mouseWorld) + grabOffset, min, max);
        }

        SetColor(dragging ? dragColor : overPlatform ? hoverColor : normalColor);
    }

    private void FixedUpdate()
    {
        if (!dragging) return;

        float current = Coord(rb.position);
        float next = Mathf.MoveTowards(current, targetCoord, maxSpeed * Time.fixedDeltaTime);
        if (Mathf.Approximately(next, current)) return;

        Vector2 nextPos = rb.position;
        if (axis == Axis.Horizontal) nextPos.x = next; else nextPos.y = next;

        Vector2 delta = nextPos - rb.position;
        rb.MovePosition(nextPos);

        riders.RemoveAll(r => r == null);
        foreach (var r in riders) r.position += delta;
    }

    private void StopDrag() => dragging = false;

    private float Coord(Vector2 v) => axis == Axis.Horizontal ? v.x : v.y;

    private void SetColor(Color c)
    {
        if (sprite != null) sprite.color = c;
    }

    private Vector2 MouseWorld()
    {
        Vector3 screen = Vector3.zero;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null) screen = Mouse.current.position.ReadValue();
#elif ENABLE_LEGACY_INPUT_MANAGER
        screen = Input.mousePosition;
#endif
        screen.z = -cam.transform.position.z; 
        return cam.ScreenToWorldPoint(screen);
    }

    private static bool MouseDown()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#else
        return false;
#endif
    }

    private static bool MouseHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(0);
#else
        return false;
#endif
    }

    private void OnCollisionEnter2D(Collision2D c)
    {
        var r = c.rigidbody;
        if (r == null || r.bodyType == RigidbodyType2D.Static) return;
        if (c.collider.bounds.min.y >= col.bounds.max.y - 0.1f && !riders.Contains(r))
            riders.Add(r);
    }

    private void OnCollisionExit2D(Collision2D c)
    {
        if (c.rigidbody != null) riders.Remove(c.rigidbody);
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 center = Application.isPlaying ? startPos : (Vector2)transform.position;
        Vector2 dir = axis == Axis.Horizontal ? Vector2.right : Vector2.up;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(center - dir * range, center + dir * range);
    }
}