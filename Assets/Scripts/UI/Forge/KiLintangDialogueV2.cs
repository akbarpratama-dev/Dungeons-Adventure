// Naskah Ki Lintang V2. Status percakapan dan pembelian disimpan terpisah selama run.
internal static class KiLintangDialogueV2
{
    public static readonly string[] Intro = {
        "Oh?",
        "Ada tamu rupanya.",
        "Hehe… sudah lama aku tidak melihat orang sampai ke sini.",
        "Panggil saja aku Ki Lintang.",
        "Tenanglah, kau bisa beristirahat di sini.",
        "Kalau kristalmu belum cukup, anak muda, mungkin kau bisa menjelajahi sudut lain kastel ini.",
        "Itu Kristal Nyr yang kau bawa, kan?",
        "Dengan lentera ini, aku bisa memakai kekuatannya untuk menempa perlengkapanmu.",
        "Gerbang di sebelah timur itu terkunci.",
        "Dulu aku pernah melihat penjaganya membawa sesuatu ke lorong utara, mungkin kamu bisa mencarinya di sana."
    };
    public const string IntroOffer = "Kalau kau menemukan lebih banyak kristal di sana, kau bisa membawanya kembali ke sini.";
    // Naskah reuni untuk saat alur kunci sudah tersedia.
    public static readonly (bool arka, string text)[] Reunion = {
        (false, "Ah, kau pulang juga."),
        (false, "Syukurlah."),
        (false, "Aku sempat khawatir."),
        (true, "Aku menemukan ini di lorong utara."),
        (false, "Ya, itu kunci gerbang timur."),
        (false, "Di balik gerbang itu ada Grakthar."),
        (false, "Dia penguasa dungeon ini."),
        (false, "Namanya sudah lama dikenal karena kebengisannya."),
        (false, "Grakthar lawan yang berat.")
    };
    public const string ReunionOffer = "Kalau kau mau, aku bisa membantumu.";
    public const string Farewell = "Baiklah, anak muda. Semoga cahaya lentera selalu menyertai langkahmu.";
    public const string RecoveryFull = "Kau masih terlihat bugar. Simpan saja kristalmu untuk keperluan lain.";
    public const string RecoveryPoor = "Aku ingin membantumu, tapi aku masih membutuhkan kristal tambahan.";
    public const string NyrPoor = "Hmm... kristalmu belum cukup. Kau bisa mencari kristal tambahan atau memilih peningkatan lain.";
    public const string EmptyNyr = "Wah, kristalmu sudah habis rupanya. Semoga peningkatan tadi cukup membantumu.";
    public const string AllMax = "Luar biasa. Sudah lama aku tidak menempa kekuatan sebanyak ini.";
    public const string MaxLevel = "Hehe... yang satu ini sudah tidak bisa kuperkuat lagi.";
    public const string Cancel = "Berubah pikiran? Tidak apa-apa.";
    public const string Recovered = "Nah! Lebih baik, bukan? Jaga dirimu baik-baik di luar sana.";
    public const string ForgeWelcome = "Coba kulihat kristal yang kau bawa. Hmm... apa yang ingin kau perkuat?";
    public const string AskAgain = "Ada lagi yang bisa kubantu?";
    public const string RecoveryBefore = "Duduklah sebentar. Ini tidak akan lama.";
    public static readonly string[] UpgradeSelection = {
        "Tubuh yang kuat bisa membantumu bertahan lebih lama.",
        "Kalau kau ingin seranganmu lebih kuat, aku bisa membantu menempa pedangmu.",
        "Sering kehabisan tenaga saat bertarung? Nah, aku bisa membantumu dengan itu."
    };
    public static readonly string[] RecoverySelection = {
        "Astaga, lukamu cukup parah. Sebaiknya pulihkan dirimu dulu.",
        "Hmm... sepertinya kau mengalami pertarungan yang cukup berat.",
        "Ada luka di tubuhmu. Mau kubantu memulihkannya?"
    };
    public static readonly string[] UpgradeSuccess = {
        "Nah, sudah selesai. Tubuhmu sekarang lebih kuat.",
        "Hehe... tubuhmu sudah jauh lebih kuat. Tapi tetap hindari serangan, ya.",
        "Coba ayunkan pedangmu nanti. Kau akan merasakan perbedaannya.",
        "Bagus! Pedangmu sudah mencapai kekuatan terbaiknya. Tinggal bagaimana kau menggunakannya.",
        "Nah, sekarang kau punya lebih banyak tenaga untuk menyerang dan menghindar.",
        "Tenagamu sudah jauh lebih besar. Gunakan dengan bijak."
    };
    public static readonly string[] Confirmation = {
        "Tingkatkan Vitalitas dengan {0} Nyr?",
        "Tingkatkan Vitalitas ke level maksimum dengan {0} Nyr?",
        "Perkuat tebasan pedang dengan {0} Nyr?",
        "Tingkatkan Tebasan Kuat ke level maksimum dengan {0} Nyr?",
        "Tambah cadangan stamina dengan {0} Nyr?",
        "Tingkatkan Cadangan Stamina ke level maksimum dengan {0} Nyr?",
        "Pulihkan seluruh Heart dengan {0} Nyr?"
    };
}
