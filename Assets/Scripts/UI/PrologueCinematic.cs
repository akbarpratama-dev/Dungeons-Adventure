using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Prolog pembuka. Memakai kotak dialog, potongan gambar, dan tombol lanjut yang sama dengan
// sinematik Grakthar (GraktharDialogue). Naskah: storyboard prolog scene 01 sampai 07E, ditambah 07F.
// Gambar dimuat satu per satu dari Resources/Prologue lalu dilepas, supaya tidak membebani memori
// selama bermain. Hanya scene 07 yang berupa klip video (PrologueFilm).
// Diputar sekali per sesi; "Coba Lagi" setelah Game Over langsung ke permainan.
public sealed class PrologueCinematic : MonoBehaviour
{
    private enum Enter { Cut, Dissolve, FadeFromBlack }

    private sealed class Shot
    {
        public string Image;
        public Enter Enter;
        public bool Auto;                  // maju sendiri; tombol lanjut tetap mempercepat
        public float Seconds;              // durasi gerak kamera, dan lama tampil bila tanpa teks
        public float ZoomFrom = 1f, ZoomTo = 1f;
        public Vector2 FocusFrom = new(.5f, .5f), FocusTo = new(.5f, .5f);   // 0..1, y ke atas
        public float ShakeFrom, ShakeTo;
        public float Lead, Tail;           // detik tanpa kotak dialog sebelum dan sesudah teks
        public (string speaker, string text)[] Pages = System.Array.Empty<(string, string)>();
    }

    private sealed class Layer
    {
        public RawImage Image;
        public AspectRatioFitter Framing;
        public PrologueFilm Film;
        public Shot Shot;
        public float Time;
    }

    private Material landscapeMaterial;
    private const string Narrator = "Narator";

    // Kamera hanya bergerak di scene 01, 03A, 05, dan 07. Adegan lain diam (zoom 1).
    private static readonly Shot[] Shots = {
        new() { Image = "PRO_01", Enter = Enter.FadeFromBlack, Auto = true, Seconds = 34f,
            ZoomFrom = 1.16f, ZoomTo = 1.16f, FocusFrom = new(0f, 1f), FocusTo = new(1f, 1f),
            Pages = new[] {
                (Narrator, "Dahulu kala, ada sebuah negeri bernama Sangkala."),
                (Narrator, "Tanahnya subur. Sawahnya terhampar sejauh mata memandang, dan sungainya begitu jernih sampai anak-anak bisa menghitung ikan."),
                (Narrator, "Orang-orang tua bilang, di Sangkala tak ada pintu yang perlu dikunci. Sebab tak ada satu pun perut yang lapar."),
                (Narrator, "Bertahun-tahun lamanya mereka hidup makmur seperti itu. Dan tak seorang pun menyangka, semuanya bisa berubah."),
            } },
        new() { Image = "PRO_02", Enter = Enter.Dissolve, Auto = true, Seconds = 0f,
            Pages = new[] {
                (Narrator, "Sampai pada suatu tahun, hujan tak kunjung datang."),
                (Narrator, "Sebulan mereka menunggu. Lalu tiga bulan. Lalu setahun. Sungai menyusut, dan tanah di sawah retak seperti piring tua."),
                (Narrator, "Kemudian hutan-hutan terbakar. Berhari-hari langit Sangkala tertutup asap, sampai anak-anak lupa bahwa langit itu dulunya biru."),
                (Narrator, "Tanah yang rusak tak lagi mau ditanami. Orang-orang mengantre sejak subuh demi segenggam beras, dan sering pulang dengan tangan kosong."),
            } },
        new() { Image = "PRO_03A", Enter = Enter.FadeFromBlack, Auto = true, Seconds = 4.5f,
            ZoomFrom = 1.12f, ZoomTo = 1.16f, FocusFrom = new(.1f, .5f), FocusTo = new(1f, .45f) },
        new() { Image = "PRO_03B", Seconds = 12f,
            Pages = new[] {
                ("Bima", "Harga makanan naik lagi."),
                ("Bima", "Kalau begini terus, entah bagaimana keluargaku bisa bertahan."),
                ("Arka", "Persediaan air di desa juga semakin menipis."),
                ("Bima", "Yang di atas sana sepertinya masih bisa makan dengan tenang."),
                ("Laras", "Kalau keadaan terus seperti ini, Sangkala tidak akan bertahan lama."),
            } },
        new() { Image = "PRO_03C", Seconds = 14f,
            Pages = new[] {
                ("Laras", "Eh, tapi beberapa hari ini aku mempelajari catatan tentang sebuah peradaban kuno, lho."),
                ("Laras", "Mereka pernah mengalami kemarau, kelaparan, dan perebutan kekuasaan."),
                ("Laras", "Hampir sama seperti yang terjadi pada Sangkala sekarang."),
                ("Arka", "Apa yang terjadi pada mereka?"),
                ("Laras", "Mereka berhasil bangkit. Bahkan membangun kembali negeri mereka."),
                ("Bima", "Kalau begitu, bagaimana cara mereka melakukannya?"),
                ("Laras", "Itulah yang ingin kucari tahu."),
                ("Laras", "Sebagian besar catatannya sudah rusak, tetapi ada satu petunjuk yang masih tersisa."),
            } },
        new() { Image = "PRO_03D", Seconds = 14f,
            Pages = new[] {
                ("Laras", "Catatan ini menyebutkan sebuah reruntuhan di wilayah utara."),
                ("Laras", "Konon, mereka menyimpan pengetahuan peradaban itu di sana sebelum menghilang."),
                ("Arka", "Kau yakin pengetahuan itu masih ada?"),
                ("Laras", "Tidak. Tapi simbol pada peta ini muncul berulang kali dalam catatan yang berbeda."),
                ("Laras", "Kurasa tempat itu bukan sekadar reruntuhan biasa."),
            } },
        new() { Image = "PRO_03C", Seconds = 3f,
            Pages = new[] {
                ("Bima", "Jadi, kita harus mendaki gunung, masuk ke bangunan tua, dan mencari sesuatu yang belum tentu ada?"),
                ("Laras", "Kurang lebih begitu."),
                ("Bima", "Bagus sekali. Sama sekali tidak terdengar berbahaya."),
                ("Arka", "Kalau pengetahuan itu bisa membantu Sangkala, kurasa kita harus mencobanya."),
                ("Laras", "Aku tidak bisa menjamin kita akan menemukan jawabannya."),
                ("Arka", "Aku tahu."),
                ("Bima", "Yah... ladang keluargaku juga tidak akan membaik kalau aku hanya duduk di sini."),
                ("Arka", "Besok pagi. Kita berangkat bersama."),
                ("Bima", "Baiklah. Tapi urusan bekal makanan, serahkan padaku."),
            } },
        // Gambar sama, kotak dialog hilang, tahan sebentar.
        new() { Image = "PRO_03C", Auto = true, Seconds = 1.6f },
        new() { Image = "PRO_04", Enter = Enter.FadeFromBlack, Auto = true, Seconds = 10f, Lead = 1.2f,
            Pages = new[] {
                (Narrator, "Berbekal sebuah catatan kuno dan harapan yang belum pasti, ketiganya memulai perjalanan menuju wilayah utara."),
            } },
        new() { Image = "PRO_05", Enter = Enter.Dissolve, Seconds = 8f, Lead = 1f,
            ZoomFrom = 1.18f, ZoomTo = 1.18f, FocusFrom = new(.4f, 0f), FocusTo = new(.7f, 1f),
            Pages = new[] {
                ("Laras", "Simbolnya sama dengan yang ada di catatan. Ini tempatnya."),
                ("Bima", "Tempat yang cukup meyakinkan untuk mencari masalah."),
            } },
        new() { Image = "PRO_06", Enter = Enter.FadeFromBlack, Seconds = 14f,
            Pages = new[] {
                ("Laras", "Aku pernah melihat simbol ini di catatan."),
                ("Bima", "Hei, bagaimana dengan batu ini?"),
                ("Laras", "Jangan sentuh apa pun dulu. Aku belum tahu fungsinya."),
                ("Bima", "Tenang, aku cuma melihat."),
                ("Bima", "Mungkin ini yang kita cari..."),
                (Narrator, "Bima pun mengangkat sedikit batu itu."),
            } },
        new() { Image = "PRO_07A", Auto = true, Seconds = 2.8f, ZoomTo = 1.05f },
        new() { Image = "PRO_07B", Auto = true, Seconds = 3.2f, ZoomTo = 1.06f, ShakeTo = .0015f },
        new() { Image = "PRO_07C", Auto = true, Seconds = 3f, ZoomFrom = 1.32f, ZoomTo = 1.36f,
            FocusFrom = new(.62f, 0f), FocusTo = new(.62f, 0f), ShakeFrom = .001f, ShakeTo = .002f,
            Pages = new[] { ("Laras", "Bima! Letakkan kembali!") } },
        new() { Image = "PRO_07D", Auto = true, Seconds = 3f, ZoomFrom = 1.04f, ZoomTo = 1.06f, ShakeFrom = .002f, ShakeTo = .003f,
            Pages = new[] { ("Bima", "Aku sudah meletakkannya!") } },
        new() { Image = "PRO_07E", Auto = true, Seconds = 3.5f, ZoomFrom = 1.12f, ZoomTo = 1.05f, ShakeFrom = .002f, ShakeTo = .007f,
            Pages = new[] { ("Arka", "Laras! Bima! Pegang tanganku!") } },
        new() { Image = "PRO_07F", Auto = true, Seconds = 2.7f, ZoomFrom = 1.05f, ZoomTo = 1.14f, ShakeFrom = .005f, ShakeTo = .009f },
    };

    [SerializeField] private KiDialogueBox dialogue;
    [SerializeField] private GameObject kiPortrait;
    [SerializeField] private Text speaker;

    [Header("Ritme")]
    [Tooltip("Matikan untuk langsung bermain saat menguji level di Editor.")]
    [SerializeField] private bool playOnStart = true;
    [Tooltip("Waktu baca minimum setelah teks otomatis selesai diketik.")]
    [SerializeField, Min(0)] private float autoHold = 1.1f;
    [SerializeField, Min(0)] private float autoHoldPerCharacter = .015f;
    [SerializeField, Min(.05f)] private float fadeSeconds = .8f;
    [SerializeField, Min(.05f)] private float dissolveSeconds = 1.4f;
    [SerializeField, Min(.1f)] private float skipHoldSeconds = .8f;
    [Header("Perkenalan karakter")]
    [SerializeField] private Color introBackdrop = Color.black;
    [SerializeField, Min(.05f)] private float introRiseSeconds = .7f;
    [Tooltip("Terang karakter yang sudah diperkenalkan selagi yang berikutnya naik.")]
    [SerializeField, Range(0, 1)] private float introDim = .55f;

    [Header("Getaran")]
    [Tooltip("0 = tanpa getaran layar (reduced motion).")]
    [SerializeField, Range(0, 1)] private float shakeStrength = 1f;


    private readonly InputAction advance = new("Advance", InputActionType.Button, "<Keyboard>/e");
    private readonly InputAction skip = new("SkipPrologue", InputActionType.Button, "<Keyboard>/escape");
    private Image matte, curtain;
    private Layer front, back;
    private PrologueFilm upcoming;
    private readonly List<PrologueFilm> films = new();
    private Text skipLabel;
    private UIFade box;
    private bool playing, ending, boxOpen, portraitWasVisible;
    private float timeScaleBefore, skipHeld;

    public bool Playing => playing;

    private void Awake() {
        advance.AddBinding("<Keyboard>/space");
        advance.AddBinding("<Keyboard>/enter");
        advance.AddBinding("<Mouse>/leftButton");
        advance.AddBinding("<Gamepad>/buttonSouth");
        skip.AddBinding("<Gamepad>/start");
    }

    private void Start() {
        if (!playOnStart || SceneFlow.InMenu || SceneFlow.Resuming || !dialogue) { return; }
        Begin();
        StartCoroutine(Play());
    }

    private void Begin() {
        playing = true;
        timeScaleBefore = Time.timeScale;
        Time.timeScale = 0f;
        GameplayState.IsInDialog = true;
        advance.Enable();
        skip.Enable();

        box = dialogue.GetComponent<UIFade>();
        portraitWasVisible = kiPortrait.activeSelf;
        kiPortrait.SetActive(false);
        speaker.gameObject.SetActive(true);
        dialogue.SetCinematicLayout(true);

        Transform parent = dialogue.transform.parent;
        int below = dialogue.transform.GetSiblingIndex();
        matte = CreateOverlay<Image>("Prologue matte", parent);
        matte.color = Color.black;
        matte.transform.SetSiblingIndex(below);
        back = CreateLayer("Prologue shot A", parent, below + 1);
        front = CreateLayer("Prologue shot B", parent, below + 2);
        curtain = CreateOverlay<Image>("Prologue fade", parent);
        curtain.color = Color.black;
        curtain.transform.SetAsLastSibling();
        CreateSkipLabel(parent);
    }

    private IEnumerator Play() {
        for (int i = 0; i < Shots.Length; i++) {
            Shot shot = Shots[i];
            PrologueFilm film = null;
            yield return Cue(shot.Image, f => film = f);

            if (shot.Enter != Enter.Cut || shot.Pages.Length == 0) { yield return CloseBox(); }
            if (shot.Enter == Enter.FadeFromBlack && curtain.color.a < 1f) { yield return Fade(Color.black, 0f, 1f, fadeSeconds); }
            Show(shot, film, shot.Enter == Enter.Dissolve);
            if (i + 1 < Shots.Length && IsClip(Shots[i + 1].Image)) { upcoming = Open(Shots[i + 1].Image); }
            if (shot.Enter == Enter.FadeFromBlack) { yield return Fade(Color.black, 1f, 0f, fadeSeconds); }
            if (shot.Enter == Enter.Dissolve) { yield return Dissolve(); }

            yield return Wait(shot.Lead);
            foreach (var (who, text) in shot.Pages) {
                bool named = who != Narrator;
                speaker.text = named ? who : "";
                dialogue.SetCinematicLayout(true, named);
                if (!boxOpen) { dialogue.Open(); boxOpen = true; }
                yield return ReadPage(text, shot.Auto);
            }
            if (shot.Tail > 0f) {
                yield return CloseBox();
                yield return Wait(shot.Tail);
            }
            if (shot.Image == "PRO_02") { yield return IntroduceHeroes(); }
            // Adegan otomatis menunggu gerak kameranya selesai, kecuali pemain menekan lanjut.
            while (shot.Auto && front.Time < shot.Seconds && !advance.WasPressedThisFrame()) { yield return null; }
        }

        // Cahaya altar menelan mereka, lalu Arka sendirian di kastil.
        yield return CloseBox();
        yield return Fade(new Color(.86f, .97f, 1f), 0f, 1f, .45f);
        yield return Hold(.35f);
        for (float t = 0f; t < 1.1f; t += Step) {
            curtain.color = Color.Lerp(new Color(.86f, .97f, 1f), Color.black, Mathf.SmoothStep(0f, 1f, t / 1.1f));
            yield return null;
        }
        yield return Finish(1.2f);
    }

    // 2,5A–D. Kalimat pembuka masih di atas gambar kemarau, lalu tiap karakter naik dari balik
    // kotak dialog seperti guntingan poster. Ikut hilang bersama matte saat prolog dilewati.
    private IEnumerator IntroduceHeroes() {
        yield return ReadPage("Namun di masa sesulit itu pun, masih ada tiga anak muda yang percaya Sangkala bisa pulih.", true);
        yield return CloseBox();
        yield return Fade(Color.black, 0f, 1f, fadeSeconds);
        Clear(front);

        // Latar memenuhi layar; potret disusun di bingkai 16:9 supaya jaraknya sama di semua layar.
        var stage = CreateOverlay<Image>("Prologue 2.5", matte.transform);
        stage.color = introBackdrop;
        var frame = CreateOverlay<Image>("Frame", stage.transform);
        frame.color = Color.clear;
        var fitter = frame.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 16f / 9f;
        // Potong di belakang kotak dialog, supaya karakter tidak mengintip di bawahnya saat naik.
        const float floor = .2f;
        var clip = CreateOverlay<Image>("Clip", frame.transform);
        clip.color = Color.clear;
        clip.rectTransform.anchorMin = new Vector2(0f, floor);
        clip.gameObject.AddComponent<RectMask2D>();
        var row = CreateOverlay<Image>("Cast", clip.transform);
        row.color = Color.clear;
        row.rectTransform.anchorMin = new Vector2(0f, -floor / (1f - floor));   // kembali ke ukuran bingkai

        var cast = new[] {
            (name: "Arka", x: .50f, line: "Ada Arka,"),
            (name: "Bima", x: .785f, line: "Bima,"),
            (name: "Laras", x: .215f, line: "dan Laras.")
        };
        var portraits = new RawImage[cast.Length];
        for (int i = 0; i < cast.Length; i++) {
            var portrait = CreateOverlay<RawImage>(cast[i].name, row.transform);
            yield return Load("PRO_025_" + cast[i].name, t => portrait.texture = t);
            portrait.enabled = portrait.texture != null;
            Place(portrait, cast[i].x, 0f);
            portraits[i] = portrait;
        }

        portraits[0].transform.SetAsLastSibling(); // Arka di depan saat ujung jubah bertumpuk.
        var sparks = CreateOverlay<PrologueSparks>("Sparks", frame.transform);
        yield return Fade(Color.black, 1f, 0f, .4f);
        speaker.text = "";
        dialogue.SetCinematicLayout(true, false);

        for (int i = 0; i < cast.Length; i++) {
            if (!boxOpen) { dialogue.Open(); boxOpen = true; }
            dialogue.Say(cast[i].line);
            while (box.Animating) { yield return null; }
            sparks.Burst(cast[i].x, .3f);
            for (float t = 0f; ; t += Step) {
                float k = Mathf.Clamp01(t / introRiseSeconds);
                Place(portraits[i], cast[i].x, 1f - Mathf.Pow(1f - k, 3f));
                if (i > 0) { portraits[i - 1].color = Shade(Mathf.Lerp(1f, introDim, k)); }
                if (k >= 1f) { break; }
                yield return null;
                if (advance.WasPressedThisFrame() && dialogue.IsTyping) { dialogue.CompleteLine(); }
            }
            while (dialogue.IsTyping) {
                yield return null;
                if (advance.WasPressedThisFrame()) { dialogue.CompleteLine(); }
            }
            yield return Wait(.85f);
        }

        for (float t = 0f; ; t += Step) {
            float k = Mathf.Clamp01(t / .3f);
            portraits[0].color = portraits[1].color = Shade(Mathf.Lerp(introDim, 1f, k));
            if (k >= 1f) { break; }
            yield return null;
        }
        yield return Wait(1.6f);
        yield return Fade(Color.black, 0f, 1f, fadeSeconds);
        yield return CloseBox();
        Destroy(stage.gameObject);
    }

    // rise 0 = tersembunyi di bawah layar, 1 = berdiri dengan pinggang tertutup kotak dialog.
    private static void Place(RawImage portrait, float x, float rise) {
        const float height = .68f, standing = .31f;
        const float halfWidth = height * 724f / 714f * 9f / 32f;
        float y = Mathf.Lerp(-height, standing, rise);
        RectTransform rect = portrait.rectTransform;
        rect.anchorMin = new Vector2(x - halfWidth, y);
        rect.anchorMax = new Vector2(x + halfWidth, y + height);
    }

    private static Color Shade(float value) => new(value, value, value, 1f);

    private IEnumerator ReadPage(string text, bool auto) {
        dialogue.Say(text);
        float hold = autoHold + autoHoldPerCharacter * text.Length;
        while (true) {
            yield return null;
            if (advance.WasPressedThisFrame()) {
                if (!dialogue.IsTyping) { yield break; }
                dialogue.CompleteLine();
            }
            if (!auto || dialogue.IsTyping) { continue; }
            hold -= Step;
            if (hold <= 0f) { yield break; }
        }
    }

    private IEnumerator Skip() {
        Color from = curtain.color;
        dialogue.Close();
        boxOpen = false;
        curtain.gameObject.SetActive(true);
        for (float t = 0f; t < .4f; t += Step) {
            curtain.color = Color.Lerp(new Color(0f, 0f, 0f, from.a), Color.black, t / .4f);
            yield return null;
        }
        yield return Finish(.6f);
    }

    // Layar sudah gelap: buang gambar, lalu buka permainan.
    private IEnumerator Finish(float reveal) {
        ending = true;
        curtain.color = Color.black;
        matte.gameObject.SetActive(false);
        Clear(front);
        Clear(back);
        DiscardAll();
        skipLabel.gameObject.SetActive(false);
        while (box.Animating) { yield return null; }
        yield return Resources.UnloadUnusedAssets();
        yield return Hold(.3f);
        if (PlayerController.Instance) yield return WakeUp(reveal);
        else yield return Fade(Color.black, 1f, 0f, reveal);
        Release();
    }

    private Canvas gameplayHud;
    private ScreenPixelCameraFollow wakeCamera;
    private SpriteRenderer actor, weapon, pose;
    private Sprite handArt, lidsArt;
    private bool wasHidden, weaponHidden;

    private SpriteRenderer PoseLayer(Sprite sprite, Vector2 offset, int order) {
        var layer = new GameObject("Arka wake pose").AddComponent<SpriteRenderer>();
        layer.transform.SetParent(order == 0 ? actor.transform : pose.transform, false);
        layer.transform.localPosition = offset;
        layer.sprite = sprite;
        layer.sharedMaterial = actor.sharedMaterial;
        layer.sortingLayerID = actor.sortingLayerID;
        layer.sortingOrder = actor.sortingOrder + order;
        return layer;
    }

    // Small overlays aligned to the 16 PPU idle pose. Keep the player's physics stationary.
    private static Sprite WakeDetail(params string[] rows) {
        int w = rows[0].Length, h = rows.Length;
        var tex = new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point };
        Color32[] palette = { new(0,0,0,0), new(29,16,22,255), new(84,42,32,255),
            new(143,78,49,255), new(232,157,111,255), new(255,207,162,255) };
        for (int y=0; y<h; y++)
            for (int x=0; x<w; x++)
                tex.SetPixel(x,h-1-y,palette[rows[y][x]-'0']);
        tex.Apply();
        return Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,16);
    }

    private IEnumerator WakeUp(float reveal) {
        var player = PlayerController.Instance;
        var hud = FindAnyObjectByType<HUDController>();
        var canvas = hud ? hud.GetComponentInParent<Canvas>() : null;
        if (canvas && canvas.enabled && !dialogue.transform.IsChildOf(canvas.transform)) {
            gameplayHud = canvas;
            canvas.enabled = false;
        }
        wakeCamera = FindAnyObjectByType<ScreenPixelCameraFollow>();
        if (wakeCamera) wakeCamera.WakeZoom = 1;
        actor = player.GetComponent<SpriteRenderer>();
        wasHidden = actor.forceRenderingOff;
        actor.forceRenderingOff = true;
        var sword = player.GetComponentInChildren<Sword>();
        weapon = sword ? sword.GetComponentInChildren<SpriteRenderer>() : null;
        if (weapon) {
            weaponHidden = weapon.forceRenderingOff;
            weapon.forceRenderingOff = true;
        }
        pose = PoseLayer(actor.sprite, Vector2.zero, 0);
        handArt = WakeDetail("0111100","1333210","1323210","1233210","0122221","0133321","0012221","0014410","0011100");
        lidsArt = WakeDetail("004444","055554","011114","045554");
        var lids = PoseLayer(lidsArt, new Vector2(4,6)/16f, 1);
        var hand = PoseLayer(handArt, new Vector2(7.5f,4.5f)/16f, 2);
        pose.transform.localRotation = Quaternion.Euler(0,0,-32);
        pose.transform.localPosition = Vector3.down*.43f;
        yield return Fade(Color.black,1,0,reveal);
        speaker.gameObject.SetActive(true);
        speaker.text = "Arka";
        dialogue.SetCinematicLayout(true, true);
        dialogue.Open();
        boxOpen = true;
        StartCoroutine(OpenEyes(lids));
        yield return ReadPage("Ugh...",false);
        lids.enabled = false;
        for (float t=0; t<.65f; t+=Step) {
            float k = Mathf.SmoothStep(0,1,t/.65f);
            pose.transform.localRotation = Quaternion.Euler(0,0,-32*(1-k));
            pose.transform.localPosition = Vector3.down*(.43f*(1-k));
            hand.transform.localPosition = new Vector2(7.5f,4.5f-12*k)/16f;
            yield return null;
        }
        hand.enabled = false;
        pose.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        pose.flipX = true;
        yield return ReadPage("Laras...?",false);
        pose.flipX = false;
        yield return ReadPage("Bima?",false);
        yield return ReadPage("Sepertinya aku harus mencari mereka.",false);
        yield return CloseBox();
        for (float t=0; wakeCamera && t<.85f; t+=Step) {
            wakeCamera.WakeZoom = Mathf.SmoothStep(1,0,t/.85f);
            yield return null;
        }
    }

    private IEnumerator OpenEyes(SpriteRenderer lids) {
        yield return Hold(.35f);
        if (!lids || !lids.enabled) yield break;
        lids.transform.localScale = new Vector3(1,.55f,1);
        yield return Hold(.22f);
        if (lids) lids.enabled = false;
    }

    private void RestoreGameplay() {
        if (gameplayHud) gameplayHud.enabled = true;
        if (wakeCamera) wakeCamera.WakeZoom = 0;
        if (actor) actor.forceRenderingOff = wasHidden;
        if (weapon) weapon.forceRenderingOff = weaponHidden;
        if (pose) Destroy(pose.gameObject);
        foreach (var art in new[] { handArt, lidsArt }) {
            if (!art) continue;
            Destroy(art.texture);
            Destroy(art);
        }
    }

    private void Release() {
        if (landscapeMaterial) Destroy(landscapeMaterial);
        DiscardAll();
        RestoreGameplay();
        if (!playing) { return; }
        playing = false;
        advance.Disable();
        skip.Disable();
        if (dialogue) { dialogue.SetCinematicLayout(false); }
        if (speaker) { speaker.gameObject.SetActive(false); }
        if (kiPortrait) { kiPortrait.SetActive(portraitWasVisible); }
        foreach (Component c in new Component[] { matte, curtain, skipLabel, front?.Image, back?.Image }) {
            if (c) { Destroy(c.gameObject); }
        }
        Time.timeScale = timeScaleBefore;
        GameplayState.IsInDialog = false;
    }

    private void Update() {
        if (!playing) { return; }
        MoveCamera(front);
        MoveCamera(back);
        if (ending) { return; }

        skipHeld = skip.IsPressed() ? skipHeld + Step : 0f;
        Color c = skipLabel.color;
        c.a = Mathf.Lerp(.55f, 1f, skipHeld / skipHoldSeconds);
        skipLabel.color = c;
        if (skipHeld < skipHoldSeconds) { return; }
        ending = true;
        StopAllCoroutines();
        StartCoroutine(Skip());
    }

    // ---------------------------------------------------------------- gambar & kamera
    // Pan dan zoom lewat uvRect: bingkai selalu penuh, tepi gambar tidak pernah terlihat.
    private void MoveCamera(Layer layer) {
        if (layer.Shot == null) { return; }
        layer.Time += Step;
        Shot s = layer.Shot;
        float k = Mathf.SmoothStep(0f, 1f, layer.Time / Mathf.Max(.01f, s.Seconds));
        float size = 1f / Mathf.Lerp(s.ZoomFrom, s.ZoomTo, k);
        float free = 1f - size;
        Vector2 focus = Vector2.Lerp(s.FocusFrom, s.FocusTo, k);
        Vector2 shake = Random.insideUnitCircle * (Mathf.Lerp(s.ShakeFrom, s.ShakeTo, k) * shakeStrength);
        layer.Image.uvRect = new Rect(
            Mathf.Clamp(focus.x * free + shake.x, 0f, free),
            Mathf.Clamp(focus.y * free + shake.y, 0f, free), size, size);
    }

    private void Show(Shot shot, PrologueFilm film, bool keepPrevious) {
        Texture texture = film.Texture;
        (front, back) = (back, front);
        front.Image.transform.SetSiblingIndex(back.Image.transform.GetSiblingIndex());
        // Scene 1 pans by fractions of a pixel. Keep sharpening for the static drought shot only.
        bool sharpen = shot.Image == "PRO_02";
        if (sharpen && !landscapeMaterial) {
            var shader = Resources.Load<Shader>("Prologue/Landscape");
            if (shader) landscapeMaterial = new Material(shader);
        }
        front.Image.material = sharpen ? landscapeMaterial : null;
        front.Film = film;
        front.Image.texture = texture;
        front.Framing.aspectRatio = texture ? (float)texture.width / texture.height : 16f / 9f;
        front.Shot = shot;
        front.Time = 0f;
        front.Image.color = keepPrevious ? new Color(1f, 1f, 1f, 0f) : Color.white;
        front.Image.gameObject.SetActive(true);
        MoveCamera(front);
        film.Play();
        if (!keepPrevious) { Clear(back); }
    }

    private IEnumerator Dissolve() {
        for (float t = 0f; t < dissolveSeconds; t += Step) {
            front.Image.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, t / dissolveSeconds));
            yield return null;
        }
        front.Image.color = Color.white;
        Clear(back);
    }

    private void Clear(Layer layer) {
        PrologueFilm old = layer.Film;
        layer.Film = null;
        layer.Shot = null;
        layer.Image.texture = null;
        layer.Image.gameObject.SetActive(false);
        Layer other = layer == front ? back : front;
        if (old != null && old != other.Film) { Discard(old); }
    }

    private static bool IsClip(string image) => image.StartsWith("PRO_07");

    private PrologueFilm Open(string image) {
        var film = new PrologueFilm(image, IsClip(image), transform);
        films.Add(film);
        return film;
    }

    private static IEnumerator Await(PrologueFilm film) {
        for (float t = 0f; !film.Ready && !film.Failed && t < 4f; t += Step) { yield return null; }
    }

    // Klip ditunggu sampai frame pertamanya siap; gambar diam langsung dimuat.
    private IEnumerator Cue(string image, System.Action<PrologueFilm> done) {
        if (front.Film != null && front.Film.Name == image) { done(front.Film); yield break; }   // gambar sama, teruskan
        PrologueFilm film = upcoming != null && upcoming.Name == image ? upcoming : Open(image);
        upcoming = null;
        yield return Await(film);
        if (!film.Ready) { yield return Load(image, film.UseStill); }
        done(film);
    }

    private void Discard(PrologueFilm film) {
        films.Remove(film);
        film.Dispose();
    }

    private void DiscardAll() {
        foreach (PrologueFilm film in films) { film.Dispose(); }
        films.Clear();
        upcoming = null;
    }

    private IEnumerator Load(string image, System.Action<Texture2D> done) {
        ResourceRequest request = Resources.LoadAsync<Texture2D>("Prologue/" + image);
        yield return request;
        if (!request.asset) { Debug.LogWarning("Gambar prolog tidak ada: Resources/Prologue/" + image, this); }
        done(request.asset as Texture2D);
    }

    // ---------------------------------------------------------------- alat bantu
    private static float Step => Mathf.Min(Time.unscaledDeltaTime, .05f);

    // Jeda yang bisa dipercepat pemain.
    private IEnumerator Wait(float seconds) {
        for (float t = 0f; t < seconds; t += Step) {
            yield return null;
            if (advance.WasPressedThisFrame()) { yield break; }
        }
    }

    private static IEnumerator Hold(float seconds) {
        for (float t = 0f; t < seconds; t += Step) { yield return null; }
    }

    private IEnumerator CloseBox() {
        if (!boxOpen) { yield break; }
        dialogue.Close();
        boxOpen = false;
        while (box.Animating) { yield return null; }
    }

    private IEnumerator Fade(Color color, float from, float to, float duration) {
        curtain.gameObject.SetActive(true);
        for (float t = 0f; t < duration; t += Step) {
            color.a = Mathf.SmoothStep(from, to, t / duration);
            curtain.color = color;
            yield return null;
        }
        color.a = to;
        curtain.color = color;
        curtain.gameObject.SetActive(to > 0f);
    }

    private void CreateSkipLabel(Transform parent) {
        skipLabel = CreateOverlay<Text>("Prologue skip", parent);
        skipLabel.font = speaker.font;
        skipLabel.fontSize = Mathf.RoundToInt(speaker.fontSize * .62f);
        skipLabel.text = "Tahan Esc untuk lewati";
        skipLabel.alignment = TextAnchor.UpperRight;
        skipLabel.color = new Color32(232, 226, 212, 140);
        skipLabel.rectTransform.offsetMax = new Vector2(-skipLabel.fontSize, -skipLabel.fontSize * .7f);
        var outline = skipLabel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, .85f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        skipLabel.transform.SetAsLastSibling();
    }

    private static Layer CreateLayer(string label, Transform parent, int sibling) {
        var layer = new Layer { Image = CreateOverlay<RawImage>(label, parent) };
        layer.Framing = layer.Image.gameObject.AddComponent<AspectRatioFitter>();
        layer.Framing.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        layer.Image.transform.SetSiblingIndex(sibling);
        layer.Image.gameObject.SetActive(false);
        return layer;
    }

    private static T CreateOverlay<T>(string label, Transform parent) where T : Graphic {
        var overlay = new GameObject(label, typeof(RectTransform)).AddComponent<T>();
        RectTransform rect = overlay.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        overlay.raycastTarget = false;
        return overlay;
    }

    private void OnDisable() {
        StopAllCoroutines();
        if (playing && dialogue) { box.SetVisibleImmediate(false); }
        Release();
    }

    private void OnDestroy() {
        advance.Dispose();
        skip.Dispose();
    }
}
