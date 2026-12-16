using System.Collections;
using UnityEngine;

// Slime (GDD 5.1) — Dash Ram:
// Roam -> Chase -> Wind-up (kunci arah, Slime bergetar hebat) -> Dash lurus -> Recovery.
// Damage hanya saat fase Dash menyentuh Arka. Menyentuh badan di luar Dash tidak memberi damage.
[RequireComponent(typeof(Rigidbody2D))]
public class SlimeAI : MonoBehaviour
{
    private enum State { Roaming, Chasing, WindUp, Dashing, Recovering }

    [Header("Roam")]
    [SerializeField] private float roamChangeDirTime = 2f;

    [Header("Detection")]
    [SerializeField] private float attackRange = 4f;

    [Header("Dash Ram")]
    [SerializeField] private float windUpTime = 0.30f;
    [SerializeField] private float dashDistance = 4.2f;
    [SerializeField] private float dashDuration = 0.28f;
    [SerializeField] private float recoveryTime = 1.2f;

    [Header("Telegraph (ancang-ancang bergetar)")]
    [Tooltip("Getaran posisi maksimum di akhir wind-up, dalam unit (1/16 = 1 pixel).")]
    [SerializeField] private float shakeMaxOffset = 0.125f;
    [Tooltip("Getaran di awal wind-up, relatif terhadap maksimum.")]
    [SerializeField, Range(0f, 1f)] private float shakeStartFactor = 0.35f;
    [Tooltip("Berapa kali per detik posisi getar berganti.")]
    [SerializeField] private float shakeRate = 40f;
    [SerializeField] private float windUpSquash = 0.2f;
    [SerializeField] private float pixelsPerUnit = 16f;

    private State state = State.Roaming;
    private EnemyPathfinding pathfinding;
    private Knockback knockback;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform player;
    private Vector3 baseScale;
    private float nextRoamTime;
    private EnemyAwareness awareness;
    private bool hitThisDash;
    private bool dashBlocked;
    private Vector2 dashWallNormal;

    private void Awake() {
        pathfinding = GetComponent<EnemyPathfinding>();
        knockback = GetComponent<Knockback>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        awareness = GetComponent<EnemyAwareness>();
        if (awareness == null) { awareness = gameObject.AddComponent<EnemyAwareness>(); }
    }

    private void Start() {
        if (PlayerController.Instance) { player = PlayerController.Instance.transform; }
    }

    private void Update() {
        if (player == null) { return; }
        float dist = Vector2.Distance(transform.position, player.position);

        switch (state) {
            case State.Roaming:
                // Mengincar bila Arka terlihat di ruangan yang sama (EnemyAwareness).
                if (awareness.Tick(player)) { state = State.Chasing; break; }
                if (Time.time >= nextRoamTime) {
                    pathfinding.MoveTo(Random.insideUnitCircle.normalized);
                    nextRoamTime = Time.time + roamChangeDirTime;
                }
                break;

            case State.Chasing:
                if (!awareness.Tick(player)) { state = State.Roaming; nextRoamTime = 0f; break; }
                // Dash hanya bila jalur ke Arka tidak terhalang dinding.
                if (!pathfinding.IsBackingAwayFromWall && dist <= attackRange &&
                    awareness.HasClearLine(awareness.Eye, player, 0.3f)) { StartCoroutine(DashRamRoutine()); break; }
                pathfinding.MoveToward(player.position);
                break;
        }
    }

    private IEnumerator DashRamRoutine() {
        // 1. TELEGRAPH — berhenti, kunci arah, lalu bergetar hebat (makin lama makin kuat)
        // sambil memipih. Tidak ada tanda di lantai: pemain membaca getaran Slime.
        state = State.WindUp;
        pathfinding.MoveTo(Vector2.zero);
        rb.linearVelocity = Vector2.zero;

        Vector2 dir = ((Vector2)player.position - rb.position).normalized;
        if (dir == Vector2.zero) { dir = Vector2.right; }

        Vector2 anchor = rb.position;
        float t = 0f;
        float nextShake = 0f;
        while (t < windUpTime) {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / windUpTime);
            if (knockback.GettingKnockedBack) {
                // Kena tebas saat ancang-ancang: ikuti dorongan, jangan tarik balik ke posisi awal.
                anchor = rb.position;
            } else if (t >= nextShake) {
                nextShake = t + 1f / shakeRate;
                float amp = shakeMaxOffset * Mathf.Lerp(shakeStartFactor, 1f, k);
                rb.position = anchor + SnapToPixel(Random.insideUnitCircle.normalized * amp);
            }
            transform.localScale = Vector3.Scale(baseScale, new Vector3(1f + windUpSquash * k, 1f - windUpSquash * k, 1f));
            yield return null;
        }
        if (!knockback.GettingKnockedBack) { rb.position = anchor; }

        // 2. ATTACK — meluncur lurus ke arah terkunci.
        state = State.Dashing;
        hitThisDash = false;
        dashBlocked = false;
        dashWallNormal = Vector2.zero;
        pathfinding.enabled = false;

        float speed = dashDistance / dashDuration;
        Vector2 stretch = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y) ? new Vector2(1.25f, 0.8f) : new Vector2(0.8f, 1.25f);
        transform.localScale = Vector3.Scale(baseScale, new Vector3(stretch.x, stretch.y, 1f));

        t = 0f;
        while (t < dashDuration && !dashBlocked) {
            t += Time.fixedDeltaTime;
            if (!knockback.GettingKnockedBack) {
                rb.MovePosition(rb.position + dir * (speed * Time.fixedDeltaTime));
            }
            yield return new WaitForFixedUpdate();
        }

        rb.linearVelocity = Vector2.zero;
        pathfinding.enabled = true;
        pathfinding.MoveTo(Vector2.zero);

        // 3. RECOVERY — diam, bisa dipukul. Gepeng hanya sesaat saat berhenti,
        // lalu kembali ke bentuk normal (jangan gepeng selama recovery).
        state = State.Recovering;
        float landSquash = Mathf.Min(0.25f, recoveryTime);
        t = 0f;
        while (t < landSquash) {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / landSquash);
            Vector3 squash = Vector3.Lerp(new Vector3(1.2f, 0.8f, 1f), Vector3.one, k);
            transform.localScale = Vector3.Scale(baseScale, squash);
            yield return null;
        }
        transform.localScale = baseScale;
        yield return new WaitForSeconds(recoveryTime - landSquash);

        state = State.Chasing;
        if (dashWallNormal != Vector2.zero && player != null && awareness.Tick(player)) {
            pathfinding.MoveToward(player.position);
            pathfinding.BeginWallRetreat(dashWallNormal, dir);
        }
    }

    private void OnCollisionEnter2D(Collision2D other) { HandleDashContact(other); }
    private void OnCollisionStay2D(Collision2D other) { HandleDashContact(other); }

    private void HandleDashContact(Collision2D collision) {
        if (state != State.Dashing || dashBlocked) { return; }
        Collider2D other = collision.collider;

        PlayerHealth ph = other.GetComponentInParent<PlayerHealth>();
        if (ph != null) {
            if (!hitThisDash) {
                hitThisDash = true;
                ph.TakeHit(transform);
            }
            dashBlocked = true; // berhenti setelah menabrak Arka
            return;
        }

        // Menabrak dinding / objek padat: berhenti lebih awal.
        if (EnemyNavGrid.IsStaticObstacle(other) && collision.contactCount > 0) {
            dashWallNormal = collision.GetContact(0).normal;
        }
        if (!other.isTrigger) { dashBlocked = true; }
    }

    private Vector2 SnapToPixel(Vector2 offset) {
        // Getar per pixel penuh supaya tetap tajam (pixel art).
        float step = 1f / pixelsPerUnit;
        return new Vector2(Mathf.Round(offset.x / step) * step, Mathf.Round(offset.y / step) * step);
    }

    private void OnDisable() {
        // Pastikan Slime tidak tertinggal dalam bentuk gepeng/memanjang.
        transform.localScale = baseScale;
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
