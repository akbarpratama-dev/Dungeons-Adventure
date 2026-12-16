"""Ubah potret perkenalan prolog menjadi piksel besar seperti scene prolog lainnya.

Sumber: ArtSource/Prologue/IntroCast_original/PRO_025_{Arka,Bima,Laras}.png
Hasil : Assets/Resources/Prologue/PRO_025_*.png, ukuran kanvas dan posisi karakter tetap.
Jalankan dari akar proyek: python3 Tools/gen_prologue_cast.py  (numpy >= 2.3.3 di Python 3.14)
"""
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.cluster.vq import kmeans2
from scipy.spatial import cKDTree

SOURCE = "ArtSource/Prologue/IntroCast_original/"
SCENES = "Assets/Resources/Prologue/"
NAMES = ("Laras", "Arka", "Bima")
CELL = 7                  # piksel sumber per piksel baru; kepala jadi setinggi ~40 piksel seperti PRO_06
COLORS = 30
INK = np.array([9, 10, 24])
PAPER = (255, 244, 224)     # garis guntingan di luar siluet

# Mata dan mulut terlalu kecil untuk diringkas otomatis, jadi digambar tangan per piksel.
# (kolom awal, baris, isi); titik = biarkan.
TINT = {"K": (9, 10, 24), "B": (84, 40, 34), "W": (251, 236, 224), "G": (201, 174, 178),
        "S": (251, 174, 122), "D": (216, 112, 72), "R": (166, 74, 48)}
FACES = {
    "Laras": [(41, 34, "KKKKDD"), (38, 35, "KKKKKDDDD"), (38, 36, "KKKKKKKKKS"), (30, 37, "WKKS"), (39, 37, "SKKKGGGK"),
              (30, 38, "WKKW"), (39, 38, "WKBKWWWS"), (30, 39, "KKBW"), (39, 39, "WKBBWWWS"),
              (30, 40, "SBBS"), (39, 40, "SSBBWWSS"), (36, 45, "SSSS"), (36, 46, "SRRRS")],
    "Arka": [(30, 34, "DDD"), (49, 34, "SDD"), (31, 36, "KGGKKKGK"), (44, 36, "KGKKKGGK"),
             (31, 37, "SWWKBKWS"), (44, 37, "SWKBKWWS"), (31, 38, "SWWKBBWS"), (44, 38, "SWBBKWWS"),
             (31, 39, "SSWBBBSS"), (44, 39, "SSBBBWSS"), (39, 45, "RRRRR")],
    "Bima": [(42, 30, "SDDDS"), (42, 31, "KKKKKKKKKK"), (42, 32, "SKKGGKKKKKKS"), (43, 33, "SKWWWKKWS"), (43, 34, "SSWWWKBWS"),
             (43, 35, "SSSWWBBWS"), (43, 36, "SSSSSBBSS"),
             (55, 31, "KKKK"), (55, 32, "KKKG"), (54, 33, "DWKKW"), (54, 34, "DWKKW"), (54, 35, "SWBBS"), (54, 36, "SSBBS"),
             (45, 39, "RRR"), (45, 40, "SKWWRRRRSS"), (46, 41, "SKWWWWWWRR"), (46, 42, "SKWWWWWKS"), (47, 43, "SKWWWKS"), (48, 44, "SRRRS")],
}


def palette_of(pixels, count):
    centers, _ = kmeans2(pixels.astype(float), count, minit="++", seed=7)
    return centers[~np.isnan(centers).any(1)]


def restyle(img, name):
    rgb, alpha = img[..., :3].astype(int), img[..., 3]
    back = alpha < 128
    ys, xs = np.where(~back)
    y0, x0 = ys.min(), xs.min()
    h, w = -(-(ys.max() + 1 - y0) // CELL), -(-(xs.max() + 1 - x0) // CELL)

    solid = ~back
    pal = palette_of(rgb[solid], COLORS)
    pal[pal.sum(1) < 95] = INK
    index = np.full(back.shape, -1)
    index[solid] = cKDTree(pal).query(rgb[solid])[1]
    luma = pal.sum(1)

    out = np.zeros((h, w, 4), np.uint8)
    for j in range(h):
        for i in range(w):
            c = index[y0 + j * CELL:y0 + (j + 1) * CELL, x0 + i * CELL:x0 + (i + 1) * CELL].ravel()
            full = c[c >= 0]
            if full.size < c.size * .5:
                continue
            n = np.bincount(full, minlength=len(pal)).astype(float)
            n[luma < 95] *= 1.25                            # garis tipis jangan sampai putus
            out[j, i] = (*pal[n.argmax()].astype(int), 255)
    body = out[..., 3] > 0
    # siluet selalu dibatasi garis gelap, seperti di scene
    edge = body & nd.binary_dilation(~np.pad(body, 1, mode="edge"), iterations=1)[1:-1, 1:-1]
    out[edge, :3] = INK
    for x, y, cells in FACES[name]:
        for i, c in enumerate(cells):
            if c != ".":
                out[y, x + i, :3] = TINT[c]
    out = out[:(img.shape[0] - y0) // CELL]                 # dasar potret rata dengan tepi kanvas
    out = np.pad(out, ((1, 0), (1, 1), (0, 0)))
    body = out[..., 3] > 0
    out[nd.binary_dilation(body, np.ones((3, 3))) & ~body] = (*PAPER, 255)
    art = Image.fromarray(out).resize((out.shape[1] * CELL, len(out) * CELL), Image.NEAREST)
    canvas = Image.new("RGBA", (img.shape[1], img.shape[0]))
    canvas.paste(art, (int(x0) - CELL, canvas.height - art.height))
    canvas.save(f"{SCENES}PRO_025_{name}.png")
    print(name, w, "x", h, "piksel")


if __name__ == "__main__":
    for name in NAMES:
        restyle(np.asarray(Image.open(f"{SOURCE}PRO_025_{name}.png").convert("RGBA")), name)
