using UnityEngine;
using UnityEngine.Rendering.Universal;

// Pickup yang melayang di atas bayangannya, bersinar (merah = Heart, cyan = Nyr Crystal),
// dan tersedot ke Arka saat Arka mendekat. Tidak perlu tombol interaksi (GDD 7.3).
public class PickupItem : MonoBehaviour
{
    public enum PickupType { NyrCrystal, Heart }

    [SerializeField] private PickupType type = PickupType.NyrCrystal;
    [SerializeField] private int amount = 1;
    [SerializeField, Min(0f)] private float staminaRestore;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [SerializeField] private Transform shadow;
    [SerializeField] private float hoverHeight = 0.35f;
    [SerializeField] private float bobAmplitude = 0.06f;
    [SerializeField] private float bobSpeed = 3f;

    [Header("Glow")]
    [SerializeField] private Color glowColor = new Color(0.31f, 0.86f, 0.9f);
    [SerializeField] private SpriteRenderer halo;
    [SerializeField] private Light2D glowLight;
    [SerializeField] private float haloMinAlpha = 0.35f;
    [SerializeField] private float haloMaxAlpha = 0.65f;
    [SerializeField] private float lightMinIntensity = 0.8f;
    [SerializeField] private float lightMaxIntensity = 1.6f;
    [SerializeField] private float glowPulseSpeed = 4f;
    [SerializeField] private float spawnFlashBoost = 2.5f;
    [SerializeField] private float spawnFlashDuration = 0.4f;

    [Header("Muncul dari musuh")]
    [SerializeField] private float spawnPopHeight = 0.5f;
    [SerializeField] private float spawnPopDuration = 0.35f;
    [SerializeField] private float spawnScatter = 0.35f;

    [Header("Sedot ke Arka")]
    [SerializeField] private float collectDelay = 0.25f;
    [SerializeField] private float magnetRadius = 2f;
    [SerializeField] private float magnetStartSpeed = 3f;
    [SerializeField] private float magnetAcceleration = 25f;
    [SerializeField] private float magnetMaxSpeed = 14f;
    [SerializeField] private float collectDistance = 0.25f;
    [SerializeField] private Vector2 playerTargetOffset = new Vector2(0f, 0.1f);

    [Header("Efek collect")]
    [SerializeField] private PickupBurst burstPrefab;

    public int CrystalAmount => type == PickupType.NyrCrystal ? amount : 0;

    private float age;
    private float magnetSpeed;
    private bool magnetized;
    private Vector3 spawnStart;
    private Vector3 spawnEnd;
    private float bobPhase;
    private Vector3 shadowBaseScale = Vector3.one;

    private void Start() {
        spawnStart = transform.position;
        spawnEnd = spawnStart + (Vector3)(Random.insideUnitCircle * spawnScatter);
        bobPhase = Random.value * Mathf.PI * 2f;
        if (shadow != null) { shadowBaseScale = shadow.localScale; }
        if (glowLight != null) { glowLight.color = glowColor; }
    }

    private void Update() {
        age += Time.deltaTime;

        float pop = 0f;
        if (age < spawnPopDuration) {
            float k = age / spawnPopDuration;
            transform.position = Vector3.Lerp(spawnStart, spawnEnd, k);
            pop = Mathf.Sin(k * Mathf.PI) * spawnPopHeight;
        }

        float bob = Mathf.Sin(age * bobSpeed + bobPhase) * bobAmplitude;
        float height = hoverHeight + bob + pop;
        if (visual != null) { visual.localPosition = new Vector3(0f, height, 0f); }
        if (shadow != null) {
            // Makin tinggi melayang, bayangan makin kecil.
            float s = Mathf.Lerp(1f, 0.7f, Mathf.InverseLerp(hoverHeight - bobAmplitude, hoverHeight + spawnPopHeight, height));
            shadow.localScale = shadowBaseScale * s;
        }

        UpdateGlow();

        if (age >= Mathf.Max(collectDelay, spawnPopDuration)) { UpdateMagnet(); }
    }

    private void UpdateGlow() {
        float wave = (Mathf.Sin(age * glowPulseSpeed + bobPhase) + 1f) * 0.5f;
        // Kilau lebih terang sesaat ketika baru jatuh.
        float flash = age < spawnFlashDuration ? Mathf.Lerp(spawnFlashBoost, 1f, age / spawnFlashDuration) : 1f;

        if (halo != null) {
            Color c = glowColor;
            c.a = Mathf.Clamp01(Mathf.Lerp(haloMinAlpha, haloMaxAlpha, wave) * flash);
            halo.color = c;
        }
        if (glowLight != null) {
            glowLight.intensity = Mathf.Lerp(lightMinIntensity, lightMaxIntensity, wave) * flash;
        }
    }

    private void UpdateMagnet() {
        PlayerController player = PlayerController.Instance;
        PlayerHealth health = PlayerHealth.Instance;
        if (player == null || (health != null && health.IsDead)) { return; }

        Vector3 target = player.transform.position + (Vector3)playerTargetOffset;
        Vector3 toTarget = target - transform.position;
        float dist = toTarget.magnitude;

        if (!magnetized) {
            if (dist > magnetRadius) { return; }
            magnetized = true;
            magnetSpeed = magnetStartSpeed;
        }

        magnetSpeed = Mathf.Min(magnetMaxSpeed, magnetSpeed + magnetAcceleration * Time.deltaTime);
        float step = magnetSpeed * Time.deltaTime;
        if (dist <= collectDistance || step >= dist) {
            Collect();
            return;
        }
        transform.position += toTarget / dist * step;
    }

    public string Source { get; set; }

    private void Collect() {
        if (Source != null && CheckpointRun.Current) {
            CheckpointRun.Current.Data.pending.Remove(Source);
            CheckpointRun.Current.Changed();
        }
        Vector3 fxPos = visual != null ? visual.position : transform.position;
        if (burstPrefab != null) {
            PickupBurst burst = Instantiate(burstPrefab, fxPos, Quaternion.identity);
            burst.Play(glowColor);
        }

        if (type == PickupType.NyrCrystal) {
            // Ikon kristal terbang ke counter HUD; angka bertambah saat ikon tiba.
            Sprite icon = visual != null && visual.TryGetComponent(out SpriteRenderer vsr) ? vsr.sprite : null;
            if (CrystalCounterUI.Instance != null) { CrystalCounterUI.Instance.FlyFromWorld(fxPos, amount, icon); }
            if (ResourceManager.Instance != null) { ResourceManager.Instance.AddCrystals(amount); }
            if (PlayerStamina.Instance != null) { PlayerStamina.Instance.Restore(staminaRestore); }
        } else {
            if (PlayerHealth.Instance != null) { PlayerHealth.Instance.Heal(amount); }
        }
        Destroy(gameObject);
    }
}
