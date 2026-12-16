using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class GraktharDialogue : MonoBehaviour
{
    [SerializeField] private KiDialogueBox dialogue;
    [SerializeField] private GameObject kiPortrait;
    [SerializeField] private Text speaker;
    [SerializeField] private Texture2D[] illustrations;
    [SerializeField] private DungeonGate arenaGate;
    private static readonly (string speaker, string[] pages)[] Shots = {
        ("Grakthar", new[] { "Manusia lagi?", "Berani juga kau masuk ke wilayahku." }),
        ("Arka", new[] { "Lagi?", "Apa kau bertemu manusia lain sebelum aku?" }),
        ("Grakthar", new[] { "Cih.", "Ada perempuan cerewet yang ditangkap anak buahku." }),
        ("Arka", new[] { "Perempuan?", "Laras?!", "Di mana dia sekarang?" }),
        ("Grakthar", new[] { "Hmph.", "Kau pikir aku harus menjawab pertanyaanmu?" }),
        ("Arka", new[] { "Apa yang kau lakukan padanya?", "Jawab aku!" }),
        ("Grakthar", new[] { "Hahaha!", "Coba kalahkan aku, manusia kecil!", "Baru akan kuberitahu." })
    };

    private readonly InputAction advance = new("Advance", InputActionType.Button, "<Keyboard>/e");
    private Image backdrop;
    private RawImage illustration;
    private AspectRatioFitter framing;
    private Image curtain;
    private OrcPresentation presentation;
    private bool playing;
    private bool completed;
    private bool previousPortraitVisibility;
    private float previousTimeScale;

    public bool CombatStaged { get; private set; }

    private void Awake() {
        advance.AddBinding("<Keyboard>/space");
        advance.AddBinding("<Keyboard>/enter");
        advance.AddBinding("<Mouse>/leftButton");
        advance.AddBinding("<Gamepad>/buttonSouth");
        presentation = GetComponent<OrcPresentation>();
    }

    // The Orc AI calls this only while Arka is inside the arena.
    public bool WaitForIntroduction(Vector3 bossCenter) {
        if (completed || !isActiveAndEnabled || !dialogue) return false;
        if (playing || GameplayState.InputLocked) return true;
        Camera camera = Camera.main;
        if (!camera) return true;
        Vector3 point = camera.WorldToViewportPoint(bossCenter);
        if (point.z > 0 && point.x > 0 && point.x < 1 && point.y > 0 && point.y < 1)
            StartCoroutine(Conversation());
        return true;
    }

    private void BeginDialogue() {
        playing = true;
        previousTimeScale = Time.timeScale;
        GameplayState.IsInDialog = true;
        Time.timeScale = 0f;
        advance.Enable();

        previousPortraitVisibility = kiPortrait.activeSelf;
        kiPortrait.SetActive(false);
        dialogue.SetCinematicLayout(true);
        speaker.gameObject.SetActive(true);
        PrepareOverlays();
    }

    private IEnumerator Conversation() {
        BeginDialogue();
        if (arenaGate) arenaGate.SetEncounterOpen(true);
        dialogue.Open();

        for (int shotIndex = 0; shotIndex < Shots.Length; shotIndex++) {
            var shot = Shots[shotIndex];
            ShowIllustration(shotIndex);
            speaker.text = shot.speaker;
            foreach (string page in shot.pages) {
                yield return ReadPage(page);
            }
        }

        dialogue.Close();
        while (dialogue.GetComponent<UIFade>().Animating) yield return null;
        yield return Fade(0f, 1f, .65f);

        backdrop.gameObject.SetActive(false);
        illustration.gameObject.SetActive(false);
        CombatStaged = true;
        if (arenaGate) arenaGate.SetEncounterOpen(false);
        if (presentation) presentation.Show();
        yield return Fade(1f, 0f, .48f);

        completed = true;
        Release();
    }

    private IEnumerator ReadPage(string page) {
        dialogue.Say(page);
        while (true) {
            yield return null;
            if (!advance.WasPressedThisFrame()) continue;
            if (!dialogue.IsTyping) yield break;
            dialogue.CompleteLine();
        }
    }

    private void PrepareOverlays() {
        Transform parent = dialogue.transform.parent;
        if (!backdrop) {
            backdrop = CreateOverlay<Image>("Cutscene matte", parent);
            backdrop.color = Color.black;
            illustration = CreateOverlay<RawImage>("Cutscene illustration", parent);
            framing = illustration.gameObject.AddComponent<AspectRatioFitter>();
            framing.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            curtain = CreateOverlay<Image>("Cutscene fade", parent);
        }
        // Move reused layers out of the way before inserting them below the dialogue.
        backdrop.transform.SetAsLastSibling();
        illustration.transform.SetAsLastSibling();
        backdrop.transform.SetSiblingIndex(dialogue.transform.GetSiblingIndex());
        illustration.transform.SetSiblingIndex(dialogue.transform.GetSiblingIndex());
        curtain.transform.SetAsLastSibling();
        curtain.gameObject.SetActive(false);
    }

    private void ShowIllustration(int index) {
        Texture2D shot = illustrations != null && index < illustrations.Length ? illustrations[index] : null;
        ShowTexture(shot);
    }

    private void ShowTexture(Texture shot) {
        illustration.rectTransform.localScale = Vector3.one;
        backdrop.gameObject.SetActive(shot != null);
        illustration.gameObject.SetActive(shot != null);
        if (!shot) return;
        illustration.texture = shot;
        framing.aspectRatio = (float)shot.width / shot.height;
    }

    private static T CreateOverlay<T>(string label, Transform parent) where T : Graphic {
        var overlay = new GameObject(label, typeof(RectTransform)).AddComponent<T>();
        var rect = overlay.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        overlay.raycastTarget = false;
        return overlay;
    }

    private IEnumerator Fade(float from, float to, float duration) {
        curtain.gameObject.SetActive(true);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime) {
            curtain.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(from, to, elapsed / duration));
            yield return null;
        }
        curtain.color = new Color(0f, 0f, 0f, to);
    }

    private void Release() {
        advance.Disable();
        if (backdrop) backdrop.gameObject.SetActive(false);
        if (illustration) {
            illustration.gameObject.SetActive(false);
            illustration.texture = null;
        }
        if (reunionPixels) {
            reunionPixels.Release();
            Destroy(reunionPixels);
            reunionPixels = null;
        }
        if (curtain) curtain.gameObject.SetActive(false);
        if (speaker) speaker.gameObject.SetActive(false);
        if (kiPortrait) kiPortrait.SetActive(previousPortraitVisibility);
        if (dialogue) dialogue.SetCinematicLayout(false);
        Time.timeScale = previousTimeScale;
        GameplayState.IsInDialog = false;
        playing = false;
    }

    private void OnDisable() {
        StopAllCoroutines();
        StopReveal();
        interact.Disable();
        if (talkPrompt) talkPrompt.enabled = false;
        if (!playing) return;
        if (dialogue) dialogue.GetComponent<UIFade>().SetVisibleImmediate(false);
        Release();
        if (!completed) CombatStaged = false;
    }

    private void OnDestroy() {
        interact.Dispose();
        advance.Dispose();
    }
}
