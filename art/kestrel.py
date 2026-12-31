"""The Kestrel's doors, corridor and cockpit, and the wall, ceiling and deck parts every room shares. Sizes follow sim/Structures.cs: visible parts stay within a few centimetres of the collision walls."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

# ---------------------------------------------------------------- doors
def door(name, W, H=2.05, P="paint_door"):
    """A sliding door of two leaves (nodes L and R), W wide, in paint P: rims, ribs, a port, a kick plate and handles on both faces."""
    s = Set(name, 3)
    for side, n in ((-1, "L"), (1, "R")):
        s.node(n); lo, hi = sorted((side * W / 2, side * 0.007)); s.at = Matrix.Identity(4); s.box(lo, hi, -H / 2, H / 2, -0.026, 0.026, P, 0.004); s.box(*sorted((side * 0.007, 0)), -H / 2, H / 2, -0.034, 0.034, "rubber", 0.003)
        for face in (1, -1):
            s.at = Matrix.Identity(4) if face > 0 else Matrix.Rotation(math.pi, 4, 'Y'); a, b = sorted((face * side * W / 2, face * side * 0.007)); inner = a if abs(a) < abs(b) else b; sg = 1 if inner == a else -1; z0, z1 = 0.024, 0.044
            # rim, middle rail, kick plate
            for x0, x1 in ((a, a + 0.06), (b - 0.06, b)): s.box(x0, x1, -H / 2, H / 2, z0, z1, P, 0.006)
            for y0, y1 in ((H / 2 - 0.1, H / 2), (-0.08, 0.06)): s.box(a + 0.06, b - 0.06, y0, y1, z0, z1, P, 0.006)
            s.box(a + 0.004, b - 0.004, -H / 2 + 0.004, -H / 2 + 0.2, z0, z1 + 0.003, "steel", 0.004)
            for x in (a + 0.03, b - 0.03):
                for y in (-H / 2 + 0.03, -H / 2 + 0.17): s.screw(x, y, z1 + 0.003, 0.0055)
            # pressed ribs below, a port above
            for i in range(5): y = -H / 2 + 0.29 + i * 0.12; s.prism(rrect(a + 0.085, b - 0.085, y, y + 0.055, 0.02), 0.022, 0.034, P, 0.006)
            m = (a + b) / 2; s.prism(rrect(m - 0.085, m + 0.085, 0.28, 0.74, 0.05, 6), 0.02, 0.04, "iron", 0.006); s.prism(rrect(m - 0.055, m + 0.055, 0.31, 0.71, 0.035, 6), 0.036, 0.0405, "port", 0)
            for x in (m - 0.07, m + 0.07):
                for y in (0.3, 0.44, 0.58, 0.72): s.screw(x, y, 0.04, 0.005)
            s.plate(a + 0.07, b - 0.07, 0.1, 0.24, 0.024, 0.029, "hazard", 0.012, 0.0015); s.plate(a + 0.07, b - 0.07, 0.79, 0.9, 0.024, 0.029, "paint_grey", 0.012, 0.0015)
            x = inner + sg * 0.03; s.tube([(x, -0.2, z1 - 0.004), (x, -0.2, z1 + 0.035), (x, 0.2, z1 + 0.035), (x, 0.2, z1 - 0.004)], 0.009, "steel", 10, 0.02)
            for y in (-0.2, 0.2): s.lathe((x, y, z1), (0, 0, 1), [(0, 0.02), (0.004, 0.02), (0.006, 0.017)], "iron", 14)
            s.bolt(inner + sg * 0.03, H / 2 - 0.05, z1); s.bolt((b if sg > 0 else a) - sg * 0.03, H / 2 - 0.05, z1)
    return s

def portal(s, W, H=2.05, deep=0.1, both=False):
    """The frame round a doorway, seen from one side. Local x along the wall, centred on the door. The wall is 2 * deep thick; the room beyond has a portal of its own, so each builds the way through only to its middle (both: nothing is built beyond, so all of it). Built twice in the same place, the two would take turns being drawn."""
    far = lambda *a: s.box(*a) if both else [s.r.random() for _ in range(3)]   # left out, the same random numbers are still drawn, so the rest of the room stays as it was
    end = -2 * deep if both else -deep
    for q in (-1, 1):
        x0, x1 = sorted((q * W / 2, q * (W / 2 + 0.058))); s.box(x0, x1, 0, H + 0.06, 0, 0.052, "paint_dark", 0.007); e0, e1 = sorted((q * W / 2, q * (W / 2 - 0.004))); s.box(e0, e1, 0.02, H, 0.004, 0.036, "hazard", 0.001)
        l0, l1 = sorted((q * W / 2, q * (W / 2 - 0.012))); s.box(l0, l1, 0, H, -0.05, 0.0, "iron", 0.003); far(l0, l1, 0, H, -2 * deep, -2 * deep + 0.05, "iron", 0.003)
        for i in range(6): s.bolt(q * (W / 2 + 0.03), 0.2 + i * 0.36, 0.052, 0.0065)
        g = [(q * W / 2, H), (q * (W / 2 - 0.13), H), (q * W / 2, H - 0.13)]; s.prism(g, -0.045, 0.048, "paint_dark", 0.005)
    s.box(-W / 2, W / 2, H, H + 0.06, 0, 0.052, "paint_dark", 0.007); s.box(-W / 2, W / 2, H - 0.012, H, -0.05, 0, "iron", 0.003); far(-W / 2, W / 2, H - 0.012, H, -2 * deep, -2 * deep + 0.05, "iron", 0.003)
    for i in range(3): s.bolt(-W / 4 + i * W / 4, H + 0.03, 0.052, 0.0065)
    s.box(-W / 2, W / 2, -0.01, 0.008, end, 0.05, "steel", 0.004 if both else 0.001)
    for i in range(7): s.box(-W / 2 + 0.06 + i * (W - 0.12) / 7, -W / 2 + 0.05 + (i + 0.8) * (W - 0.12) / 7, 0.006, 0.011, max(end, -0.15), -0.05, "rubber", 0.002)

def pad():
    s = Set("doorpad", 9); s.plate(-0.06, 0.06, -0.1, 0.1, -0.025, 0.006, "paint_dark", 0.012, 0.004); s.plate(-0.048, 0.048, -0.088, 0.088, 0.006, 0.013, "plastic", 0.008, 0.003)
    for x in (-0.051, 0.051):
        for y in (-0.091, 0.091): s.screw(x, y, 0.006, 0.0045)
    s.prism(rrect(-0.032, 0.032, -0.068, -0.004, 0.01), 0.012, 0.0185, "rubber", 0.003); s.lathe((0, -0.036, 0.0165), (0, 0, 1), [(0, 0.021), (0.005, 0.021), (0.007, 0.018)], "steel", 24); s.prism(rrect(-0.034, 0.034, 0.012, 0.034, 0.004), 0.012, 0.0145, "label", 0.001); ring(s, -0.03, 0.03, 0.04, 0.074, 0.005, 0.012, 0.017, "iron", 0.001); return s

# ---------------------------------------------------------------- corridor
def pads(s, u0, u1, y0, y1, mat="vinyl", cell=0.21):
    """Padding laced to the wall between steel strips."""
    n = max(1, round((u1 - u0) / 0.62)); w = (u1 - u0) / n
    for i in range(n):
        a, b = u0 + i * w + 0.008, u0 + (i + 1) * w - 0.008; s.prism(rrect(a, b, y0, y1, 0.025), 0, 0.011, "paint_dark", 0.003); nx = max(2, round((b - a) / cell)); ny = max(1, round((y1 - y0) / 0.215)); s.quilt(a + 0.014, b - 0.014, y0 + 0.014, y1 - 0.014, 0.036, mat, nx, ny, 8, 0.013)
        for i2 in range(1, nx):
            for j2 in range(1, ny): s.lathe((a + 0.014 + (b - a - 0.028) * i2 / nx, y0 + 0.014 + (y1 - y0 - 0.028) * j2 / ny, 0.011), (0, 0, 1), [(0, 0.011), (0.004, 0.01), (0.007, 0.005)], mat, 12)
        for x in (a + 0.012, b - 0.012):
            for k in range(4): s.lathe((x, y0 + 0.05 + (y1 - y0 - 0.1) * k / 3, 0.011), (0, 0, 1), [(0, 0.008), (0.002, 0.0078), (0.004, 0.005)], "steel", 12)

def wall(s, u0, u1, kind=0, upper="pads", rail=True, paint="paint_cream", top=2.2):
    """One stretch of wall: kick board, service panels, rail, then padding, pressed metal, a flat sheet for posters, or nothing above."""
    L = u1 - u0; s.box(u0, u1, 0, top, -0.004, 0.004, "iron", 0); s.bar([(0.004, 0), (0.05, 0), (0.05, 0.1), (0.024, 0.155), (0.004, 0.155)], u0, u1, "paint_dark", 0.006)
    for i in range(max(2, int(L / 0.3))): s.bolt(u0 + 0.06 + i * (L - 0.12) / max(1, int(L / 0.3) - 1), 0.05, 0.05, 0.006)
    n = max(1, round(L / 0.66)); w = L / n
    for i in range(n):
        a, b = u0 + i * w + 0.007, u0 + (i + 1) * w - 0.007; s.plate(a, b, 0.172, 0.905, 0.004, 0.024, paint, 0.035, 0.006, (3 if b - a > 0.45 else 2, 3), 0.032); m = (a + b) / 2; hw = min(0.2, (b - a) / 2 - 0.075); k = (i + kind) % 3
        if k == 0 and hw > 0.1:   # vent
            s.louvres(m - hw, m + hw, 0.26, 0.5, 0.024, "paint_dark"); s.plate(m - hw, m + hw, 0.62, 0.8, 0.024, 0.029, paint, 0.02, 0.003); s.plate(m - 0.06, m + 0.06, 0.68, 0.74, 0.029, 0.031, "label", 0.005, 0.0008)
        elif k == 1 and hw > 0.1:   # hatch with quarter-turn catches
            s.plate(m - hw - 0.012, m + hw + 0.012, 0.258, 0.832, 0.0235, 0.0255, "void", 0.03, 0); s.plate(m - hw, m + hw, 0.27, 0.82, 0.0245, 0.036, paint, 0.025, 0.005); s.tube([(m - 0.07, 0.72, 0.034), (m - 0.07, 0.72, 0.062), (m + 0.07, 0.72, 0.062), (m + 0.07, 0.72, 0.034)], 0.0065, "steel", 8, 0.015)
            for x in (m - hw + 0.035, m + hw - 0.035):
                for y in (0.32, 0.77): s.lathe((x, y, 0.036), (0, 0, 1), [(0, 0.015), (0.003, 0.015), (0.0045, 0.0125)], "steel", 18); s.box(x - 0.01, x + 0.01, y - 0.0018, y + 0.0018, 0.04, 0.0425, "iron", 0.0005)
            s.plate(m - 0.085, m + 0.085, 0.4, 0.5, 0.036, 0.0375, "hazard", 0.008, 0.0006)
        else:   # pressed stiffeners
            for j in range(4): s.prism(rrect(a + 0.075, b - 0.075, 0.28 + j * 0.145, 0.35 + j * 0.145, 0.03), 0.022, 0.032, paint, 0.007)
    s.bar([(0.004, 0.92), (0.032, 0.925), (0.032, 1.04), (0.004, 1.045)], u0, u1, "paint_orange" if rail else "paint_dark", 0.004)
    if rail: s.tube([(u0 + 0.03, 0.982, 0.02), (u0 + 0.03, 0.982, 0.082), (u1 - 0.03, 0.982, 0.082), (u1 - 0.03, 0.982, 0.02)], 0.0145, "steel", 12, 0.04)
    if rail and L > 0.8:
        for i in range(1, round(L / 0.5)): x = u0 + i * L / round(L / 0.5); s.tube([(x, 0.982, 0.03), (x, 0.982, 0.08)], 0.008, "steel", 8); s.lathe((x, 0.982, 0.032), (0, 0, 1), [(0, 0.022), (0.004, 0.022), (0.006, 0.018)], "iron", 14)
    for x in (u0 + 0.03, u1 - 0.03) if rail else (): s.lathe((x, 0.982, 0.032), (0, 0, 1), [(0, 0.026), (0.004, 0.026), (0.006, 0.02)], "iron", 14)
    if upper == "pads": pads(s, u0, u1, 1.06, 1.94)
    elif upper == "metal":
        for i in range(n):
            a, b = u0 + i * w + 0.007, u0 + (i + 1) * w - 0.007; s.plate(a, b, 1.06, 1.94, 0.004, 0.02, paint, 0.03, 0.005, (2, 3), 0.028, 0.0065)
            for j in range(5 if (i + kind) % 2 else 0): s.prism(rrect(a + 0.07, b - 0.07, 1.16 + j * 0.14, 1.23 + j * 0.14, 0.028), 0.018, 0.028, paint, 0.007)
    elif upper == "flat": s.plate(u0 + 0.007, u1 - 0.007, 1.06, 1.94, 0.004, 0.02, paint, 0.03, 0.005, (max(2, round(L / 0.5)), 3), 0.028, 0.0065)
    if upper is None: return
    s.box(u0, u1, 1.955, 2.03, 0.004, 0.02, "steel", 0.004)
    for i in range(max(1, int(L / 0.45))): x = u0 + 0.12 + i * 0.45; s.plate(x, min(u1 - 0.03, x + 0.13), 1.972, 2.013, 0.02, 0.0215, "label", 0.005, 0.0008)

def strip(s, u0, u1, y0=0.0, y1=2.2):
    """Flat steel where a door pad or a sign is fixed."""
    s.box(u0, u1, y0, y1, -0.004, 0.012, "paint_dark", 0.004); [s.bolt((u0 + u1) / 2, y, 0.012, 0.006) for y in (0.15, 0.85, 1.6, 1.98) if y0 < y < y1 and abs(y - 1.2) > 0.15]
def header(s):
    """The plate above a door in an end wall, where its sign hangs."""
    s.box(-0.56, 0.56, 2.11, 2.4, -0.004, 0.014, "paint_cream", 0.004); [s.bolt(x, 2.37, 0.014, 0.006) for x in (-0.4, 0, 0.4)]
PIPES = ([(0.075, 2.128, 0.021, "pipe"), (0.122, 2.134, 0.015, "copper"), (0.157, 2.137, 0.0115, "steel")], [(0.08, 2.124, 0.026, "paint_orange"), (0.13, 2.136, 0.013, "pipe")])
def soffit(s, U0, U1, kind=0, paint="paint_dark"):
    """The boxed-in run of services along the top of a side wall."""
    s.bar([(0, 2.16), (0.205, 2.16), (0.24, 2.19), (0.24, 2.4), (0, 2.4)], U0, U1, paint, 0.008); n = max(2, int((U1 - U0) / 0.5))
    for j in range(n): u = U0 + 0.2 + j * (U1 - U0 - 0.4) / (n - 1); s.bolt(u, 2.375, 0.24, 0.006); s.bolt(u + 0.1, 2.21, 0.24, 0.005)
    for w, y, r, mt in PIPES[kind % 2]:
        s.tube([(U0, y, w), (U1, y, w)], r, mt, 14); m = max(2, int((U1 - U0) / 0.9))
        for j in range(m): u = U0 + 0.1 + j * (U1 - U0 - 0.2) / (m - 1); s.lathe((u, y, w), (1, 0, 0), [(0, r + 0.001), (0.001, r + 0.005), (0.022, r + 0.005), (0.023, r + 0.001)], "iron", 14)
    wb = 0.176 if kind % 2 == 0 else 0.162; k = max(4, int((U1 - U0) * 4))
    for c in range(5): s.tube([(U0 + (U1 - U0) * t / k, 2.145 - 0.006 * (c % 2) - 0.006 * math.sin(t * 1.57 + c * 0.3) ** 2, wb + c * 0.009) for t in range(k + 1)], 0.0048, ("rubber", "rubber", "red", "rubber", "white")[c], 6, 0)
    for j in range(max(2, int((U1 - U0) / 0.47))): u = U0 + 0.1 + j * (U1 - U0 - 0.2) / max(1, int((U1 - U0) / 0.47) - 1); s.box(u - 0.006, u + 0.006, 2.115, 2.162, wb - 0.006, wb + 0.043, "iron", 0.002)
def troffer(s, x, z, L, alongz=True):
    """The housing of a ceiling light; the game draws the tube itself."""
    keep = s.at; s.at = Matrix.Translation((x, 0, z)) @ (Matrix.Identity(4) if alongz else Matrix.Rotation(math.pi / 2, 4, 'Y'))
    for q in (-1, 1): s.box(*sorted((q * 0.105, q * 0.155)), 2.35, 2.388, -L / 2 - 0.05, L / 2 + 0.05, "iron", 0.006)
    for e in (-1, 1): s.box(-0.155, 0.155, 2.346, 2.388, *sorted((e * (L / 2), e * (L / 2 + 0.06))), "iron", 0.006)
    for i in range(int(L / 0.07)): y = -L / 2 + 0.035 + i * 0.07; s.box(-0.106, 0.106, 2.349, 2.366, y - 0.0012, y + 0.0012, "steel", 0)
    s.at = keep
def vent(s, x, z, w, d):
    keep = s.at; s.at = facing((x, 2.385, z), (0, -1, 0), (0, 0, 1)); s.louvres(-w / 2, w / 2, -d / 2, d / 2, 0, "paint_dark", 0.03, 0.018, 0.02); [s.bolt(a, b, 0.02, 0.006) for a in (-w / 2 + 0.01, w / 2 - 0.01) for b in (-d / 2 + 0.01, d / 2 - 0.01)]; s.at = keep
def ceiling(s, x0, x1, z0, z1, ribs=(), lamps=(), vents=(), paint="paint_cream"):
    s.at = Matrix.Identity(4); s.box(x0, x1, 2.385, 2.4, z0, z1, paint, 0); cuts = [z0, *ribs, z1]
    for a, b in zip(cuts, cuts[1:]):   # sheets between the ribs, with a dark joint
        n = max(1, round((x1 - x0) / 1.1))
        for i in range(n): xa, xb = x0 + (x1 - x0) * i / n + 0.006, x0 + (x1 - x0) * (i + 1) / n - 0.006; s.box(xa, xb, 2.378, 2.386, a + 0.05, b - 0.05, paint, 0.003)
    for z in ribs: s.box(x0, x1, 2.325, 2.39, z - 0.045, z + 0.045, "paint_dark", 0.008); [s.prism([(e, 2.33), (e + d, 2.33), (e, 2.23)], z - 0.03, z + 0.03, "paint_dark", 0.005) for e, d in ((x0, 0.1), (x1, -0.1))]
    for q in lamps: troffer(s, *q)
    for q in vents: vent(s, *q)
def deck(s, x0, x1, z0, z1, nx, nz, mat="dplate", fix=True):
    s.at = Matrix.Identity(4); s.box(x0, x1, -0.06, -0.034, z0, z1, "iron", 0)
    for i in range(nx):
        for j in range(nz):
            a, b, c, d = x0 + (x1 - x0) * i / nx + 0.002, x0 + (x1 - x0) * (i + 1) / nx - 0.002, z0 + (z1 - z0) * j / nz + 0.002, z0 + (z1 - z0) * (j + 1) / nz - 0.002; s.box(a, b, -0.034, 0, c, d, mat, 0.003)
            if fix:
                for x in (a + 0.045, b - 0.045):
                    for z in (c + 0.045, d - 0.045): s.at = facing((x, 0, z), (0, 1, 0), (0, 0, -1)); s.screw(0, 0, 0, 0.0075)
                s.at = Matrix.Identity(4)
def wl(x, z=0.0): return frame((x, 0, z), (0, 0, -1), (1, 0, 0))     # wall on the left (low x), u = z - Z
def wr(x, z=0.0): return frame((x, 0, z), (0, 0, 1), (-1, 0, 0))     # wall on the right, u = Z - z
def wf(z, x=0.0): return frame((x, 0, z), (1, 0, 0), (0, 0, 1))      # wall at the low-z end, u = X - x
def wb(z, x=0.0): return frame((x, 0, z), (-1, 0, 0), (0, 0, -1))    # wall at the high-z end, u = x - X

def corridor():
    s = Set("corridor", 11); s.ghost = [(-0.72, 0.72, 2.41, 2.5, -1, 3), (-0.9, -0.7, 0, 2.4, -1, 0.5), (-0.9, -0.7, 0, 2.4, 1.5, 3), (0.7, 0.9, 0, 2.4, -1, -0.4), (0.7, 0.9, 0, 2.4, 0.6, 1.7), (0.7, 0.9, 0, 2.4, 2.7, 3)]
    left = lambda z: frame((-0.7, 0, z), (0, 0, -1), (1, 0, 0)); right = lambda z: frame((0.7, 0, z), (0, 0, 1), (-1, 0, 0)); fore = frame((0, 0, -1), (1, 0, 0), (0, 0, 1)); aft = frame((0, 0, 3), (-1, 0, 0), (0, 0, -1))
    for m in (left(1.0), right(0.1), right(2.2), fore, aft): s.at = m; portal(s, 1.0)
    # walls between the doors, with a flat strip where each door pad is fixed
    s.at = left(3.0); wall(s, 0.0, 1.3, 0); strip(s, 1.3, 1.442); s.at = left(0.0); wall(s, -0.442, 1.0, 1)
    s.at = right(0.0); wall(s, -1.0, -0.458, 2); strip(s, 0.658, 0.8); wall(s, 0.8, 1.642, 1); strip(s, 2.758, 3.0)
    for m in (fore, aft):
        s.at = m
        for q in (-1, 1): strip(s, *sorted((q * 0.558, q * 0.7)))
        header(s)
    # overhead: soffits carrying the services, ribs, lights
    for q, m in ((0, left(1.0)), (1, right(1.0))): s.at = m; soffit(s, -2, 2, q); s.box(-0.5, 0.5, 2.06, 2.16, 0, 0.004, "iron", 0)
    ceiling(s, -0.47, 0.47, -1, 3, (-0.55, 0.70, 1.66, 2.80), ((0, 0.075, 0.9), (0, 2.23, 0.8)), ((0, 1.18, 0.4, 0.6),))
    for x in (-0.33, 0.33): s.at = Matrix.Identity(4); s.tube([(x, 2.37, -1), (x, 2.37, 3)], 0.011, "pipe", 10)
    # deck: gratings over the bilge, checker plate either side
    s.at = Matrix.Identity(4); s.box(-0.7, 0.7, -0.1, -0.092, -1, 3, "iron", 0)
    for x, r, mt in ((-0.24, 0.026, "pipe"), (-0.14, 0.016, "copper"), (0.02, 0.03, "paint_dark"), (0.16, 0.013, "steel"), (0.24, 0.02, "pipe")): s.tube([(x, -0.06, -1), (x, -0.06, 3)], r, mt, 10)
    for x in (-0.08, -0.06, 0.1): s.tube([(x + 0.012 * math.sin(t), -0.075, -1 + t * 0.2) for t in range(21)], 0.007, "rubber" if x < 0 else "red", 6, 0)
    for q in (-1, 1): s.box(*sorted((q * 0.352, q * 0.7)), -0.02, 0, -1, 3, "dplate", 0.003); s.box(*sorted((q * 0.325, q * 0.352)), -0.05, 0.001, -1, 3, "steel", 0.003); s.box(*sorted((q * 0.318, q * 0.324)), -0.052, -0.044, -0.98, 2.98, "glow_under", 0)
    for b in range(4):
        z0 = -1 + b; s.box(-0.325, 0.325, -0.032, 0.0, z0, z0 + 0.014, "steel", 0.002); s.box(-0.325, 0.325, -0.032, 0.0, z0 + 0.986, z0 + 1.0, "steel", 0.002)
        for i in range(31): z = z0 + 0.04 + i * 0.0307; s.box(-0.325, 0.325, -0.028, 0, z - 0.0022, z + 0.0022, "steel", 0.0009)
        for i in range(7): x = -0.27 + i * 0.09; s.box(x - 0.002, x + 0.002, -0.012, -0.002, z0 + 0.014, z0 + 0.986, "steel", 0)
        for x in (-0.338, 0.338):
            s.at = facing((x, 0.001, z0 + 0.12), (0, 1, 0), (0, 0, 1)); s.screw(0, 0, 0, 0.0065); s.screw(0, 0.76, 0, 0.0065); s.at = Matrix.Identity(4)
    return s

# ---------------------------------------------------------------- cockpit
LOW = [V((1.72, 0.62, -6.5)), V((1.72, 0.62, -8.5)), V((0.95, 0.62, -9.85))]; HIGH = [V((1.36, 2.32, -6.5)), V((1.32, 2.32, -7.75)), V((0.72, 2.2, -8.85))]; EYE = V((0, 1.18, -7.35)); INSIDE = V((0, 1.1, -7.5))
def switches(s, x0, x1, y0, y1, z, dx=0.034, dy=0.05):
    """Banks of real-looking controls on a panel face."""
    nx, ny = int((x1 - x0) / dx), int((y1 - y0) / dy)
    for j in range(ny):
        i = 0
        while i < nx:
            x, y = x0 + (i + 0.5) * (x1 - x0) / nx, y0 + (j + 0.5) * (y1 - y0) / ny; k = s.r.random()
            if k < 0.5: s.toggle(x, y, z, s.r.random() < 0.7)
            elif k < 0.62: s.button(x, y, z, s.r.choice(["glow_amber", "glow_green", "plastic", "red"]))
            elif k < 0.74: s.button(x, y, z, "plastic")
            elif k < 0.82: s.guard(x, y, z)
            elif k < 0.9 and i + 1 < nx: s.knob(x + dx / 2, y, z, 0.0125); i += 1
            s.box(x - 0.011, x + 0.011, y - dy / 2 + 0.005, y - dy / 2 + 0.0085, z, z + 0.0004, "white", 0); i += 1
def unit(s, x0, x1, y0, y1, z, kind):
    """A rack-mounted box with a face full of something."""
    s.plate(x0, x1, y0, y1, z, z + 0.018, "paint_grey", 0.008, 0.003); f = z + 0.018; m = (x0 + x1) / 2
    for x in (x0 + 0.014, x1 - 0.014):
        for y in (y0 + 0.016, y1 - 0.016): s.screw(x, y, f, 0.005)
    for x in (x0 + 0.04, x1 - 0.04): s.tube([(x, y0 + 0.03, f - 0.002), (x, y0 + 0.03, f + 0.028), (x, y1 - 0.03, f + 0.028), (x, y1 - 0.03, f - 0.002)], 0.0042, "steel", 8, 0.01)
    a, b = x0 + 0.07, x1 - 0.07
    if kind == 0: s.louvres(a, b, y0 + 0.02, y1 - 0.02, f, "paint_dark", 0.018, 0.01, 0.008)
    elif kind == 1: switches(s, a, b, y0 + 0.02, y1 - 0.02, f)
    elif kind == 2: s.prism(rrect(a, m, y0 + 0.022, y1 - 0.022, 0.006), f, f + 0.003, "glass_dark", 0.001); [s.box(m + 0.02 + i * 0.016, m + 0.027 + i * 0.016, y1 - 0.045, y1 - 0.038, f, f + 0.003, "glow_green" if s.r.random() < 0.7 else "glow_amber", 0) for i in range(int((b - m - 0.03) / 0.016))]; [s.lathe((m + 0.03 + i * 0.034, y0 + 0.04, f), (0, 0, 1), [(0, 0.012), (0.004, 0.012), (0.005, 0.009), (0.016, 0.009), (0.017, 0.006)], "iron", 14) for i in range(int((b - m - 0.02) / 0.034))]
    else: [s.gauge(a + 0.036 + i * 0.08, (y0 + y1) / 2, f, min(0.03, (y1 - y0) / 2 - 0.02)) for i in range(int((b - a) / 0.08))]

def cockpit(name="cockpit", P1="paint_cream", P2="paint_grey", bk=1.0, extra=None):
    """The flight deck. Other hulls share its seat, desk, screens and glass, and differ in paint, the weight of the canopy frames and what extra fits round them (extra)."""
    s = Set(name, 23); s.ghost = [(-1.7, 1.7, -0.1, -0.001, -9, -6.2)]; I = Matrix.Identity(4)
    # canopy: box-section frames with seals and fixings, joined by cast corners
    def beam(a, b, w, d):
        w, d = w * bk, d * bk; L = (b - a).length; u = (b - a) / L; mid = (a + b) / 2; inw = INSIDE - mid; inw = (inw - u * inw.dot(u)).normalized(); s.at = frame(a, u, inw); c = min(w, d) * 0.28
        s.bar([(-d / 2, -w / 2 + c), (-d / 2, w / 2 - c), (-d / 2 + c, w / 2), (d / 2 - c, w / 2), (d / 2, w / 2 - c), (d / 2, -w / 2 + c), (d / 2 - c, -w / 2), (-d / 2 + c, -w / 2)], 0, L, "paint_dark", 0)
        for q in (-1, 1): s.bar([(-0.006, q * w / 2), (0.008, q * w / 2), (0.004, q * (w / 2 + 0.011)), (-0.006, q * (w / 2 + 0.011))], 0.01, L - 0.01, "rubber", 0)
        for i in range(max(1, int(L / 0.16))): s.screw(0.08 + i * (L - 0.16) / max(1, int(L / 0.16) - 1), 0, d / 2, 0.0055)
        s.at = I
    for q in (1, -1):
        lo = [V((q * p.x, p.y, p.z)) for p in LOW]; hi = [V((q * p.x, p.y, p.z)) for p in HIGH]
        for a, b, w, d in ((lo[0], hi[0], 0.1, 0.09), (lo[1], hi[1], 0.056, 0.07), (lo[2], hi[2], 0.056, 0.07), (lo[0], lo[1], 0.07, 0.07), (lo[1], lo[2], 0.07, 0.07), (hi[0], hi[1], 0.07, 0.07), (hi[1], hi[2], 0.056, 0.07)): beam(a, b, w, d)
        for p in (lo[1], lo[2], hi[1], hi[2]): d = (INSIDE - p).normalized(); s.lathe(p - d * 0.05, d, [(0, 0.045), (0.07, 0.058), (0.09, 0.05), (0.095, 0.04)], "iron", 16); s.at = facing(p + d * 0.045, d); s.bolt(0, 0, 0, 0.011); s.at = I
        # a grab bar on the side frame
        g0, g1 = lo[0].lerp(hi[0], 0.35) + V((0, 0, -0.03)), lo[0].lerp(hi[0], 0.68) + V((0, 0, -0.03)); o = V((-q * 0.02, 0, -0.07)); s.tube([g0, g0 + o, g1 + o, g1], 0.012, "hazard", 10, 0.03)
    for p, w in ((LOW[2], 0.07), (HIGH[2], 0.056), (HIGH[1], 0.085)): beam(V((-p.x, p.y, p.z)), p.copy(), w, 0.07)

    # deck
    for i in range(3):
        for j, (z0, z1) in enumerate(((-7.0, -6.2), (-7.98, -7.0))): x0 = -1.6 + i * 3.2 / 3; s.box(x0 + 0.002, x0 + 3.2 / 3 - 0.002, -0.03, 0.0, z0 + 0.002, z1 - 0.002, "dplate", 0.003); [(setattr(s, "at", facing((x, 0, z), (0, 1, 0), (0, 0, -1))), s.screw(0, 0, 0, 0.008)) for x in (x0 + 0.05, x0 + 3.2 / 3 - 0.05) for z in (z0 + 0.05, z1 - 0.05)]; s.at = I
    s.at = facing((0, 0.0, -6.75), (0, 1, 0), (0, 0, -1)); s.prism(rrect(-0.42, 0.42, -0.45, 0.3, 0.06), 0, 0.009, "rubber", 0.004); [s.box(-0.38, 0.38, -0.41 + i * 0.045, -0.39 + i * 0.045, 0.008, 0.012, "rubber", 0.002) for i in range(15)]; s.at = I
    for x in (-0.2, 0.2): s.bar([(-7.85, 0), (-6.98, 0), (-6.98, 0.03), (-7.85, 0.03)], x - 0.025, x + 0.025, "steel", 0.004); s.bar([(-7.83, 0.028), (-7.0, 0.028), (-7.0, 0.034), (-7.83, 0.034)], x - 0.008, x + 0.008, "iron", 0)

    # rear bulkhead: door frame, equipment racks, padding on the corner posts
    s.at = frame((0, 0, -6.2), (-1, 0, 0), (0, 0, -1)); portal(s, 1.0); s.box(-1.36, 1.36, 2.11, 2.3, -0.004, 0.02, P1, 0.005); [s.bolt(x, 2.2, 0.02, 0.0065) for x in (-1.25, -0.8, 0.8, 1.25)]
    for q in (-1, 1):
        a, b = sorted((q * 0.70, q * 1.36)); s.box(*sorted((q * 0.558, q * 0.70)), 0, 2.12, -0.004, 0.012, "paint_dark", 0.004); s.box(a, b, 0, 2.11, -0.002, 0.004, "iron", 0)
        for x in (a + 0.015, b - 0.015): s.box(x - 0.015, x + 0.015, 0, 2.11, 0, 0.05, "steel", 0.003); [s.lathe((x, 0.1 + i * 0.06, 0.05), (0, 0, 1), [(0, 0.004), (0.0006, 0.004)], "void", 8) for i in range(33)]
        y = 0.62 if q > 0 else 0.07
        if q > 0: s.box(a + 0.03, b - 0.03, 0.05, 0.6, 0, 0.12, P2, 0.01); s.plate(a + 0.06, b - 0.06, 0.09, 0.56, 0.12, 0.13, P1, 0.03, 0.004); s.tube([(a + 0.25, 0.46, 0.128), (a + 0.25, 0.46, 0.16), (b - 0.25, 0.46, 0.16), (b - 0.25, 0.46, 0.128)], 0.007, "steel", 8, 0.015); s.plate(a + 0.13, b - 0.13, 0.2, 0.36, 0.13, 0.1315, "hazard", 0.01, 0.0006)
        kinds = [1, 0, 2, 3, 1, 2, 0, 2, 1, 0, 2, 1]; k = 3 if q > 0 else 0
        while y < 2.0: h = (0.13, 0.17, 0.13, 0.1)[k % 4]; h = min(h, 2.1 - y); unit(s, a + 0.032, b - 0.032, y + 0.003, y + h - 0.003, 0.03, kinds[k % len(kinds)]); y += h; k += 1
    for q in (-1, 1):   # posts either side of the glass
        s.at = frame((q * 1.48, 0, -6.5), (-1, 0, 0), (0, 0, -1)); s.box(-0.12, 0.12, 0.62, 2.3, -0.3, 0.006, P2, 0.008); s.quilt(-0.1, 0.1, 0.7, 1.5, 0.035, "vinyl", 1, 3, 8, 0.008); s.plate(-0.1, 0.1, 1.56, 1.9, 0.006, 0.014, P1, 0.02, 0.004, (2, 2), 0.02, 0.005); s.gauge(0, 1.73, 0.014, 0.045)
        s.at = frame((q * 1.36, 0, -6.35), (0, 0, q), (-q, 0, 0)); s.box(-0.15, 0.15, 0.62, 2.3, -0.004, 0.004, P2, 0)
    # sides below the glass: panels, padded rail, a shelf of controls
    for q in (-1, 1):
        s.at = frame((q * 1.6, 0, -7.3), (0, 0, q), (-q, 0, 0)); A, B = (-1.08, 0.28) if q < 0 else (-0.28, 1.08); s.box(A, B, 0, 0.62, -0.004, 0.004, "iron", 0)   # between the desk wing and the bulkhead
        for i in range(2): w = (B - A) / 2; a = A + i * w + 0.006; s.plate(a, a + w - 0.012, 0.03, 0.46, 0.004, 0.024, P1, 0.03, 0.006, (3, 2), 0.03); (s.louvres(a + 0.15, a + w - 0.16, 0.12, 0.37, 0.024, "paint_dark") if i == 0 else [s.prism(rrect(a + 0.08, a + w - 0.09, 0.1 + j * 0.1, 0.15 + j * 0.1, 0.022), 0.022, 0.032, P1, 0.006) for j in range(3)])
        s.bar([(0, 0.47), (0.1, 0.47), (0.15, 0.5), (0.15, 0.6), (0.13, 0.625), (0, 0.625)], A, B, P2, 0.006); s.at = s.at @ Matrix.Translation((0, 0.626, 0.07)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'); s.plate(A + 0.06, B - 0.06, -0.055, 0.055, 0, 0.004, "plastic", 0.01, 0.0015); switches(s, A + 0.08, B - 0.08, -0.05, 0.05, 0.004)
    s.at = I
    # overhead panel and roof
    s.box(-1.3, 1.3, 2.295, 2.34, -7.72, -6.2, P2, 0.004); s.at = facing((0, 2.295, -6.95), (0, -1, 0), (0, 0, -1))
    for q in (-1, 1): a, b = sorted((q * 0.5, q * 1.24)); s.plate(a, b, -0.68, 0.7, 0, 0.012, P1, 0.04, 0.005, (3, 4), 0.035); s.quilt(a + 0.08, b - 0.08, -0.12, 0.62, 0.04, "vinyl", 2, 2, 8, 0.014); s.louvres(a + 0.15, b - 0.15, -0.56, -0.28, 0.012, "paint_dark", 0.024, 0.014)
    s.plate(-0.46, 0.46, -0.05, 0.71, 0, 0.055, "paint_dark", 0.04, 0.01); s.plate(-0.42, 0.42, 0.28, 0.67, 0.055, 0.062, "plastic", 0.015, 0.002); s.plate(-0.42, 0.42, -0.01, 0.25, 0.055, 0.062, "plastic", 0.015, 0.002); switches(s, -0.4, 0.4, 0.3, 0.65, 0.062, 0.04, 0.058); switches(s, -0.4, 0.4, 0.01, 0.23, 0.062, 0.04, 0.055)
    for x in (-0.445, 0.445): s.tube([(x, 0.05, 0.05), (x, 0.05, 0.1), (x, 0.62, 0.1), (x, 0.62, 0.05)], 0.008, "steel", 8, 0.02)
    ring(s, -0.4, 0.4, -0.3, -0.12, 0.03, 0, 0.04, "iron", 0.006); s.at = I

    # the desk: a low plinth, the sloping nose deck, screens on arms under a hooded cowl
    s.bar([(-8.6, 0), (-8.1, 0), (-8.02, 0.1), (-8.02, 0.42), (-8.12, 0.5), (-8.6, 0.5)], -1.6, 1.6, P2, 0.008); s.at = frame((0, 0, -8.02), (1, 0, 0), (0, 0, 1))
    for i in range(4): a = -1.58 + i * 0.79; s.plate(a + 0.01, a + 0.78, 0.12, 0.4, -0.002, 0.012, P1, 0.03, 0.005, (3, 2), 0.03); (s.louvres(a + 0.2, a + 0.6, 0.17, 0.35, 0.012, "paint_dark") if i in (1, 2) else None)
    s.at = I; deck = [(1.6, -8.3), (1.7, -8.5), (0.94, -9.83), (-0.94, -9.83), (-1.7, -8.5), (-1.6, -8.3)]; s.at = facing((0, 0.6, 0), (0, 1, 0), (0, 0, -1)); s.prism([(x, -z) for x, z in deck], 0, 0.014, "leather", 0.004)
    for x in (-0.55, 0, 0.55): s.louvres(x - 0.2, x + 0.2, 9.5, 9.62, 0.014, "paint_dark", 0.02, 0.012)
    s.at = I; s.bar([(-8.62, 0.5), (-8.1, 0.5), (-8.3, 0.612), (-8.62, 0.612)], -1.6, 1.6, P2, 0.006)   # its top just under the leather
    # hood over the three middle screens: its lip stays above their top edges, and it ends short of the outer two
    R, n = 0.985, 18; pr = [(-0.03, 0.893), (0.02, 0.912), (0.19, 0.862), (0.24, 0.62), (0.21, 0.62), (0.168, 0.845), (0.02, 0.892)]; bm = bmesh.new(); rows = []
    for i in range(n + 1): a = -0.85 + 1.7 * i / n; rows.append([bm.verts.new((math.sin(a) * (R + r), y, EYE.z - math.cos(a) * (R + r))) for r, y in pr])
    for i in range(n):
        for j in range(len(pr)): k = (j + 1) % len(pr); bm.faces.new((rows[i][j], rows[i][k], rows[i + 1][k], rows[i + 1][j]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1][::-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); s.add(bm, "leather", 0.004, wear=0.3)
    for i in range(5):
        o = abs(i - 2); sg = (i > 2) - (i < 2); a = sg * 0.57 * o; c = V((math.sin(a) * 0.9, 0.715 + (0.025 if o == 1 else 0.1 if o == 2 else 0), EYE.z - math.cos(a) * 0.9)); w, h = 0.44, 0.258; s.at = facing(c, EYE - c)
        s.box(-w / 2 - 0.02, w / 2 + 0.02, -h / 2 - 0.042, h / 2 + 0.02, -0.07, -0.004, "plastic", 0.008); x0, x1, y0, y1 = -w / 2 - 0.022, w / 2 + 0.022, -h / 2 - 0.044, h / 2 + 0.022
        s.box(x0, x1, y1 - 0.02, y1, -0.02, 0.012, "plastic", 0.005); s.box(x0, x1, y0, y0 + 0.042, -0.02, 0.012, "plastic", 0.005); s.box(x0, x0 + 0.02, y0, y1, -0.02, 0.012, "plastic", 0.005); s.box(x1 - 0.02, x1, y0, y1, -0.02, 0.012, "plastic", 0.005)
        for k in range(8): x = -w / 2 + 0.05 + k * (w - 0.1) / 7; s.box(x - 0.016, x + 0.016, y0 + 0.012, y0 + 0.03, 0.01, 0.018, "rubber", 0.003)
        for x in (x0 + 0.01, x1 - 0.01): s.screw(x, y1 - 0.01, 0.012, 0.004); s.screw(x, y0 + 0.01, 0.012, 0.004)
        for x in (-0.1, 0.1): s.box(x - 0.018, x + 0.018, -0.07, 0.07, -0.09, -0.068, "iron", 0.004)
        s.tube([(0, 0, -0.08), (0, -0.03, -0.15), (0, -0.22, -0.2)], 0.022, "steel", 12, 0.06); [s.tube([(x, -h / 2 + 0.02, -0.06), (x * 1.2, -h / 2 - 0.02, -0.11), (x * 1.5, -0.28, -0.17)], 0.005, mt, 6, 0.04) for x, mt in ((-0.12, "rubber"), (-0.1, "rubber"), (0.11, "red"))]; s.at = I
    c = V((0, 0.911, -8.25)); s.at = facing(c, EYE - c); s.box(-0.29, 0.29, -0.043, 0.043, -0.05, -0.003, "plastic", 0.006); ring(s, -0.285, 0.285, -0.04, 0.04, 0.008, -0.01, 0.008, "iron", 0.003); s.at = I   # fits between the frames either side
    # lower panel between the pilot's knees, and pedals
    s.at = facing((0, 0.5, -8.07), (0, 0.5, 1)); s.plate(-0.5, 0.5, -0.07, 0.075, -0.02, 0.006, "plastic", 0.015, 0.004); switches(s, -0.46, 0.46, -0.06, 0.066, 0.006, 0.038, 0.06); s.at = I
    for q in (-1, 1):
        s.at = facing((q * 0.15, 0.12, -7.9), (0, 0.55, 1)); s.plate(-0.06, 0.06, -0.09, 0.1, 0, 0.012, "steel", 0.02, 0.004); [s.box(-0.045, 0.045, -0.07 + i * 0.03, -0.055 + i * 0.03, 0.011, 0.017, "rubber", 0.002) for i in range(6)]; s.at = I; s.tube([(q * 0.15, 0.1, -7.91), (q * 0.15, 0.02, -8.05)], 0.014, "iron", 10)
        # wings of the desk
        a, b = sorted((q * 0.62, q * 1.6)); s.box(a, b, 0.0, 0.5, -8.06, -7.6, P2, 0.012); s.bar([(-8.1, 0.5), (-7.6, 0.5), (-7.6, 0.515), (-7.66, 0.535), (-8.1, 0.6)], a, b, P2, 0.006); s.at = frame((0, 0, -7.6), (1, 0, 0), (0, 0, 1)); s.plate(a + 0.03, b - 0.03, 0.06, 0.44, 0, 0.014, P1, 0.03, 0.005, (3, 2), 0.03); s.louvres(a + 0.28, b - 0.28, 0.14, 0.36, 0.014, "paint_dark")
        s.at = facing((q * 1.28, 0.571, -7.885), (0, 1, 0.145), (0, 0.145, -1)); s.plate(-0.25, 0.25, -0.17, 0.17, -0.004, 0.006, "plastic", 0.015, 0.003); switches(s, -0.23, 0.23, -0.15, 0.02, 0.006); [s.gauge(-0.165 + i * 0.11, 0.095, 0.006, 0.038) for i in range(4)]; s.at = I
        s.at = frame((q * 0.62, 0, -7.83), (0, 0, q), (-q, 0, 0)); s.plate(-0.2, 0.2, 0.06, 0.44, 0, 0.012, P1, 0.03, 0.005, (2, 2), 0.03); s.at = I

    # the seat
    s.lathe((0, 0.034, -7.34), (0, 1, 0), [(0, 0.17), (0.015, 0.17), (0.03, 0.12), (0.06, 0.085), (0.2, 0.085), (0.21, 0.11), (0.23, 0.11)], "iron", 24); s.box(-0.24, 0.24, 0.0341, 0.06, -7.56, -7.12, "iron", 0.008); s.box(-0.25, 0.25, 0.26, 0.315, -7.62, -7.02, P2, 0.014)
    s.soft(-0.2, 0.2, 0.31, 0.45, -7.64, -7.12, "seat", 0.05, 0.02, 10, 0.002)
    for q in (-1, 1): s.soft(*sorted((q * 0.175, q * 0.265)), 0.32, 0.485, -7.62, -7.1, "seat_trim", 0.04, 0.008, 8)
    s.at = Matrix.Translation((0, 0.4, -7.06)) @ Matrix.Rotation(math.radians(8), 4, 'X'); s.box(-0.25, 0.25, 0.0, 0.8, 0.03, 0.075, P2, 0.02); s.prism(rrect(-0.2, 0.2, 0.1, 0.7, 0.06), 0.074, 0.084, P1, 0.005)
    for j in range(3): s.soft(-0.185, 0.185, 0.04 + j * 0.2, 0.235 + j * 0.2, -0.075, 0.035, "seat", 0.045, 0.016, 8, 0.0015)
    for q in (-1, 1): s.soft(*sorted((q * 0.165, q * 0.262)), 0.08, 0.66, -0.1, 0.04, "seat_trim", 0.045, 0.008, 8)
    for x in (-0.06, 0.06): s.tube([(x, 0.76, 0.05), (x, 0.9, 0.04)], 0.009, "steel", 10)
    s.soft(-0.12, 0.12, 0.83, 0.965, -0.035, 0.045, "seat", 0.04, 0.008, 8, 0.001)
    for q in (-1, 1):   # harness
        for k, (x0, y0, z0, x1, y1, z1) in enumerate(((q * 0.085, 0.72, -0.07, q * 0.1, 0.42, -0.105), (q * 0.1, 0.42, -0.105, q * 0.06, 0.2, -0.11))): p, e = V((x0, y0, z0)), V((x1, y1, z1)); keep = s.at; u = (e - p).normalized(); w = V((0, -0.1, -1)); w = (w - u * w.dot(u)).normalized(); s.at = keep @ frame(p, u, w); s.box(0, (e - p).length + 0.01, -0.023, 0.023, 0, 0.0025, "webbing", 0.0008); s.at = keep
        s.box(q * 0.098 - 0.03, q * 0.098 + 0.03, 0.39, 0.435, -0.117, -0.104, "steel", 0.003)
    s.at = I
    # arm consoles: throttle on the left, stick on the right
    for q, top in ((-1, 0.5), (1, 0.54)):
        a, b = sorted((q * 0.285, q * 0.445)); s.box(a, b, 0.36, top - 0.004, -7.8, -7.2, P2, 0.016); s.box(a + 0.03, b - 0.03, 0.06, 0.37, -7.56, -7.4, "iron", 0.01); s.at = facing((q * 0.365, top - 0.004, -7.5), (0, 1, 0), (0, 0, -1)); s.plate(-0.07, 0.07, -0.29, 0.29, 0, 0.004, "plastic", 0.015, 0.0015); switches(s, -0.06, 0.06, -0.27, -0.02 if q > 0 else -0.14, 0.004, 0.034, 0.045); s.at = I
    for k in range(5): s.lathe((0.36, 0.536 + k * 0.011, -7.6), (0, 1, 0), [(0, 0.052 - k * 0.007), (0.005, 0.056 - k * 0.007), (0.011, 0.047 - k * 0.007)], "rubber", 20)
    s.box(-0.385, -0.335, 0.498, 0.502, -7.64, -7.36, "void", 0); ring_y = [(-0.392, -0.385), (-0.335, -0.328)]
    for x0, x1 in ring_y: s.box(x0, x1, 0.498, 0.507, -7.65, -7.35, "steel", 0.002)
    s.node("stick", (0.36, 0.54, -7.6)); s.cyl((0.36, 0.56, -7.6), (0.36, 0.64, -7.6), 0.011, "steel", 14); s.at = Matrix.Translation((0.36, 0.64, -7.6)) @ Matrix.Rotation(math.radians(-8), 4, 'X'); s.soft(-0.021, 0.021, -0.01, 0.125, -0.027, 0.023, "rubber", 0.02, 0.003, 8); s.soft(-0.027, 0.027, 0.11, 0.165, -0.04, 0.024, "plastic", 0.016, 0.002, 6); s.lathe((-0.008, 0.16, -0.012), (0, 1, 0), [(0, 0.008), (0.006, 0.008), (0.008, 0.006)], "red", 14); s.lathe((0.013, 0.16, -0.02), (0, 1, 0), [(0, 0.0055), (0.005, 0.0055), (0.01, 0.0075), (0.013, 0.006)], "iron", 12); s.box(-0.007, 0.007, 0.075, 0.108, -0.047, -0.03, "iron", 0.004); s.lathe((0, -0.012, 0), (0, 1, 0), [(0, 0.034), (0.006, 0.036), (0.012, 0.03)], "plastic", 20); s.at = I
    s.node("lever", (-0.36, 0.5, -7.5)); s.box(-0.366, -0.354, 0.49, 0.63, -7.509, -7.491, "steel", 0.003); s.soft(-0.4, -0.32, 0.615, 0.668, -7.53, -7.47, "plastic", 0.022, 0.003, 8); s.box(-0.385, -0.335, 0.655, 0.671, -7.512, -7.488, "hazard", 0.004)
    if extra: s.node("body"); extra(s)   # not into the lever, the last part made, which swings with the throttle
    s.at = I
    return s
