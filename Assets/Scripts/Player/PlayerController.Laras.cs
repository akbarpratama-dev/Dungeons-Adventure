using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public partial class PlayerController
{
#if UNITY_EDITOR
    [Header("Playtest")]
    [SerializeField] private bool unlockLarasAtStart = true;
#endif

    [Header("Laras")]
    [SerializeField] private Key switchCharacterKey = Key.Tab;
    [SerializeField, Min(.1f)] private float shotCooldown = .45f;
    [SerializeField, Min(1)] private float arrowSpeed = 18f;
    [SerializeField, Min(1)] private float arrowRange = 10f;
    [SerializeField, Min(0)] private float arrowDamage = 1f;
    [SerializeField, Min(.1f)] private float bowOffset = .59f;

    public bool IsLaras { get; private set; }
    private GraktharDialogue reunion;
    private PlayerHealth partyHealth;
    private Sword sword;
    private DamageSource basicAttack;
    private RuntimeAnimatorController arkaAnimations, larasAnimations;
    private SpriteRenderer bow;
    private Sprite arrowSprite, arkaPortrait, larasPortrait;
    private Image partyPortrait;
    private float nextShot;
    private Texture2D reticle;
    private bool aimingCursor;

    private void SetAimingCursor(bool active) {
        if (active == aimingCursor) return;
        aimingCursor = active;
        if (active)
            Cursor.SetCursor(reticle, new Vector2(reticle.width, reticle.height) * .5f, CursorMode.ForceSoftware);
        else
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }

    private void InitializeParty() {
        reunion = FindAnyObjectByType<GraktharDialogue>(FindObjectsInactive.Include);
        partyHealth = GetComponent<PlayerHealth>();
        sword = GetComponentInChildren<Sword>(true);
        basicAttack = GetComponentInChildren<DamageSource>(true);
        arkaAnimations = myAnimator.runtimeAnimatorController;
        partyHealth.OnDied += OnPartyDeath;
    }

    private void PrepareLaras() {
        larasAnimations = Resources.Load<AnimatorOverrideController>("LarasPlayer/Laras");
        reticle = Resources.Load<Texture2D>("LarasPlayer/Reticle");
        arrowSprite = Resources.Load<Sprite>("LarasPlayer/Arrow");
        larasPortrait = Resources.Load<Sprite>("LarasPlayer/Portrait");
        var hud = FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
        if (hud) {
            foreach (var icon in hud.GetComponentsInChildren<Image>(true)) {
                if (!icon.sprite || icon.sprite.name != "portrait_arka_hud") continue;
                partyPortrait = icon;
                arkaPortrait = icon.sprite;
                break;
            }
        }
        bow = new GameObject("Laras Bow").AddComponent<SpriteRenderer>();
        bow.transform.SetParent(transform, false);
        bow.sprite = Resources.Load<Sprite>("LarasPlayer/Bow");
        bow.sharedMaterial = mySpriteRender.sharedMaterial;
        bow.transform.localScale = Vector3.one * 1.85f;
    }

    private void LateUpdate() {
        if (GameplayState.InputLocked || partyHealth.IsDead) {
            SetAimingCursor(false);
            return;
        }
        bool unlocked = reunion && reunion.LarasRescued;
#if UNITY_EDITOR
        unlocked |= unlockLarasAtStart;
#endif
        if (!unlocked) return;
        if (Keyboard.current != null && Keyboard.current[switchCharacterKey].wasPressedThisFrame &&
            !Casting && !isDashing && !knockback.GettingKnockedBack && !sword.Attacking) {
            if (!bow) PrepareLaras();
            IsLaras = !IsLaras;
            sword.gameObject.SetActive(!IsLaras);
            bow.enabled = IsLaras;
            myAnimator.runtimeAnimatorController = IsLaras ? larasAnimations : arkaAnimations;
            if (partyPortrait) partyPortrait.sprite = IsLaras ? larasPortrait : arkaPortrait;
            if (!IsLaras) sword.FaceLeft(FacingLeft);
        }
        SetAimingCursor(IsLaras && reticle && Mouse.current != null && Application.isFocused);
        if (!IsLaras || !Camera.main || Mouse.current == null) return;

        Vector3 origin = transform.TransformPoint(0, -.25f, 0);
        Vector2 pointer = Mouse.current.position.ReadValue();
        Vector2 aim = (pointer - (Vector2)Camera.main.WorldToScreenPoint(origin)).normalized;
        if (aim == Vector2.zero) aim = FacingLeft ? Vector2.left : Vector2.right;
        Quaternion rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        float pull = Mathf.Clamp01((nextShot - Time.time) / shotCooldown);
        bow.transform.SetPositionAndRotation(origin + (Vector3)aim * (bowOffset - .12f * pull), rotation);
        bow.sortingOrder = mySpriteRender.sortingOrder + (aim.y > .55f ? -1 : 1);
        bow.flipY = FacingLeft;

        if (!playerControls.Combat.Attack.WasPressedThisFrame() || Time.time < nextShot ||
            knockback.GettingKnockedBack || isDashing) return;
        var stamina = PlayerStamina.Instance;
        if (stamina && !stamina.TryUse(stamina.AttackCost)) return;
        nextShot = Time.time + shotCooldown;
        var arrow = new GameObject("Laras Arrow").AddComponent<LarasArrow>();
        arrow.transform.SetPositionAndRotation(origin, rotation);
        arrow.Launch(this, arrowSprite, aim, arrowSpeed, arrowRange, bowOffset,
            arrowDamage * basicAttack.DamageMultiplier);
    }

    private void OnPartyDeath() {
        if (!IsLaras) return;
        bow.enabled = false;
        StartCoroutine(FallAsLaras());
    }

    private IEnumerator FallAsLaras() {
        var fallen = new GameObject("Laras fallen").AddComponent<SpriteRenderer>();
        fallen.transform.SetParent(transform, false);
        fallen.sprite = mySpriteRender.sprite;
        fallen.flipX = FacingLeft;
        fallen.sharedMaterial = bow.sharedMaterial;
        mySpriteRender.enabled = false;
        for (float elapsed = 0; ; elapsed += Time.unscaledDeltaTime) {
            float t = Mathf.SmoothStep(0, 1, elapsed / .4f);
            fallen.transform.localRotation = Quaternion.Euler(0, 0, (FacingLeft ? 90 : -90) * t);
            fallen.transform.localPosition = Vector3.down * (.85f * t);
            if (t >= 1) yield break;
            yield return null;
        }
    }
}
