"""Sprite fungsional dungeon (digambar per pixel, PPU 16):
 - Items/item_nyr_crystal_red.png : kristal merah istimewa (isi chest), recolor dari kristal cyan
 - Props/chest_red_open.png       : chest merah terbuka (dari CastleRuins/spr_ruins_red_crystal_chest)
 - Props/gate_bars_front.png      : jeruji gerbang, tile 16x32 (diulang horizontal, lorong utara-selatan)
 - Props/gate_bars_side.png       : jeruji gerbang tampak samping, tile 6x16 (diulang vertikal, lorong barat-timur)
 - Props/prison_bars.png          : jeruji penjara, tile 16x28
 - Props/finish_veil.png          : tirai cahaya ungu gerbang finis, tile 16x32
Jalankan: python3 Tools/gen_dungeon_fx.py
"""
import colorsys
import os
from PIL import Image

ROOT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Sprites")
OUTLINE = (20, 12, 20, 255)
IRON_D = (34, 36, 44, 255); IRON = (70, 74, 86, 255); IRON_L = (120, 126, 138, 255)

def recolor_red():
    img = Image.open(os.path.join(ROOT, "Items", "item_nyr_crystal.png")).convert("RGBA")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a == 0: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s < 0.25 or v < 0.2: continue
            nr, ng, nb = colorsys.hsv_to_rgb(0.985, min(1, s * 1.1), v)
            px[x, y] = (round(nr * 255), round(ng * 255), round(nb * 255), a)
    img.save(os.path.join(ROOT, "Items", "item_nyr_crystal_red.png"))

def chest_open():
    src = Image.open(os.path.join(ROOT, "CastleRuins", "spr_ruins_red_crystal_chest.png")).convert("RGBA")
    w, h = src.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    lid = src.crop((0, 0, w, 15)); body = src.crop((0, 15, w, h))
    out.alpha_composite(body, (0, 15))
    # isi peti: gelap dengan kilau kristal merah
    for y in range(12, 17):
        for x in range(4, w - 4):
            if src.getpixel((x, min(h - 1, y + 2)))[3] > 0:
                out.putpixel((x, y), (28, 14, 18, 255))
    for (x, y) in ((9, 14), (10, 13), (14, 14), (15, 13), (16, 14), (20, 13), (21, 14)):
        out.putpixel((x, y), (214, 52, 64, 255))
    for (x, y) in ((10, 14), (15, 14), (21, 13)):
        out.putpixel((x, y), (255, 170, 170, 255))
    # tutup terangkat ke belakang (bergeser naik 4 px, lebih gelap)
    lid = lid.point(lambda v: int(v * 0.8)) if False else lid
    dark = Image.new("RGBA", lid.size)
    lp = lid.load(); dp = dark.load()
    for y in range(lid.height):
        for x in range(lid.width):
            r, g, b, a = lp[x, y]
            dp[x, y] = (int(r * 0.75), int(g * 0.75), int(b * 0.75), a)
    out.alpha_composite(dark.crop((0, 4, w, 15)), (0, 0))
    out.save(os.path.join(ROOT, "Props", "chest_red_open.png"))

def gate_front():
    img = Image.new("RGBA", (16, 32), (0, 0, 0, 0))
    for x in (2, 7, 12):  # tiga batang per tile
        for y in range(2, 32):
            img.putpixel((x, y), OUTLINE); img.putpixel((x + 1, y), IRON); img.putpixel((x + 2, y), IRON_D)
        img.putpixel((x + 1, 1), IRON_L); img.putpixel((x + 1, 0), OUTLINE)  # ujung runcing
    for y in (8, 20):  # palang
        for x in range(16):
            img.putpixel((x, y), OUTLINE); img.putpixel((x, y + 1), IRON_L); img.putpixel((x, y + 2), IRON_D)
    img.save(os.path.join(ROOT, "Props", "gate_bars_front.png"))

def gate_side():
    img = Image.new("RGBA", (6, 16), (0, 0, 0, 0))
    for y in range(16):
        img.putpixel((1, y), OUTLINE); img.putpixel((2, y), IRON_L); img.putpixel((3, y), IRON); img.putpixel((4, y), OUTLINE)
    for y in (4, 12):
        for x in range(6): img.putpixel((x, y), IRON_D)
    img.save(os.path.join(ROOT, "Props", "gate_bars_side.png"))

def prison_bars():
    img = Image.new("RGBA", (16, 28), (0, 0, 0, 0))
    for x in (3, 11):
        for y in range(28):
            img.putpixel((x, y), OUTLINE); img.putpixel((x + 1, y), IRON_L); img.putpixel((x + 2, y), IRON_D)
    for y in (2, 24):
        for x in range(16):
            img.putpixel((x, y), OUTLINE); img.putpixel((x, y + 1), IRON); img.putpixel((x, y + 2), OUTLINE)
    img.save(os.path.join(ROOT, "Props", "prison_bars.png"))

def finish_veil():
    img = Image.new("RGBA", (16, 32), (0, 0, 0, 0))
    cols = [(120, 60, 210), (168, 96, 240), (214, 150, 255)]
    for y in range(32):
        for x in range(16):
            band = (x + y // 3) % 6
            c = cols[0] if band < 3 else cols[1] if band < 5 else cols[2]
            a = 150 if band < 3 else 190
            img.putpixel((x, y), c + (a,))
    img.save(os.path.join(ROOT, "Props", "finish_veil.png"))

if __name__ == "__main__":
    recolor_red(); chest_open(); gate_front(); gate_side(); prison_bars(); finish_veil()
    print("ok")
