using System;
using System.Collections.Generic;
using UnityEngine;

public enum ForgeResult { Success, NotEnoughCrystals, MaxLevel, HeartFull, PlayerInvalid, UnknownUpgrade, Busy, NoRouteUpgrade }

// Logika Meja Tempa Lentera (brief v2): validasi, potong Nyr Crystal, terapkan efek, simpan level.
// State hidup selama satu run (scene). Muat ulang scene = run baru = semua kembali ke Lv. 1.
// UI hanya membaca dari sini; tidak ada level atau saldo yang disimpan di UI.
public class ForgeUpgradeManager : MonoBehaviour
{
    [SerializeField] private ForgeUpgradeData[] upgrades;
    [SerializeField] private int recoveryCost = 6;
    [SerializeField] private ForgeRouteProgress routeProgress;

    private readonly Dictionary<string, int> levels = new Dictionary<string, int>();
    private bool busy;

    // Dipanggil setelah transaksi berhasil (id upgrade, atau "recovery").
    public event Action<string> OnPurchased;

    public IReadOnlyList<ForgeUpgradeData> Upgrades => upgrades;
    public int RemainingUpgrades => routeProgress ? routeProgress.Remaining : -1;

    public void OnVisit() { if (routeProgress) routeProgress.OnVisit(); }

    public int RecoveryCost => recoveryCost;
    public int Crystals => ResourceManager.Instance != null ? ResourceManager.Instance.Crystals : 0;

    private void Awake() {
        foreach (ForgeUpgradeData u in upgrades) {
            if (u != null && !levels.ContainsKey(u.id)) { levels[u.id] = 1; }
        }
    }

    public ForgeUpgradeData Get(string id) {
        foreach (ForgeUpgradeData u in upgrades) { if (u != null && u.id == id) { return u; } }
        return null;
    }

    public int LevelOf(string id) => levels.TryGetValue(id, out int l) ? l : 1;

    // Cek tanpa mengubah apa pun (dipakai UI untuk status tombol).
    public ForgeResult CanUpgrade(string id) {
        ForgeUpgradeData u = Get(id);
        if (u == null) { return ForgeResult.UnknownUpgrade; }
        if (!PlayerValid()) { return ForgeResult.PlayerInvalid; }
        int cost = u.CostFrom(LevelOf(id));
        if (cost < 0) { return ForgeResult.MaxLevel; }
        if (routeProgress && !routeProgress.CanSpend(LevelOf(id))) { return ForgeResult.NoRouteUpgrade; }
        if (Crystals < cost) { return ForgeResult.NotEnoughCrystals; }
        return ForgeResult.Success;
    }

    public ForgeResult CanRecover() {
        if (!PlayerValid()) { return ForgeResult.PlayerInvalid; }
        if (PlayerHealth.Instance.IsFull) { return ForgeResult.HeartFull; }
        if (Crystals < recoveryCost) { return ForgeResult.NotEnoughCrystals; }
        return ForgeResult.Success;
    }

    public int MissingCrystalsFor(string id) {
        ForgeUpgradeData u = Get(id);
        int cost = u != null ? u.CostFrom(LevelOf(id)) : -1;
        return cost < 0 ? 0 : Mathf.Max(0, cost - Crystals);
    }

    public int MissingCrystalsForRecovery() => Mathf.Max(0, recoveryCost - Crystals);

    // Satu panggilan = paling banyak satu level. Validasi -> bayar -> terapkan, atau tidak sama sekali.
    public ForgeResult TryUpgrade(string id) {
        if (busy) { return ForgeResult.Busy; }
        busy = true;
        try {
            ForgeResult check = CanUpgrade(id);
            if (check != ForgeResult.Success) { return check; }
            ForgeUpgradeData u = Get(id);
            int from = LevelOf(id);
            int cost = u.CostFrom(from);
            if (!ResourceManager.Instance.TrySpendCrystals(cost)) { return ForgeResult.NotEnoughCrystals; }
            if (routeProgress) routeProgress.Spend(from);
            levels[id] = from + 1;
            ApplyStat(u, from + 1);
            OnPurchased?.Invoke(id);
            return ForgeResult.Success;
        } finally {
            busy = false;
        }
    }

    public ForgeResult TryRecover() {
        if (busy) { return ForgeResult.Busy; }
        busy = true;
        try {
            ForgeResult check = CanRecover();
            if (check != ForgeResult.Success) { return check; }
            if (!ResourceManager.Instance.TrySpendCrystals(recoveryCost)) { return ForgeResult.NotEnoughCrystals; }
            PlayerHealth.Instance.HealToFull();
            OnPurchased?.Invoke("recovery");
            return ForgeResult.Success;
        } finally {
            busy = false;
        }
    }

    private static bool PlayerValid() =>
        PlayerHealth.Instance != null && !PlayerHealth.Instance.IsDead && ResourceManager.Instance != null;

    // Nilai selalu dihitung dari level (mutlak), jadi efek tidak pernah tertumpuk dua kali.
    private static void ApplyStat(ForgeUpgradeData u, int toLevel) {
        switch (u.stat) {
            case ForgeStat.Vitality: {
                PlayerHealth hp = PlayerHealth.Instance;
                int delta = Mathf.RoundToInt(u.ValueAt(toLevel)) - hp.Max;
                if (delta > 0) { hp.IncreaseMaxHealth(delta, 1); }
                break;
            }
            case ForgeStat.PowerSlash: {
                if (PlayerController.Instance == null) { break; }
                foreach (DamageSource ds in PlayerController.Instance.GetComponentsInChildren<DamageSource>(true)) {
                    ds.SetDamageMultiplier(u.ValueAt(toLevel));
                }
                break;
            }
            case ForgeStat.EnergyReserve:
                if (PlayerStamina.Instance != null) { PlayerStamina.Instance.SetMaxStamina(u.ValueAt(toLevel)); }
                break;
        }
    }

    public void RestoreUpgrade(string id) {
        var item = Get(id);
        if (!item || LevelOf(id) >= item.MaxLevel) return;
        ApplyStat(item, ++levels[id]);
    }
}
