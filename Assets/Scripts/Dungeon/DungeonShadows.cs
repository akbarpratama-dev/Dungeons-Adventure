using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class DungeonShadows : MonoBehaviour
{
    [SerializeField] Sprite oval;
    [SerializeField] SpriteRenderer laras, kiLintang;
    [SerializeField] Tilemap walls;
    [SerializeField, Range(0, 1)] float characterOpacity = .46f;
    [SerializeField, Range(0, 1)] float propOpacity = .30f;
    [SerializeField, Range(0, 1)] float wallOpacity = .32f;

    public Tilemap WallShade { get; private set; }

    void Awake() {
        AddWallShade();
        foreach (var source in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include)) {
            if (source.gameObject.scene != gameObject.scene) continue;
            if (source.TryGetComponent(out EnemyHealth enemy)) {
                if (enemy.TryGetComponent<OrcWarlordAI>(out _)) Feet(source, .08f, 4.25f);
                else if (enemy.TryGetComponent<SlimeAI>(out _)) Feet(source, -.53f, 1.27f);
                else Feet(source, .06f, 1.6f);
            } else if (source.TryGetComponent<PlayerController>(out _)) Feet(source, -1.03f, 1.5f);
            else if (source == laras) Feet(source, -1.22f, 1.65f);
            else if (source == kiLintang) Feet(source, -.9f, 1.32f);
            else if (IsProp(source)) CastPropShadow(source);
        }
    }

    static bool IsProp(SpriteRenderer source) {
        if (!source.sprite || !source.enabled || source.sortingOrder >= 100 || source.sortingOrder <= -16 ||
            source.GetComponentInParent<Rigidbody2D>(true) || source.GetComponentInParent<DungeonGate>(true)) return false;
        string name = source.sprite.name.ToLowerInvariant();
        return !name.StartsWith("fx_") && !name.Contains("bubble") && !name.Contains("shadow")
            && !name.Contains("floor") && !name.Contains("rug") && !name.Contains("runner")
            && !name.Contains("rune") && !name.Contains("veil") && !name.Contains("aura")
            && !name.Contains("fire") && !name.Contains("glow") && !name.Contains("halo");
    }

    static SpriteRenderer Shadow(SpriteRenderer source, Sprite sprite, float alpha, Vector2 offset) {
        var shade = new GameObject("Ground shadow").AddComponent<SpriteRenderer>();
        shade.transform.SetParent(source.transform, false);
        shade.transform.position = source.transform.position + (Vector3)offset;
        shade.sprite = sprite;
        shade.color = new Color(.025f, .012f, .045f, alpha);
        shade.sortingLayerID = source.sortingLayerID;
        shade.sortingOrder = source.sortingOrder - 1;
        return shade;
    }

    void Feet(SpriteRenderer source, float height, float width) {
        var shade = Shadow(source, oval, characterOpacity, Vector2.up * height);
        shade.sortingOrder = source.sortingOrder - 2;
        var scale = source.transform.lossyScale;
        shade.transform.localScale = new Vector3(width / (oval.bounds.size.x * Mathf.Abs(scale.x)),
            width * .34f / (oval.bounds.size.y * Mathf.Abs(scale.y)), 1);
    }

    void CastPropShadow(SpriteRenderer source) {
        float length = Mathf.Clamp(source.bounds.size.y * .085f, .065f, .24f);
        var shade = Shadow(source, source.sprite, propOpacity * source.color.a, new Vector2(.45f, -1) * length);
        shade.flipX = source.flipX;
        shade.flipY = source.flipY;
        shade.drawMode = source.drawMode;
        if (source.drawMode != SpriteDrawMode.Simple) shade.size = source.size;
    }

    void AddWallShade() {
        var shade = new GameObject("Wall shadow", typeof(Tilemap), typeof(TilemapRenderer)).GetComponent<Tilemap>();
        WallShade = shade;
        shade.transform.SetParent(walls.transform, false);
        shade.transform.localPosition = new Vector3(.125f, -.31f, 0);
        shade.tileAnchor = walls.tileAnchor;
        shade.color = new Color(0, 0, .02f, wallOpacity);
        var renderer = shade.GetComponent<TilemapRenderer>();
        renderer.sortingOrder = -17;
        renderer.sortingLayerID = walls.GetComponent<TilemapRenderer>().sortingLayerID;
        var bounds = walls.cellBounds;
        shade.SetTilesBlock(bounds, walls.GetTilesBlock(bounds));
    }
}
