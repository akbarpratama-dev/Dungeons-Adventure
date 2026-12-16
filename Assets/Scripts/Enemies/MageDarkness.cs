using UnityEngine;

// Setiap cast atau bolt memiliki satu sumber. Cahaya pulih setelah sumber terakhir selesai.
public sealed class MageDarkness : MonoBehaviour
{
    public const int VeilOrder = 1000;
    private static Sprite pixel;
    private static MageDarkness veil;
    private const float MaskSize = 64f;
    private const float ClearRadius = 2.65f;
    private const float DarkRadius = 7f;
    private SpriteRenderer image;
    private Camera view;
    private const float CastOpacity = 0.72f;
    private const float FlightOpacity = 0.48f;
    private int castSources;
    private int projectileSources;

    public static Sprite Pixel {
        get {
            if (pixel == null) {
                Texture2D texture = Texture2D.whiteTexture;
                pixel = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f), texture.width);
            }
            return pixel;
        }
    }

    public static void Begin(bool projectile = false) {
        if (veil == null) {
            Camera camera = Camera.main;
            if (camera == null) { return; }
            var layer = new GameObject("Mage Darkness");
            layer.transform.SetParent(camera.transform, false);
            layer.transform.localPosition = Vector3.forward;
            veil = layer.AddComponent<MageDarkness>();
            veil.view = camera;
            veil.image = layer.AddComponent<SpriteRenderer>();
            veil.image.sprite = CreateVisionMask();
            veil.image.sortingOrder = VeilOrder;
            veil.image.color = Color.clear;
        }
        if (projectile) { veil.projectileSources++; }
        else { veil.castSources++; }
        veil.gameObject.SetActive(true);
    }

    public static void End(bool projectile = false) {
        if (veil == null) { return; }
        if (projectile) { veil.projectileSources = Mathf.Max(0, veil.projectileSources - 1); }
        else { veil.castSources = Mathf.Max(0, veil.castSources - 1); }
    }

    private static Sprite CreateVisionMask() {
        const int resolution = 256;
        var texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false) {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[resolution * resolution];
        for (int y = 0; y < resolution; y++) {
            for (int x = 0; x < resolution; x++) {
                Vector2 offset = new Vector2(x + 0.5f, y + 0.5f) / resolution - Vector2.one * 0.5f;
                float darkness = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClearRadius, DarkRadius, offset.magnitude * MaskSize));
                pixels[y * resolution + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(darkness * 255));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, resolution, resolution), Vector2.one * 0.5f,
            resolution, 0, SpriteMeshType.FullRect);
    }

    private void OnDestroy() {
        if (image != null && image.sprite != null) {
            Destroy(image.sprite.texture);
            Destroy(image.sprite);
        }
    }

    private void LateUpdate() {
        Vector3 focus = PlayerHealth.Instance ? PlayerHealth.Instance.transform.position : view.transform.position;
        Vector3 cameraPosition = view.transform.position;
        transform.position = new Vector3(focus.x, focus.y, cameraPosition.z + 1f);
        transform.localScale = new Vector3(MaskSize, MaskSize, 1f);
        Color color = new Color(0.015f, 0.025f, 0.055f);
        float targetOpacity = projectileSources > 0 ? FlightOpacity : castSources > 0 ? CastOpacity : 0f;
        color.a = Mathf.MoveTowards(image.color.a, targetOpacity, Time.deltaTime * 3.5f);
        image.color = color;
        if (targetOpacity == 0f && color.a == 0f) { gameObject.SetActive(false); }
    }
}
