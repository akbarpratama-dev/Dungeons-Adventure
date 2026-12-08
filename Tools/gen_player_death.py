"""Animasi Death Arka, diturunkan langsung dari frame Idle yang ada (piksel asli Arka).

Frame (64x64, pivot tengah, kaki di baris yang sama dengan Idle):
 0 kena pukul  - tubuh terdorong mundur 1 px dan condong ke belakang
 1 lutut lemas - tubuh memendek (squash) dengan kaki tetap di lantai
 2 jatuh       - miring ~45 derajat ke belakang, berporos di kaki
 3 terbaring   - rebah 90 derajat (kepala di belakang), memantul 1 px saat menghantam
 4 terbaring   - posisi akhir, diam

Rotasi memakai cara "RotSprite" sederhana (perbesar 8x, putar nearest, kecilkan
dengan warna di tengah tiap blok) supaya tetap pixel art tanpa anti-aliasing.
Jalankan: python3 Tools/gen_player_death.py
"""
import os
from PIL import Image

ROOT = os.path.join(os.path.dirname(__file__), "..")
SRC = os.path.join(ROOT, "Assets", "Sprites", "Player", "Side Animations", "Idle1.png")
OUT = os.path.join(ROOT, "Assets", "Sprites", "Player", "Side Animations", "spr_arka_death.png")
IDLE_RECT = (384, 0, 416, 64)  # Idle1_0 (32x64)
F = 64
W = 128  # kanvas kerja lebar supaya rotasi tidak terpotong
FEET_Y = 53   # baris kaki terbawah di frame Idle
OUTLINE = (20, 12, 20, 255)

def idle_frame():
    im = Image.open(SRC).convert("RGBA")
    f = im.crop(IDLE_RECT)
    canvas = Image.new("RGBA", (W, F), (0, 0, 0, 0))
    canvas.alpha_composite(f, ((W - 32) // 2, 0))  # tengah horizontal, sama seperti pivot Idle
    return canvas

def to_frame(img, center_body=False):
    """Potong kanvas kerja ke frame 64x64. Default: posisi sama dengan Idle (kaki tidak bergeser)."""
    if center_body:
        bb = img.getbbox()
        left = (bb[0] + bb[2]) // 2 - F // 2
    else:
        left = (W - F) // 2
    return img.crop((left, 0, left + F, F))

def shear_back(img, px_top):
    """Condong ke belakang: baris atas digeser ke kiri sampai px_top, kaki tetap."""
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    top, bottom = 10, FEET_Y
    for y in range(img.height):
        k = max(0.0, min(1.0, (bottom - y) / (bottom - top)))
        dx = -round(px_top * k)
        row = img.crop((0, y, img.width, y + 1))
        out.alpha_composite(row, (dx, y))
    return out

def squash(img, factor):
    bb = img.getbbox()
    body = img.crop(bb)
    h = max(1, round(body.height * factor))
    body = body.resize((body.width, h), Image.NEAREST)
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.alpha_composite(body, (bb[0], bb[3] - h))
    return out

def rotsprite(img, angle, pivot):
    """Putar pixel art berlawanan arah jarum jam sebesar `angle` derajat di sekitar `pivot`."""
    s = 8
    big = img.resize((img.width * s, img.height * s), Image.NEAREST)
    big = big.rotate(angle, resample=Image.NEAREST, center=(pivot[0] * s + s / 2, pivot[1] * s + s / 2))
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    bp = big.load(); op = out.load()
    for y in range(img.height):
        for x in range(img.width):
            op[x, y] = bp[x * s + s // 2, y * s + s // 2]
    return out

def drop_to_floor(img, extra=0):
    bb = img.getbbox()
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.alpha_composite(img, (0, FEET_Y + 1 - bb[3] + extra))
    return out

def main():
    base = idle_frame()
    bb = base.getbbox()
    feet = ((bb[0] + bb[2]) // 2, FEET_Y)

    f0 = shear_back(base, 2)
    f0 = f0.transform(f0.size, Image.AFFINE, (1, 0, 1, 0, 1, 0), resample=Image.NEAREST)  # terdorong 1 px ke belakang
    f1 = squash(shear_back(base, 3), 0.9)
    f2 = drop_to_floor(rotsprite(base, 45, feet))
    lying = rotsprite(base, 90, feet)
    f3 = drop_to_floor(lying, -1)  # pantulan 1 px saat menghantam lantai
    f4 = drop_to_floor(lying)

    frames = [to_frame(f0), to_frame(f1), to_frame(f2), to_frame(f3, True), to_frame(f4, True)]
    sheet = Image.new("RGBA", (F * len(frames), F), (0, 0, 0, 0))
    for i, fr in enumerate(frames):
        sheet.alpha_composite(fr, (i * F, 0))
    sheet.save(OUT)
    print("wrote", OUT, sheet.size)

if __name__ == "__main__":
    main()
