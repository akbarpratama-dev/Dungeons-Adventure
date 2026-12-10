// Status global sederhana: dipakai Pause dan Game Over untuk mengunci input gameplay.
public static class GameplayState
{
    public static bool IsPaused { get; set; }
    public static bool IsGameOver { get; set; }
    // Dialog / menu NPC (Ki Lintang) sedang terbuka.
    public static bool IsInDialog { get; set; }

    public static bool InputLocked => IsPaused || IsGameOver || IsInDialog;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() {
        IsPaused = false;
        IsGameOver = false;
        IsInDialog = false;
    }
}
