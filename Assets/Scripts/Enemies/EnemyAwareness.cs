using UnityEngine;

// Memasuki ruang asal membangunkan musuh. Setelah itu target dikunci sepanjang pengejaran.
public class EnemyAwareness : MonoBehaviour
{
    [Tooltip("Titik mata relatif ke pivot musuh.")]
    [SerializeField] private Vector2 eyeOffset = new Vector2(0f, 0.6f);

    private int spawnRoomId;
    private DungeonRoom spawnRoom;
    private bool aggro;
    private bool spawnedInCorridor;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[16];

    private void Start() {
        DungeonRoomMap.Prepare();
        spawnRoomId = DungeonRoomMap.SpawnRoomAt(transform.position);
        spawnedInCorridor = DungeonRoomMap.IsAvailable && spawnRoomId != 0 &&
            DungeonRoomMap.RoomAt(transform.position) == 0;
        if (!DungeonRoomMap.IsAvailable) { spawnRoom = DungeonRoom.At(transform.position); }
    }

    private bool PlayerEnteredSpawnRoom(Transform player) {
        if (spawnRoomId != 0) { return DungeonRoomMap.RoomAt(player.position) == spawnRoomId; }
        return spawnRoom != null && spawnRoom.Contains(player.position);
    }

    // Jalur selebar `radius` dari `from` ke Arka bebas dari dinding & objek padat (peti, patung, ...)?
    // Dipakai sebelum menyerang: Slime menerjang, Goblin menebas, Mage menembak.
    public bool HasClearLine(Vector2 from, Transform player, float radius) {
        Vector2 to = (Vector2)player.position - from;
        float dist = to.magnitude;
        if (dist < 0.01f) { return true; }
        int n = Physics2D.CircleCast(from, radius, to / dist, ContactFilter2D.noFilter, hits, dist);
        for (int i = 0; i < n; i++) {
            Collider2D c = hits[i].collider;
            if (c.transform.IsChildOf(transform)) { continue; }
            if (EnemyNavGrid.IsStaticObstacle(c) && c.gameObject.layer == 0) { return false; }
        }
        return true;
    }

    public Vector2 Eye => (Vector2)transform.position + eyeOffset;

    // Dipanggil AI tiap frame. Mengembalikan apakah musuh sedang mengincar Arka.
    public bool Tick(Transform player, float corridorDetectionRange = 0f) {
        if (player == null || (PlayerHealth.Instance != null && PlayerHealth.Instance.IsDead)) {
            aggro = false;
            return false;
        }
        if (!aggro) {
            aggro = PlayerEnteredSpawnRoom(player) ||
                (spawnedInCorridor && corridorDetectionRange > 0f &&
                DungeonRoomMap.RoomAt(player.position) == 0 &&
                ((Vector2)(player.position - transform.position)).sqrMagnitude <= corridorDetectionRange * corridorDetectionRange &&
                HasClearLine(transform.position, player, 0.1f));
        }
        return aggro;
    }
}
