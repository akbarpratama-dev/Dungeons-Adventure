using UnityEngine;
using UnityEngine.Tilemaps;

// Kapan musuh mengincar Arka: Arka dalam jangkauan DAN terlihat tanpa terhalang dinding ruangan
// (tilemap). Peti/tong/patung tidak menghalangi pandangan, hanya dinding. Hasilnya: semua musuh
// dalam satu ruangan ikut mengejar, musuh di ruangan lain tidak.
// Begitu Arka pindah ke ruangan lain (tertutup dinding), musuh berhenti mengincar setelah jeda
// sangat singkat (loseSightTime) dan tidak mengejar keluar ruangannya.
public class EnemyAwareness : MonoBehaviour
{
    [SerializeField] private float aggroRange = 18f;
    [Tooltip("Jeda singkat sebelum berhenti mengincar saat Arka tertutup dinding (pindah ruangan).")]
    [SerializeField] private float loseSightTime = 0.4f;
    [Tooltip("Titik mata relatif ke pivot musuh.")]
    [SerializeField] private Vector2 eyeOffset = new Vector2(0f, 0.6f);

    private float lastSeenTime = -999f;
    private bool aggro;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[16];

    public bool HasTarget => aggro;

    public bool CanSeePlayer(Transform player) {
        Vector2 eye = (Vector2)transform.position + eyeOffset;
        Vector2 to = (Vector2)player.position - eye;
        if (to.magnitude > aggroRange) { return false; }
        int n = Physics2D.Linecast(eye, player.position, ContactFilter2D.noFilter, hits);
        for (int i = 0; i < n; i++) {
            Collider2D c = hits[i].collider;
            if (c.isTrigger) { continue; }
            // Hanya dinding ruangan yang memutus pandangan.
            if (c is TilemapCollider2D || c is CompositeCollider2D) { return false; }
        }
        return true;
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

    // Dipanggil AI tiap frame. Mengembalikan apakah musuh sedang mengincar Arka.
    public bool Tick(Transform player) {
        if (player == null) { aggro = false; return false; }
        if (CanSeePlayer(player)) {
            lastSeenTime = Time.time;
            aggro = true;
        } else if (aggro && Time.time - lastSeenTime > loseSightTime) {
            aggro = false;
        }
        return aggro;
    }

    public void ForceAggro() {
        aggro = true;
        lastSeenTime = Time.time;
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position + (Vector3)eyeOffset, aggroRange);
    }
}
