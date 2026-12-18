using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Counter Nyr Crystal di pojok kanan atas: [angka] [ikon].
// Angka digambar dari sprite digit pixel. Saat jumlah >= biaya Meja Tempa Lentera, angka berwarna cyan dan ikon berdenyut.
// Saat kristal diambil, ikon kecil terbang dari posisi kristal di dunia ke counter; angka bertambah saat ikon tiba,
// dan ikon counter berganti ke jenis kristal yang terakhir diambil (hijau/biru).
public class CrystalCounterUI : MonoBehaviour
{
    public static CrystalCounterUI Instance { get; private set; }

    [SerializeField] private RectTransform digitContainer;
    [SerializeField] private RectTransform icon;
    [SerializeField] private Sprite bossKeyGlow;
    [SerializeField] private Sprite checkpointLantern;
    [SerializeField] private Sprite[] digitSprites = new Sprite[10];
    [SerializeField] private float digitSpacing = -1f;

    [Header("Penekanan")]
    [SerializeField] private int highlightThreshold = 5;
    [SerializeField] private Color normalColor = new Color(0.91f, 0.886f, 0.831f);
    [SerializeField] private Color highlightColor = new Color(0.31f, 0.70f, 0.69f);
    [SerializeField] private float pulseScale = 1.12f;
    [SerializeField] private float pulseSpeed = 4f;

    [Header("Pop saat bertambah")]
    [SerializeField] private float gainPopScale = 1.35f;
    [SerializeField] private float gainPopDuration = 0.2f;

    [Header("Kristal terbang ke counter")]
    [SerializeField] private Sprite flySprite;
    [SerializeField] private float flyDuration = 0.45f;
    [SerializeField] private float flyArcHeight = 30f;
    [SerializeField] private float flyStartScale = 1.4f;

    private class Flyer { public RectTransform rt; public Vector2 from; public float t; public int amount; public Sprite sprite; }
    private readonly List<Flyer> flyers = new List<Flyer>();
    private int pending;

    private readonly List<Image> digits = new List<Image>();
    private ResourceManager resources;
    private int lastValue = -1;
    private bool highlighted;
    private float popTimer;
    private Image bossKeyImage;
    private Text objective;
    private float objectiveTime;
    private const float FadeIn = .35f, Hold = 6f, FadeOut = .5f;

    private void UpdateObjective() {
        if (!objective || !story) return;
        if (GameplayState.InputLocked) {
            objective.enabled = false;
            return;
        }
        string current = story.Objective;
        if (objective.text != current) {
            objective.text = current;
            objectiveTime = 0;
        }
        float end = FadeIn + Hold + FadeOut;
        objective.enabled = objectiveTime < end;
        if (!objective.enabled) return;
        objective.rectTransform.anchoredPosition = Vector2.down * (bossKeyImage && bossKeyImage.transform.parent.gameObject.activeSelf ? 60f : 30f);
        float alpha = Mathf.Min(objectiveTime / FadeIn, (end - objectiveTime) / FadeOut);
        objective.canvasRenderer.SetAlpha(Mathf.Clamp01(alpha));
        objectiveTime += Time.unscaledDeltaTime;
    }
    private GraktharDialogue story;

    public void ShowObjective(GraktharDialogue source, Font font) {
        story = source;
        objective = new GameObject("Objective", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        var rect = objective.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(204, 36);
        objective.font = font;
        objective.fontSize = 9;
        objective.enabled = false;
        objective.alignment = TextAnchor.UpperRight;
        objective.color = new Color32(255, 226, 164, 255);
        objective.raycastTarget = false;

        var outline = objective.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0, 0, 0, .95f);
        outline.effectDistance = new Vector2(1, -1);
        gameObject.AddComponent<InteractionGuide>().Init(objective);
    }

    private void Awake() {
        Instance = this;
    }

    private void Start() {
        resources = ResourceManager.Instance;
        if (resources == null) { return; }
        resources.OnCrystalsChanged += HandleChanged;
        Refresh(resources.Crystals);
    }

    private void OnDestroy() {
        if (resources != null) { resources.OnCrystalsChanged -= HandleChanged; }
    }

    // Dipanggil PickupItem tepat sebelum kristal ditambahkan ke ResourceManager.
    public void FlyFromWorld(Vector3 worldPos, int amount, Sprite sprite = null) {
        Camera cam = Camera.main;
        Canvas canvas = GetComponentInParent<Canvas>();
        Sprite use = sprite != null ? sprite : flySprite;
        if (cam == null || canvas == null || use == null) { return; }

        RectTransform space = (RectTransform)transform;
        Vector2 screen = cam.WorldToScreenPoint(worldPos);
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, uiCam, out Vector2 local)) { return; }

        var go = new GameObject("Flying Crystal", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(space, false);
        rt.sizeDelta = use.rect.size;
        var img = go.GetComponent<Image>();
        img.sprite = use;
        img.raycastTarget = false;
        rt.localPosition = local; // relatif ke pivot counter, sama ruang dengan icon.localPosition

        pending += amount;
        flyers.Add(new Flyer { rt = rt, from = local, t = 0f, amount = amount, sprite = use });
    }

    private void HandleChanged(int value) {
        Refresh(value - pending);
    }

    private void Update() {
        UpdateBossKey();
        UpdateObjective();
        UpdateFlyers();
        float scale = 1f;
        if (highlighted) {
            float w = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
            scale = Mathf.Lerp(1f, pulseScale, w);
        }
        if (popTimer > 0f) {
            popTimer -= Time.unscaledDeltaTime;
            scale = Mathf.Max(scale, Mathf.Lerp(1f, gainPopScale, popTimer / gainPopDuration));
        }
        icon.localScale = new Vector3(scale, scale, 1f);
    }

    private void UpdateBossKey() {
        var player = PlayerController.Instance;
        Sprite key = player ? player.BossKeyIcon : null;
        if (!bossKeyImage && key) {
            const float size = 22f;
            const float gap = 8f;
            var row = new GameObject("Boss Key", typeof(RectTransform));
            var rect = (RectTransform)row.transform;
            rect.SetParent(icon.parent, false);
            rect.anchorMin = icon.anchorMin;
            rect.anchorMax = icon.anchorMax;
            rect.sizeDelta = Vector2.one * size;
            rect.anchoredPosition = icon.anchoredPosition + icon.rect.center
                + Vector2.down * (icon.rect.height * .5f + gap + size * .5f);

            if (bossKeyGlow)
                CreateKeyImage(rect, "Glow", bossKeyGlow, 34f, new Color(1f, .68f, .25f, .28f));
            bossKeyImage = CreateKeyImage(rect, "Icon", key, size, Color.white);
        }
        if (bossKeyImage) bossKeyImage.transform.parent.gameObject.SetActive(key != null);
    }

    private static Image CreateKeyImage(RectTransform parent, string name, Sprite sprite, float size, Color color) {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.sizeDelta = Vector2.one * size;
        image.sprite = sprite;
        image.color = color;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private void UpdateFlyers() {
        Vector2 to = icon.localPosition;
        for (int i = flyers.Count - 1; i >= 0; i--) {
            Flyer f = flyers[i];
            if (f.rt == null) { flyers.RemoveAt(i); continue; }
            f.t += Time.unscaledDeltaTime / flyDuration;
            float k = Mathf.Clamp01(f.t);
            float e = k * k * (3f - 2f * k);
            Vector2 p = Vector2.Lerp(f.from, to, e);
            p.y += Mathf.Sin(k * Mathf.PI) * flyArcHeight;
            f.rt.localPosition = p;
            float s = Mathf.Lerp(flyStartScale, 1f, e);
            f.rt.localScale = new Vector3(s, s, 1f);
            if (k >= 1f) {
                Destroy(f.rt.gameObject);
                flyers.RemoveAt(i);
                pending = Mathf.Max(0, pending - f.amount);
                if (f.sprite != null && icon.TryGetComponent(out Image iconImage)) { iconImage.sprite = f.sprite; }
                if (resources != null) { Refresh(resources.Crystals - pending); }
            }
        }
    }

    private void Refresh(int value) {
        if (lastValue >= 0 && value > lastValue) { popTimer = gainPopDuration; }
        lastValue = value;
        highlighted = value >= highlightThreshold;

        string text = Mathf.Max(0, value).ToString();
        while (digits.Count < text.Length) {
            var go = new GameObject("Digit " + digits.Count, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(digitContainer, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            digits.Add(img);
        }

        // Disusun dari kanan ke kiri, rapat ke ikon.
        float x = 0f;
        for (int i = 0; i < digits.Count; i++) {
            bool used = i < text.Length;
            digits[i].gameObject.SetActive(used);
            if (!used) { continue; }
            char c = text[text.Length - 1 - i];
            Sprite s = digitSprites[c - '0'];
            digits[i].sprite = s;
            digits[i].color = highlighted ? highlightColor : normalColor;
            var rt = (RectTransform)digits[i].transform;
            rt.sizeDelta = s.rect.size;
            rt.anchoredPosition = new Vector2(-x, 0f);
            x += s.rect.width + digitSpacing;
        }
    }

    public CanvasGroup CreateCheckpointNotice() {
        var label = Instantiate(objective, GetComponentInParent<Canvas>().transform, false);
        label.name = "Checkpoint";
        label.text = "Checkpoint tersimpan";
        label.fontSize = 11;
        label.alignment = TextAnchor.MiddleCenter;
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f,0);
        rect.pivot = new Vector2(.5f,0);
        rect.anchoredPosition = new Vector2(0,16);
        label.enabled = true;
        label.canvasRenderer.SetAlpha(1);
        if (checkpointLantern) {
            var lantern = new GameObject("Lantern", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            lantern.transform.SetParent(rect, false);
            lantern.sprite = checkpointLantern;
            lantern.preserveAspect = true;
            lantern.raycastTarget = false;
            lantern.rectTransform.sizeDelta = Vector2.one * 18;
            lantern.rectTransform.anchoredPosition = Vector2.left * (label.preferredWidth * .5f + 12);
            var glow = lantern.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(1, .62f, .1f, .34f);
            glow.effectDistance = Vector2.one;
        }
        return label.gameObject.AddComponent<CanvasGroup>();
    }
}
