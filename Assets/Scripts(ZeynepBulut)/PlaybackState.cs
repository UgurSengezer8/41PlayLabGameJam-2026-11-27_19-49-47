using System;

public static class PlaybackState
{
    public static bool IsPlaying { get; private set; } = true; // timeline bağlanana kadar hep açık
    public static event Action OnReset;
    public static event Action<bool> OnPlayingChanged;

    public static void SetPlaying(bool playing)
    {
        if (IsPlaying == playing) return;
        IsPlaying = playing;
        OnPlayingChanged?.Invoke(playing);
    }

    public static void ResetMap() => OnReset?.Invoke();
}
