using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Peta jalan grid untuk musuh (A*), disiapkan di awal level dari collider statis level:
// dinding tilemap dan objek padat (peti, tong, patung, dll.). Musuh lain & Arka tidak dihitung
// sebagai rintangan karena mereka bergerak. Tidak perlu dipasang di scene: dibuat otomatis.
public class EnemyNavGrid : MonoBehaviour
{
    private static EnemyNavGrid instance;

    [SerializeField] private float cellSize = 0.5f;
    [Tooltip("Jarak aman dari rintangan (kira-kira setengah lebar badan musuh).")]
    [SerializeField] private float agentRadius = 0.4f;
    [Tooltip("Batas langkah A* per permintaan jalur, supaya tidak berat.")]
    [SerializeField] private int maxSearchNodes = 4000;

    private bool[,] walkable;
    private Vector2 origin;
    private int width, height;

    public static EnemyNavGrid Instance {
        get {
            if (instance == null) {
                instance = FindAnyObjectByType<EnemyNavGrid>();
                if (instance == null) { instance = new GameObject("EnemyNavGrid").AddComponent<EnemyNavGrid>(); }
                instance.Build();
            }
            return instance;
        }
    }

    private void Awake() {
        if (instance == null) { instance = this; Build(); }
    }

    public static bool IsStaticObstacle(Collider2D c) {
        if (c == null || c.isTrigger) { return false; }
        Rigidbody2D rb = c.attachedRigidbody;
        return rb == null || rb.bodyType != RigidbodyType2D.Dynamic;
    }

    private void Build() {
        if (walkable != null) { return; }
        Bounds bounds = new Bounds();
        bool any = false;
        var shadows = FindAnyObjectByType<DungeonShadows>();
        var maps = FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude);
        foreach (Tilemap tm in maps) {
            if (shadows && tm == shadows.WallShade) continue;
            tm.CompressBounds();
            Bounds b = tm.localBounds;
            Bounds w = new Bounds(tm.transform.TransformPoint(b.center), Vector3.Scale(b.size, tm.transform.lossyScale));
            if (!any) { bounds = w; any = true; } else { bounds.Encapsulate(w); }
        }
        if (!any) { bounds = new Bounds(Vector3.zero, new Vector3(60f, 40f, 0f)); }

        origin = bounds.min;
        width = Mathf.CeilToInt(bounds.size.x / cellSize);
        height = Mathf.CeilToInt(bounds.size.y / cellSize);
        walkable = new bool[width, height];

        int mask = Physics2D.GetLayerCollisionMask(0); // layer Default (musuh)
        Vector2 box = Vector2.one * (cellSize + agentRadius * 2f);
        Collider2D[] hits = new Collider2D[16];
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(mask);
        // Tilemap tanpa collider = lantai/lorong. Sel tanpa lantai tidak bisa dilewati, jadi tidak
        // perlu diuji fisika (sebagian besar peta adalah ruang kosong di luar dinding).
        var floors = new List<Tilemap>();
        foreach (Tilemap tm in maps) {
            if (shadows && tm == shadows.WallShade) continue;
            if (tm.GetComponent<TilemapCollider2D>() == null) { floors.Add(tm); }
        }
        for (int x = 0; x < width; x++) {
            for (int y = 0; y < height; y++) {
                Vector2 c = CellCenter(x, y);
                if (floors.Count > 0) {
                    bool onFloor = false;
                    foreach (Tilemap tm in floors) { if (tm.HasTile(tm.WorldToCell(c))) { onFloor = true; break; } }
                    if (!onFloor) { walkable[x, y] = false; continue; }
                }
                int n = Physics2D.OverlapBox(c, box, 0f, filter, hits);
                bool free = true;
                for (int i = 0; i < n; i++) { if (IsStaticObstacle(hits[i])) { free = false; break; } }
                walkable[x, y] = free;
            }
        }
    }

    private Vector2 CellCenter(int x, int y) => origin + new Vector2((x + 0.5f) * cellSize, (y + 0.5f) * cellSize);

    private Vector2Int ToCell(Vector2 p) =>
        new Vector2Int(Mathf.FloorToInt((p.x - origin.x) / cellSize), Mathf.FloorToInt((p.y - origin.y) / cellSize));

    private bool InGrid(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height;
    private bool Free(Vector2Int c) => InGrid(c) && walkable[c.x, c.y];

    // Sel bebas terdekat (bila start/target jatuh di sel rintangan, misalnya Arka menempel di peti).
    private Vector2Int NearestFree(Vector2Int c) {
        if (Free(c)) { return c; }
        for (int r = 1; r <= 4; r++) {
            for (int dx = -r; dx <= r; dx++) {
                for (int dy = -r; dy <= r; dy++) {
                    Vector2Int n = new Vector2Int(c.x + dx, c.y + dy);
                    if (Free(n)) { return n; }
                }
            }
        }
        return c;
    }

    private static readonly Vector2Int[] Dirs = {
        new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1),
    };

    // Mengisi `path` dengan titik-titik dunia dari start ke target (tanpa titik start). False bila tidak ada jalur.
    public bool FindPath(Vector2 start, Vector2 target, List<Vector2> path) {
        path.Clear();
        Vector2Int s = NearestFree(ToCell(start));
        Vector2Int t = NearestFree(ToCell(target));
        if (!Free(s) || !Free(t)) { return false; }
        if (s == t) { path.Add(target); return true; }

        var open = new List<Vector2Int> { s };
        var came = new Dictionary<Vector2Int, Vector2Int>();
        var g = new Dictionary<Vector2Int, float> { [s] = 0f };
        var f = new Dictionary<Vector2Int, float> { [s] = Heuristic(s, t) };
        var closed = new HashSet<Vector2Int>();
        int expanded = 0;

        while (open.Count > 0 && expanded < maxSearchNodes) {
            int best = 0;
            for (int i = 1; i < open.Count; i++) { if (f[open[i]] < f[open[best]]) { best = i; } }
            Vector2Int cur = open[best];
            if (cur == t) { Reconstruct(came, cur, target, path); return true; }
            open.RemoveAt(best);
            closed.Add(cur);
            expanded++;

            foreach (Vector2Int d in Dirs) {
                Vector2Int n = cur + d;
                if (!Free(n) || closed.Contains(n)) { continue; }
                // Diagonal tidak boleh memotong sudut rintangan.
                if (d.x != 0 && d.y != 0 && (!Free(new Vector2Int(cur.x + d.x, cur.y)) || !Free(new Vector2Int(cur.x, cur.y + d.y)))) { continue; }
                float cost = g[cur] + (d.x != 0 && d.y != 0 ? 1.4142f : 1f);
                if (g.TryGetValue(n, out float old) && cost >= old) { continue; }
                came[n] = cur;
                g[n] = cost;
                f[n] = cost + Heuristic(n, t);
                if (!open.Contains(n)) { open.Add(n); }
            }
        }
        return false;
    }

    private static float Heuristic(Vector2Int a, Vector2Int b) {
        int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y);
        return Mathf.Max(dx, dy) + 0.4142f * Mathf.Min(dx, dy);
    }

    private void Reconstruct(Dictionary<Vector2Int, Vector2Int> came, Vector2Int cur, Vector2 target, List<Vector2> path) {
        var cells = new List<Vector2Int> { cur };
        while (came.TryGetValue(cur, out Vector2Int prev)) { cur = prev; cells.Add(cur); }
        cells.Reverse();
        for (int i = 1; i < cells.Count - 1; i++) { path.Add(CellCenter(cells[i].x, cells[i].y)); }
        path.Add(target);
    }
}
