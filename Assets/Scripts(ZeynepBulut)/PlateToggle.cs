using UnityEngine;

public class PlateToggle : MonoBehaviour, IActivatable
{
    public enum Mode { OnWhenPressed, OffWhenPressed }

    [SerializeField] private Mode mode = Mode.OnWhenPressed;
    [Tooltip("Kaç plaka aynı anda basılı olmalı")]
    [SerializeField] private int requiredActivations = 1;

    [Header("Açılıp kapanacaklar (boş olanlar atlanır)")]
    [SerializeField] private GameObject[] objects;     
    [SerializeField] private Collider2D[] colliders;  
    [SerializeField] private Renderer[] renderers;    
    [SerializeField] private Behaviour[] behaviours;   

    private int activations;

    public bool IsOn { get; private set; }

    private void Awake()
    {
        bool empty = Len(objects) + Len(colliders) + Len(renderers) + Len(behaviours) == 0;
        if (empty)
        {
            colliders = GetComponentsInChildren<Collider2D>(true);
            renderers = GetComponentsInChildren<Renderer>(true);
        }
        if (objects != null)
            for (int i = 0; i < objects.Length; i++)
                if (objects[i] == gameObject)
                {
                    Debug.LogWarning($"{name}: PlateToggle kendi objesini kapatamaz, listeden çıkarıldı.", this);
                    objects[i] = null;
                }
        Apply();
    }

    private void OnEnable() => PlaybackState.OnReset += ResetState;
    private void OnDisable() => PlaybackState.OnReset -= ResetState;

    private void ResetState()
    {
        activations = 0;
        Apply();
    }

    public void Activate() { activations++; Apply(); }
    public void Deactivate() { activations = Mathf.Max(0, activations - 1); Apply(); }

    private void Apply()
    {
        bool triggered = activations >= requiredActivations;
        bool on = mode == Mode.OnWhenPressed ? triggered : !triggered;
        IsOn = on;
        if (objects != null) foreach (var o in objects) if (o != null) o.SetActive(on);
        if (colliders != null) foreach (var c in colliders) if (c != null) c.enabled = on;
        if (renderers != null) foreach (var r in renderers) if (r != null) r.enabled = on;
        if (behaviours != null) foreach (var b in behaviours) if (b != null && b != this) b.enabled = on;
    }

    private static int Len<T>(T[] a) => a == null ? 0 : a.Length;
}