using System;
using UnityEngine;

// Jumlah Nyr Crystal yang dibawa Arka (GDD 7.1). Dipakai HUD dan Meja Tempa Lentera.
public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [SerializeField] private int startingCrystals = 0;

    public int Crystals { get; private set; }

    // (jumlah sekarang)
    public event Action<int> OnCrystalsChanged;

    private void Awake() {
        Instance = this;
        Crystals = startingCrystals;
    }

    private void Start() {
        OnCrystalsChanged?.Invoke(Crystals);
    }

    public void AddCrystals(int amount) {
        if (amount <= 0) { return; }
        Crystals += amount;
        OnCrystalsChanged?.Invoke(Crystals);
    }

    // Untuk Meja Tempa Lentera (M6).
    public bool TrySpendCrystals(int amount) {
        if (Crystals < amount) { return false; }
        Crystals -= amount;
        OnCrystalsChanged?.Invoke(Crystals);
        return true;
    }
}
