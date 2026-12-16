using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Perluasan Dungeon Kastel (14 Des 2026) dari denah merah pemilik:
//  - Cabang bawah: lorong dari ujung bawah combat 4 -> South room 1..5 -> naik ke sisi selatan Safe Room.
//  - Ruang tangga (Stairs room) di kanan ruang finis: akhir dungeon, turun ke lantai berikutnya.
// Data sel dihitung dari screenshot (5,23 px/tile) oleh skrip di luar project. Menu ini hanya menambah;
// bila "Stairs room" sudah ada di Room markers, builder menolak berjalan dua kali.
public static class DungeonExtensionBuilder
{
    // y,x0,x1,jenis (0 = ruangan -> Floor, 1 = lorong -> Corridors). x1 inklusif.
    public const string Cells = "-54,83,96,0;-53,83,96,0;-52,83,96,0;-51,83,96,0;-51,129,136,0;-50,83,96,0;-50,106,136,0;-49,83,96,0;-49,106,136,0;-48,83,96,0;-48,106,136,0;-47,83,96,0;-47,106,136,0;-46,83,96,0;-46,105,136,0;-45,65,76,0;-45,83,96,0;-45,103,136,0;-44,65,76,0;-44,103,118,0;-44,128,134,0;-44,77,96,1;-43,65,76,0;-43,103,118,0;-43,128,134,0;-43,77,96,1;-42,63,76,0;-42,77,96,1;-42,103,110,1;-42,128,134,1;-41,63,76,0;-41,77,96,1;-41,103,110,1;-41,128,134,1;-40,63,76,0;-40,77,96,1;-40,103,110,1;-40,128,134,1;-39,63,76,0;-39,88,96,0;-39,103,110,0;-39,124,134,0;-38,63,76,0;-38,88,110,0;-38,124,134,0;-37,63,76,0;-37,88,110,0;-37,124,134,0;-36,63,76,0;-36,88,110,0;-36,124,134,0;-35,63,76,0;-35,88,110,0;-35,124,134,0;-34,63,76,0;-34,88,110,0;-34,124,134,0;-33,63,76,0;-33,88,110,0;-33,124,134,0;-32,64,76,0;-32,88,96,0;-32,124,134,0;-31,88,96,0;-31,124,134,0;-31,67,73,1;-30,124,134,0;-30,67,73,1;-29,124,134,0;-29,67,73,1;-28,124,134,0;-28,67,73,1;-27,67,73,1;-27,128,134,1;-26,67,73,1;-26,128,134,1;-25,67,73,1;-25,128,134,1;-24,67,73,1;-24,128,134,1;-23,128,134,1;-22,128,134,1;-15,200,220,0;-14,200,220,0;-13,200,225,0;-12,200,225,0;-11,200,225,0;-10,200,225,0;-10,190,199,1;-9,200,225,0;-9,190,199,1;-8,200,225,0;-8,188,199,1;-7,200,225,0;-7,188,199,1;-6,200,225,0;-6,188,199,1;-5,200,225,0;-5,188,199,1;-4,200,225,0;-4,188,199,1;-3,200,225,0;-2,200,220,0;-1,200,220,0;0,200,220,0";
    private const string Torches = "120.50,-44.07;126.50,-44.07;112.50,-42.07;78.50,-39.07;84.50,-39.07;98.50,-32.07;104.50,-32.07;65.50,-31.07;75.50,-31.07;89.50,-30.07;95.50,-30.07;125.50,-27.07;189.50,-3.07;195.50,-3.07;222.50,-2.07;201.50,0.93;207.50,0.93;213.50,0.93;219.50,0.93";
    // nama,x0,y0,x1,y1 (x1/y1 eksklusif)
    private const string Rooms = "South room 1,63,-45,77,-31;South room 2,88,-39,111,-30;South room 3,83,-54,97,-44;South room 4,103,-51,137,-42;South room 5,124,-39,135,-27;Stairs room,200,-15,226,1";

    private static readonly string[] WallNames = { "Facing stone A", "Facing stone B", "Facing stone moss", "Upper buttress", "Front stone A", "Front stone B", "Lower buttress", "Left rampart", "Right rampart", "Corner coping", "Narrow wall cap" };

    [MenuItem("Dungeon/Build South Branch and Stairs Room")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Hentikan Play Mode dulu."); return; }
        var markers = GameObject.Find("Room markers");
        if (markers == null) { Debug.LogError("Room markers tidak ditemukan."); return; }
        if (markers.transform.Find("Stairs room") != null) { Debug.LogWarning("Perluasan sudah pernah dibangun."); return; }

        Tilemap floor = GameObject.Find("Floor").GetComponent<Tilemap>();
        Tilemap corridors = GameObject.Find("Corridors").GetComponent<Tilemap>();
        Tilemap walls = GameObject.Find("Solid walls").GetComponent<Tilemap>();
        Undo.RegisterCompleteObjectUndo(new Object[] { floor, corridors, walls }, "Dungeon extension");

        var wallTile = new Dictionary<string, TileBase>();
        foreach (string n in WallNames) {
            wallTile[n] = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Tilemap/DungeonKastel/Original Masonry/" + n + ".asset");
            if (wallTile[n] == null) { Debug.LogError("Tile dinding hilang: " + n); return; }
        }
        var blok = new Dictionary<string, TileBase>();
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath("Assets/Tilemap/DungeonKastel/Original Masonry/Blok floor tiles.asset")) {
            if (o is TileBase tb) { blok[tb.name] = tb; }
        }

        // 1. lantai & lorong baru (pola Blok sama dengan lantai lama: (x mod 12)-(y mod 12))
        var added = new HashSet<Vector2Int>();
        foreach (string part in Cells.Split(';')) {
            string[] v = part.Split(',');
            int y = int.Parse(v[0]), x0 = int.Parse(v[1]), x1 = int.Parse(v[2]); bool corridor = v[3] == "1";
            for (int x = x0; x <= x1; x++) {
                var p = new Vector3Int(x, y, 0);
                walls.SetTile(p, null);
                TileBase t = blok["Blok " + Mod(x, 12).ToString("00") + "-" + Mod(y, 12).ToString("00")];
                (corridor ? corridors : floor).SetTile(p, t);
                added.Add(new Vector2Int(x, y));
            }
        }

        // 2. dinding di sekeliling area baru (dan susun ulang tile dinding lama yang bersebelahan)
        System.Func<int, int, bool> walk = (x, y) => {
            var p = new Vector3Int(x, y, 0);
            return !walls.HasTile(p) && (floor.HasTile(p) || corridors.HasTile(p));
        };
        var cand = new HashSet<Vector2Int>();
        foreach (Vector2Int c in added)
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++) {
                    var n = new Vector2Int(c.x + dx, c.y + dy);
                    if (!walk(n.x, n.y)) { cand.Add(n); }
                }
        foreach (Vector2Int k in cand) {
            bool u = walk(k.x, k.y + 1), d = walk(k.x, k.y - 1), l = walk(k.x - 1, k.y), r = walk(k.x + 1, k.y);
            string t;
            if (u && d) t = "Narrow wall cap";
            else if (d) t = (l || r || Mod(k.x, 8) == 0) ? "Upper buttress" : new[] { "Facing stone A", "Facing stone B", "Facing stone moss" }[Mod(k.x, 3)];
            else if (u) t = (l || r || Mod(k.x, 8) == 0) ? "Lower buttress" : (Mod(k.x, 2) == 0 ? "Front stone A" : "Front stone B");
            else if (r) t = "Left rampart";
            else if (l) t = "Right rampart";
            else t = "Corner coping";
            walls.SetTile((Vector3Int)k, wallTile[t]);
        }
        floor.CompressBounds(); corridors.CompressBounds(); walls.CompressBounds();

        // Collider gabungan dinding tidak selalu ikut berubah saat tile diganti lewat skrip.
        var tc = walls.GetComponent<TilemapCollider2D>();
        tc.enabled = false; tc.enabled = true; tc.ProcessTilemapChanges();
        var comp = walls.GetComponent<CompositeCollider2D>(); if (comp != null) { comp.GenerateGeometry(); }

        // 3. penanda ruangan, trigger DungeonRoom, grup Interior Manual
        Transform roomsRoot = GameObject.Find("Dungeon Rooms").transform, manual = GameObject.Find("Interior Manual").transform;
        foreach (string part in Rooms.Split(';')) {
            string[] v = part.Split(',');
            var r = new RectInt(int.Parse(v[1]), int.Parse(v[2]), int.Parse(v[3]) - int.Parse(v[1]), int.Parse(v[4]) - int.Parse(v[2]));
            var m = new GameObject(v[0]); Undo.RegisterCreatedObjectUndo(m, "marker"); m.transform.SetParent(markers.transform, false); m.transform.position = r.center;
            var g = new GameObject(v[0]); Undo.RegisterCreatedObjectUndo(g, "manual"); g.transform.SetParent(manual, false);
            var dr = new GameObject(v[0]); Undo.RegisterCreatedObjectUndo(dr, "room"); dr.transform.SetParent(roomsRoot, false); dr.transform.position = r.center;
            var box = dr.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = r.size;
            var so = new SerializedObject(dr.AddComponent<DungeonRoom>());
            so.FindProperty("type").enumValueIndex = (int)(v[0] == "Stairs room" ? DungeonRoom.RoomType.Finish : DungeonRoom.RoomType.Neutral);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 4. obor dinding (prefab yang sama dengan obor lorong)
        Transform torches = GameObject.Find("Corridor Torches").transform;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Torch wall.prefab");
        Vector3 scale = torches.childCount > 0 ? torches.GetChild(0).localScale : Vector3.one;
        int ti = 0;
        foreach (string part in Torches.Split(';')) {
            string[] v = part.Split(',');
            var t = (GameObject)PrefabUtility.InstantiatePrefab(prefab, torches);
            Undo.RegisterCreatedObjectUndo(t, "torch");
            t.name = "South torch " + (++ti).ToString("00");
            t.transform.position = new Vector3(float.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture), 0f);
            t.transform.localScale = scale;
        }

        // 5. tangga turun di ruang tangga + titik finis dipindah ke sana
        string stairPath = AssetDatabase.FindAssets("008_Stair_Arch t:Sprite").Select(g => AssetDatabase.GUIDToAssetPath(g)).OrderBy(x => x).FirstOrDefault();
        Vector2 stairsBase = new Vector2(213f, -1f);
        if (stairPath != null) {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(stairPath);
            var go = new GameObject("Stairs down (next floor)"); Undo.RegisterCreatedObjectUndo(go, "stairs");
            go.transform.SetParent(manual.Find("Stairs room"), true);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s;
            var lit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
            if (lit != null) { sr.sharedMaterial = lit; }
            go.transform.position = new Vector3(stairsBase.x, stairsBase.y + s.bounds.extents.y - s.bounds.center.y, 0f);
        }
        var fg = Object.FindAnyObjectByType<FinishGate>();
        if (fg != null) {
            var so = new SerializedObject(fg);
            var trig = so.FindProperty("finishTrigger").objectReferenceValue as BoxCollider2D;
            if (trig != null) {
                Undo.RecordObject(trig, "finish trigger");
                Vector2 local = fg.transform.InverseTransformPoint(new Vector3(stairsBase.x, stairsBase.y - 1.5f, 0f));
                trig.offset = local; trig.size = new Vector2(4f, 2f);
            }
        }

        EditorSceneManager.MarkSceneDirty(floor.gameObject.scene);
        Debug.Log("Perluasan dibangun: " + added.Count + " sel lantai/lorong, " + cand.Count + " sel dinding, " + ti + " obor.");
    }

    private static int Mod(int a, int m) => ((a % m) + m) % m;
}
