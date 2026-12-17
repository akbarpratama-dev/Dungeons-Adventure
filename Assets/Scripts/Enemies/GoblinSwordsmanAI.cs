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

    [Header("Varian penyerbu")]
    [SerializeField] private bool chargingSlash;
    [SerializeField] private float chargeSpeed = 10f;
    [SerializeField, Min(0f)] private float meleeRange = 1.6f;
    [SerializeField, Min(0f)] private float dashCooldown = 0.5f;
    [SerializeField, Min(0f)] private float dashRecoveryDuration = 0.85f;
    [SerializeField, Min(0.1f)] private float spinRadius = 1.35f;
    [SerializeField] private Vector2 spinCenter = new Vector2(0f, 0.55f);
    [SerializeField] private SpriteRenderer rageAura;

    [Header("Animator state")]
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string walkState = "Walk";
    [SerializeField] private string windUpState = "WindUp";
    [SerializeField] private string raisedState = "Raised";
    [SerializeField] private string slashState = "Slash";
    [SerializeField] private string recoverState = "Recover";

    private State state = State.Idle;
    private EnemyPathfinding pathfinding;
    private Rigidbody2D body;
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
        body = GetComponent<Rigidbody2D>();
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
    private void OnDisable() {
        health.OnDied -= HandleDied;
        SetRageAura(false);
    }

    private void Start() {
        if (PlayerController.Instance) { player = PlayerController.Instance.transform; }
        PlayAnim(idleState);
    }

    private void Update() {
        if (state == State.Dead) { return; }
        if (health.IsDead) { EnterDead(); return; }
        if (!player && PlayerController.Instance) player = PlayerController.Instance.transform;
        if (player == null || PlayerHealth.Instance == null || PlayerHealth.Instance.IsDead) {
            pathfinding.MoveTo(Vector2.zero);
            if (state == State.Chase) { state = State.Idle; }
            if (state == State.Idle) { PlayAnim(idleState); }
            return;
        }

        Vector2 attackOrigin = chargingSlash ? body.position : Chest;
        Vector2 toPlayer = (Vector2)player.position - attackOrigin;
        float dist = toPlayer.magnitude;

        switch (state) {
            case State.Idle:
                pathfinding.MoveTo(Vector2.zero);
                PlayAnim(idleState);
                if (awareness.Tick(player)) { state = State.Chase; }
                break;

            case State.Chase:
                if (!awareness.Tick(player)) { state = State.Idle; break; }
                if (dist <= attackRange && awareness.HasClearLine(attackOrigin, player, 0.2f)) {
                    pathfinding.MoveTo(Vector2.zero);
                    Face(toPlayer.x);
                    PlayAnim(idleState);
                    if (Time.time >= nextAttackTime && !knockback.GettingKnockedBack) { attackRoutine = StartCoroutine(AttackRoutine(chargingSlash && dist > meleeRange)); }
                    break;
                }
                pathfinding.MoveToward(player.position);
                Face(toPlayer.x);
                PlayAnim(walkState);
                break;
        }
    }

    private Vector2 Chest => (Vector2)transform.position + chestOffset;

    private IEnumerator AttackRoutine(bool useDash) {
        pathfinding.MoveTo(Vector2.zero);
        Vector2 toPlayer = (Vector2)player.position - body.position;
        Face(toPlayer.x);
        bool lockedRight = facingRight;

        if (!useDash) {
            state = State.Telegraph;
            PlayAnim(windUpState);
            yield return WaitInterruptible(windUpDuration);
            if (WasInterrupted()) { yield break; }

            PlayAnim(raisedState);
            yield return WaitInterruptible(telegraphDuration);
            if (WasInterrupted()) { yield break; }
        }

        state = State.Attack;
        facingRight = lockedRight;
        spriteRenderer.flipX = !facingRight;
        PlayAnim(slashState);
        if (useDash) {
            SetRageAura(true);
            yield return SpinWindow(toPlayer);
            pathfinding.MoveTo(Vector2.zero);
            if (!knockback.GettingKnockedBack) body.linearVelocity = Vector2.zero;
            SetRageAura(false);
        } else {
            Vector2? meleeDirection = chargingSlash ? toPlayer.normalized : null;
            SpawnSlashEffect(meleeDirection);
            yield return HitWindow(meleeDirection);
        }

        // 3. RECOVERY — diam, bisa dibalas.
        state = State.Recovery;
        PlayAnim(recoverState);
        yield return new WaitForSeconds(useDash ? dashRecoveryDuration : recoveryDuration);

        nextAttackTime = Time.time + (useDash ? dashCooldown : attackCooldown);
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
        SetRageAura(false);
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

    private IEnumerator HitWindow(Vector2? direction) {
        if (attackHitbox == null) { yield return new WaitForSeconds(activeAttackDuration); yield break; }

        Vector3 previousPosition = attackPivot.localPosition;
        Quaternion previousRotation = attackPivot.localRotation;
        attackPivot.localScale = new Vector3(facingRight || direction.HasValue ? 1f : -1f, 1f, 1f);
        if (direction.HasValue) {
            Quaternion aim = AimAt(direction.Value);
            attackPivot.localRotation = aim;
            attackPivot.localPosition = (Vector3)chestOffset - aim * (Vector3)chestOffset;
        }
        attackHitbox.enabled = true;
        Physics2D.SyncTransforms();
        float elapsed = 0f;
        while (elapsed < activeAttackDuration && !health.IsDead) {
            int count = attackHitbox.Overlap(hitFilter, overlapResults);
            if ((!direction.HasValue || awareness.HasClearLine(body.position, player, 0.1f)) &&
                TryHitPlayer(count)) { break; }
            elapsed += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }
        attackHitbox.enabled = false;
        attackPivot.localPosition = previousPosition;
        attackPivot.localRotation = previousRotation;
        if (elapsed < activeAttackDuration) { yield return new WaitForSeconds(activeAttackDuration - elapsed); }
    }

    private IEnumerator SpinWindow(Vector2 toPlayer) {
        Vector2 direction = toPlayer.normalized;
        // Stop just within reach of the locked target instead of crossing it and doubling back.
        Vector2 end = body.position + direction * Mathf.Max(0f, toPlayer.magnitude - meleeRange * .7f);
        bool hit = false;
        float elapsed = 0f;
        while (true) {
            if (health.IsDead || knockback.GettingKnockedBack ||
                PlayerHealth.Instance == null || PlayerHealth.Instance.IsDead) { yield break; }
            if (!hit) {
                Vector2 center = body.position + spinCenter;
                if (awareness.HasClearLine(body.position, player, 0.1f)) {
                    int count = Physics2D.OverlapCircle(center, spinRadius, hitFilter, overlapResults);
                    hit = TryHitPlayer(count);
                }
            }
            float stepTime = Mathf.Min(Time.fixedDeltaTime, activeAttackDuration - elapsed);
            if (stepTime <= 0.0001f) yield break;
            float remaining = Vector2.Dot(end - body.position, direction);
            if (remaining > .001f && !pathfinding.TryStep(direction, Mathf.Min(remaining, chargeSpeed * stepTime)))
                yield break;
            elapsed += stepTime;
            yield return new WaitForFixedUpdate();
        }
    }

    private bool TryHitPlayer(int count) {
        for (int i = 0; i < count; i++) {
            PlayerHealth target = overlapResults[i].GetComponentInParent<PlayerHealth>();
            if (target == null) { continue; }
            target.TakeHit(transform);
            return true;
        }
        return false;
    }

    private static Quaternion AimAt(Vector2 direction) =>
        Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

    private void SpawnSlashEffect(Vector2? direction) {
        if (slashEffectPrefab == null) { return; }
        Vector2 offset = new Vector2(facingRight ? slashEffectOffset.x : -slashEffectOffset.x, slashEffectOffset.y);
        Quaternion rotation = slashEffectFlipVertical ? Quaternion.Euler(-180f, 0f, 0f) : Quaternion.identity;
        if (direction.HasValue) {
            Quaternion aim = AimAt(direction.Value);
            offset = chestOffset + (Vector2)(aim * (Vector3)(slashEffectOffset - chestOffset));
            rotation = aim * rotation;
        }
        GameObject effect = Instantiate(slashEffectPrefab, (Vector2)transform.position + offset, rotation);
        if (effect.TryGetComponent(out SpriteRenderer renderer)) {
            renderer.flipX = !direction.HasValue && !facingRight;
            renderer.color = slashEffectTint;
        }
    }

    private void HandleDied() { EnterDead(); }

    private void EnterDead() {
        if (state == State.Dead) { return; }
        state = State.Dead;
        StopAllCoroutines();
        attackRoutine = null;
        SetRageAura(false);
        if (attackHitbox != null) { attackHitbox.enabled = false; }
        pathfinding.MoveTo(Vector2.zero);
        pathfinding.enabled = false;
        // Pose terhuyung sampai EnemyHealth memainkan animasi mati (deathAnimState).
        PlayAnim(recoverState);
    }

    private void SetRageAura(bool visible) {
        if (rageAura != null) { rageAura.enabled = visible; }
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
