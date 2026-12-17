using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Layar Game Over (GDD 6.2, M3): Heart 0 -> slow-motion singkat -> panel Game Over.
// ENTER coba lagi, M menu utama.
public class GameOverScreen : MonoBehaviour
{
    [SerializeField] private MenuPanel panel;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Timing")]
    [SerializeField] private float slowMotionScale = 0.3f;
    [SerializeField] private float delayBeforePanel = 1.2f;

    [Header("Input")]
    [SerializeField] private InputAction retryAction = new InputAction("Retry", InputActionType.Button, "<Keyboard>/enter");
    [SerializeField] private InputAction mainMenuAction = new InputAction("MainMenu", InputActionType.Button, "<Keyboard>/m");

    private PlayerHealth health;
    private bool shown;
    private bool leaving;

    private void Awake() {
        gameObject.AddComponent<CheckpointRun>();
        retryAction.AddBinding("<Keyboard>/numpadEnter");
        retryButton.onClick.AddListener(Retry);
        restartButton.onClick.AddListener(Restart);
        menuButton.onClick.AddListener(MainMenu);
    }

    private void Start() {
        if (SceneFlow.InMenu) {
            ConfigureMainMenu();
            GameplayState.IsInDialog = true;
            Time.timeScale = 0;
            panel.Show();
            shown = true;
            return;
        }
        health = PlayerHealth.Instance;
        if (health != null) { health.OnDied += HandleDied; }
    }

    private void OnDestroy() {
        if (health != null) { health.OnDied -= HandleDied; }
    }

    private void OnDisable() {
        retryAction.Disable();
        mainMenuAction.Disable();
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

    }

    private void Update() {
        if (!shown || leaving) { return; }
        if (SceneFlow.InMenu) return;
        if (retryAction.WasPressedThisFrame() && !UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject) { Retry(); }
        else if (mainMenuAction.WasPressedThisFrame()) { MainMenu(); }

    }

    private void Retry() {
        if (leaving) { return; }
        leaving = true;
        SceneFlow.Continue();
    }

    private void Restart() {
        if (leaving) return;
        leaving = true;
        SceneFlow.RestartLevel();
    }

    private void MainMenu() {
        if (leaving) return;
        leaving = true;
        if (SceneFlow.InMenu) SceneFlow.QuitGame();
        else SceneFlow.GoToMainMenu(mainMenuScene);
    }

    private void ConfigureMainMenu() {
        Font font = FindAnyObjectByType<GraktharDialogue>().DialogueFont;
        var window = retryButton.transform.parent;
        window.Find("Hint").gameObject.SetActive(false);
        window.Find("Gem L").gameObject.SetActive(false);
        window.Find("Gem R").gameObject.SetActive(false);
        void Label(Transform original, string value, int size) {
            original.gameObject.SetActive(false);
            var text = new GameObject("Caption", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var rect = text.rectTransform;
            rect.SetParent(original.parent, false);
            var source = (RectTransform)original;
            rect.anchorMin = rect.anchorMax = source.anchorMin;
            rect.anchoredPosition = source.anchoredPosition;
            rect.sizeDelta = new Vector2(size > 12 ? 210 : 154, size + 6);
            text.font = font;
            text.fontSize = size;
            text.color = new Color32(255, 214, 136, 255);
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.text = value;
        }
        Label(window.Find("Title"), "Dungeon Survivor", 18);
        Label(retryButton.transform.Find("Label"), "Continue", 10);
        Label(restartButton.transform.Find("Label"), "Mulai Baru", 10);
        Label(menuButton.transform.Find("Label"), "Keluar", 10);
        retryButton.interactable = CheckpointRun.HasSave;
    }
}
