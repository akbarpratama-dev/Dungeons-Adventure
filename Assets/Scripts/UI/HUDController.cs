using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// HUD kiri atas (GDD 10.1): ikon Heart, bar Daya di bawahnya.
public class HUDController : MonoBehaviour
{
    [Header("Heart")]
    [SerializeField] private RectTransform heartContainer;
    [SerializeField] private Sprite heartFull;
    [SerializeField] private Sprite heartEmpty;
    [SerializeField] private float heartSize = 16f;
    [SerializeField] private float heartSpacing = 2f;

    [Header("Daya")]
    [SerializeField] private Image dayaFill;
    [SerializeField] private Image dayaBar;
    [SerializeField, Min(.01f)] private float dayaShakeDuration = .28f;
    [SerializeField, Min(0f)] private float dayaShakeDistance = 4f;
    [SerializeField] private Color dayaWarningColor = new Color(1f, .45f, .35f);
    [SerializeField] private float dayaLerpSpeed = 12f;

    private readonly List<Image> hearts = new List<Image>();
    private float dayaTarget = 1f;
    private PlayerHealth health;
    private PlayerStamina stamina;
    private float dayaShakeRemaining;
    private Vector2 dayaBarRestPosition;
    private Color dayaBarRestColor;

    private void Start() {
        health = PlayerHealth.Instance;
        stamina = PlayerStamina.Instance;

        if (health != null) {
            health.OnHealthChanged += UpdateHearts;
            UpdateHearts(health.Current, health.Max);
        }
        if (stamina != null) {
            stamina.OnStaminaChanged += UpdateDaya;
            stamina.OnInsufficientStamina += ShakeDaya;
            UpdateDaya(stamina.Current, stamina.Max);
            dayaFill.fillAmount = dayaTarget;
        }
    }

    private void OnDestroy() {
        if (health != null) { health.OnHealthChanged -= UpdateHearts; }
        if (stamina != null) {
            stamina.OnStaminaChanged -= UpdateDaya;
            stamina.OnInsufficientStamina -= ShakeDaya;
        }
    }

    private void Update() {
        if (dayaFill == null) { return; }
        dayaFill.fillAmount = Mathf.MoveTowards(dayaFill.fillAmount, dayaTarget, dayaLerpSpeed * Time.unscaledDeltaTime);

        if (dayaShakeRemaining <= 0f) { return; }
        dayaShakeRemaining = Mathf.Max(0f, dayaShakeRemaining - Time.unscaledDeltaTime);
        float strength = dayaShakeRemaining / dayaShakeDuration;
        float offset = Mathf.Sin((1f - strength) * Mathf.PI * 6f) * dayaShakeDistance * strength;
        dayaBar.rectTransform.anchoredPosition = dayaBarRestPosition + Vector2.right * Mathf.Round(offset);
        dayaBar.color = Color.Lerp(dayaBarRestColor, dayaWarningColor, strength);
    }

    private void ShakeDaya() {
        if (!isActiveAndEnabled || dayaBar == null) { return; }
        if (dayaShakeRemaining <= 0f) {
            dayaBarRestPosition = dayaBar.rectTransform.anchoredPosition;
            dayaBarRestColor = dayaBar.color;
        }
        dayaShakeRemaining = dayaShakeDuration;
    }

    private void OnDisable() {
        if (dayaShakeRemaining <= 0f || dayaBar == null) { return; }
        dayaBar.rectTransform.anchoredPosition = dayaBarRestPosition;
        dayaBar.color = dayaBarRestColor;
        dayaShakeRemaining = 0f;
    }

    private void UpdateHearts(int current, int max) {
        while (hearts.Count < max) {
            GameObject go = new GameObject("Heart " + hearts.Count, typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(heartContainer, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(heartSize, heartSize);
            rt.anchoredPosition = new Vector2(hearts.Count * (heartSize + heartSpacing), 0f);
            hearts.Add(go.GetComponent<Image>());
        }
        for (int i = 0; i < hearts.Count; i++) {
            hearts[i].gameObject.SetActive(i < max);
            hearts[i].sprite = i < current ? heartFull : heartEmpty;
        }
    }

    private void UpdateDaya(float current, float max) {
        dayaTarget = max > 0f ? current / max : 0f;
    }
}
