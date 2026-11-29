using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// SADECE TEST İÇİN. Uğur'un timeline'ı gelene kadar Play/Reset'i klavyeden yapar.
/// Sahnede boş bir objeye koy. PlayerMovement'taki "On Die" event'ine ResetMapDelayed'i bağla.
/// P: Play/Pause | R: Reset | B: Bekle verilebilir mi? (kamera testi)

public class MapTestKeys : MonoBehaviour
{
    [SerializeField] private PlayerMovement player;
    [SerializeField] private float resetDelay = 0.5f;   
    [SerializeField] private bool showDebug = true;

    private string message = "";
    private float messageUntil;
    private GUIStyle style;

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.pKey.wasPressedThisFrame) PlaybackState.SetPlaying(!PlaybackState.IsPlaying);
        if (kb.rKey.wasPressedThisFrame) { PlaybackState.ResetMap(); Show("Reset"); }
        if (kb.bKey.wasPressedThisFrame)
            Show(CameraZone.CanGiveWaitCommand ? "Bekle verilebilir" : "Kamera görüyor: Bekle verilemez!");
    }

    // PlayerMovement > On Die event'ine bağla
    public void ResetMapDelayed()
    {
        Show("Öldün");
        StopAllCoroutines();
        StartCoroutine(ResetRoutine());
    }

    private IEnumerator ResetRoutine()
    {
        yield return new WaitForSeconds(resetDelay);
        PlaybackState.ResetMap();
    }

    private void Show(string msg)
    {
        message = msg;
        messageUntil = Time.time + 1.5f;
        Debug.Log("[MapTest] " + msg);
    }

    private void OnGUI()
    {
        if (!showDebug) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            style.normal.textColor = Color.white;
        }

        GUI.Box(new Rect(10, 10, 640, 110), GUIContent.none);
        GUI.Label(new Rect(20, 15, 620, 25), "P: Play/Pause | R: Reset | B: Bekle testi", style);
        GUI.Label(new Rect(20, 40, 620, 25),
            $"IsPlaying: {PlaybackState.IsPlaying}   Kamera görüyor: {CameraZone.IsPlayerWatched}", style);

        if (player != null)
        {
            IPlayerActor a = player;
            GUI.Label(new Rect(20, 65, 620, 25),
                $"Facing: {a.Facing}   IsDashing: {a.IsDashing}   gravityScale: {a.Body.gravityScale:0.##}", style);
        }
        if (Time.time < messageUntil)
            GUI.Label(new Rect(20, 90, 620, 25), "> " + message, style);
    }
}