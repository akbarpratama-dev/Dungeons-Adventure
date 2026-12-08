using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerController : MonoBehaviour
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
    private bool isDashing = false;

    private void Awake() {
        Instance = this;
        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        myAnimator = GetComponent<Animator>();
        mySpriteRender = GetComponent<SpriteRenderer>();
        knockback = GetComponent<Knockback>();
    }

    private void Start() {
        playerControls.Combat.Dash.performed += _ => Dash();

        startingMoveSpeed = moveSpeed;
    }

    private void OnEnable() {
        playerControls.Enable();
    }

    private void OnDisable() {
        playerControls.Disable();
    }

    private void Update() {
        PlayerInput();
        if (!GameplayState.InputLocked) { AdjustPlayerFacingDirection(); }
    }

    private void FixedUpdate() {
        if (GameplayState.InputLocked) {
            if (!knockback.GettingKnockedBack) { rb.linearVelocity = Vector2.zero; }
            return;
        }
        Move();
    }

    private void PlayerInput() {
        if (GameplayState.InputLocked) {
            movement = Vector2.zero;
            myAnimator.SetFloat("MoveX", 0f);
            myAnimator.SetFloat("MoveY", 0f);
            return;
        }
        movement = playerControls.Movement.Move.ReadValue<Vector2>();

        myAnimator.SetFloat("MoveX", movement.x);
        myAnimator.SetFloat("MoveY", movement.y);
    }

    private void Move() {
        if (knockback.GettingKnockedBack) {return; }
        rb.linearVelocity = movement * moveSpeed;
    }

    private void AdjustPlayerFacingDirection() {
        Vector3 mousePos = Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : Vector3.zero;
        Vector3 playerScreenPoint = Camera.main.WorldToScreenPoint(transform.position);

        if (mousePos.x < playerScreenPoint.x) {
            mySpriteRender.flipX = true;
            facingLeft = true;
        } else {
            mySpriteRender.flipX = false;
            facingLeft = false;
        }
    }
    // Dodge (GDD 6.5): butuh Daya, kebal sesaat di awal dodge.
    private void Dash() {
        if (isDashing || GameplayState.InputLocked) { return; }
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
