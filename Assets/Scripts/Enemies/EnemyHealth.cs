using System;
using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private int startingHealth = 3;
    [SerializeField] private GameObject deathVFXPrefab;
    [SerializeField] private float knockBackThrust = 15f;

    [Header("Mati beranimasi (opsional)")]
    [Tooltip("Nama state Animator untuk animasi mati. Kosong = musuh langsung hilang (perilaku Slime).")]
    [SerializeField] private string deathAnimState = "";
    [SerializeField] private bool keepCorpse;
    [Tooltip("Berapa lama tubuh tetap terlihat setelah animasi mati dimulai.")]
    [SerializeField] private float corpseDuration = 1f;
    [SerializeField] private float corpseFadeDuration = 0.4f;

    // Heart sudah habis (termasuk jeda singkat sebelum DetectDeath). AI wajib berhenti.
    public bool IsDead => isDead || currentHealth <= DeadEpsilon;
    private const float DeadEpsilon = 0.0001f;
    public event Action OnDied;
    // (sekarang, maksimum). Desimal karena Tebasan Kuat memberi damage 1,2x / 1,4x.
    public event Action<float, float> OnHealthChanged;

    private float currentHealth;

    // Daftar musuh aktif. Dipakai DungeonRoom supaya tidak memanggil FindObjectsByType tiap frame.
    private static readonly System.Collections.Generic.List<EnemyHealth> active = new System.Collections.Generic.List<EnemyHealth>();
    public static System.Collections.Generic.IReadOnlyList<EnemyHealth> Active => active;

    private void OnEnable() { active.Add(this); }
    private void OnDisable() { active.Remove(this); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() { active.Clear(); }
    private bool isDead;
    private Knockback knockback;
    private Flash flash;

    private void Awake() {
        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
        currentHealth = startingHealth;
    }

    public void TakeDamage(int damage) => TakeDamage((float)damage);

    public bool CinematicInvulnerable { get; set; }

    public void TakeDamage(float damage) => TakeDamage(damage, Vector2.zero);

    public void TakeDamage(float damage, Vector2 pushDirection) {
        if (CinematicInvulnerable) return;
        if (IsDead || damage <= 0f) { return; }
        currentHealth = Mathf.Max(0f, currentHealth - damage);
        if (currentHealth <= DeadEpsilon) { currentHealth = 0f; }
        OnHealthChanged?.Invoke(currentHealth, startingHealth);
        if (knockBackThrust > 0f) {
            if (pushDirection == Vector2.zero)
                knockback.GetKnockedBack(PlayerController.Instance.transform, knockBackThrust);
            else
                knockback.GetKnockedBack(pushDirection, knockBackThrust);
        } else if (pushDirection != Vector2.zero && TryGetComponent(out OrcWarlordAI orc)) {
            orc.PushOnHurt(pushDirection);
        }
        StartCoroutine(flash.FlashRoutine());
        StartCoroutine(CheckDetectDeathRoutine());
    }

    private IEnumerator CheckDetectDeathRoutine() {
        yield return new WaitForSeconds(flash.GetRestoreMatTime());
        DetectDeath();
    }

    public void DetectDeath() {
        if (currentHealth > DeadEpsilon || isDead) { return; }
        isDead = true;
        if (deathVFXPrefab != null) { Instantiate(deathVFXPrefab, transform.position, Quaternion.identity); }
        // Drop Nyr Crystal / Heart Pickup (GDD 7.3).
        if (TryGetComponent(out EnemyDrop drop)) { drop.Drop(); }
        OnDied?.Invoke();

        if (!keepCorpse && string.IsNullOrEmpty(deathAnimState)) {
            Destroy(gameObject);
        } else {
            StartCoroutine(CorpseRoutine());
        }
    }

    private IEnumerator CorpseRoutine() {
        // Tubuh tidak lagi menghalangi, menerima hit, atau bergerak.
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) { c.enabled = false; }
        if (TryGetComponent(out Rigidbody2D rb)) {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }
        if (!string.IsNullOrEmpty(deathAnimState) && TryGetComponent(out Animator animator) && animator.speed > 0f) {
            animator.Play(deathAnimState, 0, 0f);
        }
        if (keepCorpse) { yield break; }

        yield return new WaitForSeconds(corpseDuration);

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        float t = 0f;
        while (sr != null && t < corpseFadeDuration) {
            t += Time.deltaTime;
            Color c = sr.color;
            c.a = 1f - Mathf.Clamp01(t / corpseFadeDuration);
            sr.color = c;
            yield return null;
        }
        Destroy(gameObject);
    }

    public string SpawnId { get; set; }
    public void RestoreDeath() {
        isDead = true;
        currentHealth = 0;
        if (TryGetComponent(out OrcWarlordAI boss)) {
            foreach (var collider in GetComponentsInChildren<Collider2D>()) collider.enabled = false;
            GetComponent<Rigidbody2D>().simulated = false;
            boss.RestoreCorpse();
        } else gameObject.SetActive(false);
    }
}
