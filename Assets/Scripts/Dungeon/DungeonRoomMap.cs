using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Mengelompokkan lantai ruangan yang tersambung. Tile lorong memisahkan dua ruangan.
public static class DungeonRoomMap
{
    private static readonly Dictionary<Vector3Int, int> rooms = new Dictionary<Vector3Int, int>();
    private static readonly Vector3Int[] neighbours = {
        Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right,
    };
    private static Tilemap floor;

    public static bool IsAvailable => floor != null;

    public static void Prepare() {
        if (IsAvailable) { return; }

        Tilemap roomFloor = GameObject.Find("Floor")?.GetComponent<Tilemap>();
        Tilemap corridors = GameObject.Find("Corridors")?.GetComponent<Tilemap>();
        Tilemap walls = GameObject.Find("Solid walls")?.GetComponent<Tilemap>();
        if (roomFloor == null || corridors == null || walls == null) { return; }

        floor = roomFloor;
        rooms.Clear();
        var pending = new Queue<Vector3Int>();
        int roomId = 0;
        foreach (Vector3Int cell in floor.cellBounds.allPositionsWithin) {
            if (!AddRoomCell(cell, roomId + 1, corridors, walls)) { continue; }
            roomId++;
            pending.Enqueue(cell);
            while (pending.Count > 0) {
                Vector3Int current = pending.Dequeue();
                foreach (Vector3Int offset in neighbours) {
                    Vector3Int next = current + offset;
                    if (AddRoomCell(next, roomId, corridors, walls)) { pending.Enqueue(next); }
                }
            }
        }
    }

    private static bool AddRoomCell(Vector3Int cell, int roomId, Tilemap corridors, Tilemap walls) {
        if (rooms.ContainsKey(cell) || !floor.HasTile(cell)) { return false; }
        Vector3 center = floor.GetCellCenterWorld(cell);
        if (corridors.HasTile(corridors.WorldToCell(center)) || walls.HasTile(walls.WorldToCell(center))) {
            return false;
        }
        rooms.Add(cell, roomId);
        return true;
    }

    // 0 berarti posisi di lorong atau di luar lantai ruangan.
    public static int RoomAt(Vector2 position) {
        return IsAvailable && rooms.TryGetValue(floor.WorldToCell(position), out int id) ? id : 0;
    }

    public static int SpawnRoomAt(Vector2 position) {
        int roomId = RoomAt(position);
        if (roomId != 0 || !IsAvailable) { return roomId; }

        // Penjaga yang ditempatkan di lorong terikat ke ruangan terdekat.
        float nearestDistance = float.PositiveInfinity;
        foreach (var pair in rooms) {
            float distance = ((Vector2)floor.GetCellCenterWorld(pair.Key) - position).sqrMagnitude;
            if (distance >= nearestDistance) { continue; }
            nearestDistance = distance;
            roomId = pair.Value;
        }
        return roomId;
    }
}
