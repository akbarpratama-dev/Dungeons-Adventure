using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

using static KiLintangDialogueV2;

public class KiLintangNPC : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private ForgeUpgradeManager forge;
    [SerializeField] private KiDialogueBox dialogue;
    [SerializeField] private ForgeMenuUI forgeMenu;

    [Header("Interaksi")]
    [Tooltip("Titik tempat Arka berdiri untuk bicara (depan meja).")]
    [SerializeField] private Transform interactionPoint;
    [SerializeField] private float interactRadius = 1.9f;
    [Tooltip("Gelembung '!' di atas Ki Lintang sebelum pertama kali diajak bicara.")]
    [SerializeField] private SpriteRenderer alertBubble;
    [SerializeField] private SpriteRenderer talkBubble;
    [SerializeField] private float alertBaseY = 2.3f;
    [SerializeField] private float unlockDelay = 0.12f;

    [Header("Input")]
    [SerializeField] private InputAction interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
    [SerializeField] private InputAction advanceAction = new InputAction("DialogueNext", InputActionType.Button, "<Keyboard>/e");
    [SerializeField] private InputAction cancelAction = new InputAction("DialogueCancel", InputActionType.Button, "<Keyboard>/escape");

    private bool talking;
    private bool metBefore;
    public bool HasMetPlayer { get; private set; }
    private bool greetedAfterNorth;
    private bool cancelRequested;
    private float bobTime;
    private float prevTimeScale = 1f;

    private void Awake() {
        if (interactAction.bindings.Count < 2) { interactAction.AddBinding("<Gamepad>/buttonNorth"); }
        if (advanceAction.bindings.Count < 2) {
            advanceAction.AddBinding("<Keyboard>/space");
            advanceAction.AddBinding("<Keyboard>/enter");
            advanceAction.AddBinding("<Mouse>/leftButton");
            advanceAction.AddBinding("<Gamepad>/buttonSouth");
        }
        if (cancelAction.bindings.Count < 2) { cancelAction.AddBinding("<Gamepad>/buttonEast"); }
    }

    private void Start() {
        if (talkBubble != null) { talkBubble.enabled = false; }
    }

    private void OnEnable() { interactAction.Enable(); advanceAction.Enable(); cancelAction.Enable(); }
    private void OnDisable() { interactAction.Disable(); advanceAction.Disable(); cancelAction.Disable(); }

    private void Update() {
        bool near = !talking && PlayerNear();
        if (talkBubble != null) { talkBubble.enabled = near && metBefore; }
        if (alertBubble != null) { alertBubble.enabled = !metBefore && !talking; }

        bobTime += Time.unscaledDeltaTime;
        if (alertBubble != null && alertBubble.enabled) {
            alertBubble.transform.localPosition = new Vector3(alertBubble.transform.localPosition.x, alertBaseY + Mathf.Round(Mathf.Sin(bobTime * 4f) * 1f) / 16f, 0f);
        }

        if (near && interactAction.WasPressedThisFrame()) { StartCoroutine(Converse()); }
    }

    private bool PlayerNear() {
        if (GameplayState.InputLocked || PlayerController.Instance == null) { return false; }
        if (PlayerHealth.Instance != null && PlayerHealth.Instance.IsDead) { return false; }
        Vector3 p = interactionPoint != null ? interactionPoint.position : transform.position;
        Vector2 player = PlayerController.Instance.transform.position;
        return Vector2.Distance(player, p) <= interactRadius || Vector2.Distance(player, transform.position) <= interactRadius;
    }

    // ---------------------------------------------------------------- alur percakapan
    private IEnumerator Converse() {
        HasMetPlayer = true;
        var run = CheckpointRun.Current;
        if (run) {
            run.Data.met = true;
            run.Reach(2, PlayerController.Instance.transform.position);
        }
        talking = true;
        Lock();
        dialogue.Open();
        yield return null;  // tombol E yang membuka dialog tidak ikut melewati baris pertama

        cancelRequested = false;
        forge.OnVisit();
        string prompt;
        if (!greetedAfterNorth && PlayerController.Instance.BossKeyIcon) {
            foreach (var line in Reunion) {
                if (cancelRequested) break;
                if (!line.arka) yield return SayAndWait(line.text);
            }
            prompt = ReunionOffer;
        } else if (!metBefore) {
            foreach (string line in Intro) {
                if (cancelRequested) break;
                yield return SayAndWait(line);
            }
            prompt = IntroOffer;
        } else {
            yield return SayAndWait("Hehe… aku masih di sini.");
            prompt = "Ada yang bisa kubantu ?";
        }

        string[] choices = { "Lihat peningkatan", "Lanjutkan perjalanan" };
        while (!cancelRequested) {
            int pick = -1;
            yield return Choose(prompt, choices, i => pick = i, () => {
                metBefore = true;
                if (PlayerController.Instance.BossKeyIcon) {
                    greetedAfterNorth = true;
                    if (run) {
                        run.Data.greeted = true;
                        run.Changed();
                    }
                }
            });
            if (cancelRequested) break;
            if (pick == 0) {
                dialogue.Close();
                yield return new WaitForSecondsRealtime(0.18f);
                yield return forgeMenu.Run(forge);
                dialogue.Open();
            } else {
                yield return SayAndWait(Farewell);
                break;
            }
            prompt = AskAgain;
        }

        dialogue.Close();
        yield return new WaitForSecondsRealtime(unlockDelay);
        Unlock();
        talking = false;
    }

    private IEnumerator SayAndWait(string line) {
        dialogue.Say(line);
        yield return null;
        while (!ShouldClose()) {
            if (advanceAction.WasPressedThisFrame()) {
                if (dialogue.IsTyping) { dialogue.CompleteLine(); }
                else { break; }
            }
            yield return null;
        }
        yield return null;
    }

    private IEnumerator Choose(string line, string[] labels, System.Action<int> result, System.Action onShown = null) {
        dialogue.Say(line, true);
        yield return null;
        while (dialogue.IsTyping && !ShouldClose()) {
            if (advanceAction.WasPressedThisFrame()) { dialogue.CompleteLine(); }
            yield return null;
        }
        if (ShouldClose() || cancelRequested) { yield break; }
        int picked = -1;
        onShown?.Invoke();
        dialogue.ShowChoices(labels, i => picked = i);
        yield return null;
        while (picked < 0 && !ShouldClose()) {
            if (interactAction.WasPressedThisFrame()) { dialogue.SubmitSelected(); }
            yield return null;
        }
        dialogue.HideChoices();
        result(picked);
        yield return null;
    }

    private bool ShouldClose() {
        cancelRequested |= cancelAction.WasPressedThisFrame();
        return cancelRequested;
    }

    private void Lock() {
        GameplayState.IsInDialog = true;
        prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
    }

    private void Unlock() {
        Time.timeScale = prevTimeScale;
        GameplayState.IsInDialog = false;
    }

    private void OnDestroy() {
        if (talking) { Time.timeScale = prevTimeScale; GameplayState.IsInDialog = false; }
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = new Color(1f, 0.8f, 0.3f);
        Gizmos.DrawWireSphere(interactionPoint != null ? interactionPoint.position : transform.position, interactRadius);
    }

    public void RestoreVisit(CheckpointRun.Save data) {
        metBefore = HasMetPlayer = data.met;
        greetedAfterNorth = data.greeted;
    }
}
