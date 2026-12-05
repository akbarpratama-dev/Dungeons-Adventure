// Status global sederhana: dipakai Pause dan Game Over untuk mengunci input gameplay.
public static class GameplayState
{
    public static bool IsPaused { get; set; }
    public static bool IsGameOver { get; set; }

    public static bool InputLocked => IsPaused || IsGameOver;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() {
        IsPaused = false;
        IsGameOver = false;
    }
}
