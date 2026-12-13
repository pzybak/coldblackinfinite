"""The Warren: housing packed into a station until nothing more would fit. Every flat was finished by whoever lives in it, so no two match. Sizes follow sim/Warren.cs."""
from station import *
import harbour as B, exchange as X
WX, WZ, LX, OX, OZ, EZ, G1, G2, TOP, GAL = 7.0, 12.0, 13.0, 18.0, 30.0, 24.6, 3.4, 6.8, 30.0, 1.6
TREAD, STEPS = 0.28, 14
PAL = dict(deck="concrete_dark", plate="dplate", low="tile_jade", high="corr_tin", belt="paint_lacquer", line="iron", dark="plate", pier="paint_teal2", crane="paint_ochre", frame="plate")
def new(name, seed, limit=1.5, reach=1.1): s = Set(name, seed); s.limit, s.reach = limit, reach; return s
def rnd(s, a, b): return s.r.uniform(a, b)
def hol(side, *hs): return [(min(along(side, a), along(side, b)), max(along(side, a), along(side, b)), c, d) for a, b, c, d in hs]

WALLS = ["tile_jade", "tile_jade", "tile_pink", "tile_bone", "tile_bone", "concrete_dark", "concrete_dark", "render_green", "render_blue", "render_cream", "render_cream", "brick_dark", "corr_tin", "paint_teal2"]
LIT = ["flat_warm", "flat_warm", "flat_warm", "flat_warm2", "flat_warm2", "flat_white", "flat_teal", "flat_pink", "flat_tv"]
CLOTHS = ["cloth_wine", "cloth_steel", "cloth_canvas", "cloth_pale", "cloth_sea", "cloth_rust", "sheet", "sheet", "cloth_leaf", "cloth_signal", "cloth_navy"]
PLAS = ["plastic_red", "plastic_blue", "plastic_green", "plastic_white", "plastic_yellow"]

# ---------------------------------------------------------------- small things, all in a wall frame: x along, y up, z out
def wire(s, a, b, sag, r=0.008, mat="rubber", n=8, sides=5):
    a, b = V(a), V(b); s.tube([a.lerp(b, i / n) + V((0, -sag * 4 * (i / n) * (1 - i / n), 0)) for i in range(n + 1)], r, mat, sides, 0)
def bundle(s, a, b, k=5, sag=0.15, spread=0.06, r=0.011):
    """Cables somebody ran, and somebody else ran after them."""
    for i in range(k): j = V((rnd(s, -spread, spread), rnd(s, -spread, spread), rnd(s, -spread, spread))); wire(s, V(a) + j, V(b) + j * rnd(s, 0.2, 1.4), sag * rnd(s, 0.4, 1.7), r * rnd(s, 0.6, 1.5), s.r.choice(["rubber", "rubber", "plastic", "cable_red", "pipe_grey"]))
def lamp_tube(s, x0, x1, y, z, glow="glow_tube"):
    s.box(x0, x1, y, y + 0.05, z - 0.04, z + 0.04, "paint_cream2", 0.006); s.cyl((x0 + 0.04, y - 0.02, z), (x1 - 0.04, y - 0.02, z), 0.016, glow, 8); [s.box(x - 0.02, x + 0.02, y - 0.04, y, z - 0.03, z + 0.03, "plastic", 0.003) for x in (x0 + 0.03, x1 - 0.03)]
def aircon(s, x, y, z, w=0.72, h=0.5, d=0.34):
    """An air conditioner on two brackets, dripping."""
    m = s.r.choice(["paint_cream2", "paint_cream2", "plastic_white", "paint_grey"]); s.box(x - w / 2, x + w / 2, y, y + h, z, z + d, m, 0.012, wear=0.5); s.louvres(x - w / 2 + 0.05, x + w / 2 - 0.05, y + 0.05, y + h - 0.05, z + d, "plastic", 0.04, 0.012); [s.box(x + q * w * 0.36 - 0.015, x + q * w * 0.36 + 0.015, y - 0.16, y, z - 0.02, z + d, "iron", 0.002) for q in (-1, 1)]; s.tube([(x + w * 0.4, y + 0.04, z + 0.1), (x + w * 0.4, y - 0.2, z + 0.06), (x + w * 0.45, y - rnd(s, 0.5, 1.2), z + 0.02)], 0.009, "pipe_grey", 6, 0.05)
def cage(s, x0, x1, y0, y1, z, d, mat="cage", pitch=0.17):
    """Bars over a window, with a floor to keep things on."""
    e = z + d
    for y in (y0, y0 + (y1 - y0) * 0.5, y1): s.box(x0, x1, y - 0.012, y + 0.012, e - 0.012, e + 0.012, mat, 0); [s.box(x - 0.012, x + 0.012, y - 0.012, y + 0.012, z, e, mat, 0) for x in (x0, x1)]
    n = max(2, round((x1 - x0) / pitch)); [s.box(x0 + (x1 - x0) * i / n - 0.006, x0 + (x1 - x0) * i / n + 0.006, y0, y1, e - 0.006, e + 0.006, mat, 0) for i in range(n + 1)]; m = max(1, round(d / pitch))
    for i in range(1, m): q = z + d * i / m; [s.box(x - 0.006, x + 0.006, y0, y1, q - 0.006, q + 0.006, mat, 0) for x in (x0, x1)]
    s.box(x0, x1, y0 - 0.02, y0 - 0.005, z, e, "corr_tin", 0)
def clutter(s, x0, x1, y, z, d):
    """What people keep outside their windows."""
    x = x0 + 0.08
    while x < x1 - 0.2:
        k = s.r.random(); w = rnd(s, 0.14, 0.3)
        if k < 0.3: s.lathe((x + w / 2, y, z + d * 0.5), (0, 1, 0), [(0, 0.06), (0.14, 0.085), (0.15, 0.085)], "terracotta", 10); [s.tube([(x + w / 2, y + 0.13, z + d * 0.5), (x + w / 2 + rnd(s, -0.12, 0.12), y + rnd(s, 0.2, 0.42), z + d * 0.5 + rnd(s, -0.1, 0.1))], 0.018, "leaf_dark", 4, 0) for _ in range(5)]
        elif k < 0.6: s.box(x, x + w, y, y + rnd(s, 0.1, 0.34), z + 0.05, z + d * 0.85, s.r.choice(["cardboard", "cardboard"] + PLAS), 0.006)
        elif k < 0.8: s.lathe((x + w / 2, y, z + d * 0.5), (0, 1, 0), [(0, 0.1), (0.01, 0.11), (0.22, 0.13), (0.23, 0.12)], s.r.choice(PLAS), 12)
        x += w + rnd(s, 0.03, 0.2)
def rag(s, x, y, z, w, h, mat):
    """One piece of washing hung from y."""
    bm = bmesh.new(); g = []; k = rnd(s, 0, 9)
    for j in range(5):
        for i in range(5): u, t = i / 4, j / 4; g.append(bm.verts.new((x + (u - 0.5) * w * (1 - 0.08 * t), y - h * t, z + 0.03 * math.sin(u * 7 + k) * (0.3 + t))))
    for j in range(4):
        for i in range(4): p = j * 5 + i; f = [g[p], g[p + 5], g[p + 6], g[p + 1]]; bm.faces.new(f)
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.008); s.add(bm, mat)
def washing(s, a, b, n=6):
    """A line across from a to b with clothes on it."""
    a, b = V(a), V(b); wire(s, a, b, 0.12, 0.006, "sheet"); keep = s.at; d = (b - a).normalized(); L = (b - a).length; s.at = keep @ frame(a, d, d.cross(V((0, 1, 0))))
    x = rnd(s, 0.3, 0.8)
    while x < L - 0.5 and n > 0: w, h = s.r.choice([(0.5, 0.62), (0.36, 0.8), (0.8, 0.7), (0.3, 0.34), (0.95, 1.1)]); y = -0.48 * (x / L) * (1 - x / L); rag(s, x + w / 2, y, 0, w, h, s.r.choice(CLOTHS)); x += w + rnd(s, 0.06, 0.6); n -= 1
    s.at = keep
def downpipe(s, x, y0, y1, z=0.08, r=0.05, mat=None):
    mat = mat or s.r.choice(["pipe_grey", "pipe_grey", "rusty", "pipe"]); s.cyl((x, y0, z), (x, y1, z), r, mat, 10, 0); y = y0 + rnd(s, 0.6, 1.6)
    while y < y1 - 0.3: s.lathe((x, y, z), (0, 1, 0), [(0, r + 0.001), (0.004, r + 0.012), (0.08, r + 0.012), (0.084, r + 0.001)], mat, 10); s.box(x - 0.012, x + 0.012, y + 0.12, y + 0.15, 0, z, "iron", 0); y += rnd(s, 1.8, 2.6)
def pane(s): return s.r.choice(LIT) if s.r.random() < 0.62 else "win_dark"

def carton(s, x0, x1, y0, y1, z0, z1, mat=None):
    """A box somebody is keeping: cardboard with its tape and label, or a ribbed plastic crate with something in it."""
    mat = mat or s.r.choice(["cardboard", "cardboard", "cardboard"] + PLAS); w, h, d = x1 - x0, y1 - y0, z1 - z0
    if mat == "cardboard":
        s.box(x0, x1, y0, y1, z0, z1, mat, min(0.012, h * 0.08)); m = (x0 + x1) / 2; t = min(0.03, w * 0.09); s.box(m - t, m + t, y0 + h * 0.6, y1 + 0.0015, z0 + 0.01, z1 + 0.0015, "tape", 0)
        if w > 0.2 and h > 0.15: q = x0 + w * rnd(s, 0.08, 0.2); s.box(q, q + w * 0.28, y0 + h * 0.12, y0 + h * 0.42, z1, z1 + 0.002, "label_pale", 0)
    else:
        e = min(0.02, w * 0.08); s.box(x0 + e, x1 - e, y0, y1 - e, z0 + e, z1 - e, mat, 0.004); ring_(s, x0, x1, z0, z1, e * 1.4, y1 - e * 1.6, y1, mat, 0.003); n = max(2, int(w / 0.11)); [s.box(x0 + w * (i + 0.5) / n - 0.008, x0 + w * (i + 0.5) / n + 0.008, y0 + 0.01, y1 - e, z1 - e, z1 - e * 0.2, mat, 0.002) for i in range(n)]; s.box(x0 + e, x1 - e, y0 + h * 0.45, y0 + h * 0.5, z1 - e, z1 - e * 0.2, mat, 0.002)
        if w > 0.28: m = (x0 + x1) / 2; s.box(m - 0.07, m + 0.07, y1 - h * 0.3, y1 - h * 0.18, z1 - e, z1 - e * 0.1, "void", 0.002)
def heap(s, side, at, a, b, d, h):
    """Things with nowhere else to be, stacked against a wall: drums, crates, gas bottles, a trolley."""
    u0, u1 = on(s, side, at, a, b); x = u0 + 0.02
    while x < u1 - 0.28:
        k = s.r.random(); w = min(rnd(s, 0.42, 0.75), u1 - x)
        if k < 0.5:
            y = 0
            while y < h - 0.2: q = min(rnd(s, 0.24, 0.42), h - y); j = rnd(s, 0, 0.04); carton(s, x + j, x + w - 0.02, y, y + q - 0.004, 0.02 + j, d - rnd(s, 0.02, 0.14)); y += q
        elif k < 0.72: w = min(w, 0.62); r = min(w, d) / 2 - 0.01; m = s.r.choice(["plastic_blue", "rusty", "paint_teal2", "plastic_white"]); H = min(h, 0.92); s.lathe((x + r, 0, d / 2), (0, 1, 0), [(0, r * 0.95), (0.02, r), (H * 0.32, r), (H * 0.34, r + 0.012), (H * 0.37, r), (H * 0.64, r), (H * 0.66, r + 0.012), (H * 0.69, r), (H - 0.02, r), (H, r * 0.95), (H, r * 0.86), (H - 0.03, r * 0.85)], m, 24); s.lathe((x + r, H - 0.14, d / 2), (0, 1, 0), [(0, r * 0.86), (0.002, r * 0.86)], "puddle", 18); w = r * 2 + 0.03
        elif k < 0.88:
            for i in range(2): q = x + 0.15 + i * 0.28; c = s.r.choice(["paint_lacquer", "paint_teal2", "paint_ochre"]); s.lathe((q, 0, d * 0.5), (0, 1, 0), [(0, 0.1), (0.02, 0.125), (0.85, 0.125), (0.95, 0.09), (1.0, 0.04), (1.04, 0.04)], c, 18); s.lathe((q, 1.03, d * 0.5), (0, 1, 0), [(0, 0.02), (0.06, 0.02), (0.065, 0.05), (0.085, 0.05)], "brass", 10)
            w = 0.6
        else: s.box(x + 0.03, x + w - 0.03, 0.14, 0.18, 0.04, d - 0.03, "steel", 0.006); [s.lathe((q, 0.065, z), (1, 0, 0), [(0, 0.06), (0.03, 0.06)], "rubber", 12) for q in (x + 0.06, x + w - 0.1) for z in (0.12, d - 0.12)]; s.tube([(x + 0.05, 0.16, 0.07), (x + 0.05, h, 0.07), (x + w - 0.05, h, 0.07), (x + w - 0.05, 0.16, 0.07)], 0.014, "steel", 8, 0.06); carton(s, x + 0.07, x + w - 0.07, 0.185, 0.5, 0.1, d - 0.08, "cardboard"); carton(s, x + 0.1, x + w - 0.1, 0.5, 0.72, 0.12, d - 0.12)
        x += w + 0.02
    off(s)
HEAPS = (("l", -11.6, -7.4, 0.8, 1.5), ("l", -2.6, 1.6, 0.75, 1.2), ("r", -11.4, -6.4, 0.8, 1.3), ("r", 4.8, 8, 0.75, 1.4), ("r", -2.2, 0.8, 0.7, 1.1))

# ---------------------------------------------------------------- a wall of homes
def flat(s, x0, x1, y0, y1, wall, deep, kind=None):
    """One home's front in a wall frame. deep: how far it may stand out."""
    w, h = x1 - x0, y1 - y0; r = s.r; k = kind or r.random(); m = (x0 + x1) / 2; lit = pane(s)
    s.box(x0, x1, y0, y1, -0.1, 0, wall, 0)
    if k < 0.3 or deep < 0.2:      # a window, perhaps two, perhaps caged
        n = 1 if w < 2 or r.random() < 0.45 else 2; y = y0 + 0.95
        for i in range(n):
            a, b = x0 + w * i / n + 0.22, x0 + w * (i + 1) / n - 0.22; a += rnd(s, 0, 0.2); b -= rnd(s, 0, 0.2); t = y + rnd(s, 0.9, 1.25); s.box(a, b, y, t, 0.004, 0.012, lit, 0); ring(s, a - 0.04, b + 0.04, y - 0.04, t + 0.04, 0.05, 0, 0.05, r.choice(["paint_cream2", "iron", "paint_teal2", "wood_old"]), 0.004)
            c = (a + b) / 2; s.box(c - 0.015, c + 0.015, y, t, 0.01, 0.035, "iron", 0); s.box(a, b, t - 0.34, t - 0.31, 0.01, 0.035, "iron", 0)
            if lit != "win_dark" and r.random() < 0.6: s.box(a, a + (b - a) * rnd(s, 0.2, 0.5), y, t, 0.012, 0.016, r.choice(["curtain_thin", "curtain_rose", "newsprint"]), 0)
            if deep >= 0.2 and r.random() < 0.7: d = min(deep, rnd(s, 0.35, 0.6)); cage(s, a - 0.08, b + 0.08, y - 0.08, t + 0.08, 0, d); clutter(s, a, b, y - 0.06, 0, d)
            if deep >= 0.2 and r.random() < 0.5: d = min(deep, 0.7); s.at = s.at @ Matrix.Translation((0, t + 0.22, 0)) @ Matrix.Rotation(0.35, 4, 'X'); s.box(a - 0.15, b + 0.15, 0, 0.012, 0, d, r.choice(["corr_tin", "awn_green", "awn_red", "corr_blue"]), 0); s.at = s.at @ Matrix.Rotation(-0.35, 4, 'X') @ Matrix.Translation((0, -t - 0.22, 0))
    elif k < 0.72:                 # a balcony, closed in with whatever there was
        d = min(deep, rnd(s, 0.7, 1.25)); a, b = x0 + 0.03, x1 - 0.03; s.box(a, b, y0, y0 + 0.12, 0, d, "concrete_dark", 0.01); skin = r.choice(["corr_tin", "corr_blue", "render_green", "render_cream", "tile_bone", "paint_teal2", "paint_ox", "planks"]); p = y0 + rnd(s, 0.75, 1.0); s.box(a, b, y0 + 0.12, p, d - 0.05, d, skin, 0.004); [s.box(q, q + 0.05, y0 + 0.12, p, 0, d - 0.05, skin, 0) for q in (a, b - 0.05)]
        if r.random() < 0.62:
            t = y1 - 0.28; n = max(2, round(w / 0.62)); s.box(a, b, t, y1 - 0.05, 0, d, r.choice(["corr_tin", "concrete_dark", skin]), 0.004); [s.box(q, q + 0.02, p, t, 0.03, d - 0.05, "win_dark" if lit == "win_dark" else lit, 0) for q in (a + 0.01, b - 0.03)]
            for i in range(n): u0, u1 = a + (b - a) * i / n, a + (b - a) * (i + 1) / n; g = lit if r.random() < 0.8 else r.choice(["plyboard", "corr_tin", "cardboard", "win_dark"]); s.box(u0 + 0.02, u1 - 0.02, p, t, d - 0.035, d - 0.02, g, 0); s.box(u0 - 0.018, u0 + 0.018, p, t, d - 0.05, d, "iron", 0)
            s.box(a, b, p + (t - p) * 0.62, p + (t - p) * 0.62 + 0.025, d - 0.04, d - 0.005, "iron", 0)
        else:
            s.box(x0 + 0.3, x1 - 0.5, y0 + 0.2, y1 - 0.5, 0.004, 0.012, lit, 0); [s.box(q - 0.015, q + 0.015, p, y1 - 0.05, d - 0.04, d - 0.01, "iron", 0) for q in (a + 0.02, m, b - 0.02)]; s.box(a, b, y1 - 0.08, y1 - 0.02, 0, d, "corr_tin", 0); clutter(s, a, b, p, d - 0.3, 0.26)
            if r.random() < 0.8: [rag(s, a + 0.3 + i * 0.55, y1 - 0.2, d - 0.12, rnd(s, 0.3, 0.5), rnd(s, 0.45, 0.9), r.choice(CLOTHS)) for i in range(int(w / 0.6))]
    elif k < 0.86:                 # an iron shutter and an air conditioner
        a, b = x0 + 0.2, x1 - 0.3; y = y0 + 0.8; t = y1 - 0.55; s.box(a, b, y, t, 0, 0.03, r.choice(["corr_tin", "corr_blue", "plyboard", "paint_teal2"]), 0.003); ring(s, a, b, y, t, 0.05, 0.02, 0.05, "iron", 0.002); aircon(s, rnd(s, x0 + 0.5, x1 - 0.5), y0 + 0.2, 0.0)
    else:                          # a room pushed out on brackets
        d = min(deep, rnd(s, 0.9, 1.4)); a, b = x0 + 0.1, x1 - 0.1; sk = r.choice(["corr_tin", "corr_blue", "paint_ox", "render_cream", "paint_teal2"]); y = y0 + 0.25; t = y1 - 0.15; s.box(a, b, y, t, 0, d, sk, 0.01); c0, c1 = a + 0.25, b - 0.25; s.box(c0, c1, y + 0.8, t - 0.4, d - 0.01, d + 0.012, lit, 0); ring(s, c0 - 0.04, c1 + 0.04, y + 0.76, t - 0.36, 0.05, d, d + 0.04, "iron", 0.003); s.box(m - 0.012, m + 0.012, y + 0.8, t - 0.4, d, d + 0.03, "iron", 0)
        s.box(a - 0.08, b + 0.08, t, t + 0.03, 0, d + 0.16, "corr_tin", 0); [s.prism([(0, y - 0.45), (0.05, y - 0.45), (0.05, y), (0, y)], q, q + 0.04, "iron", 0) if False else s.tube([(q, y - 0.5, 0.02), (q, y, d * 0.8)], 0.025, "iron", 6, 0) for q in (a + 0.15, b - 0.15)]
    if k >= 0.3 and deep >= 0.3 and r.random() < 0.35: aircon(s, x1 - 0.42, y0 + 0.25 if k < 0.3 else y1 - 0.75, 0 if k < 0.3 else deep * 0)
def homes(s, side, at, a, b, y0, y1, deep=1.0, holes=(), fw=2.5, fh=2.75, pipes=True, kinds=None):
    """A stretch of wall as separate buildings a few flats wide, none of their floors quite level."""
    u0, u1 = on(s, side, at, a, b); hs = list(holes); x = u0
    while x < u1 - 0.3:
        n = s.r.choice([1, 2, 2, 3]); bw = min(n * fw * rnd(s, 0.9, 1.15), u1 - x); bw = u1 - x if u1 - x - bw < 1.6 else bw; n = max(1, round(bw / fw)); m = max(1, round((y1 - y0) / (fh * rnd(s, 0.94, 1.06)))); wall = s.r.choice(WALLS); dy = (y1 - y0) / m; wd = bw / n; inn = rnd(s, 0, 0.0)
        for j in range(m):
            wl = wall if s.r.random() < 0.82 else s.r.choice(WALLS)
            for i in range(n):
                c = (x + i * wd, x + (i + 1) * wd, y0 + j * dy, y0 + (j + 1) * dy); bits = cut([c], hs)
                if len(bits) == 1 and bits[0] == c: flat(s, *c, wl, deep)
                else: [s.box(q[0], q[1], q[2], q[3], -0.1, 0, wl, 0) for q in bits]
            if deep > 0.2: s.box(x, x + bw, y0 + j * dy - 0.05, y0 + j * dy + 0.05, 0, 0.05, "concrete_dark", 0) if not cut_any((x, x + bw, y0 + j * dy - 0.05, y0 + j * dy + 0.05), hs) else None
        if pipes:
            for q in range(s.r.choice([1, 2, 3])):
                px = x + 0.06 + q * 0.13
                if not cut_any((px - 0.06, px + 0.06, y0, y1), hs): downpipe(s, px, y0, y1, 0.07, s.r.choice([0.03, 0.045, 0.055]))
        x += bw
    off(s)
def cut_any(r, hs): return cut([r], hs) != [r]
def lines_(s, side, at, a, b, ys, z=0.09, k=5):
    """Cables looped along a wall from hook to hook."""
    u0, u1 = on(s, side, at, a, b)
    for y in ys:
        n = max(1, round((u1 - u0) / 3)); [bundle(s, (u0 + (u1 - u0) * i / n, y, z), (u0 + (u1 - u0) * (i + 1) / n, y, z), k, 0.12, 0.035) for i in range(n)]; [s.box(u0 + (u1 - u0) * i / n - 0.02, u0 + (u1 - u0) * i / n + 0.02, y - 0.06, y + 0.1, 0, z + 0.05, "iron", 0.002) for i in range(1, n)]
    off(s)

# ---------------------------------------------------------------- shops along the lanes, each inside a solid 2.5 m high
def shutter(s, u0, u1, y1, z=0.02, mat="corr_tin"):
    s.box(u0, u1, 0.03, y1, z - 0.02, z + 0.012, mat, 0); n = int((y1 - 0.1) / 0.1); [s.box(u0, u1, 0.08 + i * 0.1, 0.1 + i * 0.1, z, z + 0.03, mat, 0.004) for i in range(n)]; s.box(u0 - 0.04, u1 + 0.04, y1, y1 + 0.28, 0, 0.3, "paint_cream2", 0.02); [s.box(q - 0.04, q + 0.04, 0, y1, 0, 0.07, "iron", 0.004) for q in (u0, u1)]; s.box((u0 + u1) / 2 - 0.12, (u0 + u1) / 2 + 0.12, 0.02, 0.1, z, z + 0.07, "steel", 0.006)
def stall_frame(s, u0, u1, d, awn, top=2.5):
    """Counter, posts, a striped awning, the light under it."""
    s.box(u0, u1, 0, 0.12, 0, d, "concrete_dark", 0.01); s.box(u0 + 0.02, u1 - 0.02, 0.12, 0.78, 0.0, d - 0.04, s.r.choice(["tile_bone", "paint_lacquer", "tile_jade", "steel"]), 0.01); s.box(u0, u1, 0.78, 0.83, 0, d, "steel", 0.006); s.box(u0, u1, 0.83, top, 0, 0.03, s.r.choice(["tile_bone", "paint_cream2", "corr_tin"]), 0)
    for q in (u0 + 0.04, u1 - 0.04): s.box(q - 0.025, q + 0.025, 0.83, top, d - 0.08, d - 0.03, "iron", 0.004)
    n = round((u1 - u0) / 0.28); a = V((0, top + 0.16, 0.0)); b = V((0, top - 0.12, d + 0.35))
    for i in range(n): x0, x1 = u0 + (u1 - u0) * i / n, u0 + (u1 - u0) * (i + 1) / n; m = awn if i % 2 else "sheet"; s.bar([(a.z, a.y), (b.z, b.y), (b.z, b.y - 0.02), (a.z, a.y - 0.02)], x0, x1, m, 0); s.box(x0, x1, b.y - 0.16, b.y - 0.01, b.z - 0.006, b.z + 0.006, m, 0)
    lamp_tube(s, u0 + 0.3, u1 - 0.3, top - 0.14, d * 0.6)
def bins(s, u0, u1, d, y=0.83):
    """Tilted trays heaped with round things."""
    n = max(2, round((u1 - u0) / 0.55)); w = (u1 - u0) / n
    for i in range(n):
        for j in range(2):
            a, b = u0 + i * w + 0.03, u0 + (i + 1) * w - 0.03; z1 = d - 0.06 - j * 0.42; z0 = z1 - 0.38; h = y + j * 0.16; m, r = s.r.choice([("tomato", 0.045), ("tomato2", 0.045), ("leaf_pale", 0.06), ("leaf", 0.07), ("plastic_yellow", 0.04), ("potato", 0.05), ("terracotta", 0.045), ("ore_crystal", 0.03)]); s.box(a, b, h, h + 0.14, z0, z1, s.r.choice(["planks", "plastic_blue", "plastic_green", "plastic_white"]), 0.006)
            for _ in range(22): x, zz = rnd(s, a + 0.05, b - 0.05), rnd(s, z0 + 0.05, z1 - 0.05); s.lathe((x, h + 0.1 + rnd(s, 0, 0.05), zz), (0, 1, 0), [(0, r * 0.5), (r * 0.5, r), (r * 1.2, r * 0.9), (r * 1.7, r * 0.2)], m, 7)
def shelves(s, u0, u1, y0, y1, d, rows=3, fill="parts"):
    """Open shelves crammed with boxes, spools and things that glow."""
    for j in range(rows + 1): y = y0 + (y1 - y0) * j / rows; s.box(u0, u1, y - 0.015, y, 0.02, d, "planks" if fill != "parts" else "iron", 0.002)
    for j in range(rows):
        y = y0 + (y1 - y0) * j / rows; H = (y1 - y0) / rows - 0.05; x = u0 + 0.03
        while x < u1 - 0.1:
            w = min(rnd(s, 0.08, 0.36), u1 - x - 0.02); k = s.r.random(); h = rnd(s, 0.3, 0.95) * H; e = rnd(s, 0.5, 0.95) * d
            if k < 0.5: carton(s, x, x + w, y, y + h, 0.04, e) if s.r.random() < 0.75 else s.box(x, x + w, y, y + h, 0.04, e, s.r.choice(["paint_grey", "paint_cream2", "steel"]), 0.004)
            elif k < 0.62: s.box(x, x + w, y, y + h, 0.04, e, "plastic", 0.006); s.box(x + 0.02, x + w - 0.02, y + 0.03, y + h - 0.02, e, e + 0.003, s.r.choice(["glow_crt", "flat_teal", "glow_green", "flat_pink"]), 0)
            elif k < 0.8: q = min(w, 0.24) / 2; s.lathe((x + q, y, d * 0.5), (0, 1, 0), [(0, q), (0.02, q), (0.021, q * 0.7), (min(h, 0.2), q * 0.7), (min(h, 0.2) + 0.001, q), (min(h, 0.2) + 0.02, q)], s.r.choice(["copper", "cable_red", "rubber", "plastic_yellow"]), 14)
            else: [s.lathe((x + 0.05 + i * 0.09, y, e - 0.06), (0, 1, 0), [(0, 0.035), (h * 0.7, 0.035), (h * 0.8, 0.016), (h, 0.016)], s.r.choice(["bottle_green", "bottle_amber", "bottle_clear", "bottle_red"]), 10) for i in range(max(1, int(w / 0.09)))]
            x += w + rnd(s, 0.005, 0.05)
def stall(s, side, at, z0, z1, d, kind, awn="awn_red"):
    u0, u1 = on(s, side, at, z0, z1)
    if kind == "veg": stall_frame(s, u0, u1, d, awn); bins(s, u0, u1, d); [s.tube([(x, 2.2, 0.3), (x, 1.6, 0.35)], 0.03, s.r.choice(["leaf", "terracotta", "tomato"]), 6, 0) for x in [u0 + 0.3 + i * 0.35 for i in range(int((u1 - u0 - 0.4) / 0.35))]]
    elif kind == "parts": stall_frame(s, u0, u1, d, awn); shelves(s, u0 + 0.05, u1 - 0.05, 1.15, 2.3, 0.4, 3); [s.box(x, x + 0.24, 0.83, 0.83 + rnd(s, 0.04, 0.16), 0.5, d - 0.1, s.r.choice(["plastic", "paint_grey", "steel", "pcb"] + PLAS), 0.01) for x in [u0 + 0.08 + i * 0.3 for i in range(int((u1 - u0 - 0.2) / 0.3))]]
    elif kind == "steam":
        stall_frame(s, u0, u1, d, awn); n = int((u1 - u0 - 0.3) / 0.62)
        for i in range(n):
            x = u0 + 0.45 + i * 0.62
            if i % 2 == 0:
                for j in range(s.r.choice([3, 4, 5])): s.lathe((x, 0.83 + j * 0.13, d * 0.6), (0, 1, 0), [(0, 0.23), (0.11, 0.23), (0.115, 0.245), (0.13, 0.245)], "bamboo", 20)
                s.lathe((x, 0.83 + (j + 1) * 0.13, d * 0.6), (0, 1, 0), [(0, 0.245), (0.03, 0.2), (0.07, 0.05)], "bamboo", 20)
            else: s.lathe((x, 0.83, d * 0.6), (0, 1, 0), [(0, 0.22), (0.34, 0.24), (0.35, 0.25), (0.36, 0.24), (0.36, 0.2), (0.3, 0.2)], "steel", 24); s.lathe((x, 1.12, d * 0.6), (0, 1, 0), [(0, 0.2), (0.01, 0.2)], "stew", 20)
        [s.lathe((u1 - 0.12 - i * 0.02, 1.4 + i * 0.1, 0.2), (0, 1, 0), [(0, 0.05), (0.05, 0.08), (0.052, 0.07)], "plastic_red", 12) for i in range(3)]
    elif kind == "vend":
        n = max(1, round((u1 - u0) / 1.05)); w = (u1 - u0) / n
        for i in range(n):
            a, b = u0 + i * w + 0.03, u0 + (i + 1) * w - 0.03; c, g = s.r.choice([("plastic_red", "glow_tube"), ("plastic_blue", "glow_tube"), ("plastic_white", "flat_teal"), ("paint_lacquer", "flat_warm"), ("plastic_green", "glow_tube")]); s.box(a, b, 0.06, 2.2, 0, d - 0.1, c, 0.02, wear=0.4); s.box(a + 0.07, b - 0.07, 1.0, 2.0, d - 0.12, d - 0.09, g, 0); s.box(a + 0.07, b - 0.07, 2.04, 2.16, d - 0.11, d - 0.085, g, 0)
            for j in range(3): s.box(a + 0.07, b - 0.07, 1.02 + j * 0.33, 1.035 + j * 0.33, d - 0.1, d - 0.05, "steel", 0); [s.lathe((a + 0.15 + q * 0.105, 1.04 + j * 0.33, d - 0.07), (0, 1, 0), [(0, 0.032), (0.17, 0.032), (0.18, 0.026)], s.r.choice(PLAS + ["bottle_amber", "bottle_green"]), 9) for q in range(int((b - a - 0.25) / 0.105) + 1)]
            s.box(a + 0.1, b - 0.1, 0.22, 0.45, d - 0.11, d - 0.08, "void", 0); s.box(b - 0.2, b - 0.1, 0.6, 0.9, d - 0.1, d - 0.07, "plastic", 0.004); s.box(b - 0.18, b - 0.12, 0.8, 0.86, d - 0.07, d - 0.065, "glow_green", 0)
    elif kind == "shut": s.box(u0, u1, 0, 2.5, 0, d - 0.1, "tile_bone", 0.01); s.at = s.at @ Matrix.Translation((0, 0, d - 0.1)); shutter(s, u0 + 0.12, u1 - 0.12, 2.15, 0.02, s.r.choice(["corr_tin", "corr_blue"])); s.at = s.at @ Matrix.Translation((0, 0, -d + 0.1))
    elif kind == "barber":
        s.box(u0, u1, 0, 2.5, 0, 0.05, "tile_pink", 0); s.box(u0, u1, 0, 0.1, 0, d, "tile_bone", 0.01); s.box(u0 + 0.1, u1 - 0.1, 0.8, 0.86, 0.05, 0.4, "steel", 0.004); s.box(u0 + 0.2, u1 - 0.2, 1.05, 1.9, 0.05, 0.07, "mirror", 0.004); lamp_tube(s, u0 + 0.4, u1 - 0.4, 2.1, 0.3); [s.box(q - 0.04, q + 0.04, 0.1, 2.5, d - 0.08, d, "paint_teal2", 0.006) for q in (u0 + 0.04, u1 - 0.04)]; s.box(u0, u1, 2.3, 2.5, d - 0.1, d, "paint_teal2", 0.008)
        for i in range(max(1, int((u1 - u0) / 1.6))): x = u0 + 0.8 + i * 1.5; s.soft(x - 0.27, x + 0.27, 0.42, 0.56, 0.42, d - 0.1, "hide_oxblood", 0.05); s.soft(x - 0.25, x + 0.25, 0.6, 1.2, d - 0.22, d - 0.08, "hide_oxblood", 0.05); s.lathe((x, 0.1, 0.68), (0, 1, 0), [(0, 0.22), (0.02, 0.2), (0.04, 0.05), (0.32, 0.05)], "steel", 18)
        s.lathe((u1 + 0.0 - 0.16, 1.5, d - 0.14), (0, 1, 0), [(0, 0.07), (0.6, 0.07)], "awn_red", 14)
    elif kind == "boxes":
        x = u0
        while x < u1 - 0.3:
            w = min(rnd(s, 0.5, 0.9), u1 - x); y = 0
            while y < 2.2: h = rnd(s, 0.3, 0.55); carton(s, x + 0.02, x + w - 0.02, y, y + h - 0.01, rnd(s, 0, 0.06), d - rnd(s, 0.02, 0.16)); y += h
            x += w
    off(s)

# ---------------------------------------------------------------- floors
def street(s, x0, x1, z0, z1, gutters=True):
    """Worn slabs that are never dry."""
    slabs(s, x0, x1, z0, z1, "wet", 1.1, bevel=0.004, deep=0.04)
def puddle(s, x, z, r, y=0.0025):
    n = 14; k = rnd(s, 0, 9); pts = [(x + r * (1 + 0.3 * math.sin(3 * t + k) + 0.18 * math.sin(5 * t + k * 2)) * math.cos(t), z + r * 0.7 * (1 + 0.25 * math.cos(2 * t + k)) * math.sin(t)) for t in [math.tau * i / n for i in range(n)]]; bm = bmesh.new(); vs = [bm.verts.new((a, y, b)) for a, b in pts]; bm.faces.new(vs[::-1]); s.add(bm, "puddle")
def overhead(s, x0, x1, z0, z1, y, drop=0.8, n=6, along_x=False):
    """Pipes, ducts and wires slung under a ceiling, running the long way."""
    for i in range(n):
        q = (i + 0.5) / n; h = y - rnd(s, 0.12, drop); r = s.r.choice([0.035, 0.05, 0.05, 0.08, 0.12, 0.17]); m = s.r.choice(["pipe_grey", "rusty", "pipe", "pipe_grey", "copper", "steel"])
        if along_x: z = z0 + (z1 - z0) * q; s.cyl((x0, h, z), (x1, h, z), r, m, 12, 0); L = x1 - x0; [s.lathe((x0 + L * (j + 0.5) / max(1, int(L / 2.6)), h, z), (1, 0, 0), [(0, r), (0.005, r + 0.02), (0.07, r + 0.02), (0.075, r)], m, 12) for j in range(max(1, int(L / 2.6)))]
        else: x = x0 + (x1 - x0) * q; s.cyl((x, h, z0), (x, h, z1), r, m, 12, 0); L = z1 - z0; [s.lathe((x, h, z0 + L * (j + 0.5) / max(1, int(L / 2.6))), (0, 0, 1), [(0, r), (0.005, r + 0.02), (0.07, r + 0.02), (0.075, r)], m, 12) for j in range(max(1, int(L / 2.6)))]

BAYW = [(q * 16.2 + a, q * 16.2 + b) for q in (-1, 1) for a, b in ((-8.17, -3.73), (3.73, 8.17))]
def baywall(s, side, at, a, b, top, mids):
    """The outer side of a lane: the way to the bays, their windows, homes above."""
    hs = []
    for m in mids: hs += [(m - 2.02, m + 2.02, 0, 3.22)] + [(m + p, m + q, 0.93, 3.12) for p, q in ((-8.17, -3.73), (3.73, 8.17))]
    H = hol(side, *hs); u0, u1 = on(s, side, at, a, b); clad(s, u0, u1, 0.0, 3.3, "tile_jade", 1.5, 1.65, H, 0.004, 0.02, 0.0); band(s, u0, u1, 0, 0.24, 0.04, "concrete_dark", 0.006, H); band(s, u0, u1, 3.3, 3.5, 0.1, "concrete_dark", 0.01)
    for m in mids:
        c = along(side, m); portalframe(s, c - 2, c + 2, 0, 3.2, "plate", "paint_ochre", 0.3, 0.1); [s.box(c + q * 2.15 - 0.14, c + q * 2.15 + 0.14, 0, 1.0, 0.09, 0.12, "hazard", 0.006) for q in (-1, 1)]
        for p, q in B.WIN: w0, w1 = sorted((along(side, m + p), along(side, m + q))); ring(s, w0 - 0.1, w1 + 0.1, 0.83, 3.22, 0.12, -0.02, 0.08, "paint_teal2", 0.01); [s.box(x - 0.03, x + 0.03, 0.95, 3.1, -0.06, 0.0, "iron", 0.004) for x in (w0 + (w1 - w0) / 3, w0 + (w1 - w0) * 2 / 3)]
    [s.box(along(side, m) - 2.5, along(side, m) + 2.5, 3.5, 4.75, -0.1, 0, "plate", 0.01) for m in mids]; off(s); homes(s, side, at, a, b, 3.5, top, 0.75, hol(side, *[(m - 2.5, m + 2.5, 3.5, 4.75) for m in mids]), fh=2.7)

def lane(name, seed, east):
    """East and west lanes, sixty paces of shopfronts."""
    s = new(name, seed); q = 1 if east else -1; ins, outs = ("l", "r") if east else ("r", "l"); x0, x1 = (LX, OX) if east else (-OX, -LX); street(s, x0, x1, -EZ, EZ)
    baywall(s, outs, q * OX, -EZ, EZ, 9, (-16.2, 16.2))
    if east: doors = [(-4.95, -3.25, 0, 2.7), (2, 4, 0, 2.4), (6, 8.6, 1.05, 2.3), (-20.4, -17.6, 0, 2.8)]; up = [(5.2, 7, 4.3, 5.4)]
    else: doors = [(3.25, 4.95, 0, 2.7), (-4.3, -2.9, 0, 2.3), (16.3, 17.7, 0, 2.3)]; up = []
    H = hol(ins, *doors); u0, u1 = on(s, ins, q * LX, -EZ, EZ); z = u0
    while z < u1 - 0.01:      # ground floor: a different front every few metres
        w = min(rnd(s, 2.4, 4.2), u1 - z); w = u1 - z if u1 - z - w < 1.5 else w; clad(s, z, z + w, 0, 3.1, s.r.choice(["tile_bone", "tile_pink", "tile_jade", "render_green", "render_blue", "render_cream"]), 1.2, 1.55, H, 0.004, 0.016, 0.0); z += w
    band(s, u0, u1, 3.0, 3.3, 0.12, "concrete_dark", 0.01)
    for a, b, c, d in H:
        if c == 0: portalframe(s, a, b, 0, d, s.r.choice(["paint_teal2", "paint_lacquer", "plate"]), "iron", 0.14, 0.06)
        else: ring(s, a - 0.06, b + 0.06, c - 0.06, d + 0.06, 0.07, 0, 0.1, "steel", 0.004)
    off(s); homes(s, ins, q * LX, -EZ, EZ, 3.3, 9, 0.8, hol(ins, *up), fh=2.8)
    if east: u0, u1 = on(s, ins, LX, 5.2, 7); ring(s, u0 - 0.06, u1 + 0.06, 4.24, 5.46, 0.07, 0, 0.06, "paint_cream2", 0.004); off(s)
    if east:
        for (a, b), k, c in zip(((-16.8, -12.4), (-9.6, -6), (19.4, 23.6)), ("parts", "veg", "steam"), ("awn_blue", "awn_green", "awn_red")): stall(s, ins, LX, a, b, 1.1, k, c)
        for (a, b), k, c in zip(((-6.6, -2), (1.2, 6.8)), ("barber", "parts"), ("awn_red", "awn_yellow")): stall(s, outs, OX, a, b, 1.0, k, c)
        counter(s, ins, LX, 10.6, 14.4, "paint_lacquer")
    else:
        for (a, b), k, c in zip(((-23.6, -19.2), (-1, 2), (6.4, 10.4), (19.6, 23.4)), ("vend", "shut", "veg", "shut"), ("awn_red",) * 2 + ("awn_yellow", "awn_red")): stall(s, ins, -LX, a, b, 1.0, k, c)
        for (a, b), k in zip(((-6.4, -1.2), (1.8, 6.6)), ("steam", "boxes")): stall(s, outs, -OX, a, b, 1.0, k, "awn_green")
        counter(s, ins, -LX, -15.4, -11.6, "paint_teal2")
    # the ceiling, and everything hung from it
    panels(s, x0, x1, -EZ, EZ, 9, "corr_tin", 2.5, (), 0.04, 0.01); overhead(s, x0 + 0.5, x1 - 0.5, -EZ, EZ, 9, 0.7, 7)
    for z in range(-22, 23, 4):
        bundle(s, (x0 + 0.1, rnd(s, 4.4, 8), z + rnd(s, -1, 1)), (x1 - 0.1, rnd(s, 4.4, 8), z + rnd(s, -1, 1)), s.r.choice([3, 4, 6]), 0.35)
        if s.r.random() < 0.6: washing(s, (x0 + 0.8, 6.4 + rnd(s, -0.6, 0.8), z + 1.6), (x1 - 0.8, 6.4 + rnd(s, -0.6, 0.8), z + 1.6 + rnd(s, -0.8, 0.8)), 5)
    lines_(s, ins, q * LX, -EZ, EZ, (3.42,), 0.16, 6); lines_(s, outs, q * OX, -EZ, EZ, (3.62,), 0.14, 5)
    for z in (-22.6, -11, -1.4, 9.4, 18.2): lamphead(s, q * (LX + 0.1), 3.9, z, q)
    ends(s, x0, x1, 9, 3.6, 13.5 * q, 17.5 * q); return s
def lamphead(s, x, y, z, q):
    s.tube([(x, y, z), (x + q * 0.5, y + 0.25, z), (x + q * 1.15, y + 0.2, z)], 0.025, "iron", 8, 0.2); s.lathe((x + q * 1.2, y + 0.26, z), (0, -1, 0), [(0, 0.05), (0.05, 0.08), (0.14, 0.2), (0.16, 0.2)], "paint_teal2", 16); s.lathe((x + q * 1.2, y + 0.11, z), (0, -1, 0), [(0, 0.15), (0.03, 0.16), (0.04, 0.1)], "glow_sodium", 14)
def ends(s, x0, x1, top, h, a, b):
    """The end walls of a lane, round the way into the next."""
    for side, at in (("f", -EZ), ("b", EZ)):
        H = hol(side, (min(a, b), max(a, b), 0, h)); u0, u1 = on(s, side, at, x0, x1); clad(s, u0, u1, 0, top, "tile_bone", 1.4, 1.5, H, 0.004, 0.02, 0.0); portalframe(s, H[0][0], H[0][1], 0, h, "concrete_dark", "paint_lacquer", 0.22, 0.1); off(s)
def counter(s, side, at, z0, z1, col):
    """One of the counters that matter: a lacquered booth with a steel shelf and a hood for its board."""
    u0, u1 = on(s, side, at, z0, z1); s.box(u0, u1, 0, 0.12, 0, 0.84, "concrete_dark", 0.008); s.box(u0 + 0.02, u1 - 0.02, 0.12, 0.96, 0, 0.8, col, 0.012); s.box(u0 - 0.03, u1 + 0.03, 0.96, 1.02, 0, 0.9, "steel", 0.008); s.box(u0, u1, 1.02, 2.3, 0, 0.1, "plate", 0.004); s.box(u0 - 0.04, u1 + 0.04, 2.3, 2.6, 0, 0.9, col, 0.02); [s.box(x - 0.045, x + 0.045, 1.02, 2.3, 0.66, 0.78, col, 0.008) for x in (u0 + 0.05, u1 - 0.05)]
    n = round((u1 - u0) / 0.62); w = (u1 - u0 - 0.1) / n; [s.plate(u0 + 0.05 + i * w + 0.03, u0 + 0.05 + (i + 1) * w - 0.03, 0.22, 0.86, 0.795, 0.81, "brass" if i % 2 else col, 0.02, 0.003) for i in range(n)]; s.box(u0 + 0.2, u1 - 0.2, 2.28, 2.305, 0.4, 0.66, "glow_tube", 0)
    for x in (u0 + 0.28, u1 - 0.28): s.lathe((x, 1.02, 0.6), (0, 1, 0), [(0, 0.07), (0.02, 0.075), (0.1, 0.05), (0.14, 0.06)], "brass", 14); [s.cyl((x + rnd(s, -0.03, 0.03), 1.1, 0.6 + rnd(s, -0.03, 0.03)), (x + rnd(s, -0.05, 0.05), 1.36, 0.6 + rnd(s, -0.05, 0.05)), 0.003, "paint_lacquer", 4) for _ in range(5)]
    off(s)
def cross(name, seed, north):
    """North and south lanes: lower, darker, where the rubbish and the spare parts end up."""
    s = new(name, seed); q = -1 if north else 1; ins, outs = ("b", "f") if north else ("f", "b"); z0, z1 = (-OZ, -25) if north else (25, OZ); street(s, -OX, OX, z0, z1)
    baywall(s, outs, q * OZ, -OX, OX, 7, (0,)); ax = (-2.95, -1.25) if north else (1.25, 2.95); H = hol(ins, (*ax, 0, 2.7), (13.5, 17.5, 0, 3.6), (-17.5, -13.5, 0, 3.6)); u0, u1 = on(s, ins, q * 25, -OX, OX); z = u0
    while z < u1 - 0.01: w = min(rnd(s, 2.4, 4.2), u1 - z); w = u1 - z if u1 - z - w < 1.5 else w; clad(s, z, z + w, 0, 3.7, s.r.choice(["tile_bone", "tile_pink", "render_blue", "render_green", "tile_jade"]), 1.2, 1.85, H, 0.004, 0.016, 0.0); z += w
    [portalframe(s, a, b, 0, d, "concrete_dark" if d > 3 else "paint_teal2", "paint_lacquer", 0.2 if d > 3 else 0.14, 0.08) for a, b, c, d in H]; off(s); homes(s, ins, q * 25, -OX, OX, 3.75, 7, 0.75, fh=3.2)
    for side, at in (("l", -OX), ("r", OX)): u0, u1 = on(s, side, at, z0, z1); clad(s, u0, u1, 0, 3.6, "tile_jade", 1.2, 1.8, (), 0.004, 0.016, 0.0); lit_door(s, (u0 + u1) / 2); off(s); homes(s, side, at, z0, z1, 3.6, 7, 0.6, fh=3.3)
    if north:
        stall(s, ins, -25, 5.6, 12.4, 0.9, "boxes"); u0, u1 = on(s, ins, -25, -12.4, -6); s.box(u0, u1, 0, 0.9, 0, 0.76, "tile_bone", 0.01); s.box(u0, u1, 0.9, 0.94, 0, 0.8, "steel", 0.004); [(s.prism(rrect(x - 0.3, x + 0.3, 0.6, 0.9, 0.04), 0.1, 0.12, "void", 0), s.tube([(x, 0.94, 0.12), (x, 1.14, 0.12), (x, 1.14, 0.34), (x, 1.05, 0.34)], 0.016, "steel", 8, 0.04), s.lathe((x, 0.93, 0.42), (0, 1, 0), [(0, 0.2), (0.015, 0.2), (0.016, 0.24), (0.018, 0.24)], "plastic_blue" if i % 2 else "steel", 18)) for i, x in enumerate([u0 + 0.6 + j * 1.05 for j in range(6)])]; off(s)
        stall(s, outs, -OZ, 9.6, 13, 0.9, "vend"); stall(s, outs, -OZ, -13, -9.6, 0.9, "shut")
    else:
        stall(s, ins, 25, -11.4, -5.6, 0.9, "parts", "awn_blue"); u0, u1 = on(s, ins, 25, 6, 12.4); s.box(u0, u1, 0, 0.42, 0, 0.8, "planks", 0.01); [carton(s, x, x + 0.5, 0.42, 0.42 + rnd(s, 0.25, 0.6), 0.1, 0.7) for x in [u0 + 0.1 + i * 0.64 for i in range(9)]]; off(s); stall(s, outs, OZ, 9.6, 13, 0.9, "steam", "awn_red"); stall(s, outs, OZ, -13, -9.6, 0.9, "boxes")
    panels(s, -OX, OX, z0, z1, 7, "corr_tin", 2.5, (), 0.04, 0.01); overhead(s, -OX, OX, z0 + 0.5, z1 - 0.5, 7, 0.7, 6, True); lines_(s, ins, q * 25, -OX, OX, (3.85,), 0.14, 6)
    for x in range(-15, 16, 5): bundle(s, (x, rnd(s, 4, 6), z0 + 0.1), (x + rnd(s, -1, 1), rnd(s, 4, 6), z1 - 0.1), 4, 0.3); washing(s, (x + 2, 5.4, z0 + 0.8), (x + 2 + rnd(s, -0.6, 0.6), 5.5, z1 - 0.8), 5) if s.r.random() < 0.6 else None
    for x in (-8, 0.4, 8): s.at = frame((0, 0, 0), (0, 0, -1), (1, 0, 0)); lamp_tube(s, -(z0 + z1) / 2 - 0.7, -(z0 + z1) / 2 + 0.7, 4.0, x); [wire(s, (-(z0 + z1) / 2 + e, 4.05, x), (-(z0 + z1) / 2 + e, 6.9, x), 0, 0.005, n=1) for e in (-0.6, 0.6)]; off(s)
    return s
def lit_door(s, x, w=0.9, h=2.1, mat=None):
    """Somebody's front door, behind an iron gate."""
    mat = mat or s.r.choice(["paint_teal2", "paint_lacquer", "wood_old", "paint_grey"]); s.box(x - w / 2, x + w / 2, 0.03, h, 0.01, 0.045, mat, 0.004); ring(s, x - w / 2 - 0.07, x + w / 2 + 0.07, 0, h + 0.07, 0.07, 0, 0.07, "concrete_dark", 0.004); n = 7; [s.box(x - w / 2 + w * i / n - 0.006, x - w / 2 + w * i / n + 0.006, 0.05, h - 0.03, 0.07, 0.082, "cage", 0) for i in range(n + 1)]; [s.box(x - w / 2, x + w / 2, y - 0.01, y + 0.01, 0.068, 0.084, "cage", 0) for y in (0.2, 0.95, 1.15, h - 0.1)]; s.box(x + w / 2 - 0.12, x + w / 2 - 0.05, 0.98, 1.12, 0.08, 0.1, "brass", 0.003)
    s.box(x + w / 2 + 0.11, x + w / 2 + 0.17, 1.3, 1.4, 0, 0.02, "glow_crt" if s.r.random() < 0.5 else "paint_lacquer", 0.002)
def alley(name, seed, x0, x1, z0, z1, h, along_x):
    """Barely wider than a person, and the only way through."""
    s = new(name, seed, 1.0, 0.9); slabs(s, x0, x1, z0, z1, "wet", 0.9, bevel=0.004, deep=0.04); sides = (("f", z0), ("b", z1)) if along_x else (("l", x0), ("r", x1)); a, b = (x0, x1) if along_x else (z0, z1)
    for side, at in sides:
        u0, u1 = on(s, side, at, a, b); x = u0
        while x < u1 - 0.01: w = min(rnd(s, 1.6, 3), u1 - x); w = u1 - x if u1 - x - w < 0.8 else w; m = s.r.choice(["tile_bone", "tile_pink", "tile_jade", "render_green", "render_blue", "brick_dark", "concrete_dark"]); t = rnd(s, 1.2, 1.7); clad(s, x, x + w, 0, t, m, 0.8, 0.8, (), 0.003, 0.014, 0); clad(s, x, x + w, t, h, s.r.choice(["render_cream", "render_green", "concrete_dark"]), 3, 3, (), 0, 0.01, 0); x += w
        doors = [u0 + 1.3 + i * 3.1 + rnd(s, -0.3, 0.3) for i in range(int((u1 - u0 - 1.4) / 3.1) + 1)]
        for d in doors:
            if d + 0.7 < u1: lit_door(s, d, 0.8, 2.0)
        free = [(p + 0.55, (doors[i + 1] if i + 1 < len(doors) else u1) - 0.6) for i, p in enumerate(doors)]
        for a0, b0 in free:
            if b0 - a0 < 0.7: continue
            m = (a0 + b0) / 2
            if s.r.random() < 0.5:   # letter boxes, dozens of them
                for i in range(int((b0 - a0) / 0.2)):
                    for j in range(4): s.box(a0 + i * 0.2 + 0.008, a0 + (i + 1) * 0.2 - 0.008, 1.15 + j * 0.17, 1.31 + j * 0.17, 0, rnd(s, 0.05, 0.075), s.r.choice(["paint_teal2", "paint_grey", "paint_lacquer", "paint_cream2", "steel"]), 0.004); s.box(a0 + i * 0.2 + 0.04, a0 + (i + 1) * 0.2 - 0.04, 1.27 + j * 0.17, 1.28 + j * 0.17, 0.07, 0.078, "void", 0)
            else:                    # meters, and their wires
                for i in range(int((b0 - a0) / 0.3)): x = a0 + 0.15 + i * 0.3; y = 1.35 + rnd(s, -0.1, 0.25); s.box(x - 0.1, x + 0.1, y, y + 0.28, 0, 0.09, "paint_grey", 0.008); s.lathe((x, y + 0.18, 0.09), (0, 0, 1), [(0, 0.06), (0.015, 0.06), (0.02, 0.05)], "glow_dial", 14); wire(s, (x, y + 0.28, 0.05), (x + rnd(s, -0.2, 0.2), h - 0.25, 0.06), -0.02, 0.008)
        for k in range(5): y = 2.12 + k * 0.1; r = s.r.choice([0.018, 0.025, 0.035, 0.045]); s.cyl((u0, y + rnd(s, -0.02, 0.02), 0.06 + (k % 2) * 0.05), (u1, y, 0.06 + (k % 2) * 0.05), r, s.r.choice(["pipe_grey", "rusty", "copper", "pipe"]), 8, 0)
        bundle(s, (u0, h - 0.2, 0.16), (u1, h - 0.22, 0.16), 7, 0.12, 0.06); off(s)
    panels(s, x0, x1, z0, z1, h, "concrete_dark", 1.2, (), 0.03, 0.01); overhead(s, x0 + (0 if along_x else 0.45), x1 - (0 if along_x else 0.45), z0 + (0.45 if along_x else 0), z1 - (0.45 if along_x else 0), h, 0.24, 4, along_x)
    n = max(1, round((b - a) / 4))
    for i in range(n):
        c = a + (b - a) * (i + 0.5) / n
        if along_x: lamp_tube(s, c - 0.4, c + 0.4, h - 0.42, (z0 + z1) / 2, "glow_tube_g" if i % 2 else "glow_tube")
        else: s.at = frame((0, 0, 0), (0, 0, -1), (1, 0, 0)); lamp_tube(s, -c - 0.4, -c + 0.4, h - 0.42, (x0 + x1) / 2, "glow_tube_g" if i % 2 else "glow_tube"); off(s)
    for side, at in ((("l", x0), ("r", x1)) if along_x else (("f", z0), ("b", z1))): u0, u1 = on(s, side, at, *((z0, z1) if along_x else (x0, x1))); ring(s, u0, u1, -0.3, h, 0.06, -0.01, 0.05, "concrete_dark", 0.004); band(s, u0, u1, 2.7, h, 0.02, "concrete_dark", 0); off(s)
    return s

# ---------------------------------------------------------------- the light well
def gallery(s, x0, x1, z0, z1, y):
    """Concrete poured over older planks, with pipes slung beneath."""
    slabs(s, x0, x1, z0, z1, "concrete_dark", 1.2, y=y, bevel=0.004, deep=0.05); s.box(x0, x1, y - 0.2, y - 0.05, z0, z1, "concrete_dark", 0.01); L = z1 - z0 > x1 - x0
    if L: [s.box(x0, x1, y - 0.32, y - 0.2, z - 0.05, z + 0.05, "iron", 0.004) for z in [z0 + 0.5 + i * 2 for i in range(int((z1 - z0) / 2) + 1)] if z < z1]; [s.cyl((x0 + 0.3 + k * 0.28, y - 0.4, z0), (x0 + 0.3 + k * 0.28, y - 0.4, z1), r, m, 10, 0) for k, (r, m) in enumerate(((0.05, "pipe_grey"), (0.035, "copper"), (0.06, "rusty"), (0.03, "pipe_grey")))]
    else: [s.box(x - 0.05, x + 0.05, y - 0.32, y - 0.2, z0, z1, "iron", 0.004) for x in [x0 + 0.5 + i * 2 for i in range(int((x1 - x0) / 2) + 1)] if x < x1]
def parapet(s, side, at, a, b, y, style=None):
    """A railing in the style of whoever paid for that stretch."""
    u0, u1 = on(s, side, at, a, b); n = max(1, round((u1 - u0) / 1.9)); w = (u1 - u0) / n; z = 0.035
    for i in range(n):
        p, q = u0 + i * w, u0 + (i + 1) * w; k = style or s.r.choice(["bars", "bars", "sheet", "mesh", "blocks"]); s.box(p, q, y + 1.05, y + 1.1, z - 0.03, z + 0.03, s.r.choice(["iron", "paint_teal2", "steel"]), 0.005); s.box(p - 0.02, p + 0.02, y, y + 1.07, z - 0.02, z + 0.02, "iron", 0.003)
        if k == "bars": m = round(w / 0.12); [s.box(p + w * j / m - 0.007, p + w * j / m + 0.007, y + 0.06, y + 1.05, z - 0.007, z + 0.007, "cage", 0) for j in range(1, m)]; s.box(p, q, y + 0.05, y + 0.08, z - 0.012, z + 0.012, "cage", 0)
        elif k == "sheet": s.box(p + 0.03, q - 0.03, y + 0.06, y + 1.0, z - 0.01, z + 0.01, s.r.choice(["corr_tin", "corr_blue", "paint_teal2", "paint_ox"]), 0.002)
        elif k == "mesh": [s.tube([(p + w * j / 9, y + 0.06, z), (min(q, p + w * (j + 3) / 9), y + 1.05 if j + 3 <= 9 else y + 0.06 + 0.99 * (9 - j) / 3, z)], 0.005, "cage", 4, 0) for j in range(9)]; [s.tube([(q - w * j / 9, y + 0.06, z), (max(p, q - w * (j + 3) / 9), y + 1.05 if j + 3 <= 9 else y + 0.06 + 0.99 * (9 - j) / 3, z)], 0.005, "cage", 4, 0) for j in range(9)]
        else: [ring(s, p + 0.03 + (w - 0.06) * a0 / 6, p + 0.03 + (w - 0.06) * (a0 + 1) / 6, y + 0.04 + c * 0.33, y + 0.37 + c * 0.33, 0.045, z - 0.03, z + 0.03, "render_green", 0.004) for a0 in range(6) for c in range(3)]
    s.box(u1 - 0.02, u1 + 0.02, y, y + 1.07, z - 0.02, z + 0.02, "iron", 0.003); off(s)
def stairs(s, x0, x1, zfoot, dz, y0, rise):
    for i in range(STEPS): z = zfoot + dz * i * TREAD; y = y0 + rise * (i + 1) / STEPS; a, b = sorted((z, z + dz * TREAD)); s.box(x0, x1, y - 0.06, y, a, b, "concrete_dark", 0.006); s.box(x0, x1, y - rise / STEPS, y - 0.06, *sorted((z, z + dz * 0.03)), "render_green", 0); s.box(x0, x1, y - 0.012, y + 0.003, *sorted((z, z + dz * 0.04)), "paint_ochre", 0.002)
    L = STEPS * TREAD
    for x in (x0 - 0.02, x1 + 0.02):
        s.at = frame((x, y0, zfoot), (0, 0, dz), (-dz, 0, 0)); s.prism([(0, -0.02), (0.28, -0.02), (L, rise - 0.24), (L, rise + 0.02), (0, 0.2)], -0.02, 0.02, "iron", 0.003); k = rise / L; [s.cyl((q, k * q + 0.1, 0), (q, k * q + 1.1, 0), 0.014, "iron", 6) for q in [0.1 + i * 0.46 for i in range(9)]]; [s.cyl((0, h, 0), (L, rise + h, 0), 0.02 if h > 1 else 0.012, "paint_teal2", 8) for h in (1.1, 0.65)]; off(s)
def well():
    s = new("warr_well", 71, 1.7, 1.6); street(s, -WX, WX, -WZ, WZ); g = WX - GAL
    walls = dict(l=(-WX, -WZ, WZ, [(3.25, 4.95, 0, 2.7), (-1.4, 0, G2, G2 + 2.3)]), r=(WX, -WZ, WZ, [(-4.95, -3.25, 0, 2.7), (2, 4, 0, 2.4), (3.6, 5, G1, G1 + 2.3)]), f=(-WZ, -WX, WX, [(-2.95, -1.25, 0, 2.7)]), b=(WZ, -WX, WX, [(1.25, 2.95, 0, 2.7)]))
    for side, (at, a, b, hs) in walls.items():
        H = hol(side, *hs); u0, u1 = on(s, side, at, a, b); long_ = side in "lr"
        for y0, y1 in (((0, G1), (G1, G2), (G2, 9.6)) if long_ else ((0, G1), (G1, G2))):    # beside the walks nothing may stand out
            x = u0
            while x < u1 - 0.01:
                w = min(rnd(s, 2.2, 4.4), u1 - x); w = u1 - x if u1 - x - w < 1.6 else w; m = s.r.choice(WALLS[:-2]); clad(s, x, x + w, y0, y1 - 0.2, m, 1.1, 1.6, H, 0.004, 0.018, 0.0); c = x + rnd(s, 0.7, max(0.71, w - 0.7))
                if not cut_any((c - 0.6, c + 0.6, y0, y0 + 2.2), H): s.at = s.at @ Matrix.Translation((0, y0, 0)); lit_door(s, c); s.at = s.at @ Matrix.Translation((0, -y0, 0))
                for q in (c - 1.35, c + 1.35):
                    if x + 0.5 < q < x + w - 0.5 and not cut_any((q - 0.6, q + 0.6, y0 + 0.8, y0 + 2.3), H): l = pane(s); s.box(q - 0.4, q + 0.4, y0 + 1.1, y0 + 2.1, 0.02, 0.03, l, 0); ring(s, q - 0.45, q + 0.45, y0 + 1.05, y0 + 2.15, 0.06, 0.01, 0.06, "paint_teal2", 0.004); [s.box(q - 0.4 + i * 0.16, q - 0.39 + i * 0.16, y0 + 1.1, y0 + 2.1, 0.05, 0.06, "cage", 0) for i in range(6)]
                x += w
        for c0, c1, d0, d1 in H: s.at = s.at @ Matrix.Translation((0, d0, 0)); portalframe(s, c0, c1, 0, d1 - d0, s.r.choice(["paint_teal2", "paint_lacquer"]), "iron", 0.13, 0.06); s.at = s.at @ Matrix.Translation((0, -d0, 0))
        off(s); homes(s, side, at, a, b, 9.6 if long_ else G2, TOP, 1.25 if not long_ else 1.5, (), 2.5, 2.9)
        for y in (3.0, 6.4) if long_ else (3.0,): lines_(s, side, at, a, b, (y,), 0.12, 5)
        for y in (10.2, 15.8, 21.4): lines_(s, side, at, a, b, (y,), 1.0 if not long_ else 1.2, 4)
    # galleries, the bridge, the stairs
    for q in (-1, 1):
        a, b = sorted((q * g, q * WX)); gallery(s, a, b, -WZ, WZ, G1); gallery(s, a, b, -WZ, WZ, G2); c, d = sorted((q * (WZ - GAL), q * WZ)); gallery(s, -g, g, c, d, G1)
    gallery(s, -g, g, -0.8, 0.8, G2); [X_(s, (-g, G2 - 0.25, z), (g, G2 - 0.25, z)) for z in (-0.74, 0.74)]; top = 10 - STEPS * TREAD; f2 = -8; t2 = f2 + STEPS * TREAD
    gallery(s, -g, -g + 1.2, top - 1.3, top, G1); gallery(s, g - 1.2, g, f2 - 1.3, f2, G1); gallery(s, g - 1.2, g, t2, t2 + 1.3, G2); stairs(s, -g, -g + 1.2, 10, -1, 0, G1); stairs(s, g - 1.2, g, f2, 1, G1, G1)
    wz = WZ - GAL
    for a, b, y in ((-wz, top - 1.3, G1), (9.1, wz, G1), (-WZ, -0.8, G2), (0.8, WZ, G2)): parapet(s, "r", -g, a, b, y)
    for a, b, y in ((-wz, f2 - 1.3, G1), (f2, wz, G1), (-WZ, f2 + 0.9, G2), (t2 + 1.3, -0.8, G2), (0.8, WZ, G2)): parapet(s, "l", g, a, b, y)
    parapet(s, "f", -wz - 0.035, -g, g, G1); parapet(s, "b", wz + 0.035, -g, g, G1); [parapet(s, sd, at, -g, g, G2, "bars") for sd, at in (("b", 0.835), ("f", -0.835))]
    parapet(s, "l", -g + 1.2, top - 1.3, top, G1, "bars"); parapet(s, "f", top - 1.37, -g, -g + 1.2, G1, "bars"); parapet(s, "r", g - 1.2, f2 - 1.3, f2, G1, "bars"); parapet(s, "f", f2 - 1.37, g - 1.2, g, G1, "bars"); parapet(s, "r", g - 1.2, t2, t2 + 1.3, G2, "bars"); parapet(s, "b", t2 + 1.37, g - 1.2, g, G2, "bars")
    shrine(s); standpipe(s); tiles(s); [heap(s, sd, -WX if sd == "l" else WX, a, b, d, h) for sd, a, b, d, h in HEAPS]
    s.box(3.2, 4.1, 0, 1.3, -11.9, -11.2, "plastic_green", 0.03); s.box(3.17, 4.13, 1.3, 1.4, -11.93, -11.17, "plastic_green", 0.02); [s.soft(3.2 + i * 0.28, 3.55 + i * 0.28, 1.36, 1.62, -11.85, -11.3, "rubber", 0.1, 0.05, 6) for i in range(3)]
    # lines of washing and wire from side to side, all the way up; far above, the lamps that stand in for a sky
    for i in range(20):
        y = 10 + i * 0.95
        if i % 3 == 0: bundle(s, (-WX + 0.6, y + rnd(s, -0.5, 1), rnd(s, -10, 10)), (WX - 0.6, y + rnd(s, -0.5, 1), rnd(s, -10, 10)), 5, 0.6, 0.07, 0.014)
        elif i % 3 == 1: z = rnd(s, -10, 10); washing(s, (-WX + 1.3, y, z), (WX - 1.3, y + rnd(s, -0.4, 0.4), z + rnd(s, -1.5, 1.5)), 11)
        else: x = rnd(s, -4.5, 4.5); bundle(s, (x, y, -WZ + 0.8), (x + rnd(s, -2, 2), y, WZ - 0.8), 4, 0.9, 0.06, 0.014)
    panels(s, -WX, WX, -WZ, WZ, TOP, "paint_dark", 2.0, (), 0.05, 0.02)
    for i in range(4):
        for j in range(7): x, z = -5.1 + i * 3.4, -10.2 + j * 3.4; dead = s.r.random() < 0.3; striplight(s, x - 1.3, x + 1.3, z - 0.7, z + 0.7, TOP - 0.06, "iron", "win_dark" if dead else "glow_skylamp")
    for i in range(7): x, z = rnd(s, -5, 5), rnd(s, -10, 10); s.cyl((x, TOP - 2.4, z), (x, TOP, z), 0.02, "iron", 6); [s.cyl((x - 0.5 + k * 0.06, TOP - 2.2 + k * 0.28, z), (x + 0.5 - k * 0.06, TOP - 2.2 + k * 0.28, z), 0.008, "steel", 5) for k in range(6)]
    return s
def X_(s, a, b, mat="paint_lacquer"): s.box(a[0], b[0], a[1] - 0.16, a[1] + 0.05, a[2] - 0.05, a[2] + 0.05, mat, 0.01)
def shrine(s):
    """The first module of the station, a steel drum on its side. Everything else was built round it. Now an altar at one end and the residents' office at the other."""
    s.node("shrine"); y, r = 1.55, 1.5
    s.box(-1.9, 1.9, 0, 0.12, 2.4, 6.0, "stone", 0.02); s.lathe((0, y, 2.62), (0, 0, 1), [(0, r * 0.93), (0.05, r), (0.6, r), (0.62, r + 0.05), (0.74, r + 0.05), (0.76, r), (2.4, r), (2.42, r + 0.05), (2.54, r + 0.05), (2.56, r), (3.2, r), (3.25, r * 0.93)], "hull_relic", 40)
    for q in (-1, 1): s.prism([(q * 0.5, 0.1), (q * 1.75, 0.1), (q * 1.75, 0.5), (q * 1.2, 0.75), (q * 0.6, 0.35)][::q], 2.9, 5.8, "concrete_dark", 0.02); [s.box(q * 1.8 - 0.07, q * 1.8 + 0.07, 0.12, 3.0, z - 0.07, z + 0.07, "paint_lacquer", 0.015) for z in (2.5, 4.2, 5.9)]
    # a tiled roof somebody thought it deserved
    for q in (-1, 1):
        s.at = frame((0, 3.1, 0), (0, 0, -q), (q, 0, 0)) @ Matrix.Rotation(0.5, 4, 'X'); u0, u1 = sorted((-q * 2.1, -q * 6.3)); s.box(u0, u1, 0.1, 0.16, -0.1, 2.35, "paint_lacquer", 0.01); n = 16; [s.cyl((u0 + (u1 - u0) * (i + 0.5) / n, 0.17, -0.05), (u0 + (u1 - u0) * (i + 0.5) / n, 0.17, 2.42), 0.06, "roof_tile", 8) for i in range(n)]
    off(s); s.cyl((0, 3.3, 2.0), (0, 3.3, 6.4), 0.09, "roof_tile", 12); [s.lathe((0, 3.3, z), (0, 0.8, 0.6 * d), [(0, 0.09), (0.3, 0.1), (0.5, 0.02)], "brass", 12) for z, d in ((2.0, -1), (6.4, 1))]
    # north end: the hatch stands open on the altar
    s.lathe((0, y, 2.615), (0, 0, -1), [(0, 1.02), (0.06, 1.06), (0.1, 1.02), (0.1, 0.9), (0, 0.88)], "brass", 40); s.lathe((0, y, 2.6), (0, 0, -1), [(0, 0.88), (0.004, 0.88)], "altar_red", 36); s.box(-1.2, 1.2, 0, 0.74, 1.92, 2.4, "paint_lacquer", 0.012); s.box(-1.25, 1.25, 0.74, 0.8, 1.88, 2.44, "walnut", 0.01); [s.plate(-1.1 + i * 0.75, -0.42 + i * 0.75, 0.12, 0.64, 1.9, 1.922, "brass", 0.03, 0.003) if False else s.box(-1.1 + i * 0.75, -0.42 + i * 0.75, 0.14, 0.62, 1.905, 1.925, "brass", 0.004) for i in range(3)]
    s.lathe((0, 0.8, 2.12), (0, 1, 0), [(0, 0.11), (0.03, 0.1), (0.05, 0.15), (0.16, 0.18), (0.18, 0.18), (0.18, 0.15), (0.12, 0.14)], "brass", 24); [s.cyl((rnd(s, -0.08, 0.08), 0.94, 2.12 + rnd(s, -0.08, 0.08)), (rnd(s, -0.13, 0.13), 1.3, 2.12 + rnd(s, -0.1, 0.1)), 0.0035, "paint_lacquer", 4) for _ in range(14)]; [s.lathe((x, 0.8, 2.15), (0, 1, 0), [(0, 0.05), (0.02, 0.05), (0.03, 0.02), (0.2, 0.02), (0.21, 0.045), (0.22, 0.02), (0.34, 0.018)], "brass", 14) for x in (-0.45, 0.45)]; [s.lathe((x, 1.14, 2.15), (0, 1, 0), [(0, 0.012), (0.05, 0.016), (0.09, 0.002)], "glow_candle", 8) for x in (-0.45, 0.45)]
    [s.lathe((x, 0.8, 2.2), (0, 1, 0), [(0, 0.07), (0.03, 0.09), (0.04, 0.085)], "plastic_white", 14) for x in (-0.85, 0.85)]; [s.lathe((x + a, 0.84 + b, 2.2 + c), (0, 1, 0), [(0, 0.02), (0.03, 0.045), (0.06, 0.04), (0.08, 0.01)], "terracotta", 8) for x in (-0.85, 0.85) for a, b, c in ((-0.04, 0, 0), (0.04, 0, 0.02), (0, 0, -0.04), (0, 0.06, 0))]
    s.soft(-0.22, 0.22, 0.95, 1.5, 2.46, 2.58, "brass", 0.1, 0.04, 8); s.lathe((0, 1.5, 2.5), (0, 1, 0), [(0, 0.06), (0.05, 0.11), (0.14, 0.12), (0.22, 0.06), (0.25, 0.03)], "brass", 18)
    # red lanterns, the board's frame at the other end
    for x, z in ((-1.5, 2.1), (1.5, 2.1), (-1.5, 6.3), (1.5, 6.3)): s.cyl((x, 2.9, z), (x, 2.62, z), 0.006, "iron", 5); s.lathe((x, 2.28, z), (0, 1, 0), [(0, 0.06), (0.02, 0.1), (0.08, 0.17), (0.17, 0.19), (0.26, 0.17), (0.32, 0.1), (0.34, 0.06)], "glow_lantern", 18); [s.lathe((x, yy, z), (0, 1, 0), [(0, 0.08), (0.03, 0.08)], "brass", 12) for yy in (2.26, 2.61)]; s.cyl((x, 2.26, z), (x, 2.08, z), 0.014, "paint_lacquer", 6)
    s.box(-1.5, 1.5, 0.7, 0.8, 5.96, 6.2, "steel", 0.006); s.box(-1.5, 1.5, 0.8, 2.5, 5.86, 6.04, "paint_lacquer", 0.01); ring(s, -1.5, 1.5, 0.8, 2.5, 0.08, 6.03, 6.12, "brass", 0.006); s.node("body")
def standpipe(s):
    """Water for anybody without a tap, and the queue of buckets for it."""
    s.box(2.9, 5, 0, 0.1, 8.6, 9.9, "concrete_dark", 0.01); ring_(s, 2.9, 5, 8.6, 9.9, 0.1, 0.1, 0.34, "tile_bone", 0.01); s.box(4.7, 4.95, 0.1, 1.2, 8.7, 9.8, "tile_bone", 0.01)
    for i in range(4): z = 8.85 + i * 0.27; s.tube([(4.72, 0.95, z), (4.5, 0.95, z), (4.5, 0.86, z)], 0.018, "brass", 8, 0.05); s.lathe((4.6, 0.97, z), (0, 1, 0), [(0, 0.01), (0.04, 0.01), (0.045, 0.035), (0.06, 0.035)], "paint_lacquer", 8)
    for x, z in ((4.4, 8.9), (4.3, 9.4), (3.9, 9.0), (3.6, 9.5), (3.3, 9.0)): s.lathe((x, 0.1, z), (0, 1, 0), [(0, 0.12), (0.28, 0.16), (0.29, 0.17), (0.3, 0.16), (0.3, 0.14), (0.22, 0.135)], s.r.choice(PLAS), 18); s.lathe((x, 0.32, z), (0, 1, 0), [(0, 0.135), (0.002, 0.135)], "puddle", 14)
    s.tube([(4.85, 1.2, 9.2), (4.85, 2.4, 9.2), (4.85, 3.0, 9.2)], 0.04, "pipe_grey", 10); s.tube([(4.85, 2.95, 9.2), (4.85, 2.95, 10.9)], 0.04, "pipe_grey", 10)
def tiles(s):
    """A folding table, stools and a game nobody has finished."""
    s.box(-3.36, -2.44, 0.69, 0.74, -7.46, -6.54, "paint_teal2", 0.01); s.box(-3.3, -2.5, 0.738, 0.743, -7.4, -6.6, "carpet_green", 0); [s.tube([(x, 0, z), (2 * -2.9 - x, 0.69, z)], 0.014, "iron", 6, 0) for x in (-3.3, -2.5) for z in (-7.4, -6.6)]
    for q in range(4):
        for i in range(13): u = -0.26 + i * 0.043; a, b = [(u, -0.3), (0.3, u), (-u, 0.3), (-0.3, -u)][q]; w, d = (0.019, 0.013) if q % 2 == 0 else (0.013, 0.019); s.box(-2.9 + a - w, -2.9 + a + w, 0.743, 0.795, -7 + b - d, -7 + b + d, "tile_white", 0.002)
    for i in range(22): a, b = rnd(s, -0.2, 0.2), rnd(s, -0.2, 0.2); s.box(-2.9 + a - 0.019, -2.9 + a + 0.019, 0.743, 0.765, -7 + b - 0.026, -7 + b + 0.026, "tile_white", 0.002)
    for x, z in ((-4.0, -7.0), (-1.8, -7.0), (-2.9, -8.1)): s.lathe((x, 0, z), (0, 1, 0), [(0, 0.17), (0.4, 0.13), (0.43, 0.15), (0.45, 0.15)], s.r.choice(PLAS), 14)

# ---------------------------------------------------------------- rooms
def walls4(s, x0, x1, z0, z1, h, low, high, split, doors, floor_="tile_floor", fs=0.6, top="concrete_dark", y=0.0):
    """Floor, two-tone walls with openings, ceiling. doors: side -> [(a, b, y0, y1)]."""
    slabs(s, x0, x1, z0, z1, floor_, fs, y=y, bevel=0.002)
    for side, at, a, b in (("l", x0, z0, z1), ("r", x1, z0, z1), ("f", z0, x0, x1), ("b", z1, x0, x1)):
        H = hol(side, *doors.get(side, [])); u0, u1 = on(s, side, at, a, b); clad(s, u0, u1, y, y + split, low, 1.0, 0.8, H, 0.003, 0.014, 0); clad(s, u0, u1, y + split, y + h, high, 2.0, 2.0, H, 0.002, 0.012, 0); band(s, u0, u1, y + split - 0.03, y + split + 0.03, 0.022, "wood_old", 0.003, H)
        for c0, c1, d0, d1 in H: ring(s, c0 - 0.06, c1 + 0.06, d0 - (0.3 if d0 == y else 0.06), d1 + 0.06, 0.06, -0.2, 0.05, "paint_teal2", 0.004)
        off(s)
    panels(s, x0, x1, z0, z1, y + h, top, 1.3, (), 0.02, 0.008)
def noodle():
    s = new("warr_noodle", 72, 1.0, 0.9); walls4(s, 7.4, 12.6, 1, 9, 3, "tile_bone", "render_cream", 1.5, dict(l=[(2, 4, 0, 2.4)], r=[(2, 4, 0, 2.4), (6, 8.6, 1.05, 2.3)]))
    s.box(7.9, 12.1, 0, 0.1, 5.06, 5.7, "concrete_dark", 0.006); s.box(7.92, 12.08, 0.1, 1.0, 5.08, 5.66, "tile_jade", 0.008); s.box(7.86, 12.14, 1.0, 1.06, 4.96, 5.72, "walnut", 0.012); s.box(7.92, 12.08, 1.06, 1.3, 5.5, 5.66, "steel", 0.006); s.cyl((7.95, 0.22, 5.0), (12.05, 0.22, 5.0), 0.02, "brass", 10)
    for i in range(5): x = 8.4 + i * 0.8; stool(s, x, 4.62, 0, 0.66, "plastic_red", "steel"); s.lathe((x, 1.06, 5.2), (0, 1, 0), [(0, 0.05), (0.02, 0.05), (0.03, 0.07), (0.09, 0.105), (0.095, 0.1), (0.06, 0.08)], "plastic_white", 18) if i != 2 else None; s.lathe((x, 1.12, 5.2), (0, 1, 0), [(0, 0.085), (0.002, 0.085)], "stew", 14) if i != 2 else None
    for x in (8.0, 9.6, 11.2): s.lathe((x, 1.3, 5.58), (0, 1, 0), [(0, 0.035), (0.1, 0.035)], "bamboo", 10); [s.cyl((x + rnd(s, -0.02, 0.02), 1.32, 5.58), (x + rnd(s, -0.04, 0.04), 1.52, 5.58 + rnd(s, -0.03, 0.03)), 0.003, "planks", 4) for _ in range(7)]; s.lathe((x + 0.14, 1.3, 5.58), (0, 1, 0), [(0, 0.025), (0.1, 0.025), (0.13, 0.01), (0.15, 0.01)], "bottle_red", 10)
    s.box(7.4, 12.6, 0, 0.86, 8.2, 9, "steel", 0.008); s.box(7.4, 12.6, 0.86, 0.92, 8.16, 9, "steel", 0.006)
    for i, x in enumerate((8.1, 9.0, 9.9, 10.8)): s.lathe((x, 0.92, 8.6), (0, 1, 0), [(0, 0.26), (0.04, 0.28), (0.05, 0.2)], "iron", 18); s.lathe((x, 0.96, 8.6), (0, 1, 0), [(0, 0.15), (0.01, 0.15)], "glow_heat", 14); s.lathe((x, 1.0, 8.6), (0, 1, 0), [(0, 0.25), (0.36, 0.25), (0.37, 0.265), (0.38, 0.25)], "steel", 22) if i != 1 else s.lathe((x, 1.0, 8.6), (0, 1, 0), [(0, 0.08), (0.05, 0.2), (0.12, 0.3), (0.13, 0.31), (0.13, 0.28)], "iron", 22)
    s.box(11.5, 12.4, 0.92, 1.0, 8.3, 8.9, "planks", 0.008); [s.lathe((11.7 + i * 0.16, 1.0, 8.55 + (i % 2) * 0.12), (0, 1, 0), [(0, 0.05), (0.04, 0.07), (0.07, 0.04)], "grain", 10) for i in range(5)]
    s.at = frame((0, 0, 9), (-1, 0, 0), (0, 0, -1)); s.prism([(-12.6, 1.95), (-7.4, 1.95), (-7.4, 3.0), (-12.6, 3.0)], 0.0, 0.5, "steel", 0.01); s.box(-12.6, -7.4, 1.9, 2.0, 0.0, 0.98, "steel", 0.01); s.box(-12.4, -7.6, 1.885, 1.9, 0.3, 0.5, "glow_tube", 0); off(s)
    s.at = frame((7.4, 0, 0), (0, 0, -1), (1, 0, 0)); shelves(s, -8.15, -5.05, 0.3, 2.05, 0.45, 4, "food"); off(s); s.box(12.5, 12.6 + 0.4, 1.0, 1.05, 6, 8.6, "steel", 0.006)
    for x in (8.6, 10.0, 11.4): s.cyl((x, 2.5, 5.3), (x, 3, 5.3), 0.005, "iron", 5); s.lathe((x, 2.2, 5.3), (0, 1, 0), [(0, 0.05), (0.02, 0.1), (0.1, 0.16), (0.2, 0.16), (0.28, 0.1), (0.3, 0.05)], "glow_lantern", 16)
    s.at = frame((0, 0, 1), (1, 0, 0), (0, 0, 1)); s.box(9.3, 10.3, 1.7, 2.3, 0.01, 0.06, "plastic", 0.01); s.box(9.34, 10.26, 1.74, 2.26, 0.06, 0.062, "glow_crt", 0); off(s); overhead(s, 7.7, 12.3, 1, 8, 3, 0.2, 4); return s
def clinic():
    s = new("warr_clinic", 73, 1.0, 0.9); walls4(s, -12.6, -7.4, -9, -2, 2.8, "tile_bone", "render_green", 1.6, dict(l=[(-4.3, -2.9, 0, 2.3)]), "tile_floor", 0.4)
    # the chair
    s.lathe((-10.1, 0, -6.4), (0, 1, 0), [(0, 0.36), (0.03, 0.36), (0.05, 0.1), (0.34, 0.09), (0.36, 0.2)], "steel", 26); s.soft(-10.36, -9.84, 0.4, 0.54, -6.9, -5.9, "hide_teal", 0.05, 0.02); s.at = Matrix.Translation((-10.1, 0.5, -6.9)) @ Matrix.Rotation(-0.5, 4, 'X'); s.soft(-0.25, 0.25, 0, 0.75, -0.12, 0, "hide_teal", 0.05, 0.02); s.soft(-0.13, 0.13, 0.78, 0.98, -0.1, 0, "hide_teal", 0.05, 0.02); off(s); s.soft(-10.32, -9.88, 0.22, 0.5, -5.9, -5.66, "hide_teal", 0.05, 0.01); [s.soft(x - 0.04, x + 0.04, 0.62, 0.7, -6.8, -6.2, "hide_black", 0.03, 0.005) for x in (-10.42, -9.78)]
    s.tube([(-9.5, 0, -6.6), (-9.5, 1.9, -6.6), (-9.9, 2.15, -6.5)], 0.025, "steel", 10, 0.2); s.lathe((-10.0, 2.16, -6.45), (-0.1, -1, 0.1), [(0, 0.06), (0.03, 0.17), (0.06, 0.18)], "paint_cream2", 20); s.lathe((-10.005, 2.1, -6.445), (-0.1, -1, 0.1), [(0, 0.14), (0.01, 0.14)], "glow_clinic", 18); s.box(-9.66, -9.3, 0.95, 0.98, -6.3, -5.95, "steel", 0.005); [s.cyl((-9.6 + i * 0.05, 0.985, -6.25), (-9.6 + i * 0.05, 0.985, -6.05), 0.004, "steel", 5) for i in range(6)]
    # teeth, jars, drawers
    s.at = frame((0, 0, -9), (1, 0, 0), (0, 0, 1)); s.box(-12.6, -7.4, 0, 0.9, 0, 0.48, "paint_cream2", 0.01); s.box(-12.6, -7.4, 0.9, 0.94, 0, 0.5, "steel", 0.004); [front(s, -12.56 + i * 0.74, -11.86 + i * 0.74, 0.1 + j * 0.39, 0.46 + j * 0.39, 0.48, "paint_cream2") for i in range(7) for j in range(2)]; shelves(s, -12.5, -7.5, 1.2, 2.08, 0.28, 2, "food"); [s.lathe((-12.3 + i * 0.36, 0.94, 0.24), (0, 1, 0), [(0, 0.06), (0.16, 0.06), (0.17, 0.065), (0.2, 0.05)], s.r.choice(["bottle_clear", "bottle_green", "lens_clear"]), 14) for i in range(13)]; off(s)
    bench(s, -12.55, -12.12, -7.6, -5.2, 0, "hide_teal", "steel"); s.box(-8.5, -7.45, 0, 0.12, -5.2, -3.6, "plate", 0.01); s.box(-8.46, -7.42, 0.12, 1.0, -5.16, -3.64, "paint_cream2", 0.02); s.box(-8.5, -7.42, 1.0, 1.05, -5.2, -3.6, "steel", 0.006); s.at = frame((-8.3, 0, 0), (0, 0, 1), (-1, 0, 0)); s.box(-5.0, -3.8, 1.05, 1.34, -0.1, 0.04, "plastic", 0.01); s.box(-4.9, -3.9, 1.09, 1.31, 0.04, 0.045, "glow_med", 0); off(s)
    for z in (-7.2, -4.0): s.at = frame((0, 0, z), (1, 0, 0), (0, 0, 1)); lamp_tube(s, -11, -9, 2.66, 0, "glow_clinic"); off(s)
    s.at = frame((0, 0, -2), (-1, 0, 0), (0, 0, -1)); [s.box(8 + i * 0.62, 8.5 + i * 0.62, 1.3, 1.9, 0.01, 0.03, "xray", 0.002) for i in range(5)]; off(s); overhead(s, -12.3, -7.7, -9, -2, 2.8, 0.14, 3); return s
def pawn():
    s = new("warr_pawn", 74, 1.0, 0.9); walls4(s, -12.6, -6.6, 13.4, 20.6, 2.8, "walnut", "render_green", 1.3, dict(l=[(16.3, 17.7, 0, 2.3)]), "planks", 0.9)
    s.box(-10, -9.1, 0, 1.05, 13.4, 20.6, "walnut", 0.012); s.box(-10.1, -9.0, 1.05, 1.11, 13.4, 20.6, "steel", 0.006); s.box(-9.75, -9.45, 2.55, 2.8, 13.4, 20.6, "walnut", 0.01); n = 60
    for i in range(n + 1):
        z = 13.45 + 7.1 * i / n
        if not 16.6 < z < 17.4: s.cyl((-9.6, 1.1, z), (-9.6, 2.56, z), 0.009, "brass", 6, 0)
    for y in (1.5, 2.1): [s.box(-9.62, -9.58, y - 0.015, y + 0.015, a, b, "brass", 0.002) for a, b in ((13.4, 16.6), (17.4, 20.6))]
    ring_(s, -9.64, -9.56, 16.55, 17.45, 0.001, 1.1, 1.15, "brass", 0); [s.box(-9.65, -9.55, 1.1, 2.1, z - 0.03, z + 0.03, "brass", 0.004) for z in (16.57, 17.43)]; s.box(-9.65, -9.55, 2.07, 2.13, 16.55, 17.45, "brass", 0.004)
    s.at = frame((-6.6, 0, 0), (0, 0, 1), (-1, 0, 0)); shelves(s, 13.5, 20.5, 0.1, 2.35, 0.55, 5); off(s)
    for a, b in ((13.4, 15.6), (18.6, 20.6)):      # glass cases of other people's things
        s.box(-12.6, -11.9, 0, 0.5, a, b, "walnut", 0.01); s.box(-12.58, -11.92, 0.5, 1.86, a + 0.02, b - 0.02, "glass_rail", 0); [s.box(-12.6, -11.9, y, y + 0.015, a, b, "lens_clear" if y > 0.6 else "walnut", 0) for y in (0.5, 0.95, 1.4)]; s.box(-12.6, -11.88, 1.86, 1.9, a, b, "walnut", 0.006); [s.box(x - 0.02, x + 0.02, 0.5, 1.88, z - 0.02, z + 0.02, "brass", 0.003) for x in (-12.57, -11.92) for z in (a + 0.02, b - 0.02)]; s.box(-12.5, -12.0, 1.845, 1.86, a + 0.1, b - 0.1, "glow_tube", 0)
        for y in (0.515, 0.965, 1.415):
            z = a + 0.12
            while z < b - 0.15: k = s.r.random(); w = rnd(s, 0.1, 0.24); s.box(-12.45, -12.1, y, y + rnd(s, 0.05, 0.25), z, z + w, s.r.choice(["brass", "steel", "plastic", "hide_oxblood", "walnut", "pcb"]), 0.008) if k < 0.5 else s.lathe((-12.25, y, z + w / 2), (0, 1, 0), [(0, w * 0.4), (0.03, w * 0.3), (rnd(s, 0.08, 0.26), w * 0.42), (0.28, w * 0.1)], s.r.choice(["brass", "steel", "copper", "mirror"]), 14); z += w + 0.05
    for z in (15.2, 18.8): s.at = frame((0, 0, z), (1, 0, 0), (0, 0, 1)); lamp_tube(s, -12, -10.6, 2.62, 0, "glow_tube_g"); off(s); pendant(s, -8.2, 2.8, 2.2, z)
    return s
def pendant(s, x, top, y, z): s.cyl((x, y, z), (x, top, z), 0.006, "iron", 6); s.lathe((x, y + 0.05, z), (0, -1, 0), [(0, 0.03), (0.03, 0.06), (0.14, 0.17), (0.15, 0.17)], "lamp_green", 18); s.lathe((x, y - 0.03, z), (0, -1, 0), [(0, 0.05), (0.05, 0.06), (0.08, 0.02)], "glow_lamp", 12)
def drone(s, c, r, mat):
    """A courier drone, whole or nearly."""
    x, y, z = c; s.soft(x - r * 0.5, x + r * 0.5, y, y + r * 0.35, z - r * 0.35, z + r * 0.35, mat, 0.05, 0.01, 6); s.lathe((x, y + r * 0.15, z + r * 0.34), (0, -0.2, 1), [(0, r * 0.12), (0.03, r * 0.12)], "lens", 12)
    for a in (0.7, 2.4, 3.9, 5.6): u, v = math.cos(a) * r * 1.1, math.sin(a) * r * 1.1; s.tube([(x, y + r * 0.2, z), (x + u, y + r * 0.28, z + v)], 0.014, "plastic", 6, 0); s.lathe((x + u, y + r * 0.2, z + v), (0, 1, 0), [(0, 0.03), (0.08, 0.03)], "steel", 8); s.tube([(x + u + r * 0.45 * math.cos(t), y + r * 0.34, z + v + r * 0.45 * math.sin(t)) for t in [math.tau * i / 14 for i in range(15)]], 0.009, mat, 5, 0); t = rnd(s, 0, 3); s.box(x + u - 0.012, x + u + 0.012, y + r * 0.33, y + r * 0.34, z + v - r * 0.42, z + v + r * 0.42, "plastic", 0)
def under(s, x, z0, z1, side):
    """A box on the shelf under a bench, its front to the room."""
    w = rnd(s, 0.32, 0.6); h = rnd(s, 0.2, 0.5); on(s, "f" if side > 0 else "b", z0 if side > 0 else z1, 0, 1); a, b = (x, x + w) if side > 0 else (-x - w, -x); carton(s, a, b, 0.24, 0.24 + h, 0.12, 0.68); off(s)
def repair():
    s = new("warr_repair", 75, 1.1, 1.0); walls4(s, 2.8, 12.6, -23, -14.6, 3.4, "paint_teal2", "corr_tin", 1.2, dict(r=[(-20.4, -17.6, 0, 2.8)]), "floor_grey", 1.2)
    s.at = frame((2.8, 0, 0), (0, 0, -1), (1, 0, 0)); shelves(s, 14.7, 22.9, 0.1, 2.4, 0.7, 5); off(s)
    for z0, z1, side in ((-23, -22.2, 1), (-15.4, -14.6, -1)):
        s.box(3.7, 12.5, 0.92, 1.0, z0, z1, "planks", 0.01); [s.box(x - 0.04, x + 0.04, 0, 0.92, z - 0.04, z + 0.04, "iron", 0.004) for x in (3.8, 6.7, 9.6, 12.4) for z in (z0 + 0.08, z1 - 0.08)]; s.box(3.8, 12.4, 0.2, 0.24, z0 + 0.05, z1 - 0.05, "iron", 0.004); [under(s, x, z0, z1, side) for x in [3.9 + i * 0.75 for i in range(11)]]
        m = (z0 + z1) / 2; [s.box(x, x + rnd(s, 0.1, 0.3), 1.0, 1.0 + rnd(s, 0.03, 0.2), m + rnd(s, -0.3, 0), m + rnd(s, 0.05, 0.3), s.r.choice(["pcb", "steel", "plastic", "paint_signal", "copper"]), 0.008) for x in [3.8 + i * 0.42 for i in range(20)]]; drone(s, (5.2, 1.0, m), 0.42, "plastic_yellow"); drone(s, (10.4, 1.0, m), 0.36, "plastic_white")
        for x in (7.2, 9.0): s.tube([(x, 1.0, m - side * 0.3), (x, 1.55, m - side * 0.3), (x + 0.2, 1.7, m)], 0.014, "steel", 6, 0.08); s.lathe((x + 0.2, 1.74, m), (0, -1, 0), [(0, 0.04), (0.08, 0.11), (0.09, 0.11)], "paint_lacquer", 14); s.lathe((x + 0.2, 1.665, m), (0, -1, 0), [(0, 0.08), (0.01, 0.08)], "glow_lamp", 12)
        on(s, "f" if side > 0 else "b", -23 if side > 0 else -14.6, 3, 12); sg = 1 if side > 0 else -1
        for i in range(26): x = sg * (4 + i * 0.32); h = rnd(s, 0.14, 0.3); s.box(x - 0.014, x + 0.014, 1.95 - h, 1.95, 0.02, 0.04, "steel", 0.003); s.box(x - 0.03, x + 0.03, 1.95 - h - 0.06, 1.95 - h + 0.02, 0.02, 0.045, s.r.choice(["steel", "plastic_red", "iron"]), 0.004)
        off(s)
    # the counter
    s.box(7.25, 8.05, 0, 0.1, -20.6, -16.4, "iron", 0.006); s.box(7.28, 8.0, 0.1, 1.05, -20.58, -16.42, "paint_signal", 0.015); s.box(7.2, 8.12, 1.05, 1.12, -20.62, -16.38, "steel", 0.008); [s.plate(0, 0.1, 0, 0.1, 0, 0.01, "steel") if False else s.box(8.0, 8.015, 0.2, 0.95, -20.5 + i * 0.7, -19.9 + i * 0.7, "dplate", 0.004) for i in range(6)]
    # on the jig: a manoeuvring thruster in pieces
    s.box(4.8, 6, 0, 0.12, -18.8, -16.6, "iron", 0.01); [s.box(x - 0.05, x + 0.05, 0.12, 0.5, z - 0.05, z + 0.05, "paint_ochre", 0.006) for x in (4.9, 5.9) for z in (-18.6, -16.8)]; s.lathe((5.4, 0.62, -18.7), (0, 0, 1), [(0, 0.3), (0.1, 0.32), (0.5, 0.3), (0.55, 0.2), (0.9, 0.16), (1.0, 0.2), (1.9, 0.34), (2.0, 0.35), (2.0, 0.3)], "nozzle", 28)
    [s.tube([(5.4 + 0.34 * math.cos(t), 0.62 + 0.34 * math.sin(t), -18.4 + 0.1 * i) for t in [math.tau * k / 16 for k in range(17)]], 0.016, "copper", 6, 0) for i in range(4)]; drone(s, (10, 2.65, -17.4), 0.5, "plastic_red"); [s.cyl((10 + a, 2.8, -17.4 + b), (10 + a, 3.4, -17.4 + b), 0.004, "steel", 4) for a, b in ((-0.2, 0), (0.2, 0))]
    for z in (-20.6, -17): s.at = frame((0, 0, z), (1, 0, 0), (0, 0, 1)); [lamp_tube(s, x, x + 1.5, 3.0, 0) for x in (4.6, 7.4, 10.2)]; off(s)
    overhead(s, 3.2, 12.2, -23, -14.6, 3.4, 0.25, 6); return s
def home():
    """Fourteen square metres, five people."""
    s = new("warr_home", 76, 0.9, 0.8); y = G1; walls4(s, 7.4, 12.6, 3, 8.4, 2.4, "render_green", "render_cream", 1.0, dict(l=[(3.6, 5, y, y + 2.3)], r=[(5.2, 7, 4.3, 5.4)]), "tile_floor", 0.4, "paint_cream2", y)
    s.box(9.8, 12.6, y, y + 0.36, 7.4, 8.4, "walnut", 0.01); s.soft(9.84, 12.56, y + 0.34, y + 0.5, 7.42, 8.38, "mattress", 0.05, 0.02); s.soft(10.4, 12.5, y + 0.46, y + 0.56, 7.36, 8.38, "blanket_rose", 0.04, 0.02, 10, 0.02); s.soft(9.9, 10.3, y + 0.48, y + 0.64, 7.6, 8.2, "sheet", 0.06, 0.03)
    [s.box(x - 0.03, x + 0.03, y + 0.36, y + 2.2, z - 0.03, z + 0.03, "paint_teal2", 0.005) for x in (9.83, 12.5) for z in (7.45, 8.34)]; s.box(9.8, 12.6, y + 1.3, y + 1.38, 7.4, 8.4, "walnut", 0.008); s.soft(9.9, 12.5, y + 1.36, y + 1.5, 7.45, 8.35, "blanket_teal", 0.05, 0.03, 8, 0.02); s.box(9.8, 12.6, y + 1.4, y + 1.6, 7.4, 7.43, "paint_teal2", 0.004)
    s.box(7.4, 9.4, y, y + 0.86, 7.72, 8.4, "paint_cream2", 0.01); s.box(7.4, 9.42, y + 0.86, y + 0.92, 7.7, 8.4, "steel", 0.006); s.lathe((7.9, y + 0.92, 8.05), (0, 1, 0), [(0, 0.16), (0.03, 0.16), (0.04, 0.1)], "iron", 16); s.lathe((7.9, y + 0.97, 8.05), (0, 1, 0), [(0, 0.14), (0.12, 0.17), (0.13, 0.17)], "steel", 18); s.at = frame((0, 0, 8.4), (-1, 0, 0), (0, 0, -1)); shelves(s, -9.35, -7.45, y + 1.35, y + 2.0, 0.26, 2, "food"); off(s); [s.lathe((8.5 + i * 0.16, y + 0.92, 8.2), (0, 1, 0), [(0, 0.05), (0.08, 0.06)], s.r.choice(PLAS), 12) for i in range(5)]
    s.box(11.82, 12.6, y + 0.7, y + 0.75, 3.0, 4.6, "planks", 0.008); [s.box(x - 0.025, x + 0.025, y, y + 0.7, z - 0.025, z + 0.025, "iron", 0.003) for x in (11.87, 12.5) for z in (3.1, 4.5)]; s.box(12.2, 12.58, y + 0.75, y + 1.2, 3.3, 4.0, "plastic", 0.02); s.at = frame((12.2, 0, 0), (0, 0, 1), (-1, 0, 0)); s.box(3.34, 3.96, y + 0.79, y + 1.16, 0, 0.004, "glow_crt", 0); off(s); [s.box(11.95, 12.15, y + 0.75, y + 0.76 + i * 0.02, 4.15, 4.4, s.r.choice(PLAS + ["newsprint"]), 0.002) for i in range(5)]
    s.box(7.9, 9.4, y, y + 2.1, 3.0, 3.46, "walnut", 0.012); [front(s, 0, 0, 0, 0, 0, "walnut") if False else None]; s.at = frame((0, 0, 3.46), (1, 0, 0), (0, 0, 1)); front(s, 7.93, 8.64, y + 0.08, y + 2.05, 0, "walnut", False, 1); front(s, 8.66, 9.37, y + 0.08, y + 2.05, 0, "walnut", False, -1); off(s); s.box(9.6, 10.6, y + 0.36, y + 0.42, 5.4, 6.2, "planks", 0.008); [s.box(x - 0.025, x + 0.025, y, y + 0.36, z - 0.025, z + 0.025, "planks", 0.003) for x in (9.68, 10.52) for z in (5.48, 6.12)]; s.lathe((10.0, y + 0.42, 5.8), (0, 1, 0), [(0, 0.06), (0.06, 0.08), (0.09, 0.05), (0.1, 0.02)], "plastic_red", 14); [s.lathe((10.25, y + 0.42, 5.65 + i * 0.14), (0, 1, 0), [(0, 0.02), (0.05, 0.03)], "plastic_white", 10) for i in range(3)]
    s.at = frame((12.6, 0, 0), (0, 0, 1), (-1, 0, 0)); drape(s, 5.0, 5.35, y + 0.75, y + 2.1, 0.07, "curtain_rose", 3, 0.02); drape(s, 6.85, 7.2, y + 0.75, y + 2.1, 0.07, "curtain_rose", 3, 0.02); off(s); s.box(7.42, 7.52, y + 1.5, y + 1.9, 6.2, 6.7, "paint_lacquer", 0.008); [s.lathe((7.6, y + 1.5, 6.35 + i * 0.2), (0, 1, 0), [(0, 0.015), (0.06, 0.02)], "glow_candle", 8) for i in range(2)]; s.box(7.4, 7.7, y + 1.46, y + 1.5, 6.15, 6.75, "walnut", 0.005)
    s.at = frame((0, 0, 5.6), (1, 0, 0), (0, 0, 1)); lamp_tube(s, 9.4, 10.8, y + 2.26, 0); off(s); washing(s, (7.5, y + 2.2, 7.1), (12.5, y + 2.2, 7.0), 6); overhead(s, 7.6, 12.4, 3, 8.4, y + 2.4, 0.1, 2); return s
def cages():
    """Bunks let by the night, each with a lock."""
    s = new("warr_cages", 77, 1.0, 0.9); y = G2; walls4(s, -12.6, -7.4, -6, 4, 2.4, "render_blue", "render_cream", 1.1, dict(r=[(-1.4, 0, y, y + 2.3)]), "concrete_dark", 1.0, "concrete_dark", y)
    def stack(x0, x1, a, b):
        n = round((b - a) / 2); L = (b - a) / n; front_ = x1 if x0 < -12 else x0; sg = 1 if x0 < -12 else -1
        for i in range(n):
            z0, z1 = a + i * L, a + (i + 1) * L
            for q in (z0 + 0.03, z1 - 0.03): [s.box(x - 0.025, x + 0.025, y, y + 2.3, q - 0.025, q + 0.025, "iron", 0.003) for x in (x0 + 0.04, x1 - 0.04)]
            for j in range(3):
                h = y + 0.1 + j * 0.74; s.box(x0 + 0.02, x1 - 0.02, h, h + 0.05, z0 + 0.02, z1 - 0.02, "plyboard", 0.004); s.soft(x0 + 0.06, x1 - 0.1, h + 0.04, h + 0.13, z0 + 0.08, z1 - 0.08, "mattress", 0.03, 0.01, 6); r = s.r.random()
                if r < 0.75: s.soft(x0 + 0.08, x1 - 0.12, h + 0.11, h + rnd(s, 0.2, 0.36), z0 + 0.5, z1 - 0.12, s.r.choice(["blanket", "blanket_teal", "blanket_rose", "sheet"]), 0.08, 0.03, 8, 0.03); s.soft(x0 + 0.2, x1 - 0.2, h + 0.1, h + 0.22, z0 + 0.1, z0 + 0.42, "sheet", 0.05, 0.02, 6)
                m = round(L / 0.13)
                for k in range(m + 1): z = z0 + 0.03 + (L - 0.06) * k / m; s.box(front_ - sg * 0.04 - 0.004, front_ - sg * 0.04 + 0.004, h + 0.05, h + 0.72, z - 0.004, z + 0.004, "cage", 0)
                [s.box(front_ - sg * 0.045 - 0.004, front_ - sg * 0.045 + 0.004, h + 0.05 + k * 0.133, h + 0.058 + k * 0.133, z0, z1, "cage", 0) for k in range(6)]
                if s.r.random() < 0.6: s.box(front_ - sg * 0.1 - 0.03, front_ - sg * 0.1 + 0.03, h + 0.5, h + 0.56, z0 + 0.3, z0 + 0.5, s.r.choice(["flat_tv", "glow_candle", "flat_warm"]), 0)
                s.box(front_ - 0.02, front_ + 0.02, h + 0.3, h + 0.38, z1 - 0.2, z1 - 0.14, "brass", 0.004)
                if s.r.random() < 0.5: s.at = frame((front_ + sg * 0.01, 0, 0), (0, 0, -sg), (sg, 0, 0)); rag(s, -sg * (z0 + z1) / 2 + rnd(s, -0.4, 0.4), h + 0.72, 0.0, rnd(s, 0.3, 0.6), rnd(s, 0.3, 0.6), s.r.choice(CLOTHS)); off(s)
    stack(-12.6, -11.5, -6, 4); stack(-8.5, -7.4, -6, -2); stack(-8.5, -7.4, 0.6, 4)
    for z in (-4, 2): s.at = frame((0, 0, z), (1, 0, 0), (0, 0, 1)); lamp_tube(s, -10.6, -9.4, y + 2.28, 0, "glow_tube_g"); off(s)
    overhead(s, -11.3, -8.7, -6, 4, y + 2.4, 0.1, 3); washing(s, (-11.4, y + 2.15, 3.2), (-8.6, y + 2.15, 3.4), 4); return s

# ---------------------------------------------------------------- outside
OUTER = ["hull_slate", "hull_bone", "hull_pale", "hull_rust", "hull_soot", "hull_teal", "hull_ox", "hull_steel", "hull_slate", "hull_rust"]; OLIT = ["win_warm", "win_warm", "win_warm", "win_warm", "win_cool", "win_pink", "win_teal"]
def hive(s, side, at, a, b, y0, y1, w=4.0, h=3.0, deep=2.6, lit=0.5, base=0.0):
    """A cliff of add-on rooms, every one a different depth and colour."""
    u0, u1 = on(s, side, at, a, b); n, m = max(1, round((u1 - u0) / w)), max(1, round((y1 - y0) / h)); w, h = (u1 - u0) / n, (y1 - y0) / m; s.box(u0, u1, y0, y1, -0.8, -0.2, "hull_back", 0); col = [s.r.choice(OUTER) for _ in range(n)]
    for i in range(n):
        for j in range(m):
            r = s.r.random(); p, q, c, t = u0 + i * w, u0 + (i + 1) * w, y0 + j * h, y0 + (j + 1) * h; d = base + (0 if r < 0.2 else rnd(s, 0.2, deep)); k = col[i] if s.r.random() < 0.6 else s.r.choice(OUTER); g = 0.06; s.box(p + g, q - g, c + g, t - g, -0.4, d, k, 0.03); on_ = s.r.random() < lit; l = s.r.choice(OLIT) if on_ else "win_dark"; z = s.r.random()
            if z < 0.45: s.box(p + 0.5, q - 0.5, c + h * 0.35, t - 0.6, d, d + 0.03, l, 0); s.box((p + q) / 2 - 0.05, (p + q) / 2 + 0.05, c + h * 0.35, t - 0.6, d, d + 0.1, "hull_trim", 0); s.box(p + 0.35, q - 0.35, c + h * 0.35 - 0.2, c + h * 0.35, d, d + 0.35, "hull_trim", 0)
            elif z < 0.75: [s.box(e, e + w * 0.28, c + h * 0.38, t - 0.7, d, d + 0.03, l if s.r.random() < 0.8 else "win_dark", 0) for e in (p + w * 0.14, p + w * 0.58)]
            elif z < 0.88: [s.box(p + 0.4, q - 0.4, c + 0.4 + e * 0.36, c + 0.55 + e * 0.36, d, d + 0.25, "hull_trim", 0) for e in range(int((h - 0.8) / 0.36))]
            if d > 1.2 and s.r.random() < 0.3: s.box(p + 0.3, p + 1.4, t - g, t + 0.8, d * 0.3, d * 0.8, "hull_trim", 0.04)
            if s.r.random() < 0.16: s.tube([(q, c - h * rnd(s, 0, 2), max(0.3, d + 0.2)), (q, t, max(0.3, d + 0.2))], 0.14, s.r.choice(["hull_rust", "hull_steel"]), 6, 0)
    off(s)
def mass(s, x0, x1, y0, y1, z0, z1, sides="lrfb", **k):
    for side, at, a, b in (("r", x0, z0, z1), ("l", x1, z0, z1), ("b", z0, x0, x1), ("f", z1, x0, x1)):
        if side in sides: hive(s, side, at, a, b, y0, y1, **k)
def roofs(s, x0, x1, z0, z1, y, holes=(), size=4.2, up=True, hi=2.4):
    """Sheds, tanks and aerials on every flat place there was."""
    nx, nz = max(1, round((x1 - x0) / size)), max(1, round((z1 - z0) / size)); dx, dz = (x1 - x0) / nx, (z1 - z0) / nz
    for i in range(nx):
        for j in range(nz):
            for a, b, c, d in cut([(x0 + i * dx, x0 + (i + 1) * dx, z0 + j * dz, z0 + (j + 1) * dz)], holes):
                h = rnd(s, 0.1, hi) if b - a > 1.5 and d - c > 1.5 else 0.2; m = s.r.choice(OUTER); s.box(a + 0.05, b - 0.05, *((y - 0.6, y + h) if up else (y - h, y + 0.6)), c + 0.05, d - 0.05, m, 0.04)
                if not up or b - a < 2.5 or d - c < 2.5: continue
                r = s.r.random(); X0, Z0 = (a + b) / 2, (c + d) / 2
                if r < 0.16: s.lathe((X0, y + h, Z0), (0, 1, 0), [(0, 1.3), (2.2, 1.3), (2.6, 0.6)], s.r.choice(["hull_steel", "hull_teal", "hull_rust"]), 14)
                elif r < 0.5: L = rnd(s, 2, 6.5); s.cyl((X0, y + h, Z0), (X0, y + h + L, Z0), 0.09, "hull_trim", 5); [s.box(X0 - 0.9 + e * 0.13, X0 + 0.9 - e * 0.13, y + h + L * 0.6 + e * 0.35, y + h + L * 0.6 + e * 0.35 + 0.07, Z0 - 0.04, Z0 + 0.04, "hull_steel", 0) for e in range(5)]
                elif r < 0.62: s.box(X0 - 1.1, X0 + 1.1, y + h + 0.7, y + h + 0.8, Z0 - 0.8, Z0 + 0.8, s.r.choice(["win_warm", "win_teal"]) if s.r.random() < 0.3 else "hull_back", 0.02)
def beam_(s, a, b, w, mat="hull_frame"):
    a, b = V(a), V(b); keep = s.at; d = (b - a).normalized(); L = (b - a).length; s.at = facing(a, d, (0, 1, 0) if abs(d.y) < 0.9 else (1, 0, 0)); [s.box(p * w / 2 - 0.35, p * w / 2 + 0.35, q * w / 2 - 0.35, q * w / 2 + 0.35, 0, L, mat, 0.04) for p in (-1, 1) for q in (-1, 1)]; n = max(1, round(L / (w * 1.3)))
    for i in range(n):
        z0, z1 = L * i / n, L * (i + 1) / n; f = 1 if i % 2 else -1; [s.tube([(p * w / 2, -f * w / 2, z0), (p * w / 2, f * w / 2, z1)], 0.2, mat, 5, 0) for p in (-1, 1)]; [s.tube([(-f * w / 2, p * w / 2, z0), (f * w / 2, p * w / 2, z1)], 0.2, mat, 5, 0) for p in (-1, 1)]
    s.at = keep
def outer():
    s = new("warr_out", 79, 12.0, 5.0); bays = [(34.4, -16.2, 2), (34.4, 16.2, 2), (-34.4, -16.2, 0), (-34.4, 16.2, 0), (0, -46.4, 3), (0, 46.4, 1)]
    def spin(x, z, q): return {0: (x, z), 1: (z, -x), 2: (-x, -z), 3: (-z, x)}[q]
    def spot(i, x0, x1, z0, z1): a, b, q = bays[i]; u, v = spin(x0, z0, q), spin(x1, z1, q); return (a + min(u[0], v[0]), a + max(u[0], v[0]), b + min(u[1], v[1]), b + max(u[1], v[1]))
    pads = [spot(i, -13, 13, -15, 17) for i in range(6)]; TX, TZ, TY, RT = 20, 28, 66, -46
    # the arms the bays are sunk in
    k = dict(deep=1.6, lit=0.42, h=3.2); hive(s, "l", 48.4, -33, 33, -11, 14.9, **k); hive(s, "r", -48.4, -33, 33, -11, 14.9, **k); hive(s, "f", 60.4, -16.4, 16.4, -11, 14.9, **k); hive(s, "b", -60.4, -16.4, 16.4, -11, 14.9, **k)
    for q in (-1, 1): a, b = sorted((q * 16.4, q * 48.4)); hive(s, "f", 33, a, b, -11, 14.9, **k); hive(s, "b", -33, a, b, -11, 14.9, **k); c, d = sorted((q * 33, q * 60.4)); hive(s, "l", 16.4, c, d, -11, 14.9, **k); hive(s, "r", -16.4, c, d, -11, 14.9, **k)
    roofs(s, -48.4, 48.4, -33, 33, 14.9, pads + [(-TX, TX, -TZ, TZ)], 3.6, True, 0.5); [roofs(s, -16.4, 16.4, *sorted((q * 33, q * 60.4)), 14.9, pads, 3.6, True, 0.5) for q in (-1, 1)]; roofs(s, -48.4, 48.4, -33, 33, -11, [(-34, 34, -28, 28)], 5, False); [roofs(s, -16.4, 16.4, *sorted((q * 33, q * 60.4)), -11, (), 5, False) for q in (-1, 1)]
    # the tower over the well, each stage a little out of line with the one below
    mass(s, -TX, TX, 14.9, 34, -TZ, TZ, deep=2.4, lit=0.62); mass(s, -TX + 2, TX - 1, 34, 52, -TZ + 1, TZ - 3, deep=2.8, lit=0.62); roofs(s, -TX, TX, -TZ, TZ, 34, [(-TX + 2, TX - 1, -TZ + 1, TZ - 3)], 3); mass(s, -TX + 5, TX - 3, 52, TY, -TZ + 8, TZ - 5, deep=2.4, lit=0.6); roofs(s, -TX + 2, TX - 1, -TZ + 1, TZ - 3, 52, [(-TX + 5, TX - 3, -TZ + 8, TZ - 5)], 3.4); mass(s, -12, 11, TY, TY + 12, -15, 13, deep=2.0, lit=0.6); roofs(s, -TX + 5, TX - 3, -TZ + 8, TZ - 5, TY, [(-12, 11, -15, 13)], 3.4); roofs(s, -12, 11, -15, 13, TY + 12, (), 3.6)
    # below, where it was cheapest to build
    mass(s, -34, 34, -30, -11, -28, 28, deep=2.6, lit=0.5); roofs(s, -34, 34, -28, 28, -30, [(-24, 26, -20, 18)], 4.4, False); mass(s, -24, 26, RT, -30, -20, 18, deep=2.4, lit=0.5); roofs(s, -24, 26, -20, 18, RT, [(-8, 8, -8, 8)], 4.4, False); mass(s, -8, 8, RT - 24, RT, -8, 8, deep=1.6, lit=0.4); s.lathe((0, RT - 24, 0), (0, -1, 0), [(0, 7), (4, 7), (7, 3), (10, 1), (11, 0.3)], "hull_rust", 20)
    # the first frame: all the housing was meant to fit inside it
    for x in (-TX - 5, TX + 5):
        for z in (-TZ - 2.6, TZ + 2.6): beam_(s, (x, -36, z), (x, 58, z), 2.4)
    for y in (-36, 26, 58): [beam_(s, (-TX - 5, y, z), (TX + 5, y, z), 2.0) for z in (-TZ - 2.6, TZ + 2.6)]; [beam_(s, (x, y, -TZ - 2.6), (x, y, TZ + 2.6), 2.0) for x in (-TX - 5, TX + 5)]
    for i in range(6):      # landing pads' rims and lamp posts
        q = spot(i, -13, 13, -15, 17); ring_(s, *q, 1.2, 14.4, 15.05, "hull_slate", 0.06); ring_(s, q[0] + 1.2, q[1] - 1.2, q[2] + 1.2, q[3] - 1.2, 0.5, 14.7, 15.02, "hazard_big", 0.02)
        for x, z in ((-12.4, -14.4), (12.4, -14.4), (-12.4, 16.4), (12.4, 16.4)): p = spot(i, x, x, z, z); s.box(p[0] - 0.25, p[0] + 0.25, 15, 19.3, p[2] - 0.25, p[2] + 0.25, "hull_rust", 0.04); s.box(p[0] - 0.6, p[0] + 0.6, 19.3, 19.75, p[2] - 0.5, p[2] + 0.5, "hull_trim", 0.06); s.box(p[0] - 0.5, p[0] + 0.5, 19.26, 19.31, p[2] - 0.4, p[2] + 0.4, "glow_panel", 0)
    off(s); return s
def bay():
    def extra(s, *_):
        for z in (-13, -5, 4, 12): bundle(s, (-11.5, rnd(s, 7, 9.6), z), (15.5, rnd(s, 7, 9.6), z + rnd(s, -2, 2)), 6, 0.9, 0.08, 0.016)
        for z0, z1 in ((-15.8, -3.4), (3.4, 15.8)): washing(s, (14.2, 5.6, z0 + 1), (14.2, 5.8, z1 - 1), 12)
    return B.bay("warr_bay", 78, PAL, extra)
ALL = {"warr_well": well, "warr_east": lambda: lane("warr_east", 81, True), "warr_west": lambda: lane("warr_west", 82, False), "warr_north": lambda: cross("warr_north", 83, True), "warr_south": lambda: cross("warr_south", 84, False), "warr_ae": lambda: alley("warr_ae", 85, 7.4, 12.6, -5, -3.2, 3.0, True), "warr_aw": lambda: alley("warr_aw", 86, -12.6, -7.4, 3.2, 5, 3.0, True), "warr_an": lambda: alley("warr_an", 87, -3, -1.2, -EZ, -12.4, 3.1, False), "warr_as": lambda: alley("warr_as", 88, 1.2, 3, 12.4, EZ, 3.1, False),
       "warr_noodle": noodle, "warr_clinic": clinic, "warr_pawn": pawn, "warr_repair": repair, "warr_home": home, "warr_cages": cages, "warr_bay": bay, "warr_out": outer, "warr_leaf": lambda: leaf("warr_leaf", 0.7, 2.3, "paint_teal2", "glass_frost", "paint_lacquer"), "warr_shutter": lambda: B.shutter("warr_shutter", "paint_lacquer")}
ROOMS = ["warr_well", "warr_east", "warr_west", "warr_north", "warr_south", "warr_ae", "warr_aw", "warr_an", "warr_as", "warr_noodle", "warr_clinic", "warr_pawn", "warr_repair", "warr_home", "warr_cages"]
