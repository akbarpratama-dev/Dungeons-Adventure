using UnityEngine;
using UnityEngine.UI;

public sealed class OrcPresentation : MonoBehaviour
{
    [SerializeField] GameObject hud;
    [SerializeField] Image fill;
    [SerializeField] LineRenderer marker;
    [SerializeField] SpriteRenderer actor;
    [SerializeField] float pulseSpeed = 7f;
    [SerializeField] Color warningFillColor = new Color(1f, 0.025f, 0.035f, 0.55f);
    [SerializeField] Color warningEdgeColor = new Color(1f, 0.15f, 0.12f, 0.95f);

    [Header("Attack camera shake")]
    [SerializeField, Min(0f)] float landingShakeAmplitude = .22f;
    [SerializeField, Min(0f)] float landingShakeDuration = .32f;
    [SerializeField, Min(0f)] float rockShakeAmplitude = .11f;
    [SerializeField, Min(0f)] float rockShakeDuration = .18f;
    [SerializeField, Min(0f)] float chargeStepShakeAmplitude = .10f;
    [SerializeField, Min(0f)] float chargeStepShakeDuration = .10f;
    [SerializeField, Min(0f)] float earthImpactShakeAmplitude = .18f;
    [SerializeField, Min(0f)] float earthImpactShakeDuration = .27f;

    ScreenPixelCameraFollow cameraFollow;
    Mesh warningMesh;
    MeshRenderer warningRenderer;
    bool lockedMarker;
    float defaultMarkerWidth;

    void Awake() => defaultMarkerWidth = marker.widthMultiplier;

    public void SetHealth(float ratio) => fill.rectTransform.localScale = new Vector3(Mathf.Clamp01(ratio),1,1);
    public void Show() { if (!hud.activeSelf) hud.SetActive(true); }
    public void Hide() {
        if (hud.activeSelf) hud.SetActive(false);
        ClearMarker();
    }

    public void ShakeLanding() => ShakeCamera(landingShakeAmplitude, landingShakeDuration);
    public void ShakeRockImpact() => ShakeCamera(rockShakeAmplitude, rockShakeDuration);
    public void ShakeChargeStep() => ShakeCamera(chargeStepShakeAmplitude, chargeStepShakeDuration);
    public void ShakeEarthImpact() => ShakeCamera(earthImpactShakeAmplitude, earthImpactShakeDuration);

    void ShakeCamera(float amplitude, float duration) {
        if (!cameraFollow) cameraFollow = FindAnyObjectByType<ScreenPixelCameraFollow>();
        if (cameraFollow) cameraFollow.Shake(amplitude, duration);
    }

    public void SetBloodrageHealthColor() => fill.color = new Color32(245, 68, 30, 255);

    void LateUpdate() {
        if (!hud.activeSelf) return;
        // Keep Arka readable under the oversized silhouette, even directly behind the Orc.
        var player = PlayerHealth.Instance;
        if (player) {
            Vector3 offset = player.transform.position-transform.position;
            bool overlap = Mathf.Abs(offset.x) < 3.1f && offset.y > -2f && offset.y < 4.75f;
            actor.sortingOrder = overlap ? -1 : 2;
        }
        if (lockedMarker && marker.enabled) {
            float pulseWidth = 1.65f + .3f * Mathf.Sin(Time.time * pulseSpeed * 2f);
            marker.widthMultiplier = defaultMarkerWidth * pulseWidth;
        }
    }

    public void ClearMarker() {
        marker.enabled = false;
        lockedMarker = false;
        marker.widthMultiplier = defaultMarkerWidth;
        if (warningRenderer != null) warningRenderer.enabled = false;
    }

    public void Lane(Vector2 from, Vector2 to, float radius) {
        Vector2 side = Vector2.Perpendicular((to - from).normalized) * radius;
        DrawWarning(new Vector3[] {from + side, to + side, to - side, from - side});
    }

    public void Circle(Vector2 center, float radius, bool locked = false) {
        const int segments = 40;
        var outline = new Vector3[segments];
        for (int i = 0; i < segments; i++) {
            float angle = i * Mathf.PI * 2f / segments;
            outline[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        DrawWarning(outline);
        lockedMarker = locked;
        if (locked) marker.startColor = marker.endColor = new Color(1f, .44f, .32f);
    }

    public void Lanes(Vector2 from, Vector2[] ends, float halfWidth) {
        var outline = new Vector3[ends.Length * 4];
        for (int i = 0; i < ends.Length; i++) {
            Vector2 side = Vector2.Perpendicular((ends[i] - from).normalized) * halfWidth;
            outline[i * 4] = from + side;
            outline[i * 4 + 1] = ends[i] + side;
            outline[i * 4 + 2] = ends[i] - side;
            outline[i * 4 + 3] = from - side;
        }
        DrawWarning(outline, true);
    }

    public void Arc(Vector2 center, Vector2 direction, float radius, float angle) {
        const int segments = 48;
        var outline = new Vector3[segments + 2];
        outline[0] = center;
        for (int i = 0; i <= segments; i++) {
            float degrees = angle * (i / (float)segments - .5f);
            outline[i + 1] = (Vector3)center + Quaternion.Euler(0, 0, degrees) * (direction * radius);
        }
        DrawWarning(outline);
    }

    void DrawWarning(Vector3[] outline, bool separateLanes = false) {
        if (warningMesh == null) {
            var area = new GameObject("Attack area fill");
            area.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            warningMesh = new Mesh {name = "Orc attack telegraph"};
            area.AddComponent<MeshFilter>().sharedMesh = warningMesh;
            warningRenderer = area.AddComponent<MeshRenderer>();
            warningRenderer.sharedMaterial = marker.sharedMaterial;
            warningRenderer.sortingLayerID = marker.sortingLayerID;
            warningRenderer.sortingOrder = -4;
        }

        var vertices = new Vector3[outline.Length];
        var colors = new Color[outline.Length];
        int triangleCount = separateLanes ? outline.Length / 2 : outline.Length - 2;
        var triangles = new int[triangleCount * 3];
        for (int i = 0; i < outline.Length; i++) {
            vertices[i] = warningRenderer.transform.InverseTransformPoint(outline[i]);
            colors[i] = warningFillColor;
        }
        for (int i = 0; i < triangleCount; i++) {
            int anchor = separateLanes ? i / 2 * 4 : 0;
            int first = separateLanes ? anchor + i % 2 + 1 : i + 1;
            int second = first + 1;
            bool clockwise = Vector3.Cross(vertices[first] - vertices[anchor], vertices[second] - vertices[anchor]).z < 0f;
            triangles[3 * i] = anchor;
            triangles[3 * i + 1] = clockwise ? first : second;
            triangles[3 * i + 2] = clockwise ? second : first;
        }
        warningMesh.Clear();
        warningMesh.vertices = vertices;
        warningMesh.colors = colors;
        warningMesh.uv = new Vector2[vertices.Length];
        warningMesh.triangles = triangles;
        warningRenderer.enabled = true;

        marker.positionCount = outline.Length;
        marker.SetPositions(outline);
        marker.startColor = warningEdgeColor;
        marker.endColor = warningEdgeColor;
        marker.sortingOrder = -3;
        marker.enabled = !separateLanes;
    }

    void OnDestroy() {
        if (warningMesh != null) Destroy(warningMesh);
        if (warningRenderer != null) Destroy(warningRenderer.gameObject);
    }
}
