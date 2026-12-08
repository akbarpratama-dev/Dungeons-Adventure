"""Sprite Goblin Swordsman dari ilustrasi referensi pemilik project.

Sumber: satu gambar 3 baris (Idle 2, Walk 4, Attack 4) dengan latar putih dan
skala besar (bukan grid pixel asli). Skrip ini:
 1. memisahkan tiap frame dari latar putih (flood fill dari tepi, jadi kilau
    putih di pedang/mata tidak ikut terhapus),
 2. mengecilkan semua frame dengan faktor yang SAMA (tinggi badan ±29 px,
    lebih pendek dari Arka), lalu menyelaraskan kaki di baris yang sama dan
    kepala di kolom yang sama supaya animasi tidak goyang,
 3. membatasi palet bersama (warna konsisten di semua frame),
 4. memberi outline gelap 1 px (GDD 11.1),
 5. membuat frame Death (4 frame) dengan memutar frame Idle (RotSprite).
Hasil: Assets/Sprites/Goblin/spr_goblin_swordsman.png, frame 48x48.
Jalankan: python3 Tools/gen_goblin_sprites.py <gambar referensi>
"""
import os
import sys
from collections import deque
from PIL import Image

ROOT = os.path.join(os.path.dirname(__file__), "..")
OUT = os.path.join(ROOT, "Assets", "Sprites", "Goblin", "spr_goblin_swordsman.png")
F = 48           # ukuran frame
FEET_ROW = 40    # baris kaki (dari atas) di setiap frame
BODY_H = 29      # tinggi badan idle setelah dikecilkan
OUTLINE = (20, 12, 20, 255)
PALETTE_COLORS = 32

# Kotak kasar tiap frame di gambar sumber (x0, y0, x1, y1), urut: idle0-1, walk0-3, attack0-3.
BOXES = [
    (60, 30, 320, 345), (425, 30, 680, 345),
    (60, 400, 320, 705), (425, 400, 680, 705), (800, 400, 1045, 705), (1160, 400, 1405, 705),
    (5, 725, 330, 1065), (400, 725, 680, 1065), (780, 725, 1065, 1065), (1155, 725, 1405, 1065),
]

def is_bg(p):
    return p[0] > 222 and p[1] > 222 and p[2] > 222

def cut(src, box):
    im = src.crop(box).convert("RGB")
    w, h = im.size
    px = im.load()
    bg = [[False] * w for _ in range(h)]
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if is_bg(px[x, y]) and not bg[y][x]:
                bg[y][x] = True; q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if is_bg(px[x, y]) and not bg[y][x]:
                bg[y][x] = True; q.append((x, y))
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < w and 0 <= ny < h and not bg[ny][nx] and is_bg(px[nx, ny]):
                bg[ny][nx] = True; q.append((nx, ny))
    out = Image.new("RGBA", (w, h))
    op = out.load()
    for y in range(h):
        for x in range(w):
            r, g, b = px[x, y]
            op[x, y] = (r, g, b, 0 if bg[y][x] else 255)
    return out.crop(out.getbbox())

def is_green(p):
    r, g, b, a = p
    # Kulit goblin di sumber berwarna zaitun: hijau ≈ merah, biru sangat rendah.
    return a > 0 and g > 60 and g >= r - 5 and g > b + 50

def anchors(img):
    """(x tengah kepala, y kaki terbawah non-pedang)."""
    px = img.load(); w, h = img.size
    # Median kolom piksel kepala (25% teratas, tanpa pedang): stabil walau lengan/pedang terayun.
    top = [y for y in range(h) if any(px[x, y][3] > 0 and is_green(px[x, y]) for x in range(w))]
    head_rows = range(top[0], top[0] + int(h * 0.25)) if top else range(h)
    gx = sorted(x for y in head_rows for x in range(w) if is_green(px[x, y]))
    cx = gx[len(gx) // 2] if gx else w / 2
    def grayish(p):
        r, g, b, a = p
        return a > 0 and abs(r - g) < 18 and abs(g - b) < 22 and r > 110
    feet = max(y for y in range(h) for x in range(w) if px[x, y][3] > 0 and not grayish(px[x, y]))
    return cx, feet

def downscale(img, scale):
    w, h = img.size
    nw, nh = max(1, round(w * scale)), max(1, round(h * scale))
    # premultiplied box filter
    rgb = Image.new("RGBA", img.size)
    rgb.paste(img)
    small = rgb.resize((nw, nh), Image.BOX)
    sp = small.load()
    for y in range(nh):
        for x in range(nw):
            r, g, b, a = sp[x, y]
            sp[x, y] = (r, g, b, 255 if a >= 115 else 0)
    return small

def add_outline(img):
    px = img.load(); w, h = img.size
    solid = {(x, y) for y in range(h) for x in range(w) if px[x, y][3] > 0}
    for (x, y) in list(solid):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = (x + dx, y + dy)
            if q not in solid and 0 <= q[0] < w and 0 <= q[1] < h:
                px[q] = OUTLINE
    return img

def rotsprite(img, angle, pivot):
    s = 8
    big = img.resize((img.width * s, img.height * s), Image.NEAREST)
    big = big.rotate(angle, resample=Image.NEAREST, center=(pivot[0] * s + s / 2, pivot[1] * s + s / 2))
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    bp = big.load(); op = out.load()
    for y in range(img.height):
        for x in range(img.width):
            op[x, y] = bp[x * s + s // 2, y * s + s // 2]
    return out

def main():
    src = Image.open(sys.argv[1]).convert("RGB")
    cuts = [cut(src, b) for b in BOXES]
    idle_h = cuts[0].height
    scale = BODY_H / idle_h

    frames = []
    for img in cuts:
        cx, feet = anchors(img)
        small = downscale(img, scale)
        canvas = Image.new("RGBA", (F, F), (0, 0, 0, 0))
        ox = round(F / 2 - cx * scale)
        oy = round(FEET_ROW - feet * scale)
        canvas.alpha_composite(small, (ox, oy)) if ox >= 0 and oy >= 0 else canvas.paste(small, (ox, oy), small)
        frames.append(canvas)

    # Palet bersama untuk semua frame.
    strip = Image.new("RGBA", (F * len(frames), F))
    for i, fr in enumerate(frames):
        strip.alpha_composite(fr, (i * F, 0))
    alpha = strip.getchannel("A")
    q = strip.convert("RGB").quantize(colors=PALETTE_COLORS, method=Image.Quantize.MAXCOVERAGE).convert("RGB")
    q.putalpha(alpha)
    frames = [add_outline(q.crop((i * F, 0, (i + 1) * F, F))) for i in range(len(frames))]

    # Death: terdorong, jatuh 40 derajat, terbaring 90 derajat (+ pantulan).
    # Diputar di kanvas lebar supaya tidak terpotong, lalu dipotong kembali ke 48x48.
    WW = F * 2
    wide = Image.new("RGBA", (WW, F), (0, 0, 0, 0))
    wide.alpha_composite(frames[0], (F // 2, 0))
    bb = wide.getbbox()
    feet = ((bb[0] + bb[2]) // 2, FEET_ROW)
    def floor(img, extra=0):
        b = img.getbbox()
        out = Image.new("RGBA", img.size, (0, 0, 0, 0))
        out.alpha_composite(img, (0, FEET_ROW + 1 - b[3] + extra))
        return out
    def frame_at(img, center_body=False):
        if center_body:
            b = img.getbbox()
            left = (b[0] + b[2]) // 2 - F // 2
        else:
            left = F // 2
        return img.crop((left, 0, left + F, F))
    recoil = wide.transform(wide.size, Image.AFFINE, (1, 0, 1, 0, 1, 0), resample=Image.NEAREST)
    fall = floor(rotsprite(wide, 40, feet))
    lying = rotsprite(wide, 90, feet)
    death = [frame_at(recoil), frame_at(fall), frame_at(floor(lying, -1), True), frame_at(floor(lying), True)]

    all_frames = frames + death
    sheet = Image.new("RGBA", (F * len(all_frames), F), (0, 0, 0, 0))
    for i, fr in enumerate(all_frames):
        sheet.alpha_composite(fr, (i * F, 0))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    sheet.save(OUT)
    print("wrote", OUT, sheet.size, "scale", round(scale, 4))

if __name__ == "__main__":
    main()
