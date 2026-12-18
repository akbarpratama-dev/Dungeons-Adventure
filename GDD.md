# DUNGEON SURVIVOR
## Game Design Document (GDD) — Expo Demo MVP

**Versi dokumen:** 2.7 (status playtest 18 Desember 2026)
**Tanggal:** 5 Desember 2026
**Engine:** Unity 6000.6.2f1, URP 2D
**Genre:** Top-down action dungeon crawler / action RPG
**Platform:** PC
**Target demo:** Expo, sesi bermain 5–10 menit
**Art direction:** Modern indie dark fantasy, 16-bit inspired top-down pixel art

> **Aturan nomor satu:** dokumen ini adalah satu-satunya sumber kebenaran untuk project ini. Semua orang dan semua AI (Codex, Claude, dll.) yang menulis kode atau aset wajib mengikutinya. Jika permintaan, ide, atau kode lama bertentangan dengan dokumen ini, ikuti dokumen ini dan catat konfliknya di bagian 19 (Log Keputusan). Jangan menambah fitur di luar scope (bagian 2.2).

---

## Mulai di sini setelah pull

Versi playtest ada di branch `codex/m8-orc-warlord`. Ringkasan ini mengikuti snapshot gameplay `9f1b98e`.

1. Jalankan `git switch codex/m8-orc-warlord`, lalu `git pull --ff-only`. Untuk clone baru, pilih branch tersebut saat clone.
2. Buka folder repo lewat Unity Hub dengan **Unity 6000.6.2f1**. Tunggu impor aset dan paket selesai.
3. Buka `Assets/Scenes/DungeonKastel.unity` dan tekan **Play**. Start normal dimulai dari prolog. Tahan **Esc 0,8 detik** untuk langsung menuju gameplay.
4. Di Game View, pakai **WASD** untuk bergerak, **mouse** untuk membidik, **klik kiri** untuk menyerang, **Spasi** untuk dodge, **E** untuk interaksi, dan **Esc** untuk jeda. **Tab** mengganti Arka dan Laras selama playtest di Editor. Di build, pergantian karakter terbuka setelah reuni.

### Sebatas mana game bisa dimainkan

- Alur saat ini berjalan dari prolog Sangkala sampai tangga keluar Dungeon Kastel. Jalur atas dan selatan menuju Ruang Aman Ki Lintang. Jelajahi cabang utara dan ambil kunci dengan **E**, lalu gunakan di gerbang Grakthar.
- Setelah Grakthar kalah, penjara Laras dapat diakses dan gerbang timur menuju ruang tangga terbuka. Selamatkan Laras dengan **E** di penjara, lalu gunakan **E** di tangga. Objektif berubah menjadi **Temukan Bima**. Lantai berikutnya dan layar penutup tersendiri masih dalam roadmap.
- Coba mati setelah mengaktifkan batu checkpoint, saat melawan Grakthar, dan setelah menyelamatkan Laras. Periksa posisi respawn, batu yang menyala, cinematic yang dilewati saat retry boss, serta keadaan gerbang timur.
- Untuk laporan bug, catat commit, lokasi, checkpoint terakhir, langkah reproduksi, hasil yang diharapkan, dan tangkapan layar atau pesan Console bila ada. Uji keseimbangan, audio, dan durasi demo masih terbuka.

---

# 1. Ringkasan Game

**Dungeon Survivor** adalah game action dungeon crawler 2D top-down. Pemain mengendalikan Arka, seorang petualang yang terpisah dari rekan-rekannya setelah sebuah altar kuno aktif dan memindahkan seluruh party ke tempat misterius.

Arka terbangun sendirian di dalam kastil yang tidak dikenal. Ia harus menjelajahi dungeon, mengalahkan monster, mengumpulkan Nyr Crystal, menggunakan peninggalan kuno untuk memperkuat diri, mengalahkan penjaga terakhir, dan membebaskan Laras.

Versi MVP ini dirancang sebagai pengalaman singkat yang tetap memiliki awal, tantangan, klimaks, dan penutup, untuk memperlihatkan core gameplay secara cepat kepada pengunjung expo.

## 1.1 Pilar desain

1. **Readable combat:** setiap serangan musuh mengikuti urutan *Telegraph → Attack → Recovery*, sehingga pemain bisa membaca dan merespons dengan bergerak atau dodge.
2. **Resource-driven progression:** mengalahkan musuh memberi peluang memperoleh Nyr Crystal untuk membuka upgrade.
3. **Short complete experience:** demo memiliki prolog, eksplorasi, upgrade, boss fight, dan ending.
4. **Visual consistency:** seluruh aset mengikuti satu panduan pixel art dan palet warna.

## 1.2 Target pengalaman pemain

Pemain diharapkan:
- memahami kontrol dalam waktu singkat;
- merasakan perbedaan pola serangan Slime (menerjang) dan Skeleton Mage (menembak dari jauh);
- mengatur Heart dan Daya selama pertarungan;
- terdorong mengumpulkan Nyr Crystal untuk biaya tempa pertama (mulai 13);
- memilih upgrade yang sesuai gaya bermain;
- merasakan klimaks saat melawan boss;
- memahami tujuan cerita, yaitu menemukan dan membebaskan Laras.

---

# 2. Scope MVP Expo

## 2.1 Konten yang termasuk MVP

- Prolog singkat tentang party dan altar kuno.
- Arka sebagai karakter awal. Laras bisa dimainkan setelah reuni. Bima muncul di prolog.
- Dungeon dengan alur area singkat yang mewakili Floor 1 dan Floor 2.
- Musuh reguler: Slime, Goblin Swordsman dan Berserker, Skeleton Mage dan Shadow Mage. Goblin Mage masih konsep awal.
- Satu boss: **Orc Warlord**.
- Sistem combat: tebasan, dodge, Heart, dan Daya.
- Sistem drop: Nyr Crystal atau Heart Pickup.
- Satu Meja Tempa Lentera untuk upgrade, tiga statistik yang dapat dinaikkan secara terpisah.
- HUD: Heart, Daya, counter Nyr Crystal, HP boss. Layar Game Over.
- Boss encounter, adegan pembebasan Laras, layar Victory / To Be Continued.

## 2.2 Di luar scope MVP (DILARANG ditambahkan)

- Menyelamatkan Bima atau karakter lain.
- Banyak tipe dungeon dan banyak lantai.
- Procedural generation.
- Multiplayer.
- Skill tree kompleks.
- Sistem quest dan dialog bercabang.
- Sistem toko dan koin.
- Objek lingkungan yang dapat dihancurkan.
- Banyak senjata yang dapat diganti.
- Banyak boss.
- Skeleton reguler, Trap, Ghost. Mage yang sudah ada dan varian khusus jalur utara mengikuti bagian 5.2.1.
- Sistem inventory kompleks.
- Combo serangan pemain. Double Slash merupakan mekanik boss V5.
- Companion AI untuk Laras.

## 2.3 Target durasi

Target sesi demo **5–10 menit**. Ini target desain yang perlu divalidasi lewat playtest, bukan durasi yang sudah terukur.

---

# 3. Cerita dan Narasi

## 3.1 Premis

Arka dan dua rekannya, Laras dan Bima, menjelajahi reruntuhan kuno yang telah lama dilupakan. Di lorong terdalam mereka menemukan altar yang memancarkan cahaya. Salah satu anggota party menyentuh altar dan tanpa sengaja mengaktifkan mekanismenya.

Cahaya dari altar menyerap mereka semua. Beberapa saat kemudian, Arka terbangun sendirian di sebuah ruangan kastil. Tidak ada lorong tempat mereka masuk, tidak ada altar, dan tidak ada tanda keberadaan kedua rekannya.

Arka harus keluar dari ruangan itu dan mencari Laras serta Bima.

## 3.2 Prolog — The Forgotten Ruins

Di balik perbukitan utara Negeri Sangkala, tersembunyi reruntuhan kuno yang telah lama dilupakan manusia.

Peta-peta lama tidak mencatat keberadaannya. Penduduk desa terdekat bahkan enggan menyebut namanya. Namun, cerita tentang tempat itu masih beredar dari mulut ke mulut.

Arka Wiratama dan rekan-rekannya memutuskan untuk menjelajahi reruntuhan tersebut.

Bagi mereka, tempat itu hanyalah petualangan lain. Mereka telah menghadapi banyak bahaya sebelumnya, dan tidak ada alasan untuk takut pada bangunan tua yang telah ditinggalkan selama ratusan tahun.

Mereka tetap masuk.

Obor menyala di tangan, langkah menggema di lorong batu yang semakin sempit dan dingin. Semakin dalam, semakin sunyi. Bahkan tikus pun tidak ada di sini.

Di ujung lorong terdalam, mereka menemukan sebuah altar kuno.

Permukaannya dipenuhi ukiran yang telah aus, dan dari celahnya memancar cahaya pucat yang berdenyut pelan, seperti napas makhluk yang tertidur.

Tidak ada yang berani bicara.

Lalu salah satu dari mereka mengulurkan tangan, hanya untuk memastikan.

Jemarinya menyentuh batu.

Ukiran di altar menyala satu per satu. Lantai bergetar, dan cahaya itu meledak ke segala arah.

Tidak ada waktu untuk berteriak.

Cahaya menarik mereka semua ke dalamnya, tubuh, suara, dan obor, sampai lorong itu kembali kosong.

### Sinematik prolog di game

Prolog mengikuti storyboard `ArtSource/Prologue/Dungeon_Survivor_Prologue_Dialog_sampai_07E.md` hingga altar dan perpisahan, dengan tambahan adegan 07F. Illustrasi ada di `Assets/Resources/Prologue/`. Klip 07A–07F berada di `Assets/Resources/Prologue/Anim/` dan diputar lewat `PrologueFilm.cs`. Draf sumber berada di `ArtSource/Prologue/AnimDraft/`.

`PrologueCinematic.cs` memakai UI dialog yang sama dengan cinematic Grakthar dan reuni Laras. Tahan Esc atau Start gamepad selama 0,8 detik untuk melewati ketiga adegan itu. Lanjut dari checkpoint melewati prolog. Mulai Baru menjalankan prolog lagi jika `Play On Start` aktif.

## 3.3 Awakening — The Unknown Castle

Dingin.

Itu yang pertama Arka rasakan.

Lalu bau batu lembap dan besi tua.

Arka membuka mata di atas lantai batu yang kasar. Di atasnya, langit-langit tinggi diselimuti bayang-bayang. Obor menyala di dinding, dan banner merah lusuh menggantung diam, seolah sudah lama menunggu seseorang.

Ini bukan lorong tadi.

Tidak ada altar, tidak ada jalan masuk, dan tidak ada tanda-tanda dari mana mereka datang.

Ini sebuah ruangan kastil.

Arka bangkit perlahan dan memanggil nama teman-temannya.

Tidak ada jawaban.

Laras. Bima. Tidak satu pun terlihat.

Arka kini berada sendirian di tempat yang tidak dikenalnya. Di balik pintu batu di hadapannya, terdengar sesuatu bergerak.

Ia tidak tahu di mana dirinya berada.

Namun satu hal jelas.

Ia harus menemukan teman-temannya.

## 3.4 Alur cerita demo

1. **Prolog:** Arka, Laras, dan Bima menjelajahi reruntuhan lalu mengaktifkan altar.
2. **Awakening:** Arka terbangun sendirian di kastil.
3. **Floor 1:** Arka belajar combat dan mengalahkan Slime.
4. **Floor 2:** Skeleton Mage muncul bersama musuh reguler lain. Arka mencari jejak Laras.
5. **Upgrade chamber:** Arka menggunakan Nyr Crystal pada Meja Tempa Lentera.
6. **Boss chamber:** Arka melawan Orc Warlord.
7. **Rescue:** setelah boss kalah, akses ke ruang tahanan terbuka dan Arka membebaskan Laras.
8. **Ending:** Arka dan Laras bertemu kembali. Akses tangga menutup alur playtest dengan objektif “Temukan Bima”.

**Catatan kontinuitas:** party terdiri dari Arka, Laras, dan Bima. Hanya Laras yang diselamatkan dalam demo. Bima menjadi hook untuk kelanjutan cerita.

---

# 4. Karakter

## 4.1 Arka Wiratama — Main Character

**Peran:** protagonis, dikendalikan pemain. **Senjata:** pedang. **Gameplay:** petarung jarak dekat dengan tebasan dan dodge.

### Visual (anchor utama, sprite sudah ada di project)
- rambut cokelat gelap, agak berantakan;
- syal merah/marun di leher;
- pakaian petualang kulit cokelat gelap;
- detail armor dan pelindung lengan sederhana;
- celana dan sepatu bot gelap; sabuk dan pouch kecil;
- pedang bilah baja terang, gagang beraksen warna hangat;
- proporsi chibi kecil tetapi tetap terbaca sebagai petualang;
- siluet dan kontras jelas terhadap lantai dungeon gelap.

### Palet Arka
Leather Dark `#3A2925` · Leather `#654538` · Leather Light `#8A6048` · Cloth Dark `#18283A` · Cloth `#263B52` · Cloth Light `#3E5870` · Skin Dark `#8A5F4A` · Skin `#B47A5C` · Skin Light `#D29A78` · Cream `#D8C7A5` · Muted Red `#9E3B3B` · Red Highlight `#C94B4B`

### Animasi MVP
Idle, Walk, Attack/Slash, Hurt, Death, Dodge. Target empat arah (Down, Left, Right, Up). Saat ini baru tersedia arah samping (kanan, di-flip untuk kiri) — lihat bagian 16.

## 4.2 Laras Kinanti — Side Character

**Peran:** rekan Arka, karakter pertama yang diselamatkan. **Senjata:** busur dan panah.

Ciri desain:
- rambut cokelat sedikit berantakan;
- **syal hijau gelap** sebagai pembeda dari syal merah Arka;
- pakaian kulit cokelat, pelindung lengan dan sarung tangan memanah;
- celana dan sepatu bot gelap;
- busur kayu (identitas utama), quiver di punggung;
- siluet ramping, mudah dikenali dari top-down.

Warna: keluarga cokelat kulit dan abu-abu gelap seperti Arka; hijau gelap sebagai aksen, tidak neon; busur cokelat kayu, ujung panah palet Metal.

Peran demo: muncul di prolog, terpisah, ditemukan di ruang tahanan setelah boss. Playable dengan Tab setelah reuni di build. Di Editor, opsi playtest `Unlock Laras At Start` memberi akses sejak awal. Laras membidik dengan mouse, memakai busur terpisah, dan menembak dengan klik kiri. Companion AI di luar scope.

Aset: `Assets/Sprites/Laras/spr_laras_down_idle.png` (64×64, sudah dibersihkan otomatis, masih perlu cleanup manual).

## 4.3 Bima Saputra — Side Character

**Peran:** rekan yang hilang hingga akhir demo. **Senjata:** battle axe.

Ciri desain:
- rambut cokelat gelap, tebal, berantakan;
- syal merah marun `#9E3B3B` (satu palet dengan Arka);
- armor kulit cokelat berlapis, satu pelindung bahu logam lebih tebal;
- sabuk, pouch, perlengkapan petualang; celana gelap, bot cokelat;
- battle axe gagang kayu, bilah metal abu-abu;
- **lebih kekar dari Arka** (bahu/badan lebih lebar).

Palet: Leather `#3A2925 #654538 #8A6048` · Metal `#30343A #555D64 #858E92 #B9C0BE` · Muted Red `#9E3B3B`.

Peran demo: muncul di prolog, terpisah, tidak ditemukan. Nasibnya menjadi hook.

Aset: `Assets/Sprites/Bima/spr_bima_down_idle.png` (64×64, perlu cleanup manual dan badan dilebarkan lagi).

---

# 5. Musuh

Semua musuh reguler memakai komponen bersama: `Rigidbody2D` (gravity 0, rotasi Z dibekukan), `Collider2D`, `EnemyHealth`, `Knockback`, `Flash`, `EnemyPathfinding`, ditambah satu script AI sendiri. Saat mati, `EnemyHealth` memanggil `EnemyDrop` (bagian 7).

**Aturan umum:** menyentuh badan musuh **tidak** memberi damage. Damage hanya datang dari serangan yang aktif (dash Slime, proyektil Goblin Mage, serangan boss).

## 5.1 Slime

**Kategori:** regular enemy — melee / chaser. **Ukuran:** 32×32 px. **HP awal:** 2.

### Desain visual
Monster lendir hijau sederhana, kompak, mudah dibaca dari top-down. Tubuh membulat dan berubah bentuk (memipih/memanjang) saat ancang-ancang dan menerjang.
Palet: Shadow `#193A2A` · Dark `#28603C` · Base `#3F8F52` · Light `#65B866` · Highlight `#8BD47A`. Hijau, tidak neon.

### Kemampuan: Dash Ram (menerjang dan menabrak)
Slime **tidak melompat**. Slime meluncur cepat di lantai dan menabrakkan dirinya ke Arka.

Alur AI:
1. **Roam:** bergerak acak saat Arka belum terdeteksi.
2. **Chase:** Arka ≤ 5 unit → kejar. Arka > 7 unit → kembali roam.
3. **Wind-up (0,30 dtk):** jarak ≤ 4 unit → berhenti, **arah dash dikunci** ke posisi Arka saat itu. Telegraph:
   - badan memipih ke belakang (squash);
   - **bergetar hebat** (posisi bergeser 1–2 pixel acak, makin lama makin kuat). Tidak ada tanda di lantai.
4. **Dash (0,28 dtk):** meluncur lurus ke arah terkunci, kecepatan ±15 unit/dtk (jarak ±4,2 unit), badan memanjang searah gerak (stretch). Arah **tidak** mengikuti Arka. Berhenti lebih awal bila menabrak dinding.
5. **Hit:** jika menyentuh Arka selama fase Dash → Arka kehilangan 1 Heart + knockback. Satu dash maksimal memberi damage satu kali.
6. **Recovery (1,2 dtk):** Slime terpental kecil/diam, terlihat "pusing" (badan rata). Ini jendela pemain membalas.

Cara menghindar: saat Slime bergetar, bergerak ke samping keluar dari arah Slime menghadap Arka, atau Dodge.

Catatan teknis:
- Gunakan collider yang sama; deteksi hit dengan `OnCollisionEnter2D`/`OnTriggerEnter2D` hanya saat state `Dashing`, lalu panggil `PlayerHealth.TakeHit(transform)`.
- Saat Dash, nonaktifkan `EnemyPathfinding` dan gerakkan lewat `Rigidbody2D.linearVelocity` atau `MovePosition`.
- Getaran wind-up digeser per pixel penuh (1/16 unit) lewat `Rigidbody2D.position` supaya tetap tajam; dihentikan bila Slime sedang terkena knockback.

### Animasi minimum
Idle, Move, Wind-up (squash), Dash (stretch), Recovery, Hurt, Death. Jika frame sprite belum ada, squash/stretch boleh lewat skala transform sementara.

## 5.2 Goblin Mage (konsep awal, belum diimplementasikan)

**Kategori:** regular enemy — ranged / projectile. **Ukuran:** 32×32 px. **HP awal:** 3. Muncul mulai Floor 2, bersama Slime.

### Desain visual
Goblin kecil yang menembakkan proyektil energi dari tongkat. Siluet tongkat harus jelas.
- tubuh kecil dan lincah, kulit hijau olive muted;
- pakaian dan perlengkapan kulit cokelat;
- tongkat kayu dengan aksen energi di ujung;
- kepala dan telinga goblin terbaca dari top-down;
- tidak terlalu terang agar tidak menyatu dengan VFX proyektil.

Palet: Shadow `#263022` · Dark `#3D4A2B` · Base `#59663A` · Light `#77834C` · Leather Dark `#38291F` · Leather `#604333` · Leather Light `#806049`.

### AI dan perilaku
1. **Roam** sampai Arka terdeteksi (≤ 7 unit).
2. **Jaga jarak:** berusaha berada 4–6 unit dari Arka. Jika Arka < 3 unit → mundur menjauh (kecepatan 2 unit/dtk). Perilaku mundur boleh disederhanakan jika scope terlalu besar.
3. **Cast / Wind-up (0,6 dtk):** berhenti, menghadap Arka, angkat tongkat, ujung tongkat menyala (telegraph).
4. **Shoot:** tembak **Nyr Bolt** ke arah posisi Arka **saat tembakan dilepas**.
5. **Recovery 0,5 dtk**, lalu **cooldown 2 dtk** sebelum cast berikutnya.

### Kemampuan: Nyr Bolt
- Proyektil 16×16 px, kecepatan 6 unit/dtk, umur 2,5 dtk.
- Bergerak lurus, **tidak berbelok** setelah ditembakkan.
- Mengenai Arka → 1 Heart. Mengenai dinding → hancur dengan efek kecil.
- Bisa dihindari dengan bergerak atau Dodge.
- Warna kontras dengan lingkungan tetapi tetap mengikuti palet (cyan/ungu muted, tidak neon).
- Script generik `Scripts/Combat/Projectile.cs` agar bisa dipakai ulang.

**Catatan istilah:** “Nyr Bolt” adalah nama kerja. Hubungan lore dengan Nyr Crystal belum canon.

### Animasi minimum
Idle, Move, Cast/Wind-up, Shoot, Hurt, Death.

## 5.2b Goblin Swordsman (ditambahkan 7 Des 2026)

Musuh jarak dekat berjalan kaki. Berbeda dari Slime: tidak menerjang, tetapi mendekat lalu menebas.

Alur AI (`Scripts/Enemies/GoblinSwordsmanAI.cs`):
1. **Idle:** diam. Arka ≤ 5 unit → Chase.
2. **Chase:** berjalan ke Arka (3,2 unit/dtk, lewat `EnemyPathfinding`). Arka > 7 unit → Idle.
3. **Telegraph (0,1 + 0,5 dtk):** jarak dada goblin ke Arka ≤ 1,6 unit → berhenti, **arah dikunci** (kiri/kanan), ancang-ancang lalu **pedang diangkat tinggi dan ditahan**. Tertebas saat fase ini → serangan batal, goblin terhuyung 0,35 dtk.
4. **Attack (0,15 dtk):** satu tebasan ke arah terkunci + efek tebas (Slash Prefab Arka, diwarnai merah muda). Hitbox = bentuk & jangkauan tebasan Arka, aktif hanya di jendela ini, maksimal 1 Heart per serangan.
5. **Recovery (0,7 dtk + jeda 0,5 dtk):** diam, jendela membalas.
6. **Mati:** 3 tebasan dasar Arka. Animasi jatuh 4 frame, tubuh tetap 1 dtk lalu memudar; drop memakai `EnemyDrop` (satu roll, sama dengan Slime).

Aset: `Sprites/Goblin/spr_goblin_swordsman.png` (frame 48×48 karena pedang terangkat melewati 32 px; badan ±29 px, pivot di kaki), dibuat dari ilustrasi pemilik project lewat `Tools/gen_goblin_sprites.py`. Animator `Animations/Goblin/GoblinSwordsman.controller` (Idle, Walk, WindUp, Raised, Slash, Recover, Death; state diputar langsung oleh AI). Prefab `Prefabs/GoblinSwordsman.prefab`.

## 5.2c Skeleton Mage (ditambahkan 7 Des 2026)

Mage aktif di scene memakai `SkeletonMageAI.cs`, `MagicProjectile.cs`, dan prefab `SkeletonMage` atau `SkeletonShadowMage`.

- Musuh reguler mulai mengejar saat sprite terlihat di kamera gameplay dan dapat mengejar lintas ruangan. Garis pandang ke target tetap diperiksa sebelum serangan. `EnemyPathfinding` dan `EnemyNavGrid` membantu musuh memutari penghalang.
- Mage menembak dari jauh dan beralih ke ayunan tongkat saat Arka masuk jarak 1,85 unit, termasuk saat sedang merapal. Mage bisa mendekat untuk mencari posisi tembak dan tidak melakukan dash menghindar.
- Mage standar memiliki 3 HP dan menembakkan satu proyektil lurus dengan kecepatan 7,5 unit/detik. Telegraph 0,55 detik, recovery 0,45 detik, dan cooldown 0,8 detik.

### 5.2.1 Varian musuh jalur utara

- **Goblin Berserker:** 2 HP. Menebas di tempat saat Arka berada dalam 1,6 unit. Pada jarak di atas 1,6 hingga 6 unit dengan jalur terbuka, ia langsung menerjang sambil memutar pedang dan memunculkan aura merah. Arah terjangan dikunci saat serangan dimulai. Tebasan melingkar aktif hingga 0,39 detik, berhenti bila terbentur, dan hanya bisa mengenai Arka sekali per serangan (1 Heart). Kecepatan jalan 3,9 unit/dtk, dash 12 unit/dtk, pemulihan dash 0,85 dtk dan cooldown dash 0,50 dtk.
- **Skeleton Shadow Mage:** 3 HP. Dua peluru per cast dengan jeda 0,24 detik, kecepatan 10 unit/detik, dan cooldown 0,5 detik setelah recovery. Jubahnya bertudung dan compang-camping. Mata menyala biru ketika merapal dan menembak. Pandangan menyempit di sekitar Arka mulai dari Telegraph hingga bolt pecah atau habis umur. Pandangan lebih luas di sekitar Arka, dengan efek gelap lebih ringan selama bolt melayang. Glow mengikuti inti bolt. Cahaya pulih setelah cast dan bolt aktif terakhir selesai.
- Kedua varian merupakan tambahan di jalur utara. Swordsman dan Mage standar tetap memakai prefab dan perilaku reguler.

## 5.3 Boss — Orc Warlord V5

Penjaga arena timur sebelum penjara Laras. Orc bermata kuning dan berkapak dua mata mempunyai 24 HP. Pada 12 HP, Bloodrage mengantre sampai serangan dan recovery selesai, lalu Orc berubah menjadi merah dan lebih kekar tanpa memulihkan HP. Transformasi bisa menerima damage dan tidak memiliki hitbox. Bar HP dan gerbang memakai sistem yang sudah ada.

| Fase | Serangan | Perilaku |
|---|---|---|
| Warlord | Savage Slash | Satu tebasan pada jarak dekat. Ancang-ancang 0,42 detik dan ayunan 0,18 detik. |
| Warlord | Brutal Charge | Ancang-ancang 0,65 detik. Arah terkunci setelah 65% dari durasi itu. Dash melaju 14 unit/detik hingga ujung indikator, maksimal 9 unit. Recovery benturan lebih panjang. |
| Warlord | Skyfall Jump | Lompat vertikal dan menghilang, ikuti Arka dengan reticle, kunci posisi, mendarat sekali. Radius 1,35. |
| Bloodrage | Double Slash | Dua ayunan dengan arah yang dikunci secara terpisah. Ancang-ancang pertama 0,52 detik dan kedua 0,46 detik. |
| Bloodrage | Skyfall Barrage | Satu lompatan, dua batu, lalu Orc mendarat. Tiga posisi dikunci terpisah. Radius batu 0,8 dan pendaratan 1,55. |
| Bloodrage | Earthbreaker | Tiga gelombang retakan mengarah lurus dan ±25°. Setiap jalur memiliki lebar 1,1 unit dan panjang hingga 9 unit, dengan indikator dan hitbox berukuran sama. Jalur berhenti di tembok. Seluruh gelombang berbagi batas satu hit. |

Zona peringatan merah muncul sebelum damage. Damage hanya melalui TakeHit dan maksimal 1 Heart per tebasan, charge, batu, pendaratan, atau seluruh Earthbreaker. I-frame tetap berlaku. Cooldown mulai setelah pemulihan. Orc berhenti saat jarak antar-collider ≤ 0,2 unit atau pusat badan masuk jarak tebas. Selama cooldown ia menunggu di tempat. Setiap tebasan mengunci arah saat indikator muncul. Brutal Charge hanya tersedia di fase pertama.

Animasi baru memakai aset frontal dan kanan menyerong. Orc membalik sprite untuk arah kiri dan mengunci arah gameplay secara kontinu di bidang XY. Sumber, frame dan status cleanup dicatat di `OrcWarlord_SpriteManifest.md`. Cinematic pembuka bisa dilewati. Percobaan ulang dari checkpoint arena langsung masuk combat.

---

# 6. Sistem Player dan Combat

## 6.1 Kontrol

| Aksi | Input |
|---|---|
| Move | WASD |
| Attack (Tebasan) | Klik kiri mouse; pedang mengarah ke kursor |
| Dodge | Space |
| Interact | E |
| Ganti Arka / Laras | Tab, sesuai aturan buka karakter di bagian 4.2 |
| Jeda | Esc |
| Lanjut atau lengkapi dialog cinematic | E, Spasi, Enter, atau klik kiri |
| Lewati prolog, pembuka Grakthar, atau reuni Laras | Tahan Esc atau Start gamepad selama 0,8 detik |

Semua input lewat Input System (`Assets/Scripts/Player/Player Controls.inputactions`).

## 6.2 Heart / Health

HUD menampilkan **ikon Heart di pojok kiri atas**, bukan health bar.
- Mulai dengan 5 Heart, kapasitas awal 5 (diubah dari 3 oleh pemilik project, 7 Des 2026).
- **Setiap serangan musuh dan boss mengurangi 1 Heart.**
- Heart Pickup memulihkan 1 Heart, tidak melebihi maksimum.
- Vitalitas dapat menaikkan kapasitas hingga 7 Heart.
- Setelah terkena: invulnerable 1 dtk + flash + knockback.
- Heart = 0 → animasi Death → layar **Game Over** → tombol Ulangi memuat ulang scene. Checkpoint tidak wajib.

## 6.3 Daya / Stamina

Bar Daya tepat di bawah ikon Heart. Dipakai untuk Tebasan dan Dodge.

| Parameter | Nilai awal |
|---|---:|
| Maksimum Daya | 100 |
| Biaya Tebasan | 20 |
| Biaya Dodge | 30 |
| Regenerasi | 25 per detik |
| Jeda sebelum regenerasi | 1 detik |

Aturan: Daya tidak cukup → aksi **tidak terjadi**. Daya tidak melebihi maksimum. Bar harus jelas menunjukkan konsumsi dan regenerasi.

## 6.4 Tebasan / Sword Attack

- Hitbox di arah pedang (mengikuti kursor).
- Biaya 20 Daya. Damage dasar **1** (damage pecahan dipertahankan oleh `EnemyHealth` agar peningkatan 20% dan 40% berlaku).
- Damage hanya selama active frames; ada recovery singkat setelahnya.
- Satu serangan dasar yang responsif. Tidak ada combo.

## 6.5 Dodge

- Gerak cepat ke arah input gerakan.
- Biaya 30 Daya. Durasi 0,2 dtk, **invulnerability 0,15 dtk**, cooldown 0,25 dtk.
- Dipakai untuk menghindari Dash Ram Slime, Nyr Bolt, dan serangan boss.
- Selama i-frames, `PlayerHealth.TakeHit` diabaikan.

---

# 7. Sistem Resource dan Reward

## 7.1 Nyr Crystal
- Saldo bersama untuk tempa dan pemulihan di ruang aman.
- Didapat dari musuh reguler, ditampilkan sebagai counter di HUD.
- Tidak ada koin, tidak ada toko.
- Visual: pecahan kristal kecil, cyan/turquoise terkendali, tidak neon. Warna kerja `#4FB3B0` (belum final).

## 7.2 Heart Pickup
- Memulihkan 1 Heart, tidak melebihi maksimum. Warna HP `#B9444C`.
- **Jika Heart Arka penuh saat roll menghasilkan Heart, drop diganti menjadi Nyr Crystal.**

## 7.3 Random drop musuh reguler

Setiap musuh reguler yang mati melakukan **satu kali roll**:

| Hasil | Peluang | Reward |
|---|---:|---|
| Nyr Crystal | 75% | Slime: kristal **hijau** (+1). Goblin Swordsman & Skeleton Mage: kristal **biru/cyan** (+2 Nyr dan +20 Daya, dibatasi kapasitas saat ini. Warna `#4FB3B0`) |
| Heart Pickup | 25% | +1 Heart saat diambil |

- Tidak pernah menjatuhkan keduanya sekaligus. Slime dan Goblin Mage memakai tabel yang sama.
- Pickup melayang di atas bayangannya dan bersinar (Heart merah, kristal hijau/biru sesuai warnanya): halo lembut + cahaya 2D kecil yang berdenyut, lebih terang sesaat saat baru jatuh. Tidak ada tombol interaksi: saat Arka masuk radius 2 unit, pickup tersedot cepat lalu otomatis terambil (±0,3 dtk).
- Efek collect: percikan pixel sewarna pickup. Heart → tepi layar berkedip hijau (kebalikan efek kena pukul). Nyr Crystal → ikon kecil terbang dari posisi kristal ke counter HUD, angka bertambah saat ikon tiba.

## 7.4 Boss reward
Tidak memakai tabel random. Reward = pintu ruang tahanan Laras terbuka.

## 7.5 Chest kristal merah
- Saat ini tidak ada chest di scene: dua chest lama ikut terhapus bersama cabang bawah. Skrip `TreasureChest` dan prefab kristal merah masih siap dipakai, misalnya untuk cabang utara.
- Cara kerja: chest terkunci (cahaya merah redup) selama masih ada musuh hidup di batas ruangannya.
- Setelah ruangan bersih, chest terbuka sendiri saat Arka mendekat: getar singkat, sprite terbuka, percikan merah, lalu keluar **Nyr Crystal merah** (`Prefabs/Pickups/NyrCrystalRed.prefab`, **+5 Nyr**). Hanya sekali.

---

# 8. Sistem Upgrade — Meja Tempa Lentera

Ki Lintang menjaga ruang aman sebelum arena boss. Dekati Ki atau bagian depan altar dan tekan **E** untuk bicara. Ikon percakapan muncul pada pertemuan pertama, berganti keranjang setelah berkenalan. Perkenalan V2 terdiri dari delapan halaman dan menjelaskan Kristal Nyr, gerbang timur, dan lorong utara yang opsional. Pada kunjungan ulang, Ki memberi satu sapaan sesuai kondisi. Menu percakapan berisi **Perkuat kemampuanku**, **Aku ingin bertanya**, dan **Aku akan melanjutkan perjalanan**. Pemulihan tersedia di menu tempa.

Dialog muncul huruf demi huruf. Tekan E untuk menampilkan sisa kalimat, lalu tekan lagi untuk lanjut. Waktu permainan berhenti selama percakapan dan menu terbuka. Panel dialog dan menu tempa memakai potret dan bingkai perkamen dari lembar sprite UI Ki Lintang. Latar dungeon diburamkan selama menu tempa terbuka.

| Peningkatan | Lv. 1 → 2 → 3 | Harga Lv. 2 / Lv. 3 |
|---|---|---|
| Vitalitas | 5 → 6 → 7 Heart maksimum, isi satu Heart setiap naik level | 15 / 23 Nyr |
| Tebasan Kuat | 100% → 120% → 140% damage pedang dasar | 17 / 25 Nyr |
| Cadangan Stamina | 100 → 120 → 140 Daya maksimum, pertahankan Daya saat ini | 13 / 20 Nyr |

Setiap peningkatan dimulai di Lv. 1. Pemain mengonfirmasi harga sebelum membayar dari saldo Nyr di HUD. Peningkatan berlaku langsung hingga run berakhir. Mengunjungi kembali Ki mempertahankan level dan saldo. Pemulihan Vitalitas berharga 6 Nyr dan mengisi seluruh Heart. Layanan dapat digunakan kembali saat terluka. Jika Heart penuh, saldo kurang, atau Arka tumbang, saldo tetap utuh.

**Ekonomi playtest.** Pembelian mengikuti saldo Nyr dan batas level. Setelah satu jalur bersih, bonus menutup selisih antara kristal yang dijatuhkan dan target jalur, yaitu 17 untuk atas dan 15 untuk selatan. Untuk utara, targetnya 25 dan bonus diberikan saat kembali ke Ki Lintang. Kristal yang dijatuhkan tetap perlu diambil.

---

# 9. Level Design dan Progression

## 9.1 Struktur demo (linear, ruangan terkurasi, tanpa procedural)

| Area | Isi & tujuan |
|---|---|
| **Prolog** | Sinematik bergambar sampai perpisahan di altar (bagian 3.2) |
| **Awakening** | Ruang awal kastil, pemain belajar bergerak |
| **Floor 1 — The Awakening** | Belajar tebasan, kenal Slime, belajar menghindari Dash Ram, kumpulkan kristal/Heart |
| **Floor 2 — The Forgotten Hall** | Mage dan musuh reguler lain, pemain mengatur Daya, menemukan jalan ke upgrade & tahanan |
| **Upgrade Chamber** | Satu Meja Tempa Lentera, jeda sebelum boss |
| **Boss Chamber — The Sealed Chamber** | Arena luas untuk Orc Warlord |
| **Rescue / Ending** | Ruang tahanan, bebaskan Laras, layar To Be Continued |

### Layout Dungeon Kastel (11 Desember 2026)

Tahap geometri tersimpan di `Assets/Scenes/DungeonKastel.unity`. Layout memakai jalur atas, jalur selatan, dan cabang utara:

- **Jalur utama:** Start → ruang netral → combat 1 → 4 → 5 → 2 → Ruang Aman Ki Lintang → gerbang timur → arena boss. Upgrade opsional. Kunci arena harus diambil di cabang utara.
- **Cabang utara (opsional):** gerbang utara Ruang Aman → lorong → Ruang Utara 1 → persimpangan. Ke barat: Ruang 2 → 4 → 5 → 6. Ke timur: Ruang 3 → lorong panjang → Ruang 7 dan 6. Kedua sisi bertemu di Ruang 6, jadi cabang ini melingkar. Masuk dan keluar lewat gerbang utara yang sama.
- **Setelah boss:** penjara Laras di utara arena dan gerbang finis di timur arena.
- **Cabang selatan (14 Des 2026):** dari ujung bawah combat 4, lorong turun ke South room 1, lalu menyambung ke South room 2, 3, dan 4. Dari South room 4, jalur naik lewat South room 5 dan lorong ke sisi selatan Safe Room. Ada gerbang otomatis sebelum masuk Ruang Aman dari selatan.
- **Ruang tangga (Stairs room):** di timur ruang finis, terhubung lewat bukaan di sudut kanan atas ruang finis. Ini akhir dungeon dan jalan turun ke lantai berikutnya. Trigger finis (`FinishGate.finishTrigger`) dipindah ke depan tangga. Tekan E di depan tangga setelah reuni. Pemicu tangga terpisah dari gerbang timur.
- Geometri kedua area dibangun lewat menu `Dungeon/Build South Branch and Stairs Room` (`Assets/Editor/DungeonExtensionBuilder.cs`). Data selnya diambil dari denah merah pemilik pada skala 5,23 px per tile. Menu ini hanya menambah, dan menolak berjalan dua kali.

Cabang bawah lama sudah dihapus dari scene, dan aksesnya dari ruang netral serta Ruang Aman ditutup dinding. Aset dan prefab sumbernya tetap ada. Ruang Utara 1–7 sudah memiliki lantai, dinding ber-collider, dan obor. Goblin Berserker ditempatkan di Ruang Utara 2 dan Skeleton Shadow Mage di Ruang Utara 3. Penandanya bernama `North room 1–7` di `Room markers`, `Dungeon Rooms`, dan `Interior Manual`.

Lantai, lorong, dan dinding memakai Tilemap terpisah. Dinding ber-collider. Lantai memakai pola batu besar `blok_0` dari prototipe, dan dinding memakai batu berbingkai serta balok sudut dari `dinding.png`. Obor lorong memakai prefab dengan Light2D. Dungeon Kastel menjadi scene gameplay utama. Arka mulai di ruang kiri atas dengan kamera Cinemachine dari scene prototipe. Setelah mengubah tile `Solid walls` lewat skrip, matikan lalu nyalakan `TilemapCollider2D` agar collider gabungan ikut diperbarui. Jumlah musuh final mengikuti hasil playtest.

**Interior manual (10 Des 2026).** Tata dekorasi langsung di `DungeonKastel` dengan drag and drop dari panel Project, lalu kelompokkan lewat `Interior Manual` jika perlu. `Interior Props` masih menampung sebagian objek builder. Menu editor `Dungeon/Build Interior` membangun ulang `Interior Props`, `Dungeon Rooms`, dan `Dungeon Gates`. Pakai menu itu bila memang ingin mengganti isi ketiga root tersebut. Saat memindahkan prop yang sudah punya collider, pindahkan parent bersama sprite dan collider. QA membersihkan 75 collider tanpa sprite atau yang tertinggal di posisi lama. Lintasan bekas Meja Tempa di ruang obor hijau sudah diuji di Play Mode, termasuk tabrakan dengan dinding.

**Ruang Aman Ki Lintang.** Dekorasi awal dan sprite Ki Lintang ditempatkan di area bertanda `Upgrade`. Ki Lintang berdiri di belakang altar. Tekan E di dekat Ki atau di depan meja untuk mengakses layanan bagian 8.

**Koleksi sprite siap pakai.** Di bawah `Assets/Sprites/Obstacle and Other/` ada `Dungeon_Prop_Sprites` (681 sprite dungeon), `Safe_Room_Ki_Lintang` (161 sprite), dan `Enchanted_Green_Flame` (84 sprite). Ketiganya berisi PNG transparan yang dipotong sesuai siluet dengan skala ⅓ dari tiap sheet, diimpor sebagai Single Sprite dengan 16 PPU, Point, Clamp, tanpa kompresi, mipmap, atau shape fisika bawaan. Kelompok dekorasi seperti tumpukan peti dan susunan lilin tetap satu sprite jika bentuknya menyatu pada sheet.

**Properti jalur utama.** `Assets/Sprites/Obstacle and Other/Royal_Main_Route/` berisi 24 sprite dekorasi siap drag and drop. Koleksinya terbagi menjadi ruang kedatangan, ruang tunggu, pos pemeriksaan (combat 1), barak (combat 4), aula kerajaan (combat 5), pos penjaga dalam (combat 2), Ruang Aman Ki Lintang, dan arena boss. Kayu hangat, kain marun, kuningan, dan bayangan gelap menyatukan tampilan. Gunakan prop di tepi ruang agar jalur gerak terbaca. Sprite api memuat gambar nyala. Pencahayaan dunia mengikuti obor Light2D di scene.

**Gerbang.** Gerbang pendekatan Ruang Aman membuka otomatis. Gerbang Grakthar memakai jeruji besi dengan ornamen emas. Ambil kunci dengan E, lalu tekan E di gerbang untuk membukanya dan menghapus kunci dari HUD. Gerbang menutup saat pertarungan berlangsung. Setelah Grakthar kalah, penjara Laras bisa diakses dan gerbang fisik timur terbuka, termasuk setelah respawn. Tangga tetap memerlukan reuni Laras.

### 9.1.1 Checkpoint dan respawn

- Ruang awal disimpan otomatis tanpa notifikasi. Ruang Aman dan pengambilan kunci juga bisa menyimpan sebelum batu manual aktif. Masuk arena dan selesai reuni menyimpan checkpoint cerita.
- Tekan E pada batu untuk menyimpan posisi saat interaksi. Batu aktif menyala biru. Batu terakhir tetap aktif saat respawn dan tidak meminta interaksi lagi. Checkpoint manual diprioritaskan sampai checkpoint cerita arena atau reuni.
- Lanjut dari checkpoint memulihkan snapshot Nyr, upgrade, kunci, musuh, loot, dan kemajuan cerita. Kemenangan Grakthar disimpan tanpa memindahkan titik respawn yang sudah dipilih. Editor menyimpan checkpoint selama sesi Play Mode. Build menyimpan dengan PlayerPrefs.

## 9.2 Prinsip layout
- 4–6 ruangan utama, bukan dungeon luas. Hindari lorong panjang.
- Ruang cukup untuk membaca dan menghindari serangan; ruangan Slime cukup lebar agar jalur dash bisa dihindari ke samping.
- Ruangan Goblin Mage memberi ruang menghindari proyektil dan ada penghalang (pilar) untuk berlindung.
- Boss arena cukup luas untuk dodge dan membaca pola.
- Meja Tempa Lentera sebelum boss.
- Tidak ada objek yang bisa dihancurkan.

---

# 10. HUD dan UI

## 10.1 HUD gameplay (pojok kiri atas)
1. Potret berbingkai Arka di pojok kiri atas. Ikon Heart berjajar di kanannya (awal 5, hingga 7 dengan Vitalitas).
2. Bar Daya horizontal tepat di bawah Heart, selebar lima ikon Heart awal termasuk jarak antarikon, warna `#5C8FA8`.
3. Counter Nyr Crystal di **pojok kanan atas**: angka di kiri, ikon kristal di kanan. Saat ≥ 5 angka berubah cyan dan ikon berdenyut.

## 10.2 UI tambahan

Bar HP di atas Slime, Goblin Swordsman, dan Skeleton Mage tampil setelah tebasan pertama. Isi merah mengikuti HP, jejak amber menandai damage terakhir, dan bar hilang saat musuh tumbang atau setelah 2,5 dtk tanpa hit.
Guide interaksi tampil dekat objek saat pemain mendekat. Batu menampilkan **E Simpan** lalu **Tersimpan**. Gerbang Orc menampilkan gembok saja atau **E** dan ikon kunci di sisi kiri. Pintu Laras dan tangga memakai ikon masuk dan keluar. Ada pula panel upgrade, bar HP boss, menu jeda, Game Over dengan opsi lanjut dari checkpoint, dan objektif yang muncul ketika berubah.

Palet UI: Background `#0B1020` · Panel `#121722` · Panel Light `#1C2430` · Border `#303844` · Primary Text `#E8E2D4` · Secondary Text `#A9A59B` · Disabled `#686A6D`.
Jangan UI glossy ala mobile game. Panel sederhana bernuansa dark fantasy.

---

# 11. Art Direction dan Technical Art

## 11.1 Visual direction
2D top-down pixel art, modern indie dark fantasy RPG, 16-bit inspired, strict orthographic top-down, pixel cluster yang disengaja, hard pixel edges, outline gelap 1 px, siluet terbaca, palet terbatas, dungeon gelap, bayangan dingin, cahaya obor hangat secukupnya, gameplay-first readability.

## 11.2 Larangan visual
No anti-aliasing · no blurry pixels · no smooth vector shapes · no photorealistic texture · no smooth gradients · no painterly rendering · no excessive bloom · no excessive particle · no neon · no 3D render · no isometric.

## 11.3 Grid dan ukuran

Base grid 16×16 px.

| Aset | Ukuran |
|---|---:|
| Environment tile | 16×16 |
| Small item | 16×16 |
| Item | 32×32 |
| **Arka, Laras, Bima** | **frame 64×64, tinggi badan ±41 px, kaki di baris ±52 dari atas** |
| Slime | 32×32 |
| Goblin Mage | 32×32 |
| Goblin Swordsman | frame 48×48 (badan ±29 px) |
| Boss | 128×112 |
| Chest | 32×32 |
| Door | 32×48 atau 32×64 |
| Small VFX / proyektil | 16×16 atau 32×32 |
| Slash VFX | 32×32 atau 64×64 |

Catatan: ukuran karakter manusia mengikuti sprite Arka yang sudah ada (64 px), bukan 32×32.
Gambar concept hasil AI harus di-crop, diperkecil nearest-neighbor, dan dirapikan manual sebelum dipakai.

## 11.4 Unity import settings (wajib)
Texture Type: Sprite (2D and UI) · Pixels Per Unit: **16** · Filter: **Point** · Compression: **None** · Mip Maps: **off** · Wrap: **Clamp**. Gunakan integer scaling.

## 11.5 Animasi
Player: Idle 2–4 frame, Walk 4, Attack 4, Hurt 1–2, Death 4–6, Dodge 3–4 (per arah).
Musuh: lihat bagian 5. Boss memakai set animasi V5 per fase.
Setiap frame: dimensi identik, proporsi/warna/siluet/pivot/padding konsisten, tidak ada piksel penting terpotong.

## 11.6 Penamaan file
`spr_<karakter>_<arah>_<aksi>.png`, contoh `spr_goblinmage_left_cast.png`.

## 11.7 Master palette ringkas
Leather `#3A2925 #654538 #8A6048` · Metal `#30343A #555D64 #858E92 #B9C0BE` · Red `#6E2A2E #9E3B3B #C94B4B` · Slime `#193A2A #28603C #3F8F52 #65B866 #8BD47A` · Goblin `#263022 #3D4A2B #59663A #77834C` · HP `#B9444C` · Stamina `#5C8FA8` · Nyr Crystal `#4FB3B0` (kerja).

---

# 12. Audio dan Feedback

Minimum MVP: ambience dungeon, langkah Arka, tebasan, hit impact, **dash Slime (wind-up + tabrakan)**, cast & proyektil Goblin Mage, pickup Heart, pickup kristal, aktivasi Meja Tempa Lentera, boss intro & serangan, kemenangan & pembebasan Laras.
Prioritaskan suara yang membantu membaca aksi: hit, dodge, pickup, upgrade, telegraph.

---

# 13. Struktur Implementasi Unity

## 13.1 Struktur folder

```text
Assets/
├── Animations/        (Player, Sword, Slime, GoblinMage, OrcWarlord)
├── Prefabs/           (Player, Enemies, Pickups, Interactables, VFX)
├── Scenes/            (DungeonKastel.unity; SampleScene/ hanya menyimpan Global Volume Profile)
├── Sprites/           (Player, Laras, Bima, Slime, GoblinMage, OrcWarlord, Items, UI, Environment)
├── Tilemap/
└── Scripts/
    ├── Player/    PlayerController, PlayerHealth, PlayerStamina, Sword, ActiveWeapon, SlashAnim, DamageSource
    ├── Enemies/   EnemyHealth, EnemyPathfinding, SlimeAI, GoblinMageAI, OrcWarlordAI
    ├── Combat/    Projectile, Hitbox
    ├── Misc/      Knockback, Flash
    ├── Items/     ResourceManager, EnemyDrop, PickupItem
    ├── Upgrade/   MejaTempaLentera, UpgradeManager, UpgradeData
    ├── UI/        HUDController, BossHealthBar, GameOverScreen
    └── GameFlow/  RoomTransition, DemoEnding
```

## 13.2 Tanggung jawab sistem

| Script | Tanggung jawab |
|---|---|
| PlayerController | Gerak, arah hadap, Dodge |
| PlayerHealth | Heart, `TakeHit(Transform)`, `Heal`, death |
| PlayerStamina | Daya, biaya aksi, regenerasi |
| Sword / DamageSource | Tebasan dan damage pedang |
| EnemyHealth | HP musuh, `TakeDamage`, kematian, panggil EnemyDrop |
| SlimeAI | Roam, chase, Dash Ram |
| GoblinMageAI | Jaga jarak, cast, tembak Nyr Bolt |
| OrcWarlordAI | State machine boss V5 dan serangan per fase |
| Projectile | Gerak lurus, collision, damage |
| ResourceManager | Jumlah Nyr Crystal, event perubahan |
| EnemyDrop | Roll 75/25 (jenis kristal per musuh) |
| PickupItem | Ambil kristal/Heart |
| KiLintangNPC | Interaksi & biaya |
| ForgeUpgradeManager / ForgeUpgradeData | Menerapkan upgrade |
| HUDController | Heart, Daya, counter kristal |
| RoomTransition | Pindah ruangan |
| DemoEnding | Rescue Laras & layar akhir |

---

# 14. Balancing Baseline

| Parameter | Nilai awal |
|---|---:|
| Heart awal / maks | 5 / 5 |
| Maks setelah Vitalitas | 7 |
| Damage per serangan musuh/boss | 1 Heart |
| Daya maks | 100 |
| Biaya Tebasan / Dodge | 20 / 30 |
| Regen Daya | 25/dtk setelah jeda 1 dtk |
| Damage pedang | 1 |
| Dodge durasi / i-frames | 0,2 / 0,15 dtk |
| HP Slime / Goblin Swordsman / Berserker / Skeleton Mage / Shadow Mage / Boss | 2 / 3 / 2 / 3 / 3 / 24 |
| Slime: deteksi / jarak dash / wind-up / recovery | 5 / 4,2 unit / 0,30 / 1,2 dtk |
| Mage standar: jarak tembak maksimum / wind-up / cooldown | 7 unit / 0,55 / 0,8 dtk |
| Kecepatan bolt standar / Shadow | 7,5 / 10 unit/dtk |
| Drop Nyr Crystal / Heart | 75% / 25% (hijau = 1, biru = 2 poin + 20 Daya) |
| Pemulihan Vitalitas | 6 kristal |
| Harga tempa per level | Lihat bagian 8 |
| Boss Phase 2 | HP ≤ 50%, Bloodrage aktif sesudah recovery |

Semua angka adalah titik awal untuk playtest dan harus jadi `[SerializeField]` agar mudah diubah.

---

# 15. Asset Checklist

**Karakter**
- [x] Arka sprite samping (idle, walk, attack, hit)
- [x] Arka Death (samping, 5 frame: kena pukul → lutut lemas → jatuh → terbaring)
- [ ] Arka 4 arah + Dodge
- [x] Laras pose idle 64 px (perlu cleanup manual)
- [x] Bima pose idle 64 px (perlu cleanup manual, lebarkan badan)
- [x] Slime sprite dasar
- [ ] Slime frame Wind-up, Dash, Recovery
- [ ] Goblin Mage sprite sheet
- [x] Orc Warlord sprite sheet

**Combat & VFX**
- [x] Slash VFX Arka
- [x] Death VFX
- [ ] Hit impact, dodge dust
- [x] Telegraph Slime: getaran hebat saat wind-up (garis di lantai dihapus)
- [ ] Nyr Bolt + impact
- [x] Telegraph & efek serangan boss V5

**Item & interaksi**
- [x] Nyr Crystal, Heart Pickup
- [x] Ki Lintang dan Meja Tempa Lentera
- [x] Ikon 3 upgrade
- [x] Pintu / akses ruang tahanan (jeruji terbuka setelah arena boss bersih)
- [x] Chest kristal merah + Nyr Crystal merah (+5)
- [x] Gerbang jeruji, gerbang Grakthar, gerbang finis, kunci, dan batu checkpoint

**Environment**
- [x] Floor & wall tiles, torch, statue, carpet, chest
- [x] Aset banner merah lusuh, arena boss, penjara Laras, dan prop interior
- [x] Sprite drag and drop untuk Dungeon Kastel, Ruang Aman Ki Lintang, dan Enchanted Green Flame
- [x] Interior jalur utama dan selatan serta fungsi Ruang Aman Ki Lintang
- [ ] Altar kuno

**UI**
- [x] Heart penuh/kosong, bar Daya
- [x] Ikon & counter kristal
- [x] Guide interaksi, panel dialog dan panel upgrade
- [x] Bar HP boss
- [x] Game Over, menu Jeda, vignette luka merah
- [x] Bar HP Slime, Goblin Swordsman, dan Skeleton Mage
- [x] Cinematic reuni Laras dan objektif Temukan Bima di tangga
- [ ] Layar penutup dan audio expo

---

# 16. Status Project Saat Ini (18 Desember 2026)

| Sistem | Status di branch playtest | Lokasi utama |
|---|---|---|
| Arka | Gerak, aiming pedang, tebasan, dodge, stamina, Heart, animasi gugur | `Assets/Scripts/Player/` |
| Laras | Tab, busur, panah, dan kursor bidik. Akses awal khusus Editor | `Assets/Scripts/Player/PlayerController.Laras.cs` |
| Musuh reguler | Slime, Goblin Swordsman dan Berserker, Skeleton Mage dan Shadow Mage. Balancing masih perlu uji | `Assets/Scripts/Enemies/`, `Assets/Prefabs/` |
| Ki Lintang | Percakapan, tiga upgrade, pemulihan, dan bonus jalur | `Assets/Scripts/Upgrade/`, `Assets/Data/Forge/` |
| Level dan gerbang | Jalur atas, selatan, utara, safe room, arena, penjara, ruang tangga. Arka digambar di atas musuh dan di bawah properti interior | `Assets/Scenes/DungeonKastel.unity`, `Assets/Scripts/Dungeon/` |
| Checkpoint dan UI | Batu manual, checkpoint cerita, Game Over, jeda, HUD, dan guide interaksi | `Assets/Scripts/Dungeon/CheckpointRun.cs`, `Assets/Prefabs/CheckpointStone.prefab`, `Assets/Scripts/UI/` |
| Grakthar | Dua fase dengan enam serangan, gerbang berkunci, dan pembuka yang dapat dilewati | `Assets/Prefabs/OrcWarlord.prefab`, `Assets/Scripts/Enemies/OrcWarlordAI.cs` |
| Prolog dan reuni | Prolog bergambar, klip altar, reuni Laras, akses keluar. Tangga menjadi batas konten playable | `Assets/Scripts/UI/PrologueCinematic.cs`, `Assets/Scripts/UI/GraktharDialogue.Reunion.cs` |
| Penyelesaian Expo | Layar penutup, audio, QA dan durasi 5–10 menit masih perlu dikerjakan atau divalidasi | Bagian 17–18 |

**Bersih-bersih aset (6 Des 2026, selesai):**
- Dihapus: `Destructible.cs`, `RandomIdleAnimation.cs`, objek & sprite **Ghost**, prefab Rock1–3 / barrel / Bush VFX / Death VFX (lama), sprite obstacle & player/slime lama yang tidak dipakai, `coba.anim`, `New Animation.anim`, `Slime1.controller`, palet `Coba` + tile miliknya, folder `_Recovery/`, sisa template Unity (scene template, `InputSystem_Actions`).
- Dipertahankan: semua palet tile & tile-nya (untuk menyusun level M7), Chest, sprite Laras & Bima, font UI.
- Catatan: `Sprites/Player/Side Animations/yakin ni.png` **masih dipakai** oleh animasi `Running.anim`, jadi tidak dihapus (sebaiknya di-rename lewat Unity agar tidak membingungkan).
- Optimasi: bayangan Light2D dimatikan (tidak ada ShadowCaster2D di project; sebelumnya 16 obor + tiap pickup membuat pass bayangan), HDR dimatikan (Volume hanya memakai Vignette).

**Optimasi & bersih-bersih (11 Des 2026):**
- **Vignette layar** pindah dari post-processing ke UI. Gambar `Sprites/UI/ui_world_vignette.png` dibuat oleh `Tools/gen_world_vignette.py` dengan rumus Vignette URP (intensity 0,309, smoothness 0,531). Gambar itu ada di kanvas `GameUI/World Vignette` (sort -11, di bawah semua UI). Post Processing kamera dimatikan. Hasilnya identik: selisih maksimum 2/255 per piksel. Render per frame turun dari ±3,0 ms menjadi ±1,9 ms. Kalau intensitas vignette diubah, jalankan ulang generatornya. `Global Volume` tidak lagi berpengaruh selama Post Processing kamera mati.
- **Gerbang/finis/chest** tidak lagi memanggil `FindObjectsByType<EnemyHealth>` setiap frame. `EnemyHealth.Active` menyimpan daftar musuh aktif.
- **Peta jalan musuh** (`EnemyNavGrid`) hanya menguji fisika pada sel yang punya lantai. Grid disiapkan saat level dimulai agar pencarian jalur pertama tidak menjalankan scan fisika seluruh level di tengah permainan.
- **Dihapus:** 1.948 file prototipe yang tidak dipakai DungeonKastel, yaitu tile/palet/prefab lama di `Assets/Tilemap` (selain folder `DungeonKastel`), folder `Assets/Environtment`, `SampleScene.unity`, folder `_Recovery`, dan `New TileSet.tileset`. Isi `Assets` turun dari 59 MB menjadi 31 MB. Yang dipertahankan: `Tilemap/tembok luar.png` dan `Tilemap/Tiles/blok.png`, karena masih dipakai tile `Floor - Flagstone` / `Floor - Worn flagstone`, serta `Scenes/SampleScene/Global Volume Profile.asset`.
- Koleksi sprite siap pakai (`Dungeon_Prop_Sprites`, `Safe_Room_Ki_Lintang`, `Enchanted_Green_Flame`, `Royal_Main_Route`) tetap utuh walau sebagian belum dipasang.
- **Pencahayaan URP 2D.** Skala tekstur cahaya 0,25 mengurangi area tekstur 75% dari skala 0,5. Tangkapan ruangan awal berbeda maksimal 2/255 per kanal warna. Scene yang diuji memiliki 79 Light2D aktif dan bayangan dinamis mati. Uji Game View masih menunjukkan lonjakan waktu frame, termasuk saat lampu lokal dimatikan sementara.
---

# 17. Roadmap (kerjakan berurutan)

Milestone selesai = semua kriteria terpenuhi **dan** dites dengan Play di Unity tanpa error console.

| M | Isi | Selesai jika |
|---|---|---|
| **M1 ✅** | Slime Dash Ram (5.1) — ganti logika Pounce di `SlimeAI.cs` | Slime bergetar saat wind-up, meluncur lurus arah terkunci, damage hanya saat dash, recovery terlihat |
| **M2 ✅** | Daya + Dodge i-frames + HUD Heart & Daya | Bagian 6.3–6.5 & 10.1 terpenuhi |
| **M3 ✅** | Death & Game Over | Heart 0 → Game Over → Ulangi berfungsi |
| **M4 ✅** | Drop, pickup, counter kristal | Roll 75/25, Heart penuh → kristal, counter menyala saat ≥ 5 |
| **M5 🟡** | Combat mage sudah memakai Skeleton Mage dan Shadow Mage | Validasi keterbacaan tembakan ganda dan peralihan ke melee. Goblin Mage masih konsep |
| **M6 ✅** | Meja Tempa Lentera, pemulihan, bonus jalur, dan tiga upgrade | Validasi saldo dan pilihan peningkatan pada playtest penuh |
| **M7 ✅** | Dungeon Kastel, safe room, tiga jalur eksplorasi, arena dan penjara | Uji jalur atas dan selatan serta akses ke kunci utara |
| **M8 ✅** | Orc Warlord dan bar HP boss | Uji keseimbangan kedua fase dan retry arena |
| **M9 🟡** | Prolog, reuni Laras, dan perjalanan sampai tangga sudah terpasang | Tambahkan layar penutup demo |
| **M10 🟡** | Aset prototipe sudah dibersihkan | Selesaikan audio dan validasi sesi 5–10 menit |

---

## 17.1 Rencana kontribusi berikutnya

Pekerjaan yang direncanakan untuk tim:

- Audio game
- Minimap
- Panduan awal dalam game dan pemetaan tombol

Rancangan tiap fitur ditentukan oleh anggota tim yang mengerjakannya.

---|---|---|
| Audio game | SFX tebasan, kena hit, dodge, pickup, gerbang, checkpoint dan UI. Tambahkan ambience dungeon serta musik pertarungan Grakthar | Efek terdengar pada momen yang tepat dan petunjuk serangan tetap terbaca |
| Minimap | Tampilkan posisi pemain dan bentuk ruangan serta lorong Dungeon Kastel. Detail yang ditampilkan, termasuk area yang belum dijelajahi dan penanda objektif, masih perlu disepakati | Cek posisi dan arah pemain saat berpindah antara jalur atas, selatan, dan utara. Pastikan minimap tidak menutup HUD |
| Panduan awal dalam game | Tampilkan petunjuk singkat di ruang awal setelah prolog. Gunakan mapping di bagian 6.1 untuk WASD, mouse, klik kiri, Spasi, dan E. Perkenalkan Tab ketika pergantian karakter tersedia | Pemain baru bisa mulai bergerak, menyerang, dodge, dan berinteraksi tanpa membaca GDD |

Utamakan script, aset, dan prefab per fitur. Koordinasikan pemasangan ke `DungeonKastel.unity` sesuai aturan bagian 20 agar perubahan scene antaranggota tim tidak bertabrakan.

---

# 18. Acceptance Criteria Demo

1. Pemain menyelesaikan prolog dan memahami alasan Arka di dungeon.
2. Arka bergerak dan menyerang dengan responsif.
3. HUD menampilkan lima Heart awal dan bar Daya di bawahnya.
4. Tebasan dan Dodge mengonsumsi Daya.
5. Daya beregenerasi setelah tidak digunakan.
6. Slime mengejar dan melakukan **Dash Ram** dengan telegraph yang terbaca.
7. Skeleton Mage dan Shadow Mage menembak dari jauh serta memukul dari dekat tanpa dash menghindar.
8. Semua serangan musuh punya telegraph, attack, dan recovery yang terbaca.
9. Musuh reguler melakukan satu kali roll reward saat mati.
10. Reward hanya Nyr Crystal atau Heart Pickup.
11. Nyr Crystal terkumpul dan terhitung.
12. Menu Ki Lintang dapat dibuka meski saldo kosong.
13. Pemain memilih peningkatan yang terjangkau dan mengonfirmasi biayanya.
14. Upgrade mengubah statistik Arka dengan benar.
15. Orc Warlord punya tiga serangan per fase.
16. Boss dapat dikalahkan.
17. Pemain membebaskan Laras dan mencapai tangga. Layar penutup adalah bagian yang belum terpasang.
18. Sesi selesai dalam ±5–10 menit setelah balancing.

---

# 19. Keputusan dan Log

## 19.1 Keputusan terkunci
- Arka MC dengan sprite yang sudah ada sebagai anchor visual.
- Party: Arka, Laras, Bima. Laras diselamatkan; Bima belum ditemukan.
- Cerita dimulai dari reruntuhan dan altar yang memindahkan party.
- Demo: Floor 1, Floor 2, upgrade, boss, rescue ending.
- Musuh di scene: Slime, Goblin Swordsman, Goblin Berserker, Skeleton Mage, dan Skeleton Shadow Mage.
- Boss: Orc Warlord V5, 3 serangan per fase.
- HUD Heart berupa ikon di kiri atas; bar Daya tepat di bawahnya.
- Daya untuk Tebasan & Dodge, beregenerasi saat tidak dipakai.
- Tidak ada koin, toko, atau objek yang bisa dihancurkan.
- Resource utama: Nyr Crystal; biaya sesuai level di bagian 8.
- Drop 75% kristal / 25% Heart, satu jenis per musuh (diubah oleh pemilik project, 8 Des 2026). Kristal hijau (Slime) = 1 poin, kristal biru/cyan (Goblin Swordsman, Skeleton Mage; warna Nyr Crystal awal) = 2 poin dan +20 Daya, maksimal sesuai kapasitas Arka. Ikon counter HUD berganti ke jenis kristal terakhir yang diambil.
- Heart Pickup saat Heart penuh → jadi Nyr Crystal.
- Tiga upgrade: Vitalitas, Tebasan Kuat, Cadangan Stamina.
- Satu Meja Tempa Lentera dapat dikunjungi kembali selama run.
- Semua serangan musuh dan boss = 1 Heart.
- Menyentuh badan musuh tidak memberi damage.
- Karakter manusia memakai frame 64×64 px.

- Menu Jeda (ESC) dan efek vignette merah saat kehilangan Heart ditambahkan atas permintaan pemilik project (6 Des 2026). Keduanya feedback UI, bukan fitur gameplay baru.
- Vignette luka: merah tipis halus hanya di tepi layar, muncul sebentar (±0,5 dtk) saat kena hit lalu hilang; tidak ada efek terus-menerus saat Heart rendah. Pengecualian dari larangan smooth gradient (11.2) karena ini efek layar, bukan aset dunia.
- Semua teks UI dan gameplay memakai **Romulus** oleh Pix3M (CC BY, cantumkan kredit di credits). Label menu dan angka HUD dibuat lewat `Tools/gen_ui_sprites.py`.
- Layar Game Over dan Jeda memakai ilustrasi latar penuh (`Sprites/UI/Backgrounds/`: Arka tumbang untuk Game Over, kastil kosong untuk Jeda). Tidak ada badge tombol keyboard; tombol rata tengah. Hotkey (ESC/R/M, Enter/M/Q) tetap aktif.

- Counter Nyr Crystal dipindah ke pojok kanan atas (angka kiri, ikon kanan) atas permintaan pemilik project; Heart & Daya tetap kiri atas.
- Sprite Nyr Crystal 16×16 diturunkan dari ilustrasi kristal pemilik project lewat `Tools/gen_item_sprites.py`.

- Slime (7 Des 2026, permintaan pemilik project): garis telegraph merah di lantai dihapus, diganti getaran hebat saat wind-up. HP Slime 3 → 2 (mati dalam 2 tebasan).

- Goblin Swordsman ditambahkan sebagai musuh reguler ketiga atas permintaan pemilik project (7 Des 2026). `EnemyHealth` kini mendukung animasi mati opsional (`deathAnimState`); Slime tidak berubah (langsung hilang).

## 19.2 Masih terbuka (putuskan lewat playtest, catat di sini)
- Nama lore final "Meja Tempa Lentera" dan "Daya".
- Hex final Nyr Crystal.
- Apakah Goblin Mage tetap dibuat (M5) di samping Goblin Swordsman.
- HP final musuh & boss, jumlah musuh per ruangan, jumlah ruangan final.
- Detail lore asal-usul altar, kastil, Nyr Crystal, dan Orc Warlord.

## 19.3 Riwayat perubahan
| Versi | Perubahan |
|---|---|
| 2.7 | Ringkasan branch playtest, jalur selatan dan utara, checkpoint, guide interaksi, Laras playable, AI mage, gerbang, dan cinematic terbaru. |
| 2.6 | Revisi pemilik untuk menyeragamkan font ke Romulus dan memperjelas lantai batu top-down pada grid 16 px. |
| 2.6 | 12 Desember 2026. Atas revisi pemilik, Orc Warlord v2 menggantikan rancangan The Forgotten Knight sebagai satu-satunya boss. HP uji 24 menggantikan 30. |
| 1.0 | GDD awal Expo MVP |
| 2.1 | Interior Dungeon Kastel (builder editor), gerbang jeruji, chest kristal merah (+5), penjara Laras, gerbang finis |
| 2.5 | Optimasi: vignette UI menggantikan post-processing, registry musuh, nav grid lebih cepat, hapus 1.948 file prototipe |
| 2.4 | Layout Dungeon Kastel: cabang bawah dihapus, cabang utara opsional (7 ruang) lewat gerbang utara Ruang Aman |
| 2.3 | Ki Lintang, tempa tiga statistik hingga Lv. 3, dan pemulihan 25 Nyr. Menggantikan desain meja sekali pakai. |
| 2.2 | Interior manual, QA collider, tiga koleksi sprite, dekorasi awal Ruang Aman Ki Lintang, serta bar HP dan revisi HP musuh |
| 2.0 | Slime: Pounce → **Dash Ram**. Ukuran karakter 64 px. Heart penuh → kristal. Meja sekali pakai. Semua serangan 1 Heart. Kontak badan tanpa damage. Ghost & Destructible dikeluarkan. Tambah status project, roadmap, dan aturan kerja |

---

# 20. Aturan Kerja (wajib untuk manusia & AI)

1. Kerjakan milestone sesuai urutan di bagian 17, kecuali pemilik project meminta lain.
2. Satu milestone = satu branch (`m1-slime-dash`, `m2-daya-hud`, …), lalu gabung ke `main`.
3. **Hanya satu orang yang mengedit `DungeonKastel.unity` dalam satu waktu.** Utamakan kerja di prefab dan script; masukkan ke scene di akhir.
4. Semua laptop memakai Unity **6000.6.2f1**. Jangan upgrade package tanpa kesepakatan.
5. File `.meta` selalu ikut bersama asetnya. Rename/pindah aset lewat Unity, bukan Finder/Explorer.
6. Input lewat Input System, bukan `Input.GetKey`.
7. Semua angka balancing memakai `[SerializeField]`.
8. Damage ke player **hanya** lewat `PlayerHealth.TakeHit(Transform)`. Damage ke musuh **hanya** lewat `EnemyHealth.TakeDamage`.
9. Jangan tambah fitur dari daftar 2.2. Jika ragu, tanya pemilik project dan catat di 19.
10. Setelah milestone selesai, perbarui bagian 15 dan 16.

---

# 21. Master Visual Prompt untuk Aset Baru

```text
Create a game-ready 2D top-down pixel art asset for the game
"Dungeon Survivor".

VISUAL STYLE
- Modern indie dark fantasy RPG
- 16-bit inspired pixel art
- Clean, deliberate pixel shapes
- Crisp hard pixel edges
- Strong readable silhouettes
- Limited color palette
- Consistent pixel density
- 1px dark outline
- Strict orthographic top-down view
- No isometric perspective
- Dark atmospheric dungeon mood
- Gameplay-first visual readability

PIXEL ART
- No anti-aliasing, no blurry pixels, no smooth vector shapes
- No photorealistic texture, no smooth gradients, no painterly rendering
- No excessive bloom or particle effects

LIGHTING
- Dark atmospheric lighting, controlled cool shadows
- Subtle warm highlights, warm torchlight where appropriate

CONSISTENCY
Match the existing Arka character sprite in pixel density, outline
thickness, shading, palette, contrast, proportions and silhouette language.
Human characters: 64x64 frame, body about 41px tall.

TECHNICAL
- PNG, transparent background
- Follow 16x16 base grid
- 16 Pixels Per Unit in Unity, point filtering, no compression, no mipmaps
- No watermark, no text unless requested
```

---

**Dokumen ini adalah GDD final untuk MVP expo.** Angka berlabel playtest dan istilah berlabel nama kerja boleh diubah setelah pengujian, dan setiap perubahan wajib dicatat di bagian 19.
