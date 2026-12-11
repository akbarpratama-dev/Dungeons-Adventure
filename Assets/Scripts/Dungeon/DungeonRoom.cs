using System.Collections.Generic;
using UnityEngine;

// Satu ruangan Dungeon Kastel (dibuat oleh builder interior dari layout).
// Batas ruangan = BoxCollider2D trigger. Dipakai gerbang & chest untuk tahu
// apakah Arka ada di dalam dan apakah musuh di ruangan ini sudah habis.
[RequireComponent(typeof(BoxCollider2D))]
public class DungeonRoom : MonoBehaviour
{
    public enum RoomType { Start, Neutral, Combat, Reward, Upgrade, Boss, Prison, Finish }

    [SerializeField] private RoomType type = RoomType.Neutral;
    [Tooltip("Jumlah musuh sesuai layout (angka di kotak ungu/cyan). Hanya informasi.")]
    [SerializeField] private int plannedEnemies;

    private BoxCollider2D area;
    private static readonly List<DungeonRoom> all = new List<DungeonRoom>();

    public RoomType Type => type;
    public Bounds Bounds => area != null ? area.bounds : new Bounds(transform.position, Vector3.zero);

    private void Awake() {
        area = GetComponent<BoxCollider2D>();
        area.isTrigger = true;
    }

    private void OnEnable() { all.Add(this); }
    private void OnDisable() { all.Remove(this); }

    public bool Contains(Vector2 p) {
        Bounds b = Bounds;
        return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
    }

    public bool PlayerInside {
        get {
            PlayerController pc = PlayerController.Instance;
            return pc != null && Contains(pc.transform.position);
        }
    }

    // Masih ada musuh hidup di dalam batas ruangan?
    public bool HasLivingEnemies() {
        var enemies = EnemyHealth.Active;
        for (int i = 0; i < enemies.Count; i++) {
            EnemyHealth e = enemies[i];
            if (e != null && !e.IsDead && Contains(e.transform.position)) { return true; }
        }
        return false;
    }

    public static DungeonRoom At(Vector2 p) {
        foreach (DungeonRoom r in all) { if (r.Contains(p)) { return r; } }
        return null;
    }

    private void OnDrawGizmos() {
        BoxCollider2D b = GetComponent<BoxCollider2D>();
        if (b == null) { return; }
        Color c = type switch {
            RoomType.Combat => new Color(0.5f, 0.1f, 0.8f, 0.35f),
            RoomType.Reward => new Color(0f, 0.7f, 0.7f, 0.35f),
            RoomType.Upgrade => new Color(0.3f, 1f, 0.1f, 0.35f),
            RoomType.Prison => new Color(0.3f, 1f, 0.1f, 0.35f),
            RoomType.Boss => new Color(0.9f, 0.1f, 0.1f, 0.35f),
            RoomType.Finish => new Color(0.8f, 0.2f, 1f, 0.35f),
            _ => new Color(0.9f, 0.85f, 0.1f, 0.25f),
        };
        Gizmos.color = c;
        Gizmos.DrawWireCube(b.bounds.center, b.bounds.size);
    }
}
