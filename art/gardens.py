"""The Gardens: white iron and glass, whitewashed brick, wet concrete, things climbing everything. Sizes follow sim/Gardens.cs."""
from station import *
import harbour as B, exchange as X
from smelter import beam, brace, hrail, rivets
GX, GZ, IX, IZ, C, GAL, RAIL, HH, DOME = 22.0, 33.4, 12.4, 23.8, 12.0, 4.6, 9.8, 7.6, 17.0; SPRING = 5.4; BEDS = ((-31.2, -18.4), (-15.2, -2.6), (2.6, 15.2), (18.4, 31.2)); STEPS, ST0 = 23, -2.4; ST1 = ST0 + STEPS * 0.28; LAND = ST1 + 1.6
PAL = dict(deck="concrete_pale", plate="dplate", low="brick_lime", high="corr_white", belt="paint_fern", line="verdigris", dark="paint_fern", pier="iron_white", crane="paint_fern", frame="iron_white")
def new(name, seed, limit=1.4, reach=1.4): s = Set(name, seed); s.limit, s.reach = limit, reach; return s
def holes(side, hs): return [(min(along(side, a), along(side, b)) - 0.01, max(along(side, a), along(side, b)) + 0.01, c, d) for a, b, c, d in hs]
BAYH = lambda c: [(c + a, c + b, y0, y1) for a, b, y0, y1 in B.HOLES]

# ---------------------------------------------------------------- growing things
def leaf1(s, p, d, L, w, mat, droop=0.3, seg=2, fold=0.2): return blade(s, p, d, L, w, droop, mat, seg, fold)
def rnd(s, a, b): return s.r.uniform(a, b)
def climber(s, x, y0, y1, w, mat="vine", z=0.06, n=None):
    """A creeper on a wall, in a wall frame: a few stems, leaves lying over each other like tiles."""
    for k in range(3):
        pts = [(x + rnd(s, -0.1, 0.1), y0, z)]; y = y0
        while y < y1 - 0.4: y += rnd(s, 0.35, 0.7); pts.append((x + rnd(s, -w, w) * 0.6 * (y - y0) / max(0.5, y1 - y0), min(y, y1), z + rnd(s, -0.02, 0.03)))
        if len(pts) > 1: s.tube(pts, 0.012, "bark", 5, 0.1, 2)
    for _ in range(n or int((y1 - y0) * w * 190)):
        t = s.r.random() ** 0.8; a = x + s.r.gauss(0, 0.36) * w * (1.15 - 0.6 * t); leaf1(s, (a, y0 + (y1 - y0) * t, z + rnd(s, -0.02, 0.1)), (rnd(s, -0.8, 0.8), rnd(s, -1.0, 0.0), rnd(s, 0.15, 0.6)), rnd(s, 0.09, 0.17), rnd(s, 0.035, 0.055), mat if s.r.random() < 0.75 else "fern")
def trail(s, x, y, z, L, mat="vine"):
    """Hangs down from something."""
    q = (x, y, z); pts = [q]
    while q[1] > y - L: q = (q[0] + rnd(s, -0.05, 0.05), q[1] - 0.22, q[2] + rnd(s, -0.05, 0.05)); pts.append(q)
    s.tube(pts, 0.006, "bark", 4, 0, 1)
    for q in pts[1:]:
        for _ in range(3): leaf1(s, q, (rnd(s, -1, 1), rnd(s, -0.4, 0.4), rnd(s, -1, 1)), rnd(s, 0.07, 0.14), 0.03, mat)
def moss(s, x0, x1, z0, z1, n, y=0.0):
    for _ in range(n): x, z, r = rnd(s, x0, x1), rnd(s, z0, z1), rnd(s, 0.02, 0.075); s.lathe((x, y, z), (0, 1, 0), [(0, r), (r * 0.12, r * 0.8), (r * 0.2, r * 0.35)], "moss", 7)
def pot(s, x, z, y=0.0, r=0.16, h=0.3, mat="terracotta", plant_=True, kind="fern"):
    s.lathe((x, y, z), (0, 1, 0), [(0, r * 0.66), (0.005, r * 0.7), (h * 0.8, r * 0.95), (h * 0.8, r * 1.08), (h, r * 1.1), (h, r * 0.95), (h - 0.03, r * 0.93)], mat, 22); s.lathe((x, y + h - 0.035, z), (0, 1, 0), [(0, r * 0.93), (0.004, r * 0.93)], "soil", 16)
    if plant_: plant(s, x, y + h - 0.03, z, rnd(s, 0.35, 0.65), kind, 13)

# ---------------------------------------------------------------- the shape every hall shares
def floor(s, x0, x1, z0, z1, drains=(), size=1.6):
    slabs(s, x0, x1, z0, z1, "concrete_pale", size, holes=drains, bevel=0.006)
    for a, b, c, d in drains: s.box(a, b, -0.16, -0.14, c, d, "void", 0); s.box(a + 0.02, b - 0.02, -0.035, -0.004, c, d, "grate", 0); ring_(s, a, b, c, d, 0.03, -0.05, 0.002, "verdigris", 0.002)
def lime(s, side, at, a, b, hs=(), top=SPRING, piers=3.2, green=0.6):
    """A whitewashed brick wall with iron posts, damp at its foot, creepers on some of it."""
    u0, u1 = on(s, side, at, a, b); H = holes(side, hs); clad(s, u0, u1, 0, top, "brick_lime", 3.2, top, H, 0.0, 0.02, 0); band(s, u0, u1, 0, 0.22, 0.05, "concrete_dark", 0.008, H); band(s, u0, u1, top - 0.22, top, 0.1, "iron_white", 0.008)
    for h in H:
        if h[2] == 0: portalframe(s, h[0] + 0.01, h[1] - 0.01, 0, h[3] - 0.01, "iron_white", "verdigris", 0.18, 0.1)
    n = max(1, round((u1 - u0) / piers))
    for i in range(n + 1):
        x = min(max(u0 + (u1 - u0) * i / n, u0 + 0.1), u1 - 0.1)
        if any(h[0] - 0.3 < x < h[1] + 0.3 for h in H): continue
        post(s, x, top)
        if s.r.random() < green: climber(s, x + rnd(s, -0.2, 0.2), 0.05, rnd(s, 1.8, top - 0.3), rnd(s, 0.5, 0.95))
    off(s)
def post(s, x, top):
    """An iron column half sunk in the wall, with a leaf-shaped bracket at its head."""
    s.box(x - 0.1, x + 0.1, 0, 0.5, 0, 0.16, "iron_white", 0.015); s.lathe((x, 0.5, 0.07), (0, 1, 0), [(0, 0.075), (0.04, 0.09), (0.08, 0.06), (top - 1.1, 0.05), (top - 1.05, 0.08), (top - 0.98, 0.08), (top - 0.94, 0.055), (top - 0.55, 0.05)], "iron_white", 14)
    s.tube([(x, top - 1.0, 0.1), (x, top - 0.55, 0.22), (x, top - 0.2, 0.75)], 0.022, "iron_white", 8, 0.4, 6); s.tube([(x, top - 0.3, 0.1), (x, top - 0.36, 0.34), (x, top - 0.5, 0.36), (x, top - 0.52, 0.24)], 0.014, "iron_white", 7, 0.1, 5)
def glazed(s, side, at, a, b, hs=(), top=SPRING, w=1.6):
    """Glass from a low brick wall up to the gutter, with light behind it."""
    u0, u1 = on(s, side, at, a, b); H = holes(side, hs); n = max(1, round((u1 - u0) / w)); w = (u1 - u0) / n
    clad(s, u0, u1, 0.2, 0.9, "brick_lime", 3.2, 0.23, H, 0.0, 0.05, 0); band(s, u0, u1, 0, 0.22, 0.07, "concrete_dark", 0.008, H); band(s, u0, u1, 0.9, 0.97, 0.14, "iron_white", 0.008, H); big = [(min(h[0] for h in H[k:k + 3]) - 0.36, max(h[1] for h in H[k:k + 3]) + 0.36, 0.9, 3.75) for k in range(0, len(H), 3)]
    for r in cut([(u0, u1, 0.97, top)], big): s.box(*r, -0.12, -0.1, "void", 0)
    for q in big: clad(s, q[0], q[1], 0.9, 3.65, "brick_lime", 3.2, 2.75, H, 0.0, 0.05, 0); s.box(q[0], q[1], 3.65, 3.78, 0, 0.14, "iron_white", 0.008)
    for i in range(n):
        x0, x1 = u0 + i * w, u0 + (i + 1) * w
        for y0, y1 in ((0.97, 2.4), (2.4, 3.9), (3.9, top)):
            for k in (0, 1):
                c0, c1 = x0 + k * w / 2, x0 + (k + 1) * w / 2
                for r in cut([(c0 + 0.015, c1 - 0.015, y0 + 0.015, y1 - 0.015)], big): s.box(*r, 0, 0.012, pane(s), 0)
    for i in range(2 * n + 1):
        x = u0 + i * w / 2; t = 0.035 if i % 2 == 0 else 0.015
        for r in cut([(x - t, x + t, 0.97, top)], big): s.box(*r, 0, 0.1 if i % 2 == 0 else 0.05, "iron_white", 0.004)
    for y in (2.4, 3.9): band(s, u0, u1, y - 0.02, y + 0.02, 0.06, "iron_white", 0.003, big)
    band(s, u0, u1, top - 0.2, top, 0.16, "iron_white", 0.008); off(s); return H
def pane(s): q = s.r.random(); return "win_day" if q < 0.72 else "win_day2" if q < 0.95 else "win_moss" if q < 0.985 else "corr_white"
def bar_(s, a, b, r, mat="iron_white"):
    a, b = V(a), V(b); L = (b - a).length; keep = s.at; up = (0, 1, 0) if abs((b - a).normalized().y) < 0.95 else (1, 0, 0); s.at = keep @ facing(a, b - a, up); s.box(-r, r, -r * 1.6, r * 1.6, 0, L, mat, 0.004); s.at = keep
def sheet(s, pts, mat, t=0.012):
    """One pane through four corners."""
    bm = bmesh.new(); p = [V(q) for q in pts]; f = bm.faces.new([bm.verts.new(q) for q in p]); bm.normal_update(); s.add(bm, mat, 0); return s
def roof(s, u0, u1, w=9.6, base=I, y0=SPRING, y1=HH - 0.12, p=1.6):
    """A pitched glass roof along x, its eaves at z = 0 and w. Drawn in the frame base."""
    s.at = base; n = max(1, round((u1 - u0) / p)); d = (u1 - u0) / n; m = w / 2; R = 4
    P = lambda u, t: (u, y0 + (y1 - y0) * t, m * t)   # t from the eave to the ridge
    for q in (0, 1):
        def W(u, t): a = P(u, t); return a if q == 0 else (a[0], a[1], w - a[2])
        for i in range(n):
            for k in range(R):
                a, b = u0 + i * d, u0 + (i + 1) * d; c = [W(a, k / R), W(b, k / R), W(b, (k + 1) / R), W(a, (k + 1) / R)]; sheet(s, c if q == 0 else c[::-1], pane(s))
        for i in range(n + 1): big = i % 2 == 0; bar_(s, W(u0 + i * d, 0), W(u0 + i * d, 1), 0.04 if big else 0.018)
        for k in (1, 2, 3): bar_(s, W(u0, k / R), W(u1, k / R), 0.02)
        s.box(u0, u1, y0 - 0.12, y0 + 0.04, 0 if q == 0 else w - 0.26, 0.26 if q == 0 else w, "verdigris", 0.02)   # the gutter, green with age
    s.box(u0, u1, y1 - 0.12, y1 + 0.02, m - 0.06, m + 0.06, "iron_white", 0.01)
    for i in range(0, n + 1, 2):   # tie rods, a ring where they meet
        u = u0 + i * d; s.cyl((u, y0 - 0.02, 0), (u, y0 - 0.02, w), 0.016, "iron_white", 8); s.cyl((u, y0, m), (u, y1 - 0.1, m), 0.012, "iron_white", 8)
        for q in (0.25, 0.75): s.cyl((u, y0, w * q), (u, y0 + (y1 - y0) * 0.5 - 0.05, w * q), 0.01, "iron_white", 6); s.tube([(u, y0 + 0.15 + 0.15 * math.cos(t), w * q + 0.15 * math.sin(t)) for t in [math.tau * j / 14 for j in range(15)]], 0.01, "iron_white", 6, 0)
    for u in (u0, u1):   # gables
        for k in range(R * 2):
            a, b = w * k / (2 * R), w * (k + 1) / (2 * R); f = lambda z: y0 + (y1 - y0) * (1 - abs(z - m) / m); sheet(s, [(u, y0 - 0.1, a), (u, y0 - 0.1, b), (u, f(b), b), (u, f(a), a)], pane(s)); bar_(s, (u, y0 - 0.1, a), (u, f(a) + 0.01, a), 0.016)
    off(s)
def growlamp(s, x, z0, z1, y):
    """A long lamp on chains, along z."""
    s.box(x - 0.14, x + 0.14, y, y + 0.05, z0, z1, "iron_white", 0.01); [s.box(x + q * 0.14 - 0.01, x + q * 0.14 + 0.01, y - 0.07, y + 0.02, z0, z1, "iron_white", 0.003) for q in (-1, 1)]; [s.box(x + q * 0.07 - 0.02, x + q * 0.07 + 0.02, y - 0.02, y, z0 + 0.04, z1 - 0.04, "glow_grow", 0) for q in (-1, 1)]
    for z in (z0 + 0.3, z1 - 0.3): s.cyl((x, y + 0.05, z), (x, y + 2.6, z), 0.006, "iron", 5)
def pipework(s, u0, u1, v, y, mat="verdigris"):
    """A watering main with a fine nozzle every metre and a bit, along x in the current frame."""
    s.cyl((u0, y, v), (u1, y, v), 0.035, mat, 12)
    for i in range(int((u1 - u0) / 1.2)): x = u0 + 0.6 + i * 1.2; s.lathe((x, y - 0.02, v), (0, -1, 0), [(0, 0.016), (0.06, 0.016), (0.065, 0.03), (0.08, 0.026)], "brass", 8)
    for i in range(int((u1 - u0) / 4) + 1): x = min(u1 - 0.1, u0 + 0.1 + i * 4); flange(s, (x, y, v), (1, 0, 0), 0.035, "brass", 6)
def trough(s, x0, x1, z0, z1, h=0.7, fill="soil", w=0.12):
    """A raised bed of cast concrete, stained green where it drips."""
    s.box(x0, x1, 0, 0.1, z0, z1, "concrete_dark", 0.01); n = max(1, round((z1 - z0) / 3.2)); d = (z1 - z0) / n
    for i in range(n):
        [s.box(x, x + w, a, b, z0 + i * d + 0.006, z0 + (i + 1) * d - 0.006, "concrete_pale", 0) for x in (x0 + 0.02, x1 - w - 0.02) for a, b in ((0.08, 0.2), (0.2, h - 0.2), (h - 0.2, h - 0.05))]
    for z in (z0 + 0.02, z1 - w - 0.02): s.box(x0 + 0.02 + w, x1 - 0.02 - w, 0.08, h, z, z + w, "concrete_pale", 0.015)
    s.box(x0 + w, x1 - w, h - 0.16, h - 0.07, z0 + w, z1 - w, fill, 0)
    ring_(s, x0, x1, z0, z1, w + 0.05, h - 0.05, h, "verdigris" if fill == "soil" else "concrete_pale", 0.006); moss(s, x0 + 0.02, x1 - 0.02, z0 + 0.02, z0 + w, 5, h - 0.005)
    for q in (x0 - 0.02, x1 + 0.02):
        for _ in range(int((z1 - z0) * 1.1)): z = rnd(s, z0, z1); trail(s, q, h, z, rnd(s, 0.1, 0.5)) if s.r.random() < 0.35 else moss(s, q - 0.02, q + 0.02, z, z + 0.1, 1)

def ringhall(name, seed, east):
    """One of the two long halls. East is drawn with trellis, west with open beds."""
    s = new(name, seed); q = 1 if east else -1; a, b = (IX, GX) if east else (-GX, -IX); X0 = lambda x: q * x
    d1 = [(min(q * 14.2, q * 14.5), max(q * 14.2, q * 14.5), -GZ + 1, GZ - 1)]; floor(s, a, b, -GZ, GZ, d1); inn, out = ("l", "r") if east else ("r", "l"); arch = [(-32.4, -24.8, 0, 4.6), (24.8, 32.4, 0, 4.6), (-1.6, 1.6, 0, 3.2)]
    lime(s, inn, q * IX, -GZ, GZ, arch); hs = BAYH(-16.2) + BAYH(16.2); H = glazed(s, out, q * GX, -GZ, GZ, hs)
    for c in (-16.2, 16.2):
        u0, u1 = on(s, out, q * GX, c - 2, c + 2); portalframe(s, u0, u1, 0, 3.2, "iron_white", "verdigris", 0.3, 0.14)
        for w0, w1 in B.WIN: B.window(s, out, q * GX, c + w0, c + w1, "iron_white", "verdigris")
    for sd, at in (("f", -GZ), ("b", GZ)): glazed(s, sd, at, a, b)
    off(s); base = frame((q * IX, 0, 0), (0, 0, -q), (q, 0, 0)); roof(s, -GZ, GZ, 9.6, base)
    for z0, z1 in BEDS:
        trough(s, *sorted((q * 17.4, q * 14.8)), z0, z1); m = (z0 + z1) / 2
        for k in (0, 1, 2): L = (z1 - z0 - 0.8) / 3; c = z0 + 0.4 + k * (L + 0.0); growlamp(s, q * 16.1, c + 0.1, c + L - 0.1, 3.5 if not east else 3.9)
        if east:
            for x in (15.4, 16.8):
                for i in range(int((z1 - z0) / 2.4) + 1): z = min(z1 - 0.35, z0 + 0.35 + i * 2.42); s.cyl((x, 0.6, z), (x, 2.62, z), 0.02, "iron_white", 8)
                for y in (1.1, 1.6, 2.1, 2.6): s.cyl((x, y, z0 + 0.3), (x, y, z1 - 0.3), 0.004 if y < 2.5 else 0.014, "steel", 5)
    s.at = base; pipework(s, -GZ + 0.5, GZ - 0.5, 3.7, 4.4); s.cyl((-GZ, 4.95, 0.3), (GZ, 4.95, 0.3), 0.09, "verdigris", 14); s.cyl((-GZ, 4.7, 0.24), (GZ, 4.7, 0.24), 0.04, "copper", 10); off(s)
    for z in (-20.2, 20.2, 6.0 if east else -6.5): seat(s, q * IX, z, q)
    if east: kiosk(s, "l", IX, -9.6, -6.2, "yard_red")
    else: kiosk(s, "r", -IX, 6.2, 9.6, "paint_fern")
    # along the outside wall: pots, tools, sacks; only where there is something solid, so against the glass between the bays they hang
    for z in (-30, -27.2, -4.6, 0, 4.6, 27.2, 30): basket(s, q * 21.2, 3.4, z)
    moss(s, *sorted((q * 21.7, q * 21.95)), -GZ, GZ, 60); moss(s, *sorted((q * 12.45, q * 12.6)), -24, 24, 40); return s
def basket(s, x, y, z):
    s.lathe((x, y, z), (0, -1, 0), [(0, 0.24), (0.02, 0.25), (0.12, 0.2), (0.2, 0.08)], "soil", 14); s.tube([(x + 0.25 * math.cos(t), y, z + 0.25 * math.sin(t)) for t in [math.tau * i / 16 for i in range(17)]], 0.012, "iron_white", 6, 0); [s.cyl((x + 0.25 * math.cos(t), y, z + 0.25 * math.sin(t)), (x, y + 0.75, z), 0.005, "iron", 4) for t in (0.3, 2.4, 4.5)]; s.cyl((x, y + 0.75, z), (x, SPRING, z), 0.006, "iron", 5)
    plant(s, x, y, z, 0.5, "fern", 16); [trail(s, x + 0.22 * math.cos(t), y, z + 0.22 * math.sin(t), rnd(s, 0.4, 1.0)) for t in [math.tau * i / 7 for i in range(7)]]
def seat(s, x, z, q):
    """A slatted bench against a wall; q is the way it faces."""
    a, b = sorted((x + q * 0.04, x + q * 0.56))
    for i in range(5): c = a + 0.02 + i * 0.1; s.box(c, c + 0.08, 0.42, 0.46, z - 1.2, z + 1.2, "planks", 0.006)
    for w in (-1.0, 0, 1.0): s.box(a, b, 0.36, 0.42, z + w - 0.03, z + w + 0.03, "iron_white", 0.006); s.tube([(a + 0.05, 0.38, z + w), (a + 0.12, 0.2, z + w), (a + 0.03, 0, z + w)], 0.02, "iron_white", 8, 0.1); s.tube([(b - 0.05, 0.38, z + w), (b - 0.12, 0.2, z + w), (b - 0.03, 0, z + w)], 0.02, "iron_white", 8, 0.1)
def kiosk(s, side, at, a, b, col, top="planks"):
    """A potting shed of a counter: boarded front, a plank top, a little slatted roof."""
    u0, u1 = on(s, side, at, a, b); s.box(u0, u1, 0, 0.12, 0, 0.74, "concrete_dark", 0.008); n = round((u1 - u0) / 0.17)
    for i in range(n): x = u0 + (u1 - u0) * i / n; s.box(x + 0.003, x + (u1 - u0) / n - 0.003, 0.12, 0.98, 0.7, 0.73, col, 0.006)
    s.box(u0, u0 + 0.03, 0.12, 0.98, 0, 0.7, col, 0.006); s.box(u1 - 0.03, u1, 0.12, 0.98, 0, 0.7, col, 0.006); s.box(u0 - 0.04, u1 + 0.04, 0.98, 1.04, 0, 0.8, top, 0.01); s.box(u0, u1, 1.04, 2.3, 0, 0.06, "paint_fern", 0.006)
    for x in (u0 + 0.05, u1 - 0.05): s.box(x - 0.04, x + 0.04, 1.04, 2.3, 0.66, 0.74, "iron_white", 0.008); s.tube([(x, 1.95, 0.7), (x, 2.2, 0.5), (x, 2.28, 0.1)], 0.014, "iron_white", 6, 0.2)
    s.prism([(u0 - 0.06, 2.3), (u1 + 0.06, 2.3), (u1 + 0.06, 2.6), (u0 - 0.06, 2.6)], 0, 0.8, "iron_white", 0.015); s.box(u0 + 0.3, u1 - 0.3, 2.28, 2.302, 0.3, 0.5, "glow_panel", 0)
    for i in range(9): x = u0 + (u1 - u0) * (i + 0.5) / 9; trail(s, x, 2.6, 0.82, rnd(s, 0.05, 0.3)) if i in (0, 1, 7, 8) else None
    off(s); return u0, u1
def crosshall(name, seed, south):
    """North: rice in shallow water. South: racks of seedlings."""
    s = new(name, seed); q = 1 if south else -1; z0, z1 = (IZ, GZ) if south else (-GZ, -IZ); floor(s, -C, C, z0, z1, [(-C, C, *sorted((q * 25.6, q * 25.85)))]); inn, out = ("f", "b") if south else ("b", "f")
    lime(s, inn, q * IZ, -C, C, [(-7, -5, 0, 2.5), (5, 7, 0, 2.5)]); glazed(s, out, q * GZ, -C, C, BAYH(0)); u0, u1 = on(s, out, q * GZ, -2, 2); portalframe(s, u0, u1, 0, 3.2, "iron_white", "verdigris", 0.3, 0.14); [B.window(s, out, q * GZ, w0, w1, "iron_white", "verdigris") for w0, w1 in B.WIN]
    for sd, at in (("l", -C), ("r", C)): lime(s, sd, at, z0, z1, [(*sorted((q * 24.8, q * 32.4)), 0, 4.6)], piers=20)
    off(s); base = frame((0, 0, q * IZ), (q, 0, 0), (0, 0, q)); roof(s, -C, C, 9.6, base)
    for w in (-1, 1):
        x0, x1 = sorted((w * 2.6, w * 10.8))
        if south:
            for a, b in ((26.6, 28.0), (28.6, 29.6)): rack(s, x0, x1, a, b)
        else:
            ring_(s, x0, x1, -29.2, -26.4, 0.22, 0, 0.5, "concrete_pale", 0.02); s.box(x0 + 0.2, x1 - 0.2, 0.1, 0.2, -29.0, -26.6, "soil", 0); s.box(x0 + 0.2, x1 - 0.2, 0.36, 0.365, -29.0, -26.6, "water", 0); moss(s, x0, x1, -26.6, -26.4, 22, 0.49); moss(s, x0, x1, -29.2, -29.0, 22, 0.49)
            s.tube([(w * 10.5, 0.48, -27.8), (w * 10.9, 0.6, -27.8), (w * 11.2, 0.6, -27.8), (w * 11.2, 0.03, -27.8)], 0.05, "verdigris", 12, 0.1); s.lathe((w * 2.8, 0.5, -26.5), (0, 1, 0), [(0, 0.05), (0.25, 0.02), (0.28, 0.09), (0.3, 0.09)], "brass", 12)
            for k in range(2): a = x0 + 0.3 + k * 3.9; s.node("body"); lamp_x(s, a, a + 3.6, 3.4, -27.8)
    if south:
        s.box(-1.7, 1.7, 0.86, 0.94, 23.84, 24.68, "planks", 0.01); s.box(-1.7, 1.7, 0.3, 0.34, 23.9, 24.6, "planks", 0.008); [s.box(x - 0.04, x + 0.04, 0, 0.86, z - 0.04, z + 0.04, "iron_white", 0.006) for x in (-1.6, 0, 1.6) for z in (23.95, 24.58)]; s.box(-1.7, 1.7, 0.94, 1.25, 23.82, 23.86, "planks", 0.006)
        [pot(s, -1.4 + i * 0.36, 24.1 + 0.2 * (i % 2), 0.94, 0.1, 0.17, plant_=i % 3 != 2) for i in range(6)]; [pot(s, -1.3 + i * 0.4, 24.2, 0.34, 0.15, 0.26, plant_=False) for i in range(7)]; s.lathe((1.15, 0.94, 24.3), (0, 1, 0), [(0, 0.12), (0.01, 0.13), (0.2, 0.12), (0.24, 0.05), (0.24, 0.03)], "verdigris", 20); s.tube([(1.26, 1.0, 24.3), (1.42, 1.16, 24.3), (1.5, 1.2, 24.3)], 0.012, "verdigris", 8); s.box(0.5, 0.95, 0.94, 0.955, 24.1, 24.5, "soil", 0)
    else: kiosk(s, "b", -IZ, -1.7, 1.7, "paint_sea")
    s.at = base; pipework(s, -C + 0.2, C - 0.2, 4.0, 4.4); s.cyl((-C, 4.95, 0.3), (C, 4.95, 0.3), 0.09, "verdigris", 14); off(s); [basket(s, x, 3.4, q * 32.6) for x in (-10.5, 10.5)]; return s
def lamp_x(s, x0, x1, y, z):
    s.box(x0, x1, y, y + 0.05, z - 0.14, z + 0.14, "iron_white", 0.01); [s.box(x0, x1, y - 0.07, y + 0.02, z + q * 0.14 - 0.01, z + q * 0.14 + 0.01, "iron_white", 0.003) for q in (-1, 1)]; [s.box(x0 + 0.04, x1 - 0.04, y - 0.02, y, z + q * 0.07 - 0.02, z + q * 0.07 + 0.02, "glow_grow", 0) for q in (-1, 1)]; [s.cyl((x, y + 0.05, z), (x, y + 3, z), 0.006, "iron", 5) for x in (x0 + 0.3, x1 - 0.3)]
def rack(s, x0, x1, z0, z1):
    """Four shelves of trays, each with its own lamp under the shelf above. The seedlings are scattered by the client."""
    n = 4; w = (x1 - x0) / n
    for i in range(n + 1): x = min(max(x0 + i * w, x0 + 0.03), x1 - 0.03); [s.box(x - 0.025, x + 0.025, 0, 2.3, z - 0.025, z + 0.025, "iron_white", 0.004) for z in (z0 + 0.03, z1 - 0.03)]
    for y in (0.3, 0.95, 1.6, 2.25):
        for z in (z0 + 0.03, z1 - 0.03): s.box(x0, x1, y - 0.03, y, z - 0.02, z + 0.02, "iron_white", 0.004)
        if y < 2: [s.box(x0 + i * w + 0.04 + k * w / 2, x0 + i * w + (k + 1) * w / 2 - 0.03, y, y + 0.07, z0 + 0.05, z1 - 0.05, "tray", 0.008) or s.box(x0 + i * w + 0.06 + k * w / 2, x0 + i * w + (k + 1) * w / 2 - 0.05, y + 0.05, y + 0.073, z0 + 0.07, z1 - 0.07, "soil", 0) for i in range(n) for k in (0, 1)]
        if y > 0.5: s.box(x0 + 0.1, x1 - 0.1, y - 0.06, y - 0.035, (z0 + z1) / 2 - 0.05, (z0 + z1) / 2 + 0.05, "glow_grow", 0)
    s.box(x0, x1, 2.25, 2.28, z0, z1, "iron_white", 0.004)

# ---------------------------------------------------------------- the court
def vault(s, R, y0, h, m=8, n=7, pane_=None, rib=0.06, lantern=1.6, mat="iron_white"):
    """Four curved glass slopes over a square, meeting in ribs at the corners, with a little lantern on top."""
    def P(q, k, i):   # side q, k up from the foot, i along
        t = k / n * math.acos(lantern / R); r = R * math.cos(t); y = y0 + h * math.sin(t) / math.sin(math.acos(lantern / R)); u = r * (2 * i / m - 1); return [(u, y, -r), (r, y, u), (-u, y, r), (-r, y, -u)][q]
    for q in range(4):
        for k in range(n):
            for i in range(m): sheet(s, [P(q, k, i), P(q, k, i + 1), P(q, k + 1, i + 1), P(q, k + 1, i)], pane_ or pane(s))
            for i in range(m): bar_(s, P(q, k, i), P(q, k + 1, i), rib * 2 if i == 0 else rib * 0.8 if i % 2 == 0 else rib * 0.4, mat)
            if k: bar_(s, P(q, k, 0), P(q, k, m), rib * 0.6, mat)
        bar_(s, P(q, n, 0), P(q, n, m), rib * 1.6, mat)
    return P
def court():
    s = new("gard_court", 63, 1.5, 2.2); ar = [(-1.6, 1.6, 0, 3.2)]; dr = [(-7, -5, 0, 2.5)]; slabs(s, -C, C, -C, C, "stone_path", 1.5, holes=[(-3.6, 3.6, -3.6, 3.6)], bevel=0.01); slabs(s, -3.7, 3.7, -3.7, 3.7, "concrete_dark", 3.7)
    for side, at, hs in (("l", -C, ar), ("r", C, ar), ("f", -C, dr), ("b", C, dr)):
        lime(s, side, at, -C, C, hs, top=GAL - 0.3, piers=4, green=0.5); u0, u1 = on(s, side, at, -C, C); clad(s, u0, u1, GAL, 9.2, "brick_lime", 4, 4.6, (), 0, 0.02, 0); band(s, u0, u1, 9.0, 9.3, 0.3, "iron_white", 0.02); band(s, u0, u1, GAL, GAL + 0.2, 0.05, "concrete_dark", 0.006); s.cyl((u0, 8.8, 0.2), (u1, 8.8, 0.2), 0.08, "verdigris", 12)
        for i in range(5): x = u0 + (u1 - u0) * (i + 0.5) / 5; ring(s, x - 1.0, x + 1.0, GAL + 0.9, 7.9, 0.12, 0, 0.1, "iron_white", 0.01); s.box(x - 0.9, x + 0.9, GAL + 1.0, 7.8, 0.015, 0.03, "win_day2", 0); [s.box(x + a - 0.012, x + a + 0.012, GAL + 1.0, 7.8, 0.03, 0.06, "iron_white", 0.003) for a in (-0.3, 0.3)]; [s.box(x - 0.9, x + 0.9, y - 0.012, y + 0.012, 0.03, 0.06, "iron_white", 0.003) for y in (5.9, 6.9)]
        for i in range(4): x = u0 + (u1 - u0) * (i + 1) / 5; climber(s, x, GAL, rnd(s, 6.5, 8.8), rnd(s, 0.5, 0.9)); [trail(s, u0 + 24 * (i + s.r.random()) / 4, 9.1, 0.32, rnd(s, 0.6, 2.2)) for _ in range(3)]
    off(s); vault(s, C, 9.2, 7.0); sheet(s, [(-1.6, 16.2, -1.6), (1.6, 16.2, -1.6), (1.6, 16.2, 1.6), (-1.6, 16.2, 1.6)], "win_day"); [bar_(s, (a, 16.18, -1.6), (a, 16.18, 1.6), 0.04) for a in (-0.8, 0, 0.8)]
    # the gallery: planks on iron brackets, a rail of white iron
    for x0, x1, z0, z1 in ((-C, C, -C, -RAIL), (-C, C, RAIL, C), (-C, -RAIL, -RAIL, RAIL), (RAIL, C, -RAIL, RAIL)):
        lx = x1 - x0 > z1 - z0; a, b = (z0, z1) if lx else (x0, x1); n = round((b - a) / 0.15)
        for i in range(n): c, d = a + (b - a) * i / n + 0.003, a + (b - a) * (i + 1) / n - 0.003; s.box(*((x0, x1, GAL - 0.05, GAL, c, d) if lx else (c, d, GAL - 0.05, GAL, z0, z1)), "planks_pale", 0.003)
        s.box(x0, x1, GAL - 0.12, GAL - 0.06, z0, z1, "paint_sage", 0)
    for side, at in (("f", RAIL), ("b", -RAIL), ("l", RAIL), ("r", -RAIL)):   # a wall frame on the pool side of the rail, looking inwards
        s.at = {"f": frame((0, 0, RAIL), (-1, 0, 0), (0, 0, -1)), "b": frame((0, 0, -RAIL), (1, 0, 0), (0, 0, 1)), "l": frame((RAIL, 0, 0), (0, 0, 1), (-1, 0, 0)), "r": frame((-RAIL, 0, 0), (0, 0, -1), (1, 0, 0))}[side]
        s.box(-RAIL, RAIL, GAL - 0.36, GAL - 0.02, -0.1, 0.06, "iron_white", 0.01); gap = (-LAND, -ST1) if side == "f" else None
        for a, b in ((-RAIL, RAIL),) if not gap else ((-RAIL, gap[0]), (gap[1], RAIL)): balustrade(s, a, b, GAL)
        for k in range(-4, 5): x = k * 2.2; s.lathe((x, GAL - 0.36, -0.02), (0, -1, 0), [(0, 0.06), (0.1, 0.03), (0.16, 0.05), (0.2, 0.01)], "iron_white", 10); trail(s, x + rnd(s, -0.6, 0.6), GAL - 0.3, 0.09, rnd(s, 0.3, 1.4))
    off(s)
    for a in (-1, 1):
        for b in (-1, 1):
            x, z = a * 9.7, b * 9.7; s.box(x - 0.2, x + 0.2, 0, 0.4, z - 0.2, z + 0.2, "concrete_pale", 0.02); s.lathe((x, 0.4, z), (0, 1, 0), [(0, 0.15), (0.06, 0.17), (0.12, 0.11), (3.1, 0.09), (3.15, 0.15), (3.25, 0.15), (3.3, 0.1), (3.85, 0.12)], "iron_white", 18); climber_post(s, x, z, 0.4, 3.9)
            for d in ((a, 0), (0, b)): s.tube([(x, 3.3, z), (x - d[0] * 0.3, 3.9, z - d[1] * 0.3), (x - d[0] * 1.2, 4.22, z - d[1] * 1.2)], 0.03, "iron_white", 8, 0.5, 6)
    # the stair
    for i in range(STEPS): x, y = ST0 + i * 0.28, GAL * (i + 1) / STEPS; s.box(x - 0.02, x + 0.29, y - 0.05, y, 8.24, RAIL - 0.04, "planks_pale", 0.006)
    k = GAL / (ST1 - ST0)
    for z in (8.2, RAIL - 0.04): s.bar([(0, 0), (0.02, 0), (0.02, 0.01), (0, 0.01)], 0, 0.01, "iron", 0); stringer(s, z); [s.cyl((ST0 + 0.1 + i * 0.28, k * (i * 0.28 + 0.1) + 0.15, z + 0.02), (ST0 + 0.1 + i * 0.28, k * (i * 0.28 + 0.1) + 1.08, z + 0.02), 0.009, "iron_white", 6) for i in range(STEPS)]; s.cyl((ST0, 1.1, z + 0.02), (ST1, GAL + 1.1, z + 0.02), 0.028, "walnut", 10); s.lathe((ST0 + 0.02, 0, z + 0.02), (0, 1, 0), [(0, 0.05), (0.05, 0.05), (0.1, 0.03), (1.0, 0.03), (1.08, 0.05), (1.16, 0.05), (1.2, 0.02)], "iron_white", 14)
    for i in range(10): c = 8.2 + i * 0.16; s.box(ST1, LAND, GAL - 0.05, GAL, c + 0.003, c + 0.157, "planks_pale", 0.003)
    s.box(ST1, LAND, GAL - 0.3, GAL - 0.06, 8.2, RAIL, "iron_white", 0.02); s.at = frame((0, 0, 8.2), (-1, 0, 0), (0, 0, -1)); balustrade(s, -LAND, -ST1, GAL); s.at = frame((LAND, 0, 0), (0, 0, -1), (1, 0, 0)); balustrade(s, -RAIL, -8.2, GAL); off(s)
    for z in (8.35, 9.65): s.cyl((LAND - 0.1, 0, z), (LAND - 0.1, GAL - 0.3, z), 0.05, "iron_white", 12)
    # the pool
    octa(s, (0, 0), 0, [(0, 5.2), (0.44, 5.2), (0.5, 5.26), (0.56, 5.22), (0.56, 4.78), (0.5, 4.74), (0.1, 4.74)], "stone_path", bevel=0.01); octa(s, (0, 0), 0.40, [(0, 4.76), (0.005, 4.76)], "water", bevel=0)
    P = octagon((0, 0), 5.06)
    for i in range(8):
        a, b = V((P[i][0], 0, P[i][1])), V((P[(i + 1) % 8][0], 0, P[(i + 1) % 8][1])); n = 5
        for k in range(n): p, q = a.lerp(b, k / n), a.lerp(b, (k + 1) / n); m = (p + q) / 2; s.tube([(p.x, 0.54, p.z), (p.x * 0.75 + m.x * 0.25, 0.86, p.z * 0.75 + m.z * 0.25), (m.x, 0.96, m.z), (q.x * 0.75 + m.x * 0.25, 0.86, q.z * 0.75 + m.z * 0.25), (q.x, 0.54, q.z)], 0.012, "iron_white", 6, 0.15, 4)
    s.lathe((0, 0.1, 0), (0, 1, 0), [(0, 2.5), (0.3, 2.35), (0.42, 2.1), (0.5, 1.6), (0.62, 0.8)], "moss", 26)
    for i in range(22): a = math.tau * i / 22 + rnd(s, -0.1, 0.1); r = rnd(s, 2.2, 2.6); s.soft(math.cos(a) * r - 0.3, math.cos(a) * r + 0.3, 0.1, rnd(s, 0.5, 0.75), math.sin(a) * r - 0.26, math.sin(a) * r + 0.26, "rock", 0.14, 0.03, 5, 0.03)
    for _ in range(26):   # lily pads
        a, r = rnd(s, 0, 6.28), rnd(s, 3.0, 4.5); x, z = math.cos(a) * r, math.sin(a) * r; w = rnd(s, 0.12, 0.26); t = rnd(s, 0, 6); inlay(s, [(x, z)] + [(x + w * math.cos(t + j * 0.55), z + w * math.sin(t + j * 0.55)) for j in range(11)], 0.414, "fern", 0.003)
        if s.r.random() < 0.3: [leaf1(s, (x, 0.42, z), (math.cos(j * 0.9), 1.0, math.sin(j * 0.9)), 0.13, 0.03, "petal") for j in range(7)]
    for _ in range(15): a = rnd(s, 0, 6.28); plant(s, math.cos(a) * rnd(s, 1.1, 2.1), 0.55, math.sin(a) * rnd(s, 1.1, 2.1), rnd(s, 0.4, 0.8), s.r.choice(("fern", "leaf_pale", "vine")), 12)
    for x0, x1, z0, z1 in ((7.4, 9.3, -9.3, -6.6), (-9.3, -7.4, -9.3, -6.6), (7.4, 9.3, 5.2, 7.4), (-9.3, -7.4, 5.2, 7.4)):
        trough(s, x0, x1, z0, z1, 0.6); [plant(s, rnd(s, x0 + 0.35, x1 - 0.35), 0.5, rnd(s, z0 + 0.35, z1 - 0.35), rnd(s, 0.7, 1.6), s.r.choice(("fern", "leaf_pale", "broad", "broad")), 13) for _ in range(9)]
    return s
def stringer(s, z):
    k = GAL / (ST1 - ST0); s.prism([(ST0, -0.0), (ST0 + 0.35, 0), (ST1, GAL - 0.32), (ST1, GAL + 0.03), (ST0, 0.22)], z, z + 0.04, "iron_white", 0.006)
def climber_post(s, x, z, y0, y1):
    pts = [(x + 0.14 * math.cos(t), y0 + (y1 - y0) * t / 14, z + 0.14 * math.sin(t)) for t in [i * 0.6 for i in range(24)]]; s.tube(pts, 0.012, "bark", 5, 0); [leaf1(s, p, (p[0] - x + rnd(s, -0.1, 0.1), rnd(s, -0.1, 0.1), p[2] - z + rnd(s, -0.1, 0.1)), rnd(s, 0.1, 0.18), 0.045, "vine") for p in pts for _ in range(6)]
def balustrade(s, u0, u1, y):
    """White iron rail: thin uprights, a ring in every other gap, a wooden hand rail. In a wall frame."""
    if u0 > u1: u0, u1 = u1, u0
    n = max(1, round((u1 - u0) / 0.16)); w = (u1 - u0) / n; s.box(u0, u1, y + 0.08, y + 0.11, -0.05, -0.02, "iron_white", 0.003); s.box(u0, u1, y + 0.82, y + 0.84, -0.05, -0.02, "iron_white", 0.003); s.box(u0, u1, y + 1.04, y + 1.1, -0.07, 0.0, "walnut", 0.012)
    for i in range(n + 1):
        x = u0 + i * w; s.cyl((x, y, -0.035), (x, y + 1.05, -0.035), 0.016 if i % 10 == 0 else 0.007, "iron_white", 6)
        if i < n: s.tube([(x + w / 2 + 0.065 * math.cos(t), y + 0.94 + 0.08 * math.sin(t), -0.035) for t in [math.tau * j / 10 for j in range(11)]], 0.006, "iron_white", 4, 0)
def tree():
    """The old fig in the middle of the court. Origin at the court's floor."""
    s = new("gard_tree", 64, 0.8, 1.2); r = s.r; tips = []
    def limb(p, d, L, w, depth):
        d = d.normalized(); n = 4; q = p
        for i in range(n):
            e = q + d * (L / n); w2 = w * 0.9; s.cyl(q, e, w, "bark", 12 if w > 0.15 else 7 if w > 0.05 else 5, 0.0, w2); q, w = e, w2; d = (d + V((r.uniform(-0.22, 0.22), r.uniform(-0.1, 0.2) - 0.05 * (q.y > 10.5), r.uniform(-0.22, 0.22)))).normalized()
            if depth > 0 and i in (1, 2) and r.random() < 0.75: side = V((r.uniform(-1, 1), r.uniform(0.1, 0.7), r.uniform(-1, 1))).normalized(); limb(q, d * 0.5 + side * 0.8, L * r.uniform(0.5, 0.75), w * 0.6, depth - 1)
            if depth <= 1: tips.append(q)
        if depth > 0:
            for k in range(2): side = V((r.uniform(-1, 1), r.uniform(0, 0.6), r.uniform(-1, 1))).normalized(); limb(q, d * 0.7 + side * 0.6, L * r.uniform(0.6, 0.8), w * 0.75, depth - 1)
        else: tips.append(q)
    for i in range(9): a = math.tau * i / 9 + 0.2; s.tube([(math.cos(a) * 0.35, 2.2, math.sin(a) * 0.35), (math.cos(a) * 0.5, 1.2, math.sin(a) * 0.5), (math.cos(a + 0.15) * 1.0, 0.68, math.sin(a + 0.15) * 1.0), (math.cos(a + 0.3) * 1.9, 0.5, math.sin(a + 0.3) * 1.9)], r.uniform(0.1, 0.2), "bark", 9, 0.4, 5)
    for k in range(4): a = math.tau * k / 4; s.tube([(math.cos(a) * 0.2, 0.5, math.sin(a) * 0.2), (math.cos(a + 0.5) * 0.24, 2.4, math.sin(a + 0.5) * 0.24), (math.cos(a + 1) * 0.16, 4.6, math.sin(a + 1) * 0.16)], 0.36, "bark", 14, 1.0, 8)
    for k in range(6): a = math.tau * k / 6 + 0.3; limb(V((math.cos(a) * 0.15, 4.2 + 0.15 * k, math.sin(a) * 0.15)), V((math.cos(a), 0.75 + 0.12 * (k % 3), math.sin(a))), 3.3 + 0.3 * (k % 2), 0.26, 2)
    for p in tips:
        if max(abs(p.x), abs(p.z)) > 9.2: continue
        for _ in range(30): d = V((r.uniform(-1, 1), r.uniform(-0.5, 0.8), r.uniform(-1, 1))); q = p + d * r.uniform(0.05, 0.75); blade(s, q, d, r.uniform(0.18, 0.34), r.uniform(0.05, 0.09), 0.35, "broad" if r.random() < 0.5 else "figleaf", 2, 0.2)
    print("  tree: tips", len(tips)); low = [p for p in tips if p.y < 8 and math.hypot(p.x, p.z) < 8]
    for p in low[::max(1, len(low) // 14)]: L = r.uniform(0.5, 1.5); s.cyl(p, p - V((0, L, 0)), 0.004, "iron", 4, 0); s.lathe(p - V((0, L, 0)), (0, -1, 0), [(0, 0.03), (0.02, 0.05), (0.08, 0.1), (0.17, 0.1), (0.23, 0.05), (0.24, 0.03)], "glow_paper", 14)
    return s

# ---------------------------------------------------------------- the rooms
def chamber(s, x0, x1, z0, z1, h, doors, base, wall, top, split=1.1, floor_="planks", fsize=1.2, cap="walnut"):
    slabs(s, x0, x1, z0, z1, floor_, fsize)
    for side, at, a, b in (("f", z0, x0, x1), ("b", z1, x0, x1), ("l", x0, z0, z1), ("r", x1, z0, z1)):
        D = holes(side, [(a_, b_, 0, 2.5) for sd, a_, b_ in doors if sd == side]); u0, u1 = on(s, side, at, a, b); band(s, u0, u1, 0, 0.14, 0.03, cap, 0.005, D); clad(s, u0, u1, 0.14, split, base, 1.2, split, D, 0.003); band(s, u0, u1, split, split + 0.05, 0.04, cap, 0.005, D); clad(s, u0, u1, split + 0.05, h, wall, 3.0, h, D, 0.0, 0.016, 0)
        for q in D: portalframe(s, q[0] + 0.01, q[1] - 0.01, 0, 2.5, "iron_white", "verdigris", 0.16, 0.06)
    off(s); panels(s, x0, x1, z0, z1, h, top, 2.4, (), 0.02, 0.004)
    for i in range(round((z1 - z0) / 1.8) + 1): z = min(max(z0 + i * (z1 - z0) / round((z1 - z0) / 1.8), z0 + 0.06), z1 - 0.06); s.box(x0, x1, h - 0.2, h - 0.02, z - 0.05, z + 0.05, "planks", 0.008)
def drawers(s, side, at, a, b, y0, y1, w=0.24, h=0.17, mat="walnut", deep=0.6):
    """A wall of little drawers, each with its label and its knob."""
    u0, u1 = on(s, side, at, a, b); s.box(u0, u1, 0, 3.0, 0, deep - 0.02, mat, 0.01); nx, ny = round((u1 - u0 - 0.1) / w), round((y1 - y0) / h); dx, dy = (u1 - u0 - 0.1) / nx, (y1 - y0) / ny
    for i in range(nx):
        for j in range(ny):
            x, y = u0 + 0.05 + i * dx, y0 + j * dy; o = 0.02 if s.r.random() > 0.03 else 0.1; s.box(x + 0.006, x + dx - 0.006, y + 0.006, y + dy - 0.006, deep - 0.04, deep - 0.02 + o, mat, 0.004); s.box(x + dx / 2 - 0.045, x + dx / 2 + 0.045, y + dy * 0.52, y + dy * 0.82, deep - 0.02 + o, deep - 0.018 + o, "label", 0); s.lathe((x + dx / 2, y + dy * 0.28, deep - 0.02 + o), (0, 0, 1), [(0, 0.006), (0.01, 0.006), (0.014, 0.011), (0.02, 0.008)], "brass", 8)
    s.box(u0, u1, 2.96, 3.02, 0, deep + 0.03, mat, 0.01); off(s)
def jar(s, x, y, z, r=0.06, h=0.18, fill="soil"): s.lathe((x, y, z), (0, 1, 0), [(0, r * 0.94), (h * rnd(s, 0.4, 0.85), r * 0.94)], fill, 12); s.lathe((x, y, z), (0, 1, 0), [(0, r), (h * 0.85, r), (h * 0.95, r * 0.75), (h, r * 0.75)], "glass_rail", 14); s.lathe((x, y + h, z), (0, 1, 0), [(0, r * 0.8), (0.02, r * 0.8)], "planks", 12)
def seed():
    s = new("gard_seed", 65, 0.9, 1.0); x0, x1, z0, z1 = -C, -0.2, -23.4, -12.4; chamber(s, x0, x1, z0, z1, 3.8, [("f", -7, -5), ("b", -7, -5)], "walnut", "plaster_warm", "plaster_warm", 1.1, "planks_pale"); drawers(s, "l", x0, -23, -12.8, 0.12, 2.9); drawers(s, "r", x1, -23, -12.8, 0.12, 2.9)
    s.box(-8, -4, 0, 0.1, -18.14, -17.36, "iron", 0.006); drawers_front(s, -8, -4, -17.3, 0.12, 1.0); s.box(-7.98, -4.02, 0.1, 1.02, -18.2, -17.34, "walnut", 0.008); s.box(-8.05, -3.95, 1.02, 1.1, -18.25, -17.22, "walnut", 0.014)
    for i in range(7): jar(s, -7.8 + i * 0.16, 1.1, -18.05, 0.06, 0.2, s.r.choice(("soil", "grain", "paint_ochre", "leaf_pale", "red")))
    s.lathe((-4.5, 1.1, -17.8), (0, 1, 0), [(0, 0.14), (0.02, 0.14), (0.04, 0.03), (0.4, 0.015)], "brass", 18); s.cyl((-4.78, 1.49, -17.8), (-4.22, 1.49, -17.8), 0.008, "brass", 8); [s.lathe((x, 1.22, -17.8), (0, 1, 0), [(0, 0.02), (0.01, 0.1), (0.03, 0.11)], "brass", 18) or s.cyl((x, 1.23, -17.8), (x, 1.49, -17.8), 0.002, "brass", 4) for x in (-4.78, -4.22)]
    s.box(-11, -8.6, 0.9, 1.0, -21.6, -20.6, "walnut", 0.012); [s.box(x - 0.05, x + 0.05, 0, 0.9, z - 0.05, z + 0.05, "walnut", 0.01) for x in (-10.85, -8.75) for z in (-21.45, -20.75)]; s.box(-10.9, -8.7, 0.2, 0.24, -21.5, -20.7, "walnut", 0.006)
    s.lathe((-9.2, 1.0, -21.1), (0, 1, 0), [(0, 0.1), (0.015, 0.1), (0.03, 0.02), (0.22, 0.02)], "iron", 14); s.box(-9.28, -9.12, 1.2, 1.23, -21.2, -21.0, "iron", 0.004); s.lathe((-9.2, 1.36, -21.02), (0, 0.9, -0.4), [(0, 0.02), (0.16, 0.03), (0.2, 0.022)], "brass", 12); [s.lathe((-10.6 + i * 0.28, 1.0, -21.2 + 0.2 * (i % 2)), (0, 1, 0), [(0, 0.08), (0.012, 0.1), (0.014, 0.09)], "paint_white", 18) or s.lathe((-10.6 + i * 0.28, 1.008, -21.2 + 0.2 * (i % 2)), (0, 1, 0), [(0, 0.07), (0.012, 0.03)], ("grain", "soil", "red", "leaf_pale")[i], 12) for i in range(4)]
    for x, z in ((-8, -17.8), (-4, -17.8), (-9.8, -21.1), (-3.2, -21), (-3.2, -14.4), (-9.6, -14.4)): pendant(s, x, 3.6, 2.35, z)
    for x, z, n in ((-3.0, -19.3, 2), (-3.7, -19.2, 1), (-3.1, -18.6, 1), (-9.9, -15.2, 2), (-10.6, -15.1, 1)):
        for k in range(n): raised_(s, 0.42 * k, lambda: s.soft(x - 0.34, x + 0.34, 0, 0.46, z - 0.3, z + 0.3, "sacking", 0.16, 0.05, 8, 0.03))
        if n == 1: s.soft(x - 0.2, x + 0.2, 0.34, 0.5, z - 0.18, z + 0.18, "grain", 0.08, 0.05, 8, 0.02)
    return s
def drawers_front(s, x0, x1, z, y0, y1):
    n = round((x1 - x0) / 0.4); w = (x1 - x0) / n
    for i in range(n):
        for j in range(3): a, b = x0 + i * w, y0 + j * (y1 - y0) / 3; s.box(a + 0.01, a + w - 0.01, b + 0.01, b + (y1 - y0) / 3 - 0.01, z - 0.04, z, "walnut", 0.006); s.box(a + w / 2 - 0.07, a + w / 2 + 0.07, b + 0.14, b + 0.2, z, z + 0.002, "label", 0); s.tube([(a + w / 2 - 0.05, b + 0.09, z), (a + w / 2 - 0.05, b + 0.08, z + 0.025), (a + w / 2 + 0.05, b + 0.08, z + 0.025), (a + w / 2 + 0.05, b + 0.09, z)], 0.005, "brass", 6, 0.01)
raised_ = B.raised
def pendant(s, x, top, y, z, mat="paint_fern"): s.cyl((x, y + 0.2, z), (x, top, z), 0.006, "iron", 6); s.lathe((x, y + 0.22, z), (0, -1, 0), [(0, 0.03), (0.03, 0.05), (0.06, 0.09), (0.18, 0.2), (0.185, 0.19)], mat, 24); s.lathe((x, y + 0.1, z), (0, -1, 0), [(0, 0.03), (0.03, 0.05), (0.07, 0.04), (0.09, 0.01)], "glow_lamp", 14)
def bunch(s, x, y, z, mat): s.cyl((x, y, z), (x, y + 0.25, z), 0.004, "bark", 4); [leaf1(s, (x, y, z), (rnd(s, -0.35, 0.35), -1, rnd(s, -0.35, 0.35)), rnd(s, 0.2, 0.4), 0.02, mat, 0.0) for _ in range(16)]
def clinic():
    s = new("gard_clinic", 66, 0.9, 1.0); x0, x1, z0, z1 = 0.2, C, -23.4, -12.4; chamber(s, x0, x1, z0, z1, 3.4, [("f", 5, 7)], "tile_green", "plaster_warm", "paint_white", 1.3, "tile_floor", 1.2, "verdigris")
    for z in (-20.6, -17.6):   # couches under linen
        [s.box(x - 0.03, x + 0.03, 0, 0.42, z + q - 0.03, z + q + 0.03, "planks", 0.006) for x in (9.7, 11.7) for q in (-0.44, 0.44)]; s.box(9.6, 11.8, 0.4, 0.48, z - 0.5, z + 0.5, "planks", 0.01); s.soft(9.63, 11.75, 0.48, 0.64, z - 0.46, z + 0.46, "mattress", 0.05); s.soft(9.62, 11.1, 0.56, 0.72, z - 0.48, z + 0.48, "sheet", 0.05, 0.012, 8, 0.006); s.soft(11.2, 11.72, 0.62, 0.76, z - 0.32, z + 0.32, "sheet", 0.05)
        s.tube([(9.4, 3.1, z - 0.9), (9.4, 3.1, z + 0.9)], 0.012, "brass", 8)
    s.at = frame((9.4, 0, -19.1), (0, 0, 1), (-1, 0, 0)); pleats(s, -0.5, 0.5, 0.9, 3.08, "curtain_teal"); off(s)
    s.box(0.2, 0.8, 0, 0.5, -22.4, -18.6, "planks", 0.01); [s.box(0.2, 0.8, y, y + 0.04, -22.4, -18.6, "planks", 0.006) for y in (0.9, 1.35, 1.8, 2.26)]; [s.box(0.2, 0.8, 0.5, 2.3, z - 0.02, z + 0.02, "planks", 0.006) for z in (-22.38, -20.5, -18.62)]
    for y in (0.5, 0.94, 1.39, 1.84):
        for i in range(17): jar(s, 0.55 + rnd(s, -0.08, 0.1), y, -22.2 + i * 0.21, rnd(s, 0.05, 0.075), rnd(s, 0.16, 0.28), s.r.choice(("soil", "leaf_pale", "fern", "grain", "bottle_amber", "bottle_green", "red"))) if abs(-22.2 + i * 0.21 + 20.5) > 0.09 else None
    s.box(3, 9, 0.87, 0.95, -13.2, -12.42, "planks", 0.012); [s.box(x - 0.04, x + 0.04, 0, 0.87, z - 0.04, z + 0.04, "iron_white", 0.006) for x in (3.1, 5, 7, 8.9) for z in (-13.1, -12.52)]; s.box(3, 9, 0.3, 0.34, -13.1, -12.5, "planks", 0.006)
    # the press, a mortar, a still
    s.box(3.5, 4.3, 0.95, 1.0, -13.05, -12.55, "iron", 0.01); [s.box(x - 0.04, x + 0.04, 1.0, 1.75, -12.86, -12.74, "iron", 0.01) for x in (3.58, 4.22)]; s.box(3.5, 4.3, 1.72, 1.84, -12.9, -12.7, "iron", 0.02); s.cyl((3.9, 1.3, -12.8), (3.9, 2.0, -12.8), 0.03, "steel", 12); s.cyl((3.6, 1.98, -12.8), (4.2, 1.98, -12.8), 0.014, "steel", 8); s.lathe((3.9, 1.0, -12.8), (0, 1, 0), [(0, 0.16), (0.26, 0.16), (0.27, 0.14)], "planks", 18); s.lathe((3.9, 1.27, -12.8), (0, 1, 0), [(0, 0.13), (0.04, 0.13)], "iron", 18)
    s.lathe((5.2, 0.95, -12.8), (0, 1, 0), [(0, 0.07), (0.02, 0.07), (0.03, 0.05), (0.06, 0.1), (0.15, 0.13), (0.15, 0.11), (0.07, 0.07)], "marble", 20); s.cyl((5.22, 1.02, -12.8), (5.36, 1.22, -12.74), 0.02, "marble", 10); s.lathe((6.5, 1.05, -12.8), (0, 1, 0), [(0, 0.05), (0.04, 0.14), (0.14, 0.18), (0.24, 0.14), (0.32, 0.06), (0.4, 0.05)], "copper", 24); s.tube([(6.5, 1.44, -12.8), (6.5, 1.6, -12.8), (7.1, 1.35, -12.8), (7.1, 1.1, -12.8)], 0.02, "copper", 10, 0.1); jar(s, 7.1, 0.95, -12.8, 0.08, 0.17, "bottle_green")
    [pot(s, 7.7 + i * 0.33, -12.8, 0.95, 0.12, 0.2) for i in range(4)]; [pot(s, 3.4 + i * 0.6, -12.8, 0.34, 0.15, 0.25, kind="leaf_pale") for i in range(9)]
    # the medical bay: its couch in wood and brass
    s.box(0.2, 0.34, 0, 2.2, -16.9, -14.3, "walnut", 0.015); s.box(0.34, 1.5, 0, 0.5, -16.8, -14.4, "walnut", 0.02); s.soft(0.4, 1.46, 0.5, 0.68, -16.75, -14.45, "hide_green", 0.06); s.box(0.33, 0.36, 1.1, 1.6, -16.0, -15.2, "glow_med", 0); s.tube([(0.34, 1.9, -15.6), (1.0, 2.1, -15.6), (1.1, 1.75, -15.6)], 0.025, "brass", 10, 0.1); s.lathe((1.1, 1.75, -15.6), (0, -1, 0), [(0, 0.05), (0.06, 0.16), (0.09, 0.16)], "brass", 24); s.lathe((1.1, 1.67, -15.6), (0, -1, 0), [(0, 0.13), (0.004, 0.13)], "glow_clinic", 18)
    for k in range(4): z = -22 + k * 1.8 + 0.4; s.cyl((2.2, 2.95, z), (8.6, 2.95, z), 0.006, "bark", 5); [bunch(s, 2.4 + i * 0.42 + rnd(s, -0.1, 0.1), 2.7, z, s.r.choice(("fern", "leaf_pale", "petal", "grain", "vine"))) for i in range(15)]
    for x, z in ((6, -21.5), (6, -16), (2.6, -18.6)): paper(s, x, 2.55, z, 3.4)
    return s
def pleats(s, u0, u1, y0, y1, mat):
    n = round((u1 - u0) / 0.07); bm = bmesh.new(); a = [bm.verts.new((u0 + (u1 - u0) * i / n, y0, 0.03 * math.sin(i * 1.9))) for i in range(n + 1)]; b = [bm.verts.new((u0 + (u1 - u0) * i / n, y1, 0.02 * math.sin(i * 1.9))) for i in range(n + 1)]
    [bm.faces.new((a[i], a[i + 1], b[i + 1], b[i])) for i in range(n)]; s.add(bm, mat, 0)
def paper(s, x, y, z, top, r=0.26, h=0.5):
    """A paper lantern on a cord."""
    s.cyl((x, y + h / 2, z), (x, top, z), 0.005, "iron", 5); s.lathe((x, y - h / 2, z), (0, 1, 0), [(h * t, r * (0.35 + 0.65 * math.sin(math.pi * t) ** 0.6)) for t in [i / 12 for i in range(13)]], "glow_paper", 24); [s.lathe((x, y - h / 2 + h * t - 0.003, z), (0, 1, 0), [(0, r * (0.35 + 0.65 * math.sin(math.pi * t) ** 0.6) + 0.003), (0.005, r * (0.35 + 0.65 * math.sin(math.pi * t) ** 0.6) + 0.003)], "planks", 24) for t in (0.02, 0.25, 0.5, 0.75, 0.98)]
TEA = ((-2.6, 14.6), (-2.6, 18.0), (-2.6, 21.4), (-9.6, 14.6), (-10.4, 17.5))
def tea():
    s = new("gard_tea", 67, 0.9, 1.0); x0, x1, z0, z1 = -C, -0.2, 12.4, 23.4; chamber(s, x0, x1, z0, z1, 3.4, [("f", -7, -5), ("b", -7, -5)], "planks_pale", "plaster_warm", "plaster_warm", 0.95, "planks_pale", cap="walnut")
    for x0_, x1_, z0_, z1_ in ((-4.6, -0.5, 13.0, 22.8), (-11.6, -8.0, 13.0, 18.9)):   # woven mats, bound in green
        nx, nz = round((x1_ - x0_) / 1.0), round((z1_ - z0_) / 1.96); dx, dz = (x1_ - x0_) / nx, (z1_ - z0_) / nz; [s.box(x0_ + i * dx + 0.004, x0_ + (i + 1) * dx - 0.004, -0.01, 0.014, z0_ + j * dz + 0.004, z0_ + (j + 1) * dz - 0.004, "matting", 0.003) or [s.box(a, a + 0.035, -0.01, 0.0155, z0_ + j * dz + 0.004, z0_ + (j + 1) * dz - 0.004, "paint_fern", 0) for a in (x0_ + i * dx + 0.005, x0_ + (i + 1) * dx - 0.04)] for i in range(nx) for j in range(nz)]
    for x, z in TEA:
        s.box(x - 0.45, x + 0.45, 0.44, 0.5, z - 0.45, z + 0.45, "walnut", 0.014); [s.box(x + a - 0.03, x + a + 0.03, 0, 0.44, z + b - 0.03, z + b + 0.03, "walnut", 0.008) for a in (-0.38, 0.38) for b in (-0.38, 0.38)]; paper(s, x, 1.95, z, 3.4)
        for q in (-1, 1): s.soft(x - 0.28, x + 0.28, 0.16, 0.32, z + q * 0.95 - 0.26, z + q * 0.95 + 0.26, "cushion", 0.07, 0.02); s.box(x - 0.27, x + 0.27, 0, 0.17, z + q * 0.95 - 0.25, z + q * 0.95 + 0.25, "walnut", 0.01)
        s.lathe((x + 0.08, 0.5, z), (0, 1, 0), [(0, 0.06), (0.02, 0.085), (0.07, 0.085), (0.1, 0.05), (0.11, 0.015), (0.125, 0.015)], "terracotta", 18); s.tube([(x + 0.16, 0.54, z), (x + 0.21, 0.57, z), (x + 0.23, 0.6, z)], 0.01, "terracotta", 7, 0.02); [s.lathe((x + a, 0.5, z + b), (0, 1, 0), [(0, 0.022), (0.04, 0.034), (0.042, 0.03), (0.02, 0.02)], "paint_white", 14) for a, b in ((-0.15, 0.22), (-0.1, -0.25))]
    s.box(-10.98, -7.62, 0, 0.98, 19.62, 20.28, "walnut", 0.01); s.box(-11.05, -7.55, 0.98, 1.05, 19.5, 20.35, "walnut", 0.014); [s.box(-10.9 + i * 0.13, -10.83 + i * 0.13, 0.06, 0.95, 19.59, 19.625, "planks", 0.005) for i in range(25)]
    s.lathe((-8.2, 1.05, 19.95), (0, 1, 0), [(0, 0.15), (0.03, 0.17), (0.2, 0.17), (0.28, 0.1), (0.3, 0.04), (0.34, 0.04)], "iron", 24); s.tube([(-8.36, 1.22, 19.95), (-8.36, 1.5, 19.95), (-8.04, 1.5, 19.95), (-8.04, 1.22, 19.95)], 0.01, "iron", 8, 0.1); [s.lathe((-10.7 + i * 0.1, 1.05, 20.1), (0, 1, 0), [(0, 0.03), (0.06, 0.042), (0.062, 0.036)], "paint_white", 12) for i in range(9)]
    s.box(-12, -7.2, 0, 0.9, 22.7, 23.4, "walnut", 0.01); s.box(-12, -7.2, 0.9, 2.6, 23.2, 23.4, "walnut", 0.01); [s.box(-12, -7.2, y, y + 0.04, 22.8, 23.4, "walnut", 0.006) for y in (0.9, 1.3, 1.7, 2.1, 2.56)]
    for y in (0.94, 1.34, 1.74, 2.14): [s.lathe((-11.8 + i * 0.24, y, 23.05), (0, 1, 0), [(0, 0.08), (0.2 + 0.05 * (i % 3), 0.085), (0.22 + 0.05 * (i % 3), 0.06), (0.25 + 0.05 * (i % 3), 0.06), (0.26 + 0.05 * (i % 3), 0.01)], s.r.choice(("terracotta", "paint_fern", "copper", "paint_white", "iron")), 14) for i in range(20)]
    s.at = frame((x1, 0, 0), (0, 0, 1), (-1, 0, 0)); [ring(s, 13 + i * 2.1, 14.9 + i * 2.1, 1.1, 3.0, 0.05, 0.01, 0.05, "walnut", 0.006) or s.box(13.05 + i * 2.1, 14.85 + i * 2.1, 1.15, 2.95, 0.015, 0.02, "screen_paper", 0) or [s.box(13 + i * 2.1 + k * 0.38 - 0.008, 13 + i * 2.1 + k * 0.38 + 0.008, 1.15, 2.95, 0.02, 0.035, "walnut", 0) for k in (1, 2, 3, 4)] or [s.box(13.05 + i * 2.1, 14.85 + i * 2.1, 1.15 + k * 0.36 - 0.008, 1.15 + k * 0.36 + 0.008, 0.02, 0.035, "walnut", 0) for k in (1, 2, 3, 4)] for i in range(5)]; off(s); return s
def credit():
    s = new("gard_credit", 68, 0.9, 1.0); x0, x1, z0, z1 = 0.2, C, 12.4, 23.4; chamber(s, x0, x1, z0, z1, 3.4, [("b", 5, 7)], "walnut", "paint_fern", "paint_ivory", 1.1, "planks_pale", cap="verdigris")
    s.box(6.8, 9.2, 0, 1.12, 16.04, 16.96, "walnut", 0.012); s.box(6.72, 9.28, 1.12, 1.2, 15.96, 17.06, "marble", 0.012); [ring(s, 6.86 + i * 0.77, 7.6 + i * 0.77, 0.14, 1.04, 0.07, 16.95, 16.985, "walnut", 0.005) for i in range(3)]; s.lathe((7.2, 1.2, 16.4), (0, 1, 0), [(0, 0.07), (0.015, 0.07), (0.03, 0.02), (0.3, 0.014)], "brass", 16); s.lathe((7.08, 1.52, 16.4), (1, 0, 0), [(0, 0.04), (0.01, 0.055), (0.22, 0.055), (0.23, 0.04)], "lamp_green", 18); s.box(8.2, 8.8, 1.2, 1.215, 16.35, 16.75, "label", 0.002); s.box(8.0, 8.5, 1.2, 1.5, 16.1, 16.14, "plastic", 0.01)
    for x in (6.6, 8.8): s.soft(x, x + 0.6, 0.3, 0.46, 18.3, 18.9, "hide_green", 0.06, 0.02); s.soft(x, x + 0.6, 0.46, 1.0, 18.78, 18.9, "hide_green", 0.05, 0.02); [s.cyl((x + a, 0, 18.3 + b), (x + a, 0.32, 18.3 + b), 0.018, "brass", 8) for a in (0.06, 0.54) for b in (0.06, 0.54)]
    u0, u1 = on(s, "l", x0, 13, 19); s.box(u0, u1, 0, 2.4, 0, 0.55, "walnut", 0.01)
    for i in range(10):
        for j in range(5): a = u0 + 0.03 + i * 0.594; s.box(a, a + 0.58, 0.1 + j * 0.45, 0.52 + j * 0.45, 0.55, 0.575, "walnut", 0.008); s.box(a + 0.2, a + 0.38, 0.36 + j * 0.45, 0.44 + j * 0.45, 0.575, 0.578, "label", 0); s.lathe((a + 0.29, 0.25 + j * 0.45, 0.575), (0, 0, 1), [(0, 0.012), (0.02, 0.016), (0.03, 0.01)], "brass", 8)
    u0, u1 = on(s, "r", x1, 13, 22); s.box(u0, u1, 0, 0.9, 0, 0.8, "walnut", 0.01); s.box(u0, u1, 2.3, 2.4, 0, 0.8, "walnut", 0.01); [s.box(x - 0.03, x + 0.03, 0.9, 2.3, 0, 0.8, "walnut", 0.006) for x in [u0 + 0.03 + k * (u1 - u0 - 0.06) / 4 for k in range(5)]]; [s.box(u0, u1, y, y + 0.03, 0, 0.6, "walnut", 0.005) for y in (1.35, 1.8)]
    for y in (0.9, 1.38, 1.83):
        x = u0 + 0.1
        while x < u1 - 0.2: w = rnd(s, 0.035, 0.08); s.box(x, x + w, y, y + rnd(s, 0.26, 0.38), 0.1, 0.38, s.r.choice(("hide_oxblood", "hide_green", "paint_navy", "paint_fern", "walnut")), 0.005); x += w + (0.004 if s.r.random() < 0.92 else 0.3)
    off(s); [pendant(s, x, 3.2, 2.3, z) for x, z in ((8, 16.5), (4, 15), (4, 20.5), (9.6, 20.5))]; s.box(5.6, 10.4, 0.0, 0.012, 14.6, 19.6, "rug_c", 0.002); s.box(5.8, 10.2, 0.0, 0.014, 14.8, 19.4, "rug", 0.002); return s

# ---------------------------------------------------------------- a bay
def bay():
    def walls(s, p):
        for side, at, a, b, door in (("l", -12, -16, 16, None), ("r", 16, -16, 16, True), ("f", -16, -12, 16, None), ("b", 16, -12, 16, None)):
            u0, u1 = on(s, side, at, a, b); W = B.HOLES if door else []; clad(s, u0, u1, 0.22, 3.5, "brick_lime", 4.0, 3.3, W, 0.0, 0.02, 0.0); band(s, u0, u1, 0, 0.22, 0.06, "concrete_dark", 0.008, W); band(s, u0, u1, 3.5, 3.9, 0.06, "paint_fern", 0.01); clad(s, u0, u1, 3.9, 10.6, "corr_white", 2.8, 3.35, (), 0.01, 0.03, 0.004, wear=0.6); band(s, u0, u1, 7.2, 7.4, 0.12, "iron_white", 0.01)
            for y, r, m in ((9.5, 0.16, "verdigris"), (9.95, 0.07, "copper")): s.cyl((u0, y, 0.3), (u1, y, 0.3), r, m, 16); [flange(s, (u0 + 2 + i * 4, y, 0.3), (1, 0, 0), r, "iron", 8) for i in range(int((u1 - u0) / 4))]
            for q in (0.06, 0.3, 0.72, 0.94): x = u0 + (u1 - u0) * q; climber(s, x, 0.1 if not W else 3.9, rnd(s, 4.5, 7.5), rnd(s, 0.8, 1.3), z=0.07, n=420)
        off(s)
    def extra(s, p):
        for x in (-10.6, 12.5): [trail(s, x + rnd(s, -0.15, 0.15), 10.1, -15 + i * 1.5 + rnd(s, -0.5, 0.5), rnd(s, 0.5, 2.2)) for i in range(21)]
        for x in (-4.5, 0, 4.5): s.box(x - 1.6, x + 1.6, 8.4, 8.46, -15.6, -14.6, "iron_white", 0.01); [s.cyl((x + a, 8.46, -15.1), (x + a, 11, -15.1), 0.01, "iron", 5) for a in (-1.5, 1.5)]; [plant(s, x - 1.3 + i * 0.65, 8.46, -15.1, 0.9, "fern", 12) for i in range(5)]; [trail(s, x - 1.5 + i * 0.5, 8.42, -14.6, rnd(s, 0.5, 1.8)) for i in range(7)]
    return B.bay("gard_bay", 69, {**PAL, "walls": walls}, extra)

# ---------------------------------------------------------------- outside
def outer():
    s = new("gard_out", 70, 7.0, 4.0); sk = X.skin; k = dict(lit=0.12, deep=0.5); W = [(-54, -22.4), (22.4, 54)]; spots = [(-38.4, -16.2, 0), (-38.4, 16.2, 0), (38.4, -16.2, 2), (38.4, 16.2, 2), (0, -49.8, 3), (0, 49.8, 1)]
    def spin(x, z, q): return [(x, z), (z, -x), (-x, -z), (-z, x)][q]
    def pad(cx, cz, q): a, b = spin(-13, -15, q), spin(13, 17, q); return (cx + min(a[0], b[0]), cx + max(a[0], b[0]), cz + min(a[1], b[1]), cz + max(a[1], b[1]))
    pads = [pad(*q) for q in spots]; boxes = [(-54, -22.4, -33.4, 33.4), (22.4, 54, -33.4, 33.4), (-18, 18, -65, -33.8), (-18, 18, 33.8, 65)]
    for x0, x1, z0, z1 in boxes:
        X.deckplate(s, x0, x1, z0, z1, 14.9, "hull_bone", 5.0, pads); X.deckplate(s, x0, x1, z0, z1, -8, "hull_bone", 7.0, (), False); ring_(s, x0 - 0.3, x1 + 0.3, z0 - 0.3, z1 + 0.3, 0.8, 14.0, 15.1, "hull_sage", 0.1)
        for sd, at, a, b in (("r", x0, z0, z1), ("l", x1, z0, z1), ("b", z0, x0, x1), ("f", z1, x0, x1)): arcade(s, sd, at, a, b)
    off(s)
    # the ring of glass: pitched roofs over the four halls, and the ring's sides between the bays
    ring_(s, -22.4, 22.4, -33.8, 33.8, 0.5, 4.6, 6.0, "hull_sage", 0.08); s.box(-22.2, 22.2, -13.6, -0.4, -33.6, 33.6, "hull_bone", 0.1); ring_(s, -22.5, 22.5, -33.9, 33.9, 0.4, -3.6, -2.2, "hull_sage", 0.08); ring_(s, -22.5, 22.5, -33.9, 33.9, 0.4, -9.6, -8.6, "hull_sage", 0.08)
    for q in (-1, 1):
        outroof(s, frame((q * 12.2, 0, 0), (0, 0, -q), (q, 0, 0)), -33.8, 33.8, 10.2, 6.0, 9.6); outroof(s, frame((0, 0, q * 23.6), (q, 0, 0), (0, 0, q)), -12.2, 12.2, 10.2, 6.0, 9.6)
        for sd, at, a, b in (("f" if q > 0 else "b", q * 33.8, 18, 22.4), ("f" if q > 0 else "b", q * 33.8, -22.4, -18)): u0, u1 = on(s, sd, at, a, b); s.box(u0, u1, 0.4, 4.6, -0.3, 0.02, "win_day_out", 0); [s.box(u0 + i * (u1 - u0) / 3 - 0.08, u0 + i * (u1 - u0) / 3 + 0.08, 0.4, 4.6, 0, 0.2, "hull_trim", 0.02) for i in range(4)]
    off(s); X.deckplate(s, -12.2, 12.2, -23.6, 23.6, 6.6, "hull_bone", 3.4, [(-12.1, 12.1, -12.1, 12.1)]); ring_(s, -12.6, 12.6, -12.6, 12.6, 1.0, 6.2, 9.6, "hull_sage", 0.1); vault(s, 12.4, 9.5, 8.6, 10, 8, "win_day_out", 0.16, 2.0, "hull_trim")
    s.lathe((0, 18.1, 0), (0, 1, 0), [(0, 2.9), (0.4, 2.9), (0.5, 2.4), (3.2, 2.4), (3.4, 2.9), (3.8, 2.6), (5.6, 0.3), (7.2, 0.08)], "hull_trim", 20); [s.box(math.cos(a) * 2.42 - 0.3, math.cos(a) * 2.42 + 0.3, 18.9, 21.0, math.sin(a) * 2.42 - 0.3, math.sin(a) * 2.42 + 0.3, "win_day_out", 0.1) for a in [math.tau * i / 10 for i in range(10)]]
    # the spine: water tanks, then the mirrors spread like petals below to turn the sunlight up into the glass
    for j in range(3):
        for i in range(6): a = math.tau * (i + 0.5 * j) / 6; s.lathe((math.cos(a) * 4.8, -15.5 - j * 12, math.sin(a) * 4.8), (0, -1, 0), [(0, 1.6), (0.6, 2.9), (2, 3.4), (8, 3.4), (9.4, 2.9), (10, 1.6)], "hull_bone", 24)
        s.lathe((0, -14 - j * 12, 0), (0, -1, 0), [(0, 8.6), (0.2, 8.8), (0.9, 8.8), (1.1, 8.6)], "hull_sage", 36)
    s.lathe((0, -13, 0), (0, -1, 0), [(0, 3), (49, 3)], "hull_trim", 20); s.lathe((0, -50, 0), (0, -1, 0), [(0, 5), (0.5, 8.6), (3, 8.6), (6, 6), (11, 2), (12, 0.4)], "hull_bone", 36)
    for k in range(8):
        a = math.tau * (k + 0.5) / 8; c, d = math.cos(a), math.sin(a); side = V((-d, 0, c)); P = lambda r, e=0.0, y=0.0: V((c * r, -50 + (r - 34) / 22 * 5.5 - 2.5 + y, d * r)) + side * e
        for e in (-1.6, 1.6): s.tube([P(8, e), P(60, e * 0.8), P(126, e * 0.4)], 0.28, "hull_trim", 8, 0)
        s.tube([P(8, 0, -2.6), P(60, 0, -2.0), P(126, 0, -1)], 0.28, "hull_trim", 8, 0)
        for i in range(26): r = 10 + i * 4.5; s.cyl(P(r, -1.6 * (1 - r / 210)), P(r + 4.5, 1.6 * (1 - r / 210)), 0.13, "hull_trim", 5); s.cyl(P(r, 1.6 * (1 - r / 210)), P(r + 2.2, 0, -2.4 * (1 - r / 220)), 0.13, "hull_trim", 5)
        for j in range(5):
            r = 34 + j * 22; w = 11 + j * 1.6; n = (V((0, 14, 0)) - P(r)).normalized() + V((0, 1.3, 0)); n.normalize(); s.at = facing(P(r, 0, 2.2), n); R = w * 0.98
            for u in (-1, 0, 1):   # seven hexagons to a dish
                for v in ((-0.5, 0.5) if u else (-1, 0, 1)): h = R * 0.36; x, y = u * h * 1.5, v * h * 1.732; s.prism([(x + (h - 0.12) * math.cos(t), y + (h - 0.12) * math.sin(t)) for t in [math.tau * i / 6 for i in range(6)]], -0.12, 0.1, "mirror_sun", 0.04); s.prism([(x + (h * 0.8) * math.cos(t), y + (h * 0.8) * math.sin(t)) for t in [math.tau * i / 6 for i in range(6)]], -0.4, -0.1, "hull_bone", 0.05)
            s.lathe((0, 0, -2.4), (0, 0, 1), [(0, 0.6), (2.1, 0.9)], "hull_trim", 12); off(s)
    return s
def arcade(s, side, at, a, b):
    """The side of a bay block: smooth bone panels, and tall round-headed windows with something green behind them."""
    u0, u1 = on(s, side, at, a, b); n = max(2, round((u1 - u0) / 7.2)); w = (u1 - u0) / n; s.box(u0, u1, -8, 14.2, -0.7, -0.4, "hull_back", 0)
    for y0, y1, z in ((-8, -4.6, 0.0), (-4.5, -3.2, 0.25), (-3.1, -2.4, 0.0), (12.0, 14.2, 0.0)):
        for i in range(n): s.box(u0 + i * w + 0.04, u0 + (i + 1) * w - 0.04, y0, y1 - 0.05, -0.5, z, "hull_sage" if z else "hull_bone", 0.04)
    for i in range(n):
        m = u0 + (i + 0.5) * w; R = 1.55; arch = [(R * math.cos(t), 8.6 + R * math.sin(t)) for t in [math.pi * k / 12 for k in range(13)]]; c = [(m + x, y) for x, y in arch]; l, r_ = m - w / 2 + 0.04, m + w / 2 - 0.04
        s.box(l, m - R, -2.4, 11.95, -0.5, -0.05, "hull_bone", 0.04); s.box(m + R, r_, -2.4, 11.95, -0.5, -0.05, "hull_bone", 0.04)
        for p, q in zip(c, c[1:]): s.prism([q, p, (p[0], 11.95), (q[0], 11.95)], -0.5, -0.05, "hull_bone", 0)
        dark = s.r.random() < 0.25; s.prism([(m - R, -2.3), (m + R, -2.3)] + c, -0.5, -0.36, "port" if dark else "win_day_out", 0)
        s.tube([(m - R, -2.3, 0)] + [(x, y, 0) for x, y in c[::-1]] + [(m + R, -2.3, 0)], 0.2, "hull_sage", 8, 0); s.box(m - 0.07, m + 0.07, -2.3, 10.1, -0.4, -0.1, "hull_trim", 0); [s.box(m - R, m + R, y - 0.06, y + 0.06, -0.4, -0.12, "hull_trim", 0) for y in (0.4, 3.1, 5.8, 8.5)]
        if not dark: [s.lathe((m + rnd(s, -1.3, 1.3), -2.3 + k * 2.7 + 0.1, -0.33), (0, 1, 0), [(0, 0.1), (0.3, rnd(s, 0.3, 0.6)), (rnd(s, 0.8, 1.7), 0.05)], "leaf_dark", 6) for k in range(4) for _ in range(3)]
        s.box(u0 + i * w - 0.25, u0 + i * w + 0.25, -8, 14.2, -0.3, 0.45, "hull_bone", 0.08)
    off(s)
def outroof(s, base, u0, u1, w, y0, y1):
    s.at = base; m = w / 2; n = round((u1 - u0) / 3.2); d = (u1 - u0) / n
    for q in (0, 1):
        W = lambda u, t: (u, y0 + (y1 - y0) * t, m * t if q == 0 else w - m * t)
        for i in range(n):
            for k in (0, 1): c = [W(u0 + i * d, k / 2), W(u0 + (i + 1) * d, k / 2), W(u0 + (i + 1) * d, k / 2 + 0.5), W(u0 + i * d, k / 2 + 0.5)]; sheet(s, c[::-1] if q == 0 else c, "win_day_out" if s.r.random() < 0.93 else "hull_bone")
        for i in range(n + 1): bar_(s, W(u0 + i * d, 0), W(u0 + i * d, 1), 0.12, "hull_trim")
        bar_(s, W(u0, 0.5), W(u1, 0.5), 0.07, "hull_trim")
    s.box(u0, u1, y1 - 0.15, y1 + 0.25, m - 0.25, m + 0.25, "hull_sage", 0.04); off(s)

# ---------------------------------------------------------------- what the client scatters over beds, water and trays
def wheat():
    s = new("pl_wheat", 80, 0.8, 0.5); r = s.r
    for _ in range(20):
        x, z = r.uniform(-0.26, 0.26), r.uniform(-0.26, 0.26); h = r.uniform(0.75, 1.05); a = r.uniform(0, 6.28); t = V((math.cos(a) * 0.12, 0, math.sin(a) * 0.12)); p = V((x, 0, z)); e = p + V((0, h, 0)) + t; m = p.lerp(e, 0.5) - t * 0.2; s.tube([p, m, e], 0.0045, "straw", 3, 0)
        for k in range(2): b = a + r.uniform(-2, 2); blade(s, p.lerp(e, r.uniform(0.1, 0.5)), (math.cos(b), 1.4, math.sin(b)), r.uniform(0.25, 0.4), 0.008, 0.7, "straw" if r.random() < 0.6 else "grass", 3, 0.1)
        d = (t * 2.2 + V((0, 0.13, 0))).normalized(); s.lathe(e - d * 0.02, d, [(0, 0.003), (0.02, 0.0075), (0.06, 0.0075), (0.1, 0.002)], "grain", 5)
        for k in range(3): blade(s, e + d * 0.06, d + V((r.uniform(-0.3, 0.3), 0, r.uniform(-0.3, 0.3))), 0.12, 0.0013, 0.1, "straw", 1, 0)
    return s
def rice():
    s = new("pl_rice", 81, 0.8, 0.5)
    for _ in range(30): a = s.r.uniform(0, 6.28); blade(s, (s.r.uniform(-0.05, 0.05), 0, s.r.uniform(-0.05, 0.05)), (math.cos(a), s.r.uniform(1.6, 4), math.sin(a)), s.r.uniform(0.45, 0.8), 0.009, s.r.uniform(0.2, 0.6), "grass", 4, 0.15)
    return s
def vine():
    """A metre of tomatoes on a trellis, along z, 1.9 m tall."""
    s = new("pl_vine", 82, 0.8, 0.5); r = s.r
    for k in range(2):
        z = -0.25 + k * 0.5; pts = [(r.uniform(-0.04, 0.04), y * 0.2, z + r.uniform(-0.06, 0.06)) for y in range(11)]; s.tube(pts, 0.009, "grass", 5, 0)
        for p in pts[1:]:
            for _ in range(5):
                a = r.uniform(0, 6.28); d = V((math.cos(a), r.uniform(-0.1, 0.5), math.sin(a))); L = r.uniform(0.2, 0.34)
                for q in (0.4, 0.7, 1.0): e = V(p) + d.normalized() * L * q; [blade(s, e, d + V((-d.z, 0, d.x)) * w, L * 0.42, 0.03, 0.4, "vine", 2, 0.2) for w in ((-1, 1) if q < 1 else (0,))]
            if r.random() < 0.6:
                a = r.uniform(0, 6.28); c = V(p) + V((math.cos(a) * 0.14, -0.05, math.sin(a) * 0.14)); [s.lathe(c + V((r.uniform(-0.04, 0.04), -0.05 * j, r.uniform(-0.04, 0.04))), (0, 1, 0), [(0, 0.008), (0.008, 0.024), (0.028, 0.031), (0.046, 0.025), (0.052, 0.008)], "tomato" if r.random() < 0.7 else "tomato2", 9) for j in range(4)]
    return s
def sprout():
    """A tray's worth of seedlings, 0.9 m by 0.4."""
    s = new("pl_sprout", 83, 0.8, 0.4)
    for i in range(12):
        for j in range(5):
            x, z = -0.42 + i * 0.076 + s.r.uniform(-0.01, 0.01), -0.17 + j * 0.085; h = s.r.uniform(0.03, 0.1); [blade(s, (x, h * 0.3, z), (math.cos(t), 1.1, math.sin(t)), h * 1.1, 0.014, 0.4, "leaf_pale" if s.r.random() < 0.4 else "grass", 2, 0.2) for t in [s.r.uniform(0, 1) + k * 2.1 for k in range(3)]]
    return s
def cabbage():
    s = new("pl_cabbage", 84, 0.8, 0.5)
    for i in range(26): t = i / 26; a = i * 2.4; blade(s, (0, 0.03, 0), (math.cos(a) * (0.25 + 0.75 * t), 1.3 - 1.0 * t, math.sin(a) * (0.25 + 0.75 * t)), 0.14 + 0.14 * t, 0.06 + 0.035 * t, 0.2 - 0.5 * (1 - t), "leaf_pale" if t < 0.4 else "cabbage", 3, 0.4)
    return s

ROOMS = {"gard_west", "gard_east", "gard_north", "gard_south", "gard_court", "gard_seed", "gard_clinic", "gard_tea", "gard_credit"}
ALL = {"gard_west": lambda: ringhall("gard_west", 61, False), "gard_east": lambda: ringhall("gard_east", 62, True), "gard_north": lambda: crosshall("gard_north", 71, False), "gard_south": lambda: crosshall("gard_south", 72, True), "gard_court": court, "gard_tree": tree, "gard_seed": seed, "gard_clinic": clinic, "gard_tea": tea, "gard_credit": credit, "gard_bay": bay, "gard_out": outer,
    "gard_leaf": lambda: leaf("gard_leaf", 1.0, 2.5, "iron_white", "glass_frost", "paint_fern"), "gard_shutter": lambda: B.shutter("gard_shutter", "paint_fern"), "pl_wheat": wheat, "pl_rice": rice, "pl_vine": vine, "pl_sprout": sprout, "pl_cabbage": cabbage}
