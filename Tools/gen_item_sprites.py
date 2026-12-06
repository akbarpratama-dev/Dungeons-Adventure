"""Sprite item: Nyr Crystal (dari ilustrasi pemilik project), bayangan pickup.

Sumber kristal adalah gambar besar dengan latar kotak-kotak yang ikut tergambar
(bukan transparan). Skrip ini memisahkan kristal dari latar, lalu mengecilkannya
ke grid 16x16 (GDD 11.3: small item) dengan warna mayoritas per blok,
membatasi palet, dan memberi outline gelap 1 px.

Jalankan: python3 Tools/gen_item_sprites.py <path gambar kristal>
"""
import os
import sys
from collections import Counter
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Sprites", "Items")
OUTLINE = (20, 12, 20, 255)  # sama dengan outline HUD (#140c14)

def is_crystal(p):
    r, g, b = p[:3]
    return (max(p[:3]) - min(p[:3])) > 40 or max(p[:3]) < 90

def crystal(src, size=16, body_h=14):
    im = Image.open(src).convert("RGB")
    W, H = im.size
    px = im.load()
    xs, ys = [], []
    for y in range(0, H, 2):
        for x in range(0, W, 2):
            if is_crystal(px[x, y]):
                xs.append(x); ys.append(y)
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    bw, bh = x1 - x0 + 1, y1 - y0 + 1
    th = body_h
    tw = max(1, round(bw / bh * th))
    cell_w, cell_h = bw / tw, bh / th

    # Isi (tanpa outline): warna mayoritas dari piksel berwarna (bukan outline gelap).
    grid = {}
    for gy in range(th):
        for gx in range(tw):
            cols, inside, total = [], 0, 0
            for sy in range(int(y0 + gy * cell_h), int(y0 + (gy + 1) * cell_h)):
                for sx in range(int(x0 + gx * cell_w), int(x0 + (gx + 1) * cell_w)):
                    total += 1
                    p = px[sx, sy]
                    if is_crystal(p):
                        inside += 1
                        if max(p) >= 90:
                            cols.append((p[0] // 24 * 24, p[1] // 24 * 24, p[2] // 24 * 24))
            if inside > total * 0.5 and cols:
                c = Counter(cols).most_common(1)[0][0]
                grid[(gx, gy)] = c

    # Tutup lubang di dalam bentuk (sel kosong yang dikelilingi isi kiri-kanan).
    for gy in range(th):
        row = [gx for gx in range(tw) if (gx, gy) in grid]
        if row:
            for gx in range(min(row), max(row) + 1):
                if (gx, gy) not in grid:
                    grid[(gx, gy)] = grid.get((gx - 1, gy)) or grid.get((gx + 1, gy)) or grid[(row[0], gy)]

    # Batasi palet ke 6 warna supaya rapi.
    pal_img = Image.new("RGB", (len(grid), 1))
    keys = list(grid.keys())
    for i, k in enumerate(keys):
        pal_img.putpixel((i, 0), grid[k])
    q = pal_img.quantize(colors=5, method=Image.Quantize.MEDIANCUT).convert("RGB")
    for i, k in enumerate(keys):
        grid[k] = q.getpixel((i, 0))

    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ox = (size - tw) // 2
    oy = (size - th) // 2
    for (gx, gy), c in grid.items():
        img.putpixel((ox + gx, oy + gy), c + (255,))
    # Outline 1 px di sekeliling isi.
    filled = {(ox + gx, oy + gy) for (gx, gy) in grid}
    for (x, y) in list(filled):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q2 = (x + dx, y + dy)
            if q2 not in filled and 0 <= q2[0] < size and 0 <= q2[1] < size:
                img.putpixel(q2, OUTLINE)
    return img

def shadow(w=12, h=5):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    cx, cy = (w - 1) / 2, (h - 1) / 2
    for y in range(h):
        for x in range(w):
            if ((x - cx) / (w / 2)) ** 2 + ((y - cy) / (h / 2)) ** 2 <= 1.0:
                img.putpixel((x, y), (20, 12, 20, 255))
    return img

def glow(size=32):
    """Halo lembut putih (diwarnai lewat SpriteRenderer.color). Diimpor Bilinear."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            d = (((x - c) ** 2 + (y - c) ** 2) ** 0.5) / (size / 2)
            if d < 1:
                a = (1 - d) ** 2
                img.putpixel((x, y), (255, 255, 255, int(a * 255)))
    return img

def spark():
    """Percikan 2x2 px putih untuk efek collect."""
    return Image.new("RGBA", (2, 2), (255, 255, 255, 255))

def main():
    os.makedirs(OUT, exist_ok=True)
    src = sys.argv[1]
    c = crystal(src)
    c.save(os.path.join(OUT, "item_nyr_crystal.png"))
    shadow().save(os.path.join(OUT, "item_shadow.png"))
    glow().save(os.path.join(OUT, "fx_glow.png"))
    spark().save(os.path.join(OUT, "fx_spark.png"))
    print("wrote item_nyr_crystal.png, item_shadow.png")

if __name__ == "__main__":
    main()
