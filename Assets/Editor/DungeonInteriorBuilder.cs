using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using Random = System.Random;

// Mengisi interior Dungeon Kastel dari layout ruangan (tilemap Floor/Corridors/Solid walls +
// "Room markers"). Bisa dijalankan ulang: semua hasil builder ada di root "Interior Props",
// "Dungeon Rooms", dan "Dungeon Gates" dan dihapus dulu sebelum dibangun ulang. Objek buatan
// tangan (Castle Interior, Enemies, Lighting) tidak disentuh, hanya dihindari.
public static class DungeonInteriorBuilder
{
    // ---------------------------------------------------------------- prop library
    private enum Kind { WallDecor, WallLight, TallWall, StandLight, EdgeSolid, Table, RuinSolid, Scatter, Rug, Sleep }
    private enum LightKind { None, Torch, Candle, Green, Lantern }

    private class Prop
    {
        public string key, path; public Kind kind; public bool solid; public LightKind light;
        public Prop(string key, string path, Kind kind, bool solid, LightKind light = LightKind.None) { this.key = key; this.path = path; this.kind = kind; this.solid = solid; this.light = light; }
    }

    private const string P = "Assets/Sprites/Props/prop_";
    private const string R = "Assets/Sprites/CastleRuins/spr_ruins_";
    private const string I = "Assets/Tilemap/DungeonKastel/Interior/";

    private static readonly Prop[] Props = {
        // hiasan dinding (menempel di dinding utara, tanpa collider)
        new Prop("banner_red", P + "banner_red.png", Kind.WallDecor, false),
        new Prop("banner_red_long", P + "banner_red_long.png", Kind.WallDecor, false),
        new Prop("banner_blue_long", P + "banner_blue_long.png", Kind.WallDecor, false),
        new Prop("banner_purple", P + "banner_purple.png", Kind.WallDecor, false),
        new Prop("wall_shield", P + "wall_shield.png", Kind.WallDecor, false),
        new Prop("trophy_head", P + "trophy_head.png", Kind.WallDecor, false),
        new Prop("notice_board", P + "notice_board.png", Kind.WallDecor, false),
        new Prop("torn_banner", R + "torn_crimson_banner.png", Kind.WallDecor, false),
        new Prop("tattered_cloth", I + "Tattered cloth.png", Kind.WallDecor, false),
        new Prop("wall_torch", P + "wall_torch.png", Kind.WallLight, false, LightKind.Torch),
        new Prop("wall_candelabra", P + "wall_candelabra.png", Kind.WallLight, false, LightKind.Candle),
        new Prop("hanging_lantern", P + "hanging_lantern.png", Kind.WallLight, false, LightKind.Lantern),
        // furnitur tinggi bersandar ke dinding utara
        new Prop("bookshelf_books", P + "bookshelf_books.png", Kind.TallWall, true),
        new Prop("shelf_potions", P + "shelf_potions.png", Kind.TallWall, true),
        new Prop("cabinet", P + "cabinet.png", Kind.TallWall, true),
        new Prop("dresser_a", P + "dresser_a.png", Kind.TallWall, true),
        new Prop("dresser_b", P + "dresser_b.png", Kind.TallWall, true),
        new Prop("leaning_bookshelf", R + "leaning_bookshelf.png", Kind.TallWall, true),
        new Prop("spear_rack", R + "broken_spear_rack.png", Kind.TallWall, true),
        new Prop("gargoyle_statue", P + "gargoyle_statue.png", Kind.TallWall, true),
        new Prop("knight_statue", I + "Knight statue.png", Kind.TallWall, true),
        // lampu berdiri
        new Prop("standing_torch", P + "standing_torch.png", Kind.StandLight, true, LightKind.Torch),
        new Prop("candle_stand", I + "Candle stand.png", Kind.StandLight, true, LightKind.Candle),
        new Prop("candles", P + "candles.png", Kind.StandLight, false, LightKind.Candle),
        new Prop("green_brazier", P + "green_brazier.png", Kind.StandLight, true, LightKind.Green),
        // padat di tepi ruangan
        new Prop("barrel_a", P + "barrel_a.png", Kind.EdgeSolid, true), new Prop("barrel_b", P + "barrel_b.png", Kind.EdgeSolid, true),
        new Prop("barrel_c", P + "barrel_c.png", Kind.EdgeSolid, true), new Prop("barrel_small", P + "barrel_small.png", Kind.EdgeSolid, true),
        new Prop("barrel_open", P + "barrel_open.png", Kind.EdgeSolid, true), new Prop("supply_barrel", I + "Supply barrel.png", Kind.EdgeSolid, true),
        new Prop("crate_a", P + "crate_a.png", Kind.EdgeSolid, true), new Prop("crate_b", P + "crate_b.png", Kind.EdgeSolid, true),
        new Prop("crate_c", P + "crate_c.png", Kind.EdgeSolid, true), new Prop("crate_open", P + "crate_open.png", Kind.EdgeSolid, true),
        new Prop("supply_crate", I + "Supply crate.png", Kind.EdgeSolid, true), new Prop("bench", P + "bench.png", Kind.EdgeSolid, true),
        new Prop("chest_deco_a", P + "chest_deco_a.png", Kind.EdgeSolid, true), new Prop("chest_deco_b", P + "chest_deco_b.png", Kind.EdgeSolid, true),
        new Prop("urn", P + "urn.png", Kind.EdgeSolid, true), new Prop("clay_pot", P + "clay_pot.png", Kind.EdgeSolid, true),
        new Prop("split_barrel", R + "split_barrel.png", Kind.EdgeSolid, true), new Prop("log", P + "log.png", Kind.EdgeSolid, true),
        new Prop("stone_basin", P + "stone_basin.png", Kind.EdgeSolid, true),
        // meja (kelompok di dalam ruangan)
        new Prop("long_table_candles", P + "long_table_candles.png", Kind.Table, true, LightKind.Candle),
        new Prop("table_bowls", P + "table_bowls.png", Kind.Table, true), new Prop("small_table_candle", P + "small_table_candle.png", Kind.Table, true, LightKind.Candle),
        new Prop("alchemy_table", P + "alchemy_table.png", Kind.Table, true), new Prop("desk", I + "Desk.png", Kind.Table, true),
        new Prop("war_table", R + "war_table.png", Kind.Table, true), new Prop("lectern_map", P + "lectern_map.png", Kind.Table, true),
        new Prop("stool", P + "stool.png", Kind.Table, false),
        // reruntuhan padat
        new Prop("rock_big", P + "rock_big.png", Kind.RuinSolid, true), new Prop("rocks_b", P + "rocks_b.png", Kind.RuinSolid, true),
        new Prop("rocks_d", P + "rocks_d.png", Kind.RuinSolid, true), new Prop("rocks_e", P + "rocks_e.png", Kind.RuinSolid, true),
        new Prop("masonry_rubble", R + "masonry_rubble.png", Kind.RuinSolid, true), new Prop("pillar_stump", R + "pillar_stump.png", Kind.RuinSolid, true),
        new Prop("pillar_a", P + "pillar_a.png", Kind.RuinSolid, true), new Prop("pillar_c", P + "pillar_c.png", Kind.RuinSolid, true),
        new Prop("barrel_broken", P + "barrel_broken.png", Kind.RuinSolid, true), new Prop("crate_broken", P + "crate_broken.png", Kind.RuinSolid, true),
        new Prop("cistern", R + "cracked_cistern.png", Kind.RuinSolid, true), new Prop("prison_rubble", I + "Prison rubble.png", Kind.RuinSolid, true),
        // hiasan lantai kecil (tanpa collider)
        new Prop("skull", P + "skull.png", Kind.Scatter, false), new Prop("skull_bones", P + "skull_bones.png", Kind.Scatter, false),
        new Prop("crossed_bones", P + "crossed_bones.png", Kind.Scatter, false), new Prop("skeleton_remains", P + "skeleton_remains.png", Kind.Scatter, false),
        new Prop("rocks_small", P + "rocks_small.png", Kind.Scatter, false), new Prop("rocks_a", P + "rocks_a.png", Kind.Scatter, false),
        new Prop("rocks_c", P + "rocks_c.png", Kind.Scatter, false), new Prop("rocks_mossy", P + "rocks_mossy.png", Kind.Scatter, false),
        new Prop("plant_a", P + "plant_a.png", Kind.Scatter, false), new Prop("plant_b", P + "plant_b.png", Kind.Scatter, false),
        new Prop("plant_c", P + "plant_c.png", Kind.Scatter, false), new Prop("plant_d", P + "plant_d.png", Kind.Scatter, false),
        new Prop("plant_e", P + "plant_e.png", Kind.Scatter, false), new Prop("bush", P + "bush.png", Kind.Scatter, false),
        new Prop("candle_small", P + "candle_small.png", Kind.Scatter, false, LightKind.Candle),
        new Prop("bottle", P + "bottle.png", Kind.Scatter, false), new Prop("jar", P + "jar.png", Kind.Scatter, false),
        // karpet
        new Prop("rug_red", P + "rug_red.png", Kind.Rug, false), new Prop("rug_round", P + "rug_round.png", Kind.Rug, false),
        new Prop("rug_diamond", P + "rug_diamond.png", Kind.Rug, false), new Prop("rug_rune", P + "rug_rune.png", Kind.Rug, false),
        // tempat tidur
        new Prop("straw_cot", R + "straw_cot.png", Kind.Sleep, true), new Prop("collapsed_bunk", R + "collapsed_bunk.png", Kind.Sleep, true),
    };

    private static Prop Get(string key) => Props.First(p => p.key == key);

    // ---------------------------------------------------------------- room model
    private enum RType { Start, Neutral, Combat, RewardRed, RewardMap, Upgrade, Boss, Prison, Finish }

    private class Room
    {
        public string name; public RType type; public HashSet<Vector2Int> cells = new HashSet<Vector2Int>();
        public RectInt rect; public HashSet<Vector2Int> doors = new HashSet<Vector2Int>(); public HashSet<Vector2Int> keepClear = new HashSet<Vector2Int>();
        public HashSet<Vector2Int> hard = new HashSet<Vector2Int>(); public HashSet<Vector2Int> soft = new HashSet<Vector2Int>();
        public List<Vector2Int> north = new List<Vector2Int>(); public Transform parent; public Random rng;
        public Vector2 Center => new Vector2(rect.x + rect.width / 2f, rect.y + rect.height / 2f);
    }

    private static Tilemap floor, corridors, walls;
    private static Material litMat;
    private static GameObject burstPrefab;

    [MenuItem("Dungeon/Build Interior")]
    public static void Build()
    {
        floor = GameObject.Find("Floor")?.GetComponent<Tilemap>();
        corridors = GameObject.Find("Corridors")?.GetComponent<Tilemap>();
        walls = GameObject.Find("Solid walls")?.GetComponent<Tilemap>();
        var markers = GameObject.Find("Room markers");
        if (floor == null || corridors == null || walls == null || markers == null) { Debug.LogError("Dungeon tilemaps / Room markers tidak ditemukan."); return; }
        litMat = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Slime.prefab").GetComponent<SpriteRenderer>().sharedMaterial;
        burstPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/PickupBurst.prefab");

        foreach (var n in new[] { "Interior Props", "Dungeon Rooms", "Dungeon Gates" }) { var old = GameObject.Find(n); if (old != null) UnityEngine.Object.DestroyImmediate(old); }
        var propsRoot = new GameObject("Interior Props").transform;
        var roomsRoot = new GameObject("Dungeon Rooms").transform;
        var gatesRoot = new GameObject("Dungeon Gates").transform;

        Failures.Clear();
        List<Room> rooms = DetectRooms(markers.transform);
        // Ruang start disusun ulang khusus (BuildStartRoom); dekorasi lamanya dinonaktifkan, tidak dihapus.
        var oldStart = GameObject.Find("Castle Interior/Start");
        if (oldStart != null) oldStart.SetActive(false);
        var reserved = ReservedCells(out var reservedSolid);
        int idx = 0;
        var roomComps = new Dictionary<Room, DungeonRoom>();
        foreach (Room r in rooms)
        {
            r.rng = new Random(1000 + idx++ * 97);
            r.parent = new GameObject(r.name).transform; r.parent.SetParent(propsRoot, false);
            foreach (var c in reserved) if (r.cells.Contains(c)) r.soft.Add(c);
            foreach (var c in reservedSolid) if (r.cells.Contains(c)) r.hard.Add(c);
            roomComps[r] = MakeRoomComponent(r, roomsRoot);
            Furnish(r, roomComps[r]);
        }
        BuildGates(rooms, roomComps, markers.transform, gatesRoot);

        EditorSceneManager.MarkSceneDirty(propsRoot.gameObject.scene);
        Debug.Log($"Dungeon interior dibangun: {rooms.Count} ruangan, {propsRoot.GetComponentsInChildren<SortingGroup>().Length} objek.");
    }

    // ---------------------------------------------------------------- detection
    private static bool IsFloor(Vector2Int c) { var v = (Vector3Int)c; return floor.HasTile(v) && !walls.HasTile(v) && !corridors.HasTile(v); }

    private static List<Room> DetectRooms(Transform markers)
    {
        floor.CompressBounds();
        var b = floor.cellBounds;
        var seen = new HashSet<Vector2Int>();
        var rooms = new List<Room>();
        for (int x = b.xMin; x < b.xMax; x++)
            for (int y = b.yMin; y < b.yMax; y++)
            {
                var s = new Vector2Int(x, y);
                if (seen.Contains(s) || !IsFloor(s)) continue;
                var room = new Room(); var q = new Queue<Vector2Int>(); q.Enqueue(s); seen.Add(s);
                while (q.Count > 0)
                {
                    var c = q.Dequeue(); room.cells.Add(c);
                    foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    { var n = c + d; if (!seen.Contains(n) && IsFloor(n)) { seen.Add(n); q.Enqueue(n); } }
                }
                if (room.cells.Count >= 12) rooms.Add(room);
            }

        foreach (var r in rooms)
        {
            int minX = r.cells.Min(c => c.x), maxX = r.cells.Max(c => c.x), minY = r.cells.Min(c => c.y), maxY = r.cells.Max(c => c.y);
            r.rect = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
            foreach (var c in r.cells)
            {
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (corridors.HasTile((Vector3Int)(c + d))) r.doors.Add(c);
                var up = c + Vector2Int.up;
                if (!r.cells.Contains(up) && walls.HasTile((Vector3Int)up)) r.north.Add(c);
            }
            foreach (var d in r.doors)
                for (int dx = -2; dx <= 2; dx++) for (int dy = -2; dy <= 2; dy++) r.keepClear.Add(d + new Vector2Int(dx, dy));
            // nama & jenis dari marker terdekat yang berada di dalam ruangan
            Transform best = null; float bestD = float.MaxValue;
            foreach (Transform m in markers)
            {
                if (m.name.StartsWith("Future gate")) continue;
                var mc = (Vector2Int)floor.WorldToCell(m.position);
                float d = r.cells.Contains(mc) ? -1f : Vector2.Distance(mc, r.Center);
                if (d < bestD) { bestD = d; best = m; }
            }
            r.name = best != null ? best.name : "Room";
            r.type = TypeOf(r.name);
        }
        return rooms;
    }

    private static RType TypeOf(string n)
    {
        if (n.StartsWith("Start")) return RType.Start;
        if (n.Contains("combat")) return RType.Combat;
        if (n.Contains("red crystal")) return RType.RewardRed;
        if (n.Contains("reward")) return RType.RewardMap;
        if (n.StartsWith("Upgrade")) return RType.Upgrade;
        if (n.StartsWith("Boss")) return RType.Boss;
        if (n.Contains("prison")) return RType.Prison;
        if (n.StartsWith("Finish")) return RType.Finish;
        return RType.Neutral;
    }

    // Sel yang tidak boleh ditimpa: musuh, Arka, objek buatan tangan yang sudah ada.
    // `solid` = sel yang benar-benar tertutup collider (dipakai untuk cek jalan tetap tersambung).
    private static HashSet<Vector2Int> ReservedCells(out HashSet<Vector2Int> solid)
    {
        var res = new HashSet<Vector2Int>();
        solid = new HashSet<Vector2Int>();
        void Disk(Vector2 p, int r) { var c = (Vector2Int)floor.WorldToCell(p); for (int dx = -r; dx <= r; dx++) for (int dy = -r; dy <= r; dy++) res.Add(c + new Vector2Int(dx, dy)); }
        foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include)) Disk(e.transform.position, 1);
        var pc = UnityEngine.Object.FindAnyObjectByType<PlayerController>(); if (pc) Disk(pc.transform.position, 2);
        var ci = GameObject.Find("Castle Interior");
        if (ci != null)
            foreach (var sr in ci.GetComponentsInChildren<SpriteRenderer>(false))
            {
                var bb = sr.bounds;
                for (int x = Mathf.FloorToInt(bb.min.x); x <= Mathf.FloorToInt(bb.max.x); x++)
                    for (int y = Mathf.FloorToInt(bb.min.y); y <= Mathf.FloorToInt(bb.max.y); y++) res.Add(new Vector2Int(x, y));
            }
        if (ci != null)
            foreach (var col in ci.GetComponentsInChildren<Collider2D>(false))
            {
                if (col.isTrigger) continue;
                var bb = col.bounds;
                for (int x = Mathf.FloorToInt(bb.min.x); x < Mathf.CeilToInt(bb.max.x); x++)
                    for (int y = Mathf.FloorToInt(bb.min.y); y < Mathf.CeilToInt(bb.max.y); y++) solid.Add(new Vector2Int(x, y));
            }
        return res;
    }

    private static DungeonRoom MakeRoomComponent(Room r, Transform root)
    {
        var go = new GameObject(r.name);
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(r.rect.x + r.rect.width / 2f, r.rect.y + r.rect.height / 2f, 0f);
        var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(r.rect.width, r.rect.height);
        var dr = go.AddComponent<DungeonRoom>();
        var so = new SerializedObject(dr);
        so.FindProperty("type").enumValueIndex = (int)(r.type switch
        {
            RType.Start => DungeonRoom.RoomType.Start, RType.Combat => DungeonRoom.RoomType.Combat,
            RType.RewardRed or RType.RewardMap => DungeonRoom.RoomType.Reward, RType.Upgrade => DungeonRoom.RoomType.Upgrade,
            RType.Boss => DungeonRoom.RoomType.Boss, RType.Prison => DungeonRoom.RoomType.Prison, RType.Finish => DungeonRoom.RoomType.Finish,
            _ => DungeonRoom.RoomType.Neutral,
        });
        int planned = 0; var m = System.Text.RegularExpressions.Regex.Match(r.name, @"(\d+)\)?$"); if (m.Success) planned = int.Parse(m.Groups[1].Value);
        so.FindProperty("plannedEnemies").intValue = planned;
        so.ApplyModifiedPropertiesWithoutUndo();
        return dr;
    }

    // ---------------------------------------------------------------- placement core
    private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    private static Vector2Int SizeTiles(Sprite s) => new Vector2Int(Mathf.Max(1, Mathf.CeilToInt(s.rect.width / 16f)), Mathf.Max(1, Mathf.CeilToInt(s.rect.height / 16f)));

    // Jejak kaki (sel) yang ditempati objek padat: lebar sprite x sepertiga tinggi (min 1).
    private static List<Vector2Int> Footprint(Prop p, Sprite s, Vector2Int at)
    {
        var size = SizeTiles(s);
        int depth = p.kind == Kind.Rug ? size.y : Mathf.Clamp(Mathf.CeilToInt(s.rect.height / 16f * 0.45f), 1, 2);
        var cells = new List<Vector2Int>();
        for (int x = 0; x < size.x; x++) for (int y = 0; y < depth; y++) cells.Add(at + new Vector2Int(x, y));
        return cells;
    }

    private static string lastFail = "";
    public static readonly List<string> Failures = new List<string>();

    private static bool CanPlace(Room r, Prop p, Sprite s, Vector2Int at, bool allowCenter = true)
    {
        var fp = Footprint(p, s, at);
        foreach (var c in fp)
        {
            if (!r.cells.Contains(c)) { lastFail = "di luar ruangan " + c; return false; }
            if (r.keepClear.Contains(c)) { lastFail = "mulut lorong " + c; return false; }
            bool blocked = p.kind == Kind.Rug ? r.hard.Contains(c) : r.soft.Contains(c);
            if (blocked) { lastFail = "terisi " + c; return false; }
        }
        if (p.solid && !allowCenter && InCenter(r, at)) { lastFail = "tengah arena"; return false; }
        if (p.solid && !StaysConnected(r, fp)) { lastFail = "memutus jalan"; return false; }
        return true;
    }

    private static bool InCenter(Room r, Vector2Int c)
    {
        float nx = (c.x + 0.5f - r.Center.x) / (r.rect.width * 0.32f), ny = (c.y + 0.5f - r.Center.y) / (r.rect.height * 0.32f);
        return nx * nx + ny * ny < 1f;
    }

    // Objek padat tidak boleh memutus jalan dari satu pintu ke pintu lain (dan ke tengah ruangan).
    private static bool StaysConnected(Room r, List<Vector2Int> add)
    {
        var blocked = new HashSet<Vector2Int>(r.hard); foreach (var c in add) blocked.Add(c);
        var targets = new List<Vector2Int>(r.doors);
        var center = Vector2Int.RoundToInt(r.Center); if (r.cells.Contains(center) && !blocked.Contains(center)) targets.Add(center);
        if (targets.Count < 2) return true;
        var start = targets[0]; var seen = new HashSet<Vector2Int> { start }; var q = new Queue<Vector2Int>(); q.Enqueue(start);
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            { var n = c + d; if (r.cells.Contains(n) && !blocked.Contains(n) && seen.Add(n)) q.Enqueue(n); }
        }
        return targets.All(seen.Contains);
    }

    private static GameObject Place(Room r, Prop p, Vector2Int at, bool wallMounted = false)
    {
        var s = LoadSprite(p.path);
        if (s == null) { Debug.LogWarning("Sprite tidak ada: " + p.path); return null; }
        var size = SizeTiles(s);
        float w = s.rect.width / 16f, h = s.rect.height / 16f;
        var go = new GameObject(p.key);
        go.transform.SetParent(r.parent, false);
        // akar = titik tengah bawah jejak kaki (dipakai Y-sort)
        float baseY = wallMounted ? at.y + 0.85f : at.y + 0.1f;
        go.transform.position = new Vector3(at.x + size.x / 2f, baseY, 0f);
        var sg = go.AddComponent<SortingGroup>();
        var sprGo = new GameObject("Sprite"); sprGo.transform.SetParent(go.transform, false);
        sprGo.transform.localPosition = new Vector3(0f, h / 2f - (wallMounted ? 0f : 0.1f), 0f);
        var sr = sprGo.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sharedMaterial = litMat;
        if (p.kind == Kind.Rug) { sg.sortingOrder = -18; sprGo.transform.localPosition = new Vector3(0f, h / 2f, 0f); }
        else if (wallMounted) sg.sortingOrder = -8;
        if (p.solid)
        {
            var fp = Footprint(p, s, at); int depth = fp.Count / size.x;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(Mathf.Min(w, size.x) * 0.85f, depth * 0.75f);
            col.offset = new Vector2(0f, depth * 0.375f);
        }
        if (p.light != LightKind.None) AddLight(go.transform, p.light, h);
        // tandai sel
        if (!wallMounted)
        {
            var fp = Footprint(p, s, at);
            foreach (var c in fp)
            {
                if (p.solid) r.hard.Add(c);
                if (p.kind != Kind.Rug) r.soft.Add(c);
                if (p.solid) foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) r.soft.Add(c + d);
            }
        }
        return go;
    }

    private static void AddLight(Transform t, LightKind k, float h)
    {
        var lgo = new GameObject("Light"); lgo.transform.SetParent(t, false);
        lgo.transform.localPosition = new Vector3(0f, Mathf.Max(0.3f, h - 0.35f), 0f);
        var l = lgo.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.shadowsEnabled = false; l.pointLightInnerRadius = 0.2f; l.falloffIntensity = 0.5f;
        switch (k)
        {
            case LightKind.Torch: l.color = new Color(1f, 0.646f, 0f); l.intensity = 2.2f; l.pointLightOuterRadius = 2.6f; break;
            case LightKind.Candle: l.color = new Color(1f, 0.75f, 0.35f); l.intensity = 1.2f; l.pointLightOuterRadius = 1.4f; break;
            case LightKind.Green: l.color = new Color(0.35f, 1f, 0.45f); l.intensity = 2f; l.pointLightOuterRadius = 2.4f; break;
            case LightKind.Lantern: l.color = new Color(1f, 0.7f, 0.3f); l.intensity = 1.5f; l.pointLightOuterRadius = 1.8f; break;
        }
    }

    private static T Pick<T>(Room r, IList<T> list) => list[r.rng.Next(list.Count)];

    // Coba sejumlah titik kandidat; kembalikan objek yang berhasil ditaruh.
    private static int Scatter(Room r, string[] keys, int count, Func<Vector2Int, bool> zone, bool allowCenter = true, int tries = 60)
    {
        int placed = 0; var cells = r.cells.Where(zone).ToList(); if (cells.Count == 0) return 0;
        for (int i = 0; i < count; i++)
            for (int t = 0; t < tries; t++)
            {
                var p = Get(Pick(r, keys)); var s = LoadSprite(p.path); if (s == null) break;
                var at = Pick(r, cells);
                if (CanPlace(r, p, s, at, allowCenter)) { Place(r, p, at); placed++; break; }
            }
        return placed;
    }

    private static bool NearWall(Room r, Vector2Int c, int dist = 1)
    {
        for (int dx = -dist; dx <= dist; dx++) for (int dy = -dist; dy <= dist; dy++) if (!r.cells.Contains(c + new Vector2Int(dx, dy))) return true;
        return false;
    }

    private static bool IsCorner(Room r, Vector2Int c)
    {
        int open = 0; foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) if (r.cells.Contains(c + d)) open++;
        return open <= 2 && NearWall(r, c);
    }

    // Hiasan di dinding utara, berjarak rata.
    private static void WallRow(Room r, string[] decor, string[] lights, int spacing)
    {
        var row = r.north.Where(c => !r.keepClear.Contains(c)).OrderBy(c => c.x).ToList();
        int i = 0, last = int.MinValue;
        foreach (var c in row)
        {
            if (c.x - last < spacing) continue;
            bool light = lights.Length > 0 && i % 3 == 1;
            var p = Get(Pick(r, light ? lights : decor));
            var s = LoadSprite(p.path); if (s == null) continue;
            var size = SizeTiles(s);
            if (!Enumerable.Range(0, size.x).All(k => r.north.Contains(c + new Vector2Int(k, 0)))) continue;
            Place(r, p, c, wallMounted: true); last = c.x + size.x; i++;
        }
    }

    // Furnitur tinggi berdiri merapat ke dinding utara.
    private static void AgainstNorth(Room r, string[] keys, int count)
    {
        var row = r.north.Where(c => !r.keepClear.Contains(c)).ToList();
        for (int i = 0; i < count; i++)
            for (int t = 0; t < 40; t++)
            {
                var p = Get(Pick(r, keys)); var s = LoadSprite(p.path); var at = Pick(r, row);
                var size = SizeTiles(s); int depth = Footprint(p, s, at).Count / size.x;
                var shifted = at - new Vector2Int(0, depth - 1);
                if (CanPlace(r, p, s, shifted)) { Place(r, p, shifted); break; }
            }
    }

    private static void PlaceAt(Room r, string key, Vector2 world, bool force = false)
    {
        var p = Get(key); var s = LoadSprite(p.path); var size = SizeTiles(s);
        var at = new Vector2Int(Mathf.RoundToInt(world.x - size.x / 2f), Mathf.FloorToInt(world.y));
        if (force || CanPlace(r, p, s, at)) Place(r, p, at);
        else Failures.Add($"{r.name}: {key} di {at} batal ({lastFail})");
    }

    // Seperti PlaceAt, tapi mencari sel kosong terdekat (maks. `radius` tile) bila titik target terisi.
    private static void PlaceNear(Room r, string key, Vector2 world, int radius = 2)
    {
        var p = Get(key); var s = LoadSprite(p.path); var size = SizeTiles(s);
        var at0 = new Vector2Int(Mathf.RoundToInt(world.x - size.x / 2f), Mathf.FloorToInt(world.y));
        for (int d = 0; d <= radius; d++)
            for (int dx = -d; dx <= d; dx++) for (int dy = -d; dy <= d; dy++)
            {
                if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != d) continue;
                var at = at0 + new Vector2Int(dx, dy);
                if (CanPlace(r, p, s, at)) { Place(r, p, at); return; }
            }
        Failures.Add($"{r.name}: {key} dekat {at0} batal ({lastFail})");
    }

    // Karpet buatan tangan (Castle Interior) di dalam ruangan ini, bila ada.
    private static bool HandmadeRug(Room r, out Vector2 center)
    {
        center = default;
        var ci = GameObject.Find("Castle Interior"); if (ci == null) return false;
        foreach (var sr in ci.GetComponentsInChildren<SpriteRenderer>(true))
            if (sr.name.ToLower().Contains("carpet") && r.cells.Contains((Vector2Int)floor.WorldToCell(sr.bounds.center))) { center = sr.bounds.center; return true; }
        return false;
    }

    // ---------------------------------------------------------------- recipes
    private static readonly string[] Banners = { "banner_red", "banner_red_long", "banner_blue_long", "wall_shield", "notice_board", "trophy_head" };
    private static readonly string[] TornBanners = { "torn_banner", "tattered_cloth", "banner_red", "wall_shield" };
    private static readonly string[] WallLights = { "wall_torch", "wall_candelabra", "hanging_lantern" };
    private static readonly string[] Storage = { "barrel_a", "barrel_b", "barrel_c", "barrel_small", "barrel_open", "supply_barrel", "crate_a", "crate_b", "crate_c", "crate_open", "supply_crate", "urn", "clay_pot" };
    private static readonly string[] Ruins = { "rock_big", "rocks_b", "rocks_d", "rocks_e", "masonry_rubble", "pillar_stump", "barrel_broken", "crate_broken", "split_barrel" };
    private static readonly string[] Bones = { "skull", "skull_bones", "crossed_bones", "skeleton_remains", "rocks_small", "rocks_a", "rocks_c", "rocks_mossy" };
    private static readonly string[] Plants = { "plant_a", "plant_b", "plant_c", "plant_d", "plant_e", "bush", "rocks_mossy" };
    private static readonly string[] Shelves = { "bookshelf_books", "shelf_potions", "cabinet", "dresser_a", "dresser_b", "leaning_bookshelf" };

    private static void Furnish(Room r, DungeonRoom comp)
    {
        int area = r.cells.Count, northLen = r.north.Count;
        Func<Vector2Int, bool> edge = c => NearWall(r, c, 1);
        Func<Vector2Int, bool> corner = c => IsCorner(r, c);
        Func<Vector2Int, bool> any = c => true;
        Func<Vector2Int, bool> outer = c => !InCenter(r, c);
        switch (r.type)
        {
            case RType.Start:
                BuildStartRoom(r);
                break;

            case RType.Neutral:
                WallRow(r, Banners, WallLights, 4);
                AgainstNorth(r, Shelves.Concat(new[] { "spear_rack" }).ToArray(), Mathf.Clamp(northLen / 8, 1, 3));
                Scatter(r, new[] { "long_table_candles", "table_bowls", "desk", "small_table_candle", "alchemy_table" }, area > 150 ? 2 : 1, any, allowCenter: true);
                Scatter(r, new[] { "stool", "bench" }, 2, any);
                Scatter(r, Storage, Mathf.Clamp(area / 40, 3, 10), edge);
                Scatter(r, new[] { "straw_cot", "collapsed_bunk" }, area > 120 ? 1 : 0, edge);
                Scatter(r, new[] { "rug_red", "rug_round", "rug_diamond" }, 1, c => InCenter(r, c));
                Scatter(r, new[] { "standing_torch", "candle_stand" }, Mathf.Clamp(area / 120, 1, 3), corner);
                Scatter(r, Bones.Concat(Plants).Concat(new[] { "bottle", "jar", "candle_small" }).ToArray(), area / 45, outer);
                break;

            case RType.Combat:
                WallRow(r, TornBanners, WallLights, 5);
                Scatter(r, new[] { "standing_torch" }, Mathf.Clamp(area / 150, 2, 4), corner);
                Scatter(r, Ruins, Mathf.Clamp(area / 45, 3, 12), outer, allowCenter: false);
                Scatter(r, new[] { "pillar_a", "pillar_c", "pillar_stump" }, area > 250 ? 2 : 0, outer, allowCenter: false);
                Scatter(r, Storage, Mathf.Clamp(area / 80, 1, 5), edge, allowCenter: false);
                Scatter(r, Bones.Concat(Plants).ToArray(), Mathf.Clamp(area / 22, 6, 30), any);
                break;

            case RType.RewardRed:
            case RType.RewardMap:
            {
                WallRow(r, new[] { "banner_red_long", "banner_purple", "wall_shield" }, WallLights, 4);
                // chest di sepertiga atas tengah ruangan, di atas karpet, diapit lilin & patung
                // chest di atas karpet buatan tangan bila ada; kalau tidak, di sepertiga atas tengah ruangan
                var spot = new Vector2(r.Center.x, r.rect.y + r.rect.height * 0.62f);
                if (HandmadeRug(r, out var rugC)) spot = rugC;
                else PlaceAt(r, "rug_red", spot + new Vector2(0f, -1.2f), true);
                PlaceChest(r, comp, spot);
                PlaceNear(r, "candle_stand", spot + new Vector2(-2.5f, 0f));
                PlaceNear(r, "candle_stand", spot + new Vector2(2.5f, 0f));
                PlaceNear(r, "gargoyle_statue", spot + new Vector2(-5f, 1f), 3);
                PlaceNear(r, "gargoyle_statue", spot + new Vector2(5f, 1f), 3);
                if (r.type == RType.RewardMap) { Scatter(r, new[] { "lectern_map", "war_table" }, 2, outer, allowCenter: false); }
                Scatter(r, Storage, 3, edge, allowCenter: false);
                Scatter(r, Bones, Mathf.Clamp(area / 30, 4, 14), outer);
                break;
            }

            case RType.Upgrade:
            {
                WallRow(r, new[] { "banner_blue_long", "wall_shield", "tattered_cloth" }, new[] { "hanging_lantern" }, 4);
                var c = r.Center;
                PlaceAt(r, "rug_rune", c + new Vector2(0f, -1.6f), true);
                PlaceForgePedestal(r, c);
                foreach (var off in new[] { new Vector2(-4f, 2.5f), new Vector2(4f, 2.5f), new Vector2(-4f, -2.5f), new Vector2(4f, -2.5f) }) PlaceAt(r, "green_brazier", c + off);
                AgainstNorth(r, new[] { "shelf_potions", "bookshelf_books" }, 2);
                Scatter(r, new[] { "alchemy_table", "cistern" }, 2, edge, allowCenter: false);
                Scatter(r, Plants, Mathf.Clamp(area / 20, 8, 24), outer);
                break;
            }

            case RType.Boss:
            {
                WallRow(r, new[] { "banner_red_long", "banner_blue_long", "torn_banner" }, WallLights, 4);
                // dua baris pilar simetris, tengah arena bebas
                for (int k = 1; k <= 4; k++)
                {
                    float x = r.rect.x + r.rect.width * k / 5f;
                    PlaceAt(r, "pillar_c", new Vector2(x, r.rect.y + r.rect.height * 0.8f));
                    PlaceAt(r, "pillar_c", new Vector2(x, r.rect.y + r.rect.height * 0.15f));
                }
                Scatter(r, new[] { "standing_torch" }, 4, corner);
                Scatter(r, new[] { "masonry_rubble", "rocks_d", "pillar_stump" }, 5, edge, allowCenter: false);
                Scatter(r, Bones, Mathf.Clamp(area / 25, 10, 30), outer);
                break;
            }

            case RType.Prison:
                BuildPrison(r);
                break;

            case RType.Finish:
                Scatter(r, new[] { "standing_torch" }, 2, corner);
                Scatter(r, Bones, 4, outer);
                break;
        }
    }

    // ---------------------------------------------------------------- start room
    // Prop di posisi dunia yang pasti (akar = tengah bawah). Dipakai ruang start yang disusun tangan.
    private static GameObject PlaceWorld(Room r, string name, string path, Vector2 basePos, bool solid, LightKind light = LightKind.None, int wallOrder = int.MinValue, Vector2? colSize = null)
    {
        var s = LoadSprite(path);
        if (s == null) { Failures.Add("Sprite tidak ada: " + path); return null; }
        float w = s.rect.width / 16f, h = s.rect.height / 16f;
        var go = new GameObject(name);
        go.transform.SetParent(r.parent, false);
        go.transform.position = basePos;
        var sg = go.AddComponent<SortingGroup>();
        if (wallOrder != int.MinValue) sg.sortingOrder = wallOrder;
        var sprGo = new GameObject("Sprite"); sprGo.transform.SetParent(go.transform, false);
        sprGo.transform.localPosition = new Vector3(0f, h / 2f, 0f);
        var sr = sprGo.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sharedMaterial = litMat;
        if (solid)
        {
            var col = go.AddComponent<BoxCollider2D>();
            col.size = colSize ?? new Vector2(w * 0.85f, Mathf.Min(0.8f, h * 0.4f));
            col.offset = new Vector2(0f, col.size.y / 2f);
        }
        if (light != LightKind.None) AddLight(go.transform, light, h);
        return go;
    }

    // Ruang start meniru referensi: dinding belakang tinggi dengan gapura & tangga di tengah, dua obor
    // mangkuk, dua panji salib emas, patung ksatria di atas tugu (kanan), peti kanan atas, tong kiri,
    // batu & lumut di sudut, tengah ruangan kosong. Aset: Tools/gen_start_room.py.
    private static void BuildStartRoom(Room r)
    {
        const string S = "Assets/Sprites/Props/";
        float x0 = r.rect.xMin, x1 = r.rect.xMax, y0 = r.rect.yMin, top = r.rect.yMax; // top = baris dinding utara
        float cx = (x0 + x1) / 2f;
        const float wallH = 4f;                       // acuan posisi prop (dulu tinggi dinding belakang)
        float wallBase = top - wallH;

        // Dinding belakang + gapura, obor mangkuk, dan panji dihapus atas permintaan pemilik (9 Des 2026).
        // Obor dinding asli (Lighting/Torch wall) di ruang ini dinyalakan lagi.
        var lighting = GameObject.Find("Lighting");
        if (lighting != null)
            foreach (Transform t in lighting.transform)
                if (t.name.StartsWith("Torch wall") && t.position.x > x0 && t.position.x < x1 && t.position.y >= wallBase && t.position.y < top + 2f)
                    t.gameObject.SetActive(true);

        // patung ksatria di atas tugu, kanan
        var ped = PlaceWorld(r, "Statue pedestal", S + "statue_pedestal.png", new Vector2(x1 - 1.5f, wallBase - 4.3f), true, LightKind.None, int.MinValue, new Vector2(1.9f, 1.4f));
        var statueSpr = LoadSprite(I + "Knight statue.png");
        var st = new GameObject("Knight statue"); st.transform.SetParent(ped.transform, false);
        st.transform.localPosition = new Vector3(0f, 30f / 16f - 0.15f + statueSpr.rect.height / 32f, 0f);
        var ssr = st.AddComponent<SpriteRenderer>(); ssr.sprite = statueSpr; ssr.sharedMaterial = litMat; ssr.sortingOrder = 1;

        // peti, tong, batu, lumut (posisi relatif terhadap sudut ruangan)
        var items = new (string key, float x, float y)[] {
            ("crate_a", x1 - 5.1f, wallBase - 1.0f), ("supply_crate", x1 - 3.6f, wallBase - 2.3f),
            ("barrel_a", x0 + 0.9f, y0 + 5.0f), ("barrel_open", x0 + 2.4f, y0 + 0.2f),
            ("rocks_b", x0 + 3.2f, wallBase - 1.1f), ("rocks_a", x0 + 1.9f, wallBase - 1.4f), ("rocks_small", x0 + 1.0f, wallBase - 2.2f),
            ("rocks_d", x0 + 1.2f, y0 + 1.4f), ("plant_a", x0 + 1.4f, y0 + 0.3f),
            ("rocks_small", x1 - 2.0f, y0 + 6.6f), ("rock_big", x1 - 1.0f, y0 + 3.2f), ("rocks_mossy", x1 - 1.8f, y0 + 1.6f),
            ("bush", x1 - 4.6f, y0 + 0.2f), ("plant_c", x1 - 2.4f, wallBase - 1.1f), ("rocks_c", x1 - 6.2f, y0 + 0.4f),
        };
        foreach (var it in items)
        {
            var p = Get(it.key);
            PlaceWorld(r, it.key, p.path, new Vector2(it.x, it.y), p.solid);
        }

        // lapisan ungu gelap tipis di atas lantai (di bawah karpet, dinding, dan semua prop)
        var tint = new GameObject("Start floor tint"); tint.transform.SetParent(r.parent, false);
        tint.transform.position = new Vector3(cx, (y0 + top) / 2f, 0f);
        var tsr = tint.AddComponent<SpriteRenderer>(); tsr.sprite = LoadSprite(S + "fx_white.png");
        tsr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Sprite-Unlit-Default t:Material")[0]));
        tsr.color = new Color(0.12f, 0.07f, 0.2f, 0.38f); tsr.sortingOrder = -19;
        tint.transform.localScale = new Vector3((x1 - x0) * 4f, (top - y0) * 4f, 1f); // sprite 4 px @ PPU 16 = 0,25 unit

        // nuansa ungu redup seperti referensi
        var amb = new GameObject("Start ambient"); amb.transform.SetParent(r.parent, false);
        amb.transform.position = new Vector3(cx, (y0 + wallBase) / 2f, 0f);
        var al = amb.AddComponent<Light2D>(); al.lightType = Light2D.LightType.Point; al.shadowsEnabled = false;
        al.color = new Color(0.5f, 0.36f, 0.8f); al.intensity = 0.6f; al.pointLightInnerRadius = 4f; al.pointLightOuterRadius = 15f; al.falloffIntensity = 0.6f;
    }

    // ---------------------------------------------------------------- special objects
    private static void PlaceChest(Room r, DungeonRoom comp, Vector2 world)
    {
        var closed = LoadSprite(R + "red_crystal_chest.png");
        var open = LoadSprite("Assets/Sprites/Props/chest_red_open.png");
        var go = new GameObject("Red Crystal Chest");
        go.transform.SetParent(r.parent, false);
        go.transform.position = new Vector3(Mathf.Round(world.x * 2f) / 2f, Mathf.Floor(world.y) + 0.1f, 0f);
        go.AddComponent<SortingGroup>();
        var sprGo = new GameObject("Sprite"); sprGo.transform.SetParent(go.transform, false);
        sprGo.transform.localPosition = new Vector3(0f, 1f - 0.1f, 0f);
        var sr = sprGo.AddComponent<SpriteRenderer>(); sr.sprite = closed; sr.sharedMaterial = litMat;
        var col = go.AddComponent<BoxCollider2D>(); col.size = new Vector2(1.7f, 0.9f); col.offset = new Vector2(0f, 0.45f);
        var lgo = new GameObject("Glow"); lgo.transform.SetParent(go.transform, false); lgo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        var l = lgo.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.shadowsEnabled = false; l.color = new Color(1f, 0.25f, 0.3f); l.pointLightOuterRadius = 2.6f; l.intensity = 1.2f;
        var chest = go.AddComponent<TreasureChest>();
        var so = new SerializedObject(chest);
        so.FindProperty("chestRenderer").objectReferenceValue = sr;
        so.FindProperty("closedSprite").objectReferenceValue = closed;
        so.FindProperty("openSprite").objectReferenceValue = open;
        so.FindProperty("guardRoom").objectReferenceValue = comp;
        so.FindProperty("rewardPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/NyrCrystalRed.prefab")?.GetComponent<PickupItem>();
        so.FindProperty("openBurst").objectReferenceValue = burstPrefab != null ? burstPrefab.GetComponent<PickupBurst>() : null;
        so.FindProperty("lockedGlow").objectReferenceValue = l;
        so.ApplyModifiedPropertiesWithoutUndo();
        var at = (Vector2Int)floor.WorldToCell(go.transform.position);
        for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) { r.hard.Add(at + new Vector2Int(dx, dy)); r.soft.Add(at + new Vector2Int(dx, dy)); }
    }

    // Meja Tempa Lentera (M6): tugu batu dengan Nyr Crystal melayang. Interaksi upgrade menyusul.
    private static void PlaceForgePedestal(Room r, Vector2 world)
    {
        var go = new GameObject("Meja Tempa Lentera (M6)");
        go.transform.SetParent(r.parent, false);
        go.transform.position = new Vector3(Mathf.Round(world.x * 2f) / 2f, Mathf.Floor(world.y) + 0.1f, 0f);
        go.AddComponent<SortingGroup>();
        var baseSpr = LoadSprite(R + "pillar_stump.png");
        var b = new GameObject("Pedestal"); b.transform.SetParent(go.transform, false); b.transform.localPosition = new Vector3(0f, baseSpr.rect.height / 32f - 0.1f, 0f);
        var bsr = b.AddComponent<SpriteRenderer>(); bsr.sprite = baseSpr; bsr.sharedMaterial = litMat;
        var cry = new GameObject("Crystal"); cry.transform.SetParent(go.transform, false); cry.transform.localPosition = new Vector3(0f, baseSpr.rect.height / 16f + 0.4f, 0f);
        var csr = cry.AddComponent<SpriteRenderer>(); csr.sprite = LoadSprite("Assets/Sprites/Items/item_nyr_crystal.png"); csr.sortingOrder = 1;
        csr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Sprite-Unlit-Default t:Material")[0]));
        var l = cry.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.shadowsEnabled = false; l.color = new Color(0.31f, 0.86f, 0.9f); l.pointLightOuterRadius = 3f; l.intensity = 1.6f;
        var col = go.AddComponent<BoxCollider2D>(); col.size = new Vector2(1.4f, 0.9f); col.offset = new Vector2(0f, 0.45f);
        var at = (Vector2Int)floor.WorldToCell(go.transform.position);
        for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) { r.hard.Add(at + new Vector2Int(dx, dy)); r.soft.Add(at + new Vector2Int(dx, dy)); }
    }

    // Penjara Laras: jeruji melintang ruangan, Laras + tikar jerami di balik jeruji.
    private static void BuildPrison(Room r)
    {
        int barY = r.rect.y + Mathf.RoundToInt(r.rect.height * 0.5f);
        var bars = new GameObject("Prison bars"); bars.transform.SetParent(r.parent, false);
        bars.transform.position = new Vector3(r.rect.x + r.rect.width / 2f, barY, 0f);
        bars.AddComponent<SortingGroup>();
        var sgo = new GameObject("Sprite"); sgo.transform.SetParent(bars.transform, false); sgo.transform.localPosition = new Vector3(0f, 28f / 32f, 0f);
        var sr = sgo.AddComponent<SpriteRenderer>(); sr.sprite = LoadSprite("Assets/Sprites/Props/prison_bars.png"); sr.sharedMaterial = litMat;
        sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(r.rect.width, 28f / 16f);
        var col = bars.AddComponent<BoxCollider2D>(); col.size = new Vector2(r.rect.width, 0.6f); col.offset = new Vector2(0f, 0.3f);
        for (int x = r.rect.xMin; x < r.rect.xMax; x++) for (int y = barY - 1; y <= barY; y++) { r.hard.Add(new Vector2Int(x, y)); r.soft.Add(new Vector2Int(x, y)); }

        var cellCells = r.cells.Where(c => c.y > barY + 1).ToList();
        // Laras di root scene (dipindah pemilik agar tidak ikut terhapus saat build ulang) dipakai apa adanya.
        var laras = GameObject.Find("/Laras (tahanan)");
        if (laras == null)
        {
            laras = new GameObject("Laras (tahanan)"); laras.transform.SetParent(r.parent, false);
            laras.transform.position = new Vector3(r.rect.x + r.rect.width * 0.5f, barY + 2.2f, 0f);
            laras.AddComponent<SortingGroup>();
            var lsr = new GameObject("Sprite"); lsr.transform.SetParent(laras.transform, false); lsr.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var lr = lsr.AddComponent<SpriteRenderer>(); lr.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Laras/spr_laras_down_idle.png").OfType<Sprite>().FirstOrDefault(); lr.sharedMaterial = litMat;
        }
        foreach (var c in cellCells.Where(c => Mathf.Abs(c.x - laras.transform.position.x) < 1.5f && c.y < barY + 4)) { r.hard.Add(c); r.soft.Add(c); }
        Scatter(r, new[] { "straw_cot" }, 1, c => c.y > barY + 1);
        Scatter(r, new[] { "stone_basin", "prison_rubble", "skull_bones" }, 3, c => c.y > barY + 1);
        Scatter(r, new[] { "standing_torch" }, 2, c => c.y < barY - 1 && IsCorner(r, c));
        Scatter(r, Bones, 5, c => c.y < barY - 1);
        WallRow(r, new[] { "tattered_cloth" }, new[] { "hanging_lantern" }, 4);
    }

    // ---------------------------------------------------------------- gates
    private static void BuildGates(List<Room> rooms, Dictionary<Room, DungeonRoom> comps, Transform markers, Transform root)
    {
        Room boss = rooms.FirstOrDefault(r => r.type == RType.Boss);
        foreach (Transform m in markers)
        {
            if (!m.name.StartsWith("Future gate")) continue;
            var c0 = (Vector2Int)floor.WorldToCell(m.position);
            // Arah lorong = arah run tile lorong yang lebih panjang melewati marker (lorong selebar 4 tile).
            int Run(Vector2Int d) { int n = 0; for (var c = c0 + d; corridors.HasTile((Vector3Int)c) && n < 40; c += d) n++; return n; }
            bool ewPassage = Run(Vector2Int.left) + Run(Vector2Int.right) >= Run(Vector2Int.up) + Run(Vector2Int.down);
            // lebar lorong (tegak lurus arah jalan)
            var span = new List<Vector2Int> { c0 };
            Vector2Int step = ewPassage ? Vector2Int.up : Vector2Int.right;
            for (var c = c0 + step; corridors.HasTile((Vector3Int)c); c += step) span.Add(c);
            for (var c = c0 - step; corridors.HasTile((Vector3Int)c); c -= step) span.Add(c);
            int min = span.Min(c => ewPassage ? c.y : c.x), max = span.Max(c => ewPassage ? c.y : c.x);
            int width = max - min + 1;
            var gate = new GameObject("Gate - " + m.name.Replace("Future gate - ", ""));
            gate.transform.SetParent(root, false);
            Vector3 center = ewPassage ? new Vector3(c0.x + 0.5f, min + width / 2f, 0f) : new Vector3(min + width / 2f, c0.y + 0.2f, 0f);
            gate.transform.position = center;
            gate.AddComponent<SortingGroup>();
            var barsGo = new GameObject("Bars"); barsGo.transform.SetParent(gate.transform, false);
            var sr = barsGo.AddComponent<SpriteRenderer>(); sr.sharedMaterial = litMat; sr.drawMode = SpriteDrawMode.Tiled;
            if (ewPassage) { sr.sprite = LoadSprite("Assets/Sprites/Props/gate_bars_side.png"); sr.size = new Vector2(6f / 16f, width); barsGo.transform.localPosition = new Vector3(0f, 0.3f, 0f); }
            else { sr.sprite = LoadSprite("Assets/Sprites/Props/gate_bars_front.png"); sr.size = new Vector2(width, 2f); barsGo.transform.localPosition = new Vector3(0f, 1f, 0f); }
            var col = gate.AddComponent<BoxCollider2D>();
            col.size = ewPassage ? new Vector2(0.6f, width) : new Vector2(width, 0.6f);
            col.offset = ewPassage ? Vector2.zero : new Vector2(0f, 0.3f);
            var dg = gate.AddComponent<DungeonGate>();
            var so = new SerializedObject(dg);
            so.FindProperty("bars").objectReferenceValue = sr;
            so.FindProperty("blocker").objectReferenceValue = col;
            if (m.name.Contains("boss") && boss != null) so.FindProperty("lockRoom").objectReferenceValue = comps[boss];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Jeruji penjara Laras: terbuka setelah arena boss bersih (GDD: reward boss = pintu tahanan).
        var prisonBars = GameObject.Find("Interior Props/Laras prison/Prison bars");
        if (prisonBars != null && boss != null)
        {
            var pg = prisonBars.AddComponent<DungeonGate>();
            var pso = new SerializedObject(pg);
            pso.FindProperty("bars").objectReferenceValue = prisonBars.GetComponentInChildren<SpriteRenderer>();
            pso.FindProperty("blocker").objectReferenceValue = prisonBars.GetComponent<BoxCollider2D>();
            pso.FindProperty("requireClearedRoom").objectReferenceValue = comps[boss];
            pso.FindProperty("openRadius").floatValue = 3f;
            pso.ApplyModifiedPropertiesWithoutUndo();
        }

        // Gerbang finis: di mulut lorong antara arena boss dan ruang finis.
        Room finish = rooms.FirstOrDefault(r => r.type == RType.Finish);
        if (finish != null && boss != null)
        {
            var door = finish.doors.OrderBy(d => d.x).ToList();
            int x = door.Min(d => d.x) - 1;
            int minY = door.Min(d => d.y), maxY = door.Max(d => d.y), h = maxY - minY + 1;
            var fg = new GameObject("Finish Gate"); fg.transform.SetParent(root, false);
            fg.transform.position = new Vector3(x + 0.5f, minY + h / 2f, 0f);
            fg.AddComponent<SortingGroup>();
            var vg = new GameObject("Veil"); vg.transform.SetParent(fg.transform, false);
            var vsr = vg.AddComponent<SpriteRenderer>(); vsr.sprite = LoadSprite("Assets/Sprites/Props/finish_veil.png"); vsr.drawMode = SpriteDrawMode.Tiled; vsr.size = new Vector2(0.75f, h);
            vsr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Sprite-Unlit-Default t:Material")[0]));
            var block = fg.AddComponent<BoxCollider2D>(); block.size = new Vector2(0.6f, h);
            var trig = fg.AddComponent<BoxCollider2D>(); trig.isTrigger = true; trig.size = new Vector2(1.2f, h);
            var lgo = new GameObject("Glow"); lgo.transform.SetParent(fg.transform, false);
            var l = lgo.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.shadowsEnabled = false; l.color = new Color(0.75f, 0.35f, 1f); l.pointLightOuterRadius = 3.5f; l.intensity = 1.5f;
            var fgc = fg.AddComponent<FinishGate>();
            var so = new SerializedObject(fgc);
            so.FindProperty("requiredClearRoom").objectReferenceValue = comps[boss];
            so.FindProperty("veil").objectReferenceValue = vsr;
            so.FindProperty("blocker").objectReferenceValue = block;
            so.FindProperty("finishTrigger").objectReferenceValue = trig;
            so.FindProperty("glow").objectReferenceValue = l;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
