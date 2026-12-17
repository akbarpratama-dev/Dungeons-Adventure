using System;
using UnityEngine;

// Roster disimpan di scene agar musuh yang berpindah ruangan tetap dihitung di jalur asal.
public sealed class ForgeRouteProgress : MonoBehaviour
{
    [Serializable]
    private sealed class Route
    {
        public EnemyHealth[] enemies;
        [Min(0)] public int minimumNyr;
        [NonSerialized] public int remaining;
        [NonSerialized] public int droppedNyr;
        [NonSerialized] public bool granted;
        public bool Cleared => enemies != null && enemies.Length > 0 && remaining == 0;
    }

    [SerializeField] private Route upper = new Route { minimumNyr = 17 };
    [SerializeField] private Route lower = new Route { minimumNyr = 15 };
    [SerializeField] private Route north = new Route { minimumNyr = 25 };

    private void Awake() {
        Track(upper);
        Track(lower);
        Track(north);
    }

    private void Track(Route route) {
        if (route.enemies == null) return;
        var tracked = new System.Collections.Generic.HashSet<EnemyHealth>();
        foreach (EnemyHealth enemy in route.enemies) {
            if (!enemy || !tracked.Add(enemy)) continue;
            route.remaining++;
            EnemyDrop drop = enemy.GetComponent<EnemyDrop>();
            enemy.OnDied += () => {
                route.remaining--;
                if (drop) route.droppedNyr += drop.LastCrystalAmount;
                if (route != north) Grant(route);
            };
        }
    }

    private static void Grant(Route route) {
        ResourceManager resources = ResourceManager.Instance;
        if (route.granted || !route.Cleared || !resources) return;
        route.granted = true;
        int bonus = Mathf.Max(0, route.minimumNyr - route.droppedNyr);
        if (bonus > 0) resources.AddCrystals(bonus);
    }

    public void OnVisit() {
        Grant(upper);
        Grant(lower);
        Grant(north);
    }

    public int[] Capture() {
        var values = new System.Collections.Generic.List<int>(9);
        foreach (var route in new[] { upper, lower, north }) {
            values.Add(route.remaining);
            values.Add(route.droppedNyr);
            values.Add(route.granted ? 1 : 0);
        }
        return values.ToArray();
    }

    public void Restore(int[] values) {
        // Older checkpoints have two spent-quota fields ahead of the three routes.
        int index = values.Length == 11 ? 2 : 0;
        foreach (var route in new[] { upper, lower, north }) {
            route.remaining = values[index++];
            route.droppedNyr = values[index++];
            route.granted = values[index++] != 0;
        }
    }
}
