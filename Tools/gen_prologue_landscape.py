"""Pertajam PRO_01 dan PRO_02: buang noda JPG dan keraskan tepi piksel, warna dan detail tetap.

Sumber: ArtSource/Prologue/Landscape_original/*.jpg  Hasil: Assets/Resources/Prologue/*.png
Jalankan dari akar proyek: python3 Tools/gen_prologue_landscape.py
Butuh opencv-contrib-python-headless dan numpy >= 2.3.3 (Python 3.14).
"""
import sys

import cv2
import numpy as np

SOURCE = "ArtSource/Prologue/Landscape_original/"
SCENES = "Assets/Resources/Prologue/"
SCALE = 2               # tiap piksel digandakan supaya tetap tegas saat Unity membesarkannya
PASSES = 4


def shifted(a, dy, dx):
    pad = np.pad(a, ((1, 1), (1, 1)) + ((0, 0),) * (a.ndim - 2), mode="edge")
    return pad[1 + dy:pad.shape[0] - 1 + dy, 1 + dx:pad.shape[1] - 1 + dx]


def snap_edges(lab):
    """Piksel peralihan di tepi benda ikut warna tetangga yang rata dan paling mirip."""
    steps = [(y, x) for y in (-1, 0, 1) for x in (-1, 0, 1)]
    for _ in range(PASSES):
        near = np.stack([shifted(lab, *s) for s in steps])
        slope = np.sqrt(((near - lab) ** 2).sum(-1)).mean(0)
        cost = np.sqrt(((near - lab) ** 2).sum(-1)) + 1.5 * np.stack([shifted(slope, *s) for s in steps])
        best = cost.argmin(0)
        lab = np.take_along_axis(near, best[None, ..., None], 0)[0]
    return lab


def sharpen(name):
    bgr = cv2.imread(f"{SOURCE}{name}.jpg")
    lab = cv2.cvtColor(bgr.astype(np.float32) / 255, cv2.COLOR_BGR2LAB)
    # JPG menyimpan warna separuh resolusi sehingga rona merembes; rapatkan kembali tanpa melewati tepi benda
    light = cv2.ximgproc.jointBilateralFilter(lab, lab[..., 0].copy(), 5, 5, 1.2)
    hue = np.dstack([cv2.ximgproc.jointBilateralFilter(lab, lab[..., i].copy(), 7, 9, 2) for i in (1, 2)])
    out = snap_edges(np.dstack([light, hue]))
    art = np.clip(np.round(cv2.cvtColor(out.astype(np.float32), cv2.COLOR_LAB2BGR) * 255), 0, 255).astype(np.uint8)
    h, w = art.shape[:2]
    cv2.imwrite(f"{SCENES}{name}.png", cv2.resize(art, (w * SCALE, h * SCALE), interpolation=cv2.INTER_NEAREST))
    print(name, (w, h), "rata-rata RGB", bgr.mean((0, 1))[::-1].round(1), "->", art.mean((0, 1))[::-1].round(1),
          "| selisih warna (dE) median", round(float(np.median(np.sqrt(((out - lab) ** 2).sum(-1)))), 2))


if __name__ == "__main__":
    for scene in sys.argv[1:] or ("PRO_01", "PRO_02"):
        sharpen(scene)
