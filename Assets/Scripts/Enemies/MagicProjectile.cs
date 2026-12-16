using UnityEngine;
using UnityEngine.Rendering.Universal;

// Peluru sihir lurus (tidak mengejar). Damage ke Arka hanya lewat PlayerHealth.TakeHit, sekali.
// Mengabaikan semua musuh (termasuk penembaknya) dan collider trigger. Hancur saat kena Arka,
// menabrak dinding/objek padat, atau habis umur. Saat Arka sedang kebal (dodge / jeda setelah kena),
// peluru menembus tanpa damage.
[RequireComponent(typeof(Rigidbody2D))]
public class MagicProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 7.5f;
    [SerializeField] private float lifetime = 3f;

    [SerializeField] private bool alignSpriteToVelocity;

    [Header("Glow")]
    [SerializeField] private SpriteRenderer halo;
    [SerializeField] private Light2D glowLight;
    [SerializeField] private Color glowColor = new Color(0.31f, 0.86f, 0.9f);
    [SerializeField] private float haloMinAlpha = 0.45f;
    [SerializeField] private float haloMaxAlpha = 0.8f;
    [SerializeField] private float lightMinIntensity = 0.9f;
    [SerializeField] private float lightMaxIntensity = 1.6f;
    [SerializeField] private float pulseSpeed = 18f;

    [Header("Efek pecah")]
    [SerializeField] private PickupBurst impactBurstPrefab;

    private Rigidbody2D rb;
    private float age;
    private bool done;
    private bool holdsDarkness;

    public float Speed => speed;
    public float Lifetime => lifetime;

    private void Awake() {
        rb = GetComponent<Rigidbody2D>();
    }

    // Dipanggil penembak tepat setelah Instantiate.
    public void Launch(Vector2 direction, GameObject owner, bool castsDarkness = false) {
        if (owner != null) {
            Collider2D mine = GetComponent<Collider2D>();
            foreach (Collider2D c in owner.GetComponentsInChildren<Collider2D>()) { Physics2D.IgnoreCollision(mine, c); }
        }
        if (alignSpriteToVelocity) {
            rb.rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }
        rb.linearVelocity = direction.normalized * speed;
        if (glowLight != null) { glowLight.color = glowColor; }
        if (castsDarkness) {
            holdsDarkness = true;
            MageDarkness.Begin(projectile: true);
            GetComponent<SpriteRenderer>().sortingOrder = MageDarkness.VeilOrder + 3;
            if (halo != null) { halo.sortingOrder = MageDarkness.VeilOrder + 2; }
        }
    }

    private void OnDisable() {
        if (!holdsDarkness) { return; }
        holdsDarkness = false;
        MageDarkness.End(projectile: true);
    }

    private void Update() {
        age += Time.deltaTime;
        if (age >= lifetime) { Impact(); return; }

        float wave = (Mathf.Sin(age * pulseSpeed) + 1f) * 0.5f;
        if (halo != null) {
            Color c = glowColor;
            c.a = Mathf.Lerp(haloMinAlpha, haloMaxAlpha, wave);
            halo.color = c;
        }
        if (glowLight != null) { glowLight.intensity = Mathf.Lerp(lightMinIntensity, lightMaxIntensity, wave); }
    }

    private void OnTriggerEnter2D(Collider2D other) {
        if (done || other.isTrigger) { return; }
        if (other.GetComponentInParent<EnemyHealth>() != null) { return; }

        PlayerHealth ph = other.GetComponentInParent<PlayerHealth>();
        if (ph != null) {
            int before = ph.Current;
            ph.TakeHit(transform);
            if (ph.Current < before) { Impact(); }
            return;
        }
        // Dinding / objek padat.
        Impact();
    }

    private void Impact() {
        if (done) { return; }
        done = true;
        if (impactBurstPrefab != null) {
            PickupBurst burst = Instantiate(impactBurstPrefab, transform.position, Quaternion.identity);
            burst.Play(glowColor);
        }
        Destroy(gameObject);
    }
}
