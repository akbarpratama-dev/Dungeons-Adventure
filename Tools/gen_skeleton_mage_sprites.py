"""Sprite Skeleton Mage dari ilustrasi referensi pemilik project.

Sumber: 8 pose (Idle 2, Walk 3, Telegraph 2, Shoot 1) dengan latar putih dan
tubuh yang miring. Skrip ini:
 1. memisahkan tiap pose (flood fill latar + ambil komponen terbesar, jadi
    tongkat pose tetangga tidak ikut),
 2. MENEGAKKAN pose Idle & Walk: kemiringan diukur dari pusat tengkorak ke
    pusat jubah bawah, lalu diputar di resolusi tinggi sebelum dikecilkan,
 3. mengecilkan semua pose dengan skala yang SAMA (tinggi tubuh ±30 px),
    kaki di baris yang sama dan tengkorak di kolom yang sama,
 4. palet bersama + outline gelap 1 px,
 5. menambah frame: Idle bernapas (2 frame), Walk ke-4 (ayunan naik 1 px),
    dan Death 4 frame (terdorong, jatuh, terbaring).
Urutan frame (48x48, pivot di kaki):
 00-01 Idle | 02-05 Walk | 06 Telegraph awal | 07 Telegraph penuh (kristal menyala)
 08 Shoot | 09 Recovery | 10-13 Death
Jalankan: python3 Tools/gen_skeleton_mage_sprites.py <gambar referensi>
"""
import math
import os
import sys
from collections import deque
from PIL import Image

ROOT = os.path.join(os.path.dirname(__file__), "..")
OUT = os.path.join(ROOT, "Assets", "Sprites", "SkeletonMage", "spr_skeleton_mage.png")
F = 48
FEET_ROW = 41
BODY_H = 31
OUTLINE = (20, 12, 20, 255)
PALETTE_COLORS = 32

# Kotak kasar tiap pose di gambar sumber.
BOXES = {
    "idle0": (0, 0, 220, 228), "idle1": (272, 0, 480, 228),
    "walk0": (0, 232, 220, 470), "walk1": (285, 225, 505, 470), "walk2": (585, 205, 795, 430),
    "tele0": (15, 480, 240, 722), "tele1": (300, 455, 540, 710),
    "shoot": (25, 745, 380, 965),
}

def is_bg(p):
    # Latar putih + tepi abu-abu terang hasil kompresi JPG (pembaur outline & putih).
    # Tanpa ini, tepi abu-abu itu jadi bintik coklat/cyan di sekeliling sprite.
    mx, mn = max(p), min(p)
    return (mx > 222 and mn > 205) or (mn > 150 and mx - mn < 40)

def cut(src, box):
    c = src.crop(box).convert("RGB"); w, h = c.size; px = c.load()
    solid = [[not is_bg(px[x, y]) for x in range(w)] for y in range(h)]
    seen = [[False] * w for _ in range(h)]; best = []
    for y in range(h):
        for x in range(w):
            if solid[y][x] and not seen[y][x]:
                comp = []; q = deque([(x, y)]); seen[y][x] = True
                while q:
                    a, b = q.popleft(); comp.append((a, b))
                    for dx in (-1, 0, 1):
                        for dy in (-1, 0, 1):
                            na, nb = a + dx, b + dy
                            if 0 <= na < w and 0 <= nb < h and solid[nb][na] and not seen[nb][na]:
                                seen[nb][na] = True; q.append((na, nb))
                if len(comp) > len(best): best = comp
    out = Image.new("RGBA", (w, h)); op = out.load()
    for a, b in best: op[a, b] = px[a, b] + (255,)
    return out.crop(out.getbbox())

def is_skull(p):
    r, g, b, a = p
    return a > 0 and r > 150 and g > 130 and b > 95 and r - b < 90

def is_robe(p):
    r, g, b, a = p
    return a > 0 and b > r - 10 and b > g + 15 and max(r, g, b) > 40

def centroid(img, test, rows=None):
    px = img.load(); w, h = img.size
    ys = rows if rows is not None else range(h)
    pts = [(x, y) for y in ys for x in range(w) if test(px[x, y])]
    if not pts: return None
    return (sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts))

def upright(img):
    """Putar supaya garis tengkorak -> jubah bawah tegak lurus."""
    h = img.height
    skull = centroid(img, is_skull)
    robe = centroid(img, is_robe, range(int(h * 0.75), h))
    if not skull or not robe: return img
    angle = math.degrees(math.atan2(robe[0] - skull[0], robe[1] - skull[1]))
    pad = Image.new("RGBA", (img.width * 2, img.height * 2))
    pad.alpha_composite(img, (img.width // 2, img.height // 2))
    rot = pad.rotate(-angle, resample=Image.NEAREST, center=(img.width // 2 + robe[0], img.height // 2 + robe[1]))
    return rot.crop(rot.getbbox())

def anchors(img):
    """(x pusat tengkorak, y kaki terbawah di sekitar tubuh)."""
    px = img.load(); w, h = img.size
    sk = centroid(img, is_skull)
    cx = sk[0] if sk else w / 2
    span = w * 0.22
    feet = max(y for y in range(h) for x in range(max(0, int(cx - span)), min(w, int(cx + span))) if px[x, y][3] > 0)
    return cx, feet

def downscale(img, scale):
    nw, nh = max(1, round(img.width * scale)), max(1, round(img.height * scale))
    small = img.resize((nw, nh), Image.BOX); sp = small.load()
    for y in range(nh):
        for x in range(nw):
            r, g, b, a = sp[x, y]
            sp[x, y] = (r, g, b, 255 if a >= 150 else 0)
    return small

def place(img, scale):
    cx, feet = anchors(img)
    small = downscale(img, scale)
    canvas = Image.new("RGBA", (F, F), (0, 0, 0, 0))
    canvas.paste(small, (round(F / 2 - cx * scale), round(FEET_ROW - feet * scale)), small)
    return canvas

def clean(img, min_island=6):
    """Buang piksel lepas & tonjolan 1 px (sisa tepi JPG) dan pulau kecil."""
    px = img.load(); w, h = img.size
    def solid(x, y): return 0 <= x < w and 0 <= y < h and px[x, y][3] > 0
    for _ in range(2):
        drop = [(x, y) for y in range(h) for x in range(w) if solid(x, y)
                and sum(solid(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) <= 1]
        for q in drop: px[q] = (0, 0, 0, 0)
    seen = set()
    for y in range(h):
        for x in range(w):
            if solid(x, y) and (x, y) not in seen:
                comp = []; q = deque([(x, y)]); seen.add((x, y))
                while q:
                    a, b = q.popleft(); comp.append((a, b))
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        n = (a + dx, b + dy)
                        if solid(*n) and n not in seen: seen.add(n); q.append(n)
                if len(comp) < min_island:
                    for c in comp: px[c] = (0, 0, 0, 0)
    return img

def add_outline(img):
    """Outline gelap 1 px DI DALAM tepi siluet (tidak menebalkan), jadi tepi warna-warni hilang."""
    img = clean(img)
    px = img.load(); w, h = img.size
    solid = {(x, y) for y in range(h) for x in range(w) if px[x, y][3] > 0}
    edge = [(x, y) for (x, y) in solid
            if any((x + dx, y + dy) not in solid for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for q in edge: px[q] = OUTLINE
    return img

def shift(img, dx, dy):
    out = Image.new("RGBA", img.size, (0, 0, 0, 0)); out.paste(img, (dx, dy), img); return out

def breathe(img):
    """Tubuh bagian atas turun 1 px (jubah bawah tetap), kesan bernapas."""
    bb = img.getbbox(); split = bb[1] + (bb[3] - bb[1]) * 2 // 3
    top = img.crop((0, 0, F, split)); bottom = img.crop((0, split, F, F))
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.paste(bottom, (0, split), bottom); out.paste(top, (0, 1), top)
    return out

def rotsprite(img, angle, pivot):
    s = 8
    big = img.resize((img.width * s, img.height * s), Image.NEAREST)
    big = big.rotate(angle, resample=Image.NEAREST, center=(pivot[0] * s + s / 2, pivot[1] * s + s / 2))
    out = Image.new("RGBA", img.size, (0, 0, 0, 0)); bp = big.load(); op = out.load()
    for y in range(img.height):
        for x in range(img.width):
            op[x, y] = bp[x * s + s // 2, y * s + s // 2]
    return out

def crystal_point(img):
    """Pusat piksel cyan terang (kristal tongkat), untuk titik tembak & glow."""
    px = img.load(); pts = []
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a > 0 and g > 150 and b > 150 and r < 140:
                pts.append((x, y))
    if not pts: return None
    return (sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts))

def bolt():
    """Peluru sihir 10x10: inti putih-cyan, cincin cyan, tepi teal gelap (tanpa anti-aliasing)."""
    pal = {"o": (16, 52, 60, 255), "d": (31, 110, 118, 255), "c": (79, 200, 205, 255),
           "l": (160, 240, 236, 255), "w": (236, 255, 252, 255)}
    rows = [
        "...oooo...",
        "..oddddo..",
        ".odccccdo.",
        "odcclllcdo",
        "odcllwwcdo",
        "odcllwwcdo",
        "odccllccdo",
        ".odccccdo.",
        "..oddddo..",
        "...oooo...",
    ]
    img = Image.new("RGBA", (10, 10), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in pal: img.putpixel((x, y), pal[ch])
    return img

def main():
    src = Image.open(sys.argv[1]).convert("RGB")
    cuts = {k: cut(src, b) for k, b in BOXES.items()}
    for k in ("idle0", "idle1", "walk0", "walk1", "walk2"):
        cuts[k] = upright(cuts[k])
    a0 = anchors(cuts["idle1"])
    scale = BODY_H / (a0[1] - cuts["idle1"].getbbox()[1])

    base = place(cuts["idle1"], scale)
    frames = {
        "idle0": base, "idle1": breathe(base),
        "walk0": place(cuts["walk0"], scale), "walk1": place(cuts["walk1"], scale),
        "walk2": place(cuts["walk2"], scale),
        "tele0": place(cuts["tele0"], scale), "tele1": place(cuts["tele1"], scale),
        "shoot": place(cuts["shoot"], scale),
    }
    frames["walk3"] = shift(frames["walk1"], 0, -1)
    order = ["idle0", "idle1", "walk0", "walk1", "walk2", "walk3", "tele0", "tele1", "shoot", "tele0"]
    seq = [frames[k] for k in order]

    # Palet bersama + outline.
    strip = Image.new("RGBA", (F * len(seq), F))
    for i, fr in enumerate(seq): strip.alpha_composite(fr, (i * F, 0))
    alpha = strip.getchannel("A")
    q = strip.convert("RGB").quantize(colors=PALETTE_COLORS, method=Image.Quantize.MAXCOVERAGE).convert("RGB")
    q.putalpha(alpha)
    seq = [add_outline(q.crop((i * F, 0, (i + 1) * F, F))) for i in range(len(seq))]

    # Death: terdorong, jatuh 40 derajat, terbaring (+ pantulan). Kanvas lebar supaya tidak terpotong.
    wide = Image.new("RGBA", (F * 2, F), (0, 0, 0, 0)); wide.alpha_composite(seq[0], (F // 2, 0))
    bb = wide.getbbox(); feet = ((bb[0] + bb[2]) // 2, FEET_ROW)
    def floor(img, extra=0):
        b = img.getbbox(); out = Image.new("RGBA", img.size, (0, 0, 0, 0))
        out.alpha_composite(img, (0, FEET_ROW + 1 - b[3] + extra)); return out
    def frame_at(img, center=False):
        if center:
            b = img.getbbox(); left = (b[0] + b[2]) // 2 - F // 2
        else:
            left = F // 2
        return img.crop((left, 0, left + F, F))
    recoil = wide.transform(wide.size, Image.AFFINE, (1, 0, 1, 0, 1, 0), resample=Image.NEAREST)
    fall = floor(rotsprite(wide, 40, feet)); lying = rotsprite(wide, 90, feet)
    seq += [frame_at(recoil), frame_at(fall), frame_at(floor(lying, -1), True), frame_at(floor(lying), True)]

    sheet = Image.new("RGBA", (F * len(seq), F), (0, 0, 0, 0))
    for i, fr in enumerate(seq): sheet.alpha_composite(fr, (i * F, 0))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    sheet.save(OUT)
    # Titik kristal (dalam unit, relatif ke kaki/pivot, menghadap kanan) untuk prefab.
    for name, idx in (("telegraph", 7), ("shoot", 8)):
        p = crystal_point(seq[idx])
        if p:
            print(f"{name} crystal offset: x={(p[0] - F / 2) / 16:.2f} y={(FEET_ROW - p[1]) / 16:.2f}")
    print("wrote", OUT, sheet.size, "scale", round(scale, 4))
    bolt().save(os.path.join(os.path.dirname(OUT), "fx_mage_bolt.png"))
    print("wrote fx_mage_bolt.png")

if __name__ == "__main__":
    main()
