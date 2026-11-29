using UnityEngine;
//kameranın görüş alanı trigger

[RequireComponent(typeof(Collider2D))]
public class CameraZone : MonoBehaviour
{
    private static int watchers;
    public static bool IsPlayerWatched => watchers > 0;
    public static bool CanGiveWaitCommand => watchers == 0;

    private bool playerInside;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => watchers = 0;

    private void Reset() => GetComponent<Collider2D>().isTrigger = true;
    private void Awake() => GetComponent<Collider2D>().isTrigger = true;

    private void OnEnable() => PlaybackState.OnReset += ResetState;

    private void OnDisable()
    {
        PlaybackState.OnReset -= ResetState;
        ResetState();
    }

    private void ResetState()
    {
        if (playerInside) { watchers = Mathf.Max(0, watchers - 1); playerInside = false; }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (playerInside || other.GetComponentInParent<IPlayerActor>() == null) return;
        playerInside = true;
        watchers++;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!playerInside || other.GetComponentInParent<IPlayerActor>() == null) return;
        playerInside = false;
        watchers = Mathf.Max(0, watchers - 1);
    }
}
