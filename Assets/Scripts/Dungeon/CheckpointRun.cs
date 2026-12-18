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
        public string activeStone;
        public bool bossGateOpened;
        public bool met, greeted, key, intro, rage, defeated, rescued, stairs;
        public List<string> kills = new();
        public List<string> opened = new();
        public List<string> pending = new();
        public List<string> purchases = new();
        public int[] routes;
    }

    const string Slot = "DungeonKastel.Checkpoint.v1";
    public static CheckpointRun Current { get; private set; }
    private static string snapshot;
    private static bool seenIntro, seenRage;

    public static void RememberCinematics() {
        if (!Current) return;
        seenIntro |= Current.Data.intro;
        seenRage |= Current.Data.rage;
    }
    public static bool HasSave => !string.IsNullOrEmpty(snapshot);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() {
        Current = null;
        snapshot = null;
        seenIntro = seenRage = false;
    }

    public static void LoadSavedGame() {
#if !UNITY_EDITOR
        snapshot = PlayerPrefs.GetString(Slot);
#endif
    }

    public Save Data { get; private set; } = new();
    ForgeRouteProgress routes;
    int forgeRoom;
    CanvasGroup notice;
    float visible;

    public static void ClearSave() {
        snapshot = null;
        seenIntro = seenRage = false;
#if !UNITY_EDITOR
        PlayerPrefs.DeleteKey(Slot);
        PlayerPrefs.Save();
#endif
    }

    private void Start() {
        if (SceneFlow.InMenu) return;
        Current = this;
        routes = FindAnyObjectByType<ForgeRouteProgress>();
        var forge = FindAnyObjectByType<ForgeUpgradeManager>();
        var wallet = ResourceManager.Instance;
        var player = PlayerController.Instance;
        DungeonRoomMap.Prepare();
        var ki = FindAnyObjectByType<KiLintangNPC>();
        if (ki) forgeRoom = DungeonRoomMap.RoomAt(ki.transform.position);
        if (SceneFlow.Resuming) {
            Data = JsonUtility.FromJson<Save>(snapshot);
            // Arena saves are captured before the first camera pan. Resume straight into combat.
            Data.intro |= seenIntro || Data.checkpoint >= 4;
            Data.rage |= seenRage;
        }

        foreach (var enemy in FindObjectsByType<EnemyHealth>()) {
            string id = Id(enemy);
            enemy.SpawnId = id;
            if (Data.kills.Contains(id)) {
                if (Data.pending.Contains(id)) enemy.GetComponent<EnemyDrop>().RestoreCrystal(id);
                enemy.RestoreDeath();
            } else {
                enemy.OnDied += () => {
                    Data.kills.Add(id);
                    if (enemy.GetComponent<GraktharDialogue>()) {
                        Data.defeated = true;
                        Capture(false, keepSpawn: true);
                    }
                };
            }
        }
        foreach (var chest in FindObjectsByType<TreasureChest>())
            if (Data.opened.Contains(Id(chest))) chest.RestoreOpen();

        if (SceneFlow.Resuming) {
            player.transform.position = Data.spawn;
            player.GetComponent<Rigidbody2D>().position = Data.spawn;
            Physics2D.SyncTransforms();
            if (Data.bossGateOpened || Data.checkpoint >= 4) {
                Data.bossGateOpened = true;
                Data.key = false;
                var pickup = FindAnyObjectByType<BossKeyPickup>();
                if (pickup) pickup.gameObject.SetActive(false);
            } else if (Data.key) FindAnyObjectByType<BossKeyPickup>().RestoreKey(player);
            ki.RestoreVisit(Data);
            FindAnyObjectByType<GraktharDialogue>().RestoreStory(Data);
            wallet.AddCrystals(Data.crystals - wallet.Crystals);
            if (routes) routes.Restore(Data.routes);
            foreach (var id in Data.purchases) forge.RestoreUpgrade(id);
            PlayerHealth.Instance.HealToFull();
            PlayerStamina.Instance.Restore(PlayerStamina.Instance.Max);
            PlayerHealth.Instance.ProtectSpawn();
        }
        forge.OnPurchased += id => {
            if (id != "recovery") Data.purchases.Add(id);
        };
        if (SceneFlow.Resuming) StartCoroutine(FadeIn());
    }

    public static string Id(Component target) {
        var t = target.transform;
        string path = t.name + "@" + t.localPosition.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
        for (t = t.parent; t; t = t.parent) path = t.name + "/" + path;
        return path;
    }

    public void Reach(int number) {
        if (number <= Data.checkpoint) return;
        Data.checkpoint = number;
        // Entering Grakthar’s arena replaces the last manual respawn point.
        if (number == 4 || number == 5) Data.activeStone = null;
        if (string.IsNullOrEmpty(Data.activeStone)) Capture(number > 1);
    }

    public void SaveAtStone(CheckpointStone stone) {
        Data.activeStone = stone.SaveId;
        Capture(false);
    }

    void Capture(bool showNotice, bool keepSpawn = false) {
        // The player's interaction position is already walkable, even near walls.
        if (!keepSpawn) Data.spawn = PlayerController.Instance.transform.position;
        Data.crystals = ResourceManager.Instance.Crystals;
        if (routes) Data.routes = routes.Capture();
        // Keep an independent copy so later kills, loot and purchases roll back together.
        snapshot = JsonUtility.ToJson(Data);
#if !UNITY_EDITOR
        PlayerPrefs.SetString(Slot, snapshot);
        PlayerPrefs.Save();
#endif
        if (showNotice) visible = 2.5f;
    }

    private void LateUpdate() {
        if (Current != this) return;
        if (!GameplayState.InputLocked) {
            var position = PlayerController.Instance.transform.position;
            if (Data.checkpoint == 0) Reach(1);
            else if (Data.checkpoint == 1 && forgeRoom != 0 && DungeonRoomMap.RoomAt(position) == forgeRoom)
                Reach(2);
        }
        if (visible <= 0) return;
        if (!notice) notice = CrystalCounterUI.Instance.CreateCheckpointNotice();
        notice.alpha = 0;
        if (GameplayState.InputLocked) return;
        visible -= Time.unscaledDeltaTime;
        notice.alpha = Mathf.Clamp01(Mathf.Min(2.5f - visible, visible) * 4);
    }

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
