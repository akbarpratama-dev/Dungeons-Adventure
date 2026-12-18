using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(CircleCollider2D))]
public sealed class BossKeyPickup : MonoBehaviour
{
    void Update() {
        var player = PlayerController.Instance;
        if (!player || player.BossKeyIcon) return;
        var bounds = GetComponent<SpriteRenderer>().bounds;
        float distance = Vector2.Distance(player.transform.position, bounds.center);
        if (distance <= 1.7f)
            InteractionGuide.Offer(this, distance, bounds.center + Vector3.up * (bounds.extents.y + .36f),
                GuideIcon.E, TryCollect, "Ambil");
    }

    private void TryCollect() {
        var player = PlayerController.Instance;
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
