"""Varian warna Nyr Crystal dari item_nyr_crystal.png (cyan):
 - item_nyr_crystal_green.png  (drop Slime, 1 poin)
Kristal "biru" (drop Goblin Swordsman & Skeleton Mage, 3 poin) memakai item_nyr_crystal.png (cyan) apa adanya.
Hue digeser, kecerahan & outline gelap dipertahankan (bentuk pixel identik).
Jalankan: python3 Tools/gen_crystal_variants.py
"""
import colorsys
import os
from PIL import Image

DIR = os.path.join(os.path.dirname(__file__), "..", "Assets", "Sprites", "Items")
SRC = os.path.join(DIR, "item_nyr_crystal.png")

def recolor(hue_deg, sat_mul, name):
    img = Image.open(SRC).convert("RGBA")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s < 0.25 or v < 0.2:  # outline gelap & kilau putih tetap
                continue
            nr, ng, nb = colorsys.hsv_to_rgb(hue_deg / 360, min(1, s * sat_mul), v)
            px[x, y] = (round(nr * 255), round(ng * 255), round(nb * 255), a)
    img.save(os.path.join(DIR, name))
    print("wrote", name)

if __name__ == "__main__":
    recolor(128, 0.95, "item_nyr_crystal_green.png")
