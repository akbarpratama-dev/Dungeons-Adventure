"""Tekstur vignette layar (pengganti efek Vignette post-processing URP).

Meniru rumus shader Vignette URP dengan rounded = false:
    dist = |uv - 0.5| * (intensity * 3)
    v    = saturate(1 - dot(dist, dist)) ^ (smoothness * 5)
    warna akhir = warna * v
Dipasang sebagai Image hitam ber-alpha (1 - v) yang direntangkan ke seluruh layar, di bawah HUD.
Hasilnya sama, tapi kamera tidak perlu pass post-processing penuh setiap frame.

Nilai diambil dari Global Volume Profile: intensity 0.429, smoothness 0.531.
Jalankan: python3 Tools/gen_world_vignette.py
"""
import os
from PIL import Image

INTENSITY = 0.429
SMOOTHNESS = 0.531
SIZE = 256
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Sprites", "UI", "ui_world_vignette.png")


def main():
    k = INTENSITY * 3.0
    p = SMOOTHNESS * 5.0
    im = Image.new("RGBA", (SIZE, SIZE))
    px = im.load()
    for y in range(SIZE):
        for x in range(SIZE):
            u = (x + 0.5) / SIZE - 0.5
            v = (y + 0.5) / SIZE - 0.5
            d = (u * k) ** 2 + (v * k) ** 2
            f = max(0.0, min(1.0, 1.0 - d)) ** p
            px[x, y] = (0, 0, 0, int(round((1.0 - f) * 255)))
    im.save(OUT)
    print("ok", OUT)


if __name__ == "__main__":
    main()
