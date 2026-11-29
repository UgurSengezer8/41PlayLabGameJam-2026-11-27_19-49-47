using UnityEngine;

public class DeadZoneTrigger : MonoBehaviour
{

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Debug.Log("****************************************");
            PlayerMovement.Instance.ResetPlayer();
        }
    }
}
