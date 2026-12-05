using System;
using System.Collections;
using UnityEngine;

// Heart (GDD 6.2). Semua serangan musuh memanggil TakeHit dan mengurangi 1 Heart.
public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance { get; private set; }

    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float knockBackThrustAmount = 10f;
    [SerializeField] private float damageRecoveryTime = 1f;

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

    private void Awake() {
        Instance = this;
        flash = GetComponent<Flash>();
        knockback = GetComponent<Knockback>();
        currentHealth = maxHealth;
    }

    private void Start() {
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeHit(Transform source) {
        if (!canTakeDamage || dodgeInvulnerable || currentHealth <= 0) { return; }
        TakeDamage(1);
        knockback.GetKnockedBack(source, knockBackThrustAmount);
        StartCoroutine(flash.FlashRoutine());
    }

    public void Heal(int amount) {
        if (IsDead) { return; }
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    // Untuk upgrade Hayat Tambahan (GDD 8.3).
    public void IncreaseMaxHealth(int amount, int healAmount) {
        maxHealth += amount;
        Heal(healAmount);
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
            OnDied?.Invoke();
            return;
        }
        StartCoroutine(DamageRecoveryRoutine());
    }

    private IEnumerator DamageRecoveryRoutine() {
        yield return new WaitForSeconds(damageRecoveryTime);
        canTakeDamage = true;
    }
}
