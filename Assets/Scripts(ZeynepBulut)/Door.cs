using UnityEngine;
//basınç plakasında

public class Door : MonoBehaviour
{
    [SerializeField] private Vector2 openOffset = new Vector2(0f, 2.5f);
    [SerializeField] private float speed = 6f;
    [SerializeField] private int requiredActivations = 1;

    private Vector3 closedPos, openPos;
    private int activations;

    public bool IsOpen => activations >= requiredActivations;

    private void Awake()
    {
        closedPos = transform.position;
        openPos = closedPos + (Vector3)openOffset;
    }

    private void OnEnable() => PlaybackState.OnReset += ResetState;
    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    private void ResetState()
    {
        activations = 0;
        transform.position = closedPos;
    }

    public void Activate() => activations++;
    public void Deactivate() => activations = Mathf.Max(0, activations - 1);

    private void Update()
    {
        Vector3 target = IsOpen ? openPos : closedPos;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }
}
