using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(CircleCollider2D))]
public sealed class BossKeyPickup : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);
    private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

    private void TryCollect(Collider2D other) {
        var player = other.GetComponentInParent<PlayerController>();
        if (!player || !player.TryCollectBossKey(GetComponent<SpriteRenderer>().sprite)) return;
        var run = CheckpointRun.Current;
        if (run) {
            run.Data.key = true;
            run.Reach(3);
        }
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    public void RestoreKey(PlayerController player) {
        if (player.TryCollectBossKey(GetComponent<SpriteRenderer>().sprite)) gameObject.SetActive(false);
    }
}
