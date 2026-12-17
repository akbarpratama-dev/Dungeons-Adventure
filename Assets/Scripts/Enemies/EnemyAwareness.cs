using UnityEngine;

// Acquire on the gameplay camera, then keep chasing across room boundaries.
public class EnemyAwareness : MonoBehaviour
{
    [Tooltip("Titik mata relatif ke pivot musuh.")]
    [SerializeField] private Vector2 eyeOffset = new Vector2(0f, 0.6f);

    private Camera gameplayCamera;
    private SpriteRenderer body;
    private bool aggro;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[16];

    private void Awake() {
        body = GetComponent<SpriteRenderer>();
    }

    private bool InView() {
        if (!gameplayCamera) gameplayCamera = Camera.main;
        if (!gameplayCamera || !body || !body.enabled || !body.sprite) return false;
        Bounds bounds = body.bounds;
        Vector3 min = gameplayCamera.WorldToViewportPoint(bounds.min);
        Vector3 max = gameplayCamera.WorldToViewportPoint(bounds.max);
        return max.z >= gameplayCamera.nearClipPlane && min.z <= gameplayCamera.farClipPlane &&
               max.x >= 0 && min.x <= 1 && max.y >= 0 && min.y <= 1;
    }

    // Jalur selebar `radius` dari `from` ke Arka bebas dari dinding & objek padat (peti, patung, ...)?
    // Dipakai sebelum menyerang: Slime menerjang, Goblin menebas, Mage menembak.
    public bool HasClearLine(Vector2 from, Transform player, float radius) {
        Vector2 to = (Vector2)player.position - from;
        float dist = to.magnitude;
        if (dist < 0.01f) { return true; }
        int n = Physics2D.CircleCast(from, radius, to / dist, ContactFilter2D.noFilter, hits, dist);
        for (int i = 0; i < n; i++) {
            Collider2D c = hits[i].collider;
            if (c.transform.IsChildOf(transform)) { continue; }
            if (EnemyNavGrid.IsStaticObstacle(c) && c.gameObject.layer == 0) { return false; }
        }
        return true;
    }

    public Vector2 Eye => (Vector2)transform.position + eyeOffset;

    public bool Tick(Transform player) {
        if (!player || !PlayerHealth.Instance || PlayerHealth.Instance.IsDead) aggro = false;
        else if (!aggro && !GameplayState.InputLocked) aggro = InView();
        return aggro;
    }
}
