using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneFlow
{
    enum Launch { Boot, Menu, Continue, New }
    static Launch mode;
    public static bool InMenu => mode == Launch.Menu;
    public static bool Resuming => mode == Launch.Continue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => mode = Launch.Boot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void BeginSession() {
        CheckpointRun.LoadSavedGame();
        mode = CheckpointRun.HasSave ? Launch.Menu : Launch.New;
    }

    static void Load(Launch next) {
        if (next != Launch.New) CheckpointRun.RememberCinematics();
        mode = next;
        Time.timeScale = 1;
        GameplayState.IsPaused = GameplayState.IsGameOver = GameplayState.IsInDialog = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void Continue() {
        if (CheckpointRun.HasSave) Load(Launch.Continue);
    }

    public static void RestartLevel() {
        CheckpointRun.ClearSave();
        Load(Launch.New);
    }

    public static void GoToMainMenu(string mainMenuScene) {
        Load(Launch.Menu);
    }

    public static void QuitGame() {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
