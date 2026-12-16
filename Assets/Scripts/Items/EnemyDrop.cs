using UnityEngine;

// Satu roll saat musuh reguler mati (GDD 7.3): Nyr Crystal atau Heart Pickup, tidak pernah keduanya.
// Jika Heart Arka penuh dan roll menghasilkan Heart, drop diganti Nyr Crystal (GDD 7.2).
public class EnemyDrop : MonoBehaviour
{
    [SerializeField] private PickupItem crystalPrefab;
    [SerializeField] private PickupItem heartPrefab;
    [SerializeField, Range(0f, 1f)] private float crystalChance = 0.75f;

    public int LastCrystalAmount { get; private set; }

    public void Drop() {
        bool crystal = Random.value < crystalChance;
        PlayerHealth health = PlayerHealth.Instance;
        if (!crystal && health != null && health.IsFull) { crystal = true; }

        PickupItem prefab = crystal ? crystalPrefab : heartPrefab;
        LastCrystalAmount = prefab ? prefab.CrystalAmount : 0;
        if (prefab == null) { return; }
        var item = Instantiate(prefab, transform.position, Quaternion.identity);
        if (LastCrystalAmount > 0 && CheckpointRun.Current) {
            item.Source = GetComponent<EnemyHealth>().SpawnId;
            CheckpointRun.Current.Data.pending.Add(item.Source);
        }
    }

    public void RestoreCrystal(string id) {
        Instantiate(crystalPrefab, transform.position, Quaternion.identity).Source = id;
    }
}
