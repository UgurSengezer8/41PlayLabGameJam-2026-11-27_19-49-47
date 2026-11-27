using System.Collections.Generic;
using UnityEngine;
//basınç plakasında

[RequireComponent(typeof(Collider2D))]
public class PressurePlate : MonoBehaviour
{
    [SerializeField] private Door[] doors;
    [SerializeField] private bool stayPressed = false;

    [Header("Visual (opsiyonel)")]
    [SerializeField] private Transform visual;
    [SerializeField] private Vector2 pressedOffset = new Vector2(0f, -0.1f);

    private readonly HashSet<Collider2D> occupants = new HashSet<Collider2D>();
    private bool pressed;
    private Vector3 visualStart;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (visual != null) visualStart = visual.localPosition;
    }

    private void OnEnable() => PlaybackState.OnReset += ResetState;
    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    private void ResetState()
    {
        occupants.Clear();
        if (pressed) SetPressed(false);
    }

    private static bool IsValid(Collider2D c) =>
        c.GetComponentInParent<IPlayerActor>() != null || c.GetComponentInParent<PushableBox>() != null;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsValid(other)) return;
        occupants.Add(other);
        if (!pressed) SetPressed(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!occupants.Remove(other)) return;
        if (occupants.Count == 0 && pressed && !stayPressed) SetPressed(false);
    }

    private void SetPressed(bool value)
    {
        pressed = value;
        foreach (var d in doors)
        {
            if (d == null) continue;
            if (value) d.Activate(); else d.Deactivate();
        }
        if (visual != null)
            visual.localPosition = value ? visualStart + (Vector3)pressedOffset : visualStart;
    }
}
