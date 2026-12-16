"""Sprite Laras yang bisa dimainkan, dibangun di atas rangka animasi Arka.

Sumber rangka: frame yang dipakai Animations/Player/Idle.anim dan Running.anim.
Hasil (Assets/Sprites/Laras/Playable/):
  spr_laras_player.png  7 frame 48x64 dalam satu baris: idle 0-1, jalan 2-6
Tangan depan sengaja tidak ada; kepalannya ikut di sprite busur, sama seperti pedang Arka.
Jalankan dari akar proyek: python3 Tools/gen_laras_player.py  (butuh Pillow, numpy)
"""
import re
import sys

import numpy as np
from PIL import Image

ARKA = "Assets/Sprites/Player/Side Animations/"
OUT = sys.argv[1] if len(sys.argv) > 1 else "Assets/Sprites/Laras/Playable/"
W, H, PAD = 48, 64, 8
INK = (26, 17, 22)


def arka_frames(anim, png):
    meta = open(ARKA + png + ".meta").read()
    rects = {int(m[5]): tuple(map(int, m[1:5])) for m in re.findall(
        r"name: (.+?)\n\s+rect:\n\s+serializedVersion: \d+\n\s+x: (\d+)\n\s+y: (\d+)\n\s+width: (\d+)\n\s+height: (\d+).*?internalID: (-?\d+)",
        meta, re.S) for m in [(m[0], m[1], m[2], m[3], m[4], m[5])]}
    im = Image.open(ARKA + png).convert("RGBA")
    out = []
    for i in re.findall(r"value: \{fileID: (-?\d+)", open(f"Assets/Animations/Player/{anim}.anim").read()):
        x, y, w, h = rects[int(i)]
        out.append(np.asarray(im.crop((x, im.height - y - h, x + w, im.height - y))).copy())
    return out


def ramp(colors, t):
    c = np.array(colors, float)
    p = np.clip(t, 0, 1) * (len(c) - 1)
    i = np.minimum(p.astype(int), len(c) - 2)
    f = (p - i)[..., None]
    return c[i] * (1 - f) + c[i + 1] * f


HAIR = [(38, 16, 16), (92, 34, 24), (139, 56, 32), (184, 88, 44), (214, 122, 62)]
GREEN = [(24, 28, 14), (58, 68, 28), (95, 110, 40), (133, 148, 58), (164, 176, 84)]
LEATHER = [(30, 16, 16), (68, 34, 28), (106, 56, 36), (146, 84, 48), (180, 114, 66)]


def recolor(a):
    rgb = a[..., :3].astype(float)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    lum = rgb.mean(-1)
    on = a[..., 3] > 40
    yy = np.arange(a.shape[0])[:, None] * np.ones(a.shape[1], int)
    skin = on & (r > 140) & (g > 80) & (r > b * 1.25)
    scarf = on & ~skin & (yy >= 25) & (yy <= 37) & (r > g * 1.55) & (b > g * .85) & (r > 45)
    navy = on & ~skin & (b > r * 1.02) & (yy > 26)
    hair = on & ~skin & ~scarf & ~navy & (yy < 32) & (lum > 22) & (r >= b)
    for mask, colors, lo, hi in ((hair, HAIR, 15, 105), (scarf, GREEN, 15, 100), (navy, LEATHER, 10, 90)):
        rgb[mask] = ramp(colors, (lum[mask] - lo) / (hi - lo))
    a[..., :3] = rgb.round()
    return a


def paint(art, rows, x0, y0, colors, behind=False):
    """rows: gambar ASCII; huruf = indeks warna di colors, '.' = kosong."""
    for dy, row in enumerate(rows):
        for dx, ch in enumerate(row):
            if ch == ".":
                continue
            y, x = y0 + dy, x0 + dx
            if 0 <= y < art.shape[0] and 0 <= x < art.shape[1] and not (behind and art[y, x, 3] > 120):
                art[y, x] = (*colors[ch], 255)


C = {"k": INK, "1": HAIR[1], "2": HAIR[2], "3": HAIR[3], "4": HAIR[4], "w": (238, 226, 208), "v": (186, 166, 150),
     "a": GREEN[1], "b": GREEN[2], "c": GREEN[3], "d": LEATHER[1], "e": LEATHER[2], "f": LEATHER[3],
     "s": (232, 164, 120)}

TAILS = [
    ["....kkkkk.", "..kk34443w", ".k3444332w", "k34433221w", "k3433221k.", "k433221k..", "k33221k...", "k3321k....",
     "k3221k....", "k3321k....", ".k321k....", ".k221k....", "..k21k....", "...kk....."],
    ["....kkkkk.", ".kkk34443w", "k33444332w", "k44433221w", "k3433221k.", "k33221k...", "k3321k....", "k3221k....",
     "k321k.....", ".k321k....", ".k21k.....", "..k1k.....", "...k......"],
    ["...kkkkkk.", "kkk334443w", "k34444332w", "k44433221w", "k333221kk.", "k3221k....", "k321k.....", "k3221k....",
     ".k321k....", "..k21k....", "...kk....."],
]
CAPES = [
    ["....kbb", "...kcbb", "...kcbb", "..kcbba", "..kcbba", "..kbbaa", ".kcbbaa", ".kcbaak", ".kbbak.", ".kbaak.", ".kaak..", "..kk..."],
    [".....kbb", "....kcbb", "...kccbb", "..kccbba", "..kcbbaa", ".kccbbaa", ".kcbbaak", "kccbaak.", "kbbaak..", "kaakk...", ".kk....."],
    ["......kbb", "....kkcbb", "...kcccbb", "..kccbbba", ".kccbbbaa", "kccbbbaak", "kbbbaakk.", "kaaakk...", ".kkk....."],
]
QUIVER = [".w.w.w.", ".wwwwv.", ".vwvwv.", "..dvd..", "kfffek.", "kfeeek.", "kfeedk.", ".kfeedk", ".kfeddk", ".kfeddk", "..kedk.", "...kk.."]


def skirt(f, walking):
    """Rok pendek hijau di pinggul."""
    y0 = 42 if walking else 40
    part = f[y0:y0 + 4, 9:23]
    rgb = part[..., :3].astype(float)
    lum = rgb.mean(-1)
    cloth = (part[..., 3] > 120) & (lum > 30) & (lum < 120) & (rgb[..., 0] > rgb[..., 1] * 1.15)
    rgb[cloth] = ramp(GREEN, (lum[cloth] - 15) / 85)
    part[..., :3] = rgb.round()


def build(src, i, walking):
    art = np.zeros((H, W, 4), np.uint8)
    dy = -3 if walking else 0
    f = src.copy()
    # buang tangan depan (kepalannya ikut di sprite busur), lalu tutup sisinya dengan garis tepi
    top, bottom, edge = (31, 43, 22) if walking else (36, 44, 21)
    f[top:bottom, edge:] = 0
    for y in range(top, bottom):
        xs = np.where(f[y, :edge, 3] > 120)[0]
        if len(xs):
            f[y, xs.max()] = (*INK, 255)
    f = recolor(f)
    skirt(f, walking)
    ys = slice(max(dy, 0), f.shape[0] + dy)
    art[ys, PAD:PAD + 32] = f[max(-dy, 0):, :][:H - max(dy, 0)]
    head = 12 + dy
    k = [0, 1, 2, 1, 0][i] if walking else i
    paint(art, QUIVER, PAD + 3, head + 14, C, behind=True)
    paint(art, CAPES[k], PAD + 10 - len(CAPES[k][0]), head + 24, C, behind=True)
    t = TAILS[k]
    paint(art, t, PAD + 1, head + 1, C)
    # helai rambut di sisi wajah
    paint(art, ["21", "21", "21", ".2", ".1"], PAD + 11, head + 13, C)
    return art


if __name__ == "__main__":
    idle = arka_frames("Idle", "Idle1.png")
    walk = arka_frames("Running", "yakin ni.png")
    frames = [build(f, i, False) for i, f in enumerate(idle)] + [build(f, i, True) for i, f in enumerate(walk)]
    Image.fromarray(np.concatenate(frames, 1)).save(OUT + "spr_laras_player.png")
    print("ok", len(frames))
