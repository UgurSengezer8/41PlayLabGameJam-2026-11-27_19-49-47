using System.Collections;
using UnityEngine;
//portalda

[RequireComponent(typeof(Collider2D))]
public class Portal : MonoBehaviour
{
    [SerializeField] private Portal target;
    [SerializeField] private Transform exitPoint; 
    [SerializeField] private float cooldown = 0.5f; 
    [SerializeField] private bool keepVelocity = true;

    [Header("Glow")]
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private float glowTime = 0.4f;

    private float lockedUntil;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (glow != null) glow.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (target == null || Time.time < lockedUntil) return;
        var player = other.GetComponentInParent<IPlayerActor>();
        if (player == null) return;

        lockedUntil = target.lockedUntil = Time.time + cooldown;

        Vector2 dest = target.exitPoint != null ? (Vector2)target.exitPoint.position
                                                : (Vector2)target.transform.position;
        player.Body.position = dest;
        player.Body.transform.position = dest;
        if (!keepVelocity) player.Body.linearVelocity = Vector2.zero;

        Flash();
        target.Flash();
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
    }
}
