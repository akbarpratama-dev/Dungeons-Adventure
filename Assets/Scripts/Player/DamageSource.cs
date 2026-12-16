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

    private readonly HashSet<EnemyHealth> hitThisSwing = new();
    private readonly List<Collider2D> overlaps = new();

    public void BeginSwing() {
        hitThisSwing.Clear();
        // A consecutive swing can start while the previous contact is still active.
        Physics2D.SyncTransforms();
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        GetComponent<Collider2D>().Overlap(filter, overlaps);
        foreach (var other in overlaps) TryHit(other);
    }

    private void OnTriggerEnter2D(Collider2D other) => TryHit(other);

    private void TryHit(Collider2D other) {
        if (GameplayState.InputLocked) return;
        var enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy && !enemy.IsDead && !enemy.CinematicInvulnerable && hitThisSwing.Add(enemy))
            enemy.TakeDamage(damageAmount * damageMultiplier);
    }
}
