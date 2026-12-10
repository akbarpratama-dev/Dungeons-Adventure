"""Aset khusus ruang start Dungeon Kastel: tugu batu untuk patung ksatria dan kotak putih untuk
lapisan warna lantai. (Dinding belakang, obor mangkuk, dan panji sudah dihapus dari ruang start.)

Keluaran (PPU 16, 1 tile = 16 px) ke Assets/Sprites/Props/:
  statue_pedestal.png  32x30   tugu batu bertingkat untuk patung ksatria
  fx_white.png         4x4     kotak putih polos (lapisan warna suasana ruangan)
"""
import random
from pathlib import Path
from PIL import Image

OUT = Path(__file__).resolve().parent.parent / "Assets/Sprites/Props"
rng = random.Random(7)

# Palet batu ungu keabuan (disesuaikan agar menyatu dengan dinding tilemap yang kebiruan).
MORTAR = (24, 21, 30)
STONE = [(58, 52, 66), (63, 57, 72), (54, 48, 62), (68, 61, 77)]
HI = (84, 77, 95)
SH = (38, 34, 46)
DARK = (14, 12, 18)
PILLAR = [(74, 68, 84), (80, 73, 91), (70, 64, 80)]
PILLAR_HI = (101, 94, 113)
PILLAR_SH = (46, 41, 55)


def px(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), c + (255,) if len(c) == 3 else c)


def rect(img, x0, y0, x1, y1, c):
    for y in range(y0, y1):
        for x in range(x0, x1):
            px(img, x, y, c)


def brick(img, x0, y0, w, h, base, hi=HI, sh=SH, chip=0.06):
    """Satu bata: isi, sorot kiri-atas, bayangan kanan-bawah, sudut membulat, sedikit retak."""
    rect(img, x0, y0, x0 + w, y0 + h, base)
    for x in range(x0 + 1, x0 + w - 1):
        px(img, x, y0, hi)
        px(img, x, y0 + h - 1, sh)
    for y in range(y0 + 1, y0 + h - 1):
        px(img, x0, y, hi)
        px(img, x0 + w - 1, y, sh)
    for (cx, cy) in [(x0, y0), (x0 + w - 1, y0), (x0, y0 + h - 1), (x0 + w - 1, y0 + h - 1)]:
        px(img, cx, cy, MORTAR)
    for _ in range(int(w * h * chip)):
        x, y = rng.randrange(x0 + 1, x0 + w - 1), rng.randrange(y0 + 1, y0 + h - 1)
        c = img.getpixel((x, y))[:3]
        px(img, x, y, tuple(max(0, v - 9) for v in c) if rng.random() < 0.6 else tuple(min(255, v + 7) for v in c))


def pedestal():
    W, H = 32, 30
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    brick(img, 4, 0, 24, 5, PILLAR[1], PILLAR_HI, PILLAR_SH, 0.0)          # tutup atas
    for y in range(5, 22, 6):                                              # badan
        brick(img, 6, y, 20, 6, rng.choice(PILLAR), PILLAR_HI, PILLAR_SH, 0.05)
    brick(img, 3, 22, 26, 4, PILLAR[0], PILLAR_HI, PILLAR_SH, 0.0)         # kaki
    brick(img, 1, 26, 30, 4, (62, 56, 72), (84, 77, 95), (36, 32, 44), 0.0)
    for x in range(W):
        if img.getpixel((x, H - 1))[3]:
            px(img, x, H - 1, DARK)
    img.save(OUT / "statue_pedestal.png")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    pedestal()
    Image.new("RGBA", (4, 4), (255, 255, 255, 255)).save(OUT / "fx_white.png")
    print("ok")
