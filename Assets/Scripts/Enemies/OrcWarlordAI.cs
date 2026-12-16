using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(EnemyHealth), typeof(EnemyPathfinding), typeof(Animator))]
public sealed partial class OrcWarlordAI : MonoBehaviour
{
    enum Move { Slash, Charge, Skyfall, Earthbreaker }
    enum Stage { Idle, Turn, Telegraph, Active, Recovery, Airborne, Transform, Hurt, Dead }

    [System.Serializable]
    class Timing {
        [Min(.02f)] public float windup, active, recovery, cooldown;
        public Timing(float windup, float active, float recovery, float cooldown) {
            this.windup = windup;
            this.active = active;
            this.recovery = recovery;
            this.cooldown = cooldown;
        }
    }

    [System.Serializable]
    class ChargeTiming {
        [Min(.02f)] public float windup = .65f, recovery = 1f, cooldown = 5f;
    }

    [Header("Targeting")]
    [SerializeField, Min(0f)] float contactMargin = .2f;
    [SerializeField] float closeRange = 2.45f;
    [SerializeField] float farRange = 4.5f;
    [SerializeField] float turnDuration = .2f;
    [SerializeField] float globalInterval = .45f;
    [SerializeField] float minimumEarthRange = 2.75f;
    [SerializeField] float barrageDecisionRange = 6.55f;
    [Header("Slash")]
    [SerializeField] Timing swing = new Timing(.42f, .18f, .8f, 3f);
    [SerializeField] Timing doubleSwing = new Timing(.52f, .24f, 1f, 4f);
    [SerializeField] float secondWindup = .46f;
    [SerializeField] float swingReach = 2.7f, doubleReach = 2.9f, swingAngle = 120f;
    [Header("Charge, phase one")]
    [SerializeField] ChargeTiming charge = new();
    [SerializeField, Range(0f, 1f)] float chargeTrackingFraction = .65f;
    [SerializeField, Min(.01f)] float chargeSpeed = 14f;
    [SerializeField, Min(.1f)] float chargeStepDistance = 1.54f;
    [SerializeField] float chargeDistance = 9f, chargeHalfWidth = 2.5f;
    [SerializeField] float wallRecovery = 1.5f;
    [Header("Phase change")]
    [SerializeField, Range(0, 1)] float threshold = .5f;
    [SerializeField] float hurtTime = .22f, deathTime = .7f;
    [SerializeField] OrcPresentation effects;

    readonly Dictionary<Move, float> readyAt = new();
    readonly RaycastHit2D[] wallHits = new RaycastHit2D[24];
    readonly Collider2D[] groundHits = new Collider2D[24];
    readonly WaitForFixedUpdate physicsTick = new();
    Coroutine action;
    Stage stage;
    Move? previousAttack;
    EnemyHealth health;
    GraktharDialogue introduction;
    EnemyPathfinding path;
    Rigidbody2D body;
    CircleCollider2D shell;
    Collider2D playerBody;
    Rigidbody2D playerPhysics;
    Animator animator;
    SpriteRenderer sprite;
    PlayerHealth player;
    DungeonRoom arena;
    ContactFilter2D solids;
    Vector2 facing = Vector2.down;
    float globalReady, hurtUntil, lastHp = float.PositiveInfinity, idleSince;
    bool enraged, airborne, dead;
    SpriteRenderer liftedSprite;

    Vector2 Feet => body.position;
    Vector2 PlayerFeet => playerPhysics != null ? playerPhysics.position : (Vector2)player.transform.position;
    Vector2 Center => shell.enabled ? (Vector2)shell.bounds.center : (Vector2)transform.TransformPoint(shell.offset);
    Vector2 PlayerCenter => playerBody != null ? (Vector2)playerBody.bounds.center : PlayerFeet;
    Vector2 PlayerSurface(Vector2 origin) => playerBody != null && playerBody.enabled
        ? playerBody.ClosestPoint(origin) : PlayerCenter;

    bool InMeleeRange() {
        Vector2 origin = Center;
        float gapLimit = Mathf.Min(CloseReach, shell.bounds.extents.x + contactMargin);
        return Vector2.Distance(origin, PlayerCenter) <= Mathf.Min(closeRange, CloseReach)
            || Vector2.Distance(origin, PlayerSurface(origin)) <= gapLimit;
    }

    float FeetDistance => Vector2.Distance(Feet, PlayerFeet);
    float CloseReach => enraged ? doubleReach : swingReach;
    string PhaseClip(string normal, string rage) => enraged ? rage : normal;

    void Awake() {
        health = GetComponent<EnemyHealth>();
        introduction = GetComponent<GraktharDialogue>();
        path = GetComponent<EnemyPathfinding>();
        body = GetComponent<Rigidbody2D>();
        shell = GetComponent<CircleCollider2D>();
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        animator.speed = 0f;
        solids.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        solids.useTriggers = false;
    }

    void OnEnable() => health.OnHealthChanged += HealthChanged;

    void Start() {
        arena = DungeonRoom.At(Feet);
        player = PlayerHealth.Instance;
        if (player != null) {
            playerBody = player.GetComponent<Collider2D>();
            playerPhysics = player.GetComponent<Rigidbody2D>();
        }
        IdlePose();
    }

    void OnDisable() {
        health.OnHealthChanged -= HealthChanged;
        CancelAction();
        if (!dead) stage = Stage.Idle;
    }

    void HealthChanged(float hp, float max) {
        effects.SetHealth(hp / max);
        if (hp <= 0f) {
            dead = true;
            CancelAction();
            stage = Stage.Dead;
            path.MoveTo(Vector2.zero);
            body.simulated = false;
            sprite.sortingOrder = -1;
            effects.Hide();
            if (isActiveAndEnabled) StartCoroutine(Death());
        } else if (!enraged && hp <= max * threshold) {
            if (stage == Stage.Transform) return;
            CancelAction();
            action = StartCoroutine(TransformPhase());
        } else if (hp < lastHp && action == null) {
            path.MoveTo(Vector2.zero);
            hurtPush = Vector2.zero;
            stage = Stage.Hurt;
            hurtUntil = Time.time + hurtTime;
        }
        lastHp = hp;
    }

    Vector2 hurtPush;

    public void PushOnHurt(Vector2 direction) {
        if (stage == Stage.Hurt) hurtPush = direction * .55f;
    }

    void FixedUpdate() {
        if (dead) return;
        if (!player || player.IsDead || !arena || !arena.PlayerInside) {
            if (action != null) CancelAction();
            path.MoveTo(Vector2.zero);
            effects.Hide();
            return;
        }
        if (introduction && introduction.WaitForIntroduction()) {
            path.MoveTo(Vector2.zero);
            effects.Hide();
            return;
        }
        effects.Show();
        if (!airborne && stage != Stage.Active && shell.isTrigger &&
            (playerBody == null || !shell.bounds.Intersects(playerBody.bounds))) shell.isTrigger = false;
        if (action != null) return;
        if (stage == Stage.Hurt && Time.time < hurtUntil) {
            if (hurtPush != Vector2.zero) {
                float step = Mathf.Min(hurtPush.magnitude, 4f * Time.fixedDeltaTime);
                if (path.TryStep(hurtPush.normalized, step))
                    hurtPush = Vector2.MoveTowards(hurtPush, Vector2.zero, step);
                else hurtPush = Vector2.zero;
            }
            Pose(PhaseClip("Hurt", "RageHurt"), 1f - (hurtUntil - Time.time) / hurtTime);
            return;
        }
        Decide();
    }

    void Decide() {
        Vector2 offset = PlayerCenter - Center;
        float distance = offset.magnitude;
        bool close = InMeleeRange();
        if (!close && Vector2.Dot(facing, offset) < 0f && distance > .1f) {
            path.MoveTo(Vector2.zero);
            action = StartCoroutine(Turn());
            return;
        }
        Face(offset);
        if (Time.time >= globalReady) {
            Move? choice = PickMove(close);
            if (choice.HasValue) {
                path.MoveTo(Vector2.zero);
                action = StartCoroutine(Execute(choice.Value));
                return;
            }
        }
        stage = Stage.Idle;
        if (close) {
            path.MoveTo(Vector2.zero);
            IdlePose();
        } else {
            path.MoveToward(PlayerCenter);
            Pose(PhaseClip("Walk", "RageWalk"), (Time.time - idleSince) % .8f / .8f);
        }
    }

    Move? PickMove(bool close) {
        if (close) return Ready(Move.Slash) ? Move.Slash : null;
        bool far = FeetDistance > farRange;
        bool skyfallReady = Ready(Move.Skyfall);
        if (!enraged) {
            Vector2 target = PlayerCenter - Center;
            float distance = target.magnitude;
            bool chargeReady = far && distance <= chargeDistance + BodyRadius &&
                Ready(Move.Charge) && ChargeClearance(target.normalized, distance) + BodyRadius >= distance;
            if (chargeReady && (!skyfallReady || previousAttack != Move.Charge)) return Move.Charge;
            if (skyfallReady && (!far || FeetDistance <= chargeDistance + BodyRadius)) return Move.Skyfall;
            return chargeReady ? Move.Charge : null;
        }
        bool earthReady = FeetDistance >= minimumEarthRange && Ready(Move.Earthbreaker) &&
            FeetDistance <= waveDistance;
        if (earthReady && (!skyfallReady || previousAttack == Move.Skyfall || (far && previousAttack != Move.Earthbreaker))) return Move.Earthbreaker;
        if (skyfallReady && FeetDistance <= barrageDecisionRange) return Move.Skyfall;
        return earthReady ? Move.Earthbreaker : null;
    }

    bool Ready(Move move) => !readyAt.TryGetValue(move, out float time) || Time.time >= time;

    IEnumerator Execute(Move move) {
        float cooldown;
        switch (move) {
            case Move.Slash:
                yield return Slash();
                cooldown = enraged ? doubleSwing.cooldown : swing.cooldown;
                break;
            case Move.Charge:
                yield return Charge();
                cooldown = charge.cooldown;
                break;
            case Move.Earthbreaker:
                yield return Earthbreaker();
                cooldown = earthCooldown;
                break;
            default:
                yield return Skyfall();
                cooldown = enraged ? barrageCooldown : jumpCooldown;
                break;
        }
        readyAt[move] = Time.time + cooldown;
        globalReady = Time.time + globalInterval;
        previousAttack = move;
        stage = Stage.Idle;
        idleSince = Time.time;
        action = null;
    }

    IEnumerator Turn() {
        stage = Stage.Turn;
        for (float elapsed = 0f; elapsed < turnDuration; elapsed += Time.fixedDeltaTime) {
            if (elapsed > 0f && InMeleeRange()) break;
            Face(PlayerCenter - Center);
            Pose(PhaseClip("Turn", "RageTurn"), elapsed / turnDuration);
            yield return physicsTick;
        }
        stage = Stage.Idle;
        action = null;
    }

    IEnumerator TransformPhase() {
        stage = Stage.Transform;
        path.MoveTo(Vector2.zero);
        body.linearVelocity = Vector2.zero;
        var run = CheckpointRun.Current;
        if (run && run.Data.rage) {
            enraged = true;
            effects.SetBloodrageHealthColor();
            IdlePose();
        } else {
            yield return BeginBloodrage();
            yield return EndBloodrage();
            if (run) {
                run.Data.rage = true;
                run.Changed();
            }
        }
        stage = Stage.Recovery;
        yield return new WaitForSeconds(bossRecoveryDuration);
        readyAt.Clear();
        previousAttack = null;
        globalReady = Time.time;
        stage = Stage.Idle;
        action = null;
    }

    IEnumerator Death() {
        // RageDeath has red highlights baked into the artwork. The two clips share poses.
        Color initial = sprite.color;
        Color faded = new Color(.6f, .62f, .66f, initial.a);
        yield return Timed(deathTime, progress => {
            Pose(enraged && progress < .625f ? "RageDeath" : "Death", progress);
            float fade = Mathf.InverseLerp(.25f, 1f, progress);
            sprite.color = Color.Lerp(initial, faded, Mathf.SmoothStep(0f, 1f, fade));
        });
        Pose("Death", .999f);
        sprite.color = faded;
        if (introduction && introduction.isActiveAndEnabled) introduction.RevealPrison();
    }

    IEnumerator Timed(float seconds, System.Action<float> frame) {
        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.fixedDeltaTime) {
            frame?.Invoke(elapsed / seconds);
            yield return physicsTick;
        }
    }

    void CancelAction() {
        bool interruptedTransformation = stage == Stage.Transform && !dead;
        if (action != null) StopCoroutine(action);
        CleanupBloodrage();
        action = null;
        if (!dead) stage = Stage.Idle;
        foreach (OrcV5Effect effect in activeEffects) if (effect != null) Destroy(effect.gameObject);
        activeEffects.Clear();
        RestoreGround();
        effects.ClearMarker();
        if (interruptedTransformation) IdlePose();
    }

    void Face(Vector2 vector) {
        if (vector.sqrMagnitude <= .0001f) return;
        facing = vector.normalized;
        if (Mathf.Abs(facing.x) > .08f) sprite.flipX = facing.x < 0;
    }

    void Pose(string clip, float progress) {
        animator.Play(Animator.StringToHash("Base Layer." + clip), 0, Mathf.Clamp(progress, 0f, .999f));
    }

    void IdlePose() => Pose(PhaseClip("Idle", "RageIdle"), (Time.time - idleSince) % 1f);

    float ChargeClearance(Vector2 direction, float distance) {
        int count = shell.Cast(direction, solids, wallHits, distance);
        for (int i = 0; i < count; i++) {
            RaycastHit2D hit = wallHits[i];
            if (!EnemyNavGrid.IsStaticObstacle(hit.collider) || Vector2.Dot(direction, hit.normal) >= -.1f)
                continue;
            distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - .03f));
        }
        return distance;
    }

    float WallDistance(Vector2 origin, Vector2 direction, float length, float radius) {
        int hits = Physics2D.CircleCast(origin, radius, direction, solids, wallHits, length);
        for (int i = 0; i < hits; i++) {
            RaycastHit2D hit = wallHits[i];
            if (hit.collider == shell || !EnemyNavGrid.IsStaticObstacle(hit.collider)) continue;
            length = Mathf.Min(length, Mathf.Max(0f, hit.distance - .03f));
        }
        return length;
    }

    public void RestoreCorpse() {
        dead = true;
        effects.Hide();
        Pose("Death", .999f);
        animator.Update(0);
        sprite.color = new Color(.6f,.62f,.66f,1);
    }
}
