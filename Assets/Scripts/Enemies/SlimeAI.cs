using System.Collections;
using UnityEngine;

// Slime (GDD 5.1) — Dash Ram:
// Roam -> Chase -> Wind-up (kunci arah + garis telegraph di lantai) -> Dash lurus -> Recovery.
// Damage hanya saat fase Dash menyentuh Arka. Menyentuh badan di luar Dash tidak memberi damage.
[RequireComponent(typeof(Rigidbody2D))]
public class SlimeAI : MonoBehaviour
{
    private enum State { Roaming, Chasing, WindUp, Dashing, Recovering }

    [Header("Roam")]
    [SerializeField] private float roamChangeDirTime = 2f;

    [Header("Detection")]
    [SerializeField] private float detectionRange = 5f;
    [SerializeField] private float loseRange = 7f;
    [SerializeField] private float attackRange = 3f;

    [Header("Dash Ram")]
    [SerializeField] private float windUpTime = 0.6f;
    [SerializeField] private float dashDistance = 3f;
    [SerializeField] private float dashDuration = 0.3f;
    [SerializeField] private float recoveryTime = 1.2f;

    [Header("Telegraph")]
    [SerializeField] private Color telegraphColor = new Color(0.79f, 0.29f, 0.29f, 0.6f); // #C94B4B
    [SerializeField] private float telegraphWidth = 0.6f;
    [SerializeField] private float shakeAmount = 0.08f;

    private State state = State.Roaming;
    private EnemyPathfinding pathfinding;
    private Knockback knockback;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Transform player;
    private Vector3 baseScale;
    private Transform telegraph;
    private SpriteRenderer telegraphRenderer;
    private float nextRoamTime;
    private bool hitThisDash;
    private bool dashBlocked;

    private void Awake() {
        pathfinding = GetComponent<EnemyPathfinding>();
        knockback = GetComponent<Knockback>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    private void Start() {
        if (PlayerController.Instance) { player = PlayerController.Instance.transform; }
        CreateTelegraph();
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
                if (dist <= attackRange) { StartCoroutine(DashRamRoutine()); break; }
                pathfinding.MoveTo((player.position - transform.position).normalized);
                break;
        }
    }

    private IEnumerator DashRamRoutine() {
        // 1. TELEGRAPH — berhenti, kunci arah, tampilkan garis jalur dash.
        state = State.WindUp;
        pathfinding.MoveTo(Vector2.zero);

        Vector2 dir = ((Vector2)player.position - rb.position).normalized;
        if (dir == Vector2.zero) { dir = Vector2.right; }
        ShowTelegraph(rb.position, dir);

        float t = 0f;
        while (t < windUpTime) {
            t += Time.deltaTime;
            float k = t / windUpTime;
            // memipih + bergetar (getar lewat skala agar posisi physics tidak bergeser)
            float jitter = Random.Range(-shakeAmount, shakeAmount) * k;
            transform.localScale = Vector3.Scale(baseScale, new Vector3(1f + 0.2f * k + jitter, 1f - 0.2f * k - jitter, 1f));
            yield return null;
        }

        // 2. ATTACK — meluncur lurus ke arah terkunci.
        state = State.Dashing;
        hitThisDash = false;
        dashBlocked = false;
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

        HideTelegraph();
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
    }

    private void OnCollisionEnter2D(Collision2D other) { HandleDashContact(other.collider); }
    private void OnCollisionStay2D(Collision2D other) { HandleDashContact(other.collider); }

    private void HandleDashContact(Collider2D other) {
        if (state != State.Dashing) { return; }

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
        if (!other.isTrigger) { dashBlocked = true; }
    }

    // ---------- Telegraph (garis di lantai) ----------

    private void CreateTelegraph() {
        Texture2D tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        GameObject go = new GameObject("Slime Dash Telegraph");
        telegraph = go.transform;
        telegraphRenderer = go.AddComponent<SpriteRenderer>();
        // pivot di kiri-tengah agar garis memanjang dari posisi Slime
        telegraphRenderer.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
        telegraphRenderer.color = telegraphColor;
        if (spriteRenderer) {
            telegraphRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            telegraphRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
        }
        go.SetActive(false);
    }

    private void ShowTelegraph(Vector2 origin, Vector2 dir) {
        telegraph.position = origin;
        telegraph.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        telegraph.localScale = new Vector3(dashDistance, telegraphWidth, 1f);
        telegraph.gameObject.SetActive(true);
    }

    private void HideTelegraph() {
        if (telegraph) { telegraph.gameObject.SetActive(false); }
    }

    private void OnDisable() {
        // Pastikan Slime tidak tertinggal dalam bentuk gepeng/memanjang.
        transform.localScale = baseScale;
        HideTelegraph();
    }

    private void OnDestroy() {
        if (telegraph) { Destroy(telegraph.gameObject); }
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
