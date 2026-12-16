using static KiLintangDialogueV2;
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
    [SerializeField, Range(1f, 1.25f)] private float textHeightScale = 1.12f;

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
        AdjustTextProportions();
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

    private void AdjustTextProportions() {
        foreach (Text label in GetComponentsInChildren<Text>(true)) {
            RectTransform rect = label.rectTransform;
            Vector3 scale = rect.localScale;
            scale.y *= textHeightScale;
            rect.localScale = scale;
            Vector2 size = rect.sizeDelta;
            size.y /= textHeightScale;
            rect.sizeDelta = size;
        }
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
        kiSpeech.Play(ForgeWelcome);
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
        if (old >= 0) {
            rows[old].background.sprite = rowNormal;
            kiSpeech.Play(SelectionLine(i));
        }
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

    private string SelectionLine(int row) {
        string id = IdOf(row);
        if (id != RecoveryId) {
            var upgrade = forge.Get(id);
            return forge.CanUpgrade(id) == ForgeResult.MaxLevel ? MaxLevel : UpgradeSelection[(int)upgrade.stat];
        }

        PlayerHealth health = PlayerHealth.Instance;
        if (health == null || health.IsDead) { return ""; }
        if (health.IsFull) { return RecoveryFull; }
        if (health.Current == 1) { return RecoverySelection[0]; }
        return RecoverySelection[health.Current * 2 <= health.Max ? 1 : 2];
    }

    private void FillDetail(int i) {
        string id = IdOf(i);
        detailIcon.sprite = rowIcons[Mathf.Min(i, rowIcons.Length - 1)];
        PlayerHealth hp = PlayerHealth.Instance;
        if (id == RecoveryId) {
            detailName.text = "Pulihkan Vitalitas";
            detailLevel.text = $"Biaya: {forge.RecoveryCost} Nyr";
            int cur = hp != null ? hp.Current : 0, max = hp != null ? hp.Max : 0;
            detailDesc.text = $"Isi semua Heart sampai penuh.\n\nHeart {cur}/{max} → {max}/{max}";
            SetAction(forge.CanRecover(), forge.MissingCrystalsForRecovery());
            return;
        }
        ForgeUpgradeData u = forge.Get(id);
        int level = forge.LevelOf(id);
        detailName.text = u.displayName;
        string currentValue = u.stat == ForgeStat.Vitality && hp != null ? hp.Max.ToString() : u.FormatValue(level);
        string stat = $"{u.statLabel} {currentValue}";
        int cost = u.CostFrom(level);
        if (cost < 0) {
            detailLevel.text = "Lv. " + level + " / " + u.MaxLevel + "  (Maksimal)";
        } else {
            detailLevel.text = $"Lv. {level}/{u.MaxLevel} → {level + 1}  |  {cost} Nyr";
            stat += $" → {u.FormatValue(level + 1)}";
        }
        detailDesc.text = $"{u.description}\n\n{stat}";
        if (forge.RemainingUpgrades >= 0) detailDesc.text += $"\nJatah tempa: {forge.RemainingUpgrades}";
        SetAction(forge.CanUpgrade(id), forge.MissingCrystalsFor(id));
    }

    private void SetAction(ForgeResult state, int missing) {
        bool recovery = IdOf(selected < 0 ? 0 : selected) == RecoveryId;
        switch (state) {
            case ForgeResult.Success: actionLabel.text = recovery ? "Pulihkan" : "Tempa"; break;
            case ForgeResult.NotEnoughCrystals:
                actionLabel.text = "Nyr Tidak Cukup";
                detailDesc.text += $"\nButuh {missing} Nyr lagi.";
                break;
            case ForgeResult.NoRouteUpgrade:
                actionLabel.text = "Tempa Terkunci";
                detailDesc.text += forge.RemainingUpgrades > 0
                    ? "\nLv. 3 terbuka setelah jalur utara bersih."
                    : "\nBersihkan jalur untuk jatah tempa.";
                break;
            case ForgeResult.MaxLevel: actionLabel.text = "Level Maksimum"; break;
            case ForgeResult.HeartFull: actionLabel.text = "Heart Penuh"; break;
            default: actionLabel.text = "-"; break;
        }
        bool clickable = state == ForgeResult.Success;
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
                    AskConfirm(i, string.Format(Confirmation[6], forge.RecoveryCost), RecoveryBefore, "Pulihkan");
                    break;
                case ForgeResult.HeartFull: kiSpeech.Play(RecoveryFull); break;
                case ForgeResult.NotEnoughCrystals: kiSpeech.Play(RecoveryPoor); break;
            }
            return;
        }
        ForgeUpgradeData u = forge.Get(id);
        int level = forge.LevelOf(id);
        switch (forge.CanUpgrade(id)) {
            case ForgeResult.Success:
                int prompt = (int)u.stat * 2 + (level + 1 == u.MaxLevel ? 1 : 0);
                AskConfirm(i, string.Format(Confirmation[prompt], u.CostFrom(level)), $"Sisa Nyr: {forge.Crystals - u.CostFrom(level)}", "Tempa");
                break;
            case ForgeResult.MaxLevel: kiSpeech.Play(MaxLevel); break;
            case ForgeResult.NotEnoughCrystals: kiSpeech.Play(NyrPoor); break;
        }
    }

    private void AskConfirm(int row, string title, string body, string action) {
        pendingRow = row;
        confirmTitle.text = title;
        confirmBody.text = body;
        confirmYes.GetComponentInChildren<Text>().text = action;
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
        ForgeResult result = id == RecoveryId ? forge.TryRecover() : forge.TryUpgrade(id);
        CloseConfirm(row);

        if (result == ForgeResult.Success) {
            string line = Recovered;
            if (u != null) {
                int after = forge.LevelOf(id);
                line = UpgradeSuccess[(int)u.stat * 2 + (after == u.MaxLevel ? 1 : 0)];
                StartCoroutine(PopPip(rows[row], after - 1));
                bool allMax = true;
                foreach (var upgrade in forge.Upgrades) {
                    allMax &= forge.LevelOf(upgrade.id) == upgrade.MaxLevel;
                }
                if (allMax) { line += "\n" + AllMax; }
            }
            if (forge.Crystals == 0) { line += "\n" + EmptyNyr; }
            kiSpeech.Play(line);
            StartCoroutine(FlashRow(rows[row]));
        } else if (result == ForgeResult.NotEnoughCrystals) {
            ShowNotEnough(id == RecoveryId ? forge.MissingCrystalsForRecovery() : forge.MissingCrystalsFor(id), id == RecoveryId);
        }
    }

    private void ConfirmNo() {
        if (!confirmFade.Visible) { return; }
        int row = pendingRow;
        pendingRow = -1;
        kiSpeech.Play(Cancel);
        CloseConfirm(row);
    }

    private void CloseConfirm(int row) {
        confirmFade.Hide();
        windowGroup.interactable = true;
        RefreshAll();
        if (row >= 0) { Select(rows[row].button.gameObject); }
    }

    private void ShowNotEnough(int missing, bool recovery) {
        kiSpeech.Play(recovery ? RecoveryPoor : NyrPoor);
        infoTitle.text = "Nyr Crystal tidak cukup.";
        infoBody.text = $"Membutuhkan {missing} Nyr lagi.";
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
