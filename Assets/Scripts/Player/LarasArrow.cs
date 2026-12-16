using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class LarasArrow : MonoBehaviour
{
    private readonly List<RaycastHit2D> hits = new();
    private PlayerController owner;
    private Vector2 direction;
    private float speed, remaining, damage;

    public void Launch(PlayerController player, Sprite sprite, Vector2 aim, float velocity,
                       float range, float offset, float amount) {
        owner = player;
        direction = aim;
        speed = velocity;
        remaining = range;
        damage = amount;
        var visual = GetComponent<SpriteRenderer>();
        visual.sprite = sprite;
        visual.sortingOrder = 5;
        transform.localScale = Vector3.one * 1.4f;
        Advance(offset);
    }

    private void Update() {
        if (!owner || GameplayState.IsInDialog || GameplayState.IsGameOver) {
            Destroy(gameObject);
            return;
        }
        if (!GameplayState.InputLocked) Advance(speed * Time.deltaTime);
    }

    private void Advance(float step) {
        float distance = Mathf.Min(remaining, step);
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(Physics2D.DefaultRaycastLayers);
        Physics2D.CircleCast(transform.position, .09f, direction, filter, hits, distance);
        foreach (var hit in hits) {
            var other = hit.collider;
            if (other.transform.IsChildOf(owner.transform)) continue;
            var enemy = other.GetComponentInParent<EnemyHealth>();
            if (enemy) {
                if (enemy.IsDead) continue;
                enemy.TakeDamage(damage, direction);
            } else if (other.isTrigger) continue;
            Destroy(gameObject);
            return;
        }
        transform.position += (Vector3)(direction * distance);
        remaining -= distance;
        if (remaining <= 0) Destroy(gameObject);
    }
}
