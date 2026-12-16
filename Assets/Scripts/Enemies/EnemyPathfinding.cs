using System.Collections.Generic;
using UnityEngine;

// Gerak musuh lewat Rigidbody2D.
// - MoveToward(titik): mengejar ke sebuah titik. Bila jalur lurus tertutup benda/dinding, mencari
//   jalan memutar dengan A* di EnemyNavGrid lalu mengikuti titik-titiknya.
// - MoveTo(arah): bergerak ke arah tertentu (roam, mundur). Bila tertutup, mencoba arah yang
//   diputar bertahap ke kiri/kanan supaya menyusuri tepi benda.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyPathfinding : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;

    [Header("Cari jalan")]
    [Tooltip("Jeda minimum antar perhitungan jalur (detik).")]
    [SerializeField] private float repathInterval = 0.3f;
    [Tooltip("Hitung ulang jalur bila target bergeser sejauh ini.")]
    [SerializeField] private float repathTargetMove = 0.75f;
    [SerializeField] private float waypointReach = 0.25f;
    [Tooltip("Jari-jari badan untuk cek jalur lurus.")]
    [SerializeField] private float bodyRadius = 0.35f;

    [Header("Hindari rintangan (gerak arah)")]
    [SerializeField] private float lookAhead = 0.6f;
    [SerializeField] private float angleStep = 30f;
    [SerializeField] private float maxAvoidAngle = 150f;
    [SerializeField] private float sideMemory = 0.8f;
    [SerializeField, Min(0f)] private float retreatDuration = 0.25f;
    [SerializeField, Min(0f)] private float detourDuration = 0.4f;

    private Rigidbody2D rb;
    private Knockback knockback;
    private Collider2D body;
    private Vector2 moveDir;
    private bool hasTarget;
    private Vector2 target;
    private readonly List<Vector2> path = new List<Vector2>();
    private int pathIndex;
    private float nextRepath;
    private Vector2 pathTarget;
    private readonly RaycastHit2D[] castHits = new RaycastHit2D[16];
    private ContactFilter2D castFilter;
    private int preferredSide;
    private float sideUntil;
    private Vector2 lastMove;
    private Vector2 wallNormal;
    private Vector2 detour;
    private float retreatUntil;
    private float detourUntil;
    public bool IsBackingAwayFromWall => Time.time < retreatUntil;

    public bool IsDirectionBlocked(Vector2 direction) => direction != Vector2.zero && !IsFree(direction.normalized);

    public bool TryStep(Vector2 direction, float distance) {
        if (TryCastObstacle(direction, distance, out _)) { return false; }
        rb.MovePosition(rb.position + direction * distance);
        return true;
    }

    private void Awake() {
        knockback = GetComponent<Knockback>();
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        castFilter = new ContactFilter2D { useTriggers = false };
        castFilter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
    }

    private void Start() {
        // Siapkan grid saat level dimulai agar pengejaran pertama tidak menunggu seluruh scan.
        _ = EnemyNavGrid.Instance;
    }

    // Kejar sebuah titik dunia (biasanya posisi Arka).
    public void MoveToward(Vector2 worldTarget) {
        hasTarget = true;
        target = worldTarget;
        moveDir = Vector2.zero;
    }

    // Gerak ke arah tertentu; Vector2.zero = berhenti.
    public void MoveTo(Vector2 direction) {
        hasTarget = false;
        moveDir = direction;
        path.Clear();
        if (direction == Vector2.zero) {
            lastMove = Vector2.zero;
            retreatUntil = detourUntil = 0f;
        }
    }

    private void FixedUpdate() {
        lastMove = Vector2.zero;
        if (knockback != null && knockback.GettingKnockedBack) { return; }
        if (!hasTarget && moveDir == Vector2.zero) { return; }

        Vector2 dir;
        if (Time.time < retreatUntil) {
            dir = Steer(wallNormal);
        } else if (Time.time < detourUntil) {
            dir = Steer(detour);
        } else if (hasTarget) {
            dir = DirectionToTarget();
        } else {
            dir = Steer(moveDir.normalized);
        }
        if (dir.sqrMagnitude < 0.0001f) { return; }
        float step = moveSpeed * Time.fixedDeltaTime;
        if (TryCastObstacle(dir, step, out Vector2 normal)) {
            if (Time.time >= retreatUntil) { BeginWallRetreat(normal, dir); }
            return;
        }
        lastMove = dir;
        rb.MovePosition(rb.position + dir * step);
    }

    private Vector2 BodyCenter => body != null ? (Vector2)body.bounds.center : rb.position;

    private void OnCollisionEnter2D(Collision2D collision) => HandleWallContact(collision);
    private void OnCollisionStay2D(Collision2D collision) => HandleWallContact(collision);

    private void HandleWallContact(Collision2D collision) {
        if (!isActiveAndEnabled || lastMove == Vector2.zero || Time.time < retreatUntil ||
            !EnemyNavGrid.IsStaticObstacle(collision.collider)) { return; }
        for (int i = 0; i < collision.contactCount; i++) {
            Vector2 normal = collision.GetContact(i).normal;
            if (Vector2.Dot(lastMove, normal) >= -0.1f) { continue; }
            BeginWallRetreat(normal, lastMove);
            break;
        }
    }

    public void BeginWallRetreat(Vector2 normal, Vector2 blockedDirection) {
        wallNormal = normal == Vector2.zero ? -blockedDirection : normal;
        Vector2 tangent = new Vector2(-wallNormal.y, wallNormal.x);
        Vector2 desired = hasTarget ? target - BodyCenter : moveDir;
        if (Vector2.Dot(tangent, desired) < 0f) { tangent = -tangent; }
        if (!IsFree(tangent) && IsFree(-tangent)) { tangent = -tangent; }
        detour = tangent;
        retreatUntil = Time.time + retreatDuration;
        detourUntil = retreatUntil + detourDuration;
        nextRepath = detourUntil;
        path.Clear();
    }

    private Vector2 DirectionToTarget() {
        Vector2 from = BodyCenter;
        Vector2 toTarget = target - from;
        if (toTarget.sqrMagnitude < 0.0004f) { return Vector2.zero; }

        // Jalur lurus bebas: langsung, buang jalur lama.
        if (ClearLine(from, target)) {
            path.Clear();
            return toTarget.normalized;
        }

        bool stale = path.Count == 0 || pathIndex >= path.Count || (target - pathTarget).magnitude > repathTargetMove;
        if (stale && Time.time >= nextRepath) {
            nextRepath = Time.time + repathInterval;
            pathTarget = target;
            pathIndex = 0;
            if (!EnemyNavGrid.Instance.FindPath(from, target, path)) { path.Clear(); }
        }
        if (path.Count == 0 || pathIndex >= path.Count) {
            return Steer(toTarget.normalized);
        }

        // Lompati titik yang sudah bisa dilihat langsung supaya gerak tidak patah-patah.
        while (pathIndex + 1 < path.Count && ClearLine(from, path[pathIndex + 1])) { pathIndex++; }
        Vector2 wp = path[pathIndex];
        if ((wp - from).magnitude <= waypointReach) {
            pathIndex++;
            if (pathIndex >= path.Count) { return Vector2.zero; }
            wp = path[pathIndex];
        }
        return (wp - from).normalized;
    }

    // Jalur lurus selebar badan bebas dari rintangan statis?
    private bool ClearLine(Vector2 from, Vector2 to) {
        Vector2 d = to - from;
        float dist = d.magnitude;
        if (dist < 0.01f) { return true; }
        int n = Physics2D.CircleCast(from, bodyRadius, d / dist, castFilter, castHits, dist);
        for (int i = 0; i < n; i++) {
            Collider2D c = castHits[i].collider;
            if (c.attachedRigidbody == rb) { continue; }
            if (EnemyNavGrid.IsStaticObstacle(c)) { return false; }
        }
        return true;
    }

    private Vector2 Steer(Vector2 desired) {
        if (IsFree(desired)) {
            if (Time.time > sideUntil) { preferredSide = 0; }
            return desired;
        }
        int first = preferredSide != 0 ? preferredSide : (Random.value < 0.5f ? 1 : -1);
        for (float a = angleStep; a <= maxAvoidAngle; a += angleStep) {
            for (int attempt = 0; attempt < 2; attempt++) {
                int side = attempt == 0 ? first : -first;
                Vector2 d = Rotate(desired, a * side);
                if (IsFree(d)) {
                    preferredSide = side;
                    sideUntil = Time.time + sideMemory;
                    return d;
                }
            }
        }
        return Vector2.zero;
    }

    private bool IsFree(Vector2 dir) {
        return !TryCastObstacle(dir, lookAhead, out _);
    }

    private bool TryCastObstacle(Vector2 dir, float distance, out Vector2 normal) {
        int n = rb.Cast(dir, castFilter, castHits, distance);
        for (int i = 0; i < n; i++) {
            RaycastHit2D hit = castHits[i];
            if (EnemyNavGrid.IsStaticObstacle(hit.collider) && Vector2.Dot(dir, hit.normal) < -0.1f) {
                normal = hit.normal;
                return true;
            }
        }
        normal = Vector2.zero;
        return false;
    }

    private static Vector2 Rotate(Vector2 v, float degrees) {
        float r = degrees * Mathf.Deg2Rad;
        float cs = Mathf.Cos(r), sn = Mathf.Sin(r);
        return new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
    }

    private void OnDrawGizmosSelected() {
        if (path.Count == 0) { return; }
        Gizmos.color = Color.green;
        Vector2 prev = BodyCenter;
        for (int i = pathIndex; i < path.Count; i++) { Gizmos.DrawLine(prev, path[i]); prev = path[i]; }
    }
}
