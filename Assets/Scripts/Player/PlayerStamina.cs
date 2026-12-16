using System;
using UnityEngine;

// Daya / Stamina (GDD 6.3). Dipakai untuk Tebasan dan Dodge.
public class PlayerStamina : MonoBehaviour
{
    public static PlayerStamina Instance { get; private set; }

    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float attackCost = 20f;
    [SerializeField] private float dodgeCost = 30f;
    [SerializeField] private float regenPerSecond = 25f;
    [SerializeField] private float regenDelay = 1f;

    public float Current { get; private set; }
    public float Max => maxStamina;
    public float AttackCost => attackCost;
    public float DodgeCost => dodgeCost;

    // (current, max)
    public event Action<float, float> OnStaminaChanged;
    public event Action OnInsufficientStamina;

    private float lastUseTime = -999f;

    private void Awake() {
        Instance = this;
        Current = maxStamina;
    }

    private void Start() {
        OnStaminaChanged?.Invoke(Current, maxStamina);
    }

    private void Update() {
        if (Current >= maxStamina || Time.time < lastUseTime + regenDelay) { return; }
        Restore(regenPerSecond * Time.deltaTime);
    }

    public void Restore(float amount) {
        if (amount <= 0f || Current >= maxStamina) { return; }
        Current = Mathf.Min(maxStamina, Current + amount);
        OnStaminaChanged?.Invoke(Current, maxStamina);
    }

    // Mengurangi Daya jika cukup. Jika tidak cukup, aksi tidak boleh terjadi.
    public bool TryUse(float cost) {
        if (Current < cost) {
            OnInsufficientStamina?.Invoke();
            return false;
        }
        Current -= cost;
        lastUseTime = Time.time;
        OnStaminaChanged?.Invoke(Current, maxStamina);
        return true;
    }

    // Cadangan Stamina (Meja Tempa Lentera v2): hanya kapasitas yang naik. Daya saat ini tetap,
    // lalu dibatasi ke maksimum baru; regenerasi biasa yang mengisi sisanya.
    public void SetMaxStamina(float newMax) {
        if (newMax <= 0f) { return; }
        maxStamina = newMax;
        Current = Mathf.Min(Current, maxStamina);
        OnStaminaChanged?.Invoke(Current, maxStamina);
    }
}
