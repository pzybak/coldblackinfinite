"""The Exchange: black marble, brass, pale stone and terrazzo, walnut where the money is, navy for the Authority. Sizes follow sim/Exchange.cs."""
from station import *
import harbour as H
COLS, PX, GAL, WELL = (28.4, 33.4, 38.4, 43.4, 48.4), 35.0, 4.8, 8.4; STEPS, TREAD = 24, 0.28; SX = 48.4 - STEPS * TREAD
def new(name, seed, limit=1.1, reach=1.1): s = Set(name, seed); s.limit, s.reach = limit, reach; return s
def outside(s, b):
    """Dark sheet behind the walls, so the corners shade properly."""
    x0, x1, y0, y1, z0, z1 = b; g = 0.1; s.ghost += [(x0 - g, x1 + g, y1 + 0.02, y1 + g, z0 - g, z1 + g), (x0 - g, x1 + g, y0 - g, y0 - 0.04, z0 - g, z1 + g)]

# ---------------------------------------------------------------- docking bay
PAL = dict(deck="deck_grey", plate="dplate", low="paint_bay_low", high="paint_bay", belt="paint_navy", line="brass", dark="paint_dark", pier="paint_bay", crane="paint_orange", frame="paint_navy")
def bay(): return H.bay("exch_bay", 21, PAL)

# ---------------------------------------------------------------- the docks: a hall as long as the station is wide
DZ, DH = 80, 5.2; DOORS = {"l": (16.2, 48.6), "r": (37.6, 70.0)}; ARCHES = (3.0, 7.4, 13.3, 19.1, 26.9, 34.7, 40.0, 46.2, 51.5, 59.3, 67.1, 72.9, 79.3); BELTS = ((9, 33), (42, 66))
def planter(s, x0, x1, z0, z1, y=0.7):
    s.box(x0, x1, 0.06, y, z0, z1, "marble", 0.012, wear=0); s.box(x0 + 0.03, x1 - 0.03, 0, 0.06, z0 + 0.03, z1 - 0.03, "brass", 0.004); ring_(s, x0 - 0.01, x1 + 0.01, z0 - 0.01, z1 + 0.01, 0.07, y, y + 0.025, "brass", 0.004); s.box(x0 + 0.05, x1 - 0.05, y - 0.03, y + 0.005, z0 + 0.05, z1 - 0.05, "soil", 0)
    n = max(2, round((z1 - z0) / 0.42))
    for i in range(n): z = z0 + (z1 - z0) * (i + 0.5) / n + s.r.uniform(-0.05, 0.05); x = (x0 + x1) / 2 + s.r.uniform(-0.08, 0.08); plant(s, x, y, z, s.r.uniform(0.55, 1.05), "leaf" if i % 2 else "leaf_dark", 15, (x0 + 0.02, x1 - 0.02) if x0 > 12 or x1 < 12 else None)
def docks():
    s = new("exch_docks", 31, 1.5, 1.3); nodes = [("body" if k == 4 else f"part{k}") for k in range(9)]
    def part(z): k = min(8, max(0, int((z + 90) / 20))); s.node("body" if k == 4 else f"part{k}")
    x0, x1 = 8, 16
    for k in range(9):   # in stretches, so that only those in sight are drawn
        off(s); a, b = max(-DZ, -90 + 20 * k), min(DZ, -70 + 20 * k); part((a + b) / 2); belts = [(min(q * c, q * d), max(q * c, q * d)) for q in (-1, 1) for c, d in BELTS]; hole = [(10.7, 13.3, c - 0.3, d + 0.3) for c, d in belts]
        slabs(s, x0, x1, a, b, "terrazzo", 1.6, joint="brass", holes=hole + [(8, 8.6, a, b), (15.4, 16, a, b)], sz=1.6667)
        for e0, e1 in ((8, 8.6), (15.4, 16)): slabs(s, e0, e1, a, b, "marble_floor", 0.6, sz=1.6667); s.box(e1 if e0 < 12 else e0, (e1 if e0 < 12 else e0) + 0.02, -0.01, 0.002, a, b, "brass", 0)
        # ceiling: ivory coffers either side of a long lay-light
        for c0, c1 in ((8, 10.9), (13.1, 16)): panels(s, c0, c1, a, b, DH, "paint_ivory", 1.45, (), 0.04, 0.02, 1.6667)
        s.box(10.9, 13.1, DH - 0.02, DH + 0.02, a, b, "void", 0)
        for c in (10.9, 13.0): s.box(c, c + 0.1, DH - 0.16, DH, a, b, "brass", 0.006)
        n = 8; w = (b - a) / n
        for i in range(n): s.box(11.04, 12.96, DH - 0.06, DH - 0.035, a + i * w + 0.05, a + (i + 1) * w - 0.05, "glow_sky", 0); s.box(11.0, 13.0, DH - 0.12, DH, a + i * w - 0.05, a + i * w + 0.05, "paint_navy", 0.006)
        s.box(11.96, 12.04, DH - 0.1, DH, a, b, "paint_navy", 0.004)
        for side, at in (("l", 8), ("r", 16)):
            H_ = []
            for c in DOORS[side]:
                for q in (-1, 1): H_ += [(q * c - 2, q * c + 2, 0, 3.2), (q * c + 3.75, q * c + 8.15, 0.95, 3.1), (q * c - 8.15, q * c - 3.75, 0.95, 3.1)]
            if side == "r": H_.append((-2, 2, 0, 3.2))
            u0, u1 = on(s, side, at, a, b); Hs = [(min(along(side, h[0]), along(side, h[1])) - 0.01, max(along(side, h[0]), along(side, h[1])) + 0.01, h[2] - (0.01 if h[2] else 0), h[3] + 0.01) for h in H_]
            band(s, u0, u1, 0, 0.3, 0.05, "marble", 0.006, Hs, 0); clad(s, u0, u1, 0.3, 3.44, "stone", 1.6667, 1.05, Hs, brick=True); band(s, u0, u1, 3.44, 3.5, 0.06, "brass", 0.004, (), 0); band(s, u0, u1, 3.5, 4.36, 0.035, "paint_navy", 0.004, (), 0); band(s, u0, u1, 4.36, 4.42, 0.05, "brass", 0.003, (), 0); clad(s, u0, u1, 4.42, DH - 0.02, "paint_ivory", 1.6667, 0.8)
            for h in Hs:
                m = (h[0] + h[1]) / 2
                if not u0 <= m < u1: continue
                if h[2] == 0: portalframe(s, h[0] + 0.01, h[1] - 0.01, 0, 3.2, "marble", "brass", 0.24, 0.1)
                else: z = along(side, m); H.window(s, side, at, z - 2.2, z + 2.2, "marble", "brass"); on(s, side, at, a, b)
    off(s)
    for q in (-1, 1):
        for z in ARCHES:   # ribs: a pilaster each side, a quarter circle, a beam across
            z *= q; part(z); w = 0.2
            for sg, x in ((1, 8), (-1, 16)):
                s.box(x, x + sg * 0.12, 0, 0.34, z - w - 0.03, z + w + 0.03, "marble", 0.008, wear=0); s.box(x, x + sg * 0.1, 0.34, 3.5, z - w, z + w, "walnut", 0.006, wear=0); s.box(x, x + sg * 0.115, 0.34, 3.5, z - 0.02, z + 0.02, "brass", 0.003); s.box(x, x + sg * 0.16, 3.42, 3.56, z - w - 0.02, z + w + 0.02, "brass", 0.005)
                r = 1.5; arc = [(x + sg * (0.14 + r * (1 - math.cos(t))), 3.42 + r * math.sin(t)) for t in [math.pi / 2 * i / 10 for i in range(11)]]
                for i in range(10): (a0, b0), (a1, b1) = arc[i], arc[i + 1]; p = [(x, b0), (a0, b0), (a1, b1), (x, b1)]; s.prism(p if sg > 0 else p[::-1], z - w, z + w, "paint_ivory", 0, wear=0); s.prism([(a0, b0), (a0 + sg * 0.02, b0 - 0.012), (a1 + sg * 0.012, b1 - 0.02), (a1, b1)], z - 0.03, z + 0.03, "brass", 0)
            s.box(8, 16, 4.92, DH, z - w, z + w, "paint_ivory", 0.01, wear=0); s.box(9.6, 14.4, 4.9, 4.93, z - 0.03, z + 0.03, "brass", 0.002)
            for x in (9.1, 14.9): s.lathe((x, 4.92, z), (0, -1, 0), [(0, 0.06), (0.1, 0.05), (0.11, 0.1), (0.17, 0.13), (0.2, 0.12)], "brass", 24); s.lathe((x, 4.73, z), (0, -1, 0), [(0, 0.118), (0.02, 0.122), (0.08, 0.09), (0.11, 0.02)], "glow_globe", 24)
        for c, d in BELTS:   # moving floors: ribbed rubber between brass sills
            lo, hi = sorted((q * c, q * d)); n = round((hi - lo) / 2)
            for i in range(n):
                z0, z1 = lo + (hi - lo) * i / n, lo + (hi - lo) * (i + 1) / n; part((z0 + z1) / 2)
                for e in (10.7, 11.93, 13.2): s.box(e, e + (0.14 if e > 11 and e < 13 else 0.1), -0.02, 0.006, z0, z1, "brass", 0.002)
            for z in (lo, hi): part(z); s.box(10.7, 13.3, -0.02, 0.006, z - 0.3, z + 0.3, "dplate", 0.003); [s.box(x, x + 0.9, 0.004, 0.008, z - 0.04, z + 0.04, "line_white", 0) for x in (10.85, 12.25)]
        for z in (5, 32.4, 64.8): part(q * z); planter(s, 8, 8.8, q * z - 1.2, q * z + 1.2)
        for z in (9.7, 16.1): part(q * z); planter(s, 15.2, 16, q * z - 1.5, q * z + 1.5)
        for side, x in (("l", 8.0), ("r", 16.0)):
            for c in DOORS[side]:
                for e in (-5.95, 5.95): z = q * c + e; part(z); along_z(s, (x + 0.35) if side == "l" else (x - 0.35), z, lambda: bench(s, -1.6, 1.6, -0.34, 0.34, 0, "hide_green" if e < 0 else "hide_oxblood"))
        # the far ends: the Authority's seal on dark stone
        part(q * 79); u0, u1 = on(s, "f" if q < 0 else "b", q * DZ, 8, 16); band(s, u0, u1, 0, 0.3, 0.05, "marble", 0.006, (), 0); wain(s, u0, u1, 0.3, 1.5, "walnut", 1.0); clad(s, u0, u1, 1.5, 4.9, "marble", 1.6, 1.1); band(s, u0, u1, 1.48, 1.54, 0.06, "brass", 0.004, (), 0); ring(s, (u0 + u1) / 2 - 2.6, (u0 + u1) / 2 + 2.6, 1.75, 4.55, 0.07, 0, 0.08, "brass", 0.006); off(s)
    # the berth desk, across from customs, under the board that shows every bay
    s.node("body"); s.box(8, 8.9, 0, 0.14, -2.3, 2.3, "marble", 0.01, wear=0); s.box(8, 8.82, 0.14, 1.02, -2.24, 2.24, "walnut", 0.008, wear=0); s.box(8, 8.96, 1.02, 1.08, -2.36, 2.36, "marble", 0.01, wear=0); s.box(8.0, 8.84, 0.9, 0.93, -2.26, 2.26, "brass", 0.003)
    for i in range(9): z = -2.1 + i * 0.525; s.box(8.82, 8.845, 0.2, 0.88, z - 0.2, z + 0.2, "walnut", 0.008, wear=0)
    for z in (-1.5, 0, 1.5): s.at = frame((8.55, 1.08, z), (0, 0, -1), (1, 0, 0)); s.prism(rrect(-0.34, 0.34, 0, 0.03, 0.008), -0.18, 0.18, "iron", 0.004); s.at = s.at @ Matrix.Rotation(math.radians(-55), 4, 'X'); s.box(-0.31, 0.31, -0.12, 0.2, 0.03, 0.07, "plastic", 0.008); s.box(-0.28, 0.28, -0.09, 0.17, 0.069, 0.073, "glow_desk", 0); s.at = I
    u0, u1 = on(s, "l", 8, -2.3, 2.3); ring(s, u0 - 0.06, u1 + 0.06, 1.44, 3.42, 0.08, 0, 0.14, "brass", 0.006); s.box(u0, u1, 1.5, 3.36, 0, 0.1, "glass_dark", 0); off(s)
    s.nodes = {k: v for k, v in s.nodes.items() if v["f"]}; return s
def along_z(s, x, z, f):
    """Draws something that lies along x so that it lies along z instead."""
    n = len(s.cur["v"]); m = len(s.cur["n"]); f(); R = Matrix(((0, 0, 1), (0, 1, 0), (-1, 0, 0)))
    for i in range(n, len(s.cur["v"])): s.cur["v"][i] = R @ s.cur["v"][i] + V((x, 0, z))
    for i in range(m, len(s.cur["n"])): s.cur["n"][i] = R @ s.cur["n"][i]

# ---------------------------------------------------------------- customs
def customs():
    s = new("exch_customs", 22, 0.8, 0.9); slabs(s, 16, 24.4, -5, 5, "marble_floor", 1.05, joint="brass", holes=[(15, 16.4, -6, -2), (15, 16.4, 2, 6), (24, 25, -6, -2.4), (24, 25, 2.4, 6)], sz=1.0)
    for z in (-0.85, 0.85): s.box(16.4, 24, -0.01, 0.003, z - 0.03, z + 0.03, "brass", 0)
    for side, at, a, b, door in (("f", -5, 16.4, 24, None), ("b", 5, 16.4, 24, None), ("l", 16.4, -5, 5, (-2, 2, 0, 3.2)), ("r", 24, -5, 5, (-2.4, 2.4, 0, 3.2))):
        u0, u1 = on(s, side, at, a, b); H = [(min(along(side, door[0]), along(side, door[1])) - 0.01, max(along(side, door[0]), along(side, door[1])) + 0.01, 0, door[3] + 0.01)] if door else []
        clad(s, u0, u1, 0.28, 1.15, "marble", 1.25, 0.9, H); clad(s, u0, u1, 1.21, 3.28, "stone", 1.25, 1.05, H, brick=True); band(s, u0, u1, 0, 0.28, 0.04, "marble", 0.005, H, 0); band(s, u0, u1, 1.15, 1.21, 0.034, "brass", 0.003, H); band(s, u0, u1, 3.28, 3.6, 0.08, "paint_navy", 0.006, H, 0)
        if door: portalframe(s, H[0][0] + 0.01, H[0][1] - 0.01, 0, 3.2, "marble", "brass", 0.22, 0.07)
    off(s); panels(s, 16.4, 24, -5, 5, 3.6, "paint_ivory", 1.25, [(16.4, 24, -0.62, 0.62)], 0.03); s.box(16.4, 24, 3.56, 3.59, -0.62, 0.62, "paint_navy", 0)
    for z in (-0.64, 0.6): s.box(16.4, 24, 3.5, 3.6, z, z + 0.04, "brass", 0.003)
    for i in range(6): s.box(16.55 + i * 1.25, 17.65 + i * 1.25, 3.53, 3.562, -0.5, 0.5, "glow_panel", 0.004)
    for x in (17.65, 20.15, 22.65):
        for z in (-4.4, -2.5, 2.2, 4.1): spot(s, x - 0.6, 3.57, z)
    # the gate: two pylons and a lintel full of instruments
    for z0, z1, q in ((-1.15, -0.85, 1), (0.85, 1.15, -1)):
        s.box(19.6, 20.4, 0, 0.16, z0, z1, "iron", 0.01); s.box(19.62, 20.38, 0.16, 2.3, z0 + 0.02, z1 - 0.02, "paint_ivory", 0.03, seg=3); e = z1 - 0.02 if q > 0 else z0 + 0.02; s.box(19.72, 20.28, 0.3, 2.15, e - 0.004, e + 0.004, "glass_dark", 0)
        for i in range(7): s.box(19.78, 20.22, 0.42 + i * 0.25, 0.435 + i * 0.25, e - 0.006, e + 0.006, "glow_green", 0)
        for x in (19.615, 20.375): s.box(x - 0.004, x + 0.014, 0.3, 2.1, (z0 + z1) / 2 - 0.012, (z0 + z1) / 2 + 0.012, "brass", 0)
    s.box(19.6, 20.4, 2.3, 2.5, -1.15, 1.15, "paint_ivory", 0.03, seg=3); s.box(19.575, 19.6, 2.33, 2.47, -0.7, 0.7, "glass_dark", 0.003); s.box(19.7, 20.3, 2.292, 2.302, -0.8, 0.8, "glow_panel", 0); s.box(19.4, 20.6, 0, 0.012, -0.85, 0.85, "rubber", 0.003)
    for z0, z1 in ((1.15, 2.2), (-3.6, -1.15)):   # glass fences
        u0, u1 = on(s, "r", 20.05, z0, z1); rail(s, u0, u1, 0, 1.1, "paint_dark", "brass"); off(s)
    # the officer's booth
    x0, x1, z0, z1 = 18.6, 21.6, 2.2, 5.0; s.box(x0, x1, 0, 1.0, z0, z0 + 0.09, "walnut", 0.006); s.box(x0, x0 + 0.09, 0, 1.0, z0, z1, "walnut", 0.006); s.box(x1 - 0.09, x1, 0, 1.0, z0, z1, "walnut", 0.006); s.box(x0 - 0.05, x1 + 0.05, 1.0, 1.05, z0 - 0.07, z0 + 0.4, "marble", 0.008); s.box(x0 - 0.05, x0 + 0.3, 1.0, 1.05, z0, z1, "marble", 0.008); s.box(x1 - 0.3, x1 + 0.05, 1.0, 1.05, z0, z1, "marble", 0.008)
    s.box(x0 - 0.04, x1 + 0.04, 2.45, 2.7, z0 - 0.04, z1, "paint_navy", 0.01); s.box(x0 - 0.05, x1 + 0.05, 2.44, 2.46, z0 - 0.05, z1, "brass", 0.002)
    for x, z in ((x0 + 0.04, z0 + 0.04), (x1 - 0.04, z0 + 0.04), ((x0 + x1) / 2, z0 + 0.04)): s.box(x - 0.025, x + 0.025, 1.05, 2.45, z - 0.025, z + 0.025, "brass", 0.004)
    s.box(x0 + 0.06, x1 - 0.06, 1.22, 2.45, z0 + 0.035, z0 + 0.045, "glass_smoke", 0); [s.box(x - 0.005, x + 0.005, 1.05, 2.45, z0 + 0.06, z1, "glass_smoke", 0) for x in (x0 + 0.04, x1 - 0.04)]
    s.box(x0 + 0.2, x1 - 0.2, 0.7, 0.75, 4.0, 4.9, "iron", 0.006); [s.box(x0 + 0.3 + i * 0.62, x0 + 0.86 + i * 0.62, 1.02 + j * 0.44, 1.41 + j * 0.44, 4.82, 4.85, "plastic", 0.005) for i in range(4) for j in range(3)]; s.box(x0 + 0.3, x1 - 0.3, 2.4, 2.45, 3.2, 3.6, "glow_panel", 0); s.lathe(((x0 + x1) / 2, 0, 3.5), (0, 1, 0), [(0, 0.26), (0.03, 0.26), (0.05, 0.05), (0.42, 0.04), (0.44, 0.2)], "iron", 20); s.soft((x0 + x1) / 2 - 0.25, (x0 + x1) / 2 + 0.25, 0.44, 0.54, 3.25, 3.75, "hide_black", 0.04)
    # the belt scanner
    x0, x1, z0, z1 = 18.2, 21.8, -5, -3.6; s.box(x0, x1, 0, 0.62, z0 + 0.1, z1 - 0.04, "paint_ivory", 0.02); s.box(x0 + 0.02, x1 - 0.02, 0, 0.1, z0 + 0.1, z1 - 0.02, "iron", 0.005); s.box(x0 + 0.05, x1 - 0.05, 0.62, 0.68, z0 + 0.25, z1 - 0.18, "rubber", 0.01)
    for z in (z0 + 0.16, z1 - 0.18): s.box(x0, x1, 0.62, 0.74, z, z + 0.08, "steel", 0.008)
    for x in (x0 + 0.04, x1 - 0.04): s.cyl((x, 0.62, z0 + 0.25), (x, 0.62, z1 - 0.18), 0.055, "steel", 16)
    s.box(19.1, 20.9, 0.62, 1.5, z0 + 0.06, z1, "paint_ivory", 0.05, seg=3); s.box(19.08, 20.92, 1.3, 1.36, z0 + 0.05, z1 + 0.008, "paint_navy", 0.004)
    for x in (19.09, 20.91): s.box(x - 0.006, x + 0.006, 0.69, 1.2, z0 + 0.3, z1 - 0.22, "void", 0); [s.box(x - 0.012, x + 0.012, 0.7, 1.2, z0 + 0.32 + i * 0.11, z0 + 0.415 + i * 0.11, "rubber", 0.002) for i in range(8)]
    s.box(19.3, 20.2, 0.8, 1.22, z1 - 0.004, z1 + 0.012, "glass_dark", 0.003); s.box(20.35, 20.7, 0.85, 1.15, z1 - 0.004, z1 + 0.01, "iron", 0.003); [s.lathe((20.42 + i * 0.1, 1.0, z1 + 0.01), (0, 0, 1), [(0, 0.028), (0.012, 0.026)], m, 16) for i, m in enumerate(("glow_green", "glow_amber", "red"))]
    case(s, 18.35, 18.85, -4.7, -4.0, 0.68, 0.32, "hide_black", "brass"); return s

# ---------------------------------------------------------------- the trading hall
def column(s, x, z):
    q = 0.27; s.box(x - 0.35, x + 0.35, 0, 0.3, z - 0.35, z + 0.35, "marble", 0.012, wear=0); s.box(x - 0.33, x + 0.33, 0.3, 0.345, z - 0.33, z + 0.33, "brass", 0.006)
    def shaft(y0, y1, mat, r=0.3):
        c = 0.07; p = [(x - r + c, z - r), (x + r - c, z - r), (x + r, z - r + c), (x + r, z + r - c), (x + r - c, z + r), (x - r + c, z + r), (x - r, z + r - c), (x - r, z - r + c)]; inlay(s, p, y0 + 0.01, mat, y1 - y0)
    shaft(0.34, 4.28, "marble"); shaft(4.9, 13.5, "stone", 0.29)
    for dx, dz in ((1, 1), (1, -1), (-1, 1), (-1, -1)): s.cyl((x + dx * q, 0.35, z + dz * q), (x + dx * q, 4.25, z + dz * q), 0.013, "brass", 10); s.cyl((x + dx * q, 4.95, z + dz * q), (x + dx * q, 12.9, z + dz * q), 0.013, "brass", 10)
    for y, h, r, m in ((4.24, 0.04, 0.33, "brass"), (4.28, 0.64, 0.345, "marble"), (4.92, 0.04, 0.335, "brass"), (9.0, 0.05, 0.32, "brass"), (12.9, 0.06, 0.32, "brass"), (12.96, 0.5, 0.34, "marble"), (13.46, 0.5, 0.35, "paint_ivory")): s.box(x - r, x + r, y, y + h, z - r, z + r, m, 0.006, wear=0.2)
    for sg in (-1, 1):   # lamps on the two sides that face along the hall
        s.box(x + sg * 0.3 - 0.03, x + sg * 0.3 + 0.03, 2.3, 2.95, z - 0.05, z + 0.05, "brass", 0.006); s.box(x + sg * 0.335 - 0.012, x + sg * 0.335 + 0.012, 2.36, 2.89, z - 0.032, z + 0.032, "glow_lamp", 0.003)
def hall():
    s = new("exch_hall", 23, 1.2, 1.6); x0, x1 = 24.4, 52.4
    # floor: terrazzo field, a black border that follows the columns, an eight-sided figure round the post
    border = [(24.4, 52.4, -8.8, -8.0), (24.4, 52.4, 8.0, 8.8), (28.0, 28.8, -8, 8), (48.0, 48.8, -8, 8)]
    slabs(s, x0, x1, -12, 12, "terrazzo", 1.4, joint="brass", holes=border, sz=1.3333)
    for a, b, c, d in border: slabs(s, a, b, c, d, "marble_floor", 1.4 if b - a > 2 else 0.8, sz=0.8 if b - a > 2 else 1.3333); [s.box(a, b, -0.01, 0.002, q - 0.012, q + 0.012, "brass", 0) for q in (c, d)] if b - a > 2 else [s.box(q - 0.012, q + 0.012, -0.01, 0.002, c, d, "brass", 0) for q in (a, b)]
    c = (PX, 0); inlay(s, octagon(c, 4.6), 0, "brass", 0.0022); inlay(s, octagon(c, 4.55), 0, "marble_floor", 0.003); inlay(s, octagon(c, 3.95), 0, "brass", 0.0036); inlay(s, octagon(c, 3.9), 0, "terrazzo_navy", 0.0044); inlay(s, octagon(c, 3.2), 0, "brass", 0.005); inlay(s, octagon(c, 3.15), 0, "terrazzo", 0.0058)
    for k in range(8): a = math.tau * k / 8; r = 3.55; p = (c[0] + r * math.cos(a), r * math.sin(a)); t = (-math.sin(a), math.cos(a)); n = (math.cos(a), math.sin(a)); inlay(s, [(p[0] + n[0] * 0.22, p[1] + n[1] * 0.22), (p[0] + t[0] * 0.5, p[1] + t[1] * 0.5), (p[0] - n[0] * 0.22, p[1] - n[1] * 0.22), (p[0] - t[0] * 0.5, p[1] - t[1] * 0.5)], 0, "brass", 0.0056)
    # ground-floor walls
    DO = {"f": [(29.5, 31.5, 0, 2.5)], "b": [(41, 43, 0, 2.5)], "l": [(-2.4, 2.4, 0, 3.2)], "r": []}
    for side, at, a, b in (("f", -12, x0, x1), ("b", 12, x0, x1), ("l", x0, -12, 12), ("r", x1, -12, 12)):
        u0, u1 = on(s, side, at, a, b); H = [(min(along(side, d[0]), along(side, d[1])) - 0.01, max(along(side, d[0]), along(side, d[1])) + 0.01, d[2], d[3] + 0.01) for d in DO[side]]
        band(s, u0, u1, 0, 0.32, 0.05, "marble", 0.006, H, 0); clad(s, u0, u1, 0.32, 3.75, "stone", 1.4, 1.14, H, brick=True); band(s, u0, u1, 3.75, 3.8, 0.04, "brass", 0.003); band(s, u0, u1, 3.8, 4.4, 0.03, "paint_navy", 0.004, (), 0)
        for h in H: portalframe(s, h[0] + 0.01, h[1] - 0.01, 0, h[3] - 0.01, "marble", "brass", 0.24, 0.08)
        if side in "fb":
            for x in COLS[:-1]:   # flat piers behind the columns, with a lamp on each
                u = along(side, x)
                if not any(h[0] - 0.5 < u < h[1] + 0.5 for h in H): s.box(u - 0.3, u + 0.3, 0.32, 3.75, 0.02, 0.07, "marble", 0.006, wear=0); s.at = s.at @ Matrix.Translation((0, 0, 0.05)); sconce(s, u, 2.5); u0, u1 = on(s, side, at, a, b)
    # gallery floor, its edge and its underside
    off(s); carpet = dict(mat="carpet", size=2.4, y=GAL)
    slabs(s, x0, x1, -12, -WELL, holes=(), **carpet); slabs(s, x0, x1, WELL, 12, **carpet); slabs(s, x0, 28.4, -WELL, WELL, **carpet); slabs(s, 48.4, x1, -WELL, WELL, **carpet)
    for a, b, c0, d in ((x0, x1, -12, -WELL), (x0, x1, WELL, 12), (x0, 28.4, -WELL, WELL), (48.4, x1, -WELL, WELL)): panels(s, a, b, c0, d, GAL - 0.4, "paint_ivory", 1.2, (), 0.03); s.box(a + 0.02, b - 0.02, GAL - 0.4, GAL - 0.03, c0 + 0.02, d - 0.02, "void", 0)
    for x in [24.4 + 1.2 * (i + 0.5) for i in range(23)][1::2]:
        for z in (-10.2, 10.2): spot(s, x, 4.37, z, 0.09)
    for z in (-6.6, -3.3, 0, 3.3, 6.6): [spot(s, x, 4.37, z, 0.09) for x in (26.4, 50.4)]
    for side, at, a, b in (("f", -WELL, 28.4, 48.4), ("b", WELL, 28.4, 48.4)):   # seen from inside the well
        u0, u1 = on(s, side, at, a, b); fascia(s, u0, u1)
    u0, u1 = on(s, "r", 48.4, -WELL, WELL); fascia(s, u0, u1, [(-1.95, 1.95, GAL - 0.6, GAL + 2)]); u0, u1 = on(s, "l", 28.4, -WELL, WELL); fascia(s, u0, u1)
    edges = [c for c in COLS]
    for q in range(4):
        for sg in (-1, 1): u0, u1 = on(s, "f", sg * WELL if sg > 0 else -WELL - 0.1, edges[q] + 0.35, edges[q + 1] - 0.35); rail(s, u0, u1, GAL)
    for at, spans in ((28.3, [(-8.05, 8.05)]), (48.4, [(-8.05, -1.8), (1.8, 8.05)])):
        for a, b in spans: u0, u1 = on(s, "l", at, a, b); rail(s, u0, u1, GAL)
    off(s)
    for x in COLS: [column(s, x, z) for z in (-WELL, WELL)]
    # gallery walls: walnut below, pale stone above, office doors that are not yours
    for side, at, a, b in (("f", -12, x0, x1), ("b", 12, x0, x1)):
        u0, u1 = on(s, side, at, a, b, GAL); doors = [along(side, x) for x in (33.4, 43.4)]; H = [(d - 0.62, d + 0.62, 0, 2.5) for d in doors]; band(s, u0, u1, 0, 0.16, 0.035, "walnut", 0.004, H, 0); wain(s, u0, u1, 0.16, 1.5, "walnut", 1.0, holes=H); band(s, u0, u1, 1.5, 1.55, 0.05, "brass", 0.004, H); clad(s, u0, u1, 1.55, 4.2, "stone", 1.4, 1.32, H, brick=True); mould(s, u0, u1, 4.2, "paint_ivory", 0.2, 0.12)
        for d in doors:
            ring(s, d - 0.62, d + 0.62, -0.06, 2.5, 0.12, 0, 0.07, "walnut", 0.006, wear=0); s.box(d - 0.5, d + 0.5, 0, 2.38, -0.004, 0.01, "void", 0)
            for q in (-1, 1): p0, p1 = sorted((d + q * 0.006, d + q * 0.498)); ring(s, p0, p1, 0.01, 2.37, 0.09, 0.01, 0.04, "walnut", 0.004, wear=0); s.box(p0 + 0.09, p1 - 0.09, 0.1, 0.85, 0.01, 0.03, "walnut", 0.006, wear=0); s.box(p0 + 0.09, p1 - 0.09, 0.85, 2.28, 0.012, 0.018, "glass_office", 0); s.lathe((d + q * 0.06, 1.05, 0.04), (0, 0, 1), [(0, 0.026), (0.004, 0.026), (0.01, 0.012), (0.04, 0.012), (0.048, 0.026), (0.062, 0.024), (0.068, 0.01)], "brass", 20)
        for x in (30.9, 35.9, 40.9, 45.9): sconce(s, along(side, x) - 1.4, 2.45); sconce(s, along(side, x) + 1.4, 2.45)
    off(s)
    for x in (30.9, 35.9, 40.9, 45.9): bench(s, x - 0.95, x + 0.95, 11.3, 11.95, GAL); bench(s, x - 0.95, x + 0.95, -11.95, -11.3, GAL)
    for x in (35.9, 45.9): bench(s, x - 0.95, x + 0.95, 8.0, 8.7); bench(s, x - 0.95, x + 0.95, -8.7, -8.0)
    # members' boxes: a walnut front, brass mullions, warm smoked glass, a drawn curtain here and there
    for side, at in (("f", -8.9), ("b", 8.9)):
        u0, u1 = on(s, side, at, x0, x1); band(s, u0, u1, 9.2, 10.15, 0.04, "walnut", 0.005, (), 0); mould(s, u0, u1, 9.14, "paint_ivory", 0.16, 0.12, True); band(s, u0, u1, 10.15, 10.22, 0.1, "brass", 0.005); band(s, u0, u1, 12.75, 14, 0.06, "paint_ivory", 0.006, (), 0); band(s, u0, u1, 12.75, 12.8, 0.1, "brass", 0.004); s.box(u0, u1, 10.2, 12.8, -1.4, -1.36, "box_back", 0); s.box(u0, u1, 10.2, 10.24, -1.4, 0, "walnut", 0); s.box(u0, u1, 12.72, 12.76, -1.4, 0, "paint_ivory", 0)
        n = 28
        for i in range(n + 1): u = u0 + (u1 - u0) * i / n; big = i % 5 == 4; s.box(u - (0.05 if big else 0.018), u + (0.05 if big else 0.018), 10.2, 12.8, -0.03, 0.05 if big else 0.02, "brass", 0.004)
        s.box(u0, u1, 10.2, 12.8, -0.006, 0.0, "glass_smoke", 0); s.box(u0, u1, 11.9, 11.93, -0.02, 0.018, "brass", 0.003)
        for i in range(0, n, 2):
            k = s.r.random(); u = u0 + (u1 - u0) * (i + 0.5) / n; w = (u1 - u0) / n
            if k < 0.4: drape(s, u - w * 0.5, u + w * 1.4, 10.25, 12.7, -0.16, "velvet", 8, 0.05)
            if k > 0.3: s.lathe((u + w, 12.2, -0.9), (0, 1, 0), [(0, 0.16), (0.2, 0.1)], "glow_lamp", 18); s.cyl((u + w, 12.4, -0.9), (u + w, 12.72, -0.9), 0.008, "brass", 6)
            if k > 0.55: s.soft(u + w * 0.3, u + w * 1.1, 10.24, 10.95, -1.1, -0.6, "hide_green", 0.1, 0.04)
        for i in range(5): u = along(side, COLS[i]); s.box(u - 0.35, u + 0.35, 9.1, 14, 0, 0.1, "stone", 0.006, wear=0)
        off(s); panels(s, x0, x1, *sorted((at, at + (3.1 if at > 0 else -3.1))), 9.2, "paint_ivory", 1.2, (), 0.03); [spot(s, x, 9.17, (at + (1.5 if at > 0 else -1.5)), 0.08) for x in [25.6 + 2.4 * i for i in range(12)]]
    # the two tall end walls
    for side, at in (("l", x0), ("r", x1)):
        u0, u1 = on(s, side, at, -12, 12, GAL); door = [(-1.01, 1.01, 0, 2.51)] if side == "r" else []; band(s, u0, u1, 0, 0.16, 0.035, "walnut", 0.004, door, 0); wain(s, u0, u1, 0.16, 1.5, "walnut", 1.0, holes=door and [(-1.01, 1.01, 0, 2.51)]); band(s, u0, u1, 1.5, 1.55, 0.05, "brass", 0.004, door); clad(s, u0, u1, 1.55, 9.2, "stone", 1.5, 1.28, door, brick=True)
        for u in (-6.8, -3.8, 3.8, 6.8) if side == "r" else (-6.9, 6.9): s.box(u - 0.28, u + 0.28, 1.55, 9.2, 0.02, 0.1, "marble", 0.006, wear=0); s.box(u - 0.3, u + 0.3, 8.0, 8.06, 0.02, 0.12, "brass", 0.004); s.at = s.at @ Matrix.Translation((0, 0, 0.08)); sconce(s, u, 2.6); on(s, side, at, -12, 12, GAL)
        if side == "r":
            portalframe(s, -1, 1, 0, 2.5, "marble", "brass", 0.3, 0.1)
            # the eye of the Authority
            rings = [(2.45, "marble"), (2.3, "brass"), (2.22, "paint_ivory"), (1.92, "brass"), (1.86, "paint_navy"), (1.5, "brass"), (1.44, "paint_ivory"), (1.12, "brass"), (1.04, "paint_navy"), (0.78, "brass"), (0.7, "void")]
            for q, (r, m) in enumerate(rings): d = 0.1 + q * 0.012 + (0.009 if m == "brass" else 0); i = rings[q + 1][0] - 0.02 if q < len(rings) - 1 else 0.001; s.lathe((0, 6.2, 0), (0, 0, 1), [(0, r), (d - 0.012, r), (d, r - 0.012), (d, i)], m, 72, wear=0.1)
            for k in range(24): a = math.tau * k / 24; s.lathe((2.07 * math.sin(a), 6.2 + 2.07 * math.cos(a), 0.12), (0, 0, 1), [(0, 0.035), (0.008, 0.035), (0.014, 0.02)], "brass", 12)
        else: ring(s, -4.25, 4.25, 2.35, 6.75, 0.12, 0, 0.16, "brass", 0.01); s.box(-4.15, 4.15, 2.45, 6.65, 0, 0.1, "glass_dark", 0); s.box(-4.5, 4.5, 2.1, 2.35, 0, 0.1, "marble", 0.008, wear=0); s.box(-4.5, 4.5, 6.75, 7.0, 0, 0.1, "marble", 0.008, wear=0)
    off(s)
    # ceiling: a lit lay-light in a deep brass grid, ivory coffers round it
    L = (29.4, 47.4, -6.4, 6.4); panels(s, x0, x1, -8.9, 8.9, 14, "paint_ivory", 1.6, [L], 0.04); ring_(s, L[0] - 0.35, L[1] + 0.35, L[2] - 0.35, L[3] + 0.35, 0.35, 13.3, 14, "paint_ivory", 0.02); ring_(s, L[0] - 0.02, L[1] + 0.02, L[2] - 0.02, L[3] + 0.02, 0.05, 13.28, 13.4, "brass", 0.006); s.box(L[0], L[1], 13.82, 13.86, L[2], L[3], "glow_sky", 0)
    for i in range(1, 12): x = L[0] + (L[1] - L[0]) * i / 12; b = i % 3 == 0; s.box(x - (0.09 if b else 0.02), x + (0.09 if b else 0.02), 13.35 if b else 13.6, 13.82, L[2], L[3], "paint_ivory" if b else "brass", 0.005)
    for i in range(1, 8): z = L[2] + (L[3] - L[2]) * i / 8; b = i % 4 == 0; s.box(L[0], L[1], 13.35 if b else 13.6, 13.82, z - (0.09 if b else 0.02), z + (0.09 if b else 0.02), "paint_ivory" if b else "brass", 0.005)
    for x in (26.6, 50.2): [s.box(x - 0.7, x + 0.7, 13.93, 13.97, z - 0.35, z + 0.35, "glow_panel", 0) for z in (-6, -2, 2, 6)]
    for z in (-5.4, 5.4):   # the members' lifts: brass doors that do not open for you
        u0, u1 = on(s, "r", x1, z - 0.75, z + 0.75); portalframe(s, u0, u1, 0, 2.4, "marble", "brass", 0.3, 0.1); m = (u0 + u1) / 2; s.box(u0, u1, 0, 2.4, 0.0, 0.03, "void", 0)
        for q in (-1, 1):
            a, b = sorted((m + q * 0.004, m + q * 0.75)); s.box(a, b, 0.01, 2.4, 0.024, 0.036, "brass", 0.003)
            for k in range(5): c = a + 0.06 + k * 0.128; s.box(c, c + 0.1, 0.12 + 0.07 * (k if q > 0 else 4 - k), 2.28 - 0.07 * (k if q > 0 else 4 - k), 0.034, 0.044, "brass", 0.005)
        s.plate(u1 + 0.36, u1 + 0.46, 1.0, 1.26, 0.02, 0.034, "brass", 0.01, 0.003); s.lathe((u1 + 0.41, 1.13, 0.034), (0, 0, 1), [(0, 0.024), (0.006, 0.024), (0.01, 0.018)], "glow_red", 18)
    off(s); stair(s); post(s); counters(s); return s
def fascia(s, u0, u1, holes=()):
    """The gallery's edge: a brass line, the slot the ticker runs in, a lit cove under it."""
    band(s, u0, u1, GAL - 0.46, GAL + 0.06, 0.05, "marble", 0.006, holes, 0); band(s, u0, u1, GAL + 0.06, GAL + 0.1, 0.08, "brass", 0.004, holes); band(s, u0, u1, GAL - 0.5, GAL - 0.46, 0.08, "brass", 0.004, holes); band(s, u0, u1, GAL - 0.4, GAL, 0.056, "glass_dark", 0, holes)
def stair(s):
    W = 1.8
    for i in range(STEPS):
        x, y = SX + i * TREAD, GAL * (i + 1) / STEPS; s.box(x, x + TREAD + 0.02, y - 0.05, y, -W, W, "terrazzo", 0.006, wear=0); s.box(x + 0.02, x + 0.04, y - 0.2, y - 0.05, -W, W, "marble", 0.002, wear=0); s.box(x - 0.012, x + 0.035, y - 0.014, y + 0.003, -W, W, "brass", 0.003); s.box(x + 0.03, x + TREAD + 0.012, y, y + 0.012, -1.05, 1.05, "carpet", 0.004, wear=0); s.box(x + 0.008, x + 0.026, y - 0.2, y, -1.05, 1.05, "carpet", 0.003, wear=0); s.cyl((x + TREAD - 0.004, y + 0.018, -1.12), (x + TREAD - 0.004, y + 0.018, 1.12), 0.008, "brass", 8)
    k = GAL / (STEPS * TREAD); x1 = 48.4
    for z in (-1.95, 1.8):
        s.prism([(SX - 0.1, 0), (x1, 0), (x1, GAL + 0.1), (SX - 0.1, 0.17)], z, z + 0.15, "marble", 0.006, wear=0); m = z + 0.075
        s.prism([(SX - 0.1, 0.17), (x1, GAL + 0.1), (x1, GAL + 0.13), (SX - 0.1, 0.2)], z - 0.015, z + 0.165, "brass", 0.004); top = lambda x: 0.17 + (x - SX + 0.1) * (GAL - 0.07) / (x1 - SX + 0.1)
        for i in range(6):
            a, b = SX + 0.02 + i * 1.11, SX + 0.02 + (i + 1) * 1.11; s.prism([(a + 0.03, top(a) + 0.06), (b - 0.03, top(b) + 0.06), (b - 0.03, top(b) + 0.86), (a + 0.03, top(a) + 0.86)], m - 0.006, m + 0.006, "glass_rail", 0)
            for q in (a,) + ((b,) if i == 5 else ()): s.box(q - 0.02, q + 0.02, top(q), top(q) + 0.92, m - 0.02, m + 0.02, "paint_dark", 0.004)
        s.tube([(SX - 0.04, top(SX) + 0.93, m), (x1, top(x1) + 0.93, m)], 0.026, "brass", 14)
        s.box(SX - 0.3, SX + 0.02, 0, 1.15, m - 0.16, m + 0.16, "marble", 0.01, wear=0); s.box(SX - 0.32, SX + 0.04, 1.15, 1.19, m - 0.18, m + 0.18, "brass", 0.006); s.lathe((SX - 0.14, 1.19, m), (0, 1, 0), [(0, 0.07), (0.02, 0.07), (0.05, 0.03), (0.16, 0.025), (0.19, 0.06)], "brass", 24); s.lathe((SX - 0.14, 1.38, m), (0, 1, 0), [(0, 0.03)] + [(0.13 - 0.13 * math.cos(t), 0.13 * math.sin(t)) for t in [math.pi * i / 12 for i in range(2, 12)]] + [(0.26, 0.01)], "glow_globe", 28)
        u0, u1 = on(s, "f" if z > 0 else "b", z + 0.15 if z > 0 else z, SX, x1)   # panelling on the outer faces
        for i in range(5):
            a = u0 + (u1 - u0) * i / 5; b = u0 + (u1 - u0) * (i + 1) / 5; lo = min(a, b) if z > 0 else -max(a, b); X0 = lo; Y0 = 0.17 + (X0 - SX) * k
            if Y0 > 0.8: s.prism([(a + 0.12, 0.35), (b - 0.12, 0.35), (b - 0.12, (Y0 if z < 0 else Y0 + k * 1.34) - 0.18), (a + 0.12, (Y0 + k * 1.34 if z < 0 else Y0) - 0.18)], 0, 0.012, "marble", 0.008, wear=0)
        off(s)
def post(s):
    c = (PX, 0); octa(s, c, 0, [(0, 2.08), (0.16, 2.08)], "marble", wear=0); octa(s, c, 0.16, [(0, 2.02), (0.82, 2.02)], "walnut", wear=0); octa(s, c, 0.98, [(0, 2.12), (0.03, 2.2), (0.09, 2.2), (0.12, 2.17)], "marble", wear=0); octa(s, c, 0.14, [(0, 2.1), (0.03, 2.1)], "brass"); octa(s, c, 0.93, [(0, 2.06), (0.03, 2.06)], "brass")
    for k in range(8):
        a = math.tau * k / 8; w = (math.cos(a), 0, math.sin(a)); s.at = facing((PX + w[0] * 2.02, 0, w[2] * 2.02), w); hw = 2.02 * math.tan(math.pi / 8); ring(s, -hw + 0.06, hw - 0.06, 0.24, 0.9, 0.07, 0, 0.03, "walnut", 0.005, wear=0); s.box(-hw + 0.16, hw - 0.16, 0.34, 0.8, 0, 0.012, "walnut", 0.008, wear=0)
        s.tube([(-hw + 0.05, 0.2, 0.05), (-hw + 0.05, 0.2, 0.14), (hw - 0.05, 0.2, 0.14), (hw - 0.05, 0.2, 0.05)], 0.018, "brass", 12, 0.03)
        # a sloped terminal on each side, and the screen bank above it
        s.at = facing((PX + w[0] * 1.62, 1.1, w[2] * 1.62), w); s.prism(rrect(-0.46, 0.46, 0, 0.03, 0.008), -0.2, 0.28, "iron", 0.004); s.at = s.at @ Matrix.Rotation(math.radians(-58), 4, 'X'); s.box(-0.42, 0.42, -0.2, 0.24, 0.03, 0.07, "plastic", 0.008); s.box(-0.38, 0.38, -0.16, 0.2, 0.069, 0.073, "glow_desk", 0)
        s.at = facing((PX + w[0] * 0.55, 0, w[2] * 0.55), w); h2 = 0.55 * math.tan(math.pi / 8); s.box(-h2, h2, 1.1, 6.6, -0.05, 0.0, "marble", 0.004, wear=0); s.box(-h2 - 0.012, -h2 + 0.012, 1.1, 6.6, -0.02, 0.014, "brass", 0.003)
        # the price board
        s.at = facing((PX + w[0] * 2.2, 0, w[2] * 2.2), w); h3 = 2.2 * math.tan(math.pi / 8); s.box(-h3, h3, 4.45, 4.75, -0.2, 0.04, "paint_navy", 0.01, wear=0); s.box(-h3, h3, 7.05, 7.3, -0.2, 0.04, "paint_navy", 0.01, wear=0); s.box(-h3, h3, 4.75, 7.05, -0.2, -0.03, "plastic", 0); s.box(-h3 - 0.03, -h3 + 0.05, 4.45, 7.3, -0.1, 0.06, "brass", 0.006); s.box(h3 - 0.05, h3 + 0.03, 4.45, 7.3, -0.1, 0.06, "brass", 0.006)
        for y in (4.75, 7.03): s.box(-h3, h3, y - 0.012, y + 0.012, 0, 0.056, "brass", 0.003)
    off(s); octa(s, c, 4.4, [(0, 1.9), (0.06, 2.15)], "paint_navy", wear=0); octa(s, c, 7.28, [(0, 2.15), (0.06, 2.1)], "paint_navy", wear=0); octa(s, c, 4.385, [(0, 1.5), (0.02, 1.5)], "brass"); octa(s, c, 4.375, [(0, 1.42), (0.015, 1.42)], "glow_panel")
    for k in range(4): a = math.tau * (k + 0.5) / 4; p = (PX + 1.5 * math.cos(a), 1.5 * math.sin(a)); s.cyl((p[0], 7.3, p[1]), (p[0], 13.5, p[1]), 0.022, "brass", 10); s.lathe((p[0], 7.33, p[1]), (0, 1, 0), [(0, 0.07), (0.02, 0.07), (0.05, 0.03)], "brass", 18)
def counters(s):
    # contracts: a long desk under its own canopy
    s.box(39.8, 44.6, 0, 0.12, -12, -11.24, "marble", 0.006, wear=0); s.box(39.84, 44.56, 0.12, 1.02, -12, -11.28, "walnut", 0.006, wear=0); s.box(39.74, 44.66, 1.02, 1.1, -12, -11.18, "marble", 0.01, wear=0); s.box(39.84, 44.56, 0.98, 1.0, -11.3, -11.262, "brass", 0.003); u0, u1 = on(s, "f", -11.28, 39.9, 44.5); wain(s, u0, u1, 0.16, 0.96, "walnut", 0.92); u0, u1 = on(s, "f", -12, 39.8, 44.6); s.box(u0, u1, 1.1, 2.62, 0, 0.16, "paint_navy", 0.006, wear=0); s.box(u0 - 0.06, u1 + 0.06, 2.62, 3.3, 0, 0.86, "paint_navy", 0.01, wear=0); ring(s, u0 - 0.07, u1 + 0.07, 2.6, 3.32, 0.03, 0.8, 0.88, "brass", 0.004)
    for i in range(4): x = u0 + 0.6 + i * 1.2; s.box(x - 0.4, x + 0.4, 2.6, 2.62, 0.3, 0.7, "glow_panel", 0); s.lathe((x, 1.1, 0.5), (0, 1, 0), [(0, 0.06), (0.012, 0.06), (0.02, 0.012), (0.2, 0.01)], "brass", 18); s.lathe((x - 0.11, 1.31, 0.5), (1, 0, 0), [(0, 0.035), (0.01, 0.045), (0.21, 0.045), (0.22, 0.035)], "lamp_green", 18)
    off(s)
    for x in (39.2, 45.2):
        for z in (-10.85, -9.55): s.lathe((x, 0, z), (0, 1, 0), [(0, 0.15), (0.02, 0.15), (0.04, 0.12), (0.06, 0.03), (0.86, 0.024), (0.88, 0.045), (0.93, 0.045), (0.97, 0.02)], "brass", 24)
        s.tube([(x, 0.88 - 0.22 * math.sin(math.pi * i / 10), -10.85 + 1.3 * i / 10) for i in range(11)], 0.02, "velvet", 10, 0)
    # shipyard: red, loud, with a turbine under glass
    u0, u1 = on(s, "b", 12, 27.4, 32.2); s.box(u0, u1, 0, 0.1, 0, 0.78, "iron", 0.006); s.box(u0 + 0.02, u1 - 0.02, 0.1, 0.96, 0, 0.76, "yard_red", 0.012, wear=0.3); s.box(u0 - 0.04, u1 + 0.04, 0.96, 1.02, 0, 0.8, "steel", 0.008); s.box(u0, u1, 1.02, 2.62, 0, 0.14, "paint_dark", 0.004); s.box(u0 - 0.06, u1 + 0.06, 2.62, 3.3, 0, 0.86, "yard_red", 0.012, wear=0.2); s.box(u0, u1, 2.6, 2.625, 0.3, 0.6, "glow_panel", 0)
    for i in range(3): a = u0 + 0.12 + i * 1.56; s.plate(a, a + 1.44, 0.2, 0.86, 0.76, 0.775, "yard_red", 0.03, 0.005, (3, 2), 0.05, 0.01)
    x = u1 - 0.75; s.box(x - 0.6, x + 0.6, 1.02, 1.08, 0.12, 0.74, "iron", 0.006); s.lathe((x - 0.44, 1.4, 0.42), (1, 0, 0), [(0, 0.09), (0.04, 0.2), (0.12, 0.24), (0.3, 0.22), (0.5, 0.17), (0.62, 0.2), (0.8, 0.26)], "steel", 36)
    for k in range(5): s.lathe((x - 0.38 + k * 0.15, 1.4, 0.42), (1, 0, 0), [(0, 0.25), (0.02, 0.255), (0.03, 0.25)], "copper" if k % 2 else "iron", 32)
    for k in range(6): a = math.tau * k / 6; s.tube([(x - 0.3, 1.4 + 0.25 * math.sin(a), 0.42 + 0.25 * math.cos(a)), (x, 1.4 + 0.27 * math.sin(a + 0.3), 0.42 + 0.27 * math.cos(a + 0.3)), (x + 0.25, 1.4 + 0.22 * math.sin(a), 0.42 + 0.22 * math.cos(a))], 0.01, "copper", 8, 0.1)
    [s.box(x + q - 0.02, x + q + 0.02, 1.08, 1.3, 0.36, 0.48, "iron", 0.004) for q in (-0.2, 0.2)]; s.box(x - 0.6, x + 0.6, 1.08, 1.86, 0.725, 0.735, "glass_rail", 0); [s.box(x + q - 0.005, x + q + 0.005, 1.08, 1.86, 0.14, 0.73, "glass_rail", 0) for q in (-0.595, 0.595)]; s.box(x - 0.61, x + 0.61, 1.855, 1.875, 0.13, 0.75, "steel", 0.004)
    off(s)
    for sg, xs in ((-1, (36.6, 47.0)), (1, (35.6, 46.0))):   # notice cases
        for x in xs: u0, u1 = on(s, "f" if sg < 0 else "b", sg * 11.98, x - 0.4, x + 0.4); w = 0.72; m = (u0 + u1) / 2; s.box(m - w, m + w, 0.85, 3.05, 0.0, 0.06, "paint_dark", 0.006); ring(s, m - w, m + w, 0.85, 3.05, 0.05, 0.05, 0.085, "brass", 0.005)
    off(s)

# ---------------------------------------------------------------- clinic
def clinic():
    s = new("exch_clinic", 24, 0.8, 0.9); slabs(s, 26, 36, -19, -12.4, "tile_floor", 1.6, sz=1.65); slabs(s, 29.5, 31.5, -12.4, -12, "marble_floor", 1.0, sz=0.4)
    for side, at, a, b, door in (("f", -19, 26, 36, None), ("b", -12.4, 26, 36, (29.5, 31.5)), ("l", 26, -19, -12.4, None), ("r", 36, -19, -12.4, None)):
        u0, u1 = on(s, side, at, a, b); H = [(min(along(side, door[0]), along(side, door[1])), max(along(side, door[0]), along(side, door[1])), 0, 2.51)] if door else []
        band(s, u0, u1, 0, 0.14, 0.03, "paint_dark", 0.005, H); clad(s, u0, u1, 0.14, 2.1, "tile", 1.6, 1.96, H, 0.003, 0.02, 0.001); band(s, u0, u1, 2.1, 2.18, 0.035, "paint_teal", 0.004, H, 0); clad(s, u0, u1, 2.18, 3.4, "paint_ivory", 1.6, 1.22, H, 0.006, 0.02)
        if door: portalframe(s, H[0][0], H[0][1], 0, 2.5, "paint_ivory", "steel", 0.12, 0.05)
    off(s); lights = [(27, 29, -17.6, -17.2), (27, 29, -15.6, -15.2), (27, 29, -13.9, -13.5), (30, 32, -17.6, -17.2), (30, 32, -14.4, -14.0), (33.4, 35.4, -17.6, -17.2), (33.4, 35.4, -14.6, -14.2)]; panels(s, 26, 36, -19, -12.4, 3.4, "paint_ivory", 1.0, lights, 0.025); [s.box(a + 0.02, b - 0.02, 3.375, 3.39, c + 0.02, d - 0.02, "glow_clinic", 0) or ring_(s, a, b, c, d, 0.025, 3.36, 3.4, "steel", 0.003) for a, b, c, d in lights]
    # reception
    s.box(29.1, 31.9, 0, 0.1, -15.26, -14.66, "paint_dark", 0.005); s.box(29.1, 31.9, 0.1, 1.02, -15.3, -14.6, "paint_ivory", 0.06, seg=4); s.box(29.06, 31.94, 1.02, 1.08, -15.34, -14.56, "stone", 0.012, wear=0); s.box(29.4, 31.6, 0.16, 0.2, -14.606, -14.59, "glow_med", 0); s.box(30.6, 31.3, 1.12, 1.5, -15.1, -15.06, "plastic", 0.006); s.box(30.63, 31.27, 1.15, 1.47, -15.11, -15.098, "glow_desk", 0); s.box(30.9, 31.0, 1.08, 1.15, -15.1, -15.04, "plastic", 0.003); s.lathe((29.6, 1.08, -14.9), (0, 1, 0), [(0, 0.05), (0.1, 0.055), (0.11, 0.05)], "steel", 18)
    # beds, each with its rail, monitor and curtain
    for i, z in enumerate((-14.1, -16.1, -18.1)):
        for x in (26.5, 28.0):
            for q in (-0.36, 0.36): s.cyl((x, 0.12, z + q), (x, 0.42, z + q), 0.022, "steel", 10); s.lathe((x - 0.02, 0.06, z + q), (1, 0, 0), [(0, 0.05), (0.005, 0.06), (0.035, 0.06), (0.04, 0.05)], "rubber", 16)
        s.box(26.2, 28.3, 0.42, 0.5, z - 0.45, z + 0.45, "paint_ivory", 0.012); s.box(26.12, 26.2, 0.3, 1.05, z - 0.46, z + 0.46, "paint_ivory", 0.03, seg=3); s.box(28.26, 28.31, 0.3, 0.82, z - 0.46, z + 0.46, "paint_ivory", 0.02, seg=3)
        s.soft(26.22, 28.24, 0.5, 0.66, z - 0.42, z + 0.42, "mattress", 0.06, 0.015); s.soft(26.26, 26.74, 0.65, 0.77, z - 0.3, z + 0.3, "sheet", 0.06, 0.03, 8, 0.01); s.soft(27.0 if i else 27.3, 28.2, 0.64, 0.7, z - 0.44, z + 0.44, "blanket_teal", 0.03, 0.012, 12, 0.012)
        for q in (-0.46, 0.46): s.tube([(26.9, 0.5, z + q), (26.9, 0.86, z + q), (27.7, 0.86, z + q), (27.7, 0.5, z + q)], 0.012, "steel", 10, 0.06)
        u0, u1 = on(s, "l", 26, z - 0.8, z + 0.8); m = (u0 + u1) / 2; s.box(u0, u1, 1.25, 1.45, 0.02, 0.07, "paint_teal", 0.008, wear=0); [s.lathe((m - 0.6 + k * 0.17, 1.35, 0.07), (0, 0, 1), [(0, 0.026), (0.02, 0.026), (0.024, 0.02)], mm, 16) for k, mm in enumerate(("white", "glow_green", "steel", "red"))]; screen(s, m + 0.22, m + 0.68, 1.58, 1.9, 0.05, "glow_med"); s.box(m + 0.4, m + 0.5, 1.45, 1.58, 0.03, 0.06, "iron", 0.004); s.tube([(m - 0.43, 1.35, 0.09), (m - 0.4, 1.1, 0.2), (m - 0.2, 0.9, 0.3)], 0.007, "white", 8, 0.1); off(s)
    for z in (-15.1, -17.1): s.box(26, 28.6, 2.36, 2.39, z - 0.015, z + 0.015, "steel", 0.003); s.cyl((28.58, 2.38, z), (28.58, 3.38, z), 0.01, "steel", 8); drape_x(s, 26.1, 27.1, 0.35, 2.34, z, "curtain_teal")
    # stores
    u0, u1 = on(s, "f", -19, 29, 33); s.box(u0, u1, 0, 2.2, 0, 0.44, "paint_ivory", 0.006)
    for i in range(4):
        a = u0 + i * 1.0; front(s, a + 0.02, a + 0.98, 0.1, 0.86, 0.44, "paint_ivory", True, 1); front(s, a + 0.02, a + 0.98, 1.5, 2.16, 0.44, "paint_ivory", True, -1); s.box(a + 0.03, a + 0.97, 0.9, 1.46, 0.43, 0.446, "void", 0); s.box(a + 0.03, a + 0.97, 1.16, 1.17, 0.36, 0.45, "glass_rail", 0)
        for k in range(7): x = a + 0.1 + k * 0.13; h = 0.09 + 0.06 * s.r.random(); s.lathe((x, 0.9, 0.445), (0, 1, 0), [(0, 0.03), (h, 0.03), (h + 0.01, 0.014), (h + 0.03, 0.014)], ("white", "paint_teal", "bottle_amber")[k % 3], 14)
    off(s); bench(s, 33.9, 35.9, -13.08, -12.5, 0, "hide_teal", "steel")
    # the scanner: a bed that slides through a ring
    s.box(33.5, 35.8, 0, 0.12, -17.45, -16.35, "iron", 0.01); s.box(33.6, 35.7, 0.12, 0.66, -17.3, -16.5, "paint_ivory", 0.08, seg=4); s.soft(33.5, 35.2, 0.7, 0.82, -17.2, -16.6, "hide_teal", 0.05, 0.015); s.box(33.5, 35.75, 0.64, 0.71, -17.25, -16.55, "steel", 0.01)
    for q, m, r0, r1 in ((35.1, "paint_ivory", 0.62, 0.9),): s.lathe((q, 1.05, -16.9), (1, 0, 0), [(0, r1 - 0.05), (0.05, r1), (0.45, r1), (0.5, r1 - 0.05), (0.5, r0 + 0.04), (0.46, r0), (0.04, r0), (0, r0 + 0.04), (0, r1 - 0.05)], m, 56)
    s.lathe((35.2, 1.05, -16.9), (1, 0, 0), [(0, 0.621), (0.02, 0.612), (0.28, 0.612), (0.3, 0.621)], "glow_med", 56); s.box(35.0, 35.7, 0.0, 0.5, -17.6, -16.2, "paint_ivory", 0.05, seg=3); u0, u1 = on(s, "r", 36, -18.6, -17.7); screen(s, u0 + 0.1, u1 - 0.1, 1.25, 1.75, 0.02, "glow_med"); off(s); return s
def drape_x(s, x0, x1, y0, y1, z, mat): s.at = Matrix.Translation((0, 0, z)); drape(s, x0, x1, y0, y1, 0, mat, 6, 0.05); off(s)

# ---------------------------------------------------------------- the Low Tithe
def bar():
    s = new("exch_bar", 25, 0.8, 0.9); slabs(s, 36, 50, 12.4, 20, "walnut_floor", 1.75, sz=0.152, joint=None, bevel=0.002); slabs(s, 41, 43, 12, 12.4, "marble_floor", 1.0, sz=0.4)
    for side, at, a, b, door in (("b", 20, 36, 50, None), ("f", 12.4, 36, 50, (41, 43)), ("l", 36, 12.4, 20, None), ("r", 50, 12.4, 20, None)):
        u0, u1 = on(s, side, at, a, b); H = [(door[0], door[1], 0, 2.51)] if door else []; band(s, u0, u1, 0, 0.15, 0.035, "walnut", 0.004, H, 0); wain(s, u0, u1, 0.15, 1.35, "walnut", 0.95, holes=H); band(s, u0, u1, 1.35, 1.4, 0.06, "brass", 0.004, H); clad(s, u0, u1, 1.4, 3.1, "wall_oxblood", 2.0, 1.7, H, 0.002, 0.012); mould(s, u0, u1, 3.1, "walnut", 0.2, 0.12)
        if door: portalframe(s, H[0][0], H[0][1], 0, 2.5, "walnut", "brass", 0.16, 0.06)
    off(s); s.box(36, 50, 3.3, 3.4, 12.4, 20, "ceiling_dark", 0)
    for i in range(7): x = 37 + i * 2; s.box(x - 0.09, x + 0.09, 3.16, 3.3, 12.4, 20, "walnut", 0.006, wear=0)
    for z in (14.9, 17.4): s.box(36, 50, 3.2, 3.3, z - 0.07, z + 0.07, "walnut", 0.006, wear=0)
    # counter
    s.box(39.06, 47.94, 0, 0.14, 17.12, 17.66, "marble", 0.005, wear=0); s.box(39.04, 47.96, 0.14, 1.04, 17.06, 17.7, "walnut", 0.005, wear=0); u0, u1 = on(s, "b", 17.06, 39.04, 47.96); wain(s, u0, u1, 0.18, 1.0, "walnut", 0.89, 0.028); off(s); s.box(38.94, 48.06, 1.04, 1.12, 16.96, 17.74, "marble", 0.018, seg=3, wear=0); s.box(38.96, 48.04, 1.03, 1.045, 16.98, 17.72, "brass", 0.003); s.box(39.1, 47.9, 0.98, 1.0, 17.0, 17.03, "glow_bar", 0)
    s.tube([(39.2, 0.2, 17.05), (39.2, 0.2, 16.88), (47.8, 0.2, 16.88), (47.8, 0.2, 17.05)], 0.024, "brass", 14, 0.05); [s.box(39.2 + i * 1.43 - 0.012, 39.2 + i * 1.43 + 0.012, 0.0, 0.2, 16.87, 16.89, "brass", 0.003) for i in range(7)]
    for i in range(7): stool(s, 39.7 + i * 1.25, 16.5)
    for x in (41.4, 41.62, 41.84): s.lathe((x, 1.12, 17.5), (0, 1, 0), [(0, 0.05), (0.012, 0.05), (0.02, 0.022), (0.28, 0.02), (0.3, 0.03), (0.34, 0.03)], "brass", 18); s.tube([(x, 1.38, 17.5), (x, 1.4, 17.36), (x, 1.32, 17.33)], 0.01, "brass", 8, 0.03); s.lathe((x, 1.46, 17.5), (0, 1, 0), [(0, 0.014), (0.1, 0.022), (0.13, 0.012)], "walnut", 14)
    for i, x in enumerate((39.95, 40.6, 43.9, 45.1, 46.6)): s.lathe((x, 1.12, 17.2 + 0.07 * (i % 2)), (0, 1, 0), [(0, 0.03), (0.004, 0.032), (0.1, 0.037), (0.1, 0.034), (0.012, 0.028)], "glass_rail", 18); s.lathe((x, 1.134, 17.2 + 0.07 * (i % 2)), (0, 1, 0), [(0, 0.028), (0.035, 0.031)], "bottle_amber", 16)
    # back bar: mirrors between brass posts, lit shelves, bottles
    u0, u1 = on(s, "b", 20, 38.6, 48.4); s.box(u0, u1, 0, 0.94, 0, 0.5, "walnut", 0.006, wear=0); [front(s, u0 + 0.06 + i * 1.216, u0 + 1.2 + i * 1.216, 0.12, 0.86, 0.5, "walnut", False) for i in range(8)]; s.box(u0 - 0.03, u1 + 0.03, 0.94, 0.99, 0, 0.53, "marble", 0.008, wear=0); s.box(u0, u1, 0.99, 2.62, 0.0, 0.04, "mirror", 0); s.box(u0 - 0.05, u1 + 0.05, 2.62, 2.8, 0, 0.36, "walnut", 0.012, wear=0)
    for i in range(6): u = u0 + (u1 - u0) * i / 5; u = min(max(u, u0 + 0.04), u1 - 0.04); s.box(u - 0.035, u + 0.035, 0.99, 2.62, 0.02, 0.3, "walnut", 0.005, wear=0); s.box(u - 0.012, u + 0.012, 0.99, 2.62, 0.3, 0.31, "brass", 0.002)
    for y in (1.45, 1.98): s.box(u0 + 0.04, u1 - 0.04, y, y + 0.012, 0.05, 0.28, "glass_rail", 0); s.box(u0 + 0.04, u1 - 0.04, y - 0.012, y, 0.262, 0.28, "brass", 0.002); s.box(u0 + 0.05, u1 - 0.05, y - 0.02, y - 0.012, 0.05, 0.07, "glow_bar", 0)
    for y in (0.99, 1.462, 1.992):
        x = u0 + 0.14
        while x < u1 - 0.1:
            r = s.r.uniform(0.032, 0.045); h = s.r.uniform(0.17, 0.25); m = s.r.choice(("bottle_amber", "bottle_green", "bottle_clear", "bottle_red", "bottle_amber")); near = min(abs(x - (u0 + (u1 - u0) * i / 5)) for i in range(6))
            if near > 0.1 and s.r.random() > 0.12: z = 0.15 + s.r.uniform(-0.02, 0.04); s.lathe((x, y, z), (0, 1, 0), [(0, r * 0.9), (0.006, r), (h * 0.68, r), (h * 0.8, r * 0.75), (h * 0.86, r * 0.34), (h * 1.14, r * 0.32), (h * 1.15, r * 0.4), (h * 1.2, r * 0.4)], m, 14); s.lathe((x, y + h * 0.18, z), (0, 1, 0), [(0, r + 0.0008), (h * 0.34, r + 0.0008)], s.r.choice(("label", "paint_ivory", "hide_black")), 14)
            x += r * 2 + s.r.uniform(0.018, 0.05)
    off(s)
    for x, z in ((38.4, 14.1), (37.5, 16.6)): table(s, x, z); [stool(s, x + a, z + b, 0, 0.47, "hide_black") for a, b in ((-0.75, 0.1), (0.2, 0.75))]; s.lathe((x + 0.1, 0.76, z - 0.05), (0, 1, 0), [(0, 0.04), (0.02, 0.045), (0.03, 0.03), (0.06, 0.03)], "brass", 18); s.lathe((x + 0.1, 0.8, z - 0.05), (0, 1, 0), [(0, 0.026), (0.07, 0.034)], "glow_candle", 16)
    for x in (44.2, 47.1):
        for a, b, back0, back1 in ((x, x + 0.6, x, x + 0.12), (x + 2.1, x + 2.7, x + 2.58, x + 2.7)):
            s.box(a, b, 0.0, 0.3, 12.44, 13.9, "walnut", 0.008, wear=0); s.box(back0, back1, 0.3, 1.2, 12.44, 13.9, "walnut", 0.008, wear=0); s.box(back0 - 0.01, back1 + 0.01, 1.2, 1.24, 12.44, 13.91, "brass", 0.005); [s.soft(a + 0.02, b - 0.02, 0.3, 0.46, 12.46 + i * 0.72, 13.16 + i * 0.72, "hide_oxblood", 0.05, 0.02) for i in range(2)]; lo, hi = (back1, back1 + 0.09) if a == x else (back0 - 0.09, back0); [s.soft(lo, hi, 0.48, 1.16, 12.46 + i * 0.48, 12.93 + i * 0.48, "hide_oxblood", 0.04, 0.025) for i in range(3)]
        s.box(x + 1.28, x + 1.42, 0, 0.7, 12.95, 13.1, "iron", 0.01); s.box(x + 0.95, x + 1.75, 0.7, 0.75, 12.42, 13.7, "walnut", 0.015, seg=3, wear=0); s.box(x + 0.94, x + 1.76, 0.712, 0.738, 12.42, 13.71, "brass", 0.004)
        s.cyl((x + 1.35, 1.95, 13.1), (x + 1.35, 3.2, 13.1), 0.006, "brass", 6); s.lathe((x + 1.35, 1.7, 13.1), (0, 1, 0), [(0, 0.2), (0.012, 0.205), (0.14, 0.13), (0.2, 0.05), (0.26, 0.03)], "brass", 32); s.lathe((x + 1.35, 1.69, 13.1), (0, 1, 0), [(0, 0.17), (0.02, 0.17)], "glow_lamp", 24)
    for x in (40.5, 43.5, 46.5): s.cyl((x, 2.3, 17.3), (x, 3.2, 17.3), 0.006, "brass", 6); s.lathe((x, 2.05, 17.3), (0, 1, 0), [(0, 0.12), (0.01, 0.125), (0.16, 0.09), (0.22, 0.03), (0.28, 0.02)], "lamp_green", 28); s.lathe((x, 2.045, 17.3), (0, 1, 0), [(0, 0.1), (0.01, 0.1)], "glow_lamp", 20)
    # the tithe box: a music machine that takes coins
    s.box(36.02, 36.5, 0, 1.5, 18.4, 19.4, "walnut", 0.02, wear=0); u0, u1 = on(s, "l", 36.5, 18.4, 19.4); s.prism([(u0, 1.4), (u1, 1.4)] + [((u0 + u1) / 2 + 0.5 * math.cos(t), 1.4 + 0.5 * math.sin(t)) for t in [math.pi * i / 16 for i in range(17)]][1:-1], -0.46, 0.0, "walnut", 0.01, wear=0); s.tube([(u0 + 0.06, 0.1, 0.02), (u0 + 0.06, 1.4, 0.02)] + [((u0 + u1) / 2 - 0.44 * math.cos(t), 1.4 + 0.44 * math.sin(t), 0.02) for t in [math.pi * i / 14 for i in range(1, 14)]] + [(u1 - 0.06, 1.4, 0.02), (u1 - 0.06, 0.1, 0.02)], 0.03, "glow_neon", 12, 0); s.plate(u0 + 0.16, u1 - 0.16, 0.2, 0.85, 0, 0.02, "brass", 0.05, 0.005); [s.box(u0 + 0.2, u1 - 0.2, 0.26 + i * 0.06, 0.29 + i * 0.06, 0.018, 0.024, "void", 0) for i in range(9)]; s.box(u0 + 0.16, u1 - 0.16, 0.95, 1.55, 0, 0.015, "glow_jazz", 0); off(s); return s

# ---------------------------------------------------------------- credit office
def office():
    s = new("exch_office", 26, 0.8, 0.9); Y = GAL; s.at = I; slabs(s, 52.8, 60, -5, 5, "walnut_floor", 1.2, Y, sz=0.15, bevel=0.002); slabs(s, 52.4, 52.8, -1, 1, "marble_floor", 0.4, Y, sz=1.0); s.box(54, 59.2, Y, Y + 0.012, -2.4, 2.4, "carpet_green", 0.005, wear=0); ring_(s, 54.12, 59.08, -2.28, 2.28, 0.05, Y + 0.011, Y + 0.014, "brass", 0)
    for side, at, a, b, door in (("r", 60, -5, 5, None), ("l", 52.8, -5, 5, (-1, 1)), ("f", -5, 52.8, 60, None), ("b", 5, 52.8, 60, None)):
        u0, u1 = on(s, side, at, a, b, Y); H = [(-1.0, 1.0, 0, 2.51)] if door else []; band(s, u0, u1, 0, 0.16, 0.035, "walnut", 0.004, H, 0); wain(s, u0, u1, 0.16, 2.6, "walnut", 1.1, holes=H); band(s, u0, u1, 2.6, 2.65, 0.05, "brass", 0.004, H); clad(s, u0, u1, 2.65, 3.2, "wall_green", 2.0, 0.55, H, 0.002, 0.012); mould(s, u0, u1, 3.2, "walnut", 0.2, 0.14)
        if door: portalframe(s, -1, 1, 0, 2.5, "walnut", "brass", 0.16, 0.06)
    off(s); panels(s, 52.8, 60, -5, 5, Y + 3.4, "paint_ivory", 1.25, (), 0.03); [spot(s, x, Y + 3.37, z, 0.08) for x in (54, 56.4, 58.8) for z in (-3.6, 3.6)]
    s.lathe((56.6, Y + 2.55, 0), (0, 1, 0), [(0, 0.5), (0.02, 0.52), (0.16, 0.44), (0.2, 0.1), (0.24, 0.02)], "brass", 48); s.lathe((56.6, Y + 2.54, 0), (0, 1, 0), [(0, 0.46), (0.03, 0.46)], "glow_globe", 40); s.cyl((56.6, Y + 2.75, 0), (56.6, Y + 3.38, 0), 0.012, "brass", 10)
    # the desk
    for z0, z1 in ((-1.45, -0.75), (0.75, 1.45)): s.box(56.5, 57.4, Y + 0.02, Y + 0.72, z0, z1, "walnut", 0.008, wear=0); s.at = Matrix.Translation((0, 0, 0)); u0, u1 = on(s, "l", 57.4, z0, z1, Y); [front(s, u0 + 0.04, u1 - 0.04, 0.08 + i * 0.21, 0.27 + i * 0.21, 0, "walnut", False) for i in range(3)]; off(s)
    s.box(56.5, 56.54, Y + 0.02, Y + 0.72, -0.75, 0.75, "walnut", 0.004, wear=0); u0, u1 = on(s, "r", 56.5, -1.45, 1.45, Y); wain(s, u0, u1, 0.04, 0.7, "walnut", 0.97, 0.018); off(s); s.box(56.38, 57.52, Y + 0.72, Y + 0.79, -1.54, 1.54, "walnut", 0.015, seg=3, wear=0); s.box(56.5, 57.4, Y + 0.789, Y + 0.793, -1.42, 1.42, "hide_green", 0); ring_(s, 56.48, 57.42, -1.44, 1.44, 0.02, Y + 0.788, Y + 0.795, "brass", 0)
    s.lathe((56.75, Y + 0.79, -1.0), (0, 1, 0), [(0, 0.09), (0.02, 0.09), (0.035, 0.03), (0.3, 0.014)], "brass", 24); s.lathe((56.75, Y + 1.1, -1.18), (0, 0, 1), [(0, 0.05), (0.01, 0.07), (0.35, 0.07), (0.36, 0.05)], "lamp_green", 24); s.box(56.7, 56.8, Y + 1.03, Y + 1.04, -1.14, -0.86, "glow_lamp", 0)
    s.box(57.05, 57.09, Y + 0.9, Y + 1.28, 0.35, 0.95, "plastic", 0.006); s.box(57.089, 57.096, Y + 0.93, Y + 1.25, 0.38, 0.92, "glow_desk", 0); s.box(57.0, 57.12, Y + 0.79, Y + 0.9, 0.6, 0.7, "brass", 0.006); s.box(56.62, 56.92, Y + 0.793, Y + 0.85, -0.5, -0.1, "label", 0.003); s.box(56.64, 56.9, Y + 0.85, Y + 0.9, -0.47, -0.13, "label", 0.003); s.lathe((56.7, Y + 0.793, 0.1), (0, 1, 0), [(0, 0.05), (0.02, 0.05), (0.03, 0.02), (0.07, 0.015), (0.09, 0.03), (0.1, 0.01)], "brass", 18)
    # his chair and the two low ones
    s.lathe((58.95, Y, 0), (0, 1, 0), [(0, 0.3), (0.04, 0.28), (0.06, 0.05), (0.42, 0.04)], "brass", 24); s.soft(58.62, 59.2, Y + 0.42, Y + 0.56, -0.3, 0.3, "hide_black", 0.06, 0.02); s.soft(59.14, 59.3, Y + 0.5, Y + 1.4, -0.32, 0.32, "hide_black", 0.06, 0.03); [s.soft(58.7, 59.2, Y + 0.66, Y + 0.74, q - 0.04, q + 0.04, "hide_black", 0.03) for q in (-0.34, 0.34)]
    for z in (-0.95, 0.95): s.soft(55.02, 55.6, Y + 0.3, Y + 0.44, z - 0.29, z + 0.29, "hide_green", 0.05, 0.02); s.soft(54.98, 55.12, Y + 0.36, Y + 0.86, z - 0.3, z + 0.3, "hide_green", 0.05, 0.025); [s.cyl((x, Y, z + q), (x, Y + 0.3, z + q), 0.015, "brass", 10) for x in (55.1, 55.54) for q in (-0.23, 0.23)]
    # files to the ceiling
    for side, at in (("f", -5), ("b", 5)):
        u0, u1 = on(s, side, at, 53.6, 59.4, Y); s.box(u0, u1, 0, 2.5, 0, 0.4, "walnut", 0.006, wear=0); n = 9; w = (u1 - u0) / n
        for i in range(n):
            for j in range(7): a, y = u0 + i * w, 0.1 + j * 0.335; s.box(a + 0.012, a + w - 0.012, y, y + 0.32, 0.395, 0.425, "walnut", 0.006, wear=0); s.box(a + w / 2 - 0.09, a + w / 2 + 0.09, y + 0.17, y + 0.24, 0.424, 0.43, "brass", 0.002); s.box(a + w / 2 - 0.08, a + w / 2 + 0.08, y + 0.18, y + 0.23, 0.429, 0.4315, "label", 0); s.lathe((a + w / 2, y + 0.1, 0.424), (0, 0, 1), [(0, 0.012), (0.012, 0.008), (0.018, 0.016), (0.026, 0.012)], "brass", 12)
        s.box(u0 - 0.03, u1 + 0.03, 2.46, 2.54, 0, 0.45, "walnut", 0.01, wear=0); s.cyl((u0, 2.3, 0.5), (u1, 2.3, 0.5), 0.014, "brass", 10)
    # the vault behind him
    u0, u1 = on(s, "r", 60, -1.35, 1.35, Y); s.box(u0, u1, 0, 2.7, 0, 0.3, "marble", 0.01, wear=0); s.at = s.at @ Matrix.Translation((0, 1.36, 0.3)); s.lathe((0, 0, 0), (0, 0, 1), [(0, 1.22), (0.04, 1.22), (0.06, 1.2), (0.06, 1.08), (0.03, 1.06)], "brass", 72); s.lathe((0, 0, 0), (0, 0, 1), [(0, 1.05), (0.12, 1.05), (0.16, 1.0), (0.16, 0.72), (0.2, 0.68), (0.2, 0.3), (0.23, 0.27)], "steel", 72)
    for k in range(16): a = math.tau * k / 16; s.lathe((0.87 * math.sin(a), 0.87 * math.cos(a), 0.16), (0, 0, 1), [(0, 0.05), (0.03, 0.05), (0.04, 0.035)], "iron", 16)
    for k in range(5): a = math.tau * k / 5; s.cyl((0, 0, 0.27), (0.42 * math.sin(a), 0.42 * math.cos(a), 0.27), 0.014, "brass", 10); s.lathe((0.42 * math.sin(a), 0.42 * math.cos(a), 0.27), (math.sin(a), math.cos(a), 0), [(0, 0.016), (0.03, 0.026), (0.1, 0.024), (0.115, 0.012)], "brass", 14)
    s.lathe((0, 0, 0.22), (0, 0, 1), [(0, 0.09), (0.06, 0.09), (0.08, 0.06)], "brass", 24); off(s); return s

# ---------------------------------------------------------------- parts that move
def eye():
    """The lens in the middle of the Authority's seal. Looks along +z."""
    s = Set("exch_eye", 27); s.node("ball"); s.lathe((0, 0, 0), (0, 0, 1), [(0, 0.62), (0.06, 0.62), (0.16, 0.58), (0.24, 0.5), (0.24, 0.44), (0.18, 0.42)], "paint_dark", 56); s.lathe((0, 0, 0.17), (0, 0, 1), [(0, 0.43), (0.07, 0.4), (0.12, 0.33), (0.15, 0.2), (0.16, 0.02)], "lens", 48)
    for r, z in ((0.5, 0.235), (0.36, 0.2)): s.lathe((0, 0, z), (0, 0, 1), [(0, r), (0.02, r), (0.025, r - 0.015), (0.025, r - 0.05), (0, r - 0.06)], "brass", 56)
    s.lathe((0, 0, 0.318), (0, 0, 1), [(0, 0.13), (0.012, 0.125), (0.02, 0.1), (0.026, 0.01)], "glow_red", 32)
    for k in range(12): a = math.tau * k / 12; s.lathe((0.56 * math.sin(a), 0.56 * math.cos(a), 0.155), (0, 0, 1), [(0, 0.022), (0.02, 0.022), (0.026, 0.014)], "steel", 10)
    return s
# ---------------------------------------------------------------- outside
def skin(s, side, at, a, b, y0, y1, pw, ph, mat, lit=0.3, win=True, r=None, deep=0.5, rib="hull_trim"):
    """One face of the tower: tall panels, a window slit in each bay, ribs between."""
    r = r or s.r; u0, u1 = on(s, side, at, a, b); n = max(1, round((u1 - u0) / pw)); m = max(1, round((y1 - y0) / ph)); w, h = (u1 - u0) / n, (y1 - y0) / m; s.box(u0, u1, y0, y1, -0.6, -0.3, "hull_back", 0)
    for i in range(n):
        a0 = u0 + i * w
        for j in range(m):
            y = y0 + j * h
            if not win: s.box(a0 + 0.05, a0 + w - 0.05, y + 0.05, y + h - 0.05, -0.35, r.uniform(-0.06, 0.06), mat, 0); continue
            c = w * 0.2; s.box(a0 + 0.28, a0 + c, y + 0.04, y + h - 0.04, -0.35, 0, mat, 0); s.box(a0 + w - c, a0 + w - 0.28, y + 0.04, y + h - 0.04, -0.35, 0, mat, 0); s.box(a0 + c, a0 + w - c, y + 0.04, y + h * 0.3, -0.35, -0.02, mat, 0); s.box(a0 + c, a0 + w - c, y + h * 0.3, y + h - 0.04, -0.34, -0.22, ("win_warm" if r.random() < 0.8 else "win_cool") if r.random() < lit else "win_dark", 0); s.box(a0 + c, a0 + w - c, y + h * 0.62, y + h * 0.62 + 0.12, -0.3, -0.1, "hull_trim", 0)
    for i in range(n + 1): u = u0 + i * w; s.box(u - 0.2, u + 0.2, y0, y1, -0.3, deep, rib, 0.05)
    off(s)
def block(s, x0, x1, y0, y1, z0, z1, pw, ph, mat, **k): skin(s, "r", x0, z0, z1, y0, y1, pw, ph, mat, **k); skin(s, "l", x1, z0, z1, y0, y1, pw, ph, mat, **k); skin(s, "b", z0, x0, x1, y0, y1, pw, ph, mat, **k); skin(s, "f", z1, x0, x1, y0, y1, pw, ph, mat, **k)
def ring_xy(s, x0, x1, y0, y1, z0, z1): [s.box(*b, z0, z1, "hull_gold", 0.04) for b in ((x0, x1, y0, y0 + 0.3), (x0, x1, y1 - 0.3, y1), (x0, x0 + 0.3, y0, y1), (x1 - 0.3, x1, y0, y1))]
def deckplate(s, x0, x1, z0, z1, y, mat, size, holes=(), up=True, t=0.4):
    nx, nz = max(1, round((x1 - x0) / size)), max(1, round((z1 - z0) / size)); dx, dz = (x1 - x0) / nx, (z1 - z0) / nz
    for i in range(nx):
        for j in range(nz):
            for a, b, c, d in cut([(x0 + i * dx + 0.04, x0 + (i + 1) * dx - 0.04, z0 + j * dz + 0.04, z0 + (j + 1) * dz - 0.04)], holes): e = s.r.uniform(0, 0.06); s.box(a, b, y - t if up else y, y - e if up else y + t - e, c, d, mat, 0.03)
def cornice(s, x0, x1, y, z0, z1, mat="hull_trim", o=1.0, h=0.8): ring_(s, x0 - o, x1 + o, z0 - o, z1 + o, o + 0.6, y, y + h, mat, 0.08); ring_(s, x0 - o * 0.5, x1 + o * 0.5, z0 - o * 0.5, z1 + o * 0.5, o * 0.5 + 0.6, y - h * 0.8, y, "hull_gold", 0.05)
def outer():
    s = new("exch_out", 28, 7.0, 4.0); spots = [(west, q * z) for west, z in ((True, 16.2), (False, 37.6), (True, 48.6), (False, 70.0)) for q in (-1, 1)]
    def spot_(i, x0, x1, z0, z1): w, z = spots[i]; return (-8.4 + x0, -8.4 + x1, z + z0, z + z1) if w else (32.4 - x1, 32.4 - x0, z - z1, z - z0)
    pads = [spot_(i, -13, 13, -15, 17) for i in range(8)]; spine = (8.5, 15.5, -80, 80); tower = (27, 65, -18, 18)
    # podium: the block the bay is sunk in
    deckplate(s, -26, 62, -88, 88, 14.9, "hull_slate", 5.0, pads + [spine, tower]); deckplate(s, 62, 74, -24, 24, 14.9, "hull_slate", 5.0, [tower]); deckplate(s, -26, 62, -88, 88, -8, "hull_slate", 7.0, [(-16, 62, -42, 42)], False); deckplate(s, -16, 62, -42, 42, -22, "hull_slate", 7.0, [(2, 46, -22, 22)], False); deckplate(s, 62, 74, -24, 24, -22, "hull_slate", 6.0, (), False)
    k = dict(lit=0.22); W = dict(lit=0.22, deep=0.8)
    skin(s, "b", -88, -26, 62, -8, 14.4, 5.5, 5.6, "hull_pale", **k); skin(s, "f", 88, -26, 62, -8, 14.4, 5.5, 5.6, "hull_pale", **k); skin(s, "r", -26, -88, 88, -8, 14.4, 5.5, 5.6, "hull_pale", **k)
    for a, b in ((-88, -24), (24, 88)): skin(s, "l", 62, a, b, -8, 14.4, 5.33, 5.6, "hull_pale", **k)
    skin(s, "l", 74, -24, 24, -22, 14.4, 5.33, 5.2, "hull_pale", **k); skin(s, "b", -24, 62, 74, -22, 14.4, 6, 5.2, "hull_slate", **k); skin(s, "f", 24, 62, 74, -22, 14.4, 6, 5.2, "hull_slate", **k)
    skin(s, "b", -42, -16, 62, -22, -8, 5.2, 4.7, "hull_slate", **k); skin(s, "f", 42, -16, 62, -22, -8, 5.2, 4.7, "hull_slate", **k); skin(s, "r", -16, -42, 42, -22, -8, 5.25, 4.7, "hull_slate", **k)
    for a, b in ((-42, -24), (24, 42)): skin(s, "l", 62, a, b, -22, -8, 6, 4.7, "hull_slate", **k)
    for y, m, e in ((13.9, "hull_gold", 0.5), (-8.6, "hull_gold", 0.5), (2.2, "hull_navy", 0.35)):
        h = 1.0 if m == "hull_gold" else 0.8
        for z in (-88, 88): s.box(-26 - e, 62 + e, y, y + h, z - e, z + e, m, 0.08)
        s.box(-26 - e, -26 + e, y, y + h, -88, 88, m, 0.08)
        for a, b in ((-88, -24), (24, 88)): s.box(62 - e, 62 + e, y, y + h, a, b, m, 0.08)
    for y in (13.9, -22.6): [s.box(62, 74 + 0.5, y, y + 1.0, z - 0.5, z + 0.5, "hull_gold", 0.08) for z in (-24, 24)]; s.box(73.5, 74.5, y, y + 1.0, -24, 24, "hull_gold", 0.08)
    for i in range(12):   # buttresses along the long faces, so they read as height
        z = -80.7 + i * 14.67; s.box(-27.4, -26, -6, 12.6, z - 0.9, z + 0.9, "hull_slate", 0.2); s.box(-27.6, -26, 10.6, 11.2, z - 1.05, z + 1.05, "hull_gold", 0.06)
        if abs(z) > 26: s.box(62, 63.4, -6, 12.6, z - 0.9, z + 0.9, "hull_slate", 0.2); s.box(62, 63.6, 10.6, 11.2, z - 1.05, z + 1.05, "hull_gold", 0.06)
    # the roof of the docks: a long lantern between the two rows of pads
    for side, at in (("r", 8.5), ("l", 15.5)): skin(s, side, at, -80, 80, 14.9, 17.4, 4.0, 2.5, "hull_pale", lit=0.75, deep=0.35)
    for z in (-80, 80): skin(s, "b" if z < 0 else "f", z, 8.5, 15.5, 14.9, 17.4, 3.5, 2.5, "hull_pale", lit=0.75, deep=0.35)
    for i in range(40): z = -80 + i * 4; s.prism([(8.2, 17.4), (15.8, 17.4), (13, 18.3), (11, 18.3)], z + 0.15, z + 3.85, "hull_navy", 0.05); s.prism([(8.0, 17.35), (16.0, 17.35), (13.1, 18.4), (10.9, 18.4)], z - 0.15, z + 0.15, "hull_gold", 0.03); s.box(11.3, 12.7, 18.28, 18.36, z + 0.3, z + 3.7, "win_warm", 0.02)
    # the pads
    for i in range(8):
        P, sh, hz, gd = spot_(i, -13, 13, -15, 17), spot_(i, -9, 9, -13, 15), spot_(i, -9.75, 9.75, -13.75, 15.75), spot_(i, -13, 13, -15, 17); deckplate(s, *P, 15, "pad_deck", 3.25, [sh], True, 0.5); ring_(s, *gd, 0.4, 14.6, 15.1, "hull_gold", 0.04); ring_(s, *hz, 0.45, 14.95, 15.03, "hazard_big", 0)
        for side, at, a, b in (("l", sh[0], sh[2], sh[3]), ("r", sh[1], sh[2], sh[3]), ("f", sh[2], sh[0], sh[1]), ("b", sh[3], sh[0], sh[1])):   # the shaft walls, seen while the lift goes down
            u0, u1 = on(s, side, at, a, b); n = round((u1 - u0) / 3); w = (u1 - u0) / n
            for j in range(n): s.box(u0 + j * w + 0.03, u0 + (j + 1) * w - 0.03, 11.45, 14.9, -0.3, -0.06, "paint_bay", 0.02); s.box(u0 + (j + 0.5) * w - 0.07, u0 + (j + 0.5) * w + 0.07, 11.8, 14.5, -0.06, -0.03, "glow_amber", 0)
            s.box(u0, u1, 11.4, 11.6, -0.3, -0.02, "hazard_big", 0.01)
        off(s)
        for x, z in ((-12.4, -14.4), (12.4, -14.4), (-12.4, 16.4), (12.4, 16.4)):
            q = spot_(i, x, x, z, z); x, z = q[0], q[2]; s.box(x - 0.45, x + 0.45, 15, 15.4, z - 0.45, z + 0.45, "hull_trim", 0.04); s.cyl((x, 15.4, z), (x, 19.4, z), 0.12, "hull_trim", 12); s.box(x - 0.6, x + 0.6, 19.3, 19.75, z - 0.35, z + 0.35, "hull_navy", 0.06); s.box(x - 0.5, x + 0.5, 19.26, 19.31, z - 0.25, z + 0.25, "glow_panel", 0)
    # tower
    for x0, x1, y0, y1, z0, z1, pw, ph, lit in ((27, 65, 14.9, 48, -18, 18, 4.2, 4.14, 0.34), (31, 61, 48, 86, -14, 14, 3.9, 4.2, 0.3), (35.5, 56.5, 86, 118, -9.5, 9.5, 3.6, 4.0, 0.26)):
        block(s, x0, x1, y0, y1, z0, z1, pw, ph, "hull_pale", lit=lit, deep=0.7, rib="hull_gold" if y0 > 80 else "hull_trim"); cornice(s, x0, x1, y1 - 0.8, z0, z1); deckplate(s, x0, x1, z0, z1, y1, "hull_slate", 5)
        for x in (x0, x1):
            for z in (z0, z1): s.box(x - 1.1, x + 1.1, y0, y1 + 2.5, z - 1.1, z + 1.1, "hull_navy", 0.15); s.box(x - 0.8, x + 0.8, y1 + 2.5, y1 + 4.0, z - 0.8, z + 0.8, "hull_gold", 0.3)
    for y in (31, 67): x0, x1, z0, z1 = (27, 65, -18, 18) if y < 48 else (31, 61, -14, 14); ring_(s, x0 - 0.9, x1 + 0.9, z0 - 0.9, z1 + 0.9, 1.2, y, y + 2.0, "hull_navy", 0.08); ring_(s, x0 - 1.0, x1 + 1.0, z0 - 1.0, z1 + 1.0, 1.2, y + 2.0, y + 2.3, "hull_gold", 0.05)
    # lantern and mast
    s.box(41, 51, 118, 133, -4, 4, "win_lantern", 0); [s.box(x - 0.35, x + 0.35, 118, 134, z - 0.35, z + 0.35, "hull_gold", 0.08) for x in (40.4, 43.2, 46, 48.8, 51.6) for z in (-4.6, 4.6)]; [s.box(x - 0.35, x + 0.35, 118, 134, z - 0.35, z + 0.35, "hull_gold", 0.08) for x in (40.4, 51.6) for z in (-1.6, 1.6)]
    for y in (122, 126, 130): ring_(s, 40.2, 51.8, -4.8, 4.8, 0.5, y, y + 0.3, "hull_gold", 0.05)
    s.box(39.4, 52.6, 134, 135.2, -5.6, 5.6, "hull_navy", 0.2); s.box(42, 50, 135.2, 137.5, -3, 3, "hull_pale", 0.5); s.lathe((46, 137.5, 0), (0, 1, 0), [(0, 1.6), (2, 1.3), (12, 0.7), (26, 0.4), (34.5, 0.15)], "hull_gold", 16); [s.lathe((46, y, 0), (0, 1, 0), [(0, r), (0.4, r), (0.5, r - 0.3)], "hull_trim", 24) for y, r in ((142, 2.6), (148, 2.0), (154, 1.5))]
    for z in (-19, 18.75): s.box(32.6, 59.4, 37.4, 44.6, z, z + 0.25, "hull_navy", 0.04); ring_xy(s, 32.4, 59.6, 37.2, 44.8, z - 0.05, z + 0.3)
    s.box(25.98, 26.2, 37.4, 44.6, -13.4, 13.4, "hull_navy", 0.04); [s.box(25.95, 26.25, y, y + 0.3, -13.6, 13.6, "hull_gold", 0.04) for y in (37.1, 44.6)]
    # root
    for x0, x1, y0, y1, z0, z1, pw, ph, lit in ((2, 46, -50, -22, -22, 22, 5.5, 5.6, 0.2), (9, 39, -92, -50, -14, 14, 5, 6, 0.16), (16, 32, -122, -92, -7, 7, 4, 6, 0.1)):
        block(s, x0, x1, y0, y1, z0, z1, pw, ph, "hull_slate", lit=lit, deep=0.6); ring_(s, x0 - 0.8, x1 + 0.8, z0 - 0.8, z1 + 0.8, 1.6, y0, y0 + 1.2, "hull_gold", 0.08); deckplate(s, x0, x1, z0, z1, y0, "hull_slate", 5, (), False)
    s.lathe((24, -122, 0), (0, -1, 0), [(0, 5), (2, 4.6), (6, 2.6), (14, 1.2), (30, 0.3)], "hull_trim", 20)
    # the ring: a jointed wheel with lit windows, on four spokes
    N = 48; R, y = 118.0, -36.0
    for i in range(N):
        a0, a1 = math.tau * i / N, math.tau * (i + 1) / N; a = (a0 + a1) / 2; c = V((24 + R * math.cos(a), y, R * math.sin(a))); w = V((math.cos(a), 0, math.sin(a))); L = R * math.tan(math.pi / N)
        for sg in (1, -1):
            s.at = facing(c + w * sg * 4.2, w * sg); l = L + (0.28 if sg > 0 else -0.28); s.box(-l + 0.1, l - 0.1, -3.4, -0.9, -0.5, 0, "hull_pale", 0.1); s.box(-l + 0.1, l - 0.1, 0.9, 3.4, -0.5, 0, "hull_pale", 0.1); s.box(-l + 0.1, l - 0.1, -0.9, 0.9, -0.5, -0.3, "hull_navy", 0)
            for k in range(4): u = -l + 0.5 + (2 * l - 1) * (k + 0.5) / 4; s.box(u - 1.3, u + 1.3, -0.55, 0.55, -0.35, -0.24, ("win_warm" if s.r.random() < 0.5 else "win_dark"), 0)
        s.at = facing(c, w); s.box(-L, L, 3.2, 3.8, -4.4, 4.4, "hull_slate", 0.1); s.box(-L, L, -3.8, -3.2, -4.4, 4.4, "hull_slate", 0.1); s.box(-L - 0.5, -L + 0.5, -4.1, 4.1, -4.7, 4.7, "hull_trim", 0.1)
        if i % 4 == 0: s.box(-2, 2, 3.8, 5.0, -2, 2, "hull_trim", 0.2)
    off(s)
    for d, n in (((1, 0, 0), 0), ((-1, 0, 0), 0), ((0, 0, 1), 1), ((0, 0, -1), 1)):
        d = V(d); p = V((24, y, 0)); sd = V((d.z, 0, -d.x)); 
        for q in (-1.5, 1.5): s.cyl(p + d * 10 + sd * q, p + d * 114 + sd * q, 0.6, "hull_pale", 12, 0.05)
        for q in (-1.4, 1.4): s.cyl(p + d * 10 + V((0, q, 0)), p + d * 114 + V((0, q, 0)), 0.45, "hull_trim", 12, 0.05)
        for k in range(16): e = p + d * (14 + k * 6.4); s.at = facing(e, d); ring(s, -2.1, 2.1, -2.0, 2.0, 0.35, -0.3, 0.3, "hull_gold" if k % 4 == 0 else "hull_slate", 0.06); off(s)
    # clutter that makes scale: tanks, dishes, ducts, landing for shuttles
    for i in range(8): z = 29 + i * 5.4; s.lathe((56, 14.9, z), (0, 1, 0), [(0, 1.8), (0.3, 2.0), (3.6, 2.0), (4.6, 1.5), (5, 0.6)], "hull_pale", 24); s.lathe((56, 17, z), (0, 1, 0), [(0, 2.03), (0.5, 2.03)], "hull_navy", 24)
    s.tube([(56, 20.2, 29), (56, 21, 29), (56, 21, 70), (50, 21, 70), (50, 14, 70)], 0.35, "hull_gold", 10, 0.8); s.box(49, 60, 14.9, 17.2, 74, 85, "hull_slate", 0.15); [s.box(50 + q * 1.4, 51 + q * 1.4, 17.2, 17.7, 75, 84, "hull_trim", 0.05) for q in range(7)]
    for x, z, r in ((54, -31, 3.6), (56, -42, 2.4), (52, -50, 2.8), (55, -61, 4.2), (53, -74, 2.6)): s.cyl((x, 14.9, z), (x, 18 + r * 0.4, z), 0.35, "hull_trim", 10); s.box(x - 1.2, x + 1.2, 14.9, 15.8, z - 1.2, z + 1.2, "hull_slate", 0.1); d = V((0.4, 1, -0.35)).normalized(); p = V((x, 18 + r * 0.4, z)); s.lathe(p, d, [(0, 0.5), (0.1 * r, 0.45 * r), (0.28 * r, 0.8 * r), (0.5 * r, r), (0.53 * r, r), (0.31 * r, 0.78 * r), (0.14 * r, 0.42 * r), (0.1, 0.1)], "hull_pale", 32); s.cyl(p, p + d * r * 0.8, 0.07, "hull_trim", 8); s.lathe(p + d * r * 0.8, d, [(0, 0.2), (0.4, 0.16)], "hull_gold", 12)
    for i in range(7):
        for z in (-88.9, 88.9): x = -22 + i * 12; s.box(x, x + 7, -5.5, 0.5, z - 0.7, z + 0.7, "hull_slate", 0.12); [s.box(x + 0.5 + q * 1.1, x + 1.3 + q * 1.1, -5, 0, z - 0.8, z + 0.8, "hull_trim", 0.04) for q in range(6)]
    return s

ALL = {"exch_docks": docks, "exch_bay": bay, "exch_customs": customs, "exch_hall": hall, "exch_clinic": clinic, "exch_bar": bar, "exch_office": office, "exch_eye": eye, "exch_out": outer, "exch_leaf": lambda: leaf("exch_leaf", 1.0, 2.5), "exch_leaf_clinic": lambda: leaf("exch_leaf_clinic", 1.0, 2.5, "steel", "glass_frost", "paint_teal"), "camera": camera, "camdome": dome}
ROOMS = ["exch_docks", "exch_customs", "exch_hall", "exch_clinic", "exch_bar", "exch_office"]
