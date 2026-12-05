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

    private void Awake() {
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
        if (GameplayState.InputLocked) { return; }
        MouseFollowWithOffset();
    }

    private void Attack() {
        if (GameplayState.InputLocked) { return; }
        // Tebasan butuh Daya (GDD 6.4). Tidak cukup = tidak menyerang.
        PlayerStamina stamina = PlayerStamina.Instance;
        if (stamina != null && !stamina.TryUse(stamina.AttackCost)) { return; }

        myAnimator.SetTrigger("Attack");
        weaponCollider.gameObject.SetActive(true);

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

        if (mousePos.x < playerScreenPoint.x) {
            activeWeapon.transform.rotation = Quaternion.Euler(0, -180, 0);
            weaponCollider.transform.rotation = Quaternion.Euler(0, -180, 0);
        } else {
            activeWeapon.transform.rotation = Quaternion.Euler(0, 0, 0);
            weaponCollider.transform.rotation = Quaternion.Euler(0, 0, 0);
        }
    }
}
