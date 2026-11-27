using UnityEngine;
//kutu

[RequireComponent(typeof(Rigidbody2D))]
public class PushableBox : MonoBehaviour
{
    private Rigidbody2D rb;
    private Vector3 startPos;
    private Quaternion startRot;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        startPos = transform.position;
        startRot = transform.rotation;
    }

    private void OnEnable() => PlaybackState.OnReset += ResetState;
    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    private void ResetState()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.position = startPos;
        transform.SetPositionAndRotation(startPos, startRot);
    }
}
