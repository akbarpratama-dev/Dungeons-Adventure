using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Skeleton Mage — musuh jarak jauh.
// Idle -> Reposition (menjaga jarak: mendekat bila terlalu jauh, mundur bila terlalu dekat)
// -> Telegraph (berhenti, arah dikunci, tongkat diangkat, kristal menyala makin terang)
// -> Shoot (satu peluru lurus) -> Recovery (jendela serangan balik) -> Reposition/Idle.
[RequireComponent(typeof(Rigidbody2D), typeof(EnemyPathfinding), typeof(EnemyHealth))]
public class SkeletonMageAI : MonoBehaviour
{
    private enum State { Idle, Reposition, Dodge, Telegraph, Shoot, Recovery, Dead }
    private enum Move { None, Approach, Retreat, EscapeBlockedRetreat }

    [Header("Deteksi & jarak")]
    [SerializeField] private float preferredMinDistance = 3.5f;
    [SerializeField] private float preferredMaxDistance = 7f;
    [Tooltip("Histeresis: mage baru berhenti bergerak setelah masuk sejauh ini ke dalam rentang jarak, supaya tidak maju-mundur.")]
    [SerializeField] private float distanceTolerance = 0.4f;
    [Tooltip("Titik dada relatif ke kaki (pivot sprite ada di kaki).")]
    [SerializeField] private Vector2 chestOffset = new Vector2(0f, 0.8f);
    [Tooltip("Waktu maksimum tanpa kemajuan sebelum Mage mencoba gerakan lain.")]
    [SerializeField] private float stuckTime = 0.5f;
    [SerializeField, Min(0.1f)] private float blockedRetreatAdvanceTime = 0.35f;

    [Header("Varian penggelap")]
    [SerializeField] private bool darkCaster;
    [SerializeField, Min(0f)] private float corridorDetectionRange = 4f;
    [SerializeField] private float dodgeRange = 2.35f;
    [SerializeField] private float dodgeDuration = 0.22f;
    [SerializeField] private float dodgeSpeed = 9f;
    [SerializeField] private float dodgeCooldown = 2.4f;
    [SerializeField] private SpriteRenderer glowingEye;
    [SerializeField] private Vector2 castEyeOffset = new Vector2(-0.09f, 1.22f);
    [SerializeField] private Vector2 shootEyeOffset = new Vector2(-0.12f, 1.16f);

    [Header("Serangan")]
    [SerializeField] private MagicProjectile projectilePrefab;
    [SerializeField] private float telegraphDuration = 0.55f;
    [SerializeField] private float shootPoseDuration = 0.2f;
    [SerializeField] private float recoveryDuration = 0.45f;
    [SerializeField] private float attackCooldown = 0.8f;
    [Tooltip("Jeda sebelum serangan pertama setelah melihat Arka.")]
    [SerializeField] private float firstAttackDelay = 0.15f;
    [Tooltip("Tertebas saat merapal = serangan batal, mage terhuyung sebentar.")]
    [SerializeField] private float interruptStagger = 0.35f;

    [Header("Tongkat")]
    [Tooltip("Anak yang dibalik (scale X -1) saat menghadap kiri; berisi titik tembak & glow.")]
    [SerializeField] private Transform facingPivot;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Transform staffGlow;
    [SerializeField] private Vector2 telegraphCrystalOffset = new Vector2(0.53f, 1.81f);
    [SerializeField] private Vector2 shootCrystalOffset = new Vector2(0.70f, 1.05f);
    [SerializeField] private SpriteRenderer staffHalo;
    [SerializeField] private Light2D staffLight;
    [SerializeField] private Color glowColor = new Color(0.31f, 0.86f, 0.9f);
    [SerializeField] private float glowMaxAlpha = 0.85f;
    [SerializeField] private float glowMaxIntensity = 2.2f;
    [SerializeField] private float glowFlickerSpeed = 22f;

    [Header("Animator state")]
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string walkState = "Walk";
    [SerializeField] private string telegraphState = "Telegraph";
    [SerializeField] private string shootState = "Shoot";
    [SerializeField] private string recoveryState = "Recovery";
    [SerializeField] private string dodgeState = "Walk";
    [SerializeField] private bool animatedEye;

    private State state = State.Idle;
    private Move move = Move.None;
    private EnemyPathfinding pathfinding;
    private EnemyHealth health;
    private Knockback knockback;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private Transform player;
    private int currentAnim;
    private bool facingRight = true;
    private float nextAttackTime;
    private float stuckTimer;
    private Vector2 lastPos;
    private float advanceUntil;
    private float nextDodgeTime;
    private bool holdsDarkness;
    private bool interrupted;
    private float glowLevel;
    private EnemyAwareness awareness;

    private void Awake() {
        pathfinding = GetComponent<EnemyPathfinding>();
        health = GetComponent<EnemyHealth>();
        knockback = GetComponent<Knockback>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        awareness = GetComponent<EnemyAwareness>();
        if (awareness == null) { awareness = gameObject.AddComponent<EnemyAwareness>(); }
        if (glowingEye != null) { glowingEye.sprite = MageDarkness.Pixel; }
        SetGlow(0f);
    }

    private void OnEnable() { health.OnDied += HandleDied; }
    private void OnDisable() {
        health.OnDied -= HandleDied;
        EndDarkCast();
    }

    private void Start() {
        if (PlayerController.Instance) { player = PlayerController.Instance.transform; }
        PlayAnim(idleState);
        lastPos = rb.position;
    }

    private Vector2 Chest => (Vector2)transform.position + chestOffset;

    private void Update() {
        if (state == State.Dead) { return; }
        if (health.IsDead) { EnterDead(); return; }
        if (player == null || PlayerHealth.Instance == null || PlayerHealth.Instance.IsDead) {
            StopMoving();
            if (state == State.Reposition) { state = State.Idle; }
            if (state == State.Idle) { PlayAnim(idleState); }
            return;
        }

        Vector2 toPlayer = (Vector2)player.position - Chest;
        float dist = toPlayer.magnitude;

        switch (state) {
            case State.Idle:
                StopMoving();
                PlayAnim(idleState);
                if (awareness.Tick(player, darkCaster ? corridorDetectionRange : 0f)) {
                    state = State.Reposition;
                    nextAttackTime = Mathf.Max(nextAttackTime, Time.time + firstAttackDelay);
                }
                break;

            case State.Reposition:
                if (!awareness.Tick(player, darkCaster ? corridorDetectionRange : 0f)) { state = State.Idle; break; }
                if (darkCaster && dist <= dodgeRange && Time.time >= nextDodgeTime &&
                    !knockback.GettingKnockedBack && TryDodge()) { break; }
                UpdateReposition(toPlayer, dist);
                break;
        }
    }

    private bool TryDodge() {
        Vector2 away = ((Vector2)transform.position - (Vector2)player.position).normalized;
        if (away == Vector2.zero) { return false; }
        Vector2 side = new Vector2(-away.y, away.x);
        if (pathfinding.IsDirectionBlocked(away)) {
            if (pathfinding.IsDirectionBlocked(side)) { side = -side; }
            if (pathfinding.IsDirectionBlocked(side)) { return false; }
            away = side;
        }
        StartCoroutine(Dodge(away));
        return true;
    }

    private IEnumerator Dodge(Vector2 direction) {
        state = State.Dodge;
        StopMoving();
        Face(direction.x);
        PlayAnim(dodgeState);
        nextDodgeTime = Time.time + dodgeCooldown;
        for (float t = 0; t < dodgeDuration; t += Time.fixedDeltaTime) {
            yield return new WaitForFixedUpdate();
            if (knockback.GettingKnockedBack || PlayerHealth.Instance.IsDead ||
                !pathfinding.TryStep(direction, dodgeSpeed * Time.fixedDeltaTime)) { break; }
        }
        move = Move.None;
        state = State.Reposition;
    }

    private void UpdateReposition(Vector2 toPlayer, float dist) {
        Face(toPlayer.x);

        // Histeresis: mulai bergerak saat keluar rentang, berhenti setelah masuk cukup dalam.
        switch (move) {
            case Move.None:
                if (dist > preferredMaxDistance) { move = Move.Approach; }
                else if (dist < preferredMinDistance) { move = Move.Retreat; }
                stuckTimer = 0f;
                break;
            case Move.Approach:
                if (dist <= preferredMaxDistance - distanceTolerance) { move = Move.None; }
                break;
            case Move.Retreat:
                if (dist >= preferredMinDistance + distanceTolerance) { move = Move.None; }
                break;
            case Move.EscapeBlockedRetreat:
                if (Time.time < advanceUntil) {
                    pathfinding.MoveToward(player.position);
                    return;
                }
                move = Move.None;
                break;
        }

        // Ukur kemajuan kumulatif karena beberapa frame render tidak memiliki langkah fisika.
        if (move == Move.None || (rb.position - lastPos).sqrMagnitude >= 0.0001f) {
            stuckTimer = 0f;
            lastPos = rb.position;
        } else {
            stuckTimer += Time.deltaTime;
        }
        bool stuck = stuckTimer >= stuckTime;
        if (move == Move.Retreat &&
            (stuck || pathfinding.IsBackingAwayFromWall || pathfinding.IsDirectionBlocked(-toPlayer))) {
            // Ambil langkah ke depan sebelum kembali memilih posisi tembak atau mencoba mundur lagi.
            move = Move.EscapeBlockedRetreat;
            advanceUntil = Time.time + blockedRetreatAdvanceTime;
            stuckTimer = 0f;
            pathfinding.MoveTo(Vector2.zero);
            pathfinding.MoveToward(player.position);
            PlayAnim(walkState);
            return;
        }

        // Tembak hanya bila lintasan peluru dari tongkat ke Arka bebas (tidak ke patung/peti/dinding).
        Vector2 shotFrom = firePoint != null ? (Vector2)firePoint.position : Chest;
        bool canSee = awareness.HasClearLine(shotFrom, player, 0.25f);
        if ((move == Move.None || stuck) && canSee) {
            StopMoving();
            PlayAnim(idleState);
            if (Time.time >= nextAttackTime) { StartCoroutine(AttackRoutine()); }
            return;
        }

        if (move == Move.Retreat) {
            // Mundur menjauhi Arka sambil menyusuri tepi benda bila tertutup.
            Vector2 dir = toPlayer / Mathf.Max(dist, 0.001f);
            pathfinding.MoveTo(-dir);
        } else {
            // Mendekat, atau mencari posisi yang bisa melihat Arka (terhalang dinding): cari jalur.
            pathfinding.MoveToward(player.position);
        }
        PlayAnim(walkState);
    }

    private IEnumerator AttackRoutine() {
        // 1. TELEGRAPH — berhenti, hadap & kunci target, angkat tongkat, kristal menyala makin terang.
        state = State.Telegraph;
        StopMoving();
        Face(player.position.x - transform.position.x);
        bool lockedRight = facingRight;
        Vector2 lockedTarget = player.position;

        PlayAnim(telegraphState);
        SetGlowAnchor(telegraphCrystalOffset);
        if (darkCaster) {
            MageDarkness.Begin();
            holdsDarkness = true;
            SetEye(castEyeOffset, true);
        }
        float t = 0f;
        while (t < telegraphDuration) {
            if (health.IsDead || knockback.GettingKnockedBack) { interrupted = true; break; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / telegraphDuration);
            SetGlow(k * k);
            yield return null;
        }
        if (interrupted) {
            interrupted = false;
            SetGlow(0f);
            EndDarkCast();
            if (health.IsDead) { EnterDead(); yield break; }
            yield return Recover(interruptStagger);
            yield break;
        }

        // 2. SHOOT — satu peluru lurus ke target yang dikunci.
        state = State.Shoot;
        facingRight = lockedRight;
        ApplyFacing();
        PlayAnim(shootState);
        SetGlowAnchor(shootCrystalOffset);
        SetGlow(darkCaster ? 0f : 1f);
        if (darkCaster) { SetEye(shootEyeOffset, true); }
        Fire(lockedTarget);

        t = 0f;
        while (t < shootPoseDuration) {
            t += Time.deltaTime;
            if (!darkCaster) { SetGlow(1f - t / shootPoseDuration); }
            yield return null;
        }
        SetGlow(0f);

        EndDarkCast();

        // 3. RECOVERY — tongkat turun, diam, bisa dibalas.
        yield return Recover(recoveryDuration);
    }

    private IEnumerator Recover(float duration) {
        state = State.Recovery;
        StopMoving();
        PlayAnim(recoveryState);
        yield return new WaitForSeconds(duration);
        nextAttackTime = Time.time + attackCooldown;
        move = Move.None;
        stuckTimer = 0f;
        state = State.Reposition;
    }

    private void Fire(Vector2 target) {
        if (projectilePrefab == null || firePoint == null || health.IsDead) { return; }
        Vector2 origin = firePoint.position;
        Vector2 dir = target - origin;
        if (dir.sqrMagnitude < 0.0001f) { dir = facingRight ? Vector2.right : Vector2.left; }
        MagicProjectile p = Instantiate(projectilePrefab, origin, Quaternion.identity);
        p.Launch(dir, gameObject, darkCaster);
    }

    private void HandleDied() { EnterDead(); }

    private void EnterDead() {
        if (state == State.Dead) { return; }
        state = State.Dead;
        StopAllCoroutines();
        SetGlow(0f);
        EndDarkCast();
        StopMoving();
        pathfinding.enabled = false;
        // Pose terhuyung sampai EnemyHealth memainkan animasi mati (deathAnimState).
        PlayAnim(recoveryState);
    }

    private void StopMoving() {
        pathfinding.MoveTo(Vector2.zero);
    }

    private void Face(float dx) {
        if (Mathf.Abs(dx) < 0.05f) { return; }
        facingRight = dx > 0f;
        ApplyFacing();
    }

    private void ApplyFacing() {
        spriteRenderer.flipX = !facingRight;
        if (facingPivot != null) { facingPivot.localScale = new Vector3(facingRight ? 1f : -1f, 1f, 1f); }
    }

    private void SetGlowAnchor(Vector2 offset) {
        if (staffGlow != null) { staffGlow.localPosition = offset; }
    }

    private void SetEye(Vector2 offset, bool visible) {
        if (glowingEye == null) { return; }
        if (!animatedEye) { glowingEye.transform.localPosition = offset; }
        glowingEye.color = glowColor;
        glowingEye.enabled = visible;
    }

    private void EndDarkCast() {
        if (!holdsDarkness) { return; }
        holdsDarkness = false;
        SetEye(Vector2.zero, false);
        MageDarkness.End();
    }

    private void SetGlow(float level) {
        glowLevel = Mathf.Clamp01(level);
        float flicker = glowLevel > 0f ? 0.85f + 0.15f * Mathf.Sin(Time.time * glowFlickerSpeed) : 0f;
        if (staffHalo != null) {
            Color c = glowColor;
            c.a = glowMaxAlpha * glowLevel * flicker;
            staffHalo.color = c;
        }
        if (staffLight != null) {
            staffLight.color = glowColor;
            staffLight.intensity = glowMaxIntensity * glowLevel * flicker;
            staffLight.enabled = glowLevel > 0f;
        }
    }

    private void PlayAnim(string stateName) {
        int hash = Animator.StringToHash(stateName);
        if (hash == currentAnim) { return; }
        currentAnim = hash;
        animator.Play(hash, 0, 0f);
    }

    private void OnDrawGizmosSelected() {
        Vector3 chest = transform.position + (Vector3)chestOffset;
        Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(chest, preferredMaxDistance);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(chest, preferredMinDistance);
    }
}
