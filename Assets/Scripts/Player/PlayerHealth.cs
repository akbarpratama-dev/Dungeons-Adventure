using System;
using System.Collections;
using UnityEngine;

// Heart (GDD 6.2). Semua serangan musuh memanggil TakeHit dan mengurangi 1 Heart.
public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [SerializeField] private int maxHealth = 5;
    [SerializeField] private float knockBackThrustAmount = 10f;
    [SerializeField] private float damageRecoveryTime = 1f;

    [Header("Mati")]
    [SerializeField] private string deathTrigger = "Die";
    [Tooltip("Disembunyikan saat Arka tumbang, misalnya pedang yang mengikuti mouse.")]
    [SerializeField] private GameObject[] hideOnDeath;

    public int Current => currentHealth;
    public int Max => maxHealth;

    // (current, max)
    public event Action<int, int> OnHealthChanged;
    // Dipanggil sekali saat Heart mencapai 0 (GDD 6.2 -> Game Over).
    public event Action OnDied;

    public bool IsDead => currentHealth <= 0;

    private int currentHealth;
    private bool canTakeDamage = true;
    private bool dodgeInvulnerable;
    private Knockback knockback;
    private Flash flash;
    private Animator animator;

    private void Awake() {
        Instance = this;
        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
        animator = GetComponent<Animator>();
        currentHealth = maxHealth;
    }

    private void Start() {
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeHit(Transform source) => TryTakeHit(source);

    public bool CinematicInvulnerable { get; set; }

    public bool TryTakeHit(Transform source) {
        if (CinematicInvulnerable) return false;
        if (!canTakeDamage || dodgeInvulnerable || IsDead) { return false; }
        TakeDamage(1);
        knockback.GetKnockedBack(source, knockBackThrustAmount);
        StartCoroutine(flash.FlashRoutine());
        return true;
    }

    public void Heal(int amount) {
        if (IsDead) { return; }
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    // Vitalitas (Meja Tempa Lentera v2): Max Heart +amount dan isi healAmount Heart.
    public void IncreaseMaxHealth(int amount, int healAmount) {
        maxHealth += amount;
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        if (healAmount > 0) { Heal(healAmount); } else { OnHealthChanged?.Invoke(currentHealth, maxHealth); }
    }

    // Pemulihan Vitalitas (Meja Tempa Lentera v2): isi Heart sampai Max Heart saat ini. Bukan revive.
    public void HealToFull() {
        if (IsDead) { return; }
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public bool IsFull => currentHealth >= maxHealth;

    // Dipanggil oleh Dodge untuk i-frames.
    public void SetDodgeInvulnerable(bool value) {
        dodgeInvulnerable = value;
    }

    private void TakeDamage(int damageAmount) {
        canTakeDamage = false;
        currentHealth = Mathf.Max(0, currentHealth - damageAmount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        if (currentHealth <= 0) {
            PlayDeath();
            OnDied?.Invoke();
            return;
        }
        StartCoroutine(DamageRecoveryRoutine());
    }

    // Animasi tumbang (GDD 6.2). Berjalan di unscaled time karena Game Over memakai slow-motion
    // lalu menghentikan waktu; frame terakhir (terbaring) tetap ditahan.
    private void PlayDeath() {
        if (hideOnDeath != null) {
            foreach (GameObject go in hideOnDeath) {
                if (go != null) { go.SetActive(false); }
            }
        }
        if (animator != null) {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.SetTrigger(deathTrigger);
        }
    }

    private IEnumerator DamageRecoveryRoutine() {
        yield return new WaitForSeconds(damageRecoveryTime);
        canTakeDamage = true;
    }

    public void ProtectSpawn() => StartCoroutine(SpawnProtection());
    private IEnumerator SpawnProtection() {
        canTakeDamage = false;
        yield return new WaitForSeconds(2f);
        canTakeDamage = true;
    }
}
