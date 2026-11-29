using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Portal : MonoBehaviour
{
    [SerializeField] private Portal target;
    [SerializeField] private Transform exitPoint;   
    [SerializeField] private float cooldown = 0.5f; 
    [SerializeField] private bool keepVelocity = true;

    [Header("Kutu")]
    [SerializeField] private bool acceptBoxes = true;
    [Tooltip("(Çıkış portalı olarak) kutu çıktıktan sonra bu kadar birim kaymaya devam eder. 0 = çıkışta durur")]
    [SerializeField] private float boxExitSlide = 1f;
    [Tooltip("(Çıkış portalı olarak) kutunun çıkış yönü: 0 = girdiği yönü korur, 1 = sağ, -1 = sol")]
    [SerializeField] private int boxExitDirection = 0;

    [Header("Glow")]
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private float glowTime = 0.4f;

    private static readonly Dictionary<Rigidbody2D, float> readyAt = new Dictionary<Rigidbody2D, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => readyAt.Clear();

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (glow != null) glow.enabled = false;
    }

    private void OnEnable() => PlaybackState.OnReset += ClearCooldowns;
    private void OnDisable() => PlaybackState.OnReset -= ClearCooldowns;
    private static void ClearCooldowns() => readyAt.Clear();

    private Vector2 ExitPos => exitPoint != null ? (Vector2)exitPoint.position : (Vector2)transform.position;

    private static bool Ready(Rigidbody2D body) =>
        body != null && (!readyAt.TryGetValue(body, out float t) || Time.time >= t);

    private void Mark(Rigidbody2D body) => readyAt[body] = Time.time + cooldown;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (target == null) return;

        var player = other.GetComponentInParent<IPlayerActor>();
        if (player != null)
        {
            var body = player.Body;
            if (!Ready(body)) return;
            Mark(body);
            Vector2 dest = target.ExitPos;
            body.position = dest;
            body.transform.position = dest;
            if (!keepVelocity) body.linearVelocity = Vector2.zero;
            Flash(); target.Flash();
            return;
        }

        if (!acceptBoxes) return;
        var box = other.GetComponentInParent<MovableBox>();
        if (box != null)
        {
            if (!Ready(box.Body)) return;
            Mark(box.Body);
            float dir = target.boxExitDirection != 0 ? Mathf.Sign(target.boxExitDirection) : box.LastMoveDir;
            box.TeleportTo(target.ExitPos, dir, target.boxExitSlide);
            Flash(); target.Flash();
        }
    }

    public void Flash()
    {
        if (glow == null) return;
        StopAllCoroutines();
        StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        glow.enabled = true;
        yield return new WaitForSeconds(glowTime);
        glow.enabled = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (target == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, target.transform.position);
        Gizmos.DrawWireSphere(target.ExitPos, 0.15f);
    }
}