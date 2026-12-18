using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum GuideIcon { E, Talk, Shop, Locked, Open, Key, Enter, Exit, Saved }

[DefaultExecutionOrder(900)]
public sealed class InteractionGuide : MonoBehaviour
{
    static InteractionGuide current;
    Canvas canvas;
    CanvasGroup group;
    RawImage icon;
    Text button;
    Text label;
    int frame = -1;
    float best;
    Vector3 point;
    GuideIcon symbol;
    System.Action action;
    string caption;
    Component target, shown;

    public void Init(Text template) {
        current = this;
        canvas = GetComponentInParent<Canvas>();
        group = new GameObject("Interaction guide", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
        group.transform.SetParent(canvas.transform, false);
        group.alpha = 0;
        group.blocksRaycasts = false;
        var atlas = Resources.Load<Texture2D>("InteractionIcons");
        RawImage Make(string title) {
            var image = new GameObject(title, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(group.transform, false);
            image.texture = atlas;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = Vector2.one * 12;
            return image;
        }
        icon = Make("Icon");
        label = Instantiate(template, group.transform, false);
        label.name = "Action";
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = Vector2.one * .5f;
        label.alignment = TextAnchor.MiddleCenter;
        label.fontSize = 8;
        label.canvasRenderer.SetAlpha(1);
        button = Instantiate(label, group.transform, false);
        button.name = "E";
        button.text = "E";
        button.canvasRenderer.SetAlpha(1);
    }

    public static void Offer(Component source, float distance, Vector3 anchor, GuideIcon glyph,
                             System.Action use = null, string text = "") {
        var g = current;
        if (!g || (g.frame == Time.frameCount && distance >= g.best)) return;
        g.frame = Time.frameCount;
        g.target = source;
        g.best = distance;
        g.point = anchor;
        g.symbol = glyph;
        g.action = use;
        g.caption = text;
    }

    static Rect Cell(GuideIcon glyph) {
        int i = (int)glyph;
        return new Rect(i % 3 / 3f, (2 - i / 3) / 3f, 1f/3, 1f/3);
    }

    void LateUpdate() {
        if (!group) return;
        if (GameplayState.InputLocked || Time.timeScale <= 0 || !PlayerHealth.Instance || PlayerHealth.Instance.IsDead) {
            group.alpha = 0;
            return;
        }
        bool near = frame == Time.frameCount && target && target.gameObject.activeInHierarchy;
        if (near && shown != target) {
            group.alpha = 0;
            shown = target;
        }
        group.alpha = Mathf.MoveTowards(group.alpha, near ? 1 : 0, Time.deltaTime / (near ? .15f : .2f));
        if (group.alpha <= 0) return;
        if (near) {
            button.enabled = action != null;
            icon.enabled = symbol != GuideIcon.E;
            icon.uvRect = Cell(symbol);
            label.enabled = caption.Length > 0;
            label.text = caption;
            label.color = symbol == GuideIcon.Saved ? new Color32(115,246,255,255) : new Color32(255,226,164,255);
            float width = label.enabled ? Mathf.Ceil(label.preferredWidth) + 3 : 0;
            float x = -width/2;
            button.rectTransform.anchoredPosition = Vector2.right * (icon.enabled ? -7 : x);
            icon.rectTransform.anchoredPosition = Vector2.right * (button.enabled ? 5 : x);
            label.rectTransform.anchoredPosition = Vector2.right * (button.enabled ? 5 : 7);
        }
        var screen = Camera.main.WorldToScreenPoint(point);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, screen,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var local);
        group.transform.localPosition = new Vector3(Mathf.Round(local.x), Mathf.Round(local.y) + (near && action != null && caption.Length > 0 ? Mathf.Round(Mathf.Sin(Time.time*4)) : 0));
        if (near && action != null && (Keyboard.current?.eKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonNorth.wasPressedThisFrame == true)) {
            action();
            group.alpha = 0;
        }
    }

    void OnDestroy() {
        if (current == this) current = null;
        if (group) Destroy(group.gameObject);
    }
}
