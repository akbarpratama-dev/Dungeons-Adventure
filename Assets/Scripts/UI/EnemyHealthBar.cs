using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(EnemyHealth))]
[DisallowMultipleComponent]
public class EnemyHealthBar : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float width = 1.25f;
    [SerializeField, Min(0.05f)] private float height = 0.17f;
    [SerializeField, Min(0f)] private float headClearance = 0.32f;
    [SerializeField, Min(0.1f)] private float showDuration = 2.5f;
    [SerializeField, Min(0.01f)] private float fillSpeed = 5f;
    [SerializeField, Min(0f)] private float damageTrailDelay = 0.18f;
    [SerializeField, Min(0.01f)] private float damageTrailSpeed = 1.6f;
    [SerializeField] private Color frameColor = new Color32(24, 20, 27, 255);
    [SerializeField] private Color backgroundColor = new Color32(60, 37, 47, 255);
    [SerializeField] private Color healthColor = new Color32(185, 68, 76, 255);
    [SerializeField] private Color damageColor = new Color32(206, 155, 94, 255);

    private EnemyHealth health;
    private Collider2D body;
    private RectTransform bar;
    private RectTransform fill;
    private RectTransform damageTrail;
    private float shownUntil;
    private float trailUntil;
    private float target = 1f;
    private float shownHealth = 1f;
    private float shownTrail = 1f;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        body = GetComponent<Collider2D>();
    }

    private void OnEnable() => health.OnHealthChanged += UpdateHealth;

    private void OnDisable()
    {
        health.OnHealthChanged -= UpdateHealth;
        if (bar != null) bar.gameObject.SetActive(false);
    }

    private void UpdateHealth(int current, int maximum)
    {
        if (current <= 0)
        {
            if (bar != null) bar.gameObject.SetActive(false);
            return;
        }

        if (bar == null) CreateBar();
        if (!bar.gameObject.activeSelf)
        {
            shownHealth = target;
            shownTrail = target;
            bar.gameObject.SetActive(true);
        }

        target = Mathf.Clamp01((float)current / maximum);
        shownUntil = Time.time + showDuration;
        trailUntil = Time.time + damageTrailDelay;
        UpdatePosition();
    }

    private void LateUpdate()
    {
        if (bar == null || !bar.gameObject.activeSelf) return;

        if (Time.time >= shownUntil)
        {
            bar.gameObject.SetActive(false);
            return;
        }

        shownHealth = Mathf.MoveTowards(shownHealth, target, fillSpeed * Time.deltaTime);
        if (Time.time >= trailUntil)
            shownTrail = Mathf.MoveTowards(shownTrail, target, damageTrailSpeed * Time.deltaTime);

        fill.anchorMax = new Vector2(shownHealth, 1f);
        damageTrail.anchorMax = new Vector2(shownTrail, 1f);
        UpdatePosition();
    }

    private void UpdatePosition()
    {
        Vector3 origin = transform.position;
        origin.y = (body != null ? body.bounds.max.y : origin.y) + headClearance;
        bar.SetPositionAndRotation(origin, Quaternion.identity);
        Vector3 scale = transform.lossyScale;
        if (scale.x != 0f && scale.y != 0f)
            bar.localScale = new Vector3(0.01f / scale.x, 0.01f / scale.y, 0.01f);
    }

    private void CreateBar()
    {
        var root = new GameObject("Enemy HP", typeof(RectTransform), typeof(Canvas));
        bar = (RectTransform)root.transform;
        bar.SetParent(transform, false);
        bar.sizeDelta = new Vector2(width, height) * 100f;

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 20;

        var frame = CreateLayer("Frame", frameColor, bar);
        var inner = CreateLayer("Background", backgroundColor, frame);
        inner.offsetMin = Vector2.one * 3f;
        inner.offsetMax = -inner.offsetMin;
        damageTrail = CreateLayer("Damage trail", damageColor, inner);
        fill = CreateLayer("Health", healthColor, inner);
    }

    private static RectTransform CreateLayer(string layerName, Color color, RectTransform parent)
    {
        var layer = new GameObject(layerName, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)layer.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = layer.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }
}
