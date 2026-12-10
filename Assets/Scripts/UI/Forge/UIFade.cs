using System.Collections;
using UnityEngine;

// Muncul/hilang halus (fade + pop kecil) untuk panel UI. Jalan di unscaled time karena dialog dan
// menu Ki Lintang menghentikan waktu game.
[RequireComponent(typeof(CanvasGroup))]
public class UIFade : MonoBehaviour
{
    [SerializeField] private float showDuration = 0.18f;
    [SerializeField] private float hideDuration = 0.14f;
    [Tooltip("Skala awal saat muncul. 1 = tanpa pop.")]
    [SerializeField] private float popScale = 0.95f;
    [SerializeField] private Vector2 slideFrom = Vector2.zero;
    [SerializeField] private RectTransform popTarget;
    [SerializeField] private bool deactivateWhenHidden = true;

    private CanvasGroup group;
    private Coroutine routine;
    private Vector2 basePos;
    private bool baseCaptured;

    public bool Visible { get; private set; }
    public bool Animating => routine != null;

    private CanvasGroup Group {
        get {
            if (group == null) { group = GetComponent<CanvasGroup>(); }
            return group;
        }
    }

    private RectTransform Target => popTarget != null ? popTarget : transform as RectTransform;

    private void CaptureBase() {
        if (baseCaptured || Target == null) { return; }
        basePos = Target.anchoredPosition;
        baseCaptured = true;
    }

    public void Show() {
        CaptureBase();
        Visible = true;
        gameObject.SetActive(true);
        Group.interactable = true;
        Group.blocksRaycasts = true;
        Run(1f);
    }

    public void Hide() {
        CaptureBase();
        Visible = false;
        Group.interactable = false;
        Group.blocksRaycasts = false;
        if (!gameObject.activeInHierarchy) { return; }
        Run(0f);
    }

    public void SetVisibleImmediate(bool visible) {
        CaptureBase();
        if (routine != null) { StopCoroutine(routine); routine = null; }
        Visible = visible;
        Group.alpha = visible ? 1f : 0f;
        Group.interactable = visible;
        Group.blocksRaycasts = visible;
        if (Target != null) {
            Target.localScale = Vector3.one;
            Target.anchoredPosition = basePos;
        }
        if (deactivateWhenHidden) { gameObject.SetActive(visible); }
    }

    private void Run(float target) {
        if (routine != null) { StopCoroutine(routine); }
        routine = StartCoroutine(Animate(target));
    }

    private IEnumerator Animate(float target) {
        float start = Group.alpha;
        float duration = target > 0f ? showDuration : hideDuration;
        float t = 0f;
        while (t < duration) {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            float e = target > 0f ? 1f - (1f - k) * (1f - k) * (1f - k) : k * k;   // ease out / ease in
            float a = Mathf.Lerp(start, target, target > 0f ? e : k);
            Group.alpha = a;
            if (Target != null) {
                float vis = target > 0f ? e : 1f - e;
                float s = Mathf.Lerp(popScale, 1f, vis);
                Target.localScale = new Vector3(s, s, 1f);
                Target.anchoredPosition = basePos + slideFrom * (1f - vis);
            }
            yield return null;
        }
        Group.alpha = target;
        if (Target != null) {
            Target.localScale = Vector3.one;
            Target.anchoredPosition = basePos;
        }
        routine = null;
        if (target <= 0f && deactivateWhenHidden) { gameObject.SetActive(false); }
    }
}
