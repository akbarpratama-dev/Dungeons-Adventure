"""Prop interior dungeon dari sheet 'Assets/Sprites/Obstacle and Other/asset 1.png'.

Sheet digambar ±3x skala pixel game. Tiap prop dideteksi sebagai komponen alfa,
dipotong, dikecilkan 1/3 (box filter, premultiplied), alfa di-threshold, palet
dibatasi, piksel lepas dibersihkan, dan tepi dibuat outline gelap 1 px (di dalam
siluet). Hasil: Assets/Sprites/Props/prop_<nama>.png (PPU 16, Point).
Jalankan: python3 Tools/gen_dungeon_props.py
"""
import os
from collections import deque
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.join(os.path.dirname(__file__), "..")
SHEET = os.path.join(ROOT, "Assets", "Sprites", "Obstacle and Other", "asset 1.png")
OUT = os.path.join(ROOT, "Assets", "Sprites", "Props")
SCALE = 1 / 3
OUTLINE = (20, 12, 20, 255)

# indeks komponen (urutan baris lalu kolom, lihat Tools: deteksi di main) -> nama
PICK = {
    34: "gargoyle_statue", 35: "pillar_a", 36: "pillar_b", 38: "pillar_c",
    39: "standing_torch", 46: "green_brazier", 49: "wall_candelabra", 54: "banner_red",
    118: "banner_red_long", 108: "banner_blue_long", 97: "banner_purple",
    56: "long_table_candles", 57: "bench", 58: "small_table_candle", 59: "table_bowls", 60: "alchemy_table",
    65: "stool", 61: "bookshelf_books", 62: "shelf_potions", 63: "cabinet", 66: "dresser_a", 64: "dresser_b",
    67: "crate_a", 68: "crate_open", 69: "crate_b", 70: "crate_c", 71: "crate_broken",
    72: "barrel_a", 73: "barrel_b", 74: "barrel_small", 84: "barrel_c", 85: "barrel_broken", 86: "barrel_open",
    76: "wall_torch", 78: "lantern", 82: "wall_shield", 83: "urn", 79: "notice_board",
    89: "chest_deco_a", 91: "chest_deco_b", 93: "map_chest", 94: "stone_basin", 95: "trophy_head",
    96: "potion_stand", 98: "hanging_lantern", 100: "candles",
    109: "rocks_a", 101: "rocks_b", 110: "rocks_c", 111: "rock_big", 112: "rocks_mossy",
    102: "bush", 103: "plant_a", 113: "plant_b", 104: "plant_c", 105: "rocks_small", 106: "basin",
    107: "clay_pot", 114: "log", 115: "candle_small", 116: "jar", 117: "bottle",
    119: "skull_bones", 120: "crossed_bones", 121: "rocks_d", 122: "rocks_e", 123: "skull",
    124: "skeleton_remains", 125: "plant_d", 126: "plant_e", 129: "lectern_map", 130: "chest_small",
    25: "stone_arch", 131: "rug_round", 132: "rug_diamond", 22: "rug_rune", 23: "rug_red", 24: "trapdoor",
}

def components(img):
    a = np.array(img)[:, :, 3] > 20
    lab, _ = ndimage.label(ndimage.binary_dilation(a, iterations=4))
    boxes = [(s[1].start, s[0].start, s[1].stop, s[0].stop) for s in ndimage.find_objects(lab)
             if (s[1].stop - s[1].start) * (s[0].stop - s[0].start) > 150]
    boxes.sort(key=lambda b: (b[1] // 60, b[0]))
    return boxes

def downscale(img):
    nw, nh = max(1, round(img.width * SCALE)), max(1, round(img.height * SCALE))
    arr = np.array(img).astype(np.float32)
    a = arr[:, :, 3:4] / 255.0
    pre = Image.fromarray(np.concatenate([arr[:, :, :3] * a, arr[:, :, 3:4]], axis=2).astype(np.uint8))
    small = np.array(pre.resize((nw, nh), Image.BOX)).astype(np.float32)
    alpha = small[:, :, 3:4]
    rgb = np.where(alpha > 0, small[:, :, :3] * 255.0 / np.maximum(alpha, 1), 0)
    out = np.concatenate([np.clip(rgb, 0, 255), np.where(alpha >= 128, 255, 0)], axis=2).astype(np.uint8)
    return Image.fromarray(out)

def clean(img, min_island=4):
    px = img.load(); w, h = img.size
    solid = lambda x, y: 0 <= x < w and 0 <= y < h and px[x, y][3] > 0
    drop = [(x, y) for y in range(h) for x in range(w) if solid(x, y)
            and sum(solid(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) == 0]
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

def outline_inside(img):
    px = img.load(); w, h = img.size
    solid = {(x, y) for y in range(h) for x in range(w) if px[x, y][3] > 0}
    for (x, y) in solid:
        if any((x + dx, y + dy) not in solid for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            r, g, b, a = px[x, y]
            # Gelapkan tepi (bukan hitam pekat) supaya glow api/lilin tetap hidup.
            if r + g + b > 200:
                px[x, y] = (r // 3, g // 3, b // 3, 255)
            else:
                px[x, y] = OUTLINE
    return img

def quantize(img, colors=24):
    alpha = img.getchannel("A")
    q = img.convert("RGB").quantize(colors=colors, method=Image.Quantize.MAXCOVERAGE).convert("RGB")
    q.putalpha(alpha)
    return q

def main():
    sheet = Image.open(SHEET).convert("RGBA")
    boxes = components(sheet)
    os.makedirs(OUT, exist_ok=True)
    for idx, name in PICK.items():
        if idx >= len(boxes): print("skip", idx, name); continue
        x0, y0, x1, y1 = boxes[idx]
        crop = sheet.crop((x0, y0, x1, y1))
        crop = crop.crop(crop.getbbox())
        if name == "gargoyle_statue":  # komponen ini menempel dengan pilar di kanannya
            crop = crop.crop((0, 0, int(crop.width * 0.66), crop.height))
            crop = crop.crop(crop.getbbox())
        img = outline_inside(clean(quantize(downscale(crop))))
        img = img.crop(img.getbbox())
        img.save(os.path.join(OUT, f"prop_{name}.png"))
    print("wrote", len(PICK), "props to", OUT)

if __name__ == "__main__":
    main()
