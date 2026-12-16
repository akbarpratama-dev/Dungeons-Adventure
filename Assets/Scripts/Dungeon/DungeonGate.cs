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
    [SerializeField] private bool requiresBossKey;

    [SerializeField] private GraktharDialogue arenaIntroduction;

    private Vector3 closedPos;
    private float openAmount; // 0 tutup, 1 buka
    private bool wantOpen;

    public SpriteRenderer Bars => bars;
    public float LiftHeight => liftHeight;
    public float LiftSeconds => animDuration;
    public bool IsOpen => openAmount > 0.95f;

    private void Awake() {
        if (bars != null) { closedPos = bars.transform.localPosition; }
    }

    private void Update() {
        PlayerController pc = PlayerController.Instance;
        bool near = pc != null && Vector2.Distance(pc.transform.position, transform.position) <= openRadius;
        bool insideArena = lockRoom != null && lockRoom.PlayerInside;
        bool waitingForIntro = insideArena && arenaIntroduction && arenaIntroduction.isActiveAndEnabled
            && !arenaIntroduction.CombatStaged;
        bool locked = (requiresBossKey && !insideArena && (!pc || !pc.BossKeyIcon))
                      || (insideArena && !waitingForIntro && lockRoom.HasLivingEnemies())
                      || (requireClearedRoom != null && requireClearedRoom.HasLivingEnemies());
        wantOpen = (near || waitingForIntro) && !locked;

        float target = wantOpen ? 1f : 0f;
        float dt = insideArena && locked ? Time.unscaledDeltaTime : Time.deltaTime;
        openAmount = Mathf.MoveTowards(openAmount, target, dt / Mathf.Max(0.01f, animDuration));
        ApplyPosition();
    }

    public void SetEncounterOpen(bool open) {
        openAmount = open ? 1f : 0f;
        ApplyPosition();
    }

    private void ApplyPosition() {
        if (bars != null) {
            bars.transform.localPosition = closedPos + Vector3.up * (liftHeight * openAmount);
            Color c = bars.color;
            c.a = 1f - 0.85f * openAmount;
            bars.color = c;
        }
        // Lewat hanya bila sudah hampir terbuka penuh; menutup segera memblok.
        if (blocker != null) { blocker.enabled = openAmount < .8f; }
    }

    private void OnDrawGizmosSelected() {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, openRadius);
    }
}
