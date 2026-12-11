// Naskah Ki Lintang V2. Status percakapan dan pembelian disimpan terpisah selama run.
internal static class KiLintangDialogueV2
{
    public static readonly string[] Intro = {
        "Oh? Ada tamu rupanya. Hehe... sudah lama aku tidak melihat orang sampai ke sini.",
        "Panggil saja aku Ki Lintang. Tenanglah, kau bisa beristirahat di sini.",
        "Kau membawa kristal hijau, bukan? Namanya Kristal Nyr. Dengan lentera ini, aku bisa menggunakan kekuatannya untuk membantumu.",
        "Aku bisa memperkuat tubuhmu, pedangmu, menambah cadangan tenagamu, atau memulihkan lukamu.",
        "Oh, ya. Gerbang di sebelah timur menuju penjaga dungeon. Dia jauh lebih kuat dari monster yang kau temui tadi.",
        "Kalau belum siap, coba lihat lorong di sebelah utara. Tempat itu gelap dan dipenuhi monster yang lebih kuat.",
        "Memang berbahaya, tapi kau bisa mengumpulkan lebih banyak kristal di sana. Kau boleh memperkuat dirimu dulu, lalu kembali ke sini setelahnya.",
        "Tidak perlu terburu-buru. Nah, ada yang bisa kubantu?"
    };
    public static readonly string[] MainChoices = {
        "Perkuat kemampuanku",
        "Aku ingin bertanya",
        "Aku akan melanjutkan perjalanan"
    };
    public static readonly string[] TopicChoices = {
        "Siapa sebenarnya Ki Lintang?",
        "Apa yang ada di lorong utara?",
        "Apa yang ada di balik gerbang timur?",
        "Apakah aku harus pergi ke utara?",
        "Dari mana asal Kristal Nyr?",
        "Kembali"
    };
    public static readonly string[][] Topics = {
        new[] { "Aku? Hehe... aku hanya orang tua yang sudah terlalu lama tinggal di tempat ini.", "Selama lentera ini masih menyala, setidaknya ada tempat bagi pengembara untuk beristirahat." },
        new[] { "Tempat itu sudah lama tidak aman. Kau akan menemui lebih banyak monster yang kuat di sana.", "Tapi dari monster-monster itu, kau bisa mendapatkan lebih banyak Kristal Nyr untuk memperkuat dirimu.", "Kalau keadaan mulai memburuk, kembalilah ke sini. Tidak perlu memaksakan diri." },
        new[] { "Penjaga dungeon. Dia bukan monster biasa.", "Saranku, jangan terus menyerang. Perhatikan gerakannya, hindari serangannya, lalu cari kesempatan untuk membalas." },
        new[] { "Tidak harus. Kalau kau merasa cukup kuat, kau bisa langsung menuju gerbang timur.", "Tapi sedikit persiapan tambahan tidak ada salahnya, bukan?" },
        new[] { "Banyak makhluk di tempat ini menyimpan energi aneh di dalam tubuhnya.", "Ketika mereka dikalahkan, terkadang energi itu tertinggal dalam bentuk kristal. Lentera ini bisa memanfaatkan kekuatan tersebut." },
    };
    public const string ReturnCritical = "Ya ampun, lihat keadaanmu. Istirahatlah dulu sebelum kembali bertarung.";
    public const string ReturnUpgrade = "Bagaimana peningkatan yang kuberikan tadi? Cukup membantu, bukan?";
    public const string ReturnDefault = "Oh, masih ada yang kau perlukan?";
    public const string LeaveCritical = "Kau yakin ingin pergi dalam keadaan seperti itu? Hmm... baiklah. Tapi berhati-hatilah.";
    public const string LeaveUpgraded = "Nah, sekarang kau sudah lebih kuat. Gunakan kekuatan itu sebaik-baiknya.";
    public const string LeaveDefault = "Baiklah. Hati-hati di luar sana, anak muda.";
    public const string RecoveryFull = "Kau masih terlihat bugar. Simpan saja kristalmu untuk keperluan lain.";
    public const string RecoveryPoor = "Aku ingin membantumu, tapi aku masih membutuhkan kristal tambahan.";
    public const string NyrPoor = "Hmm... kristalmu belum cukup. Kau bisa mencari kristal tambahan atau memilih peningkatan lain.";
    public const string EmptyNyr = "Wah, kristalmu sudah habis rupanya. Semoga peningkatan tadi cukup membantumu.";
    public const string AllMax = "Luar biasa. Sudah lama aku tidak menempa kekuatan sebanyak ini.";
    public const string MaxLevel = "Hehe... yang satu ini sudah tidak bisa kuperkuat lagi.";
    public const string Cancel = "Berubah pikiran? Tidak apa-apa.";
    public const string Recovered = "Nah! Lebih baik, bukan? Jaga dirimu baik-baik di luar sana.";
    public const string ForgeWelcome = "Coba kulihat kristal yang kau bawa. Hmm... apa yang ingin kau perkuat?";
    public const string AskTopics = "Tentu saja. Apa yang ingin kau ketahui?";
    public const string AskAgain = "Ada lagi yang bisa kubantu?";
    public const string LeaveSignature = "Semoga cahaya lentera selalu menyertai langkahmu.";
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
