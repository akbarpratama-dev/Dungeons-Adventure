using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Kotak dialog Ki Lintang di luar menu: potret, nama, teks yang diketik, panel pilihan dengan kursor.
public class KiDialogueBox : MonoBehaviour
{
    [SerializeField] private UIFade fade;
    [SerializeField] private TypewriterText body;
    [SerializeField] private RectTransform continueIcon;
    [SerializeField] private float continueBaseY = 6f;

    [Header("Pilihan")]
    [SerializeField] private UIFade choicesFade;
    [SerializeField] private Button[] choiceButtons;
    [SerializeField] private Text[] choiceLabels;
    [SerializeField] private Image[] choiceHighlights;
    [SerializeField] private RectTransform choiceCursor;
    [SerializeField] private Color labelColor = new Color32(58, 41, 37, 255);
    [SerializeField] private Color labelSelectedColor = new Color32(26, 18, 16, 255);

    private Vector2 choiceTextSize;
    private Vector2 bodyPosition;
    private bool cinematicLayout;
    private bool cinematicSpeaker = true;
    private Vector2 panelSize;
    private Vector2 optionsSize;
    private Action<int> onPick;
    private int visibleChoices;
    private float continueBlink;

    public bool IsTyping => body.IsTyping;
    public bool ChoicesOpen => choicesFade != null && choicesFade.Visible;

    private void Awake() {
        panelSize = ((RectTransform)transform).sizeDelta;
        optionsSize = ((RectTransform)choicesFade.transform).sizeDelta;
        var bodyRect = (RectTransform)body.transform;
        choiceTextSize = bodyRect.sizeDelta;
        bodyPosition = bodyRect.anchoredPosition;
        for (int i = 0; i < choiceButtons.Length; i++) {
            int index = i;
            choiceButtons[i].onClick.AddListener(() => Pick(index));
        }
    }

    public void Open() {
        body.Clear();
        choicesFade.SetVisibleImmediate(false);
        if (continueIcon != null) { continueIcon.gameObject.SetActive(false); }
        fade.Show();
    }

    public void Close() {
        HideChoices();
        fade.Hide();
    }

    public void Say(string line, bool withChoices = false) {
        var panel = (RectTransform)transform;
        panel.sizeDelta = panelSize;
        ((RectTransform)choicesFade.transform).sizeDelta = optionsSize;
        var rect = (RectTransform)body.transform;
        // Narasi tanpa nama pembicara memakai ruang baris nama untuk teksnya.
        float top = cinematicSpeaker ? 60f : 32f;
        rect.anchoredPosition = cinematicLayout ? new Vector2(28f, -top) : bodyPosition;
        rect.sizeDelta = cinematicLayout
            ? new Vector2(panelSize.x - 56f, panel.sizeDelta.y - top - 19f)
            : choiceTextSize + (withChoices ? Vector2.zero : Vector2.right * ((RectTransform)choicesFade.transform).rect.width);
        body.Play(line);
    }

    public void SetCinematicLayout(bool enabled, bool withSpeaker = true) {
        cinematicLayout = enabled;
        cinematicSpeaker = withSpeaker;
        if (!enabled && !gameObject.activeInHierarchy)
            ((RectTransform)body.transform).anchoredPosition = bodyPosition;
    }

    public void CompleteLine() => body.Complete();

    public void ShowChoices(string[] labels, Action<int> pick) {
        onPick = pick;
        visibleChoices = Mathf.Min(labels.Length, choiceButtons.Length);
        var lastRow = (RectTransform)choiceButtons[visibleChoices - 1].transform;
        float height = -lastRow.anchoredPosition.y + lastRow.rect.height + 4;
        ((RectTransform)choicesFade.transform).sizeDelta = new Vector2(optionsSize.x, height);
        ((RectTransform)transform).sizeDelta = panelSize + Vector2.up * Mathf.Max(0, height - optionsSize.y);
        for (int i = 0; i < choiceButtons.Length; i++) {
            bool on = i < visibleChoices;
            choiceButtons[i].gameObject.SetActive(on);
            choiceButtons[i].interactable = on;
            if (on) { choiceLabels[i].text = labels[i]; }
        }
        RebuildNavigation();
        choicesFade.Show();
        StartCoroutine(SelectNextFrame(choiceButtons[0].gameObject));
    }

    public void HideChoices() {
        onPick = null;
        foreach (Button b in choiceButtons) { b.interactable = false; }
        if (choicesFade != null && choicesFade.Visible) { choicesFade.Hide(); }
    }

    // Tombol E memilih opsi yang sedang disorot (Enter/Space/klik ditangani EventSystem).
    public void SubmitSelected() {
        if (!ChoicesOpen || EventSystem.current == null) { return; }
        GameObject sel = EventSystem.current.currentSelectedGameObject;
        for (int i = 0; i < visibleChoices; i++) {
            if (choiceButtons[i].gameObject == sel) { Pick(i); return; }
        }
    }

    private void Pick(int index) {
        if (onPick == null) { return; }
        Action<int> cb = onPick;
        onPick = null;
        foreach (Button b in choiceButtons) { b.interactable = false; }
        cb(index);
    }

    private void RebuildNavigation() {
        for (int i = 0; i < visibleChoices; i++) {
            Navigation n = new Navigation { mode = Navigation.Mode.Explicit };
            n.selectOnUp = choiceButtons[(i - 1 + visibleChoices) % visibleChoices];
            n.selectOnDown = choiceButtons[(i + 1) % visibleChoices];
            choiceButtons[i].navigation = n;
        }
    }

    private IEnumerator SelectNextFrame(GameObject go) {
        yield return null;
        if (EventSystem.current != null && ChoicesOpen) { EventSystem.current.SetSelectedGameObject(go); }
    }

    private void Update() {
        // panah "lanjut" berkedip saat baris selesai diketik dan belum ada pilihan
        if (continueIcon != null) {
            bool show = fade.Visible && !body.IsTyping && !ChoicesOpen && body.FullText.Length > 0;
            if (continueIcon.gameObject.activeSelf != show) { continueIcon.gameObject.SetActive(show); }
            if (show) {
                continueBlink += Time.unscaledDeltaTime;
                continueIcon.anchoredPosition = new Vector2(continueIcon.anchoredPosition.x, Mathf.Round(Mathf.Sin(continueBlink * 6f) * 1.5f) + continueBaseY);
            }
        }

        if (!ChoicesOpen || EventSystem.current == null) { return; }
        GameObject sel = EventSystem.current.currentSelectedGameObject;
        for (int i = 0; i < visibleChoices; i++) {
            bool on = choiceButtons[i].gameObject == sel;
            choiceLabels[i].color = on ? labelSelectedColor : labelColor;
            if (choiceHighlights != null && i < choiceHighlights.Length && choiceHighlights[i] != null) {
                Color c = choiceHighlights[i].color;
                c.a = Mathf.MoveTowards(c.a, on ? 1f : 0f, Time.unscaledDeltaTime * 8f);
                choiceHighlights[i].color = c;
            }
            if (on && choiceCursor != null) {
                RectTransform target = (RectTransform)choiceButtons[i].transform;
                Vector2 want = new Vector2(choiceCursor.anchoredPosition.x, target.anchoredPosition.y);
                choiceCursor.anchoredPosition = Vector2.Lerp(choiceCursor.anchoredPosition, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 22f));
            }
        }
    }

}
