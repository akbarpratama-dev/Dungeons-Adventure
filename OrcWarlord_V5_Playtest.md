# Orc Warlord V5

## Integrasi Unity

Buka `Assets/Scenes/DungeonKastel.unity` dan tekan Play. Arka mulai di arena pada posisi (157,2, −13,2). Instance Orc memakai GUID prefab lama. Kamera, arena, gerbang, HUD pemain, ekonomi, nyawa dan dodge Arka menggunakan sistem proyek yang sudah ada.

- `Assets/Prefabs/OrcWarlord.prefab` menyimpan Rigidbody2D, CircleCollider2D, EnemyHealth, EnemyPathfinding, SpriteRenderer, Animator, OrcWarlordAI, dan OrcPresentation. Kolider badan berfungsi juga sebagai hurtbox. EnemyHealth tetap menerima damage Arka dan memberi tahu gerbang ketika arena bersih.
- Anak prefab menyimpan area serangan dan Boss HUD. Aura merah menyatu dengan frame transformasi Bloodrage. Sprite sementara Airborne Orc dibuat saat lepas landas. Penanda di lantai dan instans batu serta gelombang dimiliki oleh boss dan dibersihkan saat serangan dibatalkan.
- Inspector OrcWarlordAI harus terhubung ke OrcPresentation serta prefab SkyfallRock, SkyfallRockImpact, SkyfallLanding dan GroundRuptureWave di `Assets/Prefabs/OrcWarlordV5/`. Collider badan harus bertipe CircleCollider2D. Field Timing mengatur windup, jendela aktif, pemulihan dan cooldown masing-masing serangan.
- `Assets/Scripts/Enemies/OrcWarlordAI.cs` menangani pemilihan serangan, perubahan fase, reaksi terkena serangan dan mati. `OrcWarlordAI.Attacks.cs` menangani arah terkunci, perpindahan, posisi terkunci, serangan dan pemulihan. `OrcPresentation.cs` menggambar penanda dan HUD. `OrcV5Effect.cs` memainkan sprite efek. `EnemyHealth.cs` menyerahkan pemutaran pose mati ke boss ketika Animator dikendalikan timer.
- `Assets/Animations/OrcWarlordV5.controller` berisi 31 state visual. FSM memanggil state di Base Layer langsung dengan waktu yang sama seperti damage. Controller tidak memerlukan parameter atau Animation Event. Charge memakai ChargePrepare, ChargeRun dan ChargeRecovery. Slash memakai SlashPrepare, SlashAttack dan SlashRecovery. Bloodrage memakai DoublePrepare, DoubleAttack dan DoubleRecovery. Lompatan memakai JumpPrepare, JumpTakeoff, JumpImpact dan JumpRecovery beserta versi Rage masing-masing. Earthbreaker memakai EarthPrepare, EarthImpact dan EarthRecovery.
- Sprite runtime ada di `Assets/Sprites/OrcWarlordV5/`. Rig.png dan render.cjs berada di ArtSource/OrcWarlord/. Lihat manifest untuk jumlah frame dan pivot. Aset sebelum V5 masih ada di proyek.

## Langkah playtest

| Serangan | Cara mereproduksi | Perilaku yang diharapkan |
|---|---|---|
| Savage Slash | Dekati sisi depan Orc saat HP di atas 12. | Orc berhenti, menandai busur, lalu menebas. Satu Heart hanya saat ayunan aktif. |
| Brutal Charge | Jaga jarak sekitar 5–6 unit dari Orc di fase pertama. Keluar ke samping saat jalur muncul. Ulangi dekat dinding. | Kotak merah selebar 5 unit berpusat di badan Orc. Sentuhan tepi mengurangi 1 HP sekali per dash, keluar sepenuhnya atau dodge kebal tidak mengurangi HP. Arah terkunci saat dash mulai. Dinding menghentikan dash dan memperpanjang pemulihan. |
| Skyfall Jump | Berdiri di jarak sedang pada fase pertama. Bergerak saat lingkaran mengikuti lalu keluar setelah terkunci. | Orc hilang beserta hurtbox. Ia mendarat di tengah lingkaran yang terkunci. Damage hanya saat mendarat. |
| Bloodrage | Kurangi HP ke 12 saat Orc mempersiapkan atau menjalankan serangan. | Transformasi dimulai setelah rangkaian serangan dan pemulihan. HP tidak bertambah. |
| Double Slash | Dekati Orc merah dan berpindah sisi setelah tebasan pertama. | Dua ayunan. Orc dapat mengarah ulang selama jeda sebelum ayunan kedua. |
| Skyfall Barrage | Jaga jarak sedang saat Orc merah. Pindah posisi pada setiap lock. | Batu pertama dan kedua punya target terpisah. Lock ketiga menentukan tempat Orc mendarat. |
| Earthbreaker | Jaga jarak sedang atau jauh di fase merah. Pindah ke celah antara retakan. | Tiga gelombang mengikuti jalur merah. Damage mengikuti kepala retakan dan maksimal satu Heart untuk satu cast. |

### Pengujian di Unity

Pilih dan jalankan tiap serangan lewat harness Play Mode sementara agar semua pola dapat diperiksa dalam satu sesi. Terpantau dua batu pada Barrage, tiga gelombang pada Earthbreaker, transisi yang menunggu Skyfall selesai, serta hilangnya VFX dan terbukanya gerbang setelah boss mati. Pada tes damage terpisah, Arka masih 5 Heart sebelum Savage Slash aktif, lalu 4 Heart setelah ayunan. Saat AI dinonaktifkan dalam keadaan di udara, sprite dan collider pulih serta tidak ada VFX tertinggal. Unity melaporkan nol error kompilasi.

### Pekerjaan visual dan tuning yang masih terbuka

Semua klip memakai satu rig dengan kepala yang sama. Periksa gerakan dan pergantian fase pada skala gameplay. Arah dasar kanan menyerong dibalik untuk kiri. Tampak belakang khusus belum tersedia. Reticle memakai bentuk lingkaran yang mengikuti radius hitbox, dengan outline berdenyut setelah lock. Target lock, aura terpisah dan Slash FX diimpor sebagai sumber cadangan. Strip transformasi dan tebasan sudah membawa sebagian efek pada sprite.

Tes ini menguji rangkaian mekanik secara terarah. Balancing satu pertarungan penuh tanpa upgrade, berbagai build, semua sudut arena dan semua timing dodge masih memerlukan playtest manual.
