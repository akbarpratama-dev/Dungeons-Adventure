"""Sprite UI pixel-art untuk dialog Ki Lintang dan menu Meja Tempa Lentera.

Gaya mengikuti referensi pemilik project: bingkai kayu tua, isi perkamen, aksen emas.
Warna memakai Master Palette GDD 11.7 (Leather, Red, HP, Stamina, Nyr Crystal) ditambah
emas obor dan perkamen (Primary Text GDD 10.2). Digambar 1:1 untuk canvas 480x270.
Potret Ki Lintang hanya potongan (crop) dari sprite 001_Ki_Lintang_Front milik pemilik, tidak digambar ulang.

Jalankan: python3 Tools/gen_forge_ui.py  ->  Assets/Sprites/UI/Forge/
"""
import os
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
OUT = os.path.join(ROOT, "Assets", "Sprites", "UI", "Forge")
KI = os.path.join(ROOT, "Assets", "Sprites", "Obstacle and Other", "Safe_Room_Ki_Lintang",
                  "01_Ki_Lintang_and_Decor", "001_Ki_Lintang_Front.png")


def hx(s, a=255):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


CLEAR = (0, 0, 0, 0)
OUTLINE = hx("1a1210")
WOOD_D = hx("3a2925")      # Leather 1
WOOD_M = hx("654538")      # Leather 2
WOOD_L = hx("8a6048")      # Leather 3
WOOD_HI = hx("a87a55")
GOLD_D = hx("8c5f22")
GOLD = hx("c8902e")
GOLD_L = hx("e8b84a")
GOLD_HI = hx("f6d77a")
PARCH = hx("e8e2d4")       # Primary Text GDD
PARCH_M = hx("d9cdb2")
PARCH_D = hx("bfae8a")
PARCH_SH = hx("a8946e")
RED = hx("9e3b3b")
RED_L = hx("c94b4b")
RED_D = hx("6e2a2e")
HP = hx("b9444c")
HP_HI = hx("e8857f")
STAM = hx("5c8fa8")
STAM_HI = hx("9cc6d8")
STAM_D = hx("2f5466")
METAL = hx("858e92")
METAL_HI = hx("b9c0be")
METAL_D = hx("555d64")
GREEN = hx("3f8f52")
GREEN_L = hx("65b866")
GREEN_D = hx("28603c")
GREY = hx("8a7d6c")
GREY_D = hx("5e5448")
GREY_L = hx("a99b86")


def new(w, h):
    return Image.new("RGBA", (w, h), CLEAR)


def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1):
        for x in range(x0, x1):
            im.putpixel((x, y), c)


def frame(im, x0, y0, x1, y1, c):
    for x in range(x0, x1):
        im.putpixel((x, y0), c); im.putpixel((x, y1 - 1), c)
    for y in range(y0, y1):
        im.putpixel((x0, y), c); im.putpixel((x1 - 1, y), c)


def round_corners(im, c=CLEAR):
    w, h = im.size
    for (x, y) in [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)]:
        im.putpixel((x, y), c)


def save(im, name):
    im.save(os.path.join(OUT, name + ".png"))


# ---------------------------------------------------------------- 9-slice panels
def wood_panel(name, fill=PARCH, fill_edge=PARCH_M, size=32):
    """Bingkai kayu 7 px + trim emas + isi perkamen. Slice border = 8."""
    im = new(size, size)
    rect(im, 0, 0, size, size, OUTLINE)
    rect(im, 1, 1, size - 1, size - 1, WOOD_D)
    rect(im, 2, 2, size - 2, size - 2, WOOD_M)
    # serat kayu terang di sisi atas & kiri, gelap di bawah & kanan
    for x in range(2, size - 2):
        im.putpixel((x, 2), WOOD_HI); im.putpixel((x, 3), WOOD_L)
        im.putpixel((x, size - 3), WOOD_D)
    for y in range(2, size - 2):
        im.putpixel((2, y), WOOD_L); im.putpixel((size - 3, y), WOOD_D)
    frame(im, 4, 4, size - 4, size - 4, GOLD_D)
    frame(im, 5, 5, size - 5, size - 5, GOLD)
    rect(im, 6, 6, size - 6, size - 6, fill)
    for x in range(6, size - 6):
        im.putpixel((x, 6), fill_edge)
    for y in range(6, size - 6):
        im.putpixel((6, y), fill_edge)
    # paku emas di empat sudut kayu
    for (x, y) in [(2, 2), (size - 4, 2), (2, size - 4), (size - 4, size - 4)]:
        rect(im, x, y, x + 2, y + 2, GOLD_L)
        im.putpixel((x + 1, y + 1), GOLD_D)
    round_corners(im)
    save(im, name)


def flat_box(name, fill, border, hi=None, sh=None, w=16, h=16):
    """Kotak sederhana 1 px border (row, chip, button). Slice border = 4."""
    im = new(w, h)
    rect(im, 0, 0, w, h, border)
    rect(im, 1, 1, w - 1, h - 1, fill)
    if hi:
        for x in range(1, w - 1):
            im.putpixel((x, 1), hi)
        for y in range(1, h - 1):
            im.putpixel((1, y), hi)
    if sh:
        for x in range(1, w - 1):
            im.putpixel((x, h - 2), sh)
        for y in range(1, h - 1):
            im.putpixel((w - 2, y), sh)
    round_corners(im)
    save(im, name)


def title_plank():
    """Papan judul kayu dengan trim emas (slice border 6)."""
    w, h = 32, 22
    im = new(w, h)
    rect(im, 0, 0, w, h, OUTLINE)
    rect(im, 1, 1, w - 1, h - 1, WOOD_M)
    for x in range(1, w - 1):
        im.putpixel((x, 1), WOOD_HI); im.putpixel((x, 2), WOOD_L)
        im.putpixel((x, h - 2), WOOD_D)
    frame(im, 3, 3, w - 3, h - 3, GOLD)
    rect(im, 4, 4, w - 4, h - 4, WOOD_D)
    for x in range(4, w - 4):
        im.putpixel((x, 4), hx("2c1f1b"))
    # serat halus
    for y in (8, 12, 15):
        for x in range(5, w - 5, 3):
            im.putpixel((x, y), hx("45312a"))
    for (x, y) in [(1, 1), (w - 3, 1), (1, h - 3), (w - 3, h - 3)]:
        rect(im, x, y, x + 2, y + 2, GOLD_L)
    round_corners(im)
    save(im, "forge_title_plank")


# ---------------------------------------------------------------- icons (16x16)
def icon_from(rows, palette, name):
    h = len(rows); w = len(rows[0])
    im = new(w, h)
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in palette:
                im.putpixel((x, y), palette[ch])
    save(im, name)


def icons():
    icon_from([
        "................",
        "..OOOO....OOOO..",
        ".OrRRrO..OrRRrO.",
        "OrHHRRrOOrRRRRrO",
        "OrHRRRRRRRRRRRrO",
        "OrRRRRRRRRRRRRrO",
        "OrRRRRRRRRRRRRdO",
        ".OrRRRRRRRRRRdO.",
        "..OrRRRRRRRRdO..",
        "...OrRRRRRRdO...",
        "....OrRRRRdO....",
        ".....OrRRdO.....",
        "......OrdO......",
        ".......OO.......",
        "................",
        "................"], {"O": OUTLINE, "r": HP, "R": RED_L, "H": HP_HI, "d": RED_D}, "icon_heart")

    icon_from([
        "OO............OO",
        "OmO..........OmO",
        "OhmO........OmhO",
        ".OhmO......OmhO.",
        "..OhmO....OmhO..",
        "...OhmO..OmhO...",
        "....OhmOOmhO....",
        ".....OhmmhO.....",
        ".....OmhhmO.....",
        "....OmhOOhmO....",
        "..OOgOO..OOgOO..",
        "..OgGgO..OgGgO..",
        ".OOgOO....OOgOO.",
        "OwwO........OwwO",
        "OwO..........OwO",
        "OO............OO"], {"O": OUTLINE, "m": METAL, "h": METAL_HI, "g": GOLD, "G": GOLD_L, "w": WOOD_L}, "icon_slash")

    icon_from([
        ".........OOOO...",
        "........OyYYO...",
        ".......OyYYO....",
        "......OyYYO.....",
        ".....OyYYO......",
        "....OyYYYOOOO...",
        "...OyYYYYYYYO...",
        "...OOOOyYYYO....",
        "......OyYYO.....",
        ".....OyYYO......",
        "....OyYYO.......",
        "...OyYO.........",
        "..OyYO..........",
        "..OyO...........",
        "..OO............",
        "................"], {"O": OUTLINE, "y": GOLD, "Y": GOLD_HI}, "icon_stamina")

    icon_from([
        "................",
        ".....OOOOOO.....",
        ".....OgGGgO.....",
        ".....OgGGgO.....",
        ".....OgGGgO.....",
        ".OOOOOgGGgOOOOO.",
        ".OgggggGGgggggO.",
        ".OGGGGGGGGGGGGO.",
        ".OGGGGGGGGGGGGO.",
        ".OdddddGGddddddO"[:16],
        ".OOOOOdGGdOOOOO.",
        ".....OdGGdO.....",
        ".....OdGGdO.....",
        ".....OddddO.....",
        ".....OOOOOO.....",
        "................"], {"O": OUTLINE, "g": GREEN_L, "G": GREEN, "d": GREEN_D}, "icon_recovery")

    # lentera kecil untuk papan judul (12x16)
    icon_from([
        "....OOOO....",
        "....O..O....",
        "...OOOOOO...",
        "..OgGGGGgO..",
        ".OgOOOOOOgO.",
        ".OgOyYYyOgO.",
        ".OgOYWWYOgO.",
        ".OgOYWWYOgO.",
        ".OgOyYYyOgO.",
        ".OgOOOOOOgO.",
        "..OgGGGGgO..",
        "...OOOOOO...",
        "....OggO....",
        "...OOOOOO...",
        "............",
        "............"], {"O": OUTLINE, "g": GOLD_D, "G": GOLD, "y": GOLD_L, "Y": GOLD_HI, "W": hx("fff4d0")}, "icon_lantern")

    # pip level 6x6
    for name, fill, hi in [("pip_full", GOLD_L, GOLD_HI), ("pip_empty", PARCH_D, PARCH_M)]:
        im = new(6, 6)
        rect(im, 0, 0, 6, 6, WOOD_D)
        rect(im, 1, 1, 5, 5, fill)
        im.putpixel((1, 1), hi); im.putpixel((2, 1), hi); im.putpixel((1, 2), hi)
        round_corners(im)
        save(im, name)

    icon_from(["O......", "OOO....", "OGGOO..", "OGGGGOO", "OGGOO..", "OOO....", "O......"],
              {"O": OUTLINE, "G": GOLD_L}, "icon_cursor")
    icon_from(["OO...OO", "OGO.OGO", ".OGOGO.", "..OGO..", "...O..."],
              {"O": WOOD_D, "G": GOLD}, "icon_continue")
    icon_from([".......", "...O...", "...OO..", "OOOOGO.", "...OO..", "...O...", "......."],
              {"O": WOOD_D, "G": WOOD_D}, "icon_arrow")

    # keycap "E" 11x11
    rows = [
        ".OOOOOOOOO.",
        "OhhhhhhhhhO",
        "OhPPPPPPPsO",
        "OhPwwwwwPsO",
        "OhPwPPPPPsO",
        "OhPwwwwPPsO",
        "OhPwPPPPPsO",
        "OhPwwwwwPsO",
        "OhPPPPPPPsO",
        "OsssssssssO",
        ".OOOOOOOOO.",
    ]
    icon_from(rows, {"O": OUTLINE, "h": PARCH, "P": PARCH_M, "s": PARCH_SH, "w": WOOD_D}, "key_e")


# ---------------------------------------------------------------- portrait
def portrait():
    """Potongan kepala-bahu dari sprite Ki Lintang (tanpa digambar ulang) di atas latar kayu gelap."""
    src = Image.open(KI).convert("RGBA")
    w, h = src.size
    # cari batas atas siluet
    top = next(y for y in range(h) if any(src.getpixel((x, y))[3] > 0 for x in range(w)))
    crop = src.crop((0, top, w, min(h, top + 38)))
    bg = new(w + 4, 42)
    for y in range(bg.height):
        t = y / (bg.height - 1)
        c = tuple(int(a + (b - a) * t) for a, b in zip(hx("4a3530")[:3], hx("221816")[:3])) + (255,)
        for x in range(bg.width):
            bg.putpixel((x, y), c)
    # cahaya lentera hangat di belakang kepala
    cx, cy = bg.width // 2, 14
    for y in range(bg.height):
        for x in range(bg.width):
            d = ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5
            if d < 13:
                r, g, b, a = bg.getpixel((x, y))
                k = (13 - d) / 13 * 0.35
                bg.putpixel((x, y), (int(r + (200 - r) * k), int(g + (144 - g) * k), int(b + (46 - b) * k), 255))
    bg.alpha_composite(crop, (2, 4))
    save(bg, "portrait_ki_lintang")


def main():
    os.makedirs(OUT, exist_ok=True)
    wood_panel("forge_panel")                                   # panel perkamen berbingkai kayu
    wood_panel("forge_panel_dark", fill=hx("2c201c"), fill_edge=hx("221816"))  # bingkai potret
    flat_box("forge_row", PARCH_M, PARCH_SH, PARCH, PARCH_D)
    flat_box("forge_row_selected", GOLD_L, GOLD_D, GOLD_HI, GOLD)
    flat_box("forge_button", GOLD_L, WOOD_D, GOLD_HI, GOLD_D, 16, 14)
    flat_box("forge_button_hover", GOLD_HI, WOOD_D, hx("fff0b8"), GOLD, 16, 14)
    flat_box("forge_button_disabled", GREY_L, GREY_D, hx("bdb09a"), GREY, 16, 14)
    flat_box("forge_button_plain", PARCH, WOOD_M, hx("f4efe4"), PARCH_D, 16, 14)
    flat_box("forge_chip", WOOD_D, OUTLINE, WOOD_M, hx("2a1d1a"), 16, 14)
    flat_box("forge_stat_box", PARCH_D, PARCH_SH, PARCH_M, hx("b09d78"))
    flat_box("forge_name_plate", PARCH, WOOD_D, hx("f4efe4"), PARCH_D, 16, 14)
    title_plank()
    icons()
    portrait()
    print("ok ->", OUT)


if __name__ == "__main__":
    main()
