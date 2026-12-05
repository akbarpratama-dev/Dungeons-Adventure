using System.Collections;
using UnityEngine;

// Slime (GDD 5.1): Roam -> Chase -> Wind-up (lock target + telegraph) -> Pounce -> Land (damage) -> Recovery.
[RequireComponent(typeof(Rigidbody2D))]
public class SlimeAI : MonoBehaviour
{
    private enum State { Roaming, Chasing, WindUp, Pouncing, Recovering }

    [Header("Roam")]
    [SerializeField] private float roamChangeDirTime = 2f;

    [Header("Detection")]
    [SerializeField] private float detectionRange = 5f;
    [SerializeField] private float loseRange = 7f;
    [SerializeField] private float attackRange = 2.5f;

    [Header("Pounce")]
    [SerializeField] private float windUpTime = 0.6f;
    [SerializeField] private float pounceDuration = 0.35f;
    [SerializeField] private float maxPounceDistance = 3f;
    [SerializeField] private float landHitRadius = 0.6f;
    [SerializeField] private float recoveryTime = 1.2f;

    [Header("Telegraph")]
    [SerializeField] private Color markerColor = new Color(0.79f, 0.29f, 0.29f, 0.55f); // Red Highlight #C94B4B
    [SerializeField] private int markerSortingOrder = -1;

    private State state = State.Roaming;
    private EnemyPathfinding pathfinding;
    private Rigidbody2D rb;
    private Transform player;
    private Vector3 baseScale;
    private GameObject marker;
    private float nextRoamTime;

    private void Awake() {
        pathfinding = GetComponent<EnemyPathfinding>();
        rb = GetComponent<Rigidbody2D>();
        baseScale = transform.localScale;
    }

    private void Start() {
        if (PlayerController.Instance) { player = PlayerController.Instance.transform; }
        marker = CreateMarker();
    }

    private void Update() {
        if (player == null) { return; }
        float dist = Vector2.Distance(transform.position, player.position);

        switch (state) {
            case State.Roaming:
                if (dist <= detectionRange) { state = State.Chasing; break; }
                if (Time.time >= nextRoamTime) {
                    pathfinding.MoveTo(Random.insideUnitCircle.normalized);
                    nextRoamTime = Time.time + roamChangeDirTime;
                }
                break;

            case State.Chasing:
                if (dist > loseRange) { state = State.Roaming; nextRoamTime = 0f; break; }
                if (dist <= attackRange) { StartCoroutine(PounceRoutine()); break; }
                pathfinding.MoveTo((player.position - transform.position).normalized);
                break;
        }
    }

    private IEnumerator PounceRoutine() {
        // 1. Telegraph: stop, lock target, show landing marker, squash.
        state = State.WindUp;
        pathfinding.MoveTo(Vector2.zero);

        Vector2 start = rb.position;
        Vector2 toPlayer = (Vector2)player.position - start;
        Vector2 target = start + Vector2.ClampMagnitude(toPlayer, maxPounceDistance);

        marker.transform.position = target;
        marker.SetActive(true);

        float t = 0f;
        while (t < windUpTime) {
            t += Time.deltaTime;
            float k = t / windUpTime;
            transform.localScale = Vector3.Scale(baseScale, new Vector3(1f + 0.25f * k, 1f - 0.25f * k, 1f));
            yield return null;
        }

        // 2. Attack: jump toward the LOCKED point (does not track the player).
        state = State.Pouncing;
        t = 0f;
        while (t < pounceDuration) {
            t += Time.fixedDeltaTime;
            float k = Mathf.Clamp01(t / pounceDuration);
            rb.MovePosition(Vector2.Lerp(start, target, k));
            float stretch = Mathf.Sin(k * Mathf.PI) * 0.3f;
            transform.localScale = Vector3.Scale(baseScale, new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f));
            yield return new WaitForFixedUpdate();
        }

        // Land: damage if the player is inside the marked area.
        transform.localScale = baseScale;
        marker.SetActive(false);
        Collider2D[] hits = Physics2D.OverlapCircleAll(target, landHitRadius);
        foreach (Collider2D hit in hits) {
            PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
            if (ph) { ph.TakeHit(transform); break; }
        }

        // 3. Recovery window for the player to punish.
        state = State.Recovering;
        transform.localScale = Vector3.Scale(baseScale, new Vector3(1.15f, 0.85f, 1f));
        yield return new WaitForSeconds(0.15f);
        transform.localScale = baseScale;
        yield return new WaitForSeconds(recoveryTime);

        state = State.Chasing;
    }

    private GameObject CreateMarker() {
        const int size = 32;
        Texture2D tex = new Texture2D(size, size) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                Color col = Color.clear;
                if (d <= 1f) { col = d > 0.8f ? Color.white : new Color(1f, 1f, 1f, 0.35f); }
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();

        GameObject go = new GameObject("Slime Pounce Marker");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        // PPU so the sprite diameter equals 2 * landHitRadius world units.
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / (landHitRadius * 2f));
        sr.color = markerColor;
        sr.sortingOrder = markerSortingOrder;
        go.SetActive(false);
        return go;
    }

    private void OnDestroy() {
        if (marker) { Destroy(marker); }
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
