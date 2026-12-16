using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Start after scene references, route tracking and HUD listeners have been initialized.
[DefaultExecutionOrder(500)]
public sealed class CheckpointRun : MonoBehaviour
{
    [Serializable]
    public class Save {
        public int checkpoint, crystals;
        public Vector3 spawn;
        public bool met, greeted, key, intro, rage, defeated, rescued, stairs;
        public List<string> kills = new();
        public List<string> opened = new();
        public List<string> pending = new();
        public List<string> purchases = new();
        public int[] routes;
    }

    const string Slot = "DungeonKastel.Checkpoint.v1";
    public static CheckpointRun Current { get; private set; }
    public static bool HasSave => PlayerPrefs.HasKey(Slot);
    public Save Data { get; private set; } = new();
    ForgeRouteProgress routes;
    bool dirty, active;
    CanvasGroup notice;
    float visible;

    public static void ClearSave() {
        if (Current) Current.active = false;
        PlayerPrefs.DeleteKey(Slot);
        PlayerPrefs.Save();
    }

    private void Start() {
        if (SceneFlow.InMenu) return;
        Current = this;
        routes = FindAnyObjectByType<ForgeRouteProgress>();
        var forge = FindAnyObjectByType<ForgeUpgradeManager>();
        var wallet = ResourceManager.Instance;
        var player = PlayerController.Instance;
        if (SceneFlow.Resuming) Data = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(Slot));

        foreach (var enemy in FindObjectsByType<EnemyHealth>()) {
            string id = Id(enemy);
            enemy.SpawnId = id;
            if (Data.kills.Contains(id)) {
                if (Data.pending.Contains(id)) enemy.GetComponent<EnemyDrop>().RestoreCrystal(id);
                enemy.RestoreDeath();
            } else {
                enemy.OnDied += () => {
                    Data.kills.Add(id);
                    if (enemy.GetComponent<GraktharDialogue>()) Data.defeated = true;
                    dirty = true;
                };
            }
        }
        foreach (var chest in FindObjectsByType<TreasureChest>())
            if (Data.opened.Contains(Id(chest))) chest.RestoreOpen();

        if (SceneFlow.Resuming) {
            player.transform.position = Data.spawn;
            player.GetComponent<Rigidbody2D>().position = Data.spawn;
            Physics2D.SyncTransforms();
            if (Data.key) FindAnyObjectByType<BossKeyPickup>().RestoreKey(player);
            FindAnyObjectByType<KiLintangNPC>().RestoreVisit(Data);
            FindAnyObjectByType<GraktharDialogue>().RestoreStory(Data);
            wallet.AddCrystals(Data.crystals - wallet.Crystals);
            if (routes) routes.Restore(Data.routes);
            foreach (var id in Data.purchases) forge.RestoreUpgrade(id);
            PlayerHealth.Instance.HealToFull();
            PlayerStamina.Instance.Restore(PlayerStamina.Instance.Max);
            PlayerHealth.Instance.ProtectSpawn();
        }
        wallet.OnCrystalsChanged += amount => dirty = true;
        forge.OnPurchased += id => {
            if (id != "recovery") Data.purchases.Add(id);
            dirty = true;
        };
        active = true;
        if (SceneFlow.Resuming) StartCoroutine(FadeIn());
    }

    public static string Id(Component target) {
        var t = target.transform;
        string path = t.name + "@" + t.localPosition.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
        for (t = t.parent; t; t = t.parent) path = t.name + "/" + path;
        return path;
    }

    public void Reach(int number, Vector3 position) {
        if (number > Data.checkpoint) {
            Data.checkpoint = number;
            Data.spawn = position;
            visible = 2.5f;
        }
        dirty = true;
    }

    public void Changed() => dirty = true;

    private void LateUpdate() {
        if (!active) return;
        if (Data.checkpoint == 0 && !GameplayState.InputLocked)
            Reach(1, PlayerController.Instance.transform.position);
        if (dirty) Flush();
        if (visible <= 0) return;
        if (!notice) notice = CrystalCounterUI.Instance.CreateCheckpointNotice();
        notice.alpha = 0;
        if (GameplayState.InputLocked) return;
        visible -= Time.unscaledDeltaTime;
        notice.alpha = Mathf.Clamp01(Mathf.Min(2.5f - visible, visible) * 4);
    }

    public void Flush() {
        if (!active || Data.checkpoint == 0) return;
        Data.crystals = ResourceManager.Instance.Crystals;
        if (routes) Data.routes = routes.Capture();
        PlayerPrefs.SetString(Slot, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
        dirty = false;
    }

    void OnApplicationPause(bool paused) { if (paused && dirty) Flush(); }
    void OnApplicationQuit() { if (dirty) Flush(); }
    void OnDestroy() { if (Current == this) Current = null; }

    System.Collections.IEnumerator FadeIn() {
        var shade = new GameObject("Respawn fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shade.transform.SetParent(CrystalCounterUI.Instance.GetComponentInParent<Canvas>().transform,false);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.sizeDelta = Vector2.zero;
        for (float t=0; t<.45f; t+=Time.unscaledDeltaTime) {
            shade.color = new Color(0,0,0,1-t/.45f);
            yield return null;
        }
        Destroy(shade.gameObject);
    }
}
