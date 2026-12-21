"""What stands in a city's streets: lamps, trees in their grates, benches, bollards, shelters, information pillars, bins and planters. Drawn many times over by client/src/StreetView.cs.
Each stands at its own origin on the pavement: X runs along the kerb, Z points out over the road, Y up. Far century, civil: brushed steel and dark bronze, pale stone, timber slats, light let in as thin lines."""
from station import *

def new(name, seed): s = Set(name, seed); s.limit, s.reach = 4.0, 4.0; return s

def lamp():
    """A tall slim post tapering as it rises, sweeping out over the road into a thin blade of light; a lit line down its road side, a plinth of stone, an access hatch."""
    s = new("st_lamp", 301)
    s.box(-0.24, 0.24, 0, 0.35, -0.24, 0.24, "granite", 0.03); s.box(-0.2, 0.2, 0.35, 0.38, -0.2, 0.2, "steel_dark", 0.01)
    s.lathe((0, 0.38, 0), (0, 1, 0), [(0, 0.1), (0.4, 0.1), (3.0, 0.075), (6.6, 0.055), (7.2, 0.05)], "steel_dark", 18)
    s.box(-0.04, 0.04, 0.9, 1.5, 0.085, 0.1, "steel", 0.004)   # the hatch
    s.box(-0.025, 0.025, 2.4, 6.4, 0.05, 0.08, "glow_street", 0)   # a lit line on the road side
    pts = [(0, 7.0, 0), (0, 7.45, 0.25), (0, 7.62, 0.9), (0, 7.6, 1.8), (0, 7.48, 2.6)]; s.tube(pts, 0.045, "steel_dark", 10, 0.3, 6)
    s.box(-0.16, 0.16, 7.32, 7.48, 1.1, 2.85, "steel_dark", 0.03); s.box(-0.13, 0.13, 7.28, 7.32, 1.16, 2.79, "glow_street", 0); s.box(-0.165, 0.165, 7.36, 7.4, 1.08, 2.87, "glow_street", 0)
    return s
def tree(far=False):
    """A street tree, a plane or a lime, some eight metres: a clear trunk, a crown of spreading limbs in leaf. Its square iron grate is let into the paving. The far one is the same crown in a few soft masses."""
    s = new("st_tree_far" if far else "st_tree", 302); r = s.r; tips = []
    if not far:
        s.box(-0.75, 0.75, -0.02, 0.012, -0.75, 0.75, "iron", 0.004)
        for i in range(10): s.box(-0.7, 0.7, 0.012, 0.02, -0.7 + i * 0.15, -0.66 + i * 0.15, "iron", 0.002)
    s.lathe((0, 0, 0), (0, 1, 0), [(0, 0.17), (0.3, 0.14), (2.8, 0.11)], "bark", 12 if not far else 6)
    def limb(p, d, L, w, depth):
        d = d.normalized(); q = p; n = 3
        for i in range(n):
            e = q + d * (L / n); w2 = w * 0.82
            if not far or depth >= 2: s.cyl(q, e, w, "bark", 7 if w > 0.06 else 5, 0.0, w2)
            q, w = e, w2; d = (d + V((r.uniform(-0.25, 0.25), r.uniform(-0.05, 0.2), r.uniform(-0.25, 0.25)))).normalized()
        if depth > 0:
            for k in range(2): side = V((r.uniform(-1, 1), r.uniform(0.2, 0.9), r.uniform(-1, 1))).normalized(); limb(q, d * 0.6 + side * 0.7, L * r.uniform(0.55, 0.75), w * 0.75, depth - 1)
        else: tips.append(q)
    for k in range(5): a = math.tau * k / 5 + 0.4; limb(V((0, 2.6 + 0.12 * k, 0)), V((math.cos(a) * 0.8, 1.0, math.sin(a) * 0.8)), 2.4, 0.09, 2)
    if far:
        for p in tips[::2]: c = V((p.x * 0.85, p.y + 0.2, p.z * 0.85)); s.soft(c.x - 1.0, c.x + 1.0, c.y - 0.7, c.y + 0.8, c.z - 1.0, c.z + 1.0, "leaf", 0.6, 0.2, 2)
    else:
        for p in tips:
            for _ in range(16): d = V((r.uniform(-1, 1), r.uniform(-0.4, 0.9), r.uniform(-1, 1))); q = p + d.normalized() * r.uniform(0.1, 0.8); blade(s, q, d, r.uniform(0.22, 0.34), r.uniform(0.1, 0.15), 0.2, "leaf" if r.random() < 0.6 else "leaf_pale", 2, 0.2)
    return s
def bench():
    """Two cast stone ends, timber slats between, a seat and a low back, a bronze rail to rise by."""
    s = new("st_bench", 303)
    for x in (-0.95, 0.95): s.box(x - 0.07, x + 0.07, 0, 0.44, -0.3, 0.3, "concrete_pale", 0.03)
    for i in range(6): z = -0.26 + i * 0.09; s.box(-1.0, 1.0, 0.44, 0.48, z, z + 0.075, "walnut", 0.008)
    for i in range(3): y = 0.6 + i * 0.12; s.box(-1.0, 1.0, y, y + 0.08, -0.33, -0.29, "walnut", 0.008)
    s.box(-0.96, 0.96, 0.42, 0.44, -0.3, 0.3, "steel_dark", 0.004); s.cyl((-0.95, 0.44, 0.25), (-0.95, 0.68, 0.25), 0.015, "brass", 8); s.cyl((-0.95, 0.68, 0.25), (-0.95, 0.68, -0.25), 0.015, "brass", 8)
    return s
def bollard():
    """A steel post at a corner, a ring of light round its head."""
    s = new("st_bollard", 304); s.lathe((0, 0, 0), (0, 1, 0), [(0, 0.11), (0.02, 0.12), (0.8, 0.1), (0.86, 0.06), (0.9, 0)], "steel_dark", 16); s.lathe((0, 0.72, 0), (0, 1, 0), [(0, 0.102), (0.05, 0.102)], "glow_street", 16); return s
def sign():
    """A street sign at a corner: a slim post, two dark blades at right angles, one along X lower and one along Z higher, each edged in a thin lit line; the names go on them in the game."""
    s = new("st_sign", 309); s.lathe((0, 0, 0), (0, 1, 0), [(0, 0.06), (0.03, 0.055), (3.2, 0.04), (3.24, 0)], "steel_dark", 12)
    for y, ax in ((2.62, 0), (2.94, 1)):
        x0, x1, z0, z1 = (0.06, 1.66, -0.02, 0.02) if ax == 0 else (-0.02, 0.02, 0.06, 1.66); s.box(x0, x1, y, y + 0.26, z0, z1, "paint_teal", 0.006)
        s.box(x0, x1, y - 0.012, y, z0 - 0.003, z1 + 0.003, "glow_street", 0)
    return s
def shelter():
    """A place to wait for the tram: a slim steel frame, a glass canopy and back, a seat, a lit board at the end with the next arrivals, a lit route panel."""
    s = new("st_shelter", 305); W, D, H = 2.2, 0.75, 2.7
    for x in (-W, W):
        for z in (-D, D): s.box(x - 0.04, x + 0.04, 0, H, z - 0.04, z + 0.04, "steel_dark", 0.008)
    s.box(-W - 0.15, W + 0.15, H, H + 0.06, -D - 0.25, D + 0.45, "steel_dark", 0.01); s.box(-W - 0.1, W + 0.1, H + 0.06, H + 0.08, -D - 0.2, D + 0.4, "glass_rail", 0); s.box(-W, W, H - 0.04, H, -D, D, "glow_street", 0)
    s.box(-W, W, 0.1, H - 0.1, -D - 0.02, -D + 0.02, "glass_rail", 0); s.box(-W, -W + 0.08, 0.1, H - 0.1, -D, D, "glass_rail", 0)
    s.box(W - 0.06, W + 0.06, 0.3, 2.2, -D + 0.1, D - 0.1, "steel_dark", 0.01); s.box(W - 0.07, W - 0.06, 0.4, 2.1, -D + 0.16, D - 0.16, "glow_panel", 0); s.box(W + 0.06, W + 0.07, 0.4, 2.1, -D + 0.16, D - 0.16, "pad_screen", 0)
    for i in range(4): z = -D + 0.12 + i * 0.1; s.box(-W + 0.4, W - 0.6, 0.46, 0.5, z, z + 0.08, "walnut", 0.006)
    s.box(-W + 0.4, W - 0.6, 0.0, 0.46, -D + 0.12, -D + 0.18, "steel_dark", 0.006)
    s.box(-0.6, 0.6, 2.25, 2.55, D + 0.02, D + 0.06, "glass_dark", 0.01); s.box(-0.56, 0.56, 2.28, 2.52, D + 0.06, D + 0.065, "pad_screen", 0)
    return s
def pillar():
    """An information pillar: a tall slim column of three faces, each a screen behind dark glass, a lit ring at its foot."""
    s = new("st_pillar", 306)
    s.lathe((0, 0, 0), (0, 1, 0), [(0, 0.3), (0.08, 0.3), (0.1, 0.26), (2.5, 0.26), (2.62, 0.2), (2.66, 0)], "steel_dark", 3)
    for k in range(3):
        a = math.tau * (k + 0.5) / 3; n = V((math.cos(a), 0, math.sin(a))); t = V((-n.z, 0, n.x)); c = n * 0.135
        q = [c - t * 0.17 + V((0, 0.5, 0)), c + t * 0.17 + V((0, 0.5, 0)), c + t * 0.17 + V((0, 2.3, 0)), c - t * 0.17 + V((0, 2.3, 0))]
        bm = bmesh.new(); vs = [bm.verts.new(p + n * 0.006) for p in q]; bm.faces.new(vs); s.add(bm, "pad_screen")
    s.lathe((0, 0.08, 0), (0, 1, 0), [(0, 0.302), (0.03, 0.302)], "glow_street", 24)
    return s
def bin_():
    """Two drums under one lid, for what is kept and what is not."""
    s = new("st_bin", 307)
    for x in (-0.24, 0.24): s.lathe((x, 0, 0), (0, 1, 0), [(0, 0.2), (0.9, 0.21), (0.92, 0.17)], "steel_dark", 16); s.box(x - 0.08, x + 0.08, 0.84, 0.86, 0.19, 0.215, "steel", 0.003)
    s.box(-0.48, 0.48, 0.92, 0.97, -0.22, 0.22, "steel", 0.02); return s
def planter():
    """A long low planter of pale stone, grasses and low shrubs in it."""
    s = new("st_planter", 308); s.box(-1.6, 1.6, 0, 0.55, -0.55, 0.55, "concrete_pale", 0.04); s.box(-1.5, 1.5, 0.5, 0.52, -0.45, 0.45, "soil", 0)
    for i in range(7): plant(s, -1.3 + i * 0.43, 0.52, s.r.uniform(-0.2, 0.2), 0.55, "leaf" if i % 2 else "fern", 10)
    return s

ALL = {"st_sign": sign, "st_lamp": lamp, "st_tree": tree, "st_tree_far": lambda: tree(True), "st_bench": bench, "st_bollard": bollard, "st_shelter": shelter, "st_pillar": pillar, "st_bin": bin_, "st_planter": planter}
