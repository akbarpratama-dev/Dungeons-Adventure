using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Panel menu bersama untuk Pause dan Game Over: muncul/hilang dengan fade + pop kecil,
// jalan di unscaled time karena Time.timeScale = 0 saat panel terbuka.
[RequireComponent(typeof(CanvasGroup))]
public class MenuPanel : MonoBehaviour
{
    [SerializeField] private RectTransform window;
    [SerializeField] private Selectable firstSelected;
    [SerializeField] private float fadeDuration = 0.18f;
    [SerializeField] private float popStartScale = 0.92f;

    private CanvasGroup group;
    private Coroutine routine;

    public bool IsOpen { get; private set; }

    private void Awake() {
        group = GetComponent<CanvasGroup>();
        if (!IsOpen) { HideImmediate(); }
    }

    public void Show() {
        IsOpen = true;
        gameObject.SetActive(true);
        group.interactable = true;
        group.blocksRaycasts = true;
        Restart(Fade(1f));
        if (firstSelected != null && EventSystem.current != null) {
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }
    }

    public void Hide() {
        IsOpen = false;
        if (!gameObject.activeInHierarchy) { return; }
        group.interactable = false;
        group.blocksRaycasts = false;
        Restart(Fade(0f));
    }

    public void HideImmediate() {
        if (group == null) { group = GetComponent<CanvasGroup>(); }
        IsOpen = false;
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        gameObject.SetActive(false);
    }

    private void Restart(IEnumerator next) {
        if (routine != null) { StopCoroutine(routine); }
        routine = StartCoroutine(next);
    }

    private IEnumerator Fade(float target) {
        float start = group.alpha;
        float t = 0f;
        while (t < fadeDuration) {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / fadeDuration);
            group.alpha = Mathf.Lerp(start, target, k);
            if (window != null) {
                float s = target > 0f
                    ? Mathf.Lerp(popStartScale, 1f, 1f - (1f - k) * (1f - k))
                    : Mathf.Lerp(1f, popStartScale, k);
                window.localScale = new Vector3(s, s, 1f);
            }
            yield return null;
        }
        group.alpha = target;
        if (window != null) { window.localScale = Vector3.one; }
        if (target <= 0f) { gameObject.SetActive(false); }
        routine = null;
    }
}
