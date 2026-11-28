using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MovableBox : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        LockHorizontal(true);
    }

    public void LockHorizontal(bool locked)
    {
        if (locked)
        {
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        }
        else
        {
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
    }

    public void Push(float dirX)
    {
        LockHorizontal(false);
        rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
    }

    public void Stop()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        LockHorizontal(true);
    }
}