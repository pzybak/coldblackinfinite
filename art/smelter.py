"""The Smelter: a furnace in a pit, catwalks round it, soot on everything. Sizes follow sim/Smelter.cs."""
from station import *
import harbour as B, exchange as X
H, P, Q, VAT, LOW, TOP, ROOF = 21.0, 15.0, 8.6, 5.4, -6.0, 5.5, 20.0; TREAD, STEPS = 0.28, 24; UPEND = Q - STEPS * TREAD
PAL = dict(deck="concrete_dark", plate="dplate", low="brick", high="corr", belt="paint_ochre", line="iron", dark="plate", pier="paint_ox", crane="paint_ochre", frame="plate")
def new(name, seed, limit=1.4, reach=1.6): s = Set(name, seed); s.limit, s.reach = limit, reach; return s
ALLS = (("l", -H), ("r", H), ("f", -H), ("b", H))

# ---------------------------------------------------------------- steelwork
def beam(s, a, b, h=0.3, w=0.2, mat="paint_ox", t=0.025, up=(0, 1, 0)):
    """A rolled steel joist from a to b: two flanges and a web."""
    a, b = V(a), V(b); keep = s.at; d = (b - a).normalized(); L = (b - a).length; s.at = facing(a, d, up)
    s.box(-w / 2, w / 2, h / 2 - t, h / 2, 0, L, mat, 0.005); s.box(-w / 2, w / 2, -h / 2, -h / 2 + t, 0, L, mat, 0.005); s.box(-t / 2, t / 2, -h / 2 + t, h / 2 - t, 0, L, mat, 0); s.at = keep
def brace(s, a, b, r=0.035, mat="paint_ox"): s.cyl(a, b, r, mat, 8)
def column(s, x, z, y0, y1, w=0.6, mat="paint_ox", step=1.5):
    """A built-up column: four angles laced with flat bar."""
    e = w / 2; a = 0.09
    for p in (-1, 1):
        for q in (-1, 1): s.box(x + p * e - (a if p > 0 else 0), x + p * e + (0 if p > 0 else a), y0, y1, z + q * e - 0.02 * (q > 0), z + q * e + 0.02 * (q < 0), mat, 0.004); s.box(x + p * e - 0.02 * (p > 0), x + p * e + 0.02 * (p < 0), y0, y1, z + q * e - (a if q > 0 else 0), z + q * e + (0 if q > 0 else a), mat, 0.004)
    n = max(1, round((y1 - y0) / step)); h = (y1 - y0) / n
    for i in range(n):
        u, v = (y0 + i * h, y0 + (i + 1) * h) if i % 2 == 0 else (y0 + (i + 1) * h, y0 + i * h)
        for q in (-1, 1): k = q * (e - 0.012); s.tube([(x - e + 0.05, u, z + k), (x + e - 0.05, v, z + k)], 0.02, mat, 6); s.tube([(x + k, u, z - e + 0.05), (x + k, v, z + e - 0.05)], 0.02, mat, 6)
    s.box(x - e - 0.06, x + e + 0.06, y0, y0 + 0.05, z - e - 0.06, z + e + 0.06, "plate", 0.006); s.box(x - e + 0.06, x + e - 0.06, y0, y1, z - e + 0.06, z + e - 0.06, "void", 0)
def hrail(s, u0, u1, y, h=1.1, mat="paint_ochre", z=0.04, kick=True):
    """A pipe handrail along a wall frame: posts, two rails, a kicking plate."""
    n = max(1, round((u1 - u0) / 1.5)); w = (u1 - u0) / n
    for i in range(n + 1): x = min(max(u0 + i * w, u0 + 0.03), u1 - 0.03); s.cyl((x, y, z), (x, y + h - 0.02, z), 0.024, mat, 10); s.box(x - 0.05, x + 0.05, y, y + 0.012, z - 0.035, z + 0.035, "iron", 0.002)
    for q, r in ((h - 0.025, 0.028), (h * 0.55, 0.018)): s.cyl((u0, y + q, z), (u1, y + q, z), r, mat, 10)
    if kick: s.box(u0, u1, y, y + 0.12, z - 0.008, z + 0.004, "plate", 0.002)
def deck(s, x0, x1, z0, z1, y=0.0, plate=(), t=0.28, pitch=1.5):
    """Grating on joists. plate: stretches (x0, x1, z0, z1) covered with chequer plate instead."""
    for a, b, c, d in cut([(x0, x1, z0, z1)], plate):
        nx, nz = max(1, round((b - a) / 1.5)), max(1, round((d - c) / 1.5)); dx, dz = (b - a) / nx, (d - c) / nz
        for i in range(nx):
            for j in range(nz): s.box(a + i * dx + 0.006, a + (i + 1) * dx - 0.006, y - 0.03, y, c + j * dz + 0.006, c + (j + 1) * dz - 0.006, "grate", 0); ring_(s, a + i * dx + 0.004, a + (i + 1) * dx - 0.004, c + j * dz + 0.004, c + (j + 1) * dz - 0.004, 0.02, y - 0.04, y + 0.002, "iron", 0)
    for q in plate:
        a, b, c, d = max(q[0], x0), min(q[1], x1), max(q[2], z0), min(q[3], z1)
        if b - a > 0.05 and d - c > 0.05: slabs(s, a, b, c, d, "dplate", 1.2, y=y, deep=0.02)
    long_x = x1 - x0 > z1 - z0; n = max(1, round(((x1 - x0) if long_x else (z1 - z0)) / pitch))
    for i in range(n + 1):
        if long_x: x = min(max(x0 + (x1 - x0) * i / n, x0 + 0.07), x1 - 0.07); beam(s, (x, y - t / 2 - 0.02, z0), (x, y - t / 2 - 0.02, z1), t - 0.05, 0.12)
        else: z = min(max(z0 + (z1 - z0) * i / n, z0 + 0.07), z1 - 0.07); beam(s, (x0, y - t / 2 - 0.02, z), (x1, y - t / 2 - 0.02, z), t - 0.05, 0.12)
def flight(s, x0, z0, dx, dz, y0, rise, n, w, rails=(True, True)):
    """Stair of n grating treads from (x0, z0), the middle of the foot, running along (dx, dz)."""
    d = V((dx, 0, dz)); sd = V((-dz, 0, dx)); keep = s.at; s.at = facing((x0, y0, z0), d)   # local x across, z along
    L = n * TREAD; k = rise / L
    for i in range(n): y = rise * (i + 1) / n if rise > 0 else rise * i / n + rise / n; s.box(-w / 2 + 0.03, w / 2 - 0.03, y - 0.03, y, i * TREAD, (i + 1) * TREAD, "grate", 0); s.box(-w / 2 + 0.03, w / 2 - 0.03, y - 0.04, y + 0.003, i * TREAD if rise > 0 else (i + 1) * TREAD - 0.03, (i * TREAD + 0.03) if rise > 0 else (i + 1) * TREAD, "hazard", 0.002)
    for q, on_ in ((-1, rails[0]), (1, rails[1])):
        x = q * (w / 2); s.tube([(x, 0.0, 0), (x, rise, L)], 0.001, "iron", 3)
        a, b = V((x, -0.06, 0)), V((x, rise - 0.06, L)); s.bar([(0, -0.2), (L, rise - 0.2), (L, rise + 0.04), (0, 0.04)], x - 0.025, x + 0.025, "paint_ox", 0.004)
        if on_:
            for i in range(0, n + 1, 5): z = min(max(i * TREAD, 0.04), L - 0.04); s.cyl((x, k * z, z), (x, k * z + 1.08, z), 0.022, "paint_ochre", 10)
            for h in (1.08, 0.6): s.cyl((x, h, 0), (x, rise + h, L), 0.026 if h > 1 else 0.017, "paint_ochre", 10)
    s.at = keep
def rivets(s, u0, u1, y, z, n, r=0.018, mat="plate"):
    for i in range(n): s.lathe((u0 + (u1 - u0) * (i + 0.5) / n, y, z), (0, 0, 1), [(0, r), (r * 0.5, r * 0.8), (r * 0.75, r * 0.3)], mat, 6)
def hoop(s, y, r, h, mat="plate", t=0.05, n=48, rv=40):
    s.lathe((0, y, 0), (0, 1, 0), [(0, r), (0.01, r + t), (h - 0.01, r + t), (h, r)], mat, n)
    for i in range(rv): a = math.tau * i / rv; w = (math.cos(a), 0, math.sin(a)); s.at = facing((w[0] * (r + t), y + h / 2, w[2] * (r + t)), w); s.lathe((0, 0, 0), (0, 0, 1), [(0, 0.035), (0.018, 0.028), (0.026, 0.01)], mat, 6)
    off(s)

# ---------------------------------------------------------------- the hall
def wallholes(side):
    h = [(-2.02, 2.02, 0, 3.22)] + [(a - 0.02, b + 0.02, 0.93, 3.12) for a, b in B.WIN]
    if side in "lr": h += [(min(along(side, a), along(side, b)) - 0.01, max(along(side, a), along(side, b)) + 0.01, 0, 2.51) for a, b in ((17.4, 19.4), (-19.4, -17.4))]
    return h
def shell(s):
    # the casting floor: worn concrete, iron plates where things are dragged
    slabs(s, -H, H, -H, H, "concrete_dark", 3.0, y=LOW, bevel=0.008, holes=[(-6, 6, -12.4, -10.4)], deep=0.06)
    for x0, x1, z0, z1 in ((-13, 13, 13, 15), (-1.5, 1.5, 8, 11), (12.6, 16.6, -14, 10), (-9, 9, -15.4, -12.7)): slabs(s, x0, x1, z0, z1, "plate", 1.5, y=LOW + 0.02, deep=0.05, bevel=0.006)
    for side, at in ALLS:
        u0, u1 = on(s, side, at, -H, H); W = wallholes(side)
        # below the ring: brick piers and arches, black with soot
        clad(s, u0, u1, LOW, -0.35, "brick_dark", 3.0, 2.9, (), 0.004, 0.02, 0.002); band(s, u0, u1, LOW, LOW + 0.5, 0.07, "concrete_dark", 0.01)
        for i in range(8): x = u0 + 2.6 + i * (u1 - u0 - 5.2) / 7; ring(s, x - 1.0, x + 1.0, LOW + 0.9, -1.1, 0.16, 0, 0.1, "brick", 0.01); s.box(x - 0.84, x + 0.84, LOW + 1.06, -1.26, -0.004, 0.024, "void", 0); [s.box(x - 0.8 + k * 0.2, x - 0.76 + k * 0.2, LOW + 1.06, -1.26, 0.03, 0.06, "iron", 0.003) for k in range(9)]
        # deck level: brick to the height of the windows, a steel band with lamps, then sheeting
        clad(s, u0, u1, 0, 3.5, "brick", 3.0, 3.5, W, 0.0, 0.02, 0.0); band(s, u0, u1, 0, 0.3, 0.05, "plate", 0.008, W); band(s, u0, u1, 3.5, 4.35, 0.07, "plate", 0.01); [rivets(s, u0, u1, y, 0.07, 70, 0.02) for y in (3.58, 4.27)]
        clad(s, u0, u1, 4.35, ROOF, "corr", 3.0, 3.2, (), 0.01, 0.03, 0.004, wear=0.6)
        for y in (7.4, 10.6, 13.8, 17.0): band(s, u0, u1, y, y + 0.22, 0.14, "paint_ox", 0.01, wear=0.8)
        # tall lights up under the roof, half of them blind with soot
        for i in range(7):
            x = u0 + (u1 - u0) * (i + 0.5) / 7; ring(s, x - 1.7, x + 1.7, 14.15, 16.85, 0.14, 0.03, 0.16, "plate", 0.01); lit = s.r.random() < 0.55
            for a in range(4):
                for b in range(3): s.box(x - 1.54 + a * 0.79, x - 0.79 + a * 0.79, 14.32 + b * 0.82, 15.1 + b * 0.82, 0.05, 0.07, "win_soot" if lit and s.r.random() < 0.8 else "win_dark", 0.004)
        # openings
        portalframe(s, -2, 2, 0, 3.2, "plate", "paint_ochre", 0.34, 0.12); [s.box(q * 2.17 - 0.17, q * 2.17 + 0.17, 0, 1.1, 0.1, 0.16, "hazard", 0.01) for q in (-1, 1)]
        for a, b in B.WIN: B.window(s, side, at, a, b, "plate", "iron")
        u0, u1 = on(s, side, at, -H, H)
        for h in W[3:]: portalframe(s, h[0] + 0.01, h[1] - 0.01, 0, 2.5, "plate", "paint_ochre", 0.22, 0.09)
        # services: steam main and its lagging, cable trays
        for y, r, m, z in ((4.95, 0.17, "pipe", 0.34), (5.4, 0.09, "copper", 0.28), (12.2, 0.24, "rusty", 0.42), (9.4, 0.13, "pipe", 0.34)):
            s.cyl((u0 + 0.3, y, z), (u1 - 0.3, y, z), r, m, 18); [flange(s, (u0 + 2 + i * 4.2, y, z), (1, 0, 0), r, "iron", 8) for i in range(int((u1 - u0 - 3) / 4.2) + 1)]
        for i in range(21): x = u0 + 1 + i * 2; s.box(x - 0.03, x + 0.03, 4.7, 5.7, 0.06, 0.1, "iron", 0.003); s.box(x - 0.03, x + 0.03, 4.7, 4.76, 0.06, 0.4, "iron", 0.003)
        s.box(u0, u1, 5.95, 5.99, 0.05, 0.5, "iron", 0.004); s.box(u0, u1, 5.95, 6.07, 0.48, 0.5, "iron", 0.003); [s.cyl((u0, 6.02 + (k % 2) * 0.03, 0.12 + k * 0.07), (u1, 6.02 + (k % 2) * 0.03, 0.12 + k * 0.07), 0.025, ("rubber", "plastic", "rubber", "pipe")[k % 4], 8) for k in range(5)]
    off(s)
    # roof: trusses, sheeting, a raised vent
    panels(s, -H, H, -H, H, ROOF, "corr", 3.0, [(-3.4, 3.4, -3.4, 3.4)], 0.05, 0.01)
    for k in range(-3, 4):
        x = k * 6.0
        for z0, z1 in ((-H, H),) if abs(x) > 3.4 else ((-H, -3.4), (3.4, H)):
            beam(s, (x, 19.7, z0), (x, 19.7, z1), 0.3, 0.24); beam(s, (x, 18.0, z0), (x, 18.0, z1), 0.24, 0.2); n = round((z1 - z0) / 2.1)
            for i in range(n): a, b = z0 + (z1 - z0) * i / n, z0 + (z1 - z0) * (i + 1) / n; brace(s, (x, 18.1 if i % 2 else 19.6, a), (x, 19.6 if i % 2 else 18.1, b), 0.045)
    for z in (-18, -12, -6, 6, 12, 18): beam(s, (-H, 19.75, z), (H, 19.75, z), 0.22, 0.16)
    # columns where the solids are
    for a in (-1, 1):
        for b in (-1, 1):
            column(s, a * (H - 0.35), b * (H - 0.35), LOW, ROOF - 0.3, 0.68)
            for x, z in ((a * (H - 0.25), b * 16.35), (a * 16.35, b * (H - 0.25))): column(s, x, z, LOW, ROOF - 0.3, 0.5)
            for x, z in ((a * 10.2, b * (H - 0.25)), (a * (H - 0.25), b * 10.2)): column(s, x, z, LOW, -0.32, 0.5)
            column(s, a * (P + 0.2), b * (P + 0.2), LOW, -0.32, 0.56); [column(s, x, z, LOW, -0.32, 0.38) for x, z in ((a * (P + 0.25), b * 5), (a * 5, b * (P + 0.25)))]
def decks(s):
    s.node("decks"); wide = [(16.2, 19.8)]
    runs = [(-H, H, P, H), (-H, H, -H, -P), (P, H, -P, P), (-H, -P, -P, P)]; plates = [(-2.0, 2.0, P, H), (-2.0, 2.0, -H, -P), (P, H, -2.0, 2.0), (-H, -P, -2.0, 2.0)] + [(min(a * 15.9, a * H), max(a * 15.9, a * H), min(b * 18.6, b * H), max(b * 18.6, b * H)) for a in (-1, 1) for b in (-1, 1)]
    for q in runs: deck(s, *q, plate=plates)
    deck(s, -Q, Q, -Q, -VAT, plate=[(-2, 2, -Q, -VAT)]); deck(s, -Q, Q, VAT, Q, plate=[(-2, 2, VAT, Q)]); deck(s, VAT, Q, -VAT, VAT, plate=[(VAT, Q, -2, 2)]); deck(s, -Q, -VAT, -VAT, VAT, plate=[(-Q, -VAT, -2, 2)])
    for q in (-1, 1):
        a, b = min(q * Q, q * P), max(q * Q, q * P); deck(s, -1.5, 1.5, a, b); deck(s, a, b, -1.5, 1.5)
        for w in (-1, 1): beam(s, (w * 1.42, -0.2, a), (w * 1.42, -0.2, b), 0.34, 0.16); beam(s, (a, -0.2, w * 1.42), (b, -0.2, w * 1.42), 0.34, 0.16)
    for q in ((-Q, Q, -Q, -VAT), (-Q, Q, VAT, Q), (VAT, Q, -VAT, VAT), (-Q, -VAT, -VAT, VAT)): deck(s, *q, TOP, t=0.24)
    deck(s, Q, 10, 7.2, 9.95, plate=[(Q, 10, 7.2, 9.95)]); deck(s, 7.2, Q, Q, 9.95); deck(s, 0.3, UPEND, Q, 9.95, TOP, t=0.24)
    # edge girders
    for y, e in ((-0.2, P), (TOP - 0.12, Q - 0.06), (-0.2, Q - 0.06)):
        for q in (-1, 1): beam(s, (-e, y, q * e), (e, y, q * e), 0.36 if y < 0 else 0.26, 0.16, "paint_ochre"); beam(s, (q * e, y, -e), (q * e, y, e), 0.36 if y < 0 else 0.26, 0.16, "paint_ochre")
    # what holds the hearth platform and the charging deck: raking struts down to the furnace's base, hangers to its shell
    for k in range(8):
        a = math.tau * (k + 0.5) / 8; c, d = math.cos(a), math.sin(a); r = Q / max(abs(c), abs(d)) - 0.3; brace(s, (c * r, -0.35, d * r), (c * 5.45, -3.4, d * 5.45), 0.1, "paint_ox"); brace(s, (c * r, TOP - 0.25, d * r), (c * 5.1, 3.0, d * 5.1), 0.07, "paint_ox")
    # handrails
    def R(side, at, a, b, y=0): u0, u1 = on(s, side, at, a, b); hrail(s, u0, u1, y); off(s)
    for a, b in ((-P, -1.5), (1.5, 13.2), (14.8, P)): R("f", P, a, b); R("b", -P, -b, -a)
    for a, b in ((-P, -1.5), (1.5, P)): R("l", P, a, b); R("r", -P, a, b)
    for q in (-1, 1):
        a, b = min(q * Q, q * P), max(q * Q, q * P)
        for sd, at in (("l", 1.42), ("r", -1.42)): R(sd, at, a, b)
        for sd, at in (("f", 1.42), ("b", -1.42)): R(sd, at, a, b)
    R("b", Q, 1.5, 7.2); R("b", Q, -Q, -1.5); R("r", Q, 1.5, 7.2); R("r", Q, -Q, -1.5)
    for a, b in ((1.5, Q), (-Q, -1.5)): R("f", -Q, a, b); R("l", -Q, a, b)
    R("b", Q, -Q, 0.3, TOP); R("b", Q, UPEND, Q, TOP); R("f", -Q, -Q, Q, TOP); R("l", -Q, -Q, Q, TOP); R("r", Q, -Q, Q, TOP)
    R("f", 7.2, Q, 10); R("r", 10, 7.2, 9.95); R("f", 9.95, Q, 10); R("f", 9.95, 0.3, UPEND, TOP); R("l", 0.22, Q, 9.95, TOP)
    flight(s, 14.0, P, 0, -1, 0, LOW, STEPS, 1.64); flight(s, -14.0, -P, 0, 1, 0, LOW, STEPS, 1.64); flight(s, Q, 9.3, -1, 0, 0, TOP, STEPS, 1.34)

def furnace(s):
    s.node("furnace"); lower = [(0, 5.35), (0.5, 5.35), (0.55, 5.2), (5.4, 5.2), (5.5, 5.3)]
    s.lathe((0, LOW, 0), (0, 1, 0), lower, "brick_dark", 48); hoop(s, LOW + 0.6, 5.2, 0.3); hoop(s, LOW + 2.4, 5.2, 0.3); hoop(s, LOW + 4.2, 5.2, 0.3)
    s.lathe((0, -0.5, 0), (0, 1, 0), [(0, 5.2), (0.3, 5.2), (0.5, 4.95), (4.6, 4.95), (4.8, 5.1), (5.9, 5.1), (6.1, 4.95), (9.0, 4.75), (12.0, 3.9), (14.1, 3.2), (14.2, 3.3)], "plate", 56)
    for y, r in ((0.15, 4.95), (2.05, 4.95), (3.5, 4.95), (5.55, 4.97), (7.5, 4.85), (9.3, 4.6), (11.0, 4.0), (12.7, 3.5)): hoop(s, y, r, 0.2, "paint_ox" if y in (3.5, 9.3) else "plate", 0.06, 56, 44)
    # seams up the shell
    for k in range(12):
        a = math.tau * (k + 0.25) / 12; w = (math.cos(a), 0, math.sin(a)); s.at = facing((w[0] * 4.95, 0, w[2] * 4.95), w); s.box(-0.09, 0.09, 0.4, 3.45, -0.02, 0.035, "plate", 0.006); [rivets(s, x - 0.02, x + 0.02, 0.6 + i * 0.28, 0.034, 1, 0.016) for i in range(10) for x in (-0.05, 0.05)]
    off(s)
    # the blast main: a fat ring of lagged pipe, with a nozzle bent down into the shell every thirty degrees
    s.tube([(5.75 * math.cos(t), 4.35, 5.75 * math.sin(t)) for t in [math.tau * i / 64 for i in range(65)]], 0.36, "pipe", 18, 0)
    for k in range(12):
        a = math.tau * (k + 0.75) / 12; c, d = math.cos(a), math.sin(a); s.tube([(c * 5.75, 4.1, d * 5.75), (c * 5.75, 3.0, d * 5.75), (c * 5.5, 2.55, d * 5.5), (c * 4.9, 2.45, d * 4.9)], 0.11, "iron", 14, 0.2); s.lathe((c * 5.75, 3.6, d * 5.75), (0, 1, 0), [(0, 0.12), (0.01, 0.17), (0.07, 0.17), (0.08, 0.12)], "steel", 14)
        s.lathe((c * 5.25, 2.62, d * 5.25), (c, 0, d), [(0, 0.05), (0.2, 0.06), (0.22, 0.04)], "glow_molten", 12)
    s.tube([(5.75, 4.5, 0), (7.4, 4.5, 0)], 0.3, "pipe", 18, 0.5)
    # working doors at the hearth: four arches with the fire behind
    for k in range(4):
        a = math.tau * (k + 0.5) / 4; w = (math.cos(a), 0, math.sin(a)); s.at = facing((w[0] * 4.93, 0, w[2] * 4.93), w)
        arch = [(-0.62, 0.55), (0.62, 0.55), (0.62, 1.35)] + [(0.62 * math.cos(t), 1.35 + 0.4 * math.sin(t)) for t in [math.pi * i / 10 for i in range(1, 10)]] + [(-0.62, 1.35)]
        s.prism([(x * 1.34, (y - 1.1) * 1.24 + 1.1) for x, y in arch], -0.1, 0.16, "brick", 0.02); s.prism(arch, 0.1, 0.175, "glow_molten", 0); s.box(-0.95, 0.95, 0.28, 0.38, 0, 0.42, "plate", 0.01)
        s.box(-0.6, 0.6, 1.0, 1.95, 0.22, 0.3, "plate", 0.02); [s.box(-0.5 + i * 0.36, -0.22 + i * 0.36, 1.1, 1.85, 0.3, 0.33, "iron", 0.008) for i in range(3)]; [s.cyl((q, 1.9, 0.3), (q, 3.3, 0.3), 0.014, "steel", 8) for q in (-0.5, 0.5)]; [s.box(q - 0.06, q + 0.06, 0.4, 2.4, 0.16, 0.28, "iron", 0.008) for q in (-0.72, 0.72)]
    # charging doors on the deck above
    for k in range(4):
        a = math.tau * k / 4; w = (math.cos(a), 0, math.sin(a)); s.at = facing((w[0] * 4.88, TOP, w[2] * 4.88), w); ring(s, -1.0, 1.0, 0.45, 2.0, 0.2, -0.1, 0.3, "plate", 0.02); s.box(-0.8, 0.8, 0.65, 1.8, 0.05, 0.1, "glow_molten", 0); [s.box(-0.72 + i * 0.36, -0.66 + i * 0.36, 0.65, 1.8, 0.12, 0.18, "iron", 0.006) for i in range(5)]; s.prism([(-1.1, 0.0), (1.1, 0.0), (0.9, 0.5), (-0.9, 0.5)], 0.0, 0.45, "plate", 0.02)
    off(s)
    # the hood and the flue
    s.lathe((0, 13.6, 0), (0, 1, 0), [(0, 3.35), (0.5, 3.35), (0.6, 3.1), (2.2, 2.3), (6.4, 2.3)], "rusty", 44); hoop(s, 15.8, 2.3, 0.3, "paint_ox", 0.08, 44, 30); hoop(s, 18.2, 2.3, 0.3, "paint_ox", 0.08, 44, 30)
    for k in range(8): a = math.tau * k / 8; brace(s, (2.4 * math.cos(a), 16.2, 2.4 * math.sin(a)), (6.0 * math.cos(a), 18.0, 6.0 * math.sin(a)), 0.06)
    for k in (1, 3, 5, 7): a = math.tau * k / 8; c, d = math.cos(a), math.sin(a); s.tube([(c * 2.2, 17.2, d * 2.2), (c * 7, 17.2, d * 7), (c * 13, 15.4, d * 13), (c * 19.4, 15.4, d * 19.4)], 0.42, "rusty", 18, 1.2)
    # the round rail the ladles run on
    s.tube([(11.5 * math.cos(t), 13.0, 11.5 * math.sin(t)) for t in [math.tau * i / 72 for i in range(73)]], 0.09, "steel", 10, 0); s.tube([(11.5 * math.cos(t), 13.25, 11.5 * math.sin(t)) for t in [math.tau * i / 72 for i in range(73)]], 0.12, "paint_ochre", 8, 0)
    for k in range(16): a = math.tau * (k + 0.5) / 16; c, d = math.cos(a), math.sin(a); s.cyl((c * 11.5, 13.3, d * 11.5), (c * 11.5, 18.0, d * 11.5), 0.035, "iron", 8)

def casting(s):
    s.node("casting"); y = LOW
    # the spout, its runner on trestles, the stream
    s.at = frame((0, 0, 0), (1, 0, 0), (0, 0, 1)); s.prism([(-0.5, y + 0.9), (0.5, y + 0.9), (0.5, y + 1.5), (0.34, y + 1.5), (0.26, y + 1.12), (-0.26, y + 1.12), (-0.34, y + 1.5), (-0.5, y + 1.5)], 5.2, 11.3, "brick_dark", 0.02); s.box(-0.3, 0.3, y + 1.1, y + 1.27, 5.0, 11.25, "molten", 0); s.box(-0.24, 0.24, y + 0.75, y + 1.27, 11.24, 11.42, "molten", 0)
    for z in (6.4, 8.4, 10.4): s.box(-0.5, 0.5, y, y + 0.9, z - 0.12, z + 0.12, "plate", 0.01)
    s.prism([(-0.75, y + 0.95), (0.75, y + 0.95), (0.75, y + 2.0), (0.4, y + 2.35), (-0.4, y + 2.35), (-0.75, y + 2.0)], 5.0, 5.36, "brick", 0.03); s.prism([(-0.36, y + 1.2), (0.36, y + 1.2), (0.36, y + 1.6), (0.2, y + 1.85), (-0.2, y + 1.85), (-0.36, y + 1.6)], 5.3, 5.375, "glow_molten", 0); off(s)
    # the moulding line: frame, sprockets; the moulds themselves are their own part and move
    x0, x1 = -12.5, 10.5
    for z in (11.0, 12.68): s.box(x0, x1, y + 0.45, y + 0.72, z, z + 0.12, "paint_ochre", 0.01)
    for i in range(11): x = x0 + 0.3 + i * 2.24; [s.box(x - 0.07, x + 0.07, y, y + 0.5, z - 0.07, z + 0.07, "paint_ox", 0.008) for z in (11.1, 12.7)]; s.cyl((x, y + 0.4, 11.1), (x, y + 0.4, 12.7), 0.05, "steel", 12)
    for x in (x0 + 0.3, x1 - 0.3): s.lathe((x, y + 0.5, 11.16), (0, 0, 1), [(0, 0.4), (0.05, 0.44), (1.43, 0.44), (1.48, 0.4)], "iron", 12)
    s.box(x0 - 0.02, x0 + 0.7, y, y + 0.62, 10.86, 11.0, "plate", 0.01); s.prism([(x0 - 0.9, y), (x0, y), (x0, y + 0.5), (x0 - 0.5, y + 0.2)], 11.1, 12.7, "plate", 0.01)
    # the slag trench
    s.box(-6, 6, y - 0.1, y + 0.12, -12.4, -10.4, "molten_crust", 0); ring_(s, -6.2, 6.2, -12.6, -10.2, 0.2, y, y + 0.5, "brick_dark", 0.02); [s.box(x - 0.05, x + 0.05, y + 0.44, y + 0.52, -12.6, -10.2, "iron", 0.004) for x in [-5.6 + i * 0.8 for i in range(15)]]
    s.lathe((0, y + 1.4, -5.1), (0, -0.16, -1), [(0, 0.4), (5.4, 0.34), (5.45, 0.28)], "brick_dark", 16)
    for q in (6.6, 8.6): s.box(-0.3, 0.3, y, y + (0.75 if q < 7 else 0.45), -q - 0.1, -q + 0.1, "plate", 0.01)
    # ingots, stacked crosswise; the newest still hot at the heart
    for (a, b, h, c, d) in ((17, 19.8, 1.5, 2, 6.4), (17, 19.8, 0.9, 7.4, 9.4), (17, 19.8, 1.2, -9.4, -5), (5.6, 8.8, 1.2, 17.4, 19.8), (-9.4, -5.4, 1.5, 17.4, 19.8)):
        for j in range(round(h / 0.3)):
            lx = j % 2 == 0; n = round(((d - c) if lx else (b - a)) / 0.5); k = ((d - c) if lx else (b - a)) / n; m = 2 if (b - a if lx else d - c) > 2.5 else 1
            for i in range(n):
                for q in range(m):
                    L = ((b - a) if lx else (d - c)) / m; u0, u1 = (a if lx else c) + q * L + 0.04, (a if lx else c) + (q + 1) * L - 0.04; v0, v1 = (c if lx else a) + i * k + 0.03, (c if lx else a) + (i + 1) * k - 0.03; y0 = y + j * 0.3
                    prof = [(v0, y0), (v1, y0), (v1 - 0.06, y0 + 0.28), (v0 + 0.06, y0 + 0.28)]; mat = "iron" if s.r.random() < 0.7 else "steel"
                    if lx: s.bar(prof, u0, u1, mat, 0.012)
                    else: s.at = frame((0, 0, 0), (0, 0, -1), (1, 0, 0)); s.bar(prof, -u1, -u0, mat, 0.012); off(s)
    # blowers: scroll, motor, a duct up through the deck
    for z in (-7.4, -3.2, 3.2):
        s.box(-20.2, -17.4, y, y + 0.22, z - 1.1, z + 1.1, "concrete_dark", 0.02); s.lathe((-19.0, y + 1.15, z - 0.35), (0, 0, 1), [(0, 0.5), (0.02, 0.86), (0.68, 0.86), (0.7, 0.5)], "paint_olive", 32); s.lathe((-19.0, y + 1.15, z + 0.34), (0, 0, 1), [(0, 0.42), (0.02, 0.46), (0.12, 0.46), (0.14, 0.3)], "iron", 28); s.lathe((-19.0, y + 1.15, z - 0.4), (0, 0, -1), [(0, 0.12), (0.25, 0.12)], "steel", 14)
        s.lathe((-19.0, y + 1.15, z - 0.62), (0, 0, -1), [(0, 0.3), (0.02, 0.34), (0.42, 0.34), (0.44, 0.26)], "paint_ox", 24); s.box(-19.3, -18.7, y + 0.22, y + 0.9, z - 1.05, z - 0.62, "iron", 0.01); s.box(-19.75, -18.3, y + 1.15, y + 1.9, z - 0.33, z + 0.33, "paint_olive", 0.02)
        s.tube([(-18.0, y + 1.5, z), (-17.55, y + 1.5, z), (-17.55, y + 1.75, z)], 0.2, "pipe", 14, 0.2); s.tube([(-19.0, y + 1.85, z), (-19.0, y + 4.9, z), (-16.6, y + 4.9, z), (-8, y + 4.9, z * 0.4), (-5.2, y + 4.9, z * 0.3)], 0.26, "rusty", 16, 0.5); s.lathe((-19, y + 2.6, z), (0, 1, 0), [(0, 0.27), (0.02, 0.36), (0.1, 0.36), (0.12, 0.27)], "iron", 20)
    # the pulpit: the caster's cabin
    x0, x1, z0, z1 = 10.4, 12.4, -5, -1.5; s.box(x0, x1, y, y + 1.0, z0, z1, "paint_ochre", 0.02); s.box(x0 - 0.02, x1 + 0.02, y + 2.05, y + 2.3, z0 - 0.02, z1 + 0.02, "plate", 0.02); s.box(x0 + 0.06, x1 - 0.06, y + 1.0, y + 2.05, z0 + 0.06, z1 - 0.06, "glass_smoke", 0); [s.box(x - 0.05, x + 0.05, y + 1.0, y + 2.05, z - 0.05, z + 0.05, "plate", 0.006) for x in (x0 + 0.05, x1 - 0.05) for z in (z0 + 0.05, (z0 + z1) / 2, z1 - 0.05)]; s.box(x0 + 0.3, x1 - 0.3, y + 1.0, y + 1.12, z0 + 0.3, z1 - 0.3, "iron", 0.01); [s.box(x0 + 0.5, x0 + 0.54, y + 1.2, y + 1.6, z0 + 0.5 + i * 0.9, z0 + 1.2 + i * 0.9, "glow_amber", 0) for i in range(3)]; s.box(x0 + 0.4, x1 - 0.4, y + 2.0, y + 2.05, z0 + 1, z1 - 1, "glow_lamp", 0)
    s.node("body")
def lamps(s):
    """Caged lamps under the steel band, and big shades hung from the trusses."""
    for side, at in ALLS:
        u0, u1 = on(s, side, at, -H, H)
        for x in ((-14.2, -9.6, 9.6, 14.2) if side in "lr" else (-19.4, -14.2, -9.6, 9.6, 14.2, 19.4)): s.box(x - 0.09, x + 0.09, 3.78, 3.98, 0.07, 0.16, "iron", 0.01); s.lathe((x, 3.86, 0.16), (0, -0.5, 1), [(0, 0.07), (0.02, 0.075), (0.16, 0.06), (0.2, 0.02)], "glow_lamp", 14); [s.tube([(x + 0.085 * math.cos(t), 3.86 + 0.085 * math.sin(t), 0.15), (x + 0.08 * math.cos(t), 3.8 + 0.08 * math.sin(t), 0.33), (x, 3.75, 0.39)], 0.006, "iron", 6, 0.04) for t in [math.tau * i / 5 for i in range(5)]]; s.lathe((x, 3.92, 0.1), (0, 0.15, 1), [(0, 0.1), (0.03, 0.12), (0.18, 0.2), (0.19, 0.195)], "paint_ox", 18)
    off(s)
    for a in (-1, 1):
        for b in (-1, 1):
            for x, z in ((a * 12, b * 12), (a * 18, b * 6), (a * 6, b * 18)): s.cyl((x, 14.4, z), (x, 18.0, z), 0.018, "iron", 8); s.lathe((x, 14.5, z), (0, -1, 0), [(0, 0.08), (0.1, 0.12), (0.2, 0.2), (0.5, 0.52), (0.52, 0.5)], "paint_ox", 28); s.lathe((x, 14.06, z), (0, -1, 0), [(0, 0.3), (0.03, 0.34), (0.05, 0.28)], "glow_lamp", 20)
def kiosk(s, x0, x1, side, col, top):
    """A counter built like a switch house: riveted plate, a shutter box, a worn steel shelf."""
    at = H if side == "b" else -H; u0, u1 = on(s, side, at, x0, x1); s.box(u0, u1, 0, 0.14, 0, 0.86, "iron", 0.008); s.box(u0 + 0.02, u1 - 0.02, 0.14, 0.98, 0, 0.84, col, 0.015); s.box(u0 - 0.03, u1 + 0.03, 0.98, 1.04, 0, 0.9, "steel", 0.01); s.box(u0, u1, 1.04, 2.5, 0, 0.16, "plate", 0.006)
    s.box(u0 - 0.04, u1 + 0.04, 2.42, 2.8, 0, 0.9, "plate", 0.02); s.lathe((u0 - 0.04, 2.6, 0.62), (1, 0, 0), [(0, 0.2), (0.01, 0.22), (u1 - u0 + 0.07, 0.22), (u1 - u0 + 0.08, 0.2)], col, 18)
    for x in (u0 + 0.05, u1 - 0.05): s.box(x - 0.05, x + 0.05, 1.04, 2.42, 0.7, 0.84, "plate", 0.008)
    for y in (0.22, 0.9): rivets(s, u0 + 0.1, u1 - 0.1, y, 0.84, 18)
    for i in range(3): a = u0 + 0.14 + i * (u1 - u0 - 0.28) / 3; s.plate(a + 0.03, a + (u1 - u0 - 0.28) / 3 - 0.03, 0.3, 0.82, 0.835, 0.85, top, 0.03, 0.004)
    s.box(u0 + 0.3, u1 - 0.3, 2.4, 2.425, 0.3, 0.62, "glow_panel", 0); off(s)
def seats(s):
    for a in (-1, 1):
        for b in (-1, 1):
            for sd in ("x", "z"):
                def one(): s.box(-1.1, 1.1, 0.38, 0.46, 0, 0.7, "planks", 0.008); [s.box(q - 0.04, q + 0.04, 0, 0.38, 0.06, 0.64, "iron", 0.006) for q in (-0.9, 0.9)]; s.box(-1.1, 1.1, 0.3, 0.38, 0.28, 0.42, "iron", 0.006)
                s.at = frame((a * 11.2, 0, b * H), (-b, 0, 0), (0, 0, -b)) if sd == "x" else frame((a * H, 0, b * 11.2), (0, 0, a), (-a, 0, 0)); one()
    off(s)
def hall():
    s = new("smelt_hall", 51, 1.6, 2.2); shell(s); lamps(s); decks(s); furnace(s); casting(s)
    kiosk(s, 16.8, 20.2, "b", "paint_ochre", "plate"); kiosk(s, -20.2, -16.8, "b", "paint_olive", "plate"); kiosk(s, 16.8, 20.2, "f", "yard_red", "yard_red"); kiosk(s, -20.2, -16.8, "f", "paint_blue", "plate"); seats(s); return s
def chain():
    """One pitch of the moulding line repeated; the client slides it along and wraps."""
    s = new("smelt_chain", 52, 0.8, 0.8); n = 24; p = 0.92
    for i in range(n):
        x = -12.0 + i * p; hot = max(0.0, 1 - abs(x - 0.0) / 8.0) if x < 0.5 else 0; mat = "molten" if -1.2 < x < 0.5 else "glow_ingot2" if hot > 0.6 else "glow_ingot1" if hot > 0.25 else "glow_ingot0" if hot > 0 else None
        ring_(s, x + 0.03, x + p - 0.05, 11.18, 12.62, 0.07, LOW + 0.64, LOW + 0.94, "rusty", 0.012); s.box(x + 0.03, x + p - 0.05, LOW + 0.6, LOW + 0.68, 11.18, 12.62, "iron", 0.006)
        if mat: s.box(x + 0.09, x + p - 0.11, LOW + 0.68, LOW + 0.88, 11.24, 12.56, mat, 0.01)
        else: s.box(x + 0.09, x + p - 0.11, LOW + 0.64, LOW + 0.7, 11.24, 12.56, "void", 0)
    return s
def ladle():
    """Hangs from the round rail. Origin at the rail."""
    s = new("smelt_ladle", 53, 0.6, 0.8)
    for q in (-0.5, 0.5): s.box(q - 0.12, q + 0.12, -0.3, 0.14, -0.14, 0.14, "paint_ochre", 0.02); s.lathe((q, 0.0, -0.12), (0, 0, 1), [(0, 0.1), (0.04, 0.12), (0.2, 0.12), (0.24, 0.1)], "steel", 18)
    s.box(-0.8, 0.8, -0.62, -0.3, -0.3, 0.3, "paint_ochre", 0.03); s.box(-0.5, 0.5, -0.9, -0.62, -0.22, 0.22, "iron", 0.02); [s.cyl((x, -0.9, 0), (x, -2.1, 0), 0.02, "steel", 8) for x in (-0.2, 0.2)]; s.box(-1.15, 1.15, -2.3, -2.08, -0.1, 0.1, "plate", 0.02)
    for q in (-1.1, 1.1): s.box(q - 0.05, q + 0.05, -3.2, -2.1, -0.09, 0.09, "plate", 0.01); s.lathe((q * 1.06, -3.2, 0), (-1 if q > 0 else 1, 0, 0), [(0, 0.13), (0.2, 0.13)], "steel", 18)
    s.lathe((0, -4.5, 0), (0, 1, 0), [(0, 0.5), (0.06, 0.7), (0.2, 0.78), (1.7, 0.95), (1.75, 0.98), (1.8, 0.98), (1.82, 0.9), (1.72, 0.84)], "rusty", 32); [s.lathe((0, -4.5 + y, 0), (0, 1, 0), [(0, r), (0.01, r + 0.04), (0.12, r + 0.04), (0.13, r)], "iron", 32) for y, r in ((0.4, 0.8), (1.2, 0.89))]; s.lathe((0, -2.82, 0), (0, 1, 0), [(0, 0.85), (0.01, 0.85)], "molten", 28); s.prism([(-0.2, -2.9), (0.2, -2.9), (0.26, -2.68), (-0.26, -2.68)], 0.9, 1.12, "rusty", 0.02); return s

# ---------------------------------------------------------------- the rooms off it
def room(s, x0, x1, z0, z1, h, door, base, wall, top, split=1.3, floor="tile_floor", fsize=0.6, cap=None, wainw=1.2, upw=2.4):
    """Four walls in two finishes, floor and ceiling. door is (side, a, b)."""
    slabs(s, x0, x1, z0, z1, floor, fsize if fsize > 1 else 1.2)
    for side, at, a, b in (("f", z0, x0, x1), ("b", z1, x0, x1), ("l", x0, z0, z1), ("r", x1, z0, z1)):
        u0, u1 = on(s, side, at, a, b); D = [(min(along(side, door[1]), along(side, door[2])) - 0.01, max(along(side, door[1]), along(side, door[2])) + 0.01, 0, 2.51)] if side == door[0] else []
        band(s, u0, u1, 0, 0.16, 0.03, "plate", 0.005, D); clad(s, u0, u1, 0.16, split, base, wainw, split, D, 0.003); band(s, u0, u1, split, split + 0.06, 0.035, cap or "iron", 0.005, D); clad(s, u0, u1, split + 0.06, h, wall, upw, h, D, 0.004, 0.016)
        if D: portalframe(s, D[0][0] + 0.01, D[0][1] - 0.01, 0, 2.5, "plate", "paint_ochre", 0.18, 0.06)
    off(s); panels(s, x0, x1, z0, z1, h, top, 2.4, (), 0.02, 0.006)
def tube_lamp(s, x0, x1, y, z, hang=0.3):
    s.box(x0, x1, y, y + 0.07, z - 0.09, z + 0.09, "paint_cream", 0.01); s.cyl((x0 + 0.05, y - 0.03, z), (x1 - 0.05, y - 0.03, z), 0.022, "glow_panel", 10); [s.cyl((x, y + 0.07, z), (x, y + hang, z), 0.008, "iron", 6) for x in (x0 + 0.2, x1 - 0.2)]
def canteen():
    s = new("smelt_canteen", 54, 0.9, 1.0); x0, x1, z0, z1 = 21.4, 35.4, 16.8, 26.8; room(s, x0, x1, z0, z1, 3.4, ("l", 17.4, 19.4), "tile_green", "paint_cream2", "paint_cream2", 1.45, "tile_floor", cap="paint_ox")
    for z in (19.6, 22.6): beam(s, (x0, 3.22, z), (x1, 3.22, z), 0.26, 0.16, "paint_ox")
    for x in (24.6, 28.4, 32.2):   # long tables with benches bolted on
        s.box(x - 0.42, x + 0.42, 0.7, 0.76, 18.2, 21.8, "steel", 0.012); ring_(s, x - 0.43, x + 0.43, 18.19, 21.81, 0.03, 0.69, 0.765, "iron")
        for z in (18.7, 21.3): s.box(x - 0.06, x + 0.06, 0, 0.7, z - 0.06, z + 0.06, "paint_ox", 0.008); s.box(x - 0.86, x + 0.86, 0.3, 0.37, z - 0.035, z + 0.035, "paint_ox", 0.006); [s.box(x + q * 0.78 - 0.04, x + q * 0.78 + 0.04, 0, 0.41, z - 0.04, z + 0.04, "paint_ox", 0.006) for q in (-1, 1)]
        for q in (-1, 1): s.box(x + q * 0.78 - 0.16, x + q * 0.78 + 0.16, 0.41, 0.45, 18.2, 21.8, "planks", 0.008)
        for i in range(5):
            z = 18.5 + i * 0.75; q = (-1) ** i * 0.2
            if s.r.random() < 0.6: s.lathe((x + q, 0.76, z), (0, 1, 0), [(0, 0.036), (0.004, 0.04), (0.085, 0.042), (0.085, 0.036), (0.01, 0.03)], s.r.choice(("paint_white", "steel", "red")), 16)
            elif s.r.random() < 0.6: s.lathe((x + q, 0.76, z), (0, 1, 0), [(0, 0.07), (0.006, 0.08), (0.016, 0.12), (0.018, 0.118)], "paint_white", 24); s.lathe((x + q, 0.772, z), (0, 1, 0), [(0, 0.08), (0.014, 0.05), (0.018, 0.01)], "soil", 14)
        s.lathe((x, 0.76, 20.0), (0, 1, 0), [(0, 0.03), (0.09, 0.03), (0.1, 0.02), (0.12, 0.012)], "red", 12); s.lathe((x + 0.07, 0.76, 20.04), (0, 1, 0), [(0, 0.03), (0.09, 0.03), (0.1, 0.02), (0.12, 0.012)], "paint_ochre", 12)
        tube_lamp(s, x - 0.05 - 0.9, x + 0.85, 2.7, 20.0, 0.6)
    # the counter: tiles, a steel top, hot wells under lamps, the hatch behind
    s.box(24, 33, 0, 0.12, 24.26, 24.9, "plate", 0.005); s.box(24.02, 32.98, 0.12, 0.98, 24.24, 24.88, "tile_green", 0.004); s.box(23.95, 33.05, 0.98, 1.06, 24.15, 24.93, "steel", 0.012); s.cyl((24, 0.85, 24.12), (33, 0.85, 24.12), 0.02, "steel", 12); [s.box(x - 0.02, x + 0.02, 0.84, 1.0, 24.12, 24.2, "steel", 0.003) for x in (24.2, 26.4, 28.6, 30.8, 32.8)]
    for i in range(4):
        x = 25.4 + i * 1.15; ring_(s, x - 0.48, x + 0.48, 24.3, 24.8, 0.03, 1.05, 1.08, "steel"); s.box(x - 0.45, x + 0.45, 1.05, 1.068, 24.33, 24.77, ("soil", "stew", "paint_cream2", "leaf_dark")[i], 0.004)
        if i % 2 == 0: s.lathe((x + 0.2, 1.06, 24.5), (0.4, 1, 0.1), [(0, 0.012), (0.34, 0.01)], "steel", 8)
    s.box(25.0, 29.4, 1.62, 1.68, 24.4, 24.7, "steel", 0.008); [s.cyl((x, 1.06, 24.55), (x, 1.62, 24.55), 0.016, "steel", 8) for x in (25.05, 27.2, 29.35)]; s.box(25.1, 29.3, 1.6, 1.622, 24.48, 24.62, "glow_heat", 0)
    s.lathe((31.6, 1.06, 24.5), (0, 1, 0), [(0, 0.17), (0.03, 0.19), (0.05, 0.17), (0.5, 0.17), (0.53, 0.19), (0.56, 0.15), (0.62, 0.05), (0.66, 0.05), (0.68, 0.01)], "steel", 32); s.tube([(31.6, 1.16, 24.34), (31.6, 1.16, 24.24), (31.6, 1.1, 24.24)], 0.014, "brass", 10, 0.02)
    s.box(23.6, 33.4, 0, 1.0, 26.32, 26.8, "steel", 0.01); s.box(23.6, 33.4, 1.0, 3.4, 26.5, 26.8, "tile_green", 0.004)
    for y in (1.5, 1.95): s.box(24.2, 32.8, y, y + 0.03, 26.2, 26.5, "steel", 0.005); [s.lathe((24.5 + i * 0.42, y + 0.03, 26.36), (0, 1, 0), [(0, 0.05), (0.01, 0.08), (0.12 + 0.06 * (i % 3), 0.09), (0.13 + 0.06 * (i % 3), 0.085)], s.r.choice(("steel", "paint_white", "iron", "copper")), 18) for i in range(20)]
    s.box(34.75, 35.4, 0, 2.0, 22.4, 23.8, "paint_ox", 0.03); s.box(34.73, 34.76, 0.9, 1.8, 22.5, 23.5, "glass_dark", 0.004); s.box(34.735, 34.75, 0.3, 0.6, 22.7, 23.3, "void", 0); [s.lathe((34.83, 0.96 + j * 0.28, 22.66 + i * 0.14), (0, 1, 0), [(0, 0.04), (0.14, 0.04), (0.16, 0.02)], ("bottle_amber", "paint_orange", "paint_blue", "red")[(i + j) % 4], 10) for i in range(6) for j in range(3)]
    s.box(34.72, 34.74, 0.88, 1.82, 22.46, 23.54, "glass_rail", 0); return s
def ward():
    s = new("smelt_ward", 55, 0.8, 0.9); x0, x1, z0, z1 = -31.4, -21.4, 16.8, 25.8; room(s, x0, x1, z0, z1, 3.2, ("r", 17.4, 19.4), "tile", "paint_cream2", "paint_white", 2.1, "tile_floor", cap="paint_teal")
    for x in (-25.2, -27.8):   # iron beds
        s.box(x - 0.48, x + 0.48, 0.42, 0.5, 23.7, 25.7, "iron", 0.01); s.soft(x - 0.45, x + 0.45, 0.5, 0.68, 23.7, 25.65, "mattress", 0.05); s.soft(x - 0.46, x + 0.46, 0.6, 0.76, 23.7, 25.0, "sheet", 0.05, 0.012, 8, 0.006); s.soft(x - 0.3, x + 0.3, 0.68, 0.8, 25.15, 25.6, "sheet", 0.05)
        for z in (23.66, 25.74):
            h = 1.15 if z > 25 else 0.85; s.tube([(x - 0.47, 0, z), (x - 0.47, h, z), (x + 0.47, h, z), (x + 0.47, 0, z)], 0.02, "paint_white", 12, 0.12); [s.cyl((x - 0.28 + i * 0.19, 0.46, z), (x - 0.28 + i * 0.19, h, z), 0.009, "paint_white", 8) for i in range(4)]
    s.tube([(-26.5, 2.75, 25.7), (-26.5, 2.75, 23.2), (-24.2, 2.75, 23.2), (-24.2, 2.75, 25.7)], 0.015, "steel", 8, 0.1)
    # the cold bath, with ice in it
    s.soft(-31.36, -30.24, 0.05, 0.62, 19.4, 22.0, "paint_white", 0.16); ring_(s, -31.38, -30.2, 19.38, 22.02, 0.09, 0.6, 0.74, "paint_white", 0.03); s.box(-31.3, -30.28, 0.6, 0.66, 19.48, 21.92, "glow_water", 0); [s.box(x, x + s.r.uniform(0.1, 0.2), 0.64, 0.7, z, z + s.r.uniform(0.1, 0.22), "ice", 0.02) for x, z in [(s.r.uniform(-31.25, -30.5), s.r.uniform(19.6, 21.7)) for _ in range(14)]]; s.tube([(-31.35, 0.9, 20.7), (-31.0, 0.98, 20.7), (-30.95, 0.8, 20.7)], 0.022, "steel", 12, 0.06)
    # medical bay: a couch under an arm
    s.box(-31.3, -29.1, 0, 0.55, 23.7, 24.9, "paint_white", 0.05); s.soft(-31.2, -29.2, 0.55, 0.72, 23.75, 24.85, "hide_teal", 0.05); s.box(-31.36, -31.2, 0.4, 1.9, 23.9, 24.7, "paint_white", 0.03); s.tube([(-31.2, 1.75, 24.3), (-30.4, 1.95, 24.3), (-30.1, 1.5, 24.3)], 0.035, "steel", 12, 0.12); s.lathe((-30.1, 1.5, 24.3), (0, -1, 0), [(0, 0.07), (0.05, 0.17), (0.09, 0.18), (0.1, 0.15)], "paint_white", 24); s.lathe((-30.1, 1.4, 24.3), (0, -1, 0), [(0, 0.14), (0.004, 0.14)], "glow_clinic", 20); s.box(-31.18, -31.16, 1.1, 1.6, 24.0, 24.6, "glow_med", 0)
    s.box(-30.6, -28.2, 0, 0.95, 17.1, 17.6, "paint_teal", 0.02); s.box(-30.65, -28.15, 0.95, 1.05, 17.0, 17.7, "tile", 0.01); s.box(-29.9, -29.3, 1.05, 1.45, 17.2, 17.26, "plastic", 0.01); s.box(-29.86, -29.34, 1.09, 1.41, 17.26, 17.265, "glow_med", 0)
    s.box(-24.1, -21.5, 0, 2.2, 25.36, 25.8, "paint_white", 0.015); s.box(-24.0, -21.6, 0.9, 2.1, 25.34, 25.36, "glass_frost", 0.004); [s.box(x - 0.015, x + 0.015, 0.1, 2.15, 25.335, 25.36, "steel", 0.003) for x in (-23.24, -22.36)]; [s.box(x - 0.02, x + 0.1, 0.45, 0.48, 25.31, 25.34, "steel", 0.003) for x in (-23.6, -22.8, -21.9)]
    s.lathe((-23.1, 0, 21.2), (0, 1, 0), [(0, 0.24), (0.03, 0.24), (0.05, 0.04), (1.7, 0.025)], "steel", 18); s.box(-23.25, -22.95, 1.35, 1.66, 21.12, 21.28, "glass_frost", 0.03)
    for z in (19, 22.4): tube_lamp(s, -28.2, -24.6, 2.9, z, 0.3)
    return s
def office():
    s = new("smelt_office", 56, 0.8, 0.9); x0, x1, z0, z1 = -31.4, -21.4, -25, -16.8; room(s, x0, x1, z0, z1, 3.0, ("r", -19.4, -17.4), "planks", "paint_olive2", "ceiling_dark", 1.2, "planks", cap="iron")
    # the cage: plate below, bars above, one window with a tray
    for z0_, z1_ in ((-25, -22), (-19.8, -16.8)):
        s.box(-27.2, -26.6, 0, 1.05, z0_, z1_, "paint_olive", 0.015); s.box(-27.25, -26.55, 1.05, 1.1, z0_, z1_, "iron", 0.006); n = round((z1_ - z0_) / 0.11); [s.cyl((-26.9, 1.1, z0_ + (z1_ - z0_) * (i + 0.5) / n), (-26.9, 2.8, z0_ + (z1_ - z0_) * (i + 0.5) / n), 0.011, "iron", 8) for i in range(n)]; s.box(-26.96, -26.84, 1.9, 1.95, z0_, z1_, "iron", 0.004)
    s.box(-27.2, -26.6, 2.8, 3.0, -25, -16.8, "paint_olive", 0.01); s.box(-27.4, -26.4, 0, 1.06, -22, -19.8, "paint_olive", 0.02); s.box(-27.5, -26.25, 1.06, 1.12, -22.05, -19.75, "planks", 0.01)
    for z in (-21.96, -19.84): s.box(-27.0, -26.8, 1.12, 2.6, z - 0.04, z + 0.04, "iron", 0.006)
    s.box(-27.0, -26.8, 2.4, 2.8, -22, -19.8, "paint_olive", 0.01); s.box(-26.92, -26.88, 1.3, 2.4, -21.9, -19.86, "glass_rail", 0); s.box(-27.05, -26.6, 1.12, 1.15, -21.2, -20.6, "steel", 0.004); s.lathe((-27.2, 1.12, -20.2), (0, 1, 0), [(0, 0.07), (0.015, 0.07), (0.03, 0.02), (0.3, 0.014)], "brass", 16); s.lathe((-27.32, 1.44, -20.2), (1, 0, 0), [(0, 0.04), (0.01, 0.055), (0.22, 0.055), (0.23, 0.04)], "lamp_green", 18); s.box(-27.45, -27.2, 1.12, 1.4, -21.5, -21.0, "plastic", 0.02); s.box(-27.46, -27.44, 1.16, 1.36, -21.46, -21.04, "glow_desk", 0)
    # the wall of ledgers and a safe
    s.box(-31.4, -30.8, 0, 2.2, -24.6, -17.2, "iron", 0.01)
    for i in range(6):
        a = -24.5 + i * 1.2
        if i == 3: s.box(-30.82, -30.6, 0.1, 2.1, a + 0.03, a + 1.13, "plate", 0.03); s.lathe((-30.6, 1.1, a + 0.58), (1, 0, 0), [(0, 0.2), (0.03, 0.2), (0.04, 0.16)], "steel", 28); [s.cyl((-30.55, 1.1, a + 0.58), (-30.55, 1.1 + 0.28 * math.sin(t), a + 0.58 + 0.28 * math.cos(t)), 0.014, "steel", 8) for t in (0.4, 2.5, 4.6)]; continue
        for j in range(5): s.box(-30.82, -30.78, 0.1 + j * 0.42, 0.48 + j * 0.42, a + 0.03, a + 1.15, "paint_olive", 0.008); s.box(-30.78, -30.75, 0.3 + j * 0.42, 0.33 + j * 0.42, a + 0.45, a + 0.75, "steel", 0.004); s.box(-30.782, -30.776, 0.36 + j * 0.42, 0.43 + j * 0.42, a + 0.42, a + 0.78, "label", 0)
    bench(s, -24.6, -22, -25, -24.4, 0, "hide_oxblood", "iron"); tube_lamp(s, -30.4, -28, 2.75, -20.9, 0.25); tube_lamp(s, -25.4, -22.6, 2.75, -20.9, 0.25); return s
def wash():
    s = new("smelt_wash", 57, 0.9, 1.0); x0, x1, z0, z1 = 21.4, 35.4, -26.8, -16.8; room(s, x0, x1, z0, z1, 4.6, ("l", -19.4, -17.4), "tile", "paint_cream2", "corr", 2.2, "tile_floor", cap="paint_teal")
    # clothes on hooks, hauled up to dry in the warm air under the roof
    for x in [23.0 + i * 1.5 for i in range(7)]:
        s.box(x - 0.02, x + 0.02, 4.3, 4.36, -25.4, -18.2, "steel", 0.004)
        for j in range(4):
            z = -24.6 + j * 1.7 + s.r.uniform(-0.2, 0.2); y = s.r.uniform(2.9, 3.4) if s.r.random() < 0.85 else 2.3; s.cyl((x, y + 0.5, z), (x, 4.34, z), 0.005, "steel", 5); s.tube([(x - 0.18, y + 0.36, z), (x, y + 0.5, z), (x + 0.18, y + 0.36, z)], 0.008, "steel", 6, 0.02); m = s.r.choice(("jacket", "blanket", "curtain", "rug_b", "paint_orange")) ; m = "webbing" if m == "paint_orange" else m
            s.soft(x - 0.22, x + 0.22, y - 0.42, y + 0.36, z - 0.055, z + 0.055, m, 0.045, 0.008, 8, 0.025); [s.soft(x + q * 0.27 - 0.065, x + q * 0.27 + 0.065, y - 0.3, y + 0.28, z - 0.045, z + 0.045, m, 0.04, 0.005, 6, 0.015) for q in (-1, 1)]; [s.soft(x + q * 0.1 - 0.08, x + q * 0.1 + 0.08, y - 0.72, y - 0.46, z - 0.08, z + 0.1, "leather", 0.04, 0.01, 6) for q in (-1, 1)]
    for z in (-20.2, -23.4): s.box(23.2, 31.6, 0.4, 0.46, z - 0.35, z + 0.35, "planks", 0.008); [s.box(x - 0.04, x + 0.04, 0, 0.4, z - 0.3, z + 0.3, "paint_teal", 0.008) for x in (23.5, 26.1, 28.7, 31.3)]
    # showers
    for i in range(5): z = -26.8 + i * 2.2; s.box(33.8, 35.4, 0.12, 2.2, z, z + 0.12, "tile", 0.006); s.box(33.76, 33.84, 0, 2.3, z - 0.02, z + 0.14, "steel", 0.006)
    for i in range(4): z = -26.8 + i * 2.2 + 1.16; s.tube([(35.36, 1.1, z), (35.3, 1.1, z), (35.3, 2.4, z), (34.9, 2.45, z), (34.85, 2.35, z)], 0.016, "steel", 10, 0.05); s.lathe((34.85, 2.35, z), (-0.1, -1, 0), [(0, 0.02), (0.03, 0.09), (0.05, 0.09)], "steel", 20); s.lathe((35.34, 1.1, z), (-1, 0, 0), [(0, 0.07), (0.02, 0.07), (0.03, 0.03), (0.07, 0.03)], "brass", 16); s.lathe((34.6, 0.002, z), (0, 1, 0), [(0, 0.12), (0.006, 0.12)], "steel", 20); [s.box(33.9, 35.3, -0.01, 0.004, z - 0.9 + k * 0.45, z - 0.89 + k * 0.45, "void", 0) for k in range(5)]
    # the trough, and lockers by the door
    s.box(22.4, 32.4, 0, 0.75, -26.74, -26.3, "tile", 0.008); ring_(s, 22.4, 32.4, -26.8, -26.2, 0.07, 0.72, 1.0, "paint_white", 0.03); s.box(22.45, 32.35, 0.72, 0.8, -26.75, -26.25, "paint_white", 0.004); s.box(22.4, 32.4, 1.35, 2.15, -26.79, -26.76, "steel", 0.003); [s.tube([(23.1 + i * 1.2, 1.15, -26.78), (23.1 + i * 1.2, 1.15, -26.6), (23.1 + i * 1.2, 1.06, -26.58)], 0.016, "brass", 10, 0.04) for i in range(8)]
    for i in range(10): x = 26.5 + i * 0.6; s.box(x + 0.01, x + 0.59, 0, 1.95, -17.35, -16.82, "paint_teal", 0.01); [s.box(x + 0.15, x + 0.45, 1.5 + k * 0.06, 1.52 + k * 0.06, -17.356, -17.35, "void", 0) for k in range(4)]; s.box(x + 0.48, x + 0.52, 0.95, 1.1, -17.38, -17.35, "steel", 0.004); s.box(x + 0.2, x + 0.4, 1.3, 1.38, -17.354, -17.35, "label", 0)
    for z in (-19.4, -22, -24.8): tube_lamp(s, 24, 27.5, 4.2, z, 0.3); tube_lamp(s, 29, 32.5, 4.2, z, 0.3)
    return s

# ---------------------------------------------------------------- a bay
def bay():
    def walls(s, p):
        for side, at, a, b, door in (("l", -12, -16, 16, None), ("r", 16, -16, 16, True), ("f", -16, -12, 16, None), ("b", 16, -12, 16, None)):
            u0, u1 = on(s, side, at, a, b); W = B.HOLES if door else []
            clad(s, u0, u1, 0.25, 3.4, "brick", 4.0, 3.2, W, 0.0, 0.02, 0.0); band(s, u0, u1, 0, 0.25, 0.06, "plate", 0.008, W); band(s, u0, u1, 3.4, 4.0, 0.07, "plate", 0.01); [rivets(s, u0, u1, y, 0.07, 44, 0.02) for y in (3.48, 3.92)]; clad(s, u0, u1, 4.0, 11, "corr", 2.8, 3.5, (), 0.01, 0.03, 0.004, wear=0.6); [band(s, u0, u1, y, y + 0.2, 0.14, "paint_ox", 0.01, wear=0.8) for y in (6.6, 9.0)]
            for y, r, m in ((9.6, 0.2, "rusty"), (10.1, 0.1, "pipe")): s.cyl((u0, y, 0.34), (u1, y, 0.34), r, m, 16); [flange(s, (u0 + 2 + i * 4, y, 0.34), (1, 0, 0), r, "iron", 8) for i in range(int((u1 - u0) / 4))]
        off(s)
    def extra(s, p):
        # a gantry on rails above the berth: it lifts ore pans out of a hold
        for z in (-14.6, -13.3):
            beam(s, (-11.4, 9.0, z), (15.4, 9.0, z), 0.7, 0.3, "paint_ochre", 0.05)
        for x in (-10.6, 12.5): s.box(x - 0.3, x + 0.3, 9.35, 10.1, -14.9, -13.0, "plate", 0.03)
        s.box(4.4, 6.6, 8.2, 9.3, -14.8, -13.1, "paint_ochre", 0.05); [s.cyl((5.5 + a, 8.2, -13.95 + b), (5.5 + a * 0.5, 6.2, -13.95 + b), 0.018, "steel", 8) for a in (-0.5, 0.5) for b in (-0.3, 0.3)]
        s.box(5.1, 5.9, 5.8, 6.25, -14.3, -13.6, "plate", 0.04)
        for k in range(4): a = math.tau * (k + 0.5) / 4; c, d = math.cos(a), math.sin(a); s.tube([(5.5 + c * 0.2, 5.85, -13.95 + d * 0.2), (5.5 + c * 0.85, 5.3, -13.95 + d * 0.85), (5.5 + c * 0.7, 4.5, -13.95 + d * 0.7), (5.5 + c * 0.08, 4.1, -13.95 + d * 0.08)], 0.11, "rusty", 8, 0.3)
        # the ore chute that runs out through the back wall
        s.prism([(-9.6, 4.6), (-7.2, 4.6), (-6.4, 6.4), (-10.4, 6.4)], -15.95, -14.4, "rusty", 0.04); ring_(s, -10.5, -6.3, -15.95, -14.2, 0.12, 6.35, 6.6, "paint_ochre", 0.02)
    return B.bay("smelt_bay", 58, {**PAL, "walls": walls}, extra)

# ---------------------------------------------------------------- outside
def stack(s, x, z):
    """A chimney: brick, iron hoops, a lip black with soot, heat in its throat."""
    s.box(x - 3.2, x + 3.2, 8, 24, z - 3.2, z + 3.2, "hull_soot", 0.2); s.lathe((x, 24, z), (0, 1, 0), [(0, 3.15), (1.2, 3.0), (60, 2.15), (62, 2.2), (63, 2.75), (65.5, 2.85), (66, 2.6), (66, 1.9), (63, 1.8)], "brick_big", 32); s.lathe((x, 88.6, z), (0, 1, 0), [(0, 1.85), (0.1, 1.85)], "glow_flue", 24)
    for i in range(11): y = 27 + i * 5.4; r = 3.0 - (y - 25.2) * 0.85 / 58.8; s.lathe((x, y, z), (0, 1, 0), [(0, r), (0.05, r + 0.12), (0.5, r + 0.12), (0.55, r)], "hull_rust", 32)
    ang = math.atan2(z, x); c, d = math.cos(ang), math.sin(ang); a, b = V((x + c * 3.2, 24, z + d * 3.2)), V((x + c * 2.45, 86, z + d * 2.45)); t = V((-d, 0, c)) * 0.35
    for q in (-1, 1): s.cyl(a + t * q, b + t * q, 0.06, "hull_trim", 6)
    for i in range(40): p = a + (b - a) * (i + 0.5) / 40; s.cyl(p - t, p + t, 0.04, "hull_trim", 5)
def outer():
    s = new("smelt_out", 59, 7.0, 4.0); off_ = H + 16.4; berths = [(-off_, 0, 0), (0, -off_, 3), (off_, 0, 2), (0, off_, 1)]
    def spin(x, z, q): return [(x, z), (z, -x), (-x, -z), (-z, x)][q]
    def spot_(i, x0, x1, z0, z1): x, z, q = berths[i]; a, b = spin(x0, z0, q), spin(x1, z1, q); return (x + min(a[0], b[0]), x + max(a[0], b[0]), z + min(a[1], b[1]), z + max(a[1], b[1]))
    pads = [spot_(i, -13, 13, -15, 17) for i in range(4)]; R = [(-54, 54, -19, 19), (-19, 19, -54, 54)]; hall_ = (-23, 23, -23, 23); k = dict(lit=0.1, deep=0.6); sk = X.skin
    # the cross: deck, belly, sides
    for q in R: X.deckplate(s, *q, 14.9, "hull_soot", 5.0, pads + [hall_] + ([(-19, 19, -19, 19)] if q[0] == -54 else [])); X.deckplate(s, *q, -9, "hull_soot", 7.0, (), False)
    for q in (-1, 1):
        for side, at, a, b in (("l" if q > 0 else "r", q * 54, -19, 19), ("f" if q > 0 else "b", q * 54, -19, 19)): sk(s, side, at, a, b, -9, 14.4, 5.4, 5.8, "hull_ox", **k)
        for w in (-1, 1): a, b = (19, 54) if w > 0 else (-54, -19); sk(s, "f" if q > 0 else "b", q * 19, a, b, -9, 14.4, 5.8, 5.8, "hull_ox", **k); sk(s, "l" if q > 0 else "r", q * 19, a, b, -9, 14.4, 5.8, 5.8, "hull_ox", **k)
    X.deckplate(s, -37, 37, -29, 29, 8, "hull_soot", 5.0, R + [hall_]); X.deckplate(s, -37, 37, -29, 29, -9, "hull_soot", 7.0, (), False)
    for q in (-1, 1): sk(s, "l" if q > 0 else "r", q * 37, -29, 29, -9, 7.6, 5.8, 5.5, "hull_rust", **k); sk(s, "f" if q > 0 else "b", q * 29, -37, 37, -9, 7.6, 5.7, 5.5, "hull_rust", **k)
    for q in R: ring_(s, q[0] - 0.4, q[1] + 0.4, q[2] - 0.4, q[3] + 0.4, 0.9, 13.8, 15.0, "hull_ochre", 0.08)
    for q in (-1, 1):   # buttresses
        for i in range(5):
            u = -16 + i * 8
            for a, b in (((q * 54, q * 56), (u - 0.8, u + 0.8)), ((u - 0.8, u + 0.8), (q * 54, q * 56))): s.box(min(a), max(a), -7, 12.8, min(b), max(b), "hull_soot", 0.2)
    # the furnace hall standing out of the roof: sooty glass all the way round, a ridge vent, the flue
    for side, at in (("l", 23), ("r", -23), ("f", 23), ("b", -23)):
        u0, u1 = on(s, side, at, -23, 23); s.box(u0, u1, 8, 22.4, -0.5, 0, "hull_ox", 0.05)
        for i in range(9):
            x = u0 + (u1 - u0) * (i + 0.5) / 9; s.box(x - 2.3, x + 2.3, 15.6, 21.4, -0.04, 0.06, "win_furnace", 0.02)
            for a in range(5): s.box(x - 2.3 + a * 1.15 - 0.06, x - 2.3 + a * 1.15 + 0.06, 15.5, 21.5, 0, 0.16, "hull_trim", 0.02)
            for b in range(4): s.box(x - 2.35, x + 2.35, 15.6 + b * 1.93 - 0.07, 15.6 + b * 1.93 + 0.07, 0, 0.2, "hull_trim", 0.02)
            s.box(u0 + (u1 - u0) * i / 9 - 0.35, u0 + (u1 - u0) * i / 9 + 0.35, 8, 23, 0, 0.5, "hull_ochre" if i == 0 else "hull_trim", 0.05)
    off(s); X.deckplate(s, -23, 23, -23, 23, 22.9, "hull_soot", 4.6, [(-6, 6, -20, 20)]); s.box(-6, 6, 22.5, 24.4, -20, 20, "hull_rust", 0.1); s.prism([(-7, 24.4), (7, 24.4), (0, 27)], -20.6, 20.6, "hull_soot", 0.1); [s.box(q * 6.02 - 0.1, q * 6.02 + 0.1, 23.1, 24.1, -19.5 + i * 3.3, -16.6 + i * 3.3, "win_furnace", 0.02) for q in (-1, 1) for i in range(12)]
    s.lathe((0, 26, 0), (0, 1, 0), [(0, 4.2), (2, 3.6), (8, 3.2), (14, 3.2), (15, 4.0), (16.5, 4.0), (17, 3.0)], "hull_rust", 32); s.lathe((0, 42.5, 0), (0, 1, 0), [(0, 2.95), (0.2, 2.95)], "glow_flue", 28)
    for a in (-26, 26):
        for b in (-26, 26): stack(s, a, b)
    for a in (-1, 1): [s.tube([(a * 4, 34, b * 4), (a * 18, 36, b * 18), (a * 24, 34, b * 24)], 1.1, "hull_rust", 16, 3) for b in (-1, 1)]
    for y in (48, 66): [beam(s, (-26, y, q * 26), (26, y, q * 26), 1.2, 0.9, "hull_trim", 0.12) or beam(s, (q * 26, y, -26), (q * 26, y, 26), 1.2, 0.9, "hull_trim", 0.12) for q in (-1, 1)]
    # ore silos under each arm's crook
    for a in (-18, 18):
        for b in (-18, 18):
            s.lathe((a, -9, b), (0, -1, 0), [(0, 8.4), (1, 8.6), (22, 8.6), (23, 8.2), (34, 2.0), (35, 2.2), (36, 2.2)], "hull_rust", 36); [s.lathe((a, y, b), (0, -1, 0), [(0, 8.6), (0.1, 9.0), (0.8, 9.0), (0.9, 8.6)], "hull_trim", 36) for y in (-11, -16.5, -22, -27.5)]; s.lathe((a, -44.4, b), (0, -1, 0), [(0, 1.6), (0.6, 1.4)], "glow_flue" if a > 0 else "hull_trim", 20)
            for i in range(26): y = -10.5 - i * 0.8; s.cyl((a * 1.49 - 0.3, y, b), (a * 1.49 + 0.3, y, b), 0.05, "hull_trim", 5)
    s.lathe((0, -9, 0), (0, -1, 0), [(0, 5), (30, 4.4), (31, 5.4), (34, 5.4), (35, 3.6), (52, 2.6), (61, 0.6)], "hull_soot", 24); [s.lathe((0, y, 0), (0, -1, 0), [(0, 4.9), (0.1, 5.3), (0.9, 5.3), (1, 4.9)], "hull_ochre", 24) for y in (-18, -28)]
    # the ore pier: a conveyor out to a mooring where barges tip their loads
    for q in (-3.4, 3.4): beam(s, (-112, -4, q), (-54, -4, q), 1.2, 0.8, "hull_ochre", 0.12); beam(s, (-112, -12, q), (-54, -12, q), 1.2, 0.8, "hull_ochre", 0.12); [brace(s, (-54 - i * 5.8, -4 if i % 2 else -12, q), (-54 - (i + 1) * 5.8, -12 if i % 2 else -4, q), 0.28, "hull_ochre") for i in range(10)]
    s.box(-112, -54, -7.6, -7.0, -2.4, 2.4, "hull_trim", 0.05); [s.soft(-111 + i * 2.3, -109 + i * 2.3, -7.2, -6.0 + 0.3 * math.sin(i * 2.1), -1.9, 1.9, "rock", 0.5, 0.12, 5, 0.18) for i in range(25)]
    s.box(-130, -108, -26, -20, -14, 14, "hull_ox", 0.3); s.box(-130, -126, -20, 6, -14, 14, "hull_ox", 0.3); [s.box(-126, -108, -20, 4, z - 0.6, z + 0.6, "hull_rust", 0.15) for z in (-13.4, 13.4)]; s.prism([(-126, 4), (-108, -2), (-108, -3), (-126, 0)], -12.8, 12.8, "hull_soot", 0.1); [s.box(-126 + i * 4.4, -123.5 + i * 4.4, 4, 4.6, z, z + 0.6, "win_furnace", 0.05) for i in range(4) for z in (-13.8, 13.2)]
    # radiators: the heat has to go somewhere
    s.box(54, 60, -9.5, -4.5, -5, 5, "hull_trim", 0.3)
    for z in (-21, -7.4, 1.2, 14.8):
        s.box(58, 118, -7.2, -6.8, z, z + 6.2, "hull_soot", 0.05); [s.cyl((58, -6.75, z + 0.5 + i * 0.87), (117.5, -6.75, z + 0.5 + i * 0.87), 0.16, "glow_radiator" if i % 2 == 0 else "hull_trim", 6) for i in range(7)]; [s.box(58 + i * 10, 58.6 + i * 10, -7.6, -6.4, z - 0.2, z + 6.4, "hull_trim", 0.05) for i in range(7)]
    beam(s, (56, -7, 0), (118, -7, 0), 2.2, 1.4, "hull_trim", 0.2); s.box(57, 59.5, -8.2, -5.8, -22, 22, "hull_trim", 0.2)
    # pads and shafts
    for i in range(4):
        Pd, sh, hz = spot_(i, -13, 13, -15, 17), spot_(i, -9, 9, -13, 15), spot_(i, -9.75, 9.75, -13.75, 15.75); X.deckplate(s, *Pd, 15, "pad_deck", 3.25, [sh], True, 0.5); ring_(s, *Pd, 0.4, 14.6, 15.1, "hull_ochre", 0.04); ring_(s, *hz, 0.45, 14.95, 15.03, "hazard_big", 0)
        for side, at, a, b in (("l", sh[0], sh[2], sh[3]), ("r", sh[1], sh[2], sh[3]), ("f", sh[2], sh[0], sh[1]), ("b", sh[3], sh[0], sh[1])):
            u0, u1 = on(s, side, at, a, b); n = round((u1 - u0) / 3); w = (u1 - u0) / n
            for j in range(n): s.box(u0 + j * w + 0.03, u0 + (j + 1) * w - 0.03, 11.45, 14.9, -0.3, -0.06, "rusty", 0.02); s.box(u0 + (j + 0.5) * w - 0.07, u0 + (j + 0.5) * w + 0.07, 11.8, 14.5, -0.06, -0.03, "glow_amber", 0)
            s.box(u0, u1, 11.4, 11.6, -0.3, -0.02, "hazard_big", 0.01)
        off(s)
        for x, z in ((-12.4, -14.4), (12.4, -14.4), (-12.4, 16.4), (12.4, 16.4)): q = spot_(i, x, x, z, z); x, z = q[0], q[2]; column(s, x, z, 15, 19.3, 0.5, "hull_ochre"); s.box(x - 0.6, x + 0.6, 19.3, 19.75, z - 0.5, z + 0.5, "hull_trim", 0.06); s.box(x - 0.5, x + 0.5, 19.26, 19.31, z - 0.4, z + 0.4, "glow_panel", 0)
    off(s); return s
ALL = {"smelt_hall": hall, "smelt_chain": chain, "smelt_ladle": ladle, "smelt_canteen": canteen, "smelt_ward": ward, "smelt_office": office, "smelt_wash": wash, "smelt_bay": bay, "smelt_out": outer, "smelt_leaf": lambda: leaf("smelt_leaf", 1.0, 2.5, "plate", "glass_smoke", "paint_ochre"), "smelt_shutter": lambda: B.shutter("smelt_shutter", "paint_ox")}
ROOMS = ["smelt_hall", "smelt_canteen", "smelt_ward", "smelt_office", "smelt_wash"]
