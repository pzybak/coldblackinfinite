"""The Drover: a heavy freighter. A blunt cab, a deep spine, boxes clamped along its flanks, two engines a side. Outline in sim/Berths.cs; seen only from outside."""
from hull import *
import station as T
A, B, C_ = ("hull_a",) * 8 + ("hull_e",) * 4 + ("hull_b",) * 2, ("hull_b",) * 8 + ("hull_d",) * 2, ("hull_c",)
def sides(s, x, z0, z1, y0, y1, mats, cuts=(), big=1.7):
    """The same plating on both flanks. cuts are in z, y."""
    for q in (-1, 1): s.at = frame((q * x, 0, 0), (0, 0, -q), (q, 0, 0)); a, b = sorted((-q * z0, -q * z1)); plating(s, a, b, y0, y1, [tuple(sorted((-q * c[0], -q * c[1]))) + c[2:] for c in cuts], (), big, 0.5, mats)
    s.at = I
def flat(s, x0, x1, z0, z1, y, up, mats, big=1.8):
    s.at = facing((0, y, 0), (0, 1 if up else -1, 0), (0, 0, -1 if up else 1)); a, b = sorted((-z0, -z1)) if up else (z0, z1); plating(s, x0, x1, a, b, (), (), big, 0.6, mats); s.at = I
def ends(s, x0, x1, y0, y1, z, front, mats, cuts=(), big=1.4):
    s.at = frame((0, 0, z), (-1 if front else 1, 0, 0), (0, 0, -1 if front else 1)); plating(s, *(sorted((-x0, -x1)) if front else (x0, x1)), y0, y1, cuts, (), big, 0.5, mats); s.at = I
def drover():
    s = Set("drover", 131); s.limit, s.round = 1.2, 1
    # the cab: two decks, a sloped brow, a band of windows
    sides(s, 2.6, -9.6, -5.6, 1.4, 3.5, A, [(-9.2, -7.4, 2.35, 3.15), (-6.9, -6.0, 2.35, 3.15)]); sides(s, 2.6, -9.6, -5.6, 3.5, 4.4, C_); sides(s, 2.75, -11.2, -3.4, -0.4, 1.4, B); flat(s, -2.6, 2.6, -9.0, -5.6, 5.3, True, A); flat(s, -2.75, 2.75, -11.2, -3.4, -0.5, False, B)
    for q in (-1, 1):
        for z0, z1 in ((-9.2, -7.4), (-6.9, -6.0)): s.at = frame((q * 2.6, 0, 0), (0, 0, -q), (q, 0, 0)); a, b = sorted((-q * z0, -q * z1)); ring(s, a - 0.07, b + 0.07, 2.28, 3.22, 0.08, -0.03, 0.06, "hull_d", 0.02); s.box(a, b, 2.35, 3.15, -0.08, -0.05, "port", 0); s.at = I
        slab(s, [(q * 2.6, 4.4, -9.6), (q * 2.6, 4.4, -5.6), (q * 1.9, 5.3, -5.6), (q * 1.9, 5.3, -9.0)], 0.02, "hull_a", out=(q * 9, 9, -7)); s.box(*sorted((q * 1.85, q * 2.62)), 4.36, 5.3, -5.75, -5.6, "hull_d", 0.02)
    s.box(-2.5, 2.5, 1.45, 4.35, -9.5, -5.7, "hull_d", 0); s.box(-2.68, 2.68, -0.4, 1.36, -11.1, -3.4, "hull_d", 0); s.prism([(-2.5, 4.3), (2.5, 4.3), (1.85, 5.22), (-1.85, 5.22)], -9.0, -5.7, "hull_d", 0)
    F = [(-2.6, 1.4, -9.9), (2.6, 1.4, -9.9), (2.6, 2.1, -9.95), (-2.6, 2.1, -9.95)]; slab(s, F, 0.02, "hull_a", out=(0, 1, -99)); W0, W1, zt = 2.1, 3.7, -9.45
    n = 5
    for i in range(n):
        a, b = -2.5 + 5.0 * i / n, -2.5 + 5.0 * (i + 1) / n; slab(s, [(a, W0, -9.95), (b, W0, -9.95), (b, W1, zt), (a, W1, zt)], -0.03, "port", 0.05, 0, (0, 2, -99)); s.tube([(a, W0, -9.97), (a, W1, zt - 0.02)], 0.06, "hull_d", 8)
    s.tube([(2.5, W0, -9.97), (2.5, W1, zt - 0.02)], 0.06, "hull_d", 8); s.box(-2.6, 2.6, 2.0, 2.12, -10.06, -9.9, "hull_d", 0.02); s.box(-2.62, 2.62, 3.68, 3.82, -9.62, -9.4, "hull_d", 0.02); slab(s, [(-2.6, 3.8, zt), (2.6, 3.8, zt), (1.9, 5.3, -9.0), (-1.9, 5.3, -9.0)], 0.02, "hull_c", out=(0, 5, -99)); s.box(-2.2, 2.2, 3.84, 3.96, -10.05, -9.4, "hull_b", 0.02)
    # bumper, lamps, tow eyes
    ends(s, -2.75, 2.75, -0.5, 1.4, -11.2, True, B); s.box(-2.9, 2.9, -0.2, 0.25, -11.75, -11.2, "hull_c", 0.06); [s.box(x - 0.16, x + 0.16, -0.21, 0.26, -11.77, -11.2, "hazard", 0.03) for x in (-2.4, -0.8, 0.8, 2.4)]
    for q in (-1, 1):
        for x in (1.1, 1.75): s.lathe((q * x, 0.85, -11.22), (0, 0, -1), [(0, 0.26), (0.1, 0.26), (0.13, 0.22), (0.1, 0.2), (0.02, 0.17)], "steel", 28); s.lathe((q * x, 0.85, -11.27), (0, 0, -1), [(0, 0.18), (0.02, 0.17)], "glow_cold", 24)
        s.tube([(q * 2.35, 0.3, -11.25), (q * 2.35, 0.3, -11.6), (q * 2.35, 0.75, -11.6), (q * 2.35, 0.75, -11.25)], 0.06, "iron", 12, 0.12)
    flat(s, -2.75, 2.75, -11.2, -9.95, 1.4, True, B, 1.2)
    # the spine: a deep box with the hold in it, and its own plain sides with the owner's name
    sides(s, 2.9, -3.4, 3.4, -0.4, 1.9, A, [(-1.25, 1.05, -0.1, 1.9)] ); sides(s, 2.9, -3.4, 3.4, 2.5, 4.4, A, big=3.4); sides(s, 2.9, -3.4, 3.4, 1.9, 2.5, C_); sides(s, 2.6, 3.4, 13.6, -0.4, 4.4, B); flat(s, -2.9, 2.9, -3.4, 3.4, 4.4, True, A); flat(s, -2.6, 2.6, 3.4, 13.6, 4.4, True, B); flat(s, -2.9, 2.9, -3.4, 13.6, -0.5, False, B, 2.4); s.box(-2.5, 2.5, -0.4, 4.3, -5.6, 13.5, "hull_d", 0); s.box(-2.8, 2.8, -0.4, 4.3, -3.3, 3.3, "hull_d", 0)
    ends(s, -2.9, 2.9, 1.4, 4.4, -3.4, True, B, [(-2.5, 2.5, 1.4, 4.4)]); ends(s, -2.9, 2.9, -0.4, 4.4, 3.4, False, B, [(-2.5, 2.5, -0.4, 4.4)])
    for q in (-1, 1):   # crew door
        s.at = frame((q * 2.9, 0, 0), (0, 0, -q), (q, 0, 0)); a, b = sorted((1.25 * q, -1.05 * q)); ring(s, a, b, -0.1, 1.9, 0.14, -0.04, 0.08, "hull_d", 0.02); s.plate(a + 0.14, b - 0.14, 0.04, 1.76, -0.05, 0.01, "hull_c", 0.08, 0.012); s.box((a + b) / 2 - 0.02, (a + b) / 2 + 0.02, 0.1, 1.7, 0.0, 0.016, "void", 0); s.box((a + b) / 2 + 0.25, (a + b) / 2 + 0.55, 1.0, 1.25, 0, 0.018, "port", 0.004); [rail(s, [(u, 0.3, 0), (u, 0.3, 0.1), (u, 1.6, 0.1), (u, 1.6, 0)]) for u in (a - 0.14, b + 0.14)]; s.at = I
    # boxes forward: two a side, held by clamps
    for q in (-1, 1):
        for z0, z1, y, m in ((-10.6, -7.1, 0.75, "paint_rust"), (-7.0, -3.5, 0.75, "paint_olive")):
            if z0 < -9 and False: continue
            x0, x1 = sorted((q * 2.85, q * 5.0)); T.off(s); nodes = len(s.cur["v"]); T.container(s, x0, x1, z0, z1, 2.4, m if q > 0 else ("paint_blue" if z0 < -8 else "paint_orange"), False)
            for i in range(nodes, len(s.cur["v"])): s.cur["v"][i] = s.cur["v"][i] + V((0, y, 0))
        for z in (-10.75, -7.05, -3.45): s.box(*sorted((q * 2.6, q * 5.15)), 0.5, 0.74, z - 0.1, z + 0.1, "hull_b", 0.03); s.box(*sorted((q * 4.98, q * 5.16)), 0.5, 3.35, z - 0.08, z + 0.08, "hull_c", 0.03); s.box(*sorted((q * 2.5, q * 5.16)), 3.16, 3.34, z - 0.08, z + 0.08, "hull_c", 0.03); s.cyl((q * 2.7, -0.2, z), (q * 4.6, 0.52, z), 0.07, "steel", 12)
    # engines: two a side on thick roots
    for q in (-1, 1):
        s.box(*sorted((q * 2.55, q * 3.5)), 0.6, 3.8, 5.0, 11.6, "hull_d", 0.05); sides_ = [(0.6, 3.8)]
        for y in (1.15, 3.2):
            c = V((q * 4.45, y, 0)); prof = [(3.7, 0.72), (4.4, 0.95), (6.4, 1.0), (9.0, 1.0), (11.2, 1.0), (12.2, 0.9)]; N = 12; P = lambda z, r, i: c + V((math.cos(math.tau * (i + 0.5) / N) * r, math.sin(math.tau * (i + 0.5) / N) * r, z))
            s.lathe(c + V((0, 0, 3.7)), (0, 0, 1), [(0, 0.68), (0.7, 0.9), (2.7, 0.95), (7.5, 0.95), (8.5, 0.85)], "hull_d", N * 2)
            for k, ((z0, r0), (z1, r1)) in enumerate(zip(prof, prof[1:])):
                for i in range(N): a = [P(z0, r0, i), P(z0, r0, i + 1), P(z1, r1, i + 1), P(z1, r1, i)]; m = sum(a, V((0, 0, 0))) / 4; slab(s, a, 0.014, "hull_c" if k == 4 else s.r.choice(A), 0.012, 0.006, m + (m - c - V((0, 0, m.z))))
            for z, r in ((4.4, 0.97), (9.0, 1.02), (11.2, 1.02)): s.lathe(c + V((0, 0, z - 0.06)), (0, 0, 1), [(0, r - 0.03), (0.01, r + 0.025), (0.11, r + 0.025), (0.12, r - 0.03)], "hull_b", 48)
            s.lathe(c + V((0, 0, 3.72)), (0, 0, -1), [(0, 0.72), (0.1, 0.72), (0.16, 0.66), (0.14, 0.58), (-0.2, 0.5)], "steel", 40); s.lathe(c + V((0, 0, 3.9)), (0, 0, -1), [(0, 0.54), (0.001, 0.54)], "void", 28); [s.cyl(c + V((0, 0, 3.62)), c + V((math.cos(t) * 0.62, math.sin(t) * 0.62, 3.62)), 0.02, "iron", 8) for t in [math.tau * k / 8 for k in range(8)]]
            s.lathe(c + V((0, 0, 12.15)), (0, 0, 1), [(0, 0.82), (0.1, 0.84), (0.12, 0.72), (0.3, 0.7), (0.8, 0.86), (1.4, 1.0), (1.43, 0.98), (1.4, 0.95), (0.8, 0.78), (0.3, 0.5), (0.1, 0.3)], "nozzle", 48); s.lathe(c + V((0, 0, 12.28)), (0, 0, 1), [(0, 0.28), (0.02, 0.27)], "glow_water", 24)
        for z in (5.4, 7.2, 9.0, 10.8): s.tube([(q * 2.7, 3.9, z), (q * 3.4, 4.15, z), (q * 4.2, 4.12, z)], 0.07, "copper" if z in (5.4, 9.0) else "pipe", 12, 0.2)
        # tanks slung under the engines' roots, fins above
        s.box(*sorted((q * 3.5, q * 5.4)), 2.1, 2.26, 5.2, 11.0, "hull_b", 0.04)
    # back of the spine: hatch, lamps, louvres
    ends(s, -2.6, 2.6, -0.4, 4.4, 13.6, False, B, [(-1.5, 1.5, 0.2, 3.2)]); s.at = frame((0, 0, 13.6), (1, 0, 0), (0, 0, 1)); ring(s, -1.62, 1.62, 0.08, 3.32, 0.16, -0.04, 0.12, "hull_d", 0.03); [s.plate(a, a + 1.44, 0.24, 3.16, -0.05, 0.02, "hull_c", 0.08, 0.015) for a in (-1.46, 0.02)]; [s.box(x - 0.05, x + 0.05, 0.5, 2.9, 0.02, 0.07, "steel", 0.01) for x in (-0.25, 0.25)]; s.box(-1.4, 1.4, 3.5, 3.62, 0, 0.1, "glow_amber", 0.01); s.at = I
    # deck gear on the roof
    s.at = facing((0, 4.4, 0), (0, 1, 0), (0, 0, -1)); [s.louvres(-1.6, 1.6, -z - 0.9, -z + 0.9, 0.03, "hull_d", 0.09, 0.05, 0.05) for z in (5.4, 7.8, 10.2)]; s.at = I
    for x in (-2.2, 2.2): s.tube([(x, 4.4, -3.0), (x, 4.55, -3.0), (x, 4.55, 12.8), (x, 4.4, 12.8)], 0.09, "pipe", 12, 0.2); [s.box(x - 0.16, x + 0.16, 4.4, 4.62, z - 0.08, z + 0.08, "iron", 0.02) for z in (-1, 2, 5, 8, 11)]
    s.box(-1.3, 1.3, 4.4, 4.85, -2.6, 1.8, "hull_b", 0.08); s.box(-0.9, 0.9, 4.85, 5.0, -2.0, 1.2, "hull_d", 0.05); s.lathe((0, 5.28, -7.2), (0, 1, 0), [(0, 0.7), (0.06, 0.66), (0.14, 0.4), (0.16, 0.05)], "hull_b", 36)
    for k, z in enumerate((-8.2, -7.9, -6.3)): s.cyl((-1.2 + k * 0.5, 5.3, z), (-1.2 + k * 0.5, 6.6 - k * 0.35, z), 0.025, "steel", 8)
    for q in (-1, 1):
        for z in (-9.9, 13.0): thruster(s, (q * 2.75, 4.0 if z > 0 else 1.1, z), (q, 0.2, 0))
    # legs: four wide feet
    for x in (-2.0, 2.0):
        for z in (-9.0, 10.6):
            s.lathe((x, -0.45, z), (0, -1, 0), [(0, 0.26), (0.3, 0.26), (0.34, 0.2), (0.62, 0.2)], "hull_b", 24); s.cyl((x, -0.9, z), (x, -1.2, z), 0.12, "steel", 20); s.box(x - 0.5, x + 0.5, -1.27, -1.15, z - 0.6, z + 0.6, "hull_d", 0.04); s.box(x - 0.52, x + 0.52, -1.3, -1.26, z - 0.62, z + 0.62, "rubber", 0.01); s.tube([(x * 0.6, -0.5, z + 0.7), (x * 0.95, -1.1, z + 0.2)], 0.05, "steel", 12)
    return s
ALL = {"drover": drover}
