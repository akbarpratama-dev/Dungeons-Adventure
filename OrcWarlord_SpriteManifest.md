# Orc Warlord V5 — sprite pixel art

Jalankan `node ArtSource/OrcWarlord/render.cjs` dari root proyek dengan ImageMagick 7. Simpan Rig.png bersama skrip. Kepala, badan, lengan, kaki, kapak dan tangan menggunakan sumber yang sama untuk kedua fase. Bloodrage mengubah palet. Efek digambar per frame. Lembar sumber lama disimpan sebagai arsip.

Setiap PNG berisi satu strip dari kiri ke kanan di Assets/Sprites/OrcWarlordV5. Frame 128×112, PPU 16, pivot karakter (0.5, 0.125), pivot efek (0.5, 0.5). Pertahankan nama dan urutan frame untuk Animator. DoubleAttack membagi dua ayunan di frame keenam.

| Klip | Fase | Frame |
|---|---|---:|
| Idle | P1 | 6 |
| Walk | P1 | 8 |
| Turn | P1 | 4 |
| ChargePrepare | P1 | 4 |
| ChargeRun | P1 | 8 |
| ChargeRecovery | P1 | 4 |
| JumpPrepare | P1 | 4 |
| JumpTakeoff | P1 | 5 |
| JumpImpact | P1 | 7 |
| JumpRecovery | P1 | 4 |
| SlashPrepare | P1 | 5 |
| SlashAttack | P1 | 8 |
| SlashRecovery | P1 | 4 |
| Hurt | P1 | 4 |
| Death | P1 | 8 |
| Transform | P1→P2 | 10 |
| RageIdle | P2 | 4 |
| RageWalk | P2 | 8 |
| RageTurn | P2 | 4 |
| EarthPrepare | P2 | 6 |
| EarthImpact | P2 | 8 |
| EarthRecovery | P2 | 4 |
| RageJumpPrepare | P2 | 4 |
| RageJumpTakeoff | P2 | 5 |
| RageJumpImpact | P2 | 8 |
| RageJumpRecovery | P2 | 4 |
| DoublePrepare | P2 | 4 |
| DoubleAttack | P2 | 10 |
| DoubleRecovery | P2 | 4 |
| RageHurt | P2 | 4 |
| RageDeath | P2 | 8 |
| FXTransform | Efek | 7 |
| FXAura | Efek | 5 |
| FXLock | Efek | 6 |
| FXRock | Efek | 6 |
| FXRockImpact | Efek | 6 |
| FXWave | Efek | 10 |
| FXLanding | Efek | 9 |
| FXSlash | Efek | 6 |
