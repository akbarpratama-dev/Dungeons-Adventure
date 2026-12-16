using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class CrimsonSlashProjectile : MonoBehaviour
{
    [SerializeField] Sprite[] waves;
    [SerializeField] Sprite[] impacts;
    [SerializeField, Min(.01f)] float speed = 12f;
    [SerializeField, Min(.01f)] float range = 5f;
    [SerializeField] Vector2 hitbox = new(1.2f, 3f);
    [SerializeField] LayerMask collisionLayers = Physics2D.DefaultRaycastLayers;
    [SerializeField, Min(.01f)] float impactDuration = .2f;

    readonly List<RaycastHit2D> hits = new();
    PlayerController owner;
    SpriteRenderer visual;
    Vector2 direction;
    float damage, angle, remaining, elapsed;
    readonly HashSet<EnemyHealth> struck = new();
    bool stopped;

    public void Launch(PlayerController player, Vector2 aim, float amount) {
        owner = player;
        visual = GetComponent<SpriteRenderer>();
        direction = aim.normalized;
        damage = amount;
        angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.SetPositionAndRotation(player.transform.position, Quaternion.Euler(0, 0, angle));
        remaining = range;
        visual.sprite = waves[0];
        // Sweep the gap from the player to the muzzle as well.
        var extents = player.GetComponent<Collider2D>().bounds.extents;
        Sweep(Mathf.Abs(direction.x) * extents.x + Mathf.Abs(direction.y) * extents.y + .3f);
    }

    void Update() {
        if (!owner || !owner.isActiveAndEnabled || PlayerHealth.Instance == null ||
            PlayerHealth.Instance.IsDead || GameplayState.IsGameOver || GameplayState.IsInDialog) {
            Destroy(gameObject);
            return;
        }
        if (GameplayState.IsPaused) return;
        elapsed += Time.deltaTime;
        visual.sprite = waves[(int)(elapsed * 20f) % waves.Length];
    }

    void FixedUpdate() {
        if (stopped || GameplayState.InputLocked || !owner || !PlayerHealth.Instance || PlayerHealth.Instance.IsDead) return;
        float step = Mathf.Min(speed * Time.fixedDeltaTime, remaining);
        Sweep(step);
        remaining -= step;
        if (!stopped && remaining <= 0f) StopWave();
    }

    void StopWave() {
        stopped = true;
        visual.enabled = false;
        Destroy(gameObject);
    }

    void Impact(Vector2 point) {
        var effect = new GameObject("Crimson Impact").AddComponent<CrimsonImpact>();
        effect.transform.position = point;
        effect.Play(impacts, impactDuration, visual.sortingOrder + 1);
    }

    void Sweep(float distance) {
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(collisionLayers);
        Physics2D.BoxCast(transform.position, hitbox, angle, direction, filter, hits, distance);
        foreach (var hit in hits) {
            var other = hit.collider;
            if (other.transform.IsChildOf(owner.transform)) continue;
            var enemy = other.GetComponentInParent<EnemyHealth>();
            Vector2 point = hit.distance > 0 ? hit.point : other.ClosestPoint(transform.position);
            if (enemy) {
                if (enemy.IsDead || !struck.Add(enemy)) continue;
                Impact(point);
                if (enemy.CinematicInvulnerable) {
                    StopWave();
                    return;
                }
                enemy.TakeDamage(damage, direction);
                if (GameplayState.IsInDialog) {
                    StopWave();
                    return;
                }
                continue;
            }
            if (other.isTrigger) continue;
            Impact(point);
            StopWave();
            return;
        }
        transform.position += (Vector3)(direction * distance);
    }
}
