using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public partial class PlayerController : MonoBehaviour
{
    public bool FacingLeft { get { return facingLeft; } }
    public static PlayerController Instance;

    [SerializeField] private float moveSpeed = 1f;
    [SerializeField] private float dashSpeed = 4f;
    [SerializeField] private TrailRenderer myTrailRenderer;
    [SerializeField] private float dashTime = 0.2f;
    [SerializeField] private float iFrameTime = 0.15f;
    [SerializeField] private float dashCooldown = 0.25f;

    private PlayerControls playerControls;
    private Vector2 movement;
    private Rigidbody2D rb;
    private Animator myAnimator;
    private SpriteRenderer mySpriteRender;
    private Knockback knockback;
    private float startingMoveSpeed;

    private bool facingLeft = false;
    private PlayerCrimsonSlash crimson;
    public bool Dashing => isDashing;
    private bool Casting => crimson && crimson.Casting;
    private bool isDashing = false;

    private void Awake() {
        Instance = this;
        crimson = GetComponentInChildren<PlayerCrimsonSlash>(true);
        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        myAnimator = GetComponent<Animator>();
        mySpriteRender = GetComponent<SpriteRenderer>();
        knockback = GetComponent<Knockback>();
    }

    public Sprite BossKeyIcon { get; private set; }

    public void UseBossKey() => BossKeyIcon = null;

    public bool TryCollectBossKey(Sprite icon) {
        if (!icon || BossKeyIcon || GameplayState.InputLocked) return false;
        var health = GetComponent<PlayerHealth>();
        if (health && health.IsDead) return false;
        BossKeyIcon = icon;
        return true;
    }

    private void Start() {
        playerControls.Combat.Dash.performed += _ => Dash();

        startingMoveSpeed = moveSpeed;
        InitializeParty();
    }

    private void OnEnable() {
        playerControls.Enable();
    }

    private void OnDisable() {
        SetAimingCursor(false);
        playerControls.Disable();
    }

    private void Update() {
        PlayerInput();
        if (!GameplayState.InputLocked && !Casting) { AdjustPlayerFacingDirection(); }
    }

    private void FixedUpdate() {
        if (GameplayState.InputLocked || Casting) {
            if (!knockback.GettingKnockedBack) { rb.linearVelocity = Vector2.zero; }
            return;
        }
        Move();
    }

    private void PlayerInput() {
        if (GameplayState.InputLocked || Casting) {
            movement = Vector2.zero;
            myAnimator.SetFloat("MoveX", 0f);
            myAnimator.SetFloat("MoveY", 0f);
            return;
        }
        movement = playerControls.Movement.Move.ReadValue<Vector2>();

        myAnimator.SetFloat("MoveX", movement.x);
        myAnimator.SetFloat("MoveY", movement.y);
    }

    private readonly List<RaycastHit2D> goblinHits = new();

    private void Move() {
        if (knockback.GettingKnockedBack) {return; }
        Vector2 velocity = movement * moveSpeed;
        if (velocity.sqrMagnitude > 0f) {
            // Stop short of solid goblin bodies before physics can transfer dash momentum.
            const float skin = .04f;
            var filter = new ContactFilter2D { useTriggers = false };
            float step = velocity.magnitude * Time.fixedDeltaTime;
            rb.Cast(velocity.normalized, filter, goblinHits, step + skin);
            foreach (var hit in goblinHits) {
                if (!hit.rigidbody || !hit.rigidbody.TryGetComponent<GoblinSwordsmanAI>(out _)) continue;
                float safeSpeed = Mathf.Max(0f, hit.distance - skin) / Time.fixedDeltaTime;
                float closingSpeed = -Vector2.Dot(velocity, hit.normal);
                float limit = safeSpeed * Mathf.Max(0, -Vector2.Dot(velocity.normalized, hit.normal));
                if (closingSpeed > limit) velocity += hit.normal * (closingSpeed - limit);
            }
        }
        rb.linearVelocity = velocity;
    }

    private void AdjustPlayerFacingDirection() {
        Vector3 mousePos = Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : Vector3.zero;
        Vector3 playerScreenPoint = Camera.main.WorldToScreenPoint(transform.position);

        FaceLeft(mousePos.x < playerScreenPoint.x);
    }

    public void FaceLeft(bool left) {
        mySpriteRender.flipX = left;
        facingLeft = left;
    }

    // Dodge (GDD 6.5): butuh Daya, kebal sesaat di awal dodge.
    private void Dash() {
        if (Casting || isDashing || GameplayState.InputLocked) { return; }
        PlayerStamina stamina = PlayerStamina.Instance;
        if (stamina != null && !stamina.TryUse(stamina.DodgeCost)) { return; }

        isDashing = true;
        moveSpeed *= dashSpeed;
        myTrailRenderer.emitting = true;
        StartCoroutine(EndDashRoutine());
    }

    private IEnumerator EndDashRoutine() {
        PlayerHealth health = PlayerHealth.Instance;
        if (health != null) { health.SetDodgeInvulnerable(true); }
        yield return new WaitForSeconds(iFrameTime);
        if (health != null) { health.SetDodgeInvulnerable(false); }

        yield return new WaitForSeconds(Mathf.Max(0f, dashTime - iFrameTime));
        moveSpeed = startingMoveSpeed;
        myTrailRenderer.emitting = false;
        yield return new WaitForSeconds(dashCooldown);
        isDashing = false;
    }
}
