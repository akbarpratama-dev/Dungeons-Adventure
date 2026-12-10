using UnityEngine;

// Gerbang jeruji (biru di layout). Terbuka sendiri saat Arka mendekat dan menutup lagi saat ia
// menjauh. Bila `lockRoom` diisi (arena boss), gerbang terkunci tertutup selama Arka ada di dalam
// ruangan itu dan masih ada musuh hidup, lalu terbuka setelah ruangan bersih.
// Bila `requireClearedRoom` diisi (jeruji penjara Laras), gerbang tetap tertutup sampai ruangan
// itu tidak punya musuh hidup lagi, di mana pun Arka berada.
public class DungeonGate : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bars;
    [SerializeField] private Collider2D blocker;
    [SerializeField] private float openRadius = 3.5f;
    [SerializeField] private float animDuration = 0.35f;
    [Tooltip("Tinggi jeruji naik saat terbuka (unit).")]
    [SerializeField] private float liftHeight = 1.6f;
    [SerializeField] private DungeonRoom lockRoom;
    [SerializeField] private DungeonRoom requireClearedRoom;

    private Vector3 closedPos;
    private float openAmount; // 0 tutup, 1 buka
    private bool wantOpen;

    public bool IsOpen => openAmount > 0.95f;

    private void Awake() {
        if (bars != null) { closedPos = bars.transform.localPosition; }
    }

    private void Update() {
        PlayerController pc = PlayerController.Instance;
        bool near = pc != null && Vector2.Distance(pc.transform.position, transform.position) <= openRadius;
        bool locked = (lockRoom != null && lockRoom.PlayerInside && lockRoom.HasLivingEnemies())
                      || (requireClearedRoom != null && requireClearedRoom.HasLivingEnemies());
        wantOpen = near && !locked;

        float target = wantOpen ? 1f : 0f;
        openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime / Mathf.Max(0.01f, animDuration));
        if (bars != null) {
            bars.transform.localPosition = closedPos + Vector3.up * (liftHeight * openAmount);
            Color c = bars.color;
            c.a = 1f - 0.85f * openAmount;
            bars.color = c;
        }
        // Lewat hanya bila sudah hampir terbuka penuh; menutup segera memblok.
        if (blocker != null) { blocker.enabled = openAmount < 0.8f; }
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, openRadius);
    }
}
