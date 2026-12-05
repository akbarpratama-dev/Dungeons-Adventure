using UnityEngine;
using UnityEngine.UI;

// Efek kena pukul: tepi layar berkedip merah tipis lalu cepat memudar.
// Hanya muncul saat Heart berkurang; di luar itu tidak terlihat sama sekali.
[RequireComponent(typeof(Image))]
public class DamageVignette : MonoBehaviour
{
    [SerializeField] private float peakAlpha = 0.75f;
    [SerializeField] private float fadeInDuration = 0.05f;
    [SerializeField] private float fadeOutDuration = 0.45f;

    private Image image;
    private PlayerHealth health;
    private int lastHealth = -1;
    private float timer = -1f;

    private void Awake() {
        image = GetComponent<Image>();
        image.raycastTarget = false;
        SetAlpha(0f);
    }

    private void Start() {
        health = PlayerHealth.Instance;
        if (health == null) { return; }
        health.OnHealthChanged += HandleHealthChanged;
        lastHealth = health.Current;
    }

    private void OnDestroy() {
        if (health != null) { health.OnHealthChanged -= HandleHealthChanged; }
    }

    private void HandleHealthChanged(int current, int max) {
        if (lastHealth >= 0 && current < lastHealth) { timer = 0f; }
        lastHealth = current;
    }

    private void Update() {
        if (timer < 0f) { return; }

        timer += Time.unscaledDeltaTime;
        float a;
        if (timer < fadeInDuration) {
            a = peakAlpha * (timer / fadeInDuration);
        } else {
            float k = Mathf.Clamp01((timer - fadeInDuration) / fadeOutDuration);
            a = peakAlpha * (1f - k) * (1f - k);
            if (k >= 1f) { timer = -1f; a = 0f; }
        }
        SetAlpha(a);
    }

    private void SetAlpha(float a) {
        Color c = image.color;
        c.a = a;
        image.color = c;
    }
}
