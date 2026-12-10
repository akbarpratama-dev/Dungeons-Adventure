using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Latar blur untuk menu Meja Tempa: mengambil gambar layar sekali (game sedang berhenti), mengecilkan,
// lalu blur kotak dua arah. Hasilnya ditampilkan di belakang menu, sedikit digelapkan.
[RequireComponent(typeof(RawImage))]
public class ScreenBlurBackdrop : MonoBehaviour
{
    [Tooltip("Gambar layar dikecilkan sekian kali sebelum diblur.")]
    [SerializeField] private int downsample = 4;
    [SerializeField] private int blurRadius = 3;
    [SerializeField] private int blurPasses = 2;
    [SerializeField] private Color tint = new Color(0.62f, 0.56f, 0.54f, 1f);

    private RawImage image;
    private Texture2D blurred;

    private void Awake() {
        image = GetComponent<RawImage>();
        image.color = tint;
    }

    private void OnDestroy() {
        if (blurred != null) { Destroy(blurred); }
    }

    // Panggil saat belum ada UI lain di layar (dialog sudah tertutup).
    public IEnumerator Capture() {
        if (image == null) { image = GetComponent<RawImage>(); }
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        int w = Mathf.Max(16, shot.width / Mathf.Max(1, downsample));
        int h = Mathf.Max(16, shot.height / Mathf.Max(1, downsample));

        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
        shot.filterMode = FilterMode.Bilinear;
        Graphics.Blit(shot, rt);
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        if (blurred == null || blurred.width != w || blurred.height != h) {
            if (blurred != null) { Destroy(blurred); }
            blurred = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        }
        blurred.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        Destroy(shot);

        Color32[] px = blurred.GetPixels32();
        Color32[] tmp = new Color32[px.Length];
        for (int p = 0; p < blurPasses; p++) {
            BoxBlur(px, tmp, w, h, blurRadius, true);
            BoxBlur(tmp, px, w, h, blurRadius, false);
        }
        blurred.SetPixels32(px);
        blurred.Apply(false);
        image.texture = blurred;
        image.color = tint;
    }

    private static void BoxBlur(Color32[] src, Color32[] dst, int w, int h, int r, bool horizontal) {
        int len = horizontal ? w : h;
        int lines = horizontal ? h : w;
        float inv = 1f / (r * 2 + 1);
        for (int line = 0; line < lines; line++) {
            int sr = 0, sg = 0, sb = 0;
            for (int k = -r; k <= r; k++) {
                Color32 c = src[Index(Mathf.Clamp(k, 0, len - 1), line, w, horizontal)];
                sr += c.r; sg += c.g; sb += c.b;
            }
            for (int i = 0; i < len; i++) {
                dst[Index(i, line, w, horizontal)] = new Color32((byte)(sr * inv), (byte)(sg * inv), (byte)(sb * inv), 255);
                Color32 add = src[Index(Mathf.Min(i + r + 1, len - 1), line, w, horizontal)];
                Color32 sub = src[Index(Mathf.Max(i - r, 0), line, w, horizontal)];
                sr += add.r - sub.r; sg += add.g - sub.g; sb += add.b - sub.b;
            }
        }
    }

    private static int Index(int i, int line, int w, bool horizontal) => horizontal ? line * w + i : i * w + line;
}
