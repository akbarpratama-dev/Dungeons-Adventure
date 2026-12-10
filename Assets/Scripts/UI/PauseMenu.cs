using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Menu jeda: ESC buka/tutup, R ulang dari awal, M menu utama.
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private MenuPanel panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Input")]
    [SerializeField] private InputAction pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
    [SerializeField] private InputAction restartAction = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
    [SerializeField] private InputAction mainMenuAction = new InputAction("MainMenu", InputActionType.Button, "<Keyboard>/m");

    private float timeScaleBeforePause = 1f;
    private bool leaving;

    private void Awake() {
        if (pauseAction.bindings.Count == 0) { pauseAction.AddBinding("<Keyboard>/escape"); }
        pauseAction.AddBinding("<Gamepad>/start");
        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(Restart);
        mainMenuButton.onClick.AddListener(MainMenu);
    }

    private void OnEnable() {
        pauseAction.Enable();
        restartAction.Enable();
        mainMenuAction.Enable();
    }

    private void OnDisable() {
        pauseAction.Disable();
        restartAction.Disable();
        mainMenuAction.Disable();
        if (GameplayState.IsPaused) { Time.timeScale = timeScaleBeforePause; GameplayState.IsPaused = false; }
    }

    private void Update() {
        // ESC milik dialog/menu Ki Lintang selama terbuka.
        if (leaving || GameplayState.IsGameOver || GameplayState.IsInDialog) { return; }

        if (pauseAction.WasPressedThisFrame()) {
            if (GameplayState.IsPaused) { Resume(); } else { Pause(); }
            return;
        }
        if (!GameplayState.IsPaused) { return; }
        if (restartAction.WasPressedThisFrame()) { Restart(); }
        else if (mainMenuAction.WasPressedThisFrame()) { MainMenu(); }
    }

    public void Pause() {
        if (GameplayState.IsPaused || GameplayState.IsGameOver) { return; }
        timeScaleBeforePause = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        GameplayState.IsPaused = true;
        panel.Show();
    }

    public void Resume() {
        if (!GameplayState.IsPaused) { return; }
        Time.timeScale = timeScaleBeforePause;
        GameplayState.IsPaused = false;
        panel.Hide();
    }

    private void Restart() {
        if (leaving) { return; }
        leaving = true;
        SceneFlow.RestartLevel();
    }

    private void MainMenu() {
        if (leaving) { return; }
        leaving = true;
        SceneFlow.GoToMainMenu(mainMenuScene);
    }
}
