using UnityEngine;

public enum ForgeStat { Vitality, PowerSlash, EnergyReserve }

// Definisi satu upgrade Meja Tempa Lentera (brief v2). Hanya data: level pemain disimpan di
// ForgeUpgradeManager, aset ini tidak pernah diubah saat bermain.
[CreateAssetMenu(menuName = "Dungeon Survivor/Forge Upgrade", fileName = "Upgrade_")]
public class ForgeUpgradeData : ScriptableObject
{
    [Tooltip("ID tetap: vitality, power_slash, energy_reserve.")]
    public string id = "vitality";
    public ForgeStat stat = ForgeStat.Vitality;
    public string displayName = "Vitalitas";
    [TextArea] public string description = "Tambah 1 Heart maksimum dan isi 1 Heart.";
    public Sprite icon;

    [Tooltip("Nilai stat per level. Index 0 = Lv. 1 (default), index terakhir = level maksimum.")]
    public float[] levelValues = { 5f, 6f, 7f };
    [Tooltip("Harga per transisi. Index 0 = Lv. 1 -> Lv. 2, index 1 = Lv. 2 -> Lv. 3.")]
    public int[] costs = { 15, 20 };

    [Tooltip("Label stat di UI, misalnya 'Max Heart' atau 'Damage'.")]
    public string statLabel = "Max Heart";
    [Tooltip("Format angka: {0} = nilai. Contoh '{0}' atau '{0}%'.")]
    public string valueFormat = "{0}";
    [Tooltip("Nilai ditampilkan x100 (pengali damage 1.2 -> 120).")]
    public bool showAsPercent;

    public int MaxLevel => levelValues != null ? levelValues.Length : 1;

    public float ValueAt(int level) {
        int i = Mathf.Clamp(level - 1, 0, levelValues.Length - 1);
        return levelValues[i];
    }

    // Harga untuk naik dari `level` ke level+1. -1 = sudah maksimum.
    public int CostFrom(int level) {
        int i = level - 1;
        return i >= 0 && i < costs.Length && level < MaxLevel ? costs[i] : -1;
    }

    public string FormatValue(int level) {
        float v = ValueAt(level);
        if (showAsPercent) { v *= 100f; }
        return string.Format(valueFormat, Mathf.RoundToInt(v));
    }
}
