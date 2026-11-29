using UnityEngine;
using Unity.Cinemachine;

public class CameraDirectionOffset : MonoBehaviour
{
    [SerializeField] private CinemachinePositionComposer positionComposer;
    [SerializeField] private Transform player;
    [SerializeField] private float rightScreenX = -0.3f;
    [SerializeField] private float leftScreenX = 0.3f;
    [SerializeField] private float screenY = 0.2f;
    [SerializeField] private float transitionSpeed = 5f;
    [SerializeField] private float deadzoneVelocity = 0.05f;

    private Vector3 lastPlayerPos;
    private float targetX;

    private void Start()
    {
        if (player != null)
        {
            lastPlayerPos = player.position;
        }

        targetX = rightScreenX;
    }

    private void LateUpdate()
    {
        if (positionComposer == null || player == null)
        {
            return;
        }

        float deltaX = player.position.x - lastPlayerPos.x;
        lastPlayerPos = player.position;

        if (deltaX > deadzoneVelocity * Time.deltaTime)
        {
            targetX = rightScreenX;
        }
        else if (deltaX < -deadzoneVelocity * Time.deltaTime)
        {
            targetX = leftScreenX;
        }

        var composition = positionComposer.Composition;
        float currentX = Mathf.Lerp(composition.ScreenPosition.x, targetX, transitionSpeed * Time.deltaTime);
        composition.ScreenPosition = new Vector2(currentX, screenY);
        positionComposer.Composition = composition;
    }
}