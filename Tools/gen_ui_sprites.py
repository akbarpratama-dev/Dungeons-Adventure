"""Generator sprite UI pixel-art untuk Game Over, Pause, dan vignette luka.

Semua sprite digambar 1:1 untuk canvas referensi 480x270 (HUD.prefab).
Palet diambil dari sprite HUD yang sudah ada (ui_heart_*, ui_daya_*) + palet UI GDD 10.2.
Jalankan: python3 Tools/gen_ui_sprites.py
"""
import os
import random
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Sprites", "UI")

def hx(s, a=255):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)

# Palet
OUTLINE = hx("140c14")
PANEL = hx("121722")
PANEL_LIGHT = hx("1c2430")
BORDER = hx("303844")
BORDER_HI = hx("4e4663")
METAL = hx("7a6a8c")
METAL_HI = hx("a99cb8")
TEXT = hx("e8e2d4")
TEXT_SEC = hx("a9a59b")
RED = hx("c94b4b")
RED_DARK = hx("8e2f38")
RED_DEEP = hx("4a1820")
RED_HI = hx("e8857f")
RED_SPEC = hx("f4c2b8")
NAVY = hx("1a2033")
NAVY_HI = hx("262e45")
CLEAR = (0, 0, 0, 0)

# ---------------------------------------------------------------- font 5x7
FONT = {
    "A": ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
    "B": ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
    "C": ["01110", "10001", "10000", "10000", "10000", "10001", "01110"],
    "D": ["11110", "10001", "10001", "10001", "10001", "10001", "11110"],
    "E": ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
    "F": ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
    "G": ["01110", "10001", "10000", "10111", "10001", "10001", "01111"],
    "H": ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
    "I": ["111", "010", "010", "010", "010", "010", "111"],
    "J": ["00111", "00010", "00010", "00010", "00010", "10010", "01100"],
    "K": ["10001", "10010", "10100", "11000", "10100", "10010", "10001"],
    "L": ["10000", "10000", "10000", "10000", "10000", "10000", "11111"],
    "M": ["10001", "11011", "10101", "10101", "10001", "10001", "10001"],
    "N": ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
    "O": ["01110", "10001", "10001", "10001", "10001", "10001", "01110"],
    "P": ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
    "Q": ["01110", "10001", "10001", "10001", "10101", "10010", "01101"],
    "R": ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
    "S": ["01111", "10000", "10000", "01110", "00001", "00001", "11110"],
    "T": ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
    "U": ["10001", "10001", "10001", "10001", "10001", "10001", "01110"],
    "V": ["10001", "10001", "10001", "10001", "10001", "01010", "00100"],
    "W": ["10001", "10001", "10001", "10101", "10101", "10101", "01010"],
    "X": ["10001", "10001", "01010", "00100", "01010", "10001", "10001"],
    "Y": ["10001", "10001", "01010", "00100", "00100", "00100", "00100"],
    "Z": ["11111", "00001", "00010", "00100", "01000", "10000", "11111"],
    " ": ["000", "000", "000", "000", "000", "000", "000"],
}

def text_mask(text, scale=1, spacing=1):
    """Kembalikan set piksel (x,y) dan ukuran teks."""
    pts = set()
    x = 0
    for ch in text:
        g = FONT[ch]
        w = len(g[0])
        for gy, row in enumerate(g):
            for gx, c in enumerate(row):
                if c == "1":
                    for sx in range(scale):
                        for sy in range(scale):
                            pts.add((x + gx * scale + sx, gy * scale + sy))
        x += (w + spacing) * scale
    width = x - spacing * scale
    return pts, width, 7 * scale

def draw_text(img, text, ox, oy, color, scale=1, outline=None, shadow=None, shade=None):
    pts, w, h = text_mask(text, scale)
    if outline:
        for (x, y) in pts:
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    q = (x + dx, y + dy)
                    if q not in pts:
                        put(img, ox + q[0], oy + q[1], outline)
    if shadow:
        for (x, y) in pts:
            if (x, y + 1) not in pts:
                put(img, ox + x, oy + y + 1, shadow)
    for (x, y) in pts:
        c = color
        if shade and y >= h * 0.6:
            c = shade
        put(img, ox + x, oy + y, c)
    return w, h

ALAGARD = os.path.join(os.path.dirname(__file__), "..", "Assets", "Fonts", "Alagard", "Alagard.ttf")

ROMULUS = os.path.join(os.path.dirname(__file__), "..", "Assets", "Fonts", "Romulus", "Romulus.ttf")

# (path, ukuran asli px, tinggi baris tetap: kapital + descender)
FONTS = {
    "alagard": (ALAGARD, 16, 14),  # judul
    "romulus": (ROMULUS, 16, 9),   # tombol & teks kecil
}

def font_mask(text, font_key):
    """Render teks di ukuran pixel asli font, tanpa anti-aliasing.
    Semua teks satu font memakai garis atas kapital yang sama supaya sejajar."""
    from PIL import ImageDraw, ImageFont
    path, size, line_h = FONTS[font_key]
    font = ImageFont.truetype(path, size)
    top = font.getbbox("A")[1]
    w = int(font.getlength(text)) + 2
    tmp = Image.new("L", (w + 2, size * 2), 0)
    d = ImageDraw.Draw(tmp)
    d.fontmode = "1"
    d.text((0, 0), text, font=font, fill=255)
    pts = {(x, y - top) for y in range(tmp.height) for x in range(tmp.width) if tmp.getpixel((x, y)) > 127}
    minx = min(p[0] for p in pts)
    pts = {(x - minx, y) for x, y in pts}
    width = max(p[0] for p in pts) + 1
    return pts, width, max(line_h, max(p[1] for p in pts) + 1)

def label(name, text, color=TEXT, scale=1, outline=OUTLINE, shadow=OUTLINE, shade=None, font="alagard"):
    base, bw, bh = font_mask(text, font)
    pts = {(x * scale + sx, y * scale + sy) for x, y in base for sx in range(scale) for sy in range(scale)}
    w, h = bw * scale, bh * scale
    pad = 1
    img = Image.new("RGBA", (w + pad * 2, h + pad * 2 + 1), CLEAR)
    if outline:
        for (x, y) in pts:
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    if (x + dx, y + dy) not in pts:
                        put(img, pad + x + dx, pad + y + dy, outline)
    if shadow:
        for (x, y) in pts:
            if (x, y + 1) not in pts:
                put(img, pad + x, pad + y + 1 + (1 if outline else 0), shadow)
    for (x, y) in pts:
        c = shade if (shade and y >= h * 0.55) else color
        put(img, pad + x, pad + y, c)
    save(img, name)

def text_sprite(name, text, color=TEXT, scale=1, outline=OUTLINE, shade=None, pad=1):
    _, w, h = text_mask(text, scale)
    img = Image.new("RGBA", (w + pad * 2, h + pad * 2 + 1), CLEAR)
    draw_text(img, text, pad, pad, color, scale, outline=outline, shade=shade)
    save(img, name)

def put(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), c)

def rect(img, x0, y0, x1, y1, c):
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            put(img, x, y, c)

def hline(img, x0, x1, y, c):
    rect(img, x0, y, x1, y, c)

def save(img, name):
    img.save(os.path.join(OUT, name + ".png"))
    print("wrote", name, img.size)

# ---------------------------------------------------------------- ornaments
def diamond(img, cx, cy, r, fill, edge):
    for dy in range(-r, r + 1):
        span = r - abs(dy)
        for dx in range(-span, span + 1):
            c = edge if abs(dx) == span else fill
            put(img, cx + dx, cy + dy, c)

def divider(img, x0, x1, y, color=BORDER_HI, gem=RED):
    cx = (x0 + x1) // 2
    hline(img, x0, cx - 5, y, color)
    hline(img, cx + 5, x1, y, color)
    put(img, x0, y - 1, color); put(img, x0, y + 1, color)
    put(img, x1, y - 1, color); put(img, x1, y + 1, color)
    # panah kecil menuju permata
    put(img, cx - 5, y - 1, color); put(img, cx - 5, y + 1, color)
    put(img, cx + 5, y - 1, color); put(img, cx + 5, y + 1, color)
    diamond(img, cx, y, 2, gem, OUTLINE)

def corner_bracket(img, x, y, sx, sy):
    """Ornamen logam di sudut panel. sx/sy = arah ke dalam (+1/-1)."""
    for i in range(9):
        put(img, x + i * sx, y, METAL)
        put(img, x, y + i * sy, METAL)
    for i in range(1, 8):
        put(img, x + i * sx, y + sy, BORDER_HI)
        put(img, x + sx, y + i * sy, BORDER_HI)
    put(img, x + sx, y + sy, METAL_HI)
    # paku keling
    rect(img, x + 3 * sx if sx > 0 else x + 3 * sx - 1, y + 3 * sy if sy > 0 else y + 3 * sy - 1,
         x + 3 * sx + 1 if sx > 0 else x + 3 * sx, y + 3 * sy + 1 if sy > 0 else y + 3 * sy, METAL)
    put(img, x + 3 * sx, y + 3 * sy, METAL_HI)

def panel(w, h, top_cap=0):
    """Panel batu-logam gelap. top_cap = ruang di atas untuk medali yang menonjol."""
    img = Image.new("RGBA", (w, h + top_cap), CLEAR)
    oy = top_cap
    # outline + border berlapis
    rect(img, 1, oy, w - 2, oy + h - 1, OUTLINE)
    rect(img, 0, oy + 1, w - 1, oy + h - 2, OUTLINE)
    rect(img, 2, oy + 2, w - 3, oy + h - 3, BORDER)
    rect(img, 3, oy + 3, w - 4, oy + h - 4, OUTLINE)
    rect(img, 4, oy + 4, w - 5, oy + h - 5, PANEL)
    # sedikit tekstur batu: titik-titik panel light, deterministik
    rnd = random.Random(7)
    for _ in range((w * h) // 60):
        x = rnd.randint(6, w - 7); y = rnd.randint(oy + 6, oy + h - 7)
        put(img, x, y, PANEL_LIGHT)
    # highlight sisi atas border, bayangan sisi bawah
    hline(img, 3, w - 4, oy + 2, BORDER_HI)
    hline(img, 4, w - 5, oy + 4, PANEL_LIGHT)
    hline(img, 4, w - 5, oy + h - 5, OUTLINE)
    # sudut
    corner_bracket(img, 1, oy + 1, 1, 1)
    corner_bracket(img, w - 2, oy + 1, -1, 1)
    corner_bracket(img, 1, oy + h - 2, 1, -1)
    corner_bracket(img, w - 2, oy + h - 2, -1, -1)
    # permata di tengah bawah
    diamond(img, w // 2, oy + h - 2, 3, BORDER_HI, OUTLINE)
    put(img, w // 2, oy + h - 2, METAL_HI)
    return img, oy

def medallion(img, cx, cy, r):
    """Medali belah ketupat di atas panel."""
    diamond(img, cx, cy, r + 2, OUTLINE, OUTLINE)
    diamond(img, cx, cy, r + 1, METAL, OUTLINE)
    diamond(img, cx, cy, r, PANEL, BORDER_HI)
    # sayap kecil
    for i in range(1, 7):
        put(img, cx - r - 2 - i, cy + r // 2 + i // 3, METAL if i < 6 else BORDER_HI)
        put(img, cx + r + 2 + i, cy + r // 2 + i // 3, METAL if i < 6 else BORDER_HI)

def pause_icon(img, cx, cy):
    for bx in (cx - 3, cx + 1):
        rect(img, bx - 1, cy - 5, bx + 2, cy + 5, OUTLINE)
        rect(img, bx, cy - 4, bx + 1, cy + 4, TEXT)
        rect(img, bx, cy + 2, bx + 1, cy + 4, TEXT_SEC)

def broken_heart(img, cx, cy):
    shape = [
        "..XXXX...XXXX..",
        ".XRRRRX.XRRRRX.",
        "XRHHRRRXRRRRRRX",
        "XRHRRRR/RRRRRRX",
        "XRRRRR/RRRRRRDX",
        "XRRRRRR\\RRRRRDX",
        ".XRRRR/RRRRRDX.",
        "..XRRR\\RRRRDX..",
        "...XRRR/RRDX...",
        "....XRR\\RDX....",
        ".....XR/DX.....",
        "......X.X......",
    ]
    pal = {"X": OUTLINE, "R": RED, "H": RED_HI, "D": RED_DARK, "/": OUTLINE, "\\": OUTLINE}
    ox = cx - len(shape[0]) // 2
    oy = cy - len(shape) // 2
    for y, row in enumerate(shape):
        for x, c in enumerate(row):
            if c in pal:
                put(img, ox + x, oy + y, pal[c])
    put(img, ox + 3, oy + 2, RED_SPEC)

# ---------------------------------------------------------------- tombol
def button(name, w, h, fill, fill_hi, edge, edge_hi):
    img = Image.new("RGBA", (w, h), CLEAR)
    # badan segi-enam pipih: ujung kiri-kanan runcing
    for y in range(h):
        inset = abs(y - (h - 1) / 2)
        inset = int(max(0, inset - (h / 2 - 4)))
        rect(img, inset, y, w - 1 - inset, y, OUTLINE)
    for y in range(1, h - 1):
        inset = abs(y - (h - 1) / 2)
        inset = int(max(0, inset - (h / 2 - 4))) + 1
        rect(img, inset, y, w - 1 - inset, y, edge)
    for y in range(2, h - 2):
        inset = abs(y - (h - 1) / 2)
        inset = int(max(0, inset - (h / 2 - 4))) + 2
        rect(img, inset, y, w - 1 - inset, y, fill)
    hline(img, 4, w - 5, 2, fill_hi)
    hline(img, 4, w - 5, 1, edge_hi)
    # permata kecil di kedua ujung (seperti referensi)
    diamond(img, 6, h // 2, 2, edge_hi, OUTLINE)
    diamond(img, w - 7, h // 2, 2, edge_hi, OUTLINE)
    save(img, name)

def key_badge(name, label):
    _, tw, th = text_mask(label)
    w = max(13, tw + 6)
    h = 13
    img = Image.new("RGBA", (w, h), CLEAR)
    rect(img, 1, 0, w - 2, h - 1, OUTLINE)
    rect(img, 0, 1, w - 1, h - 2, OUTLINE)
    rect(img, 1, 1, w - 2, h - 2, BORDER)
    rect(img, 2, 2, w - 3, h - 4, NAVY)
    hline(img, 2, w - 3, h - 3, OUTLINE)
    hline(img, 2, w - 3, 1, BORDER_HI)
    draw_text(img, label, (w - tw) // 2, 3, TEXT_SEC)
    save(img, name)

# ---------------------------------------------------------------- vignette
BAYER4 = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

def vignette(name, w=480, h=270, color="b3121b", max_a=200):
    """Vignette luka: merah tipis yang hanya menempel di tepi layar, gradien halus.

    Pengecualian sengaja dari larangan smooth gradient (GDD 11.2): ini efek layar,
    bukan aset dunia, dan diminta halus oleh pemilik project.
    Alpha dihitung dari jarak ke tepi terdekat (bentuk persegi, bukan elips), jadi
    tengah layar benar-benar bersih.
    """
    img = Image.new("RGBA", (w, h), CLEAR)
    col = hx(color)
    edge_x = w * 0.16   # lebar pudar kiri/kanan
    edge_y = h * 0.20   # lebar pudar atas/bawah
    for y in range(h):
        for x in range(w):
            dx = min(x, w - 1 - x)
            dy = min(y, h - 1 - y)
            ax = max(0.0, 1.0 - dx / edge_x)
            ay = max(0.0, 1.0 - dy / edge_y)
            ax = ax * ax * (3 - 2 * ax) * ax  # smoothstep dipertajam: tipis di dalam
            ay = ay * ay * (3 - 2 * ay) * ay
            a = 1.0 - (1.0 - ax) * (1.0 - ay)
            if a > 0:
                img.putpixel((x, y), (col[0], col[1], col[2], int(round(a * max_a))))
    save(img, name)

def main():
    os.makedirs(OUT, exist_ok=True)
    W = 240
    # Panel pause 240x162 (+12 medali)
    p, oy = panel(W, 162, top_cap=12)
    medallion(p, W // 2, oy + 1, 10)
    pause_icon(p, W // 2, oy + 1)
    save(p, "ui_panel_pause")

    # Panel game over 240x160 (+12 hati retak)
    g, oy = panel(W, 160, top_cap=12)
    medallion(g, W // 2, oy + 1, 10)
    broken_heart(g, W // 2, oy + 1)
    save(g, "ui_panel_gameover")

    divider_img = Image.new("RGBA", (176, 5), CLEAR)
    divider(divider_img, 0, 175, 2)
    save(divider_img, "ui_divider")

    gem = Image.new("RGBA", (7, 7), CLEAR)
    diamond(gem, 3, 3, 3, BORDER_HI, OUTLINE)
    diamond(gem, 3, 3, 1, TEXT_SEC, BORDER_HI)
    save(gem, "ui_gem")

    button("ui_button_normal", 156, 18, NAVY, NAVY_HI, BORDER, BORDER_HI)
    button("ui_button_selected", 156, 18, RED_DARK, RED, RED, RED_HI)
    button("ui_button_pressed", 156, 18, RED_DEEP, RED_DARK, RED_DARK, RED)

    # Judul: Alagard. Tombol & petunjuk: Romulus (keduanya Pix3M, CC BY)
    label("ui_txt_permainan_dijeda", "PERMAINAN DIJEDA", TEXT)
    label("ui_txt_game_over", "GAME OVER", TEXT, scale=2, shade=TEXT_SEC)
    label("ui_txt_kamu_telah_tumbang", "KAMU TELAH TUMBANG", RED_HI)
    white = hx("ffffff")
    label("ui_txt_lanjutkan", "LANJUTKAN", white, font="romulus")
    label("ui_txt_ulang_dari_awal", "ULANG DARI AWAL", white, font="romulus")
    label("ui_txt_menu_utama", "MENU UTAMA", white, font="romulus")
    label("ui_txt_coba_lagi", "COBA LAGI", white, font="romulus")
    label("ui_txt_keluar", "KELUAR", white, font="romulus")
    label("ui_txt_hint_esc", "Tekan ESC untuk kembali", TEXT_SEC, outline=None, shadow=None, font="romulus")

    # Angka counter Nyr Crystal di HUD (Romulus, ukuran asli)
    for d in "0123456789":
        label("ui_digit_" + d, d, hx("ffffff"), font="romulus")  # putih: diwarnai lewat Image.color

    vignette("ui_damage_vignette")
    # Kebalikan efek kena pukul: hijau terang saat Heart pulih.
    vignette("ui_heal_vignette", color="5fdc7a", max_a=190)

if __name__ == "__main__":
    main()
