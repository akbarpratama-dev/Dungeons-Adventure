using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class OrcWarlordAI
{
    [Header("Bloodrage cinematic")]
    [SerializeField] Sprite transformationImage;
    [SerializeField, Min(0)] float transformTime = 1.25f;
    [SerializeField, Min(0)] float fadeToBlackDuration = .7f;
    [SerializeField, Min(0)] float blackoutDuration = .8f;
    [SerializeField, Min(0)] float cinematicFadeInDuration = .4f;
    [SerializeField, Min(0)] float cinematicHoldDuration = 2.5f;
    [SerializeField, Min(0)] float cinematicFadeOutDuration = .5f;
    [SerializeField, Min(0)] float gameplayFadeInDuration = .5f;
    [SerializeField, Min(1)] float initialZoom = 1f;
    [SerializeField, Min(1)] float finalZoom = 1.12f;
    [SerializeField, Min(0)] float shakeIntensity = 9f;
    [SerializeField, Min(0)] float shakeFrequency = 19f;
    [SerializeField, Range(0, 1)] float redAuraIntensity = .42f;
    [SerializeField, Range(0, 1)] float vignettePulseIntensity = .65f;
    [SerializeField, Min(0)] float bossRecoveryDuration = .8f;

    GameObject transitionRoot;
    CanvasGroup blackout;
    Canvas gameplayHud;
    bool hudVisible, wasLocked;
    float previousSpeed;
    Texture2D vignetteTexture;

    IEnumerator BeginBloodrage() {
        previousSpeed = Time.timeScale;
        wasLocked = GameplayState.IsInDialog;
        GameplayState.IsInDialog = true;
        Time.timeScale = 0f;
        health.CinematicInvulnerable = true;
        player.CinematicInvulnerable = true;
        effects.Hide();
        var hud = FindAnyObjectByType<HUDController>();
        gameplayHud = hud ? hud.GetComponentInParent<Canvas>() : null;
        hudVisible = gameplayHud && gameplayHud.enabled;
        if (gameplayHud) gameplayHud.enabled = false;

        transitionRoot = new GameObject("Bloodrage", typeof(RectTransform), typeof(Canvas));
        var canvas = transitionRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var root = transitionRoot.transform;
        var matte = Layer<Image>("Matte", root);
        matte.color = Color.black;
        matte.enabled = false;
        var picture = Layer<Image>("Transformation", root);
        picture.sprite = transformationImage;
        picture.preserveAspect = true;
        picture.enabled = false;
        var shade = Layer<Image>("Blackout", root);
        shade.color = Color.black;
        blackout = shade.gameObject.AddComponent<CanvasGroup>();
        blackout.alpha = 0f;

        yield return FadeBlack(0, 1, fadeToBlackDuration);
        yield return new WaitForSecondsRealtime(blackoutDuration);

        if (!transformationImage) yield break;
        matte.enabled = true;
        picture.enabled = true;
        var frame = picture.rectTransform;
        frame.localScale = Vector3.one * initialZoom;
        var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = transformationImage.rect.width / transformationImage.rect.height;
        var pulse = Layer<RawImage>("Red aura", frame);
        pulse.texture = MakeVignette();
        var sparks = new RectTransform[52];
        for (int i = 0; i < sparks.Length; i++) {
            var spark = Layer<Image>("Ember", frame);
            spark.color = i % 3 == 0 ? new Color(1f,.14f,.07f,.95f) : new Color(.73f,.025f,.035f,.88f);
            sparks[i] = spark.rectTransform;
        }
        AnimateRage(frame, pulse, sparks, 0);
        yield return FadeBlack(1, 0, cinematicFadeInDuration);
        for (float t = 0; t < cinematicHoldDuration; t += Time.unscaledDeltaTime) {
            AnimateRage(frame, pulse, sparks, t / cinematicHoldDuration);
            yield return null;
        }
        AnimateRage(frame, pulse, sparks, 1);
        yield return FadeBlack(0, 1, cinematicFadeOutDuration);
        frame.localScale = Vector3.one;
        frame.anchoredPosition = Vector2.zero;
        picture.gameObject.SetActive(false);
        matte.enabled = false;
    }

    void AnimateRage(RectTransform frame, RawImage pulse, RectTransform[] sparks, float progress) {
        float t = progress * cinematicHoldDuration;
        float zoom = Mathf.SmoothStep(initialZoom, finalZoom, progress);
        frame.localScale = Vector3.one * zoom;
        float phase = t * shakeFrequency * Mathf.PI * 2;
        float amount = .12f + .88f * progress * progress;
        float height = frame.rect.height;
        float shake = Mathf.Min(shakeIntensity * amount * height / 940f, (zoom - 1f) * height * .4f);
        frame.anchoredPosition = new Vector2(Mathf.Sin(phase * .77f), Mathf.Cos(phase)) * shake;
        float beat = .7f + .3f * Mathf.Cos(t * Mathf.PI * 3.2f);
        pulse.color = new Color(1, 1, 1, (.4f + .6f * progress) * beat);
        for (int i = 0; i < sparks.Length; i++) {
            float side = i % 2 == 0 ? 1 : -1;
            float x = .5f + side * (.21f + .27f * Mathf.Repeat(i * .618f, 1) + .017f * Mathf.Sin(4*t+i));
            float y = Mathf.Repeat(i * .387f + t * (.26f + .055f * (i % 5)), 1);
            var spark = sparks[i];
            spark.anchorMin = spark.anchorMax = new Vector2(x, y);
            spark.anchoredPosition = Vector2.zero;
            spark.sizeDelta = new Vector2(1, 1 + i % 2) * Mathf.Max(1, Mathf.Round(height * (.003f + .002f * (i % 3))));
        }
    }

    Texture2D MakeVignette() {
        const int size = 128;
        vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        vignetteTexture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++) {
            float x = (i % size + .5f) / size * 2 - 1;
            float y = (i / size + .5f) / size * 2 - 1;
            float edge = Mathf.SmoothStep(0, vignettePulseIntensity, Mathf.InverseLerp(.55f, 1.35f, Mathf.Sqrt(x*x+y*y)));
            float aura = redAuraIntensity * Mathf.Exp(-65f * Mathf.Pow(Mathf.Abs(x) - .62f + .13f*y, 2));
            pixels[i] = new Color(Mathf.Lerp(.34f, 1, aura * 2), .005f, .028f, Mathf.Max(edge, aura));
        }
        vignetteTexture.SetPixels32(pixels);
        vignetteTexture.Apply(false, true);
        return vignetteTexture;
    }

    static T Layer<T>(string label, Transform parent) where T : Graphic {
        var layer = new GameObject(label, typeof(RectTransform)).AddComponent<T>();
        layer.raycastTarget = false;
        var rect = layer.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return layer;
    }

    IEnumerator FadeBlack(float from, float to, float duration) {
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime) {
            blackout.alpha = Mathf.SmoothStep(from, to, elapsed / duration);
            yield return null;
        }
        blackout.alpha = to;
    }

    IEnumerator EndBloodrage() {
        Pose("Transform", 0f);
        animator.Update(0f);
        yield return FadeBlack(1, 0, gameplayFadeInDuration);
        for (float elapsed = 0f; elapsed < transformTime; elapsed += Time.unscaledDeltaTime) {
            Pose("Transform", elapsed / transformTime);
            animator.Update(0f);
            yield return null;
        }
        Pose("Transform", .999f);
        animator.Update(0f);
        yield return null;

        enraged = true;
        effects.SetBloodrageHealthColor();
        idleSince = Time.time;
        IdlePose();
        animator.Update(0f);

        CleanupBloodrage();
        effects.Show();
    }

    void CleanupBloodrage() {
        if (!transitionRoot) return;
        transitionRoot.SetActive(false);
        Destroy(transitionRoot);
        transitionRoot = null;
        if (vignetteTexture) Destroy(vignetteTexture);
        if (gameplayHud) gameplayHud.enabled = hudVisible;
        if (health) health.CinematicInvulnerable = false;
        if (player) player.CinematicInvulnerable = false;
        Time.timeScale = previousSpeed;
        GameplayState.IsInDialog = wasLocked;
    }
}
