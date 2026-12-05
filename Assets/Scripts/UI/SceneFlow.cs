using UnityEngine;
using UnityEngine.SceneManagement;

// Pindah scene dari menu Pause / Game Over.
public static class SceneFlow
{
    public static void RestartLevel() {
        Time.timeScale = 1f;
        GameplayState.IsPaused = false;
        GameplayState.IsGameOver = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Belum ada scene Menu Utama di build. Sampai ada, tombol ini memuat ulang level.
    public static void GoToMainMenu(string mainMenuScene) {
        if (!string.IsNullOrEmpty(mainMenuScene) && Application.CanStreamedLevelBeLoaded(mainMenuScene)) {
            Time.timeScale = 1f;
            GameplayState.IsPaused = false;
            GameplayState.IsGameOver = false;
            SceneManager.LoadScene(mainMenuScene);
            return;
        }
        Debug.LogWarning($"Scene menu utama '{mainMenuScene}' belum ada di Build Settings. Memuat ulang level.");
        RestartLevel();
    }

    public static void QuitGame() {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
