using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Sword : MonoBehaviour
{
    [SerializeField] private GameObject slashAnimPrefab;
    [SerializeField] private Transform slashAnimSpawnPoint;
    [SerializeField] private Transform weaponCollider;

    private PlayerControls playerControls;
    private Animator myAnimator;
    private PlayerController playerController;
    private ActiveWeapon activeWeapon;

    private GameObject slashAnim;
    private PlayerCrimsonSlash crimson;
    public bool Attacking => weaponCollider.gameObject.activeSelf;

    private void Awake() {
        crimson = GetComponent<PlayerCrimsonSlash>();
        playerController = GetComponentInParent<PlayerController>();
        activeWeapon = GetComponentInParent<ActiveWeapon>();
        myAnimator = GetComponent<Animator>();
        playerControls = new PlayerControls();
    }

    private void OnEnable() {
        playerControls.Enable();
    }

    private void OnDisable() {
        playerControls.Disable();
    }

    void Start()
    {
        playerControls.Combat.Attack.started += _ => Attack();
    }

    private void Update() {
        if (GameplayState.InputLocked || (crimson && crimson.Casting)) { return; }
        MouseFollowWithOffset();
    }

    private void Attack() {
        if (GameplayState.InputLocked || (crimson && crimson.Casting)) { return; }
        // Tebasan butuh Daya (GDD 6.4). Tidak cukup = tidak menyerang.
        PlayerStamina stamina = PlayerStamina.Instance;
        if (stamina != null && !stamina.TryUse(stamina.AttackCost)) { return; }

        myAnimator.SetTrigger("Attack");
        MouseFollowWithOffset();
        weaponCollider.gameObject.SetActive(true);
        weaponCollider.GetComponent<DamageSource>().BeginSwing();

        slashAnim = Instantiate(slashAnimPrefab, slashAnimSpawnPoint.position, Quaternion.identity);
        slashAnim.transform.parent = this.transform.parent;

        if (slashAnim != null && playerController != null) {
            SpriteRenderer sr = slashAnim.GetComponent<SpriteRenderer>();
            if (sr != null) {
                sr.flipX = playerController.FacingLeft;
            }
        }
    }

    public void DoneAttackingAnimEvent() {
        weaponCollider.gameObject.SetActive(false);
    }

    public void SwingUpFlipAnim() {
        if (slashAnim == null) return;

        slashAnim.gameObject.transform.rotation = Quaternion.Euler(-180, 0, 0);

        SpriteRenderer sr = slashAnim.GetComponent<SpriteRenderer>();
        if (sr != null && playerController != null) {
            sr.flipX = playerController.FacingLeft;
        }
    }

    public void SwingDownFlipAnim() {
        if (slashAnim == null) return;

        slashAnim.gameObject.transform.rotation = Quaternion.Euler(0, 0, 0);

        SpriteRenderer sr = slashAnim.GetComponent<SpriteRenderer>();
        if (sr != null && playerController != null) {
            sr.flipX = playerController.FacingLeft;
        }
    }

    private void MouseFollowWithOffset() {
        if (Camera.main == null || playerController == null || activeWeapon == null) return;

        Vector3 mousePos = Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : Vector3.zero;
        Vector3 playerScreenPoint = Camera.main.WorldToScreenPoint(playerController.transform.position);

        FaceLeft(mousePos.x < playerScreenPoint.x);
    }

    public void FaceLeft(bool left) {
        var rotation = Quaternion.Euler(0, left ? -180 : 0, 0);
        activeWeapon.transform.rotation = rotation;
        weaponCollider.rotation = rotation;
    }
}
