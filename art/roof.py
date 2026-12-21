"""What stands on the roofs of a city: plant rooms, cooling units, masts, gardens, landing pads, solar arrays, water tanks. Drawn many times over by client/src/RoofView.cs.
Each stands at its own origin on the roof, X and Z along the building's sides, Y up. Far century, practical: pale composite housings, dark steel frames, lights as thin lines."""
from station import *
from mathutils import Matrix
import math
import hull as K

def new(name, seed): s = Set(name, seed); s.limit, s.reach = 8.0, 2.0; return s

def plantroom():
    """A plant room: a box of pale panels with louvred bands, a parapet, a steel door with a lamp, pipes running out to the roof."""
    s = new("rf_plant", 601); X, Z, H = 3.0, 2.0, 3.2
    s.box(-X, X, 0, H, -Z, Z, "concrete_pale", 0.02); s.box(-X - 0.05, X + 0.05, H, H + 0.35, -Z - 0.05, Z + 0.05, "concrete_pale", 0.01); s.box(-X + 0.15, X - 0.15, H + 0.05, H + 0.3, -Z + 0.15, Z - 0.15, "deck_grey", 0)
    for z in (-Z, Z):
        sg = 1 if z > 0 else -1; s.box(-X + 0.3, X - 0.3, 1.9, 2.8, z - 0.02 * sg, z + 0.03 * sg, "steel_dark", 0)
        for i in range(12): y = 1.95 + i * 0.07; s.box(-X + 0.35, X - 0.35, y, y + 0.03, z + 0.02 * sg, z + 0.06 * sg, "steel", 0)
    s.box(X - 0.02, X + 0.04, 0, 2.2, -0.5, 0.5, "paint_slate", 0); s.box(X + 0.02, X + 0.2, 2.35, 2.45, -0.3, 0.3, "steel_dark", 0); s.box(X + 0.05, X + 0.18, 2.33, 2.35, -0.25, 0.25, "glow_street", 0)
    for z in (-1.2, -0.8): s.cyl((-X, 0.6, z), (-X - 2.0, 0.6, z), 0.09, "pipe_grey", 10); s.cyl((-X - 2.0, 0.6, z), (-X - 2.0, 0.0, z), 0.09, "pipe_grey", 10)
    return s
def cool():
    """Three cooling units on a steel frame, a fan grille in the top of each."""
    s = new("rf_cool", 602)
    s.box(-3.2, 3.2, 0, 0.3, -1.3, 1.3, "steel_dark", 0)
    for x in (-2.1, 0.0, 2.1):
        s.box(x - 1.0, x + 1.0, 0.3, 1.6, -1.1, 1.1, "corr_white", 0.02); s.lathe((x, 1.6, 0), (0, 1, 0), [(0, 0.85), (0.12, 0.85), (0.12, 0.78), (0.02, 0.78)], "steel", 20)
        s.lathe((x, 1.62, 0), (0, 1, 0), [(0, 0.78), (0.01, 0.0)], "grate", 16); s.box(x - 0.08, x + 0.08, 1.6, 1.72, -0.08, 0.08, "steel_dark", 0)
    return s
def mast():
    """A lattice mast twelve metres up: three legs, rings, two dishes and a cluster of whips, a red light on top."""
    s = new("rf_mast", 603); H = 12.0
    legs = [(math.cos(a) * 0.6, math.sin(a) * 0.6) for a in (0.3, 0.3 + math.tau / 3, 0.3 + 2 * math.tau / 3)]
    for x, z in legs: s.cyl((x, 0, z), (x * 0.4, H, z * 0.4), 0.05, "steel", 6, 0)
    for k in range(6):
        y = 1.0 + k * 1.8; f = 1 - 0.6 * y / H
        for i in range(3): (ax, az), (bx, bz) = legs[i], legs[(i + 1) % 3]; s.cyl((ax * f, y, az * f), (bx * f, y, bz * f), 0.02, "steel", 4, 0)
    for y, a in ((7.0, 0.5), (9.2, 2.8)): c, sn = math.cos(a), math.sin(a); s.lathe((c * 0.5, y, sn * 0.5), (c, 0.15, sn), [(0, 0.0), (0.18, 0.55), (0.22, 0.6)], "paint_white", 16)
    for k in range(4): a = k * math.tau / 4; s.cyl((math.cos(a) * 0.2, H, math.sin(a) * 0.2), (math.cos(a) * 0.2, H + 2.5 + k * 0.4, math.sin(a) * 0.2), 0.015, "steel_dark", 4, 0)
    s.lathe((0, H + 0.1, 0), (0, 1, 0), [(0, 0.12), (0.18, 0.12), (0.2, 0)], "glow_red", 10)
    s.box(-1.2, 1.2, 0, 0.25, -1.2, 1.2, "concrete_pale", 0)
    return s
def garden(name="rf_garden", glazed=False):
    """A roof garden ten metres square: timber deck, raised beds of shrubs and small trees, benches, a glass rail round it, low lamps.
    Glazed, for a city sealed in from its air: the same garden under a glasshouse, steel frames every 2.5 m, glass walls to 2.6 m and a pitched glass roof to a ridge at 4 m, a lock door at one end."""
    s = new(name, 604); r = s.r; R = 5.0
    s.box(-R, R, 0, 0.12, -R, R, "planks_pale", 0)
    for x0, x1, z0, z1 in ((-R, -R + 1.4, -R, R), (R - 1.4, R, -R, R), (-R + 1.4, -1.0, -R, -R + 1.2), (1.0, R - 1.4, R - 1.2, R)):
        s.box(x0, x1, 0.12, 0.6, z0, z1, "concrete_pale", 0); s.box(x0 + 0.08, x1 - 0.08, 0.55, 0.58, z0 + 0.08, z1 - 0.08, "soil", 0)
        n = int((abs(x1 - x0) + abs(z1 - z0)) / 1.1)
        for i in range(n): plant(s, r.uniform(x0 + 0.3, x1 - 0.3), 0.58, r.uniform(z0 + 0.3, z1 - 0.3), r.uniform(0.4, 0.9), r.choice(["leaf", "fern", "leaf_dark"]), 8)
    for x, z in ((-R + 0.7, -2.0), (R - 0.7, 2.0)):
        s.lathe((x, 0.6, z), (0, 1, 0), [(0, 0.09), (1.6, 0.06)], "bark", 6)
        for k in range(5): c = V((x + r.uniform(-0.5, 0.5), 2.0 + r.uniform(0, 0.8), z + r.uniform(-0.5, 0.5))); s.soft(c.x - 0.6, c.x + 0.6, c.y - 0.4, c.y + 0.5, c.z - 0.6, c.z + 0.6, "leaf", 0.4, 0.15, 2)
    for x in (-1.5, 1.5): s.box(x - 0.9, x + 0.9, 0.12, 0.5, -0.25, 0.25, "walnut", 0)
    for x0, x1, z0, z1 in ((-R, R, -R - 0.02, -R), (-R, R, R, R + 0.02), (-R - 0.02, -R, -R, R), (R, R + 0.02, -R, R)): s.box(x0, x1, 0.12, 1.2, z0, z1, "glass_rail", 0); s.box(min(x0, x1), max(x0, x1), 1.2, 1.25, z0 - 0.02, z1 + 0.02, "steel_dark", 0)
    for x, z in ((-2.5, 0.0), (2.5, 0.0), (0.0, -3.0), (0.0, 3.0)): s.cyl((x, 0.12, z), (x, 0.7, z), 0.04, "steel_dark", 6); s.box(x - 0.06, x + 0.06, 0.62, 0.68, z - 0.06, z + 0.06, "glow_street", 0)
    if glazed:
        G, E, T = R + 0.15, 2.6, 4.0   # the glass's half width, its eaves and its ridge
        for x in (-G, -G / 2, 0.0, G / 2, G):
            for z in (-G, G): s.box(x - 0.05, x + 0.05, 0.12, E, z - 0.05, z + 0.05, "steel_dark", 0.006)
            s.tube([(x, E, -G), (x, T, 0.0), (x, E, G)], 0.045, "steel_dark", 8, 0.0, 1)
        for z in (-G, -G / 2, 0.0, G / 2, G):
            for x in (-G, G): s.box(x - 0.05, x + 0.05, 0.12, E, z - 0.05, z + 0.05, "steel_dark", 0.006)
        s.box(-G, G, T - 0.06, T + 0.06, -0.06, 0.06, "steel_dark", 0.006)
        for z0, z1 in ((-G, G),): s.box(-G, G, E - 0.06, E, z0 - 0.06, z0 + 0.06, "steel_dark", 0.006); s.box(-G, G, E - 0.06, E, z1 - 0.06, z1 + 0.06, "steel_dark", 0.006)
        for z in (-G, G): s.box(-G, G, 0.12, E, z - 0.01, z + 0.01, "glass_gallery", 0)
        for x in (-G, G): s.box(x - 0.01, x + 0.01, 0.12, E, -G, G, "glass_gallery", 0)
        for q in (-1, 1): K.slab(s, [(-G, E, q * G), (G, E, q * G), (G, T, 0.0), (-G, T, 0.0)], 0.02, "glass_gallery", 0, 0)
        s.at = Matrix.Rotation(math.pi / 2, 4, "Y")   # the gables: a triangle across Z, made along X
        for x in (-G, G): s.prism([(G, E), (-G, E), (0.0, T)], x - 0.01, x + 0.01, "glass_gallery", 0)
        s.at = Matrix.Identity(4)
        s.box(-G - 0.04, -G + 0.04, 0.12, 2.3, -0.7, 0.7, "steel_dark", 0.006); s.box(-G - 0.05, -G - 0.04, 0.2, 2.2, -0.6, 0.6, "glass_smoke", 0); s.box(-G - 0.06, -G - 0.04, 2.32, 2.42, -0.6, 0.6, "glow_panel", 0)
    return s
def pad():
    """A landing pad eighteen metres square: a grey deck, the landing circle and its mark in white, lights round the edge, a small hut with a windsock."""
    s = new("rf_pad", 605); R = 9.0
    s.box(-R, R, 0, 0.25, -R, R, "deck_grey", 0)
    for k in range(32):   # the landing circle, in dashes
        a = (k + 0.35) * math.tau / 32; c, sn = math.cos(a), math.sin(a); s.at = Matrix.Translation(V((c * 6.2, 0, sn * 6.2))) @ Matrix.Rotation(-a, 4, 'Y'); s.box(-0.2, 0.2, 0.25, 0.26, -0.45, 0.45, "line_white", 0); s.at = Matrix.Identity(4)
    s.box(-2.2, -1.6, 0.25, 0.26, -2.4, 2.4, "line_white", 0); s.box(1.6, 2.2, 0.25, 0.26, -2.4, 2.4, "line_white", 0); s.box(-1.6, 1.6, 0.25, 0.26, -0.3, 0.3, "line_white", 0)
    for i in range(12):
        t = -R + 0.4 + i * (2 * R - 0.8) / 11
        for x, z in ((t, -R + 0.3), (t, R - 0.3), (-R + 0.3, t), (R - 0.3, t)): s.box(x - 0.12, x + 0.12, 0.25, 0.32, z - 0.12, z + 0.12, "glow_green", 0)
    s.box(R - 0.2, R + 2.6, 0, 2.6, -1.4, 1.4, "concrete_pale", 0.02); s.box(R + 2.6, R + 2.62, 0, 2.1, -0.4, 0.4, "paint_slate", 0)
    s.cyl((R + 1.2, 2.6, 1.0), (R + 1.2, 5.0, 1.0), 0.03, "steel", 6); s.lathe((R + 1.2, 4.6, 1.05), (0, 0, 1), [(0, 0.18), (1.2, 0.06)], "awn_red", 10)
    return s
def solar():
    """A solar array: two rows of tilted dark panels on steel racks."""
    s = new("rf_solar", 606)
    for z0 in (-2.6, 0.4):
        for x in (-3.0, -1.0, 1.0, 3.0):
            s.box(x - 0.04, x + 0.04, 0, 0.5, z0 + 0.1, z0 + 0.18, "steel_dark", 0); s.box(x - 0.04, x + 0.04, 0, 1.2, z0 + 1.9, z0 + 1.98, "steel_dark", 0)
        bm = bmesh.new(); vs = [bm.verts.new(v) for v in ((-3.9, 0.55, z0), (3.9, 0.55, z0), (3.9, 1.3, z0 + 2.2), (-3.9, 1.3, z0 + 2.2))]; bm.faces.new(vs); s.add(bm, "pad_screen2")
        for k in range(9): x = -3.9 + k * 0.975; s.cyl((x, 0.56, z0), (x, 1.31, z0 + 2.2), 0.012, "steel", 4, 0)
    return s
def tanks():
    """Two water tanks on a steel stand, a ladder, the pipe down."""
    s = new("rf_tank", 607)
    s.box(-1.6, 1.6, 0, 1.0, -3.2, 3.2, "steel_dark", 0)
    for z in (-1.6, 1.6): s.lathe((0, 1.0, z), (0, 1, 0), [(0, 1.3), (2.6, 1.3), (3.0, 0.9), (3.1, 0.0)], "corr_white", 20)
    s.cyl((1.4, 0, 0), (1.4, 4.0, 0), 0.03, "steel", 4, 0); s.cyl((1.4, 0, 0.4), (1.4, 4.0, 0.4), 0.03, "steel", 4, 0)
    for k in range(13): y = 0.3 + k * 0.3; s.cyl((1.4, y, 0), (1.4, y, 0.4), 0.015, "steel", 4, 0)
    s.cyl((-1.3, 1.2, 0), (-1.3, 0.0, 0), 0.08, "pipe_grey", 10)
    return s

# ---- far versions: the same masses, materials and lights in a few boxes, for roofs a few hundred metres off and more (client/src/RoofView.cs FarAt), where the fine parts are smaller than a pixel
def plantroom_far():
    s = new("rf_plant_far", 611); X, Z, H = 3.0, 2.0, 3.2
    s.box(-X, X, 0, H, -Z, Z, "concrete_pale", 0); s.box(-X - 0.05, X + 0.05, H, H + 0.35, -Z - 0.05, Z + 0.05, "concrete_pale", 0)
    for z in (-Z - 0.03, Z): s.box(-X + 0.3, X - 0.3, 1.9, 2.8, z, z + 0.03, "steel", 0)
    s.box(X, X + 0.04, 0, 2.2, -0.5, 0.5, "paint_slate", 0); s.box(X + 0.02, X + 0.2, 2.33, 2.45, -0.3, 0.3, "glow_street", 0); return s
def cool_far():
    s = new("rf_cool_far", 612); s.box(-3.2, 3.2, 0, 0.3, -1.3, 1.3, "steel_dark", 0)
    for x in (-2.1, 0.0, 2.1): s.box(x - 1.0, x + 1.0, 0.3, 1.6, -1.1, 1.1, "corr_white", 0); s.box(x - 0.75, x + 0.75, 1.6, 1.62, -0.75, 0.75, "grate", 0)
    return s
def mast_far():
    s = new("rf_mast_far", 613); H = 12.0; s.box(-1.2, 1.2, 0, 0.25, -1.2, 1.2, "concrete_pale", 0)
    s.prism([(-0.55, 0.0), (0.55, 0.0), (0.22, H), (-0.22, H)], -0.05, 0.05, "steel", 0); s.at = Matrix.Rotation(math.pi / 2, 4, "Y"); s.prism([(-0.55, 0.0), (0.55, 0.0), (0.22, H), (-0.22, H)], -0.05, 0.05, "steel", 0); s.at = Matrix.Identity(4)
    s.box(-0.04, 0.04, H, H + 3.5, -0.04, 0.04, "steel_dark", 0); s.box(-0.18, 0.18, H + 0.1, H + 0.3, -0.18, 0.18, "glow_red", 0)
    for y, a in ((7.0, 0.5), (9.2, 2.8)): c, sn = math.cos(a), math.sin(a); s.box(c * 0.6 - 0.3, c * 0.6 + 0.3, y - 0.3, y + 0.3, sn * 0.6 - 0.3, sn * 0.6 + 0.3, "paint_white", 0)
    return s
def garden_far(name="rf_garden_far", glazed=False):
    s = new(name, 614); R = 5.0; s.box(-R, R, 0, 0.12, -R, R, "planks_pale", 0)
    for x0, x1, z0, z1 in ((-R, -R + 1.4, -R, R), (R - 1.4, R, -R, R), (-R + 1.4, -1.0, -R, -R + 1.2), (1.0, R - 1.4, R - 1.2, R)):
        s.box(x0, x1, 0.12, 0.6, z0, z1, "concrete_pale", 0); s.box(x0 + 0.1, x1 - 0.1, 0.6, 1.1, z0 + 0.1, z1 - 0.1, "leaf_dark", 0)
    for x, z in ((-R + 0.7, -2.0), (R - 0.7, 2.0)): s.box(x - 0.08, x + 0.08, 0.6, 1.8, z - 0.08, z + 0.08, "bark", 0); s.box(x - 1.0, x + 1.0, 1.7, 3.0, z - 1.0, z + 1.0, "leaf", 0)
    if glazed:
        G, E, T = R + 0.15, 2.6, 4.0
        for z in (-G, G): s.box(-G, G, 0.12, E, z - 0.01, z + 0.01, "glass_gallery", 0)
        for x in (-G, G): s.box(x - 0.01, x + 0.01, 0.12, E, -G, G, "glass_gallery", 0)
        for q in (-1, 1): K.slab(s, [(-G, E, q * G), (G, E, q * G), (G, T, 0.0), (-G, T, 0.0)], 0.02, "glass_gallery", 0, 0)
        s.at = Matrix.Rotation(math.pi / 2, 4, "Y")
        for x in (-G, G): s.prism([(G, E), (-G, E), (0.0, T)], x - 0.01, x + 0.01, "glass_gallery", 0)
        s.at = Matrix.Identity(4); s.box(-G, G, T - 0.06, T + 0.06, -0.06, 0.06, "steel_dark", 0)
    return s
def pad_far():
    s = new("rf_pad_far", 615); R = 9.0; s.box(-R, R, 0, 0.25, -R, R, "deck_grey", 0)
    s.box(-2.2, -1.6, 0.25, 0.26, -2.4, 2.4, "line_white", 0); s.box(1.6, 2.2, 0.25, 0.26, -2.4, 2.4, "line_white", 0); s.box(-1.6, 1.6, 0.25, 0.26, -0.3, 0.3, "line_white", 0)
    for k in range(8): a = k * math.tau / 8; c, sn = math.cos(a), math.sin(a); s.at = Matrix.Translation(V((c * 6.2, 0, sn * 6.2))) @ Matrix.Rotation(-a, 4, 'Y'); s.box(-0.2, 0.2, 0.25, 0.26, -1.6, 1.6, "line_white", 0); s.at = Matrix.Identity(4)
    for x0, x1, z0, z1 in ((-R + 0.2, R - 0.2, -R + 0.2, -R + 0.4), (-R + 0.2, R - 0.2, R - 0.4, R - 0.2), (-R + 0.2, -R + 0.4, -R + 0.2, R - 0.2), (R - 0.4, R - 0.2, -R + 0.2, R - 0.2)): s.box(x0, x1, 0.25, 0.3, z0, z1, "glow_green", 0)
    s.box(R - 0.2, R + 2.6, 0, 2.6, -1.4, 1.4, "concrete_pale", 0); return s
def solar_far():
    s = new("rf_solar_far", 616)
    for z0 in (-2.6, 0.4):
        bm = bmesh.new(); vs = [bm.verts.new(v) for v in ((-3.9, 0.55, z0), (3.9, 0.55, z0), (3.9, 1.3, z0 + 2.2), (-3.9, 1.3, z0 + 2.2))]; bm.faces.new(vs); s.add(bm, "pad_screen2")
        s.box(-3.6, 3.6, 0, 0.5, z0 + 0.1, z0 + 0.18, "steel_dark", 0); s.box(-3.6, 3.6, 0, 1.2, z0 + 1.9, z0 + 1.98, "steel_dark", 0)
    return s
def tanks_far():
    s = new("rf_tank_far", 617); s.box(-1.6, 1.6, 0, 1.0, -3.2, 3.2, "steel_dark", 0)
    for z in (-1.6, 1.6): s.lathe((0, 1.0, z), (0, 1, 0), [(0, 1.3), (2.6, 1.3), (3.1, 0.0)], "corr_white", 8)
    return s

ALL = {"rf_plant_far": plantroom_far, "rf_cool_far": cool_far, "rf_mast_far": mast_far, "rf_garden_far": garden_far, "rf_glasshouse_far": lambda: garden_far("rf_glasshouse_far", True), "rf_pad_far": pad_far, "rf_solar_far": solar_far, "rf_tank_far": tanks_far,
       "rf_glasshouse": lambda: garden("rf_glasshouse", True), "rf_plant": plantroom, "rf_cool": cool, "rf_mast": mast, "rf_garden": garden, "rf_pad": pad, "rf_solar": solar, "rf_tank": tanks}
