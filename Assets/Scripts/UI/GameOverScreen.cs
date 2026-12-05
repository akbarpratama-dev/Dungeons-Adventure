using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Layar Game Over (GDD 6.2, M3): Heart 0 -> slow-motion singkat -> panel Game Over.
// ENTER coba lagi, M menu utama, Q keluar.
public class GameOverScreen : MonoBehaviour
{
    [SerializeField] private MenuPanel panel;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Timing")]
    [SerializeField] private float slowMotionScale = 0.3f;
    [SerializeField] private float delayBeforePanel = 1.2f;

    [Header("Input")]
    [SerializeField] private InputAction retryAction = new InputAction("Retry", InputActionType.Button, "<Keyboard>/enter");
    [SerializeField] private InputAction mainMenuAction = new InputAction("MainMenu", InputActionType.Button, "<Keyboard>/m");
    [SerializeField] private InputAction quitAction = new InputAction("Quit", InputActionType.Button, "<Keyboard>/q");

    private PlayerHealth health;
    private bool shown;
    private bool leaving;

    private void Awake() {
        retryAction.AddBinding("<Keyboard>/numpadEnter");
        retryButton.onClick.AddListener(Retry);
        mainMenuButton.onClick.AddListener(MainMenu);
        quitButton.onClick.AddListener(Quit);
    }

    private void Start() {
        health = PlayerHealth.Instance;
        if (health != null) { health.OnDied += HandleDied; }
    }

    private void OnDestroy() {
        if (health != null) { health.OnDied -= HandleDied; }
    }

    private void OnDisable() {
        retryAction.Disable();
        mainMenuAction.Disable();
        quitAction.Disable();
    }

    private void HandleDied() {
        if (GameplayState.IsGameOver) { return; }
        GameplayState.IsGameOver = true;
        StartCoroutine(GameOverRoutine());
    }

    private IEnumerator GameOverRoutine() {
        Time.timeScale = slowMotionScale;
        yield return new WaitForSecondsRealtime(delayBeforePanel);
        Time.timeScale = 0f;
        panel.Show();
        shown = true;
        // Aktifkan hotkey sesudah panel tampil supaya tombol yang masih ditekan tidak langsung memicu.
        retryAction.Enable();
        mainMenuAction.Enable();
        quitAction.Enable();
    }

    private void Update() {
        if (!shown || leaving) { return; }
        if (retryAction.WasPressedThisFrame()) { Retry(); }
        else if (mainMenuAction.WasPressedThisFrame()) { MainMenu(); }
        else if (quitAction.WasPressedThisFrame()) { Quit(); }
    }

    private void Retry() {
        if (leaving) { return; }
        leaving = true;
        SceneFlow.RestartLevel();
    }

    private void MainMenu() {
        if (leaving) { return; }
        leaving = true;
        SceneFlow.GoToMainMenu(mainMenuScene);
    }

    private void Quit() {
        if (leaving) { return; }
        leaving = true;
        SceneFlow.QuitGame();
    }
}
