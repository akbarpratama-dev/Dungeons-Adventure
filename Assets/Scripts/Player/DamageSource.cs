using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Hitbox pedang Arka. Damage = damage dasar x pengali Tebasan Kuat (Meja Tempa Lentera v2).
public class DamageSource : MonoBehaviour
{
    [SerializeField] private int damageAmount = 1;
    [Tooltip("Diatur oleh ForgeUpgradeManager (1 = 100%). Nilai mutlak, bukan ditumpuk.")]
    [SerializeField] private float damageMultiplier = 1f;

    public int BaseDamage => damageAmount;
    public float DamageMultiplier => damageMultiplier;

    public void SetDamageMultiplier(float multiplier) {
        damageMultiplier = Mathf.Max(0f, multiplier);
    }

    private void OnTriggerEnter2D(Collider2D other) {
        EnemyHealth enemyHealth = other.gameObject.GetComponent<EnemyHealth>();
        enemyHealth?.TakeDamage(damageAmount * damageMultiplier);
    }
}
