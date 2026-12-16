"""Scene 03B prolog (keresahan tiga sahabat), disunting langsung dari piksel PRO_03C.

Latar, karakter, warna, dan ketajaman sama persis dengan 03C. Yang berubah: peta dan tangan Laras
yang menunjuk dihapus (peta baru dibuka di 03C), badan dan lengan Laras dilengkapi, dan ekspresi
Laras serta Bima menjadi murung. Semua warna diambil dari gambar 03C sendiri.

Jalankan: python3 Tools/gen_prologue_03b.py
"""
import os
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Prologue")
SRC = Image.open(os.path.join(ROOT, "PRO_03C.png")).convert("RGB")
W, H = SRC.size
G = 5                                  # ukuran piksel seni untuk bentuk besar

OUT = (6, 4, 11)
DARK = (24, 14, 24)
FLOOR = (36, 22, 34)
WALL = (44, 28, 42)
SKIN = (248, 138, 77)
LINE = (70, 18, 20)
BROW = (23, 12, 20)


def poly_mask(points, grid=G):
    """Poligon bertepi anak tangga (digambar di kisi kecil lalu diperbesar tanpa penghalusan)."""
    small = Image.new("L", (W // grid + 1, H // grid + 1), 0)
    ImageDraw.Draw(small).polygon([(x / grid, y / grid) for x, y in points], fill=255)
    return small.resize((small.width * grid, small.height * grid), Image.NEAREST).crop((0, 0, W, H))


def fill(im, points, color, grid=G):
    im.paste(color, (0, 0, W, H), poly_mask(points, grid))


def rect(im, x0, y0, x1, y1, color):
    im.paste(color, (x0, y0, x1, y1))


def clean_mask(points, seed_limit=735):
    """Topeng benda depan tanpa sisa warna peta di luar garis tepinya."""
    m = poly_mask(points, 1)
    px, src = m.load(), SRC.load()
    bright = lambda x, y: sum(src[x, y]) > 130
    x0, y0, x1, y1 = m.getbbox()
    stack = [(x, y) for y in range(y0, min(y1, seed_limit)) for x in range(x0, x1) if px[x, y] and bright(x, y)
             and any(not px[x + dx, y + dy] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    while stack:
        x, y = stack.pop()
        if not px[x, y]:
            continue
        px[x, y] = 0
        stack += [(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if px[x + dx, y + dy] and bright(x + dx, y + dy)]
    return m


def background(im):
    # ruang di belakang peta: tiang berlanjut sampai alas batunya, dinding gelap di kiri-kanan
    area = [(912, 385), (1135, 385), (1135, 412), (1172, 412), (1205, 440), (1205, 520), (1180, 640), (1166, 735), (855, 735), (855, 525), (912, 525)]
    layer = Image.new("RGB", (W, H), WALL)
    rect(layer, 855, 380, 1215, 455, DARK)
    rect(layer, 944, 380, 977, 404, FLOOR)
    rect(layer, 978, 380, 1108, 720, DARK)
    row = SRC.crop((984, 352, 1102, 353)).resize((118, 280), Image.NEAREST)
    layer.paste(row, (984, 380))
    for x, y0, y1 in ((1004, 385, 470), (1022, 440, 560), (1008, 590, 640), (1066, 420, 520), (1080, 560, 630)):
        rect(layer, x, y0, x + 9, y1, tuple(int(v * .8) for v in layer.getpixel((x, y0))))   # serat kayu
    layer.paste(SRC.crop((984, 262, 1102, 318)), (984, 652))      # alas = salinan gelang batu tiang
    im.paste(layer, (0, 0), poly_mask(area))
    rect(im, 1182, 419, 1193, 432, DARK)
    # tepi belakang meja
    rect(im, 855, 709, 1168, 718, OUT)
    rect(im, 855, 718, 1169, 742, (126, 48, 24))
    rect(im, 1085, 718, 1169, 724, (168, 63, 22))


def laras_body(im):
    # selendang kanan asli (tadinya tersentuh area peta)
    keep = [(850, 520), (883, 520), (903, 524), (901, 550), (885, 556), (867, 571), (856, 580), (850, 580)]
    # batang tubuh
    fill(im, [(741, 600), (775, 592), (880, 570), (890, 712), (741, 712)], OUT)
    fill(im, [(745, 612), (785, 597), (850, 597), (880, 580), (880, 712), (741, 712)], (62, 28, 27))
    fill(im, [(780, 607), (800, 607), (800, 712), (765, 712), (765, 640)], (84, 38, 33))
    fill(im, [(820, 607), (845, 602), (845, 712), (820, 712)], (84, 38, 33))
    fill(im, [(825, 612), (835, 612), (835, 660), (825, 660)], (101, 43, 34))
    rect(im, 805, 607, 814, 712, (30, 14, 19))
    im.paste(SRC.crop((748, 574, 779, 613)), (748, 574))          # bros
    # lengan kiri Laras = cermin lengan kanannya (selendang, lengan baju, manset)
    x0, x1, axis = 625, 742, 806
    part = [(632, 570), (635, 540), (645, 525), (665, 515), (690, 520), (715, 535), (742, 560), (742, 737), (680, 737), (680, 690), (660, 686), (652, 608), (636, 598)]
    m = poly_mask(part).crop((x0, 500, x1, 738)).transpose(Image.FLIP_LEFT_RIGHT)
    c = SRC.crop((x0, 500, x1, 738)).transpose(Image.FLIP_LEFT_RIGHT)
    full = Image.new("L", (W, H), 0)
    full.paste(m, (2 * axis - x1, 500))
    edge = full.resize((W // G, H // G), Image.NEAREST).filter(ImageFilter.MaxFilter(3)).resize((W // G * G, H // G * G), Image.NEAREST)
    edge_full = Image.new("L", (W, H), 0)
    edge_full.paste(edge, (0, 0))
    im.paste(OUT, (0, 0, W, 712), edge_full.crop((0, 0, W, 712)))
    im.paste(c, (2 * axis - x1, 500), m)
    for x in (734, 870):                                          # sisa pelindung lengan di kedua sisi
        rect(im, x, 640, x + 8, 690, OUT)
    im.paste(SRC, (0, 0), poly_mask(keep))
    rect(im, 855, 575, 868, 588, OUT)
    rect(im, 855, 709, 985, 718, OUT)


def keep_foreground(im):
    # lentera dan gelas tengah digambar lagi di depan badan
    lantern = [(829, 634), (864, 634), (864, 659), (878, 659), (878, 685), (895, 685), (895, 691), (909, 691), (909, 697), (924, 697), (924, 745), (768, 745), (768, 703), (783, 703), (783, 696), (798, 696), (798, 686), (817, 686), (817, 659), (829, 659)]
    m = poly_mask(lantern, 1)
    px, src = m.load(), SRC.load()
    for y in range(634, 745):
        for x in range(864, 925):
            red, green, blue = src[x, y]
            if red > 150 and green > 85 and blue > 42 and y < 712:    # warna kertas peta, bukan lentera
                px[x, y] = 0
    im.paste(SRC, (0, 0), m)
    mug = [(970, 682), (1038, 682), (1038, 687), (1060, 687), (1060, 694), (1066, 694), (1066, 745), (945, 745), (945, 695), (951, 695), (951, 687), (970, 687)]
    im.paste(SRC, (0, 0), clean_mask(mug))


def stroke(im, a, b, thick, color, grid=3):
    """Garis miring bertepi piksel."""
    n = max(abs(b[0] - a[0]), abs(b[1] - a[1])) // grid + 1
    for i in range(n + 1):
        x = a[0] + (b[0] - a[0]) * i / n
        y = a[1] + (b[1] - a[1]) * i / n
        x, y = int(x // grid * grid), int(y // grid * grid)
        rect(im, x, y, x + grid, y + thick, color)


def laras_face(im):
    # mulut tertutup, sudut bibir turun
    fill(im, [(828, 466), (862, 466), (862, 478), (854, 493), (828, 493)], SKIN, 2)
    stroke(im, (837, 480), (852, 478), 4, LINE)
    rect(im, 834, 483, 838, 487, LINE)
    # alis: ujung dalam naik
    fill(im, [(806, 404), (812, 400), (838, 406), (841, 409), (841, 418), (832, 419), (806, 409)], SKIN, 1)
    stroke(im, (803, 408), (836, 398), 8, BROW)
    fill(im, [(864, 383), (893, 379), (897, 383), (897, 390), (872, 407), (864, 409)], SKIN, 1)
    stroke(im, (867, 388), (891, 393), 8, BROW)


def bima_face(im):
    # alis: ujung dalam naik, kelopak turun, mulut tertutup
    fill(im, [(1247, 426), (1256, 412), (1266, 406), (1276, 396), (1282, 396), (1291, 400), (1291, 409), (1276, 418), (1268, 428), (1259, 437), (1249, 434)], SKIN, 1)
    stroke(im, (1254, 406), (1287, 415), 8, BROW)
    stroke(im, (1267, 432), (1299, 432), 7, BROW)
    fill(im, [(1274, 500), (1310, 500), (1310, 521), (1288, 521), (1274, 508)], SKIN, 1)
    stroke(im, (1281, 508), (1299, 510), 4, LINE)
    rect(im, 1300, 513, 1304, 517, LINE)


def main():
    im = SRC.copy()
    background(im)
    laras_body(im)
    keep_foreground(im)
    laras_face(im)
    bima_face(im)
    im.save(os.path.join(ROOT, "PRO_03B.png"))
    print("ok")


if __name__ == "__main__":
    main()
