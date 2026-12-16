using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Sword))]
public sealed class PlayerCrimsonSlash : MonoBehaviour
{
    [SerializeField] CrimsonSlashProjectile projectile;
    [SerializeField, Min(0)] float staminaCost = 25f;
    [SerializeField, Min(.01f)] float cooldown = 4f;
    [SerializeField, Min(0)] float damageFactor = 1.5f;

    PlayerController player;
    PlayerHealth health;
    PlayerStamina stamina;
    Knockback knockback;
    DamageSource basic;
    Sword sword;
    Animator animator;
    Vector2 aim;
    float readyAt;
    bool released;

    public bool Casting { get; private set; }
    public float CooldownFraction => Mathf.Clamp01((readyAt - Time.time) / cooldown);
    public bool Affordable => stamina && stamina.Current >= staminaCost;

    void Awake() {
        player = GetComponentInParent<PlayerController>();
        health = player.GetComponent<PlayerHealth>();
        knockback = player.GetComponent<Knockback>();
        stamina = player.GetComponent<PlayerStamina>();
        basic = player.GetComponentInChildren<DamageSource>(true);
        sword = GetComponent<Sword>();
        animator = GetComponent<Animator>();
    }

    bool Interrupted => !health || health.IsDead || GameplayState.IsGameOver ||
        GameplayState.IsInDialog || knockback.GettingKnockedBack;

    void Update() {
        if (Casting) {
            if (Interrupted) EndCrimsonCast();
            return;
        }
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) TryCast();
    }

    public bool TryCast() {
        if (!isActiveAndEnabled || Casting || Time.time < readyAt || GameplayState.InputLocked ||
            Interrupted || player.Dashing || sword.Attacking || !projectile) return false;
        Vector2 direction = player.FacingLeft ? Vector2.left : Vector2.right;
        if (Mouse.current != null && Camera.main) {
            Vector2 cursor = Mouse.current.position.ReadValue();
            Vector2 offset = cursor - (Vector2)Camera.main.WorldToScreenPoint(player.transform.position);
            if (offset.sqrMagnitude > .01f) direction = offset.normalized;
        }
        if (!stamina.TryUse(staminaCost)) return false;

        aim = direction;
        readyAt = Time.time + cooldown;
        released = false;
        Casting = true;
        player.FaceLeft(aim.x < 0);
        sword.FaceLeft(aim.x < 0);
        animator.ResetTrigger("Attack");
        animator.Play("Base Layer.CrimsonCast", 0, 0f);
        return true;
    }

    public void ReleaseCrimsonSlash() {
        if (!Casting || released || Interrupted) return;
        released = true;
        float damage = basic.BaseDamage * basic.DamageMultiplier * damageFactor;
        Instantiate(projectile).Launch(player, aim, damage);
    }

    public void EndCrimsonCast() {
        if (!Casting) return;
        Casting = false;
        animator.Play("Base Layer.Entry", 0, 0f);
    }

    void OnDisable() {
        if (Casting && animator.isActiveAndEnabled) EndCrimsonCast();
        Casting = false;
    }
}
