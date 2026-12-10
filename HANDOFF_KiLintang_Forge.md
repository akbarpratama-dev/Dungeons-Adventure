# Handoff — Ki Lintang & Meja Tempa Lentera (brief v2)

Brief sumber: `~/Desktop/Dungeon_Survivor_Ki_Lintang_Forge_Claude_Prompt_v2.md` (menggantikan GDD bagian 8 lama).
Permintaan pemilik tambahan:
- UI mengikuti referensi (bingkai kayu, perkamen, aksen emas).
- Background blur saat menu tempa terbuka.
- Transisi halus (fade/pop) saat panel/tombol berganti.
- Teks dialog di luar menu muncul seperti diketik.
- Ki Lintang punya watak; bahasanya manusiawi. Hindari kalimat puitis kosong, sebut angka nyata (mis. "Lv. 1 → Lv. 2").
- Interaksi lewat sprite `001_Ki_Lintang_Front` yang sudah ada di scene.

## Status integrasi, 11 Desember 2026

Fitur terpasang di `Assets/Scenes/DungeonKastel.unity`. Pilih `001_Ki_Lintang_Front` untuk mengatur jarak interaksi dan dialog. Titik bicara berada di depan altar. Panel dialog dan menu berada di `Forge Canvas` dan tersembunyi saat mengedit dungeon. Data harga dan efek ada di `Assets/Data/Forge/`.

Play Mode menguji akses lewat E, pilihan Tempa, konfirmasi Vitalitas Lv. 2 (60 → 45 Nyr), dan keluar kembali bermain. Pemeriksaan transaksi juga mencapai 7 Heart, pengali pedang 1,4 dan kapasitas Daya 140. Pemulihan 25 Nyr berhasil setelah terluka. Saat Heart penuh, saldo kurang, atau level sudah maksimal, transaksi ditolak.

Audit ekonomi dan target per jalur tercatat di GDD bagian 8. Pertarungan boss dan balancing lintas jalur masih menunggu konten encounter.
