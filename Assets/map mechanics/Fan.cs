using UnityEngine;
//fanda

[RequireComponent(typeof(Collider2D))]
public class Fan : MonoBehaviour
{
    [SerializeField] private float liftSpeed = 2f;
    [SerializeField] private float maxHeight = 4f;         
    [SerializeField] private float dashReleaseTime = 0.6f;

    private IPlayerActor player;
    private float originalGravity;
    private float releaseUntil;

    private float TopY => transform.position.y + maxHeight;

    private void Awake() => GetComponent<Collider2D>().isTrigger = true;

    private void OnEnable() => PlaybackState.OnReset += Detach;

    private void OnDisable()
    {
        PlaybackState.OnReset -= Detach;
        Detach();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!PlaybackState.IsPlaying || Time.time < releaseUntil) return;

        if (player == null)
        {
            var p = other.GetComponentInParent<IPlayerActor>();
            if (p == null) return;
            Attach(p);
        }
        else if (other.GetComponentInParent<IPlayerActor>() != player) return;

        var body = player.Body;
        Vector2 v = body.linearVelocity;
        v.y = body.position.y < TopY - 0.05f ? liftSpeed : 0f;
        body.linearVelocity = v;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (player != null && other.GetComponentInParent<IPlayerActor>() == player) Detach();
    }

    private void Attach(IPlayerActor p)
    {
        player = p;
        originalGravity = p.Body.gravityScale;
        p.Body.gravityScale = 0f;
        p.OnDash += HandleDash;
    }

    private void HandleDash()
    {
        releaseUntil = Time.time + dashReleaseTime;
        Detach();
    }

    private void Detach()
    {
        if (player == null) return;
        player.Body.gravityScale = originalGravity;
        player.OnDash -= HandleDash;
        player = null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 top = new Vector3(transform.position.x, TopY, 0f);
        Gizmos.DrawLine(transform.position, top);
        Gizmos.DrawWireSphere(top, 0.2f);
    }
}
