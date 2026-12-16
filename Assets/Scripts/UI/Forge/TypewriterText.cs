using UnityEngine;
using UnityEngine.UI;

// Teks muncul huruf demi huruf seperti sedang diketik. Huruf yang belum muncul tetap ada tapi
// transparan, jadi baris tidak melompat saat kata panjang turun ke baris berikutnya.
[RequireComponent(typeof(Text))]
public class TypewriterText : MonoBehaviour
{
    [SerializeField] private float charsPerSecond = 24f;
    [Tooltip("Jeda tambahan setelah tanda baca, supaya terasa seperti orang bicara.")]
    [SerializeField] private float commaPause = 0.08f;
    [SerializeField] private float sentencePause = 0.22f;

    private Text text;
    private string full = "";
    private int shown;
    private float timer;
    private bool typing;

    public bool IsTyping => typing;
    public string FullText => full;

    private Text Label {
        get {
            if (text == null) { text = GetComponent<Text>(); text.supportRichText = true; }
            return text;
        }
    }

    public void Play(string line) {
        full = line ?? "";
        shown = 0;
        timer = 0f;
        typing = full.Length > 0;
        Render();
    }

    public void SetInstant(string line) {
        full = line ?? "";
        shown = full.Length;
        typing = false;
        Render();
    }

    public void Complete() {
        if (!typing) { return; }
        shown = full.Length;
        typing = false;
        Render();
    }

    public void Clear() => SetInstant("");

    private void Update() {
        if (!typing) { return; }
        timer -= Time.unscaledDeltaTime;
        while (typing && timer <= 0f) {
            shown++;
            char c = full[shown - 1];
            timer += 1f / Mathf.Max(1f, charsPerSecond * .75f);
            if (c == ',' || c == ';') { timer += commaPause; }
            else if (c == '.' || c == '?' || c == '!' || c == '…' || c == '\n') {
                // titik di tengah "..." tidak dijeda tiga kali
                bool more = shown < full.Length && full[shown] == '.';
                if (!more) { timer += sentencePause; }
            }
            if (shown >= full.Length) { typing = false; }
        }
        Render();
    }

    private void Render() {
        if (shown >= full.Length) { Label.text = full; return; }
        Label.text = full.Substring(0, shown) + "<color=#00000000>" + full.Substring(shown) + "</color>";
    }
}
