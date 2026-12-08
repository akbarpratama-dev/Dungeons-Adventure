using System.Collections;
using UnityEngine;

// Goblin Swordsman — musuh jarak dekat.
// Idle -> Chase (jalan kaki) -> Telegraph (angkat pedang, arah dikunci) -> Attack (satu tebasan)
// -> Recovery (jendela serangan balik) -> Chase/Idle.
// Damage ke Arka hanya lewat PlayerHealth.TakeHit, hanya selama jendela tebasan, maksimal sekali per serangan.
[RequireComponent(typeof(Rigidbody2D), typeof(EnemyPathfinding), typeof(EnemyHealth))]
public class GoblinSwordsmanAI : MonoBehaviour
{
    private enum State { Idle, Chase, Telegraph, Attack, Recovery, Dead }

    [Header("Deteksi")]
    [Tooltip("Jarak (dari dada goblin ke Arka) untuk mulai menyerang.")]
    [SerializeField] private float attackRange = 1.6f;
    [Tooltip("Titik dada relatif ke kaki (pivot sprite ada di kaki).")]
    [SerializeField] private Vector2 chestOffset = new Vector2(0f, 0.6f);

    [Header("Serangan")]
    [Tooltip("Frame ancang-ancang sebelum pedang terangkat penuh.")]
    [SerializeField] private float windUpDuration = 0.1f;
    [Tooltip("Lama pedang ditahan di atas (aba-aba) sebelum menebas.")]
    [SerializeField] private float telegraphDuration = 0.5f;
    [Tooltip("Lama hitbox pedang aktif.")]
    [SerializeField] private float activeAttackDuration = 0.15f;
    [SerializeField] private float recoveryDuration = 0.7f;
    [Tooltip("Jeda tambahan sebelum boleh menyerang lagi setelah recovery.")]
    [SerializeField] private float attackCooldown = 0.5f;
    [Tooltip("Tertebas saat mengangkat pedang = serangan batal, goblin terhuyung sebentar.")]
    [SerializeField] private float interruptStagger = 0.35f;

    [Header("Hitbox & efek")]
    [SerializeField] private Transform attackPivot;
    [SerializeField] private Collider2D attackHitbox;
    [SerializeField] private GameObject slashEffectPrefab;
    [SerializeField] private Vector2 slashEffectOffset = new Vector2(1.0f, 0.55f);
    [Tooltip("Tebasan goblin dari atas ke bawah: balik efek secara vertikal (sama seperti SwingDown Arka yang terbalik).")]
    [SerializeField] private bool slashEffectFlipVertical = true;
    [SerializeField] private Color slashEffectTint = new Color(1f, 0.75f, 0.75f, 1f);

    [Header("Animator state")]
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string walkState = "Walk";
    [SerializeField] private string windUpState = "WindUp";
    [SerializeField] private string raisedState = "Raised";
    [SerializeField] private string slashState = "Slash";
    [SerializeField] private string recoverState = "Recover";

    private State state = State.Idle;
    private EnemyPathfinding pathfinding;
    private EnemyHealth health;
    private Knockback knockback;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Transform player;
    private Coroutine attackRoutine;
    private int currentAnim;
    private bool facingRight = true;
    private float nextAttackTime;
    private EnemyAwareness awareness;
    private readonly Collider2D[] overlapResults = new Collider2D[8];
    private ContactFilter2D hitFilter;

    private void Awake() {
        pathfinding = GetComponent<EnemyPathfinding>();
        health = GetComponent<EnemyHealth>();
        knockback = GetComponent<Knockback>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        hitFilter = ContactFilter2D.noFilter;
        hitFilter.useTriggers = true;
        awareness = GetComponent<EnemyAwareness>();
        if (awareness == null) { awareness = gameObject.AddComponent<EnemyAwareness>(); }
        if (attackHitbox != null) { attackHitbox.enabled = false; }
    }

    private void OnEnable() { health.OnDied += HandleDied; }
    private void OnDisable() { health.OnDied -= HandleDied; }

    private void Start() {
        if (PlayerController.Instance) { player = PlayerController.Instance.transform; }
        PlayAnim(idleState);
    }

    private void Update() {
        if (state == State.Dead) { return; }
        if (health.IsDead) { EnterDead(); return; }
        if (player == null || PlayerHealth.Instance == null || PlayerHealth.Instance.IsDead) {
            pathfinding.MoveTo(Vector2.zero);
            if (state == State.Chase) { state = State.Idle; }
            if (state == State.Idle) { PlayAnim(idleState); }
            return;
        }

        Vector2 toPlayer = (Vector2)player.position - Chest;
        float dist = toPlayer.magnitude;

        switch (state) {
            case State.Idle:
                pathfinding.MoveTo(Vector2.zero);
                PlayAnim(idleState);
                if (awareness.Tick(player)) { state = State.Chase; }
                break;

            case State.Chase:
                if (!awareness.Tick(player)) { state = State.Idle; break; }
                if (dist <= attackRange && awareness.HasClearLine(Chest, player, 0.2f)) {
                    pathfinding.MoveTo(Vector2.zero);
                    Face(toPlayer.x);
                    PlayAnim(idleState);
                    if (Time.time >= nextAttackTime) { attackRoutine = StartCoroutine(AttackRoutine()); }
                    break;
                }
                pathfinding.MoveToward(player.position);
                Face(toPlayer.x);
                PlayAnim(walkState);
                break;
        }
    }

    private Vector2 Chest => (Vector2)transform.position + chestOffset;

    private IEnumerator AttackRoutine() {
        // 1. TELEGRAPH — berhenti, kunci arah, ancang-ancang lalu angkat pedang tinggi.
        state = State.Telegraph;
        pathfinding.MoveTo(Vector2.zero);
        Face(player.position.x - transform.position.x);
        bool lockedRight = facingRight;

        PlayAnim(windUpState);
        yield return WaitInterruptible(windUpDuration);
        if (WasInterrupted()) { yield break; }

        PlayAnim(raisedState);
        yield return WaitInterruptible(telegraphDuration);
        if (WasInterrupted()) { yield break; }

        // 2. ATTACK — satu tebasan ke arah terkunci; hitbox aktif sebentar, maksimal 1 damage.
        state = State.Attack;
        facingRight = lockedRight;
        spriteRenderer.flipX = !facingRight;
        PlayAnim(slashState);
        SpawnSlashEffect();
        yield return HitWindow();

        // 3. RECOVERY — diam, bisa dibalas.
        state = State.Recovery;
        PlayAnim(recoverState);
        yield return new WaitForSeconds(recoveryDuration);

        nextAttackTime = Time.time + attackCooldown;
        attackRoutine = null;
        state = State.Chase;
    }

    // Menunggu fase telegraph; berhenti lebih awal bila goblin tertebas.
    private bool interrupted;

    private IEnumerator WaitInterruptible(float duration) {
        float t = 0f;
        while (t < duration) {
            if (health.IsDead) { interrupted = true; yield break; }
            if (knockback.GettingKnockedBack) { interrupted = true; yield break; }
            t += Time.deltaTime;
            yield return null;
        }
    }

    private bool WasInterrupted() {
        if (!interrupted) { return false; }
        interrupted = false;
        if (health.IsDead) { EnterDead(); return true; }
        attackRoutine = StartCoroutine(StaggerRoutine());
        return true;
    }

    private IEnumerator StaggerRoutine() {
        state = State.Recovery;
        PlayAnim(recoverState);
        yield return new WaitForSeconds(interruptStagger);
        nextAttackTime = Time.time + attackCooldown;
        attackRoutine = null;
        state = State.Chase;
    }

    private IEnumerator HitWindow() {
        if (attackHitbox == null) { yield return new WaitForSeconds(activeAttackDuration); yield break; }

        attackPivot.localScale = new Vector3(facingRight ? 1f : -1f, 1f, 1f);
        attackHitbox.enabled = true;
        Physics2D.SyncTransforms();
        bool hit = false;
        float t = 0f;
        while (t < activeAttackDuration && !hit) {
            if (health.IsDead) { break; }
            int n = attackHitbox.Overlap(hitFilter, overlapResults);
            for (int i = 0; i < n && !hit; i++) {
                PlayerHealth ph = overlapResults[i].GetComponentInParent<PlayerHealth>();
                if (ph != null) {
                    ph.TakeHit(transform);
                    hit = true;
                }
            }
            t += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }
        attackHitbox.enabled = false;
        // Sisa jendela tetap ditunggu supaya ritme animasi sama walau tebasan kena lebih awal.
        if (t < activeAttackDuration) { yield return new WaitForSeconds(activeAttackDuration - t); }
    }

    private void SpawnSlashEffect() {
        if (slashEffectPrefab == null) { return; }
        Vector2 offset = new Vector2(facingRight ? slashEffectOffset.x : -slashEffectOffset.x, slashEffectOffset.y);
        Quaternion rot = slashEffectFlipVertical ? Quaternion.Euler(-180f, 0f, 0f) : Quaternion.identity;
        GameObject fx = Instantiate(slashEffectPrefab, (Vector2)transform.position + offset, rot);
        if (fx.TryGetComponent(out SpriteRenderer sr)) {
            sr.flipX = !facingRight;
            sr.color = slashEffectTint;
        }
    }

    private void HandleDied() { EnterDead(); }

    private void EnterDead() {
        if (state == State.Dead) { return; }
        state = State.Dead;
        StopAllCoroutines();
        attackRoutine = null;
        if (attackHitbox != null) { attackHitbox.enabled = false; }
        pathfinding.MoveTo(Vector2.zero);
        pathfinding.enabled = false;
        // Pose terhuyung sampai EnemyHealth memainkan animasi mati (deathAnimState).
        PlayAnim(recoverState);
    }

    private void Face(float dx) {
        if (Mathf.Abs(dx) < 0.05f) { return; }
        facingRight = dx > 0f;
        spriteRenderer.flipX = !facingRight;
    }

    private void PlayAnim(string stateName) {
        int hash = Animator.StringToHash(stateName);
        if (hash == currentAnim) { return; }
        currentAnim = hash;
        animator.Play(hash, 0, 0f);
    }

    private void OnDrawGizmosSelected() {
        Vector3 chest = transform.position + (Vector3)chestOffset;
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(chest, attackRange);
    }
}
