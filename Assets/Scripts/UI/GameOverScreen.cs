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
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;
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
        mainMenuButton.onClick.AddListener(MainMenu);
        quitButton.onClick.AddListener(Quit);
    }

    private void Start() {
        ConfigurePanel();
        if (SceneFlow.InMenu) {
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

    private void MainMenu() {
        if (leaving) { return; }
        leaving = true;
        if (SceneFlow.InMenu) SceneFlow.RestartLevel();
        else SceneFlow.GoToMainMenu(mainMenuScene);
    }

    private void Quit() {
        if (leaving) { return; }
        leaving = true;
        if (SceneFlow.InMenu) SceneFlow.QuitGame();
        else SceneFlow.RestartLevel();
    }

    private void ConfigurePanel() {
        bool menu = SceneFlow.InMenu;
        Font font = FindAnyObjectByType<GraktharDialogue>().DialogueFont;
        var window = retryButton.transform.parent;
        void Label(Transform original, string value, int size, Color color) {
            original.gameObject.SetActive(false);
            var text = new GameObject("Caption", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var rect = text.rectTransform;
            rect.SetParent(original.parent,false);
            var source = (RectTransform)original;
            rect.anchorMin = rect.anchorMax = source.anchorMin;
            rect.anchoredPosition = source.anchoredPosition;
            rect.sizeDelta = new Vector2(size > 12 ? 210 : 154, size+6);
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.text = value;
        }
        Color gold = new Color32(255,214,136,255);
        Label(window.Find("Title"), menu ? "Dungeon Survivor" : "Kamu Gugur", 18, gold);
        Label(window.Find("Subtitle"), menu ? "Sangkala" : "Perjalananmu belum berakhir.", 10, gold);
        Label(retryButton.transform.Find("Label"), menu ? "Continue" : "Lanjut dari Checkpoint", 10, gold);
        Label(mainMenuButton.transform.Find("Label"), menu ? "Mulai Baru" : "Menu Utama", 10, gold);
        Label(quitButton.transform.Find("Label"), menu ? "Keluar" : "Ulangi dari Awal", 10, gold);
        retryButton.interactable = !menu || CheckpointRun.HasSave;
    }
}
