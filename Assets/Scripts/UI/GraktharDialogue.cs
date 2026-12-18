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
        ("Grakthar", new[] { "Hahaha!", "Coba kalahkan aku dulu, manusia kecil!" })
    };

    private readonly InputAction advance = new("Advance", InputActionType.Button, "<Keyboard>/e");
    private enum SkippableScene { None, Introduction, Reunion }
    private SkippableScene skippableScene;
    private readonly InputAction skip = new("SkipCutscene", InputActionType.Button, "<Keyboard>/escape");
    private Text skipLabel;
    private float skipHeld;

    private Image backdrop;
    private RawImage illustration;
    private AspectRatioFitter framing;
    private Image curtain;
    private OrcPresentation presentation;
    private bool playing;
    private bool completed;
    private bool previousPortraitVisibility;
    private float previousTimeScale;

    public Font DialogueFont => speaker.font;
    public bool CombatStaged { get; private set; }

    private void Awake() {
        advance.AddBinding("<Keyboard>/space");
        advance.AddBinding("<Keyboard>/enter");
        advance.AddBinding("<Mouse>/leftButton");
        advance.AddBinding("<Gamepad>/buttonSouth");
        skip.AddBinding("<Gamepad>/start");
        presentation = GetComponent<OrcPresentation>();
    }

    // The Orc AI calls this only while Arka is inside the arena.
    public bool WaitForIntroduction() {
        if (completed && !CombatStaged) {
            CombatStaged = true;
            if (presentation) presentation.Show();
        }
        if (completed || !isActiveAndEnabled || !dialogue) return false;
        if (playing || GameplayState.InputLocked) return true;
        if (CheckpointRun.Current)
            CheckpointRun.Current.Reach(4);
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
        EnableSkip(SkippableScene.Introduction);
        CombatStaged = true;
        backdrop.gameObject.SetActive(false);
        illustration.gameObject.SetActive(false);
        follow = FindAnyObjectByType<ScreenPixelCameraFollow>();
        if (follow) {
            follow.RevealTarget = transform;
            yield return Pan(0, 1);
        }
        yield return new WaitForSecondsRealtime(.65f);
        yield return Fade(0, 1, .25f);
        ShowIllustration(0);
        if (follow) {
            follow.RevealTarget = null;
            follow.RevealWeight = 0;
        }
        yield return Fade(1, 0, .3f);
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
        StageCombat();
        yield return Fade(1f, 0f, .48f);
        FinishIntroduction();
    }

    private void StageCombat() {
        if (arenaGate) arenaGate.SetEncounterOpen(false);
        if (presentation) presentation.Show();
    }

    private void FinishIntroduction() {
        completed = true;
        if (CheckpointRun.Current) {
            CheckpointRun.Current.Data.intro = true;
        }
        Release();
    }

    private void EnableSkip(SkippableScene scene) {
        skippableScene = scene;
        skipHeld = 0f;
        skip.Enable();
        if (!skipLabel) {
            skipLabel = CreateOverlay<Text>("Cutscene skip", dialogue.transform.parent);
            skipLabel.font = speaker.font;
            skipLabel.fontSize = Mathf.RoundToInt(speaker.fontSize * .62f);
            skipLabel.alignment = TextAnchor.UpperRight;
            skipLabel.rectTransform.offsetMax = new Vector2(-skipLabel.fontSize, -skipLabel.fontSize * .7f);
            var outline = skipLabel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, .85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }
        skipLabel.text = "Tahan Esc untuk lewati";
        skipLabel.transform.SetAsLastSibling();
        skipLabel.gameObject.SetActive(true);
    }

    private void UpdateSkip() {
        if (skippableScene == SkippableScene.None) return;
        const float holdDuration = .8f;
        skipHeld = skip.IsPressed() ? skipHeld + Time.unscaledDeltaTime : 0f;
        skipLabel.color = new Color(.91f, .89f, .83f, Mathf.Lerp(.55f, 1f, skipHeld / holdDuration));
        if (skipHeld < holdDuration) return;

        var scene = skippableScene;
        DisableSkip();
        StopAllCoroutines();
        StartCoroutine(SkipScene(scene));
    }

    private IEnumerator SkipScene(SkippableScene scene) {
        dialogue.Close();
        float alpha = curtain.gameObject.activeSelf ? curtain.color.a : 0f;
        yield return Fade(alpha, 1f, .4f);
        if (follow) {
            follow.RevealTarget = null;
            follow.RevealWeight = 0f;
        }
        backdrop.gameObject.SetActive(false);
        illustration.gameObject.SetActive(false);
        if (scene == SkippableScene.Introduction) StageCombat();
        yield return Fade(1f, 0f, .6f);
        if (scene == SkippableScene.Introduction) FinishIntroduction();
        else FinishReunion();
    }

    private void DisableSkip() {
        skippableScene = SkippableScene.None;
        skip.Disable();
        if (skipLabel) skipLabel.gameObject.SetActive(false);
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
        DisableSkip();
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
        if (talkPrompt) talkPrompt.enabled = false;
        if (!playing) return;
        if (dialogue) dialogue.GetComponent<UIFade>().SetVisibleImmediate(false);
        Release();
        if (!completed) {
            CombatStaged = false;
            if (follow && follow.RevealTarget == transform) {
                follow.RevealTarget = null;
                follow.RevealWeight = 0;
            }
        }
    }

    private void OnDestroy() {
        advance.Dispose();
        skip.Dispose();
        if (skipLabel) Destroy(skipLabel.gameObject);
    }
}
