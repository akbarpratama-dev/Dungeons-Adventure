using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Ki Lintang, penjaga Meja Tempa Lentera di ruang aman (brief v2). Non-combat: tidak bergerak,
// tidak menyerang, tidak menerima damage. Arka mendekati titik interaksi -> prompt "E Bicara" ->
// dialog -> pilihan (Tempa / Pulihkan / Ngobrol / Pergi). Waktu game berhenti selama dialog/menu.
//
// Watak: tua, tenang, agak sinis tapi peduli. Bicara pendek dan apa adanya, memanggil Arka "Nak".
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
    [SerializeField] private UIFade prompt;
    [SerializeField] private Transform promptBob;
    [Tooltip("Gelembung '!' di atas Ki Lintang sebelum pertama kali diajak bicara.")]
    [SerializeField] private SpriteRenderer alertBubble;
    [SerializeField] private SpriteRenderer talkBubble;
    [SerializeField] private float alertBaseY = 2.3f;
    [SerializeField] private float unlockDelay = 0.12f;

    [Header("Input")]
    [SerializeField] private InputAction interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
    [SerializeField] private InputAction advanceAction = new InputAction("DialogueNext", InputActionType.Button, "<Keyboard>/e");
    [SerializeField] private InputAction cancelAction = new InputAction("DialogueCancel", InputActionType.Button, "<Keyboard>/escape");

    [Header("Dialog (bisa diedit)")]
    [SerializeField] [TextArea] private string[] firstMeeting = {
        "Hm? Masih ada yang sanggup berdiri sampai ke sini. Jarang sekali.",
        "Namaku Lintang. Dulu orang-orang memanggilku Ki Lintang. Sekarang... ya, sudah tidak ada orang lagi.",
        "Kristal Nyr yang kau kumpulkan itu jangan dibuang, Nak. Taruh di meja ini, nanti kutempa jadi kekuatanmu.",
    };
    [SerializeField] [TextArea] private string[] greetings = {
        "Kau lagi. Bagus, berarti masih hidup.",
        "Duduk dulu kalau capek. Mejanya tidak lari ke mana-mana.",
        "Langkahmu makin berat. Ada yang bisa kubantu?",
    };
    [SerializeField] [TextArea] private string hurtGreeting = "Lukamu banyak juga. Mau ditempa, atau dipulihkan dulu?";
    [SerializeField] [TextArea] private string askLine = "Jadi, apa yang kau butuhkan?";
    [SerializeField] private string[] mainChoices = { "Tempa Peningkatan", "Pulihkan Vitalitas ({0} Nyr)", "Ngobrol", "Pergi" };
    [SerializeField] [TextArea] private string afterForgeLine = "Sudah? Kalau masih ada yang kurang, kembali saja ke sini.";

    [SerializeField] [TextArea] private string recoveryAsk = "Mau kupulihkan? Ongkosnya {0} Nyr Crystal.";
    [SerializeField] private string[] yesNo = { "Ya", "Batal" };
    [SerializeField] [TextArea] private string recoveryDone = "Nah, minum ini pelan-pelan... Heart-mu penuh lagi: {0}/{1}.";
    [SerializeField] [TextArea] private string recoveryFull = "Kau masih segar bugar. Simpan kristalmu untuk yang lebih penting.";
    [SerializeField] [TextArea] private string recoveryPoor = "Kristalmu kurang {0}. Aku ini penempa, Nak, bukan tukang sedekah.";
    [SerializeField] [TextArea] private string recoveryCancel = "Terserah kau. Asal jangan pingsan di depan pintuku.";

    [SerializeField] [TextArea] private string[] talkTopics = {
        "Gerbang di sana itu dijaga ksatria yang dulu paling setia pada kerajaan.|Sekarang dia cuma ingat satu hal: tidak ada yang boleh lewat.",
        "Kalau kristalmu kurang, lorong yang belum kau lewati mungkin masih menyimpan sesuatu.|Jalur yang pendek memang cepat. Tapi penghuninya juga lebih galak.",
        "Aku sudah terlalu tua untuk mengayun pedang.|Tapi soal menempa, tanganku belum lupa caranya.",
        "Kau mencari temanmu, kan?|Kalau dia masih hidup, kemungkinan besar dia ditahan di balik arena itu.",
    };
    [SerializeField] [TextArea] private string[] farewells = {
        "Hati-hati. Yang di balik gerbang itu tidak akan menunggu kau siap.",
        "Kembali kapan saja. Aku tidak ke mana-mana.",
    };

    private bool talking;
    private bool metBefore;
    private int topicIndex;
    private float bobTime;
    private float prevTimeScale = 1f;
    private Vector3 promptBase;

    private void Awake() {
        if (interactAction.bindings.Count < 2) { interactAction.AddBinding("<Gamepad>/buttonNorth"); }
        if (advanceAction.bindings.Count < 2) {
            advanceAction.AddBinding("<Keyboard>/space");
            advanceAction.AddBinding("<Keyboard>/enter");
            advanceAction.AddBinding("<Mouse>/leftButton");
            advanceAction.AddBinding("<Gamepad>/buttonSouth");
        }
        if (cancelAction.bindings.Count < 2) { cancelAction.AddBinding("<Gamepad>/buttonEast"); }
        if (promptBob != null) { promptBase = promptBob.localPosition; }
    }

    private void Start() {
        if (prompt != null) { prompt.SetVisibleImmediate(false); }
        if (talkBubble != null) { talkBubble.enabled = false; }
    }

    private void OnEnable() { interactAction.Enable(); advanceAction.Enable(); cancelAction.Enable(); }
    private void OnDisable() { interactAction.Disable(); advanceAction.Disable(); cancelAction.Disable(); }

    private void Update() {
        bool near = !talking && PlayerNear();
        if (prompt != null && near != prompt.Visible) { if (near) { prompt.Show(); } else { prompt.Hide(); } }
        if (talkBubble != null) { talkBubble.enabled = near && metBefore; }
        if (alertBubble != null) { alertBubble.enabled = !metBefore && !talking; }

        bobTime += Time.unscaledDeltaTime;
        if (promptBob != null) { promptBob.localPosition = promptBase + Vector3.up * (Mathf.Round(Mathf.Sin(bobTime * 3f) * 1.5f) / 16f); }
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
        talking = true;
        Lock();
        dialogue.Open();
        yield return null;  // tombol E yang membuka dialog tidak ikut melewati baris pertama

        if (!metBefore) {
            foreach (string line in firstMeeting) { yield return SayAndWait(line); }
            metBefore = true;
        } else {
            bool hurt = PlayerHealth.Instance != null && !PlayerHealth.Instance.IsFull;
            yield return SayAndWait(hurt ? hurtGreeting : greetings[Random.Range(0, greetings.Length)]);
        }

        bool leaving = false;
        while (!leaving) {
            dialogue.Say(askLine, true);
            int pick = -1;
            string[] labels = (string[])mainChoices.Clone();
            labels[1] = string.Format(labels[1], forge.RecoveryCost);
            yield return Choose(labels, i => pick = i);

            switch (pick) {
                case 0:
                    dialogue.Close();
                    yield return new WaitForSecondsRealtime(0.18f);
                    yield return forgeMenu.Run(forge);
                    dialogue.Open();
                    yield return null;
                    yield return SayAndWait(afterForgeLine);
                    break;
                case 1:
                    yield return Recovery();
                    break;
                case 2: {
                    string[] parts = talkTopics[topicIndex % talkTopics.Length].Split('|');
                    topicIndex++;
                    foreach (string part in parts) { yield return SayAndWait(part.Trim()); }
                    break;
                }
                default:
                    yield return SayAndWait(farewells[Random.Range(0, farewells.Length)]);
                    leaving = true;
                    break;
            }
        }

        dialogue.Close();
        yield return new WaitForSecondsRealtime(unlockDelay);
        Unlock();
        talking = false;
    }

    private IEnumerator Recovery() {
        switch (forge.CanRecover()) {
            case ForgeResult.HeartFull:
                yield return SayAndWait(recoveryFull);
                yield break;
            case ForgeResult.NotEnoughCrystals:
                yield return SayAndWait(string.Format(recoveryPoor, forge.MissingCrystalsForRecovery()));
                yield break;
            case ForgeResult.Success:
                break;
            default:
                yield break;
        }
        dialogue.Say(string.Format(recoveryAsk, forge.RecoveryCost), true);
        int pick = -1;
        yield return Choose(yesNo, i => pick = i);
        if (pick != 0) {
            yield return SayAndWait(recoveryCancel);
            yield break;
        }
        if (forge.TryRecover() == ForgeResult.Success) {
            PlayerHealth hp = PlayerHealth.Instance;
            yield return SayAndWait(string.Format(recoveryDone, hp.Current, hp.Max));
        } else {
            yield return SayAndWait(string.Format(recoveryPoor, forge.MissingCrystalsForRecovery()));
        }
    }

    // Tampilkan baris; tombol lanjut pertama melengkapi ketikan, berikutnya pindah baris.
    private IEnumerator SayAndWait(string line) {
        dialogue.Say(line);
        yield return null;
        while (true) {
            if (advanceAction.WasPressedThisFrame() || cancelAction.WasPressedThisFrame()) {
                if (dialogue.IsTyping) { dialogue.CompleteLine(); }
                else { break; }
            }
            yield return null;
        }
        yield return null;
    }

    private IEnumerator Choose(string[] labels, System.Action<int> result) {
        // pilihan muncul setelah pertanyaan selesai diketik (atau dilewati)
        while (dialogue.IsTyping) {
            if (advanceAction.WasPressedThisFrame()) { dialogue.CompleteLine(); }
            yield return null;
        }
        int picked = -1;
        dialogue.ShowChoices(labels, i => picked = i);
        yield return null;
        while (picked < 0) {
            if (cancelAction.WasPressedThisFrame()) { picked = labels.Length - 1; dialogue.HideChoices(); break; }
            if (interactAction.WasPressedThisFrame()) { dialogue.SubmitSelected(); }
            yield return null;
        }
        dialogue.HideChoices();
        result(picked);
        yield return null;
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
}
