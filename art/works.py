"""The Works: pale steel, orange cranes, green primer, cold light through a saw-toothed roof. Sizes follow sim/Works.cs."""
from station import *
import harbour as B, exchange as X, hull as K
from smelter import beam, brace, rivets
from gardens import bar_, sheet
HX, HZ, P, E, LOW, ROOF, HULL = 17.0, 54.0, 11.0, 47.0, -5.0, 16.0, -2.1; LINE = (-34.4, -1.4, 31.6); BRIDGE = 18.5; STEPS = 18; POSTS = (-41, -32.5, -23.5, -13.5, -4.5, 4.5, 13.5, 23.5, 32.5, 41); HOOPS = (-9, -4.5, 0, 14); BAYS = (-37.0, 0.0, 37.0); TABLES = (-11.6, -8.2, -4.8); BOARDS = (4, 7.4, 10.8)
PAL = dict(deck="floor_grey", plate="dplate", low="paint_slate", high="corr_cool", belt="paint_signal", line="paint_slate", dark="paint_slate", pier="paint_cool", crane="paint_signal", frame="paint_cool")
def new(name, seed, limit=1.5, reach=1.5): s = Set(name, seed); s.limit, s.reach = limit, reach; return s
def holes(side, hs): return [(min(along(side, a), along(side, b)) - 0.01, max(along(side, a), along(side, b)) + 0.01, c, d) for a, b, c, d in hs]
def rnd(s, a, b): return s.r.uniform(a, b)

# ---------------------------------------------------------------- steelwork
def guard(s, u0, u1, y, z=0.04):
    """Street railing: square posts, three bars, mesh below. In a wall frame."""
    n = max(1, round((u1 - u0) / 1.8)); w = (u1 - u0) / n
    for i in range(n + 1): x = min(max(u0 + i * w, u0 + 0.03), u1 - 0.03); s.box(x - 0.025, x + 0.025, y, y + 1.06, z - 0.025, z + 0.025, "paint_signal", 0.004); s.box(x - 0.06, x + 0.06, y, y + 0.015, z - 0.05, z + 0.05, "steel", 0.003)
    s.box(u0, u1, y + 1.04, y + 1.1, z - 0.035, z + 0.035, "paint_signal", 0.01)
    for h in (0.42, 0.73): s.box(u0, u1, y + h, y + h + 0.03, z - 0.012, z + 0.012, "paint_signal", 0.004)
    s.box(u0, u1, y, y + 0.13, z - 0.006, z + 0.006, "steel", 0.002)
def streetdeck(s, x0, x1, z0, z1, edge=()):
    """Steel plates on joists, worn bright where people walk, a yellow line along any edge named."""
    slabs(s, x0, x1, z0, z1, "deck_steel", 2.0, deep=0.02, bevel=0.003); lx = x1 - x0 < z1 - z0; L = z1 - z0 if lx else x1 - x0; n = round(L / 1.5)
    for i in range(n + 1):
        if lx: z = min(max(z0 + L * i / n, z0 + 0.08), z1 - 0.08); beam(s, (x0, -0.17, z), (x1, -0.17, z), 0.26, 0.12, "paint_cool")
        else: x = min(max(x0 + L * i / n, x0 + 0.08), x1 - 0.08); beam(s, (x, -0.17, z0), (x, -0.17, z1), 0.26, 0.12, "paint_cool")
    for a, b, c, d in edge: s.box(a, b, -0.01, 0.003, c, d, "hazard", 0)
def column(s, x, z, y0, y1, w=0.4):
    """A box column with stiffeners; the lower metre painted to be seen."""
    e = w / 2; s.box(x - e, x + e, y0, y1, z - e * 0.5, z + e * 0.5, "paint_cool", 0.01); [s.box(x + q * e - 0.03 * (q > 0), x + q * e + 0.03 * (q < 0), y0, y1, z - e, z + e, "paint_cool", 0.006) for q in (-1, 1)]
    for y in (y0, 0.0): s.box(x - e - 0.01, x + e + 0.01, y, y + 1.2, z - e - 0.01, z + e + 0.01, "hazard", 0.006); s.box(x - e - 0.08, x + e + 0.08, y, y + 0.04, z - e - 0.08, z + e + 0.08, "steel", 0.006); [s.lathe((x + a * (e + 0.045), y + 0.04, z + b * (e + 0.045)), (0, 1, 0), [(0, 0.018), (0.02, 0.016)], "steel", 6) for a in (-1, 1) for b in (-1, 1)]
def stair(s, x0, x1, z, sg):
    """Down from the end deck to the line. sg is the side of the hall."""
    n = STEPS; k = -LOW / n
    for i in range(n): a, b = sg * (z - i * 0.28), sg * (z - (i + 1) * 0.28); y = LOW * (i + 1) / n; s.box(x0 + 0.04, x1 - 0.04, y - 0.04, y, min(a, b), max(a, b), "dplate", 0.004); s.box(x0 + 0.04, x1 - 0.04, y - 0.045, y + 0.002, b - 0.02 * (sg < 0), b + 0.02 * (sg > 0), "hazard", 0.002)
    L = n * 0.28; s.at = frame((x0, 0, sg * z), (0, 0, -sg), (sg, 0, 0)) 
    for off_ in (0.0, (x1 - x0) * sg):
        s.prism([(0, -0.3), (L, LOW - 0.1), (L, LOW + 0.2), (0, 0.06)], off_ - 0.02, off_ + 0.02, "paint_cool", 0.004)
        for i in range(0, n + 1, 3): u = min(max(i * 0.28, 0.04), L - 0.04); y = LOW * u / L; s.box(u - 0.022, u + 0.022, y, y + 1.1, off_ - 0.022, off_ + 0.022, "paint_signal", 0.004)
        for h in (1.1, 0.6): s.tube([(0, h, off_), (L, LOW + h, off_)], 0.026 if h > 1 else 0.014, "paint_signal", 8)
    off(s)

# ---------------------------------------------------------------- the hall
def doorholes(side):
    if side in "lr": return [(c + a, c + b, y0, y1) for c in BAYS for a, b, y0, y1 in B.HOLES]
    return [(-15, -13, 0, 2.5), (13, 15, 0, 2.5)] + ([(3.5, 11.5, 0.95, 3.1), (-11.5, -3.5, 0.95, 3.1)] if side == "f" else [])
def walls(s):
    for side, at, a, b in (("l", -HX, -HZ, HZ), ("r", HX, -HZ, HZ), ("f", -HZ, -HX, HX), ("b", HZ, -HX, HX)):
        u0, u1 = on(s, side, at, a, b); H = holes(side, doorholes(side))
        # under the street: plain block, a painted dado, trays of cable, tool boards
        clad(s, u0, u1, LOW, -0.32, "concrete_cool", 3.0, 2.35, (), 0.006, 0.02, 0.002); band(s, u0, u1, LOW, LOW + 1.1, 0.026, "paint_slate", 0.004); band(s, u0, u1, LOW + 1.1, LOW + 1.16, 0.03, "paint_signal", 0.003); band(s, u0, u1, LOW, LOW + 0.16, 0.05, "iron", 0.006)
        s.box(u0, u1, -0.95, -0.91, 0.05, 0.4, "steel", 0.004); s.box(u0, u1, -0.95, -0.85, 0.39, 0.4, "steel", 0.003); [s.cyl((u0, -0.88, 0.09 + k * 0.06), (u1, -0.88, 0.09 + k * 0.06), 0.024, ("rubber", "paint_signal", "rubber", "pipe", "rubber")[k], 7) for k in range(5)]
        # street level: enamelled panels over a dark dado; a signal band; ribbed sheet to the roof
        clad(s, u0, u1, 0.2, 1.1, "paint_slate", 1.5, 0.9, H, 0.008, 0.026, 0.004); band(s, u0, u1, 0, 0.2, 0.05, "iron", 0.006, H); band(s, u0, u1, 1.1, 1.16, 0.034, "paint_signal", 0.003, H); clad(s, u0, u1, 1.16, 3.5, "paint_cool", 1.5, 2.34, H, 0.01, 0.022, 0.005, wear=0.5); band(s, u0, u1, 3.5, 4.5, 0.08, "paint_slate", 0.01, H); clad(s, u0, u1, 4.5, 13.0, "corr_cool", 3.0, 4.25, (), 0.01, 0.03, 0.004); band(s, u0, u1, 8.7, 8.9, 0.14, "paint_cool", 0.01)
        for y, r, m, z in ((5.2, 0.13, "paint_signal", 0.32), (5.6, 0.09, "steel", 0.28), (5.9, 0.06, "copper", 0.24), (11.8, 0.3, "duct", 0.5)):
            s.cyl((u0 + 0.2, y, z), (u1 - 0.2, y, z), r, m, 18); [flange(s, (u0 + 1.5 + i * 4.5, y, z), (1, 0, 0), r, "steel", 8) for i in range(int((u1 - u0 - 2) / 4.5) + 1)] if r > 0.08 else None
        for i in range(int((u1 - u0) / 3)): x = u0 + 1.5 + i * 3; s.box(x - 0.025, x + 0.025, 5.0, 6.1, 0.05, 0.09, "iron", 0.003); s.box(x - 0.025, x + 0.025, 5.0, 5.05, 0.05, 0.42, "iron", 0.003)
        if side in "lr":
            for c in BAYS: v0, v1 = on(s, side, at, c - 2, c + 2); portalframe(s, v0, v1, 0, 3.2, "paint_cool", "paint_signal", 0.3, 0.12); [s.box(q - 0.16, q + 0.16, 0, 1.0, 0.1, 0.15, "hazard", 0.008) for q in (v0 - 0.16, v1 + 0.16)]; [B.window(s, side, at, c + w0, c + w1, "paint_cool", "paint_signal") for w0, w1 in B.WIN]
        else:
            for q in H:
                if q[2] == 0: portalframe(s, q[0] + 0.01, q[1] - 0.01, 0, 2.5, "paint_cool", "paint_signal", 0.2, 0.08)
            if side == "f": [B.window(s, "f", -HZ, w0, w1, "paint_cool", "paint_signal", True, 0.95, 3.1) for w0, w1 in ((3.5, 11.5), (-11.5, -3.5))]
        on(s, side, at, a, b)
        # tool boards and fire points under the street
        for i in range(int((u1 - u0) / 9)):
            x = u0 + 4.5 + i * 9; s.box(x - 1.2, x + 1.2, LOW + 1.3, LOW + 2.5, 0.02, 0.05, "paint_cool", 0.004)
            for k in range(9): y = LOW + 1.5 + 0.42 * (k % 2); u = x - 1.0 + k * 0.25; L = rnd(s, 0.16, 0.34); s.box(u - 0.014, u + 0.014, y, y + L, 0.05, 0.07, "steel", 0.003); s.box(u - 0.035, u + 0.035, y + L, y + L + 0.05, 0.05, 0.075, s.r.choice(("steel", "paint_signal", "rubber")), 0.004)
    off(s)
def roof(s):
    """Nine teeth: a long slope of sheeting, then an upright face of glass looking the cold way."""
    n = 12; d = 2 * HZ / n; y0, y1 = 13.0, 15.7
    for i in range(n):
        a, b = -HZ + i * d, -HZ + (i + 1) * d; m = 10; w = 2 * HX / m
        for k in range(m):
            x0, x1 = -HX + k * w, -HX + (k + 1) * w; sheet(s, [(x0, y0, a + 0.1), (x1, y0, a + 0.1), (x1, y1, b - 0.1), (x0, y1, b - 0.1)], "corr_cool"); sheet(s, [(x0, y0, b - 0.06), (x1, y0, b - 0.06), (x1, y1, b - 0.06), (x0, y1, b - 0.06)][::-1], "win_north" if s.r.random() < 0.93 else "win_north2"); [bar_(s, (q, y0, b - 0.1), (q, y1, b - 0.1), 0.03 if q == x0 else 0.015, "paint_cool") for q in (x0, x0 + w / 3, x0 + 2 * w / 3)]; bar_(s, (x0, y0 + 0.02, a + 0.1), (x0, y1, b - 0.1), 0.05, "paint_cool")
        bar_(s, (-HX, (y0 + y1) / 2, b - 0.1), (HX, (y0 + y1) / 2, b - 0.1), 0.02, "paint_cool")
        for q in (-1, 1): sheet(s, [(q * HX, y0 - 0.02, a), (q * HX, y1 + 0.02, b), (q * HX, y0 - 0.02, b)][::-q], "corr_cool")
        # the truss under each valley
        beam(s, (-HX, y0 - 0.1, b), (HX, y0 - 0.1, b), 0.34, 0.26, "paint_cool"); beam(s, (-HX, y0 - 1.05, b), (HX, y0 - 1.05, b), 0.24, 0.2, "paint_cool"); t = 14
        for k in range(t): u, v = -HX + 2 * HX * k / t, -HX + 2 * HX * (k + 1) / t; brace(s, (u, y0 - (1.0 if k % 2 else 0.2), b), (v, y0 - (0.2 if k % 2 else 1.0), b), 0.04, "paint_cool")
def floor(s):
    slabs(s, -HX, HX, -HZ, HZ, "floor_grey", 3.0, y=LOW, bevel=0.006, deep=0.05)
    for q in (-1, 1): s.box(q * 1.6 - 0.05, q * 1.6 + 0.05, LOW - 0.01, LOW + 0.035, -HZ + 8, HZ - 8, "steel", 0.006); s.box(q * 1.6 - 0.14, q * 1.6 + 0.14, LOW - 0.01, LOW + 0.006, -HZ + 8, HZ - 8, "iron", 0)
    for c in LINE:
        for x in (-6.45, 6.3): s.box(x, x + 0.15, LOW - 0.01, LOW + 0.004, c - 11.5, c + 15, "hazard", 0)
        for z in (c - 11.5, c + 14.85): s.box(-6.3, 6.3, LOW - 0.01, LOW + 0.004, z, z + 0.15, "hazard", 0)
    for q in (-1, 1):
        for i in range(40): z = -50 + i * 2.5; s.box(q * 11.9 - 0.06, q * 11.9 + 0.06, LOW - 0.01, LOW + 0.004, z, z + 1.3, "line_white", 0)
def cradle(s, c):
    for z in (-4.5, 1.5, 7.5):
        for x in (-2.0, 2.0): s.box(x - 0.24, x + 0.24, LOW, LOW + 0.1, c + z - 0.24, c + z + 0.24, "steel", 0.01); s.lathe((x, LOW + 0.1, c + z), (0, 1, 0), [(0, 0.16), (1.0, 0.16), (1.02, 0.11), (2.15, 0.11)], "paint_signal", 18); s.lathe((x, HULL - 0.75, c + z), (0, 1, 0), [(0, 0.12), (0.06, 0.24), (0.2, 0.24)], "rubber", 18); s.lathe((x, LOW + 0.95, c + z), (0, 1, 0), [(0, 0.17), (0.02, 0.21), (0.1, 0.21), (0.12, 0.17)], "steel", 18)
        beam(s, (-2, LOW + 0.18, c + z), (2, LOW + 0.18, c + z), 0.2, 0.16, "paint_slate")
def nacelle(s, x, y, z, stage):
    """An engine pod on its way to a hull: bare core, half cowled, or finished. Axis along z, centred."""
    s.lathe((x, y, z - 1.9), (0, 0, 1), [(0, 0.3), (0.3, 0.55), (0.9, 0.62), (1.6, 0.5), (2.3, 0.55), (3.0, 0.42), (3.3, 0.62), (3.7, 0.8), (3.72, 0.72), (3.3, 0.4)], "iron", 30); [s.lathe((x, y, z - 1.7 + i * 0.42), (0, 0, 1), [(0, 0.6), (0.01, 0.68), (0.08, 0.68), (0.09, 0.6)], "steel", 30) for i in range(6)]
    for k in range(8): a = math.tau * k / 8; s.tube([(x + 0.66 * math.cos(a), y + 0.66 * math.sin(a), z - 1.5), (x + 0.72 * math.cos(a + 0.2), y + 0.72 * math.sin(a + 0.2), z - 0.3), (x + 0.6 * math.cos(a + 0.1), y + 0.6 * math.sin(a + 0.1), z + 0.9)], 0.03, ("copper", "steel", "brass", "rubber")[k % 4], 8, 0.15)
    if stage:
        for k in range(10):
            if k in (2, 3, 4) and stage == 1: continue
            a, b = math.tau * k / 10 + 0.01, math.tau * (k + 1) / 10 - 0.01; q = lambda t, r, w: (x + r * math.cos(t), y + r * math.sin(t), w)
            for w0, w1 in ((z - 1.8, z - 0.3), (z - 0.28, z + 1.2)): K.slab(s, [q(a, 0.9, w0), q(b, 0.9, w0), q(b, 0.9, w1), q(a, 0.9, w1)], 0.03, "zinc" if stage == 1 or k % 3 else "zinc2", 0.004, 0.006, q((a + b) / 2, 5, (w0 + w1) / 2))
def trolley(s, x0, x1, z0, z1, h=0.75):
    y = LOW; m = (x0 + x1) / 2; s.box(x0, x1, y + 0.22, y + 0.34, z0, z1, "paint_signal", 0.015)
    for a in (x0 + 0.2, x1 - 0.2):
        for b in (z0 + 0.35, z1 - 0.35): s.lathe((a - 0.05, y + 0.12, b), (1, 0, 0), [(0, 0.09), (0.01, 0.12), (0.09, 0.12), (0.1, 0.09)], "rubber", 18); s.box(a - 0.08, a + 0.08, y + 0.12, y + 0.24, b - 0.07, b + 0.07, "steel", 0.006)
    for b in (z0 + 0.8, z1 - 0.8): s.prism([(x0 + 0.1, y + 0.34), (x1 - 0.1, y + 0.34), (x1 - 0.1, y + 1.0), (m + 0.5, y + 0.55), (m - 0.5, y + 0.55), (x0 + 0.1, y + 1.0)], b - 0.08, b + 0.08, "paint_slate", 0.015)
def stock(s):
    """What stands by the line waiting to be fitted."""
    y = LOW
    for z, k in ((-40.5, 0), (-32.5, 1)): trolley(s, 7.4, 9.6, z - 2.1, z + 2.1); nacelle(s, 8.5, y + 1.18, z, k)
    s.box(-10, -7.8, y, y + 0.16, -39, -31, "paint_slate", 0.01)   # plates on edge in a rack
    for i in range(9): z = -38.9 + i * 0.975; s.box(-10, -7.8, y + 0.16, y + 0.26, z - 0.05, z + 0.05, "paint_signal", 0.006); [s.box(x - 0.03, x + 0.03, y + 0.16, y + 1.5, z - 0.03, z + 0.03, "paint_signal", 0.006) for x in (-9.95, -8.9, -7.85)]
    for i in range(16):
        x = -9.8 + (i % 8) * 0.24 + (0.13 if i % 8 > 3 else 0); z = -38.6 + (i // 8) * 4.0; s.box(x, x + 0.02, y + 0.26, y + rnd(s, 1.5, 2.1), z, z + rnd(s, 2.8, 3.5), s.r.choice(("zinc", "zinc2", "steel", "zinc")), 0.003)
    for x0, x1, z0, z1, h, m in ((-9.8, -7.6, 24, 26.4, 1.5, "paint_slate"), (-9.8, -7.6, 26.6, 29, 1.2, "paint_olive"), (-9.8, -7.6, 33, 36, 1.1, "paint_signal"), (7.6, 9.8, 24, 26, 1.3, "paint_cool"), (7.6, 9.8, 26.1, 28, 0.9, "paint_slate")): case(s, x0 + 0.03, x1 - 0.03, z0 + 0.03, z1 - 0.03, y, h, m)
    for x0, x1, z0, z1 in ((-10.8, -9.9, -9, -7), (9.9, 10.8, 3, 5), (-10.8, -9.9, 9, 11)):   # tool chests on wheels
        s.box(x0 + 0.02, x1 - 0.02, y + 0.14, y + 0.95, z0 + 0.02, z1 - 0.02, "yard_red", 0.015); s.box(x0, x1, y + 0.95, y + 1.0, z0, z1, "steel", 0.008); inner = x1 - 0.02 if x0 < 0 else x0 + 0.02; q = 1 if x0 < 0 else -1; [s.box(min(inner, inner + q * 0.012), max(inner, inner + q * 0.012), y + 0.2 + i * 0.15, y + 0.33 + i * 0.15, z0 + 0.06 + j * 0.95, z0 + 0.97 + j * 0.95, "yard_red", 0.004) or s.box(min(inner + q * 0.012, inner + q * 0.03), max(inner + q * 0.012, inner + q * 0.03), y + 0.3 + i * 0.15, y + 0.315 + i * 0.15, z0 + 0.15 + j * 0.95, z0 + 0.88 + j * 0.95, "steel", 0.002) for i in range(5) for j in (0, 1)]
        [s.lathe((a, y + 0.07, b - 0.03), (0, 0, 1), [(0, 0.07), (0.06, 0.07)], "rubber", 14) for a in (x0 + 0.15, x1 - 0.15) for b in (z0 + 0.2, z1 - 0.2)]; s.box(x0 + 0.2, x1 - 0.3, y + 1.0, y + 1.09, z0 + 0.3, z0 + 0.7, "paint_signal", 0.01); s.cyl((x0 + 0.4, y + 1.03, z0 + 1.0), (x1 - 0.3, y + 1.03, z0 + 1.5), 0.025, "steel", 8)
def stationside(s):
    """Counters and furniture along the streets."""
    for side, a, b, col in (("l", 21.4, 24.8, "paint_signal"), ("l", 12.2, 15.6, "paint_slate"), ("r", -24.8, -21.4, "yard_red"), ("r", -15.6, -12.2, "paint_slate")):
        u0, u1 = on(s, side, -HX if side == "l" else HX, a, b); s.box(u0, u1, 0, 0.1, 0, 0.8, "iron", 0.006); s.box(u0 + 0.02, u1 - 0.02, 0.1, 0.94, 0, 0.8, "paint_cool", 0.02); s.box(u0, u1, 0.94, 1.0, 0, 0.88, "steel", 0.01); n = 22; w = (u1 - u0 - 0.3) / n
        for i in range(n): x = u0 + 0.15 + i * w; s.box(x + w * 0.2, x + w * 0.8, 0.18, 0.86, 0.79, 0.825, col, 0.012)
        s.box(u0, u1, 1.0, 2.3, 0, 0.1, "paint_slate", 0.006); [s.box(x - 0.05, x + 0.05, 0, 2.3, 0.72, 0.84, col, 0.012) for x in (u0 + 0.05, u1 - 0.05)]; s.box(u0 - 0.02, u1 + 0.02, 2.22, 2.6, 0, 0.9, col, 0.025); s.box(u0 + 0.2, u1 - 0.2, 2.205, 2.222, 0.3, 0.55, "glow_panel", 0)
    u0, u1 = on(s, "l", -HX, -25, -20.2)   # lockers
    for i in range(12): w = (u1 - u0) / 12; x = u0 + i * w; s.box(x + 0.004, x + w - 0.004, 0.08, 2.0, 0, 0.58, "paint_slate" if i not in (3, 8) else "paint_signal", 0.008); [s.box(x + 0.1, x + w - 0.1, 1.6 + k * 0.07, 1.62 + k * 0.07, 0.578, 0.584, "void", 0) for k in range(4)]; s.box(x + w - 0.09, x + w - 0.06, 0.95, 1.12, 0.58, 0.61, "steel", 0.004)
    s.box(u0, u1, 0, 0.08, 0, 0.55, "iron", 0.004)
    for side, a, b in (("l", -17.4, -14.6), ("r", 12.4, 15.2)): u0, u1 = on(s, side, -HX if side == "l" else HX, a, b); s.box(u0, u1, 0.4, 0.46, 0.04, 0.58, "paint_signal", 0.015); [s.box(x - 0.03, x + 0.03, 0, 0.4, 0.06, 0.56, "steel", 0.008) for x in (u0 + 0.3, u1 - 0.3)]; s.box(u0, u1, 0.7, 0.95, 0.03, 0.08, "paint_signal", 0.015)
    for side, a, b in (("l", -13.4, -11.2), ("r", 16.6, 18.8)):   # machines that sell things
        u0, u1 = on(s, side, -HX if side == "l" else HX, a, b); m = (u0 + u1) / 2
        for k, c in ((0, "paint_signal"), (1, "paint_slate")):
            x0, x1 = (u0 + 0.02, m - 0.02) if k == 0 else (m + 0.02, u1 - 0.02); s.box(x0, x1, 0.04, 2.0, 0, 0.76, c, 0.03); s.box(x0 + 0.07, x1 - 0.27, 0.62, 1.86, 0.755, 0.765, "glass_dark", 0); s.box(x0 + 0.09, x1 - 0.29, 1.82, 1.85, 0.765, 0.77, "glow_panel", 0); s.box(x1 - 0.21, x1 - 0.06, 1.1, 1.5, 0.755, 0.775, "plastic", 0.006); s.box(x1 - 0.19, x1 - 0.08, 1.38, 1.46, 0.775, 0.777, "glow_green", 0); s.box(x0 + 0.1, x1 - 0.3, 0.16, 0.4, 0.75, 0.764, "void", 0)
            [s.lathe((x0 + 0.14 + i * 0.105, 0.68 + j * 0.285, 0.772), (0, 1, 0), [(0, 0.03), (0.14, 0.03), (0.16, 0.02)], s.r.choice(("paint_signal", "bottle_green", "paint_white", "yard_red", "paint_blue")), 9) for i in range(6) for j in range(4)]
    u0, u1 = on(s, "r", HX, 20.4, 24.6); s.box(u0, u1, 0, 0.94, 0, 0.58, "paint_slate", 0.015); s.box(u0 - 0.02, u1 + 0.02, 0.94, 1.0, 0, 0.6, "steel", 0.008); [s.plate(u0 + 0.06 + i * 1.03, u0 + 1.05 + i * 1.03, 0.12, 0.88, 0.575, 0.6, "paint_cool", 0.02, 0.004) for i in range(4)]; s.lathe((u0 + 0.8, 1.0, 0.3), (0, 1, 0), [(0, 0.2), (0.02, 0.2), (0.03, 0.08), (0.2, 0.06), (0.22, 0.16), (0.45, 0.2), (0.47, 0.17)], "nozzle", 22); s.box(u0 + 1.6, u0 + 2.2, 1.0, 1.28, 0.12, 0.5, "zinc", 0.02); s.lathe((u0 + 3.2, 1.0, 0.3), (0, 1, 0), [(0, 0.16), (0.1, 0.16), (0.12, 0.1), (0.3, 0.1), (0.32, 0.15), (0.36, 0.15)], "brass", 20); off(s)
    for z in (-52, 52): s.box(-2.2, 2.2, 0.4, 0.46, z - 0.28, z + 0.28, "paint_signal", 0.015); [s.box(x - 0.04, x + 0.04, 0, 0.4, z - 0.25, z + 0.25, "steel", 0.008) for x in (-1.8, 0, 1.8)]
def hall():
    s = new("works_hall", 91, 1.8, 2.2); walls(s); s.node("roof"); roof(s); s.node("line"); floor(s); [cradle(s, c) for c in LINE]; stock(s); s.node("streets")
    for q in (-1, 1):
        x0, x1 = sorted((q * P, q * HX)); streetdeck(s, x0, x1, -HZ, HZ, [(*sorted((q * P + q * 0.1, q * P + q * 0.28)), a, b) for a, b in ((-E, -BRIDGE - 1.5), (-BRIDGE + 1.5, BRIDGE - 1.5), (BRIDGE + 1.5, E))]); z0, z1 = sorted((q * E, q * HZ)); streetdeck(s, -P, P, z0, z1); streetdeck(s, -P, P, q * BRIDGE - 1.5, q * BRIDGE + 1.5)
        beam(s, (q * (P + 0.06), -0.2, -E), (q * (P + 0.06), -0.2, E), 0.44, 0.2, "paint_signal"); beam(s, (-P, -0.2, q * (E + 0.06)), (P, -0.2, q * (E + 0.06)), 0.44, 0.2, "paint_signal"); [beam(s, (-P, -0.2, q * BRIDGE + w * 1.42), (P, -0.2, q * BRIDGE + w * 1.42), 0.5, 0.2, "paint_signal") for w in (-1, 1)]
        for a, b in ((-E, -BRIDGE - 1.5), (-BRIDGE + 1.5, BRIDGE - 1.5), (BRIDGE + 1.5, E)): s.at = frame((q * P, 0, 0), (0, 0, 1 if q > 0 else -1), (-q, 0, 0)); u = sorted((a * q, b * q)); guard(s, u[0], u[1], 0); off(s)
        for w in (-1, 1): z = q * BRIDGE + w * 1.5; s.at = frame((0, 0, z), (-w, 0, 0), (0, 0, -w)); guard(s, -P, P, 0); off(s)
        s.at = frame((0, 0, q * (E - 0.08)), (q, 0, 0), (0, 0, q)); guard(s, -P, 8.9, 0); guard(s, 10.5, P, 0); off(s); stair(s, *sorted((q * 8.9, q * 10.5)), E, q)
        # crane rails on their columns
        for z in POSTS: column(s, q * 11.2, z, LOW, 8.4); s.prism([(q * 11.2 - 0.5, 8.4), (q * 11.2 + 0.5, 8.4), (q * 11.2 + 0.2, 7.7), (q * 11.2 - 0.2, 7.7)], z - 0.1, z + 0.1, "paint_cool", 0.01); beam(s, (q * 11.4, 8.1, z), (q * HX, 8.1, z), 0.24, 0.16, "paint_cool"); brace(s, (q * 11.3, 5.8, z), (q * 14, 8.0, z), 0.05, "paint_cool")
        beam(s, (q * 11.2, 8.82, -HZ + 0.2), (q * 11.2, 8.82, HZ - 0.2), 0.84, 0.4, "paint_signal", 0.04); s.box(q * 11.2 - 0.04, q * 11.2 + 0.04, 9.24, 9.32, -HZ + 0.2, HZ - 0.2, "steel", 0.006); [s.box(q * 11.2 - 0.12, q * 11.2 + 0.12, 8.44, 9.2, z - 0.012, z + 0.012, "paint_signal", 0) for z in [-HZ + 1 + i * 1.5 for i in range(71)]]
        # lamps: long shades over the streets, high bays over the line
        for i in range(18): z = -51 + i * 6; s.box(q * 13.9 - 0.11, q * 13.9 + 0.11, 4.2, 4.28, z - 1.3, z + 1.3, "paint_cool", 0.012); s.box(q * 13.9 - 0.07, q * 13.9 + 0.07, 4.185, 4.2, z - 1.25, z + 1.25, "glow_panel", 0); [s.cyl((q * 13.9, 4.28, z + w), (q * 13.9, 8.1 if abs(z) < 44 else 11.2, z + w), 0.008, "iron", 5) for w in (-1.0, 1.0)]
        for i in range(12): z = -49.5 + i * 9; s.lathe((q * 5.5, 12.55, z), (0, -1, 0), [(0, 0.12), (0.25, 0.14), (0.3, 0.2), (0.6, 0.45), (0.62, 0.42)], "paint_slate", 22); s.lathe((q * 5.5, 12.05, z), (0, -1, 0), [(0, 0.3), (0.03, 0.36), (0.05, 0.3)], "glow_lamp_cold", 18); s.cyl((q * 5.5, 12.55, z), (q * 5.5, 13.4, z), 0.02, "iron", 6)
        # air and power dropped to the line from under the streets
        for z in (-38, -30, -8, 8, 26, 38): s.tube([(q * 11.3, -0.5, z), (q * 10.6, -0.6, z), (q * 10.5, -2.2, z)], 0.025, "paint_signal", 8, 0.2); s.box(q * 10.5 - 0.08, q * 10.5 + 0.08, -2.5, -2.2, z - 0.08, z + 0.08, "plastic", 0.02)
    c = LINE[2]   # hoops of light round the finished ship
    for z in HOOPS: s.tube([(-6.0, LOW, c + z), (-6.0, 1.0, c + z), (-5.0, 2.2, c + z), (5.0, 2.2, c + z), (6.0, 1.0, c + z), (6.0, LOW, c + z)], 0.075, "paint_cool", 10, 0.3); s.tube([(-5.9, LOW + 0.6, c + z + 0.04), (-5.9, 0.97, c + z + 0.04), (-4.95, 2.1, c + z + 0.04), (4.95, 2.1, c + z + 0.04), (5.9, 0.97, c + z + 0.04), (5.9, LOW + 0.6, c + z + 0.04)], 0.035, "glow_panel", 8, 0.3)
    stationside(s); s.node("body"); return s

# ---------------------------------------------------------------- hulls on the line. Their axes are the Kestrel's own
def frames(s, z0, z1, step=0.62, mat="zinc", deep=0.16):
    """Ribs and stringers to the Kestrel's section."""
    def sec(z):
        if z >= -6.1: return K.BODY
        t = min(1, (z + 6.1) / -0.52); return [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(K.BODY, K.NECK)]
    n = round((z1 - z0) / step); m = len(K.BODY)
    for i in range(n + 1):
        z = z0 + (z1 - z0) * i / n; p = sec(z); p = [(x * 0.985, 1.2 + (y - 1.2) * 0.985) for x, y in p]; q = [(x * (1 - deep / 2.9), 1.2 + (y - 1.2) * (1 - deep / 1.7)) for x, y in p]
        for j in range(m): k = (j + 1) % m; s.prism([p[j], p[k], q[k], q[j]], z - 0.02, z + 0.02, mat, 0)
    for j in range(m):
        k = (j + 1) % m; a, b = K.BODY[j], K.BODY[k]; L = math.dist(a, b); c = max(1, round(L / 0.55))
        for t in range(c): x, y = (a[0] + (b[0] - a[0]) * t / c) * 0.97, 1.2 + (a[1] + (b[1] - a[1]) * t / c - 1.2) * 0.97; s.box(x - 0.025, x + 0.025, y - 0.025, y + 0.025, max(z0, -6.1), z1, mat if t else "zinc2", 0)
def innards(s, z0, z1):
    """Floor beams, ducts and looms that will vanish behind panels."""
    n = round((z1 - z0) / 0.62)
    for i in range(n + 1): z = z0 + (z1 - z0) * i / n; s.box(-2.5, 2.5, -0.16, -0.06, z - 0.02, z + 0.02, "zinc2", 0)
    for x in (-1.6, 0, 1.6): s.box(x - 0.04, x + 0.04, -0.06, 0.0, z0, z1, "zinc", 0)
    for x, y, r, m in ((-0.5, 2.6, 0.13, "duct"), (0.45, 2.62, 0.06, "copper"), (0.65, 2.62, 0.04, "steel"), (-2.5, 0.4, 0.05, "copper"), (2.5, 0.5, 0.05, "steel"), (2.5, 1.9, 0.07, "paint_signal")): s.cyl((x, y, z0), (x, y, z1), r, m, 10)
    for k in range(5): s.tube([(-2.6 + 0.04 * k, 2.1, z0)] + [(-2.6 + 0.04 * k, 2.1 + 0.03 * math.sin(i * 2 + k), z0 + (z1 - z0) * i / 8) for i in range(1, 9)], 0.016, ("yard_red", "paint_signal", "rubber", "paint_blue", "rubber")[k], 5, 0)
def hull1():
    s = new("works_hull1", 92, 2.0, 1.2); frames(s, -6.62, 12.4); innards(s, -6.0, 12.4); s.box(-0.3, 0.3, -0.5, -0.2, -6.6, 12.5, "zinc2", 0.02)
    # nose: bare hoops where the glass will go
    for pts in ([(1.5, -0.42, -6.62), (1.3, -0.46, -8.3), (0.5, -0.42, -9.45), (-0.5, -0.42, -9.45), (-1.3, -0.46, -8.3), (-1.5, -0.42, -6.62)], [(1.88, 0.02, -6.62), (1.83, 0.02, -8.6), (0.92, 0.02, -10.0), (-0.92, 0.02, -10.0), (-1.83, 0.02, -8.6), (-1.88, 0.02, -6.62)], [(1.8, 0.585, -6.6), (1.8, 0.585, -8.53), (1.0, 0.585, -9.94), (-1.0, 0.585, -9.94), (-1.8, 0.585, -8.53), (-1.8, 0.585, -6.6)]): s.tube(pts, 0.04, "zinc", 6, 0.04)
    for a, b, c in (((1.3, -0.46, -8.3), (1.83, 0.02, -8.6), (1.8, 0.585, -8.53)), ((0.5, -0.42, -9.45), (0.92, 0.02, -10.0), (1.0, 0.585, -9.94))): [s.tube([(q * p[0], p[1], p[2]) for p in (a, b, c)], 0.035, "zinc", 6, 0.02) for q in (-1, 1)]
    # the belly is on, and a few plates of the side
    s.at = facing((0, -0.5, 0), (0, -1, 0), (0, 0, 1)); K.plating(s, -2.55, 2.55, -2.0, 12.5, (), (), 2.0, 0.6, ("zinc", "zinc", "zinc2")); s.at = frame((2.9, 0, 0), (0, 0, -1), (1, 0, 0)); K.plating(s, -12.5, -8.0, -0.15, 1.3, (), (), 1.5, 0.45, ("zinc", "zinc2")); s.at = frame((-2.9, 0, 0), (0, 0, 1), (-1, 0, 0)); K.plating(s, 9.4, 12.5, -0.15, 2.2, (), (), 1.5, 0.45, ("zinc", "zinc2", "steel")); s.at = I
    for q in (-1, 1): [beam(s, (q * 2.8, y, z), (q * 3.7, y, z), 0.2, 0.14, "zinc2") for y in (0.6, 1.6) for z in (6.4, 10.4)]; s.lathe((q * 4.1, 1.1, 5.6), (0, 0, 1), [(0, 0.3), (0.05, 0.55), (0.1, 0.55), (0.12, 0.3)], "zinc", 24)
    return s
def hull2():
    s = K.hull(); s.name = "works_hull2"; s.limit, s.reach = 2.0, 1.0; remap = {"hull_a": "zinc", "hull_e": "zinc2", "hull_b": "steel", "hull_c": "zinc2"}; r = random.Random(9); c = s.nodes["body"]; grp = {}
    for i, (f, rn) in enumerate(zip(c["f"], c["rnd"])): grp.setdefault(rn, []).append(i)
    drop = set()
    for rn, fs in grp.items():
        p = sum((c["v"][v] for i in fs for v in c["f"][i]), V((0, 0, 0))) / sum(len(c["f"][i]) for i in fs); edge = 1.4 + 1.6 * math.sin(p.y * 1.7 + (2 if p.x > 0 else 0))
        if (p.z < edge + r.uniform(-0.6, 0.6) and p.y > -0.2) or p.z < -6.4: drop.update(fs)
    out = {k: [] for k in ("f", "mat", "rnd", "n", "uv", "wear")}; k = 0
    for i, f in enumerate(c["f"]):
        if i not in drop: out["f"].append(f); out["mat"].append(remap.get(c["mat"][i], c["mat"][i])); out["rnd"].append(c["rnd"][i]); [out[q].extend(c[q][k:k + len(f)]) for q in ("n", "uv", "wear")]
        k += len(f)
    c.update(out); s.at = I; frames(s, -6.62, 4.6, 0.62, "zinc2"); innards(s, -6.0, 4.4); print("  hull2 dropped", len(drop)); return s

# ---------------------------------------------------------------- moving things: a travelling crane and a welding robot
def crane(load):
    """The bridge of a crane; origin on the hall's middle line at the height of the rails. The trolley is a node of its own and hangs its load from a third."""
    s = new(f"works_crane{load}", 93, 1.5, 1.0); w = 11.2
    for z in (-1.0, 1.0): s.box(-w - 0.2, w + 0.2, 0.35, 1.25, z - 0.17, z + 0.17, "paint_signal", 0.02); [s.box(x - 0.02, x + 0.02, 0.35, 1.25, z - 0.2, z + 0.2, "paint_signal", 0.004) for x in [-10 + i * 2 for i in range(11)]]; s.box(-w, w, 1.25, 1.31, z - 0.04, z + 0.04, "steel", 0.005)
    for q in (-1, 1): s.box(q * w - 0.24, q * w + 0.24, 0.12, 0.55, -1.7, 1.7, "paint_slate", 0.03); [s.lathe((q * w - 0.07, 0.17, z), (1, 0, 0), [(0, 0.2), (0.02, 0.24), (0.12, 0.24), (0.14, 0.2)], "steel", 22) for z in (-1.4, 1.4)]; s.box(q * w - 0.3, q * w + 0.3, 0.5, 0.95, -0.4, 0.4, "paint_slate", 0.04)
    s.box(-10.6, -8.7, -1.6, 0.35, -1.5, -0.3, "paint_cool", 0.03); s.box(-10.65, -8.65, -1.1, -0.2, -1.52, -1.5, "glass_smoke", 0); s.box(-8.71, -8.68, -1.1, -0.2, -1.4, -0.4, "glass_smoke", 0); s.lathe((0, 1.35, 1.1), (0, 1, 0), [(0, 0.08), (0.03, 0.08), (0.04, 0.06), (0.14, 0.05), (0.16, 0.02)], "glow_amber", 14)
    s.node("trolley"); s.box(-0.9, 0.9, 1.36, 1.6, -1.25, 1.25, "paint_slate", 0.02); s.lathe((-0.5, 1.95, 0), (1, 0, 0), [(0, 0.3), (0.03, 0.36), (0.97, 0.36), (1.0, 0.3)], "steel", 24); s.box(0.55, 0.95, 1.6, 2.1, -0.3, 0.3, "paint_signal", 0.03); [s.lathe((x, 1.36, z), (0, 0, 1), [(0, 0.1), (0.1, 0.1)], "steel", 14) for x in (-0.7, 0.7) for z in (-1.05, 0.95)]
    s.node("hook"); [s.cyl((x, 0, z), (x, 5, z), 0.014, "steel", 5) for x in (-0.16, 0.16) for z in (-0.1, 0.1)]; s.box(-0.26, 0.26, -0.5, 0, -0.16, 0.16, "hazard", 0.03); s.tube([(0, -0.5, 0), (0, -0.72, 0), (0.14, -0.84, 0), (0, -0.98, 0), (-0.13, -0.86, 0)], 0.035, "iron", 10, 0.08)
    if load == 0:
        s.box(-0.09, 0.09, -1.12, -0.96, -1.5, 1.5, "paint_signal", 0.015); [s.cyl((0, -1.1, z), (q * 0.8, -2.0, z), 0.012, "steel", 5) for z in (-1.3, 1.1) for q in (-1, 1)]; nacelle(s, 0, -2.55, 0, 2)
    else:
        s.box(-1.6, 1.6, -1.12, -0.98, -0.06, 0.06, "paint_signal", 0.015); [s.cyl((x, -1.1, 0), (x, -1.9, 0), 0.01, "steel", 5) for x in (-1.5, 1.5)]; [s.box(x - 0.07, x + 0.07, -2.0, -1.85, -0.07, 0.07, "yard_red", 0.015) for x in (-1.5, 1.5)]; s.box(-1.9, 1.9, -3.5, -1.95, -0.03, 0.03, "zinc", 0.01); [s.box(-1.8 + i * 0.9 - 0.03, -1.8 + i * 0.9 + 0.03, -3.45, -2.0, 0.03, 0.09, "zinc2", 0.005) for i in range(5)]
    return s
def robot():
    """A welder: the base stands on the floor; turn, upper and fore are parts with their own pivots. The tip is 1.75 m along the fore-arm's +z."""
    s = new("works_robot", 94, 0.8, 0.7); s.box(-0.58, 0.58, 0, 0.14, -0.58, 0.58, "paint_slate", 0.02); s.lathe((0, 0.14, 0), (0, 1, 0), [(0, 0.42), (0.5, 0.36), (0.55, 0.42), (0.7, 0.42)], "paint_slate", 28); [s.lathe((a * 0.46, 0.14, b * 0.46), (0, 1, 0), [(0, 0.045), (0.04, 0.04)], "steel", 6) for a in (-1, 1) for b in (-1, 1)]; s.tube([(-0.3, 0.1, -0.5), (-0.5, 0.06, -0.62), (-0.5, 0.06, -1.6)], 0.05, "rubber", 10, 0.1)
    s.node("turn", (0, 0.84, 0)); s.lathe((0, 0.84, 0), (0, 1, 0), [(0, 0.4), (0.08, 0.4), (0.1, 0.34)], "paint_signal", 28); s.box(-0.3, 0.3, 0.9, 1.5, -0.26, 0.3, "paint_signal", 0.08, seg=2); s.lathe((-0.42, 1.4, 0.1), (1, 0, 0), [(0, 0.16), (0.02, 0.2), (0.82, 0.2), (0.84, 0.16)], "plastic", 24)
    s.node("upper", (0, 1.4, 0.1)); s.prism(rrect(-0.2, 0.2, 1.2, 3.2, 0.19, 8), 0.0, 0.2, "paint_signal", 0.02); s.lathe((-0.36, 3.0, 0.1), (1, 0, 0), [(0, 0.12), (0.02, 0.16), (0.7, 0.16), (0.72, 0.12)], "plastic", 22); s.tube([(0.24, 1.4, 0.1), (0.3, 2.2, 0.0), (0.24, 3.0, 0.1)], 0.03, "rubber", 8, 0.3)
    s.node("fore", (0, 3.0, 0.1)); s.box(-0.15, 0.15, 2.87, 3.17, -0.25, 0.6, "paint_signal", 0.05, seg=2); s.lathe((0, 3.0, 0.6), (0, 0, 1), [(0, 0.13), (0.6, 0.09), (0.62, 0.11), (0.74, 0.11), (0.76, 0.06), (0.9, 0.05)], "paint_signal", 20); s.tube([(0, 3.0, 1.45), (0, 3.0, 1.62), (0, 2.94, 1.85)], 0.022, "copper", 10, 0.08); s.tube([(0.1, 3.2, -0.1), (0.14, 3.3, 0.5), (0.06, 3.1, 1.2), (0, 3.02, 1.5)], 0.02, "rubber", 8, 0.2); return s

# ---------------------------------------------------------------- the rooms
def chamber(s, x0, x1, z0, z1, h, door, win, base, wall, top, split=1.1, floor_="rubber_floor", fsize=1.0, cap="paint_signal"):
    slabs(s, x0, x1, z0, z1, floor_, fsize)
    for side, at, a, b in (("f", z0, x0, x1), ("b", z1, x0, x1), ("l", x0, z0, z1), ("r", x1, z0, z1)):
        hs = ([(door[1], door[2], 0, 2.5)] if door[0] == side else []) + ([(win[1], win[2], 0.95, 3.1)] if win and win[0] == side else []); D = holes(side, hs); u0, u1 = on(s, side, at, a, b); band(s, u0, u1, 0, 0.12, 0.03, "iron", 0.004, D); clad(s, u0, u1, 0.12, split, base, 1.2, split, D, 0.006); band(s, u0, u1, split, split + 0.04, 0.034, cap, 0.004, D); clad(s, u0, u1, split + 0.04, h, wall, 1.8, h, D, 0.006, 0.018)
        for q in D:
            if q[2] == 0: portalframe(s, q[0] + 0.01, q[1] - 0.01, 0, 2.5, "paint_cool", "paint_signal", 0.16, 0.06)
        if win and win[0] == side: B.window(s, side, at, win[1], win[2], "paint_cool", "paint_signal", False)
    off(s); panels(s, x0, x1, z0, z1, h, top, 1.2, (), 0.02, 0.01)
def tubes(s, x0, x1, z, y): striplight(s, x0, x1, z - 0.12, z + 0.12, y, "paint_cool")
def mess():
    s = new("works_mess", 95, 0.9, 1.0); x0, x1, z0, z1 = -16.6, -2, -66.4, -54.4; chamber(s, x0, x1, z0, z1, 3.6, ("b", -15, -13), ("b", -11.5, -3.5), "paint_signal", "paint_cool", "paint_white", 1.0, "tile_floor", 1.2, "paint_slate")
    for x in TABLES:
        s.box(x - 0.42, x + 0.42, 0.71, 0.76, -61.4, -57.2, "laminate", 0.01); s.box(x - 0.43, x + 0.43, 0.715, 0.755, -61.41, -57.19, "steel", 0.003)
        for z in (-60.7, -57.9): s.box(x - 0.05, x + 0.05, 0.06, 0.71, z - 0.05, z + 0.05, "paint_slate", 0.01); s.box(x - 0.85, x + 0.85, 0.02, 0.08, z - 0.04, z + 0.04, "paint_slate", 0.01); [s.box(x + q * 0.78 - 0.04, x + q * 0.78 + 0.04, 0.06, 0.4, z - 0.04, z + 0.04, "paint_slate", 0.008) for q in (-1, 1)]
        for q in (-1, 1):
            for i in range(6): z = -61.05 + i * 0.7; s.lathe((x + q * 0.78, 0.4, z), (0, 1, 0), [(0, 0.13), (0.01, 0.17), (0.04, 0.175), (0.05, 0.16)], "paint_signal", 20)
            s.box(x + q * 0.78 - 0.03, x + q * 0.78 + 0.03, 0.36, 0.41, -61.2, -57.4, "steel", 0.006)
        for i in range(5):
            if s.r.random() < 0.7: z = -60.9 + i * 0.75; q = (-1) ** i * 0.2; s.box(x + q - 0.17, x + q + 0.17, 0.76, 0.78, z - 0.13, z + 0.13, "paint_slate", 0.008); s.lathe((x + q - 0.06, 0.78, z), (0, 1, 0), [(0, 0.05), (0.02, 0.08), (0.03, 0.085), (0.02, 0.07)], "paint_white", 16); s.lathe((x + q + 0.11, 0.78, z + 0.06), (0, 1, 0), [(0, 0.03), (0.08, 0.034), (0.08, 0.028)], s.r.choice(("steel", "paint_signal")), 12)
        tubes(s, x - 1.1, x + 1.1, -59.3, 3.58); tubes(s, x - 1.1, x + 1.1, -56.2, 3.58)
    s.box(-14.58, -5.02, 0, 0.1, -64.55, -63.95, "iron", 0.005); s.box(-14.6, -5, 0.1, 0.98, -64.58, -63.92, "paint_cool", 0.012); s.box(-14.66, -4.94, 0.98, 1.06, -64.66, -63.8, "steel", 0.01); [s.cyl((-14.6, 0.86, z), (-5, 0.86, z), 0.016, "steel", 10) for z in (-63.76,)]
    for i in range(5): x = -13.6 + i * 1.25; ring_(s, x - 0.5, x + 0.5, -64.5, -64.05, 0.03, 1.05, 1.08, "steel"); s.box(x - 0.47, x + 0.47, 1.05, 1.066, -64.47, -64.08, ("stew", "leaf_dark", "paint_cream2", "soil", "grain")[i], 0.004)
    s.box(-14.2, -7.8, 1.62, 1.67, -64.4, -64.1, "steel", 0.008); s.box(-14.1, -7.9, 1.6, 1.622, -64.32, -64.18, "glow_heat", 0); [s.cyl((x, 1.06, -64.25), (x, 1.62, -64.25), 0.014, "steel", 8) for x in (-14.1, -11, -7.9)]
    s.box(-15, -4.6, 0, 1.0, -66.4, -65.92, "paint_cool", 0.01); s.box(-15, -4.6, 1.0, 3.4, -66.4, -66.3, "tile", 0.004); [s.box(-14.6 + i * 2.5, -12.4 + i * 2.5, 1.7, 2.4, -66.3, -65.95, "paint_cool", 0.015) for i in range(4)]; [s.lathe((-14.4 + i * 0.55, 1.0, -66.1), (0, 1, 0), [(0, 0.12), (0.2 + 0.1 * (i % 3), 0.13), (0.21 + 0.1 * (i % 3), 0.1)], s.r.choice(("steel", "copper", "iron")), 18) for i in range(17)]
    s.box(-2.66, -2.0, 0, 2.0, -63.95, -62.65, "paint_slate", 0.03); s.box(-2.68, -2.65, 0.7, 1.85, -63.85, -63.0, "glass_dark", 0); s.box(-2.69, -2.66, 1.3, 1.6, -62.95, -62.75, "glow_green", 0); return s
def draw():
    s = new("works_draw", 96, 0.9, 1.0); x0, x1, z0, z1 = 2, 16.6, -66.4, -54.4; chamber(s, x0, x1, z0, z1, 3.6, ("b", 13, 15), ("b", 3.5, 11.5), "planks", "paint_cool", "paint_white", 1.0, "planks", 1.2, "paint_slate")
    for x in BOARDS:   # drafting tables, tilted, a lamp on an arm, a stool
        s.at = frame((x, 0.98, -62.9), (1, 0, 0), (0, math.sin(1.15), math.cos(1.15))); s.box(-0.88, 0.88, -0.5, 0.5, -0.025, 0.025, "planks", 0.008); s.box(-0.76, 0.76, -0.4, 0.42, 0.025, 0.027, "blueprint", 0); s.box(-0.88, 0.88, -0.12, -0.08, 0.03, 0.045, "steel", 0.004); s.box(-0.86, 0.86, -0.52, -0.48, 0.02, 0.07, "planks", 0.006); off(s)
        for q in (-0.7, 0.7): s.box(x + q - 0.03, x + q + 0.03, 0, 0.9, -62.95, -62.89, "paint_slate", 0.008); s.box(x + q - 0.03, x + q + 0.03, 0, 0.05, -63.35, -62.5, "paint_slate", 0.008)
        s.tube([(x + 0.8, 1.15, -63.3), (x + 0.75, 1.75, -63.35), (x + 0.2, 1.9, -62.9)], 0.012, "steel", 8, 0.04); s.lathe((x + 0.2, 1.92, -62.9), (-0.2, -1, 0), [(0, 0.03), (0.05, 0.1), (0.1, 0.11)], "paint_signal", 18); s.lathe((x + 0.18, 1.83, -62.9), (-0.2, -1, 0), [(0, 0.08), (0.003, 0.08)], "glow_lamp", 14)
    # a model of the hull on a plinth, half of it still bare ribs
    s.box(7.0, 10.6, 0, 0.82, -60.2, -58.2, "paint_slate", 0.02); s.box(6.96, 10.64, 0.82, 0.88, -60.24, -58.16, "planks", 0.01)
    n0 = len(s.nodes["body"]["v"]); frames(s, -6.62, 3.0, 0.8, "brass", 0.16)
    for sgn in (-1, 1): s.box(sgn * 2.9 - 0.04, sgn * 2.9 + 0.04, -0.1, 2.4, 3.0, 12.5, "paint_white", 0); s.lathe((sgn * 4.3, 1.1, 5.0), (0, 0, 1), [(0, 0.5), (0.4, 1.0), (6.5, 1.0), (7.4, 0.7)], "paint_white", 22)
    s.prism(K.BODY, 3.0, 12.6, "paint_white", 0.05); b = s.nodes["body"]["v"]
    for i in range(n0, len(b)): p = b[i]; b[i] = V((8.8 + (p.z - 1.3) * 0.15, 1.02 + p.y * 0.15, -59.2 + p.x * 0.15))
    s.cyl((8.2, 0.88, -59.2), (8.2, 0.98, -59.2), 0.02, "steel", 10); s.cyl((9.8, 0.88, -59.2), (9.8, 0.98, -59.2), 0.02, "steel", 10)
    s.box(2.6, 16, 0, 0.94, -66.4, -65.62, "planks", 0.01); s.box(2.56, 16.04, 0.94, 1.0, -66.4, -65.58, "planks", 0.01)
    for i in range(10):
        for j in range(8): a = 2.64 + i * 1.335; s.box(a + 0.01, a + 1.31, 0.08 + j * 0.106, 0.178 + j * 0.106, -65.63, -65.6, "planks", 0.004); [s.lathe((a + 0.66 + q, 0.13 + j * 0.106, -65.6), (0, 0, 1), [(0, 0.008), (0.012, 0.012), (0.018, 0.008)], "brass", 7) for q in (-0.35, 0.35)]
    for i in range(22): s.cyl((3 + i * 0.16, 1.0 + 0.045, -66.2), (3 + i * 0.16, 1.045, -65.75), 0.04, "paint_white", 10) if i % 5 else None
    s.box(9.2, 10.4, 1.0, 1.02, -66.1, -65.7, "blueprint", 0.002); u0, u1 = on(s, "r", x1, -64, -58); s.box(u0, u1, 0, 2.3, 0, 0.58, "paint_slate", 0.01); [s.box(u0 + 0.04 + i * 0.985, u0 + 1.0 + i * 0.985, 0.08, 2.24, 0.575, 0.6, "paint_cool", 0.01) or s.box(u0 + 0.88 + i * 0.985, u0 + 0.91 + i * 0.985, 1.0, 1.2, 0.6, 0.63, "steel", 0.004) for i in range(6)]; off(s)
    for x in (4.5, 9, 13.5): tubes(s, x - 1.2, x + 1.2, -62.9, 3.58); tubes(s, x - 1.2, x + 1.2, -57.5, 3.58)
    return s
def sick():
    s = new("works_sick", 97, 0.9, 1.0); x0, x1, z0, z1 = -16.6, -4, 54.4, 64.4; chamber(s, x0, x1, z0, z1, 3.2, ("f", -15, -13), None, "tile", "paint_cool", "paint_white", 1.3, "tile_floor", 1.2, "paint_teal")
    for x in (-12.2, -9.4):
        s.box(x - 0.46, x + 0.46, 0.36, 0.5, 62.3, 64.3, "paint_white", 0.03); s.box(x - 0.2, x + 0.2, 0, 0.36, 62.9, 63.7, "paint_slate", 0.03); s.soft(x - 0.44, x + 0.44, 0.5, 0.66, 62.3, 64.28, "mattress", 0.05); s.soft(x - 0.45, x + 0.45, 0.58, 0.73, 62.3, 63.6, "sheet", 0.05, 0.012, 8, 0.006); s.soft(x - 0.3, x + 0.3, 0.66, 0.79, 63.8, 64.2, "sheet", 0.05); [s.tube([(x + q * 0.49, 0.5, 62.9), (x + q * 0.49, 0.8, 62.95), (x + q * 0.49, 0.8, 63.6), (x + q * 0.49, 0.5, 63.65)], 0.014, "steel", 8, 0.05) for q in (-1, 1)]; s.box(x - 0.4, x + 0.4, 1.3, 1.5, 64.32, 64.4, "paint_slate", 0.01); s.box(x - 0.3, x + 0.1, 1.33, 1.47, 64.315, 64.33, "glow_med", 0)
    s.box(-4.14, -4, 0, 2.2, 56.5, 59.3, "paint_white", 0.015); s.box(-5.2, -4.14, 0, 0.5, 56.6, 59.2, "paint_white", 0.05); s.soft(-5.16, -4.2, 0.5, 0.68, 56.65, 59.15, "hide_teal", 0.06); s.box(-4.17, -4.13, 1.1, 1.6, 57.5, 58.3, "glow_med", 0); s.tube([(-4.14, 1.9, 57.9), (-4.8, 2.1, 57.9), (-4.9, 1.75, 57.9)], 0.03, "steel", 10, 0.1); s.lathe((-4.9, 1.75, 57.9), (0, -1, 0), [(0, 0.06), (0.05, 0.17), (0.09, 0.17)], "paint_white", 22); s.lathe((-4.9, 1.665, 57.9), (0, -1, 0), [(0, 0.14), (0.004, 0.14)], "glow_clinic", 18)
    s.box(-7.4, -4.2, 0, 2.1, 63.82, 64.4, "paint_white", 0.015); [s.box(-7.36 + i * 1.06, -6.36 + i * 1.06, 0.9, 2.02, 63.8, 63.825, "glass_frost", 0.004) or s.box(-7.36 + i * 1.06, -6.36 + i * 1.06, 0.1, 0.84, 63.8, 63.825, "paint_cool", 0.006) for i in range(3)]; s.box(-11.6, -8.4, 0, 0.94, 54.4, 54.96, "paint_teal", 0.015); s.box(-11.65, -8.35, 0.94, 1.0, 54.4, 55.02, "steel", 0.008); s.box(-11.2, -10.5, 1.0, 1.3, 54.5, 54.8, "paint_white", 0.03); s.lathe((-9.2, 1.0, 54.7), (0, 1, 0), [(0, 0.1), (0.12, 0.12), (0.13, 0.1)], "steel", 18)
    for x in (-13.6, -10.2, -6.8): tubes(s, x - 0.9, x + 0.9, 59.4, 3.18)
    tubes(s, -12, -9.6, 63, 3.18); return s
def credit():
    s = new("works_credit", 98, 0.9, 1.0); x0, x1, z0, z1 = 4, 16.6, 54.4, 64.4; chamber(s, x0, x1, z0, z1, 3.2, ("f", 13, 15), None, "paint_slate", "wall_grey", "ceiling_dark", 1.0, "carpet_grey", 2.0, "brass")
    s.box(8, 11, 0, 1.14, 59.5, 60.25, "paint_slate", 0.03); s.box(7.9, 11.1, 1.14, 1.2, 59.36, 60.36, "marble", 0.012); s.box(8.1, 10.9, 0.1, 0.13, 59.47, 59.5, "glow_lamp", 0); s.box(9.7, 10.3, 1.2, 1.56, 59.9, 59.94, "plastic", 0.01); s.box(8.5, 8.9, 1.2, 1.215, 59.6, 59.9, "label", 0.002)
    for x in (8.2, 10.2): s.soft(x, x + 0.6, 0.28, 0.46, 57.4, 58.0, "hide_black", 0.06, 0.02); s.soft(x, x + 0.6, 0.46, 0.95, 57.36, 57.48, "hide_black", 0.05, 0.02); s.lathe((x + 0.3, 0, 57.7), (0, 1, 0), [(0, 0.24), (0.015, 0.24), (0.03, 0.04), (0.28, 0.03)], "steel", 20)
    u0, u1 = on(s, "b", z1, 4, 16.6); s.box(u0, u1, 0, 2.3, 0, 0.56, "paint_slate", 0.01); n = 14
    for i in range(n):
        for j in range(4): w = (u1 - u0) / n; a = u0 + i * w; s.box(a + 0.008, a + w - 0.008, 0.06 + j * 0.56, 0.6 + j * 0.56, 0.555, 0.585, "paint_slate", 0.006); s.box(a + w * 0.3, a + w * 0.7, 0.48 + j * 0.56, 0.51 + j * 0.56, 0.585, 0.605, "brass", 0.004); s.box(a + w * 0.36, a + w * 0.64, 0.36 + j * 0.56, 0.43 + j * 0.56, 0.585, 0.588, "label", 0)
    off(s); bench(s, 4.02, 4.58, 55.6, 58.6, 0, "hide_black", "steel"); s.box(6.6, 12.4, 0, 0.012, 56.4, 61.6, "rug", 0.002)
    for x in (7.5, 9.5, 11.5): [spot(s, x, 3.17, z, 0.08, "steel") for z in (57.4, 59.8, 62.6)]
    for x in (5.2, 14.6): [spot(s, x, 3.17, z, 0.08, "steel") for z in (56.6, 60.4)]
    return s

# ---------------------------------------------------------------- a bay
def bay():
    def walls_(s, p):
        for side, at, a, b, door in (("l", -12, -16, 16, None), ("r", 16, -16, 16, True), ("f", -16, -12, 16, None), ("b", 16, -12, 16, None)):
            u0, u1 = on(s, side, at, a, b); W = B.HOLES if door else []; clad(s, u0, u1, 0.2, 1.1, "paint_slate", 2.0, 0.9, W, 0.01, 0.03, 0.005); band(s, u0, u1, 0, 0.2, 0.06, "iron", 0.008, W); band(s, u0, u1, 1.1, 1.18, 0.04, "paint_signal", 0.004, W); clad(s, u0, u1, 1.18, 3.5, "paint_cool", 2.0, 2.3, W, 0.012, 0.026, 0.006, wear=0.7); band(s, u0, u1, 3.5, 4.1, 0.08, "paint_slate", 0.01); clad(s, u0, u1, 4.1, 10.8, "corr_cool", 3.0, 3.35, (), 0.01, 0.03, 0.004, wear=0.6)
            for y, r, m in ((9.4, 0.24, "duct"), (9.95, 0.1, "paint_signal"), (8.9, 0.07, "steel")): s.cyl((u0, y, 0.36), (u1, y, 0.36), r, m, 16); [flange(s, (u0 + 2 + i * 4, y, 0.36), (1, 0, 0), r, "steel", 8) for i in range(int((u1 - u0) / 4))]
            for i in range(int((u1 - u0) / 4)): x = u0 + 2 + i * 4; brace(s, (x - 2, 4.2, 0.12), (x, 8.4, 0.12), 0.05, "paint_cool"); brace(s, (x, 8.4, 0.12), (x + 2, 4.2, 0.12), 0.05, "paint_cool")
        off(s)
    def extra(s, p):   # two fitter's arms folded against the wall, ready to reach over a hull
        for x in (-5.0, 5.5): s.box(x - 0.5, x + 0.5, 5.2, 6.6, -15.95, -15.3, "paint_slate", 0.04); s.lathe((x, 5.9, -15.1), (0, 1, 0), [(-0.5, 0.3), (0.5, 0.3)], "paint_signal", 24); s.box(x - 0.2, x + 2.8, 5.7, 6.1, -15.2, -14.85, "paint_signal", 0.05); s.lathe((x + 2.8, 5.5, -15.02), (0, 1, 0), [(0, 0.24), (0.8, 0.24)], "plastic", 22); s.box(x + 0.6, x + 2.8, 6.3, 6.6, -14.95, -14.65, "paint_signal", 0.05); s.lathe((x + 0.6, 6.0, -14.8), (0, 1, 0), [(0, 0.12), (0.6, 0.16)], "steel", 18); s.tube([(x, 6.6, -15.3), (x + 0.8, 7.2, -15.2), (x + 2.6, 6.8, -15.1), (x + 2.8, 6.4, -15.0)], 0.04, "rubber", 10, 0.3)
    return B.bay("works_bay", 99, {**PAL, "walls": walls_}, extra)

# ---------------------------------------------------------------- outside
def truss(s, a, b, w, mat="hull_steel", r=0.25, step=None):
    """A square lattice girder between two points."""
    a, b = V(a), V(b); L = (b - a).length; keep = s.at; s.at = facing(a, b - a, (0, 1, 0) if abs((b - a).normalized().y) < 0.9 else (1, 0, 0)); e = w / 2; c = ((-e, -e), (e, -e), (e, e), (-e, e)); n = max(1, round(L / (step or w * 1.3)))
    for x, y in c: s.cyl((x, y, 0), (x, y, L), r, mat, 6, 0)
    for i in range(n):
        for k in range(4): p, q = c[k], c[(k + 1) % 4]; s.cyl((*p, L * i / n), (*q, L * (i + 1) / n), r * 0.5, mat, 5, 0); s.cyl((*p, L * i / n), (*q, L * i / n), r * 0.5, mat, 5, 0)
    s.at = keep
def pod(s, c, q):
    """One bay seen from outside: a braced steel box standing off the hall."""
    x0, x1 = sorted((q * 18.6, q * 50.6)); z0, z1 = c - 17.2, c + 17.2; hole = (*sorted((q * 33.4 - 13, q * 33.4 + 13)), *sorted((c - 15 * (1 if q < 0 else -1), c + 17 * (1 if q < 0 else -1))))
    X.deckplate(s, x0, x1, z0, z1, 14.9, "hull_steel", 4.6, [hole]); X.deckplate(s, x0, x1, z0, z1, -8, "hull_slate", 6.0, (), False)
    for side, at, a, b in (("r", x0, z0, z1), ("l", x1, z0, z1), ("b", z0, x0, x1), ("f", z1, x0, x1)):
        u0, u1 = on(s, side, at, a, b); s.box(u0, u1, -7.9, 14.4, -0.8, -0.5, "hull_back", 0); n = 6; w = (u1 - u0) / n
        for i in range(n):
            for j in range(3): y = -7.6 + j * 7.3; s.box(u0 + i * w + 0.1, u0 + (i + 1) * w - 0.1, y + 0.1, y + 7.2, -0.55, rnd(s, -0.42, -0.3), "hull_steel" if s.r.random() < 0.85 else "hull_slate", 0.05)
            if i % 2 == 0: s.box(u0 + (i + 0.3) * w, u0 + (i + 0.7) * w, 2.2, 3.4, -0.4, -0.25, "win_north_out" if s.r.random() < 0.7 else "port", 0.02)
        for y in (-7.8, 14.2): s.box(u0, u1, y - 0.45, y + 0.45, -0.5, 0.1, "hull_signal", 0.06)
        for x in (u0, (u0 + u1) / 2, u1): s.box(max(u0, x - 0.4), min(u1, x + 0.4), -7.8, 14.2, -0.5, 0.1, "hull_signal", 0.06)
        for a_, b_ in ((u0, (u0 + u1) / 2), (u1, (u0 + u1) / 2)): s.cyl((a_, -7.4, -0.1), (b_, 13.8, -0.1), 0.28, "hull_signal", 8)
    off(s); [truss(s, (q * 17, y, c + w * 9), (q * 19.4, y, c + w * 9), 2.4) for y in (-4, 8) for w in (-1, 1)]
def outer():
    s = new("works_out", 100, 7.0, 5.0)
    for c in BAYS: [pod(s, c, q) for q in (-1, 1)]
    # the hall: plain sides, and the saw-toothed roof lit from inside
    for q in (-1, 1):
        u0, u1 = on(s, "l" if q > 0 else "r", q * 17.6, -54.6, 54.6); n = 26; w = (u1 - u0) / n; s.box(u0, u1, -10, 16, -0.6, -0.3, "hull_back", 0); [s.box(u0 + i * w + 0.06, u0 + (i + 1) * w - 0.06, -10 + j * 6.5 + 0.06, -3.5 + j * 6.5, -0.35, rnd(s, -0.12, 0), "hull_slate", 0.04) for i in range(n) for j in range(4)]
        u0, u1 = on(s, "f" if q > 0 else "b", q * 54.6, -17.6, 17.6); s.box(u0, u1, 8, 16, -0.6, 0, "hull_slate", 0.1); [s.box(u0 + (i + 0.5) * 35.2 / 7 - 1.9, u0 + (i + 0.5) * 35.2 / 7 + 1.9, 9.4, 14.4, 0, 0.1, "win_north_out", 0.02) for i in range(7)]; [s.box(u0 + i * 35.2 / 7 - 0.25, u0 + i * 35.2 / 7 + 0.25, 8, 16, 0, 0.5, "hull_signal", 0.05) for i in range(8)]
        u0, u1 = on(s, "f" if q > 0 else "b", q * 67, -17, 17); s.box(u0, u1, -8, 8, -13, 0, "hull_steel", 0.2); [s.box(u0 + 2 + i * 3.2, u0 + 4.2 + i * 3.2, 0.9, 3.2, -0.1, 0.06, "win_north_out" if s.r.random() < 0.6 else "port", 0.02) for i in range(10)]; s.box(u0 - 0.2, u1 + 0.2, 7.4, 8.4, -13, 0.25, "hull_signal", 0.1); s.box(u0 - 0.2, u1 + 0.2, -8.4, -7.4, -13, 0.25, "hull_signal", 0.1)
    off(s); s.box(-17.6, 17.6, -10.4, -9.8, -54.6, 54.6, "hull_slate", 0.1); n = 12; d = 108.8 / n
    for i in range(n):
        a = -54.4 + i * d; b = a + d; s.at = frame((0, 0, 0), (0, 0, -1), (1, 0, 0)); s.prism([(-b, 15.8), (-a, 15.8), (-a, 16.0), (-b + 0.3, 19.8), (-b, 19.8)], -17.6, 17.6, "hull_steel", 0.05); off(s)
        for k in range(10): x = -17 + k * 3.4; s.box(x + 0.15, x + 3.25, 16.3, 19.4, b - 0.02, b + 0.06, "win_north_out", 0)
        [s.box(-17.7 + k * 35.1, -17.4 + k * 35.1, 15.8, 19.9, b - 0.3, b + 0.2, "hull_signal", 0.04) for k in (0, 1)]
    # beneath: tanks, a docking mast, radiators
    for x in (-3.2, 3.2):
        for z in (-12, 0, 12): s.lathe((x, -10, z), (0, -1, 0), [(0, 1.4), (1, 2.9), (18, 2.9), (19.4, 2.2), (20, 0.8)], "hull_steel", 26); [s.lathe((x, -10 - y, z), (0, -1, 0), [(0, 2.9), (0.05, 3.1), (0.5, 3.1), (0.55, 2.9)], "hull_signal", 26) for y in (3, 15)]
    truss(s, (0, -10, 0), (0, -40, 0), 2.2); s.lathe((0, -40, 0), (0, -1, 0), [(0, 1.8), (0.4, 2.4), (2, 2.4), (3.4, 0.6)], "hull_signal", 20)
    # the slip: two towers of lattice, a travelling beam, and the ribs of a freighter between them
    for q in (-1, 1):
        for y in (-16, 20): truss(s, (q * 17, y, 66), (q * 17, y, 156), 3.6, "hull_steel", 0.32)
        for z in (68, 90, 112, 134, 154): truss(s, (q * 17, -14.2, z), (q * 17, 18.2, z), 2.6, "hull_steel", 0.26)
        for z in (79, 101, 123, 145): s.box(q * 14.9 - 0.4, q * 14.9 + 0.4, 17.2, 17.9, z - 1.4, z + 1.4, "hull_trim", 0.05); s.box(q * 14.8 - 0.3, q * 14.8 + 0.3, 17.1, 17.22, z - 1.2, z + 1.2, "win_north_out", 0)
    for z in (70, 92, 114, 136, 154): truss(s, (-17, -16, z), (17, -16, z), 2.6, "hull_steel", 0.26)
    for z in (106, 110): s.box(-19, 19, 20.4, 23.6, z - 0.7, z + 0.7, "hull_signal", 0.1)
    s.box(-6.5, -2.5, 19, 21, 104.6, 111.4, "hull_trim", 0.15); [s.cyl((-4.5 + a, 19, 108 + b), (-4.5 + a, 12.4, 108 + b), 0.09, "hull_trim", 6) for a in (-0.6, 0.6) for b in (-0.5, 0.5)]
    def ring_at(z, r): return [(math.cos(t) * r * (1.12 if abs(math.cos(t)) > 0.5 else 1), math.sin(t) * r * 0.95) for t in [math.tau * (k + 0.5) / 10 for k in range(10)]]
    R = lambda z: 9.4 if z < 128 else 9.4 - (z - 128) ** 1.6 / 22
    zs = [82 + i * 3 for i in range(23)]
    for z in zs:
        p = ring_at(z, R(z)); q = ring_at(z, R(z) - 1.0)
        for j in range(10): k = (j + 1) % 10; s.prism([p[j], p[k], q[k], q[j]], z - 0.16, z + 0.16, "hull_zinc", 0)
    for a, b in zip(zs, zs[1:]):
        p, q = ring_at(a, R(a)), ring_at(b, R(b))
        for j in range(10):
            k = (j + 1) % 10; s.cyl((*p[j], a), (*q[j], b), 0.16, "hull_zinc", 5, 0)
            if a < 104 and s.r.random() < 1.15 - (a - 82) / 22 or j in (6, 7, 8) and a < 124: K.slab(s, [(*p[j], a), (*p[k], a), (*q[k], b), (*q[j], b)], 0.14, "hull_zinc" if s.r.random() < 0.8 else "hull_steel", 0.06, 0.03, ((p[j][0] + p[k][0]) * 4, (p[j][1] + p[k][1]) * 4, (a + b) / 2))
    s.box(-0.8, 0.8, -8.6, -7.2, 80, 148, "hull_zinc", 0.1); [s.box(x - 0.5, x + 0.5, -14.6, -8.8, z - 0.5, z + 0.5, "hull_signal", 0.08) for x in (-4, 4) for z in (88, 106, 124, 140)]
    for i in range(3): s.lathe((-5.2 + i * 5.2, 0.2, 80.5), (0, 0, -1), [(0, 1.4), (1.4, 2.0), (1.5, 1.9), (0.2, 1.2)], "hull_trim", 24)
    return s
ROOMS = {"works_hall", "works_mess", "works_draw", "works_sick", "works_credit"}
ALL = {"works_hall": hall, "works_hull1": hull1, "works_hull2": hull2, "works_crane0": lambda: crane(0), "works_crane1": lambda: crane(1), "works_robot": robot, "works_mess": mess, "works_draw": draw, "works_sick": sick, "works_credit": credit, "works_bay": bay, "works_out": outer,
    "works_leaf": lambda: leaf("works_leaf", 1.0, 2.5, "paint_signal", "glass_frost", "paint_slate"), "works_shutter": lambda: B.shutter("works_shutter", "paint_slate")}
