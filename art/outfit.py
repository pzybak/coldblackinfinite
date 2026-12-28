"""The outfitter's terminal that stands in every station (Fx.Outfitter, 1.4 x 2.2 x 0.6 m): on the left an open lit case with coats on a rail and boots under them, on the right the screen people order at, over a hatch the parcel comes out of.
At the origin on the floor, its front facing +Z. The game puts the live screen in front of the dark glass (client/src/OutfitterStand.cs)."""
import math
from kit import *

W, D, H = 0.70, 0.30, 2.2; MID = 0.06   # half width, half depth, height; the post between the case and the counter side

def coat(s, x, z, mat, long, w=0.2):
    """A coat hanging side on, seen by its shoulder: the bulk, a sleeve in front of it, and the hanger's hook over the rail."""
    top = 1.72; s.soft(x - 0.035, x + 0.035, top - long, top, z - w, z + w, mat, 0.035, 0.006, 10); s.soft(x - 0.02, x + 0.05, top - 0.62, top - 0.04, z + w * 0.35, z + w * 0.85, mat, 0.03, 0.005, 8)
    s.tube([(x, top - 0.02, z), (x, 1.80, z), (x, 1.835, z + 0.02)], 0.004, "steel", 6, 0.01)

def stand():
    s = Set("outfitter", 83); z0, z1 = -D, D
    # the carcass: plinth, back, sides, top, post
    s.box(-W + 0.03, W - 0.03, 0, 0.09, z0, z1 - 0.05, "paint_dark", 0.005); s.box(-W, W, 0.09, 0.14, z0, z1, "paint_slate", 0.008); s.box(-W, W, 0.14, H - 0.02, z0, z0 + 0.03, "paint_dark", 0.003)
    for a, b in ((-W, -W + 0.04), (W - 0.04, W), (MID - 0.02, MID + 0.02)): s.box(a, b, 0.14, H - 0.24, z0 + 0.02, z1, "paint_slate", 0.006)
    s.box(-W, W, H - 0.24, H, z0, z1, "paint_slate", 0.01); s.box(-W + 0.05, W - 0.05, H - 0.215, H - 0.03, z1, z1 + 0.008, "plastic", 0.004)   # the header, its dark face for the lit name
    for x in (-W + 0.022, W - 0.022):
        for y in (0.2, 1.0, 1.9): s.screw(x, y, z1, 0.006)
    # the case: a pale back, a rail, coats, a shelf with boots, a light in its roof; open at the front
    a, b = -W + 0.04, MID - 0.02; s.box(a, b, 0.14, H - 0.24, z0 + 0.03, z0 + 0.04, "paint_grey", 0); s.box(a, b, 0.52, 0.54, z0 + 0.04, z1 - 0.05, "steel", 0.003); s.box(a, b, 0.14, 0.15, z0 + 0.04, z1 - 0.04, "paint_grey", 0)
    s.cyl((a, 1.82, 0), (b, 1.82, 0), 0.012, "steel", 14); s.box(a + 0.05, b - 0.05, H - 0.258, H - 0.24, -0.05, 0.05, "glow_panel", 0.003)
    for i, (m, l) in enumerate((("cloth_sea", 1.05), ("cloth_canvas", 0.72), ("cloth_char", 1.1), ("cloth_rust", 0.7), ("cloth_pale", 0.98))): coat(s, a + 0.09 + i * 0.118, -0.02, m, l)
    for i in range(3):   # pairs of boots: foot, shaft, sole
        x = a + 0.12 + i * 0.2
        for q in (-0.045, 0.045): s.soft(x + q - 0.035, x + q + 0.035, 0.165, 0.245, -0.06, 0.17, "cloth_char" if i % 2 else "vinyl", 0.03, 0.006, 8); s.soft(x + q - 0.04, x + q + 0.04, 0.2, 0.42, -0.09, 0.03, "cloth_char" if i % 2 else "vinyl", 0.03, 0.006, 8); s.box(x + q - 0.037, x + q + 0.037, 0.15, 0.17, -0.085, 0.175, "rubber", 0.004)
    # the counter side: a panel with the screen, a card slot, and the hatch
    a, b = MID + 0.02, W - 0.04; s.box(a, b, 0.14, H - 0.24, z1 - 0.06, z1 - 0.03, "paint_slate", 0.003); c = (a + b) / 2
    s.plate(a + 0.015, b - 0.015, 1.02, 1.92, z1 - 0.03, z1 - 0.012, "plastic", 0.02, 0.004); s.prism(rrect(c - 0.255, c + 0.255, 1.08, 1.86, 0.008), z1 - 0.012, z1 - 0.010, "glass_dark", 0); ring(s, c - 0.265, c + 0.265, 1.07, 1.87, 0.012, z1 - 0.012, z1 - 0.004, "plastic", 0.002)
    s.plate(a + 0.015, b - 0.015, 0.84, 1.0, z1 - 0.03, z1 - 0.014, "paint_dark", 0.012, 0.003); s.box(c - 0.06, c + 0.06, 0.915, 0.921, z1 - 0.014, z1 - 0.0125, "void", 0); ring(s, c - 0.075, c + 0.075, 0.9, 0.936, 0.008, z1 - 0.014, z1 - 0.004, "steel", 0.002); s.button(c + 0.17, 0.918, z1 - 0.014, "glow_green", 0.018, 0.005)
    s.plate(a + 0.015, b - 0.015, 0.2, 0.82, z1 - 0.03, z1 - 0.014, "paint_grey", 0.02, 0.004, (2, 2), 0.022); s.plate(a + 0.07, b - 0.07, 0.36, 0.72, z1 - 0.014, z1 - 0.004, "steel", 0.02, 0.003); s.box(a + 0.12, b - 0.12, 0.64, 0.665, z1 - 0.004, z1 + 0.012, "paint_dark", 0.005); s.louvres(a + 0.07, b - 0.07, 0.235, 0.32, z1 - 0.014, "paint_dark", 0.02, 0.009)
    for q in (-1, 1): s.at = frame((q * W, 0, 0), (0, 0, -q), (q, 0, 0)); s.plate(-D + 0.03, D - 0.03, 0.2, 1.9, 0, 0.008, "paint_grey", 0.03, 0.004, (2, 4), 0.025); s.louvres(-0.14, 0.14, 0.3, 0.5, 0.008, "paint_dark", 0.022, 0.012)
    s.at = Matrix(); return s

ALL = {"outfitter": stand}
