using UnityEngine;
using UnityEngine.UIElements.Experimental;

public class DirectionWall : MonoBehaviour
{
    [SerializeField] private float cooldown = 0.2f;
    private float lastFlip = -10f;

    private void OnCollisionEnter2D(Collision2D collision) => TryFlip(collision);
    private void OnCollisionStay2D(Collision2D collision) => TryFlip(collision);

    private void TryFlip(Collision2D collision)
    {
        if (Time.time - lastFlip < cooldown) return;
        var player = collision.collider.GetComponentInParent<IPlayerActor>();
        if (player == null) return;
        Vector2 n = collision.GetContact(0).normal;
        if (Mathf.Abs(n.x) < 0.5f) return;
        float dx = transform.position.x - player.Body.position.x;
        if (dx * player.Facing <= 0f) return;


        lastFlip = Time.time;
        player.FlipDirection();
    }
}