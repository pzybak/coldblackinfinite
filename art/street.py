"""What stands in a city's streets: lamps, trees in their grates, benches, bollards, shelters, information pillars, bins and planters. Drawn many times over by client/src/StreetView.cs.
Each stands at its own origin on the pavement: X runs along the kerb, Z points out over the road, Y up. Far century, civil: brushed steel and dark bronze, pale stone, timber slats, light let in as thin lines."""
from station import *

def new(name, seed): s = Set(name, seed); s.limit, s.reach = 4.0, 4.0; return s

def lamp():
    """A tall slim mast tapering to a needle, and a halo of light: a curved arm leaves the mast below its tip and carries a ring 1.7 m across, hung level over the kerb lane, lit beneath and round its inside; a lit line down the mast's road side, a stone plinth, an access hatch."""
    s = new("st_lamp", 301); C, R0, R1, Y = 1.75, 0.7, 0.86, 7.3   # the ring's centre out over the road, its inner and outer radius, its height
    s.box(-0.24, 0.24, 0, 0.35, -0.24, 0.24, "granite", 0.03); s.box(-0.2, 0.2, 0.35, 0.38, -0.2, 0.2, "steel_dark", 0.01)
    s.lathe((0, 0.38, 0), (0, 1, 0), [(0, 0.1), (0.4, 0.1), (3.0, 0.075), (6.6, 0.055), (7.6, 0.035), (8.6, 0.0)], "steel_dark", 18)
    s.box(-0.04, 0.04, 0.9, 1.5, 0.085, 0.1, "steel", 0.004)   # the hatch
    s.box(-0.025, 0.025, 2.4, 6.4, 0.05, 0.08, "glow_street", 0)   # a lit line on the road side
    pts = [(0, 6.9, 0.04), (0, 7.35, 0.35), (0, Y + 0.12, C - R1 + 0.02)]; s.tube(pts, 0.04, "steel_dark", 10, 0.3, 6)
    s.lathe((0, Y, C), (0, 1, 0), [(0, R0), (0, R1), (0.13, R1), (0.13, R0), (0, R0)], "steel_dark", 40)   # the ring
    s.lathe((0, Y - 0.006, C), (0, 1, 0), [(0, R0 + 0.025), (0, R1 - 0.025)], "glow_street", 40)   # lit beneath
    s.lathe((0, Y, C), (0, 1, 0), [(0.025, R0 - 0.004), (0.11, R0 - 0.004)], "glow_street", 40)   # and round its inside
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

GH, GD, GL = 4.8, 4.25, 6.5   # a sealed gallery's height, its depth from the glass on the kerb back into the facade, and the length of one bay
def gal_rib(s, x):
    """A portal of the gallery at x: a column on the kerb, a beam back to the facade under the glass, a light strip under the beam."""
    s.box(x - 0.07, x + 0.07, 0, GH + 0.18, -0.07, 0.1, "steel_dark", 0.01); s.box(x - 0.06, x + 0.06, GH - 0.32, GH, -GD, 0.0, "steel_dark", 0.01)
    s.box(x - 0.045, x + 0.045, GH - 0.34, GH - 0.32, -GD + 0.3, -0.25, "glow_street", 0); s.box(x - 0.08, x + 0.08, GH - 0.42, GH, -GD, -GD + 0.12, "steel_dark", 0.01)
def gallery():
    """One bay of the glazed gallery that covers the pavements of a city sealed in from its air: glass from a dark plinth on the kerb up to a flat glass roof that runs back into the facade, a portal at its start, a mullion and a transom, a purlin, a gutter and a fascia.
    The bay runs from x = 0 to GL (backwards along the kerb as client/src/StreetView.cs places it, so its portal is at the far end); z = 0 is the glass on the kerb, the facade is at z = -GD. Stretched a little along X to fill a block's side exactly."""
    s = new("st_gallery", 311); gal_rib(s, 0)
    s.box(0, GL, 0, 0.4, -0.06, 0.12, "granite", 0.02); s.box(0, GL, 0.4, GH, -0.01, 0.01, "glass_gallery", 0)
    s.box(0, GL, GH, GH + 0.02, -GD, 0.0, "glass_gallery", 0); s.box(0, GL, GH, GH + 0.2, 0.0, 0.14, "steel_dark", 0.01); s.box(0, GL, GH - 0.18, GH + 0.04, -GD, -GD + 0.22, "steel_dark", 0.01)
    s.box(GL / 2 - 0.025, GL / 2 + 0.025, 0.4, GH, -0.02, 0.05, "steel_dark", 0.004); s.box(0, GL, 2.58, 2.62, -0.02, 0.05, "steel_dark", 0.004); s.box(0, GL, GH - 0.1, GH, -GD / 2 - 0.035, -GD / 2 + 0.035, "steel_dark", 0.004)
    return s
def gal_door(s, c, along_x):
    """A lock into the gallery: a steel portal with a lit lintel, a glass vestibule 1.2 m deep inside, and an air curtain across each end of it that people walk through and the air does not. c is the middle of the doorway along the wall; along_x says the wall runs along X (the kerb) rather than Z (an end)."""
    def B(a0, a1, y0, y1, d0, d1, m, bv): s.box(a0, a1, y0, y1, d0, d1, m, bv) if along_x else s.box(-d1, -d0, y0, y1, a0, a1, m, bv)
    W, H, V = 1.25, 2.9, 1.2
    for a in (c - W, c + W): B(a - 0.09, a + 0.09, 0, H + 0.3, -0.06, 0.12, "steel_dark", 0.01)
    B(c - W - 0.09, c + W + 0.09, H, H + 0.3, -0.06, 0.14, "steel_dark", 0.01); B(c - W + 0.1, c + W - 0.1, H + 0.08, H + 0.2, 0.14, 0.15, "glow_panel", 0)
    B(c - W + 0.05, c + W - 0.05, 0.02, H, 0.03, 0.04, "air_curtain", 0); B(c - W + 0.05, c + W - 0.05, 0.0, 0.03, -0.02, 0.1, "glow_panel", 0)   # the outer curtain and its lit sill
    B(c - W, c + W, 0, 0.02, -V, 0.1, "steel_dark", 0.004)
    for a in (c - W, c + W): B(a - 0.01, a + 0.01, 0.05, H, -V, -0.06, "glass_gallery", 0); B(a - 0.04, a + 0.04, 0, H, -V - 0.04, -V + 0.04, "steel_dark", 0.006)
    B(c - W, c + W, H, H + 0.03, -V, -0.06, "glass_gallery", 0); B(c - W - 0.04, c + W + 0.04, H - 0.06, H + 0.04, -V - 0.04, -V + 0.04, "steel_dark", 0.006)
    B(c - W + 0.05, c + W - 0.05, 0.02, H - 0.06, -V - 0.005, -V + 0.005, "air_curtain", 0); B(c - W + 0.05, c + W - 0.05, 0.0, 0.03, -V - 0.06, -V + 0.06, "glow_panel", 0)   # the inner one
def gallery_door():
    """A lock in the gallery's glass on the kerb, where a crossing comes over the road: centred on x = 0."""
    s = new("st_gallery_door", 312); gal_door(s, 0.0, True); return s
def gallery_end():
    """The end of a block's gallery at a corner: a portal and a glass end wall at x = 0 across the pavement, closing the corner, with the lock where the crossing over the next road comes in."""
    s = new("st_gallery_end", 313)
    s.box(-0.06, 0.12, 0, 0.4, -GD, 0.0, "granite", 0.02); s.box(-0.01, 0.01, 0.4, GH, -GD, 0.0, "glass_gallery", 0); s.box(-0.07, 0.14, GH, GH + 0.2, -GD, 0.14, "steel_dark", 0.01)
    gal_door(s, -2.3, False); return s

DW, DH = 0.034, 0.13   # the half width and the height of a dome's doorways, in its unit size (about 1.4 m and 2.8 m over a park): wider than the sim's gap (Terrain.LockHalf)
def dome():
    """A geodesic glass dome over a park, for a city sealed in from its air: a half sphere of radius 1 and 1 high (client/src/DomeView.cs stretches it over the park), steel struts along the edges of its triangles, glass in them, a low stone sill at its foot,
    and a doorway at each quarter (on X and Z) where the glazed link from the gallery comes in, framed in steel with a lit lintel."""
    s = new("st_dome", 314); s.limit, s.reach = 40.0, 40.0
    src = bmesh.new(); bmesh.ops.create_icosphere(src, subdivisions=3, radius=1.0)
    for v in src.verts:
        x, y, z = v.co.x, v.co.z, -v.co.y   # the poles up
        if -0.2 < y < 0.12: y = 0.0; l = math.hypot(x, z); x, z = x / l, z / l   # the ring of the foot flattened onto the ground
        v.co = V((x, y, z))
    src.verts.index_update(); keep = [f for f in src.faces if max(v.co.y for v in f.verts) > 0.01]
    glass = bmesh.new(); vm = {}
    for f in keep:
        vs = [vm.setdefault(v.index, glass.verts.new(v.co)) for v in f.verts]; glass.faces.new(vs)
    src.free()
    quarters = [(V((1, 0, 0)), V((0, 0, 1))), (V((0, 0, 1)), V((-1, 0, 0))), (V((-1, 0, 0)), V((0, 0, -1))), (V((0, 0, -1)), V((1, 0, 0)))]
    for d, t in quarters:   # cut each doorway out of the glass: split the faces along its sides and its head, then take away what is inside
        for co, no in ((t * DW, t), (-t * DW, t), (V((0, DH, 0)), V((0, 1, 0)))):
            bmesh.ops.bisect_plane(glass, geom=glass.verts[:] + glass.edges[:] + glass.faces[:], dist=1e-6, plane_co=co, plane_no=no)
        gone = [f for f in glass.faces if (lambda c: c.dot(d) > 0.5 and abs(c.dot(t)) < DW and c.y < DH)(f.calc_center_median())]
        bmesh.ops.delete(glass, geom=gone, context="FACES")
    bmesh.ops.recalc_face_normals(glass, faces=glass.faces[:])
    for e in glass.edges:
        a, b = e.verts[0].co, e.verts[1].co
        if a.y < 0.001 and b.y < 0.001: continue
        s.cyl(tuple(a), tuple(b), 0.0035, "steel_dark", 6, 0)
    s.add(glass, "glass_gallery", 0)
    s.lathe((0, 0, 0), (0, 1, 0), [(0, 1.012), (0.004, 1.012), (0.005, 1.004), (0.005, 0.996), (0, 0.996)], "granite", 64)
    for k, (d, t) in enumerate(quarters):
        a = k * math.pi / 2; s.at = Matrix.Translation(d) @ Matrix.Rotation(-a, 4, "Y")
        for z in (-DW - 0.005, DW): s.box(-0.012, 0.012, 0, DH + 0.012, z, z + 0.005, "steel_dark", 0)   # the jambs
        s.box(-0.012, 0.012, DH, DH + 0.014, -DW - 0.005, DW + 0.005, "steel_dark", 0); s.box(-0.013, 0.013, DH + 0.002, DH + 0.006, -DW + 0.004, DW - 0.004, "glow_panel", 0)
    s.at = Matrix.Identity(4); return s
LH = 2.6   # a link's height (Terrain.LinkHigh)
def dome_link():
    """The glazed link from a park's gallery into its dome: 2.5 m wide and LH high, z from 0 at the gallery's back to 1 at the dome's doorway (client/src/DomeView.cs stretches it to the gap), with a glass header over it up to the gallery's roof,
    steel portals at each end, a lit strip down each side of its roof, and a mat on the floor."""
    s = new("st_dome_link", 315); W = 1.25
    for x in (-W, W): s.box(x - 0.01, x + 0.01, 0.1, LH, 0, 1, "glass_gallery", 0); s.box(x - 0.05, x + 0.05, 0, 0.1, 0, 1, "granite", 0.01)
    s.box(-W, W, LH, LH + 0.02, 0, 1, "glass_gallery", 0)
    for x in (-W + 0.25, W - 0.25): s.box(x - 0.04, x + 0.04, LH - 0.05, LH - 0.02, 0, 1, "glow_street", 0)
    for z in (0.0, 0.97): s.box(-W - 0.08, W + 0.08, LH, LH + 0.18, z, z + 0.03, "steel_dark", 0.004)
    for x in (-W - 0.08, W + 0.02): s.box(x, x + 0.06, 0, GH, -0.05, 0.05, "steel_dark", 0.01)   # the posts at the gallery's back
    s.box(-W, W, LH + 0.18, GH, -0.01, 0.01, "glass_gallery", 0)   # the header up to the gallery's roof
    s.box(-W + 0.2, W - 0.2, 0, 0.012, 0.02, 0.98, "rubber", 0)
    return s
def gallery_back():
    """The glass at the back of one bay of a gallery where no building fronts it: from a dark plinth up to the gallery's roof at z = -GD, with a mullion and a transom; laid out as gallery() is."""
    s = new("st_gallery_back", 316)
    s.box(0, GL, 0, 0.4, -GD - 0.12, -GD + 0.06, "granite", 0.02); s.box(0, GL, 0.4, GH - 0.42, -GD - 0.01, -GD + 0.01, "glass_gallery", 0)
    s.box(GL / 2 - 0.025, GL / 2 + 0.025, 0.4, GH - 0.42, -GD - 0.05, -GD + 0.02, "steel_dark", 0.004); s.box(0, GL, 2.58, 2.62, -GD - 0.05, -GD + 0.02, "steel_dark", 0.004)
    s.box(-0.06, 0.06, 0, GH - 0.42, -GD - 0.07, -GD + 0.07, "steel_dark", 0.01)
    return s

ALL = {"st_dome": dome, "st_dome_link": dome_link, "st_gallery_back": gallery_back, "st_gallery": gallery, "st_gallery_door": gallery_door, "st_gallery_end": gallery_end, "st_sign": sign, "st_lamp": lamp, "st_tree": tree, "st_tree_far": lambda: tree(True), "st_bench": bench, "st_bollard": bollard, "st_shelter": shelter, "st_pillar": pillar, "st_bin": bin_, "st_planter": planter}
