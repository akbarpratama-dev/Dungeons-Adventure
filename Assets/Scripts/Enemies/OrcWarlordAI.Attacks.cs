using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class OrcWarlordAI
{
    [Header("Skyfall")]
    [SerializeField] float jumpWindup = .55f, takeoffTime = .3f, hiddenDelay = .35f;
    [SerializeField] float trackingTime = .8f, jumpLockTime = .65f, barrageLockTime = .75f;
    [SerializeField] float descentTime = .2f, flightHeight = 18f, landingImpactTime = .2f;
    [SerializeField] float jumpRadius = 1.35f, barrageRadius = 1.55f;
    [SerializeField] float jumpRecovery = 1.2f, barrageRecovery = 1.4f, jumpCooldown = 6f, barrageCooldown = 8f;
    [SerializeField] float rockTrackTime = .65f, rockLockTime = .65f, rockImpactTime = .15f;
    [SerializeField] float rockRadius = .8f, rockHeight = 7f, betweenImpacts = .3f;
    [SerializeField] OrcV5Effect rockPrefab, rockImpactPrefab, landingPrefab;

    [Header("Earthbreaker, phase two")]
    [SerializeField] float earthWindup = .75f, earthLockTime = .5f, earthRecovery = 1.1f, earthCooldown = 6f;
    [SerializeField, Range(0f, .25f)] float earthWaveDelay = .08f;
    [SerializeField] float waveAngle = 25f, waveWidth = 1.1f, waveDistance = 9f, waveSpeed = 13f;
    [SerializeField] OrcV5Effect wavePrefab;

    readonly List<OrcV5Effect> activeEffects = new();
    readonly Vector2[] waveEnds = new Vector2[3];
    readonly Vector2[] waveDirections = new Vector2[3];

    IEnumerator Slash() {
        Timing timing = enraged ? doubleSwing : swing;
        string prepare = PhaseClip("SlashPrepare", "DoublePrepare");
        string attack = PhaseClip("SlashAttack", "DoubleAttack");
        for (int swingIndex = 0; swingIndex < (enraged ? 2 : 1); swingIndex++) {
            stage = Stage.Telegraph;
            Vector2 origin = Center;
            Face(PlayerCenter - origin);
            Vector2 direction = facing;
            effects.Arc(origin, direction, CloseReach, swingAngle);
            yield return Timed(swingIndex == 0 ? timing.windup : secondWindup,
                progress => Pose(prepare, progress));
            effects.ClearMarker();
            stage = Stage.Active;
            bool hit = false;
            int index = swingIndex;
            yield return Timed(timing.active, progress => {
                Pose(attack, enraged ? (index + progress) * .5f : progress);
                Vector2 delta = PlayerSurface(origin) - origin;
                if (!hit && delta.sqrMagnitude <= CloseReach * CloseReach &&
                    Vector2.Angle(direction, delta) <= swingAngle / 2f) {
                    hit = true;
                    player.TakeHit(transform);
                }
            });
        }
        stage = Stage.Recovery;
        yield return Timed(timing.recovery, progress => Pose(PhaseClip("SlashRecovery", "DoubleRecovery"), progress));
    }

    IEnumerator Charge() {
        stage = Stage.Telegraph;
        Vector2 start = Feet;
        // Sweep the same body-sized rectangle that the warning shows.
        Vector2 origin = Center;
        float depth = BodyRadius;
        float halfWidth = Mathf.Max(depth, chargeHalfWidth);
        Face(PlayerCenter - origin);
        float length = ChargeClearance(facing, chargeDistance);
        yield return Timed(charge.windup, progress => {
            if (progress < chargeTrackingFraction) Face(PlayerCenter - origin);
            length = ChargeClearance(facing, chargeDistance);
            effects.Lane(origin - facing * depth, origin + facing * (length + depth), halfWidth);
            Pose("ChargePrepare", progress);
        });
        Vector2 direction = facing;
        effects.ClearMarker();
        stage = Stage.Active;
        shell.isTrigger = true;
        bool hit = false;
        float angle = Vector2.SignedAngle(Vector2.right, direction);
        bool hitWall = length + .05f < chargeDistance;
        float travelled = 0f;
        float nextFootfall = 0f;
        float stepDistance = Mathf.Max(.1f, chargeStepDistance);
        const float arrivalTolerance = .001f;
        while (length - travelled > arrivalTolerance) {
            Pose("ChargeRun", Mathf.Repeat(travelled / (2f * stepDistance), 1f));
            float step = Mathf.Min(Mathf.Max(.01f, chargeSpeed) * Time.fixedDeltaTime, length - travelled);
            Vector2 from = Feet;
            float clearance = ChargeClearance(direction, step);
            body.MovePosition(from + direction * clearance);
            yield return physicsTick;

            Vector2 reached = Feet;
            float progress = Vector2.Dot(reached - start, direction);
            if (!hit && progress > travelled) {
                Vector2 midpoint = origin + direction * ((travelled + progress) * .5f);
                Vector2 size = new Vector2(progress - travelled + 2f * depth, 2f * halfWidth);
                hit = TryHitPlayerBox(midpoint, size, angle);
            }
            if (nextFootfall < length - arrivalTolerance && progress >= nextFootfall &&
                progress > travelled + arrivalTolerance) {
                effects.ShakeChargeStep();
                nextFootfall = (Mathf.Floor(progress / stepDistance) + 1f) * stepDistance;
            }
            if (clearance < step - arrivalTolerance || progress <= travelled) {
                hitWall = true;
                break;
            }
            travelled = progress;
        }
        RestoreGround();
        stage = Stage.Recovery;
        yield return Timed(hitWall ? wallRecovery : charge.recovery, progress => Pose("ChargeRecovery", progress));
    }

    IEnumerator Skyfall() {
        stage = Stage.Telegraph;
        yield return Timed(jumpWindup, progress => {
            Face(PlayerFeet - Feet);
            Pose(PhaseClip("JumpPrepare", "RageJumpPrepare"), progress);
        });

        stage = Stage.Airborne;
        Vector2 launchPoint = Feet;
        SetAirborne(true);
        yield return Timed(takeoffTime, progress => {
            Pose(PhaseClip("JumpTakeoff", "RageJumpTakeoff"), progress);
            DrawLifted(launchPoint, progress * progress * flightHeight);
        });
        liftedSprite.enabled = false;
        yield return Timed(hiddenDelay, null);

        if (enraged) {
            for (int rock = 0; rock < 2; rock++) {
                yield return FallingRock();
                yield return Timed(betweenImpacts, null);
            }
        }

        float radius = enraged ? barrageRadius : jumpRadius;
        Vector2 locked = SafeLanding();
        yield return Timed(trackingTime, _ => {
            locked = SafeLanding();
            effects.Circle(locked, radius);
        });
        locked = SafeLanding();
        effects.Circle(locked, radius, locked: true);
        body.position = locked;
        transform.position = new Vector3(locked.x, locked.y, transform.position.z);
        float lockTime = enraged ? barrageLockTime : jumpLockTime;
        yield return Timed(Mathf.Max(0, lockTime - descentTime), null);
        yield return Timed(descentTime, progress => {
            Pose(PhaseClip("JumpTakeoff", "RageJumpTakeoff"), .999f);
            DrawLifted(locked, (1f - progress) * flightHeight);
        });
        effects.ClearMarker();
        liftedSprite.enabled = false;
        sprite.enabled = true;
        stage = Stage.Active;
        effects.ShakeLanding();
        Impact(locked, radius);
        OrcV5Effect dust = SpawnEffect(landingPrefab);
        yield return Timed(landingImpactTime, progress => {
            Pose(PhaseClip("JumpImpact", "RageJumpImpact"), progress);
            if (dust != null) dust.Draw(locked, progress);
        });
        Release(dust);
        RestoreGround();
        stage = Stage.Recovery;
        yield return Timed(enraged ? barrageRecovery : jumpRecovery,
            progress => Pose(PhaseClip("JumpRecovery", "RageJumpRecovery"), progress));
    }

    IEnumerator FallingRock() {
        Vector2 locked = SafeLanding();
        yield return Timed(rockTrackTime, _ => {
            locked = SafeLanding();
            effects.Circle(locked, rockRadius);
        });
        locked = SafeLanding();
        effects.Circle(locked, rockRadius, locked: true);
        yield return Timed(Mathf.Max(0, rockLockTime - descentTime), null);
        OrcV5Effect rock = SpawnEffect(rockPrefab);
        yield return Timed(descentTime, progress => {
            if (rock != null) rock.Draw(locked, progress, (1f - progress) * rockHeight);
        });
        Release(rock);
        effects.ClearMarker();
        effects.ShakeRockImpact();
        Impact(locked, rockRadius);
        OrcV5Effect dust = SpawnEffect(rockImpactPrefab);
        yield return Timed(rockImpactTime, progress => {
            if (dust != null) dust.Draw(locked, progress);
        });
        Release(dust);
    }

    IEnumerator Earthbreaker() {
        stage = Stage.Telegraph;
        Vector2 origin = Feet;
        yield return Timed(earthWindup, progress => {
            if (progress * earthWindup <= earthWindup - earthLockTime) {
                Face(PlayerFeet - origin);
                ConfigureWaves(origin);
            }
            effects.Lanes(origin, waveEnds, waveWidth / 2f);
            Pose("EarthPrepare", progress);
        });
        effects.ClearMarker();
        stage = Stage.Active;
        const float impactPoseDuration = .25f;
        Pose("EarthImpact", 0f);
        effects.ShakeEarthImpact();
        yield return Timed(earthWaveDelay, progress =>
            Pose("EarthImpact", progress * earthWaveDelay / impactPoseDuration));

        var waves = new OrcV5Effect[waveEnds.Length];
        var lengths = new float[waveEnds.Length];
        float maxLength = 0f;
        for (int i = 0; i < waves.Length; i++) {
            lengths[i] = Vector2.Distance(origin, waveEnds[i]);
            maxLength = Mathf.Max(maxLength, lengths[i]);
            if (lengths[i] > 0f) waves[i] = SpawnEffect(wavePrefab);
        }
        bool hit = false;
        float last = 0f;
        float total = Mathf.Max(earthRecovery, maxLength / waveSpeed);
        yield return Timed(total, progress => {
            float time = progress * total;
            float travelled = Mathf.Min(total, time + Time.fixedDeltaTime) * waveSpeed;
            float impactTime = earthWaveDelay + time;
            stage = time < maxLength / waveSpeed || impactTime < impactPoseDuration ? Stage.Active : Stage.Recovery;
            if (impactTime < impactPoseDuration) Pose("EarthImpact", impactTime / impactPoseDuration);
            else Pose("EarthRecovery", Mathf.InverseLerp(impactPoseDuration, earthWaveDelay + total, impactTime));
            for (int i = 0; i < waves.Length; i++) {
                float length = lengths[i];
                if (last >= length) continue;
                Vector2 direction = waveDirections[i];
                Vector2 from = origin + last * direction;
                float plannedStep = Mathf.Min(length, travelled) - last;
                float step = WallDistance(from, direction, plannedStep, waveWidth / 2f);
                Vector2 end = from + direction * step;
                float angle = Vector2.SignedAngle(Vector2.right, direction);
                if (!hit && step > 0f)
                    hit = TryHitPlayerBox((from + end) * .5f, new Vector2(step, waveWidth), angle);
                if (waves[i] != null) waves[i].Draw(end, (last + step) / length, 0, angle);
                if (travelled >= length || step < plannedStep - .001f) {
                    Release(waves[i]);
                    waves[i] = null;
                    lengths[i] = 0f;
                }
            }
            last = travelled;
        });
        foreach (OrcV5Effect wave in waves) Release(wave);
    }

    void ConfigureWaves(Vector2 origin) {
        for (int i = 0; i < waveDirections.Length; i++) {
            Vector2 direction = Quaternion.Euler(0, 0, (i - 1) * waveAngle) * facing;
            waveDirections[i] = direction;
            float distance = WallDistance(origin, direction, waveDistance, waveWidth / 2f);
            waveEnds[i] = origin + direction * distance;
        }
    }

    Vector2 SafeLanding() {
        Bounds bounds = arena.Bounds;
        Vector2 offset = Center - (Vector2)transform.position;
        float radius = BodyRadius;
        Vector2 point = PlayerFeet;
        point.x = Mathf.Clamp(point.x, bounds.min.x + radius - offset.x, bounds.max.x - radius - offset.x);
        point.y = Mathf.Clamp(point.y, bounds.min.y + radius - offset.y, bounds.max.y - radius - offset.y);
        if (LandingClear(point + offset, radius)) return point;
        for (int ring = 1; ring <= 8; ring++) {
            for (int i = 0; i < 16; i++) {
                float angle = 2f * Mathf.PI * i / 16f;
                Vector2 candidate = point + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring * .5f;
                Vector2 center = candidate + offset;
                if (center.x - radius < bounds.min.x || center.x + radius > bounds.max.x ||
                    center.y - radius < bounds.min.y || center.y + radius > bounds.max.y) continue;
                if (LandingClear(center, radius)) return candidate;
            }
        }
        return Feet;
    }

    float BodyRadius => shell.radius *
        Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));

    bool LandingClear(Vector2 center, float radius) {
        int count = Physics2D.OverlapCircle(center, radius, solids, groundHits);
        for (int i = 0; i < count; i++) {
            if (groundHits[i] != shell && EnemyNavGrid.IsStaticObstacle(groundHits[i])) return false;
        }
        return true;
    }

    void Impact(Vector2 center, float radius) {
        if (Vector2.Distance(PlayerFeet, center) <= radius) player.TakeHit(transform);
    }

    bool TryHitPlayerBox(Vector2 center, Vector2 size, float angle) {
        if (playerBody == null) return false;
        var playerFilter = new ContactFilter2D { useTriggers = true };
        playerFilter.SetLayerMask(1 << playerBody.gameObject.layer);
        int count = Physics2D.OverlapBox(center, size, angle, playerFilter, groundHits);
        for (int i = 0; i < count; i++) {
            if (groundHits[i] == playerBody) return player.TryTakeHit(transform);
        }
        return false;
    }

    void SetAirborne(bool value) {
        airborne = value;
        sprite.enabled = !value;
        shell.enabled = !value;
        if (!value && liftedSprite != null) liftedSprite.enabled = false;
    }

    void RestoreGround() {
        if (airborne) SetAirborne(false);
        // Keep a hurtbox, but restore solid contact only after Arka exits the landing position.
        if (shell != null) shell.isTrigger = playerBody != null && shell.bounds.Intersects(playerBody.bounds);
    }

    void DrawLifted(Vector2 point, float height) {
        if (liftedSprite == null) {
            liftedSprite = new GameObject("Airborne Orc").AddComponent<SpriteRenderer>();
            liftedSprite.transform.SetParent(transform, false);
        }
        liftedSprite.enabled = true;
        liftedSprite.sprite = sprite.sprite;
        liftedSprite.flipX = sprite.flipX;
        liftedSprite.sharedMaterial = sprite.sharedMaterial;
        liftedSprite.sortingOrder = 3;
        liftedSprite.transform.position = point + Vector2.up * height;
    }

    OrcV5Effect SpawnEffect(OrcV5Effect prefab) {
        if (prefab == null) return null;
        OrcV5Effect effect = Instantiate(prefab);
        activeEffects.Add(effect);
        return effect;
    }

    void Release(OrcV5Effect effect) {
        if (effect == null) return;
        activeEffects.Remove(effect);
        Destroy(effect.gameObject);
    }
}
