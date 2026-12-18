using UnityEngine;

// Gerbang berkunci menunggu interaksi pertama. Gerbang biasa terbuka otomatis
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
    private bool openedWithKey;
    private Vector3 gateCenter;
    private Vector3 keyGuideAnchor;
    private float unlockedUntil;
    public bool UnlockedWithKey => openedWithKey;


    void Unlock() {
        PlayerController.Instance.UseBossKey();
        if (CheckpointRun.Current) {
            CheckpointRun.Current.Data.key = false;
            CheckpointRun.Current.Data.bossGateOpened = true;
        }
        openedWithKey = true;
        unlockedUntil = Time.time + .7f;
    }

    public SpriteRenderer Bars => bars;
    public float LiftHeight => liftHeight;
    public float LiftSeconds => animDuration;
    public bool IsOpen => openAmount > 0.95f;

    private void Awake() {
        if (bars) {
            closedPos = bars.transform.localPosition;
            gateCenter = bars.bounds.center;
        }
        if (requiresBossKey) {
            // The sprite has transparent padding. Use the blocker to locate the visible edge.
            float leftEdge = blocker && blocker.enabled ? blocker.bounds.min.x : gateCenter.x;
            keyGuideAnchor = new Vector3(leftEdge - .9f, gateCenter.y, gateCenter.z);
        }
    }

    private void Update() {
        PlayerController pc = PlayerController.Instance;
        bool near = pc != null && Vector2.Distance(pc.transform.position, transform.position) <= openRadius;
        bool insideArena = lockRoom != null && lockRoom.PlayerInside;
        bool waitingForIntro = insideArena && arenaIntroduction && arenaIntroduction.isActiveAndEnabled
            && !arenaIntroduction.CombatStaged;
        if (requiresBossKey && pc && !insideArena) {
            if (CheckpointRun.Current && CheckpointRun.Current.Data.bossGateOpened) openedWithKey = true;
            Vector2 player = pc.transform.position;
            float d = blocker && blocker.enabled ? Vector2.Distance(player, blocker.ClosestPoint(player))
                : Vector2.Distance(player, gateCenter);
            near = d <= openRadius;
            if (d <= 2f && !openedWithKey) {
                if (pc.BossKeyIcon) InteractionGuide.Offer(this, d, keyGuideAnchor, GuideIcon.Key, Unlock);
                else InteractionGuide.Offer(this, d, keyGuideAnchor, GuideIcon.Locked);
            } else if (near && Time.time < unlockedUntil)
                InteractionGuide.Offer(this, d, keyGuideAnchor, GuideIcon.Open);
        }
        if (insideArena) openedWithKey = true;
        bool locked = (requiresBossKey && !insideArena && !openedWithKey)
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
