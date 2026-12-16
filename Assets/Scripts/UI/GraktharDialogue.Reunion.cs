using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class GraktharDialogue
{
    [Header("Reunited at Last")]
    [SerializeField] private Collider2D reunionGate;
    [SerializeField, Min(0)] private float gateInteractDistance = 1.9f;
    [SerializeField] private SpriteRenderer talkPrompt;
    [SerializeField] private Texture2D[] reunionShots = new Texture2D[8];
    [SerializeField, Min(.1f)] private float panSeconds = 1.25f;
    [SerializeField, Min(0)] private float revealHold = 2f;

    private readonly InputAction interact = new("Talk", InputActionType.Button, "<Keyboard>/e");
    // Six display pixels per art pixel at 1920 × 1080.
    private const int ReunionPixelWidth = 320;
    private const int ReunionPixelHeight = 180;
    private RenderTexture reunionPixels;
    private ScreenPixelCameraFollow follow;
    private bool revealing;
    private bool reunionAvailable;
    public bool LarasRescued { get; private set; }
    private FinishGate eastGate;
    private KiLintangNPC kiLintang;
    private bool enteredArena;
    private bool bossDefeated;

    private void Start() {
        eastGate = FindAnyObjectByType<FinishGate>();
        kiLintang = FindAnyObjectByType<KiLintangNPC>();
        if (eastGate && arenaGate) eastGate.Configure(this, arenaGate.Bars);
        if (CrystalCounterUI.Instance) CrystalCounterUI.Instance.ShowObjective(this, speaker.font);
    }

    public string Objective {
        get {
            if (eastGate && eastGate.Reached) return "Temukan Bima";
            if (LarasRescued) return "Cari jalan menuju lantai berikutnya";
            if (bossDefeated) return "Selamatkan Laras";
            if (enteredArena || CombatStaged) return "Kalahkan Grakthar";
            if (PlayerController.Instance && PlayerController.Instance.BossKeyIcon) return "Buka gerbang timur";
            if (kiLintang && kiLintang.HasMetPlayer) return "Cari kunci gerbang timur";
            return "Jelajahi tempat misterius ini dan temukan teman-temanmu.";
        }
    }

    public bool TryWarnAtExit() {
        if (!reunionAvailable || playing || LarasRescued || GameplayState.InputLocked) return false;
        StartCoroutine(ExitWarning());
        return true;
    }

    private void BeginWorldDialogue() {
        BeginDialogue();
        backdrop.gameObject.SetActive(false);
        illustration.gameObject.SetActive(false);
        dialogue.Open();
    }

    private IEnumerator EndWorldDialogue() {
        dialogue.Close();
        while (dialogue.GetComponent<UIFade>().Animating) yield return null;
        Release();
    }

    private IEnumerator ExitWarning() {
        BeginWorldDialogue();
        speaker.text = "Arka";
        yield return ReadPage("Aku harus menemukan Laras sebelum meninggalkan tempat ini.");
        yield return EndWorldDialogue();
    }
    public event System.Action OnLarasRescued;

    private static readonly (int shot, string name, string line)[] Reunion = {
        (2, "Laras", "??!!"),
        (3, "Laras", "Arka...? Itu benar-benar kamu?"),
        (4, "Arka", "Laras... Akhirnya aku menemukanmu."),
        (4, "Arka", "Kamu tidak terluka, kan?"),
        (5, "Laras", "Hanya sedikit lecet. Mereka tidak melakukan apa-apa selain mengurungku di sini."),
        (5, "Arka", "Syukurlah... Aku sempat takut terlambat."),
        (5, "Laras", "Tunggu... Bagaimana kamu bisa sampai ke sini? Bukankah di luar sana ada banyak monster?"),
        (5, "Arka", "Aku mengalahkan mereka. Termasuk Orc yang menjaga tempat ini."),
        (5, "Laras", "Orc besar itu?! Kamu melawannya sendirian?"),
        (5, "Arka", "Aku tidak punya banyak pilihan."),
        (5, "Laras", "Kamu ini... Selalu saja mengambil risiko."),
        (5, "Arka", "Yang penting kamu selamat."),
        (6, "Laras", "Terima kasih, Arka. Aku senang kamu baik-baik saja."),
        (7, "Laras", "Eh, tunggu... Bima mana? Bukankah dia bersamamu?"),
        (4, "Arka", "Tidak. Aku terbangun sendirian di tempat ini. Kupikir dia bersamamu."),
        (7, "Laras", "Sejak cahaya dari altar itu muncul, aku kehilangan kalian berdua."),
        (7, "Laras", "Aku harap dia tidak melakukan sesuatu yang ceroboh lagi..."),
        (5, "Arka", "Kamu tahu sendiri bagaimana Bima."),
        (5, "Laras", "Itulah yang membuatku khawatir."),
        (8, "Arka", "Ayo. Kita cari dia bersama."),
    };

    private void OnEnable() {
        if (!reunionGate) return;
        if (interact.bindings.Count == 1) interact.AddBinding("<Gamepad>/buttonNorth");
        interact.Enable();
    }

    public void RevealPrison() {
        bossDefeated = true;
        if (reunionGate && !revealing && !reunionAvailable)
            StartCoroutine(Reveal());
    }

    private IEnumerator Reveal() {
        revealing = true;
        GameplayState.IsInDialog = true;
        follow = FindAnyObjectByType<ScreenPixelCameraFollow>();
        if (follow) {
            follow.RevealTarget = reunionGate.transform;
            yield return Pan(0, 1);
        }
        BeginWorldDialogue();
        speaker.text = "Laras";
        yield return ReadPage("Arka...?! Apa itu kamu?!");
        speaker.text = "Arka";
        yield return ReadPage("Suara itu... Laras!");
        yield return ReadPage("Sepertinya berasal dari balik gerbang itu.");
        yield return EndWorldDialogue();
        GameplayState.IsInDialog = true;
        var gate = reunionGate.GetComponent<SpriteRenderer>();
        var frames = Resources.LoadAll<Sprite>("LarasGate");
        System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        float started = Time.time;
        foreach (var frame in frames) {
            gate.sprite = frame;
            yield return new WaitForSeconds(.1f);
        }
        float remaining = revealHold - (Time.time - started);
        if (remaining > 0) yield return new WaitForSeconds(remaining);
        if (follow) yield return Pan(1, 0);
        StopReveal();
    }

    private IEnumerator Pan(float from, float to) {
        for (float t = 0; t < panSeconds; t += Time.unscaledDeltaTime) {
            follow.RevealWeight = Mathf.SmoothStep(from, to, t / panSeconds);
            yield return null;
        }
        follow.RevealWeight = to;
    }

    private void StopReveal() {
        if (!revealing) return;
        if (follow) {
            follow.RevealWeight = 0;
            follow.RevealTarget = null;
        }
        reunionAvailable = true;
        revealing = false;
        GameplayState.IsInDialog = false;
    }

    private void Update() {
        if (eastGate && eastGate.InsideArena) enteredArena = true;
        if (!reunionAvailable || LarasRescued || playing || !reunionGate) return;
        var player = PlayerController.Instance;
        bool near = false;
        if (player && !GameplayState.InputLocked) {
            Vector2 position = player.transform.position;
            near = position.y <= reunionGate.bounds.center.y &&
                Vector2.Distance(position, reunionGate.ClosestPoint(position)) <= gateInteractDistance;
        }
        if (talkPrompt) talkPrompt.enabled = near;
        if (!near || !interact.WasPressedThisFrame()) return;
        if (talkPrompt) talkPrompt.enabled = false;
        StartCoroutine(Reunite());
    }

    private void ShowReunionShot(int number) {
        Texture2D shot = number <= reunionShots.Length ? reunionShots[number - 1] : null;
        if (!shot) {
            Debug.LogWarning($"Missing reunion shot SC{number:00}", this);
            return;
        }

        // SC02 already has pixel art at source resolution. The distant face loses detail at 320x180.
        if (number == 2) {
            ShowTexture(shot);
            return;
        }

        if (!reunionPixels) {
            reunionPixels = new RenderTexture(ReunionPixelWidth, ReunionPixelHeight, 0, RenderTextureFormat.ARGB32) {
                name = "Reunion pixel art",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        // The replacement SC03 looks right in its source art. Mirror it for Arka's reverse shot.
        bool mirror = number == 3;
        var previousTarget = RenderTexture.active;
        Graphics.Blit(shot, reunionPixels, mirror ? new Vector2(-1, 1) : Vector2.one,
            mirror ? Vector2.right : Vector2.zero);
        RenderTexture.active = previousTarget;
        ShowTexture(reunionPixels);
    }

    private IEnumerator ZoomOut() {
        for (float t = 0; t < 3f && playing; t += Time.unscaledDeltaTime) {
            illustration.rectTransform.localScale = Vector3.one * Mathf.SmoothStep(1.03f, 1, t / 3f);
            yield return null;
        }
        illustration.rectTransform.localScale = Vector3.one;
    }

    private IEnumerator Reunite() {
        BeginDialogue();
        speaker.gameObject.SetActive(false);
        yield return Fade(0, 1, .8f);
        ShowReunionShot(1);
        yield return Fade(1, 0, .35f);
        const float openingDuration = 1.8f;
        for (float t = 0; t < openingDuration; t += Time.unscaledDeltaTime) {
            illustration.rectTransform.localScale = Vector3.one * Mathf.SmoothStep(1, 1.03f, t / openingDuration);
            yield return null;
        }
        ShowReunionShot(2);
        yield return new WaitForSecondsRealtime(.45f);
        speaker.gameObject.SetActive(true);
        dialogue.Open();
        int current = 2;
        foreach (var page in Reunion) {
            if (current != page.shot) {
                current = page.shot;
                ShowReunionShot(current);
                if (current == 8) StartCoroutine(ZoomOut());
            }
            speaker.text = page.name;
            yield return ReadPage(page.line);
        }
        dialogue.Close();
        while (dialogue.GetComponent<UIFade>().Animating) yield return null;
        yield return new WaitForSecondsRealtime(.65f);
        yield return Fade(0, 1, .8f);
        illustration.gameObject.SetActive(false);
        backdrop.gameObject.SetActive(false);
        yield return Fade(1, 0, .5f);
        LarasRescued = true;
        if (CheckpointRun.Current) {
            CheckpointRun.Current.Data.rescued = true;
            CheckpointRun.Current.Reach(5, PlayerController.Instance.transform.position);
        }
        if (eastGate && arenaGate) {
            revealing = true;
            if (follow) {
                follow.RevealTarget = eastGate.transform;
                yield return Pan(0, 1);
            }
            yield return new WaitForSecondsRealtime(.3f);
            yield return eastGate.OpenAfterReunion(arenaGate.LiftSeconds, arenaGate.LiftHeight);
            yield return new WaitForSecondsRealtime(.7f);
            if (follow) yield return Pan(1, 0);
            StopReveal();
        }
        Release();
        OnLarasRescued?.Invoke();
    }

    public void RestoreStory(CheckpointRun.Save data) {
        completed = data.intro;
        enteredArena = data.checkpoint >= 4;
        LarasRescued = data.rescued;
        bossDefeated = reunionAvailable = data.defeated;
        if (bossDefeated) {
            var frames = Resources.LoadAll<Sprite>("LarasGate");
            System.Array.Sort(frames, (a,b) => string.CompareOrdinal(a.name,b.name));
            if (frames.Length > 0) reunionGate.GetComponent<SpriteRenderer>().sprite = frames[frames.Length-1];
            follow = FindAnyObjectByType<ScreenPixelCameraFollow>();
        }
        if (LarasRescued) eastGate.RestoreOpen(data.stairs);
    }
}
