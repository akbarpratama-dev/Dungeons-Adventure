using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Menu Meja Tempa Lentera (brief v2): daftar 3 upgrade + Pemulihan Vitalitas, panel detail,
// konfirmasi, dan komentar Ki Lintang di panel kiri. Semua angka dibaca dari ForgeUpgradeManager.
public class ForgeMenuUI : MonoBehaviour
{
    [Serializable]
    public class Row
    {
        public Button button;
        public Image background;
        public Text nameText;
        public Text subText;
        public Image[] pips;
        public GameObject costChip;
        public Text costText;
        public Text maxText;
    }

    [Header("Root")]
    [SerializeField] private UIFade root;
    [SerializeField] private CanvasGroup windowGroup;
    [SerializeField] private ScreenBlurBackdrop blur;
    [SerializeField] private Text crystalText;
    [SerializeField] private RectTransform crystalChip;
    [SerializeField] private TypewriterText kiSpeech;
    [SerializeField] private Button closeButton;

    [Header("Daftar (3 upgrade + pemulihan)")]
    [SerializeField] private Row[] rows;
    [SerializeField] private Sprite rowNormal;
    [SerializeField] private Sprite rowSelected;
    [SerializeField] private Sprite pipFull;
    [SerializeField] private Sprite pipEmpty;
    [SerializeField] private Sprite[] rowIcons;

    [Header("Detail")]
    [SerializeField] private UIFade detailFade;
    [SerializeField] private Image detailIcon;
    [SerializeField] private Text detailName;
    [SerializeField] private Text detailLevel;
    [SerializeField] private Text detailDesc;
    [SerializeField] private Text detailStat;
    [SerializeField] private GameObject detailCostChip;
    [SerializeField] private Text detailCost;
    [SerializeField] private Button actionButton;
    [SerializeField] private Image actionImage;
    [SerializeField] private Text actionLabel;
    [SerializeField] private Sprite buttonNormal;
    [SerializeField] private Sprite buttonDisabled;

    [Header("Popup")]
    [SerializeField] private UIFade confirmFade;
    [SerializeField] private Text confirmTitle;
    [SerializeField] private Text confirmBody;
    [SerializeField] private Button confirmYes;
    [SerializeField] private Button confirmNo;
    [SerializeField] private UIFade infoFade;
    [SerializeField] private Text infoTitle;
    [SerializeField] private Text infoBody;
    [SerializeField] private Button infoOk;

    [Header("Ucapan Ki Lintang di menu")]
    [SerializeField] [TextArea] private string openLine = "Taruh kristalmu di meja. Mau perkuat yang mana?";
    [SerializeField] [TextArea] private string upgradedLine = "{0} naik: Lv. {1} → Lv. {2}. {3}";
    [SerializeField] [TextArea] private string vitalityResult = "Max Heart-mu sekarang {0}, satu Heart sudah kuisi.";
    [SerializeField] [TextArea] private string powerResult = "Tebasanmu sekarang {0} dari tenaga awal.";
    [SerializeField] [TextArea] private string energyResult = "Daya maksimalmu sekarang {0}. Napasmu bakal lebih panjang.";
    [SerializeField] [TextArea] private string recoveredLine = "Nah, Heart-mu penuh lagi: {0}/{1}. Jangan dihabiskan buat hal bodoh.";
    [SerializeField] [TextArea] private string notEnoughLine = "Kristalmu kurang {0}. Cari lagi di lorong-lorong itu.";
    [SerializeField] [TextArea] private string maxLevelLine = "{0} sudah di batasnya. Lebih dari itu, tubuhmu yang tidak kuat.";
    [SerializeField] [TextArea] private string heartFullLine = "Kau masih segar bugar. Simpan kristalmu.";
    [SerializeField] [TextArea] private string cancelLine = "Pikir-pikir dulu juga boleh.";

    [Header("Input")]
    [SerializeField] private InputAction cancelAction = new InputAction("ForgeCancel", InputActionType.Button, "<Keyboard>/escape");
    [SerializeField] private InputAction submitAction = new InputAction("ForgeSubmit", InputActionType.Button, "<Keyboard>/e");

    private const string RecoveryId = "recovery";
    private ForgeUpgradeManager forge;
    private bool open;
    private int selected = -1;
    private int pendingRow = -1;
    private int shownCrystals;
    private Coroutine crystalRoutine;
    private Coroutine detailRoutine;

    public bool IsOpen => open;

    private void Awake() {
        if (cancelAction.bindings.Count < 2) { cancelAction.AddBinding("<Gamepad>/buttonEast"); }
        for (int i = 0; i < rows.Length; i++) {
            int index = i;
            rows[i].button.onClick.AddListener(() => RequestAction(index));
        }
        actionButton.onClick.AddListener(() => { if (selected >= 0) { RequestAction(selected); } });
        closeButton.onClick.AddListener(Close);
        confirmYes.onClick.AddListener(ConfirmYes);
        confirmNo.onClick.AddListener(ConfirmNo);
        infoOk.onClick.AddListener(CloseInfo);
    }

    private void OnEnable() { cancelAction.Enable(); submitAction.Enable(); }
    private void OnDisable() { cancelAction.Disable(); submitAction.Disable(); }

    // Buka menu dan tunggu sampai ditutup. Dipanggil KiLintangNPC setelah kotak dialog hilang.
    public IEnumerator Run(ForgeUpgradeManager manager) {
        forge = manager;
        if (forge != null) { forge.OnPurchased += HandlePurchased; }
        if (ResourceManager.Instance != null) { ResourceManager.Instance.OnCrystalsChanged += HandleCrystals; }

        yield return blur.Capture();

        open = true;
        shownCrystals = forge.Crystals;
        crystalText.text = shownCrystals.ToString();
        confirmFade.SetVisibleImmediate(false);
        infoFade.SetVisibleImmediate(false);
        windowGroup.interactable = true;
        RefreshAll();
        selected = -1;
        root.Show();
        kiSpeech.Play(openLine);
        yield return null;
        Select(rows[0].button.gameObject);

        while (open) { yield return null; }

        if (forge != null) { forge.OnPurchased -= HandlePurchased; }
        if (ResourceManager.Instance != null) { ResourceManager.Instance.OnCrystalsChanged -= HandleCrystals; }
        root.Hide();
        while (root.Animating) { yield return null; }
    }

    public void Close() {
        if (!open) { return; }
        open = false;
        if (EventSystem.current != null) { EventSystem.current.SetSelectedGameObject(null); }
    }

    private void Update() {
        if (!open) { return; }

        if (cancelAction.WasPressedThisFrame()) {
            if (infoFade.Visible) { CloseInfo(); }
            else if (confirmFade.Visible) { ConfirmNo(); }
            else { Close(); }
            return;
        }
        if (submitAction.WasPressedThisFrame() && EventSystem.current != null) {
            GameObject sel = EventSystem.current.currentSelectedGameObject;
            Button b = sel != null ? sel.GetComponent<Button>() : null;
            if (b != null && b.interactable && b.IsActive()) { b.onClick.Invoke(); }
        }

        // baris yang disorot (mouse/keyboard/gamepad) menentukan isi panel detail
        if (!confirmFade.Visible && !infoFade.Visible && EventSystem.current != null) {
            GameObject sel = EventSystem.current.currentSelectedGameObject;
            for (int i = 0; i < rows.Length; i++) {
                if (rows[i].button.gameObject == sel && i != selected) { SetSelected(i); }
            }
        }
    }

    // ---------------------------------------------------------------- tampilan
    private void RefreshAll() {
        for (int i = 0; i < rows.Length; i++) { RefreshRow(i); }
        if (selected >= 0) { FillDetail(selected); }
    }

    private string IdOf(int row) => row < forge.Upgrades.Count ? forge.Upgrades[row].id : RecoveryId;

    private void RefreshRow(int i) {
        Row r = rows[i];
        r.background.sprite = i == selected ? rowSelected : rowNormal;
        string id = IdOf(i);
        if (id == RecoveryId) {
            r.nameText.text = "Pulihkan Vitalitas";
            r.subText.text = "Isi semua Heart.";
            foreach (Image p in r.pips) { p.gameObject.SetActive(false); }
            r.costChip.SetActive(true);
            r.costText.text = forge.RecoveryCost.ToString();
            r.maxText.gameObject.SetActive(false);
            return;
        }
        ForgeUpgradeData u = forge.Get(id);
        int level = forge.LevelOf(id);
        r.nameText.text = u.displayName;
        r.subText.text = "Lv. " + level + " / " + u.MaxLevel;
        for (int p = 0; p < r.pips.Length; p++) {
            r.pips[p].gameObject.SetActive(p < u.MaxLevel);
            r.pips[p].sprite = p < level ? pipFull : pipEmpty;
        }
        int cost = u.CostFrom(level);
        r.costChip.SetActive(cost >= 0);
        if (cost >= 0) { r.costText.text = cost.ToString(); }
        r.maxText.gameObject.SetActive(cost < 0);
    }

    private void SetSelected(int i) {
        int old = selected;
        selected = i;
        if (old >= 0) { rows[old].background.sprite = rowNormal; }
        rows[i].background.sprite = rowSelected;
        if (detailRoutine != null) { StopCoroutine(detailRoutine); }
        detailRoutine = StartCoroutine(SwapDetail(i, old < 0));
    }

    // Detail berganti dengan memudar keluar lalu masuk, bukan langsung melompat.
    private IEnumerator SwapDetail(int i, bool instant) {
        if (!instant && detailFade.Visible) {
            detailFade.Hide();
            while (detailFade.Animating) { yield return null; }
        }
        FillDetail(i);
        detailFade.Show();
        detailRoutine = null;
    }

    private void FillDetail(int i) {
        string id = IdOf(i);
        detailIcon.sprite = rowIcons[Mathf.Min(i, rowIcons.Length - 1)];
        PlayerHealth hp = PlayerHealth.Instance;
        if (id == RecoveryId) {
            detailName.text = "Pulihkan Vitalitas";
            detailLevel.text = "Layanan";
            detailDesc.text = "Isi semua Heart sampai penuh. Bukan untuk bangkit dari tumbang.";
            int cur = hp != null ? hp.Current : 0, max = hp != null ? hp.Max : 0;
            detailStat.text = "Heart  " + cur + "/" + max + "  →  " + max + "/" + max;
            detailCostChip.SetActive(true);
            detailCost.text = forge.RecoveryCost.ToString();
            SetAction(forge.CanRecover());
            return;
        }
        ForgeUpgradeData u = forge.Get(id);
        int level = forge.LevelOf(id);
        detailName.text = u.displayName;
        detailDesc.text = u.description;
        string currentValue = u.stat == ForgeStat.Vitality && hp != null ? hp.Max.ToString() : u.FormatValue(level);
        int cost = u.CostFrom(level);
        if (cost < 0) {
            detailLevel.text = "Lv. " + level + " / " + u.MaxLevel + "  (Maksimal)";
            detailStat.text = u.statLabel + "  " + currentValue;
            detailCostChip.SetActive(false);
        } else {
            detailLevel.text = "Lv. " + level + "  →  Lv. " + (level + 1);
            detailStat.text = u.statLabel + "  " + currentValue + "  →  " + u.FormatValue(level + 1);
            detailCostChip.SetActive(true);
            detailCost.text = cost.ToString();
        }
        SetAction(forge.CanUpgrade(id));
    }

    private void SetAction(ForgeResult state) {
        bool recovery = IdOf(selected < 0 ? 0 : selected) == RecoveryId;
        switch (state) {
            case ForgeResult.Success: actionLabel.text = recovery ? "Pulihkan" : "Tempa"; break;
            case ForgeResult.NotEnoughCrystals: actionLabel.text = "Nyr Kurang"; break;
            case ForgeResult.MaxLevel: actionLabel.text = "Telah Maksimal"; break;
            case ForgeResult.HeartFull: actionLabel.text = "Heart Penuh"; break;
            default: actionLabel.text = "-"; break;
        }
        // Nyr kurang tetap bisa diklik supaya ada penjelasan; maksimal & Heart penuh tidak.
        bool clickable = state == ForgeResult.Success || state == ForgeResult.NotEnoughCrystals;
        actionButton.interactable = clickable;
        actionImage.sprite = state == ForgeResult.Success ? buttonNormal : buttonDisabled;
    }

    // ---------------------------------------------------------------- transaksi
    private void RequestAction(int i) {
        if (!open || confirmFade.Visible || infoFade.Visible) { return; }
        if (selected != i) { SetSelected(i); }
        string id = IdOf(i);
        if (id == RecoveryId) {
            switch (forge.CanRecover()) {
                case ForgeResult.Success:
                    AskConfirm(i, "Pulihkan semua Heart?", "Biaya: " + forge.RecoveryCost + " Nyr Crystal");
                    break;
                case ForgeResult.HeartFull: kiSpeech.Play(heartFullLine); break;
                case ForgeResult.NotEnoughCrystals: ShowNotEnough(forge.MissingCrystalsForRecovery()); break;
            }
            return;
        }
        ForgeUpgradeData u = forge.Get(id);
        int level = forge.LevelOf(id);
        switch (forge.CanUpgrade(id)) {
            case ForgeResult.Success:
                AskConfirm(i, "Tempa " + u.displayName + " ke Lv. " + (level + 1) + "?", "Biaya: " + u.CostFrom(level) + " Nyr Crystal");
                break;
            case ForgeResult.MaxLevel: kiSpeech.Play(string.Format(maxLevelLine, u.displayName)); break;
            case ForgeResult.NotEnoughCrystals: ShowNotEnough(forge.MissingCrystalsFor(id)); break;
        }
    }

    private void AskConfirm(int row, string title, string body) {
        pendingRow = row;
        confirmTitle.text = title;
        confirmBody.text = body;
        windowGroup.interactable = false;
        confirmYes.interactable = true;
        confirmFade.Show();
        Select(confirmYes.gameObject);
    }

    private void ConfirmYes() {
        if (pendingRow < 0) { return; }
        int row = pendingRow;
        pendingRow = -1;                 // satu klik = satu transaksi
        confirmYes.interactable = false;
        string id = IdOf(row);
        ForgeUpgradeData u = id == RecoveryId ? null : forge.Get(id);
        int before = u != null ? forge.LevelOf(id) : 0;
        ForgeResult result = id == RecoveryId ? forge.TryRecover() : forge.TryUpgrade(id);
        CloseConfirm(row);

        if (result == ForgeResult.Success) {
            if (u == null) {
                PlayerHealth hp = PlayerHealth.Instance;
                kiSpeech.Play(string.Format(recoveredLine, hp.Current, hp.Max));
            } else {
                int after = forge.LevelOf(id);
                string value = u.FormatValue(after);
                string detail = u.stat == ForgeStat.Vitality ? string.Format(vitalityResult, value)
                              : u.stat == ForgeStat.PowerSlash ? string.Format(powerResult, value)
                              : string.Format(energyResult, value);
                kiSpeech.Play(string.Format(upgradedLine, u.displayName, before, after, detail));
                StartCoroutine(PopPip(rows[row], after - 1));
            }
            StartCoroutine(FlashRow(rows[row]));
        } else if (result == ForgeResult.NotEnoughCrystals) {
            ShowNotEnough(id == RecoveryId ? forge.MissingCrystalsForRecovery() : forge.MissingCrystalsFor(id));
        }
    }

    private void ConfirmNo() {
        if (!confirmFade.Visible) { return; }
        int row = pendingRow;
        pendingRow = -1;
        kiSpeech.Play(cancelLine);
        CloseConfirm(row);
    }

    private void CloseConfirm(int row) {
        confirmFade.Hide();
        windowGroup.interactable = true;
        RefreshAll();
        if (row >= 0) { Select(rows[row].button.gameObject); }
    }

    private void ShowNotEnough(int missing) {
        kiSpeech.Play(string.Format(notEnoughLine, missing));
        infoTitle.text = "Nyr Crystal tidak cukup.";
        infoBody.text = "Kamu butuh " + missing + " Nyr Crystal lagi.";
        windowGroup.interactable = false;
        infoFade.Show();
        Select(infoOk.gameObject);
    }

    private void CloseInfo() {
        if (!infoFade.Visible) { return; }
        infoFade.Hide();
        windowGroup.interactable = true;
        if (selected >= 0) { Select(rows[selected].button.gameObject); }
    }

    private void HandlePurchased(string id) => RefreshAll();

    private void HandleCrystals(int amount) {
        if (!open) { return; }
        if (crystalRoutine != null) { StopCoroutine(crystalRoutine); }
        crystalRoutine = StartCoroutine(CountCrystals(amount));
    }

    // ---------------------------------------------------------------- efek kecil
    private IEnumerator CountCrystals(int target) {
        int from = shownCrystals;
        float t = 0f;
        const float duration = 0.35f;
        while (t < duration) {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            shownCrystals = Mathf.RoundToInt(Mathf.Lerp(from, target, 1f - (1f - k) * (1f - k)));
            crystalText.text = shownCrystals.ToString();
            float s = 1f + 0.12f * Mathf.Sin(k * Mathf.PI);
            crystalChip.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        shownCrystals = target;
        crystalText.text = target.ToString();
        crystalChip.localScale = Vector3.one;
        crystalRoutine = null;
    }

    private IEnumerator FlashRow(Row r) {
        Color baseColor = Color.white;
        Color flash = new Color(1f, 0.95f, 0.75f, 1f);
        float t = 0f;
        while (t < 0.45f) {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.45f);
            r.background.color = Color.Lerp(flash * 1.25f, baseColor, k);
            yield return null;
        }
        r.background.color = baseColor;
    }

    private IEnumerator PopPip(Row r, int index) {
        if (index < 0 || index >= r.pips.Length) { yield break; }
        RectTransform pip = (RectTransform)r.pips[index].transform;
        float t = 0f;
        while (t < 0.3f) {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.3f);
            float s = 1f + 0.8f * (1f - k) * (1f - k);
            pip.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        pip.localScale = Vector3.one;
    }

    private static void Select(GameObject go) {
        if (EventSystem.current != null) { EventSystem.current.SetSelectedGameObject(go); }
    }
}
