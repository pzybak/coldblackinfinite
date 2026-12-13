"""Parts every station is built from: floors, cladding, ceilings, railings, lamps, seats and dock gear. Each station's own script picks the materials and the plan.
World coordinates are the station's, as in sim/. Walls are drawn in a frame: x along the wall, y up, z out of it."""
from rooms import *

# ---------------------------------------------------------------- frames
def on(s, side, at, a, b, y=0.0):
    """Work on a wall. side: l (faces +x), r (faces -x), f (faces +z), b (faces -z). a..b is the stretch in world coordinates; returns the same stretch in wall coordinates."""
    o, u, w, sg = {"l": ((at, y, 0), (0, 0, -1), (1, 0, 0), -1), "r": ((at, y, 0), (0, 0, 1), (-1, 0, 0), 1), "f": ((0, y, at), (1, 0, 0), (0, 0, 1), 1), "b": ((0, y, at), (-1, 0, 0), (0, 0, -1), -1)}[side]
    s.at = frame(o, u, w); return tuple(sorted((a * sg, b * sg)))
def off(s): s.at = I
def along(side, v): return v if side in "rf" else -v
def minus(r, h):
    """What is left of rectangle r (x0, x1, y0, y1) with h cut out."""
    x0, x1, y0, y1 = r; a0, a1, b0, b1 = h
    if a0 >= x1 - 1e-6 or a1 <= x0 + 1e-6 or b0 >= y1 - 1e-6 or b1 <= y0 + 1e-6: return [r]
    out = []
    if a0 > x0: out.append((x0, a0, y0, y1))
    if a1 < x1: out.append((a1, x1, y0, y1))
    m0, m1 = max(x0, a0), min(x1, a1)
    if b0 > y0: out.append((m0, m1, y0, b0))
    if b1 < y1: out.append((m0, m1, b1, y1))
    return out
def cut(rs, holes):
    for h in holes: rs = [q for r in rs for q in minus(r, h)]
    return [r for r in rs if r[1] - r[0] > 0.02 and r[3] - r[2] > 0.02]

# ---------------------------------------------------------------- surfaces
def slabs(s, x0, x1, z0, z1, mat, size=2.0, y=0.0, joint=None, holes=(), deep=0.03, sz=None, bevel=0.0015):
    """A floor of square slabs, each its own piece of stone, with metal strips let in between them."""
    nx, nz = max(1, round((x1 - x0) / size)), max(1, round((z1 - z0) / (sz or size))); dx, dz = (x1 - x0) / nx, (z1 - z0) / nz
    for i in range(nx):
        for j in range(nz):
            for a, b, c, d in cut([(x0 + i * dx, x0 + (i + 1) * dx, z0 + j * dz, z0 + (j + 1) * dz)], holes): s.box(a, b, y - deep, y, c, d, mat, bevel, wear=0)
    if joint:
        w = 0.006
        for i in range(1, nx):
            for a, b, c, d in cut([(x0 + i * dx - w, x0 + i * dx + w, z0, z1)], [(h[0] - 1, h[1] + 1, h[2], h[3]) if h[0] <= x0 + i * dx <= h[1] else (0, 0, 0, 0) for h in holes]): s.box(a, b, y - 0.01, y + 0.0015, c, d, joint, 0)
        for j in range(1, nz):
            for a, b, c, d in cut([(x0, x1, z0 + j * dz - w, z0 + j * dz + w)], [(h[0], h[1], h[2] - 1, h[3] + 1) if h[2] <= z0 + j * dz <= h[3] else (0, 0, 0, 0) for h in holes]): s.box(a, b, y - 0.01, y + 0.0015, c, d, joint, 0)
def inlay(s, poly, y, mat, h=0.003):
    """A flat shape let into a floor. poly is (x, z) anticlockwise seen from above."""
    keep = s.at; s.at = keep @ Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1))); s.prism([(x, -z) for x, z in poly][::-1], y - 0.01, y + h, mat, 0); s.at = keep
def clad(s, u0, u1, y0, y1, mat, pw=1.5, ph=1.2, holes=(), gap=0.006, z=0.022, bevel=0.003, brick=False, wear=0.0):
    """Panels hung on a wall with shadow gaps between them."""
    for a, b, c, d in cut([(u0, u1, y0, y1)], holes): s.box(a, b, c, d, -0.004, 0.004, "void", 0)
    rows = max(1, round((y1 - y0) / ph)); n = max(1, round((u1 - u0) / pw)); h = (y1 - y0) / rows; w = (u1 - u0) / n
    for j in range(rows):
        sh = w / 2 if brick and j % 2 else 0
        for i in range(n + (1 if sh else 0)):
            a, b = max(u0, u0 + i * w - sh), min(u1, u0 + (i + 1) * w - sh)
            for q in cut([(a + gap / 2, b - gap / 2, y0 + j * h + gap / 2, y0 + (j + 1) * h - gap / 2)], holes): s.box(q[0], q[1], q[2], q[3], 0.003, z, mat, bevel, wear=wear)
def wain(s, u0, u1, y0, y1, mat, w=0.9, z=0.02, holes=(), rail=0.09, inner=None):
    """Framed wooden panelling."""
    n = max(1, round((u1 - u0) / w)); dx = (u1 - u0) / n
    for r in cut([(u0, u1, y0, y1)], holes): s.box(*r, -0.004, z * 0.45, inner or mat, 0)
    for i in range(n):
        a, b = u0 + i * dx, u0 + (i + 1) * dx
        if len(cut([(a, b, y0, y1)], holes)) != 1 or cut([(a, b, y0, y1)], holes)[0] != (a, b, y0, y1): continue
        ring(s, a + 0.002, b - 0.002, y0, y1, rail, 0, z, mat, 0.003, wear=0); ring(s, a + rail + 0.002, b - rail - 0.002, y0 + rail, y1 - rail, 0.018, 0, z * 1.35, mat, 0.005, wear=0)
        if b - a > 0.5: s.prism(rrect(a + rail + 0.07, b - rail - 0.07, y0 + rail + 0.05, y1 - rail - 0.05, 0.001, 1), 0.002, z * 0.9, mat, 0.008, wear=0)
def band(s, u0, u1, y0, y1, z, mat, bevel=0.003, holes=(), wear=0.4):
    for a, b, c, d in cut([(u0, u1, y0, y1)], holes): s.box(a, b, c, d, 0, z, mat, bevel, wear=wear)
def mould(s, u0, u1, y, mat, h=0.09, z=0.05, flip=False):
    """A moulded rail or cornice."""
    p = [(0, 0), (z * 0.35, 0), (z * 0.5, h * 0.2), (z * 0.5, h * 0.42), (z * 0.85, h * 0.62), (z, h * 0.74), (z, h), (0, h)]; p = [(a, h - b) for a, b in p][::-1] if flip else p; s.bar([(a, y + b) for a, b in p], u0, u1, mat, 0.002, wear=0.4)
def panels(s, x0, x1, z0, z1, y, mat, size=1.2, holes=(), drop=0.02, gap=0.008, sz=None, wear=0.0):
    """Ceiling sheets seen from below."""
    nx, nz = max(1, round((x1 - x0) / size)), max(1, round((z1 - z0) / (sz or size))); dx, dz = (x1 - x0) / nx, (z1 - z0) / nz
    for a, b, c, d in cut([(x0, x1, z0, z1)], holes): s.box(a, b, y - 0.004, y + 0.01, c, d, "void", 0)
    for i in range(nx):
        for j in range(nz):
            for a, b, c, d in cut([(x0 + i * dx + gap / 2, x0 + (i + 1) * dx - gap / 2, z0 + j * dz + gap / 2, z0 + (j + 1) * dz - gap / 2)], holes): s.box(a, b, y - drop, y - 0.003, c, d, mat, 0.003, wear=wear)

# ---------------------------------------------------------------- fittings
def spot(s, x, y, z, r=0.07, mat="brass", glow="glow_lamp"):
    """A downlight let into a ceiling at height y."""
    s.lathe((x, y, z), (0, -1, 0), [(0, r * 1.35), (0.006, r * 1.35), (0.01, r * 1.22), (0.01, r), (0.002, r * 0.94)], mat, 24); s.lathe((x, y - 0.0035, z), (0, -1, 0), [(0, r * 0.93), (0.002, r * 0.93)], glow, 20)
def striplight(s, x0, x1, z0, z1, y, mat="paint_dark", glow="glow_panel"):
    ring_(s, x0, x1, z0, z1, 0.03, y - 0.04, y, mat); s.box(x0 + 0.03, x1 - 0.03, y - 0.022, y - 0.01, z0 + 0.03, z1 - 0.03, glow, 0)
def ring_(s, x0, x1, z0, z1, w, y0, y1, mat, bevel=0.003):
    s.box(x0, x1, y0, y1, z0, z0 + w, mat, bevel); s.box(x0, x1, y0, y1, z1 - w, z1, mat, bevel); s.box(x0, x0 + w, y0, y1, z0 + w, z1 - w, mat, bevel); s.box(x1 - w, x1, y0, y1, z0 + w, z1 - w, mat, bevel)
def sconce(s, x, y, mat="brass", glow="glow_lamp"):
    """A wall lamp with a shielded tube, in a wall frame."""
    s.plate(x - 0.05, x + 0.05, y - 0.2, y + 0.2, 0.02, 0.032, mat, 0.02, 0.004); s.lathe((x, y - 0.17, 0.085), (0, 1, 0), [(0, 0.028), (0.34, 0.028)], glow, 16)
    for q in (-0.185, 0.165): s.lathe((x, y + q, 0.085), (0, 1, 0), [(0, 0.034), (0.003, 0.04), (0.017, 0.04), (0.02, 0.034)], mat, 20); s.box(x - 0.012, x + 0.012, y + q + 0.004, y + q + 0.016, 0.03, 0.06, mat, 0.002)
    s.box(x - 0.05, x + 0.05, y - 0.16, y + 0.16, 0.122, 0.128, mat, 0.002)
def rail(s, u0, u1, y, h=1.05, post="paint_dark", top="brass", glass="glass_rail", pitch=1.25):
    """A glass balustrade; stands on y at z = 0..0.1 of the frame."""
    n = max(1, round((u1 - u0) / pitch)); w = (u1 - u0) / n; s.box(u0, u1, y, y + 0.09, 0.015, 0.085, post, 0.004, wear=0.3)
    for i in range(n + 1): x = min(max(u0 + i * w, u0 + 0.025), u1 - 0.025); s.box(x - 0.022, x + 0.022, y + 0.09, y + h - 0.04, 0.03, 0.07, post, 0.004, wear=0.3); s.box(x - 0.026, x + 0.026, y + h - 0.075, y + h - 0.035, 0.026, 0.074, top, 0.003)
    for i in range(n): s.box(u0 + i * w + 0.035, u0 + (i + 1) * w - 0.035, y + 0.12, y + h - 0.09, 0.044, 0.056, glass, 0)
    s.lathe((u0, y + h - 0.02, 0.05), (1, 0, 0), [(0, 0.024), (0.002, 0.026), (u1 - u0 - 0.002, 0.026), (u1 - u0, 0.024)], top, 14)
def bench(s, x0, x1, z0, z1, y=0.0, seat="hide_green", leg="brass", h=0.46, frame_="paint_dark"):
    """A deep buttoned bench on metal legs."""
    n = max(1, round((x1 - x0) / 0.64)); w = (x1 - x0) / n; s.box(x0 + 0.02, x1 - 0.02, y + h - 0.2, y + h - 0.12, z0 + 0.02, z1 - 0.02, frame_, 0.006)
    for i in range(n): s.soft(x0 + i * w + 0.004, x0 + (i + 1) * w - 0.004, y + h - 0.13, y + h, z0 + 0.01, z1 - 0.01, seat, 0.035, 0.018, 8)
    for x in (x0 + 0.12, x1 - 0.12):
        for z in (z0 + 0.08, z1 - 0.08): s.cyl((x, y, z), (x, y + h - 0.2, z), 0.018, leg, 12); s.lathe((x, y, z), (0, 1, 0), [(0, 0.03), (0.006, 0.03), (0.01, 0.02)], leg, 14)
        s.cyl((x, y + 0.1, z0 + 0.08), (x, y + 0.1, z1 - 0.08), 0.01, leg, 8)
def stool(s, x, z, y=0.0, h=0.76, seat="seat", metal="brass"):
    s.lathe((x, y, z), (0, 1, 0), [(0, 0.17), (0.008, 0.17), (0.014, 0.155), (0.03, 0.05), (0.06, 0.026), (h - 0.1, 0.026), (h - 0.07, 0.07), (h - 0.06, 0.12)], metal, 24); s.lathe((x, y + h - 0.065, z), (0, 1, 0), [(0, 0.155), (0.012, 0.172), (0.045, 0.172), (0.06, 0.15), (0.067, 0.09), (0.069, 0.01)], seat, 28)
    if h > 0.6: s.tube([(x + 0.135 * math.cos(t), y + 0.24, z + 0.135 * math.sin(t)) for t in [math.tau * i / 20 for i in range(21)]], 0.009, metal, 8, 0); [s.cyl((x, y + 0.24, z), (x + 0.135 * math.cos(t), y + 0.24, z + 0.135 * math.sin(t)), 0.006, metal, 6) for t in (0.5, 2.6, 4.7)]
def table(s, x, z, r=0.36, y=0.0, h=0.76, top="walnut", metal="brass"):
    s.lathe((x, y, z), (0, 1, 0), [(0, r * 0.62), (0.01, r * 0.62), (0.02, r * 0.56), (0.04, 0.05), (0.08, 0.034), (h - 0.08, 0.034), (h - 0.05, 0.12), (h - 0.035, 0.14)], metal, 28); s.lathe((x, y + h - 0.035, z), (0, 1, 0), [(0, r - 0.012), (0.006, r), (0.03, r), (0.035, r - 0.006)], top, 40); s.lathe((x, y + h - 0.028, z), (0, 1, 0), [(0, r), (0.0005, r + 0.004), (0.021, r + 0.004), (0.0215, r)], metal, 40)
def portalframe(s, u0, u1, y0, y1, mat="marble", line="brass", w=0.22, z=0.07, deep=0.4):
    """A stone surround to an opening, with a metal line and reveals through the wall."""
    for a, b in ((u0 - w, u0), (u1, u1 + w)): s.box(a, b, y0, y1 + w, 0, z, mat, 0.006, wear=0)
    s.box(u0, u1, y1, y1 + w, 0, z, mat, 0.006, wear=0); l = 0.018
    for a, b in ((u0 - l, u0 + 0.004), (u1 - 0.004, u1 + l)): s.box(a, b, y0, y1 + l, 0, z + 0.012, line, 0.003)
    s.box(u0, u1, y1 - 0.004, y1 + l, 0, z + 0.012, line, 0.003)
    for a, b in ((u0 - 0.004, u0 + 0.014), (u1 - 0.014, u1 + 0.004)): s.box(a, b, y0, y1, -deep / 2 - 0.002, 0, mat, 0.002, wear=0)
    s.box(u0, u1, y1 - 0.014, y1 + 0.004, -deep / 2 - 0.002, 0, mat, 0.002, wear=0)
def leaf(name, w, h, post="brass", glass="glass_frost", kick="paint_dark"):
    """One sliding door leaf, centred on its own origin, bottom at 0. Pull on the +x side."""
    s = Set(name, 5); ring(s, -w / 2, w / 2, 0.008, h, 0.055, -0.022, 0.022, post, 0.004); s.box(-w / 2 + 0.055, w / 2 - 0.055, 0.063, 0.3, -0.018, 0.018, kick, 0.003); s.box(-w / 2 + 0.055, w / 2 - 0.055, 0.3, h - 0.055, -0.006, 0.006, glass, 0); s.box(-w / 2 + 0.055, w / 2 - 0.055, 1.02, 1.07, -0.02, 0.02, post, 0.003)
    for z in (-1, 1): s.tube([(w / 2 - 0.1, 0.75, z * 0.02), (w / 2 - 0.1, 0.75, z * 0.07), (w / 2 - 0.1, 1.45, z * 0.07), (w / 2 - 0.1, 1.45, z * 0.02)], 0.012, post, 10, 0.03)
    return s
def octagon(c, apothem, y=None):
    r = apothem / math.cos(math.pi / 8); return [(c[0] + r * math.cos(math.pi / 8 + math.tau * k / 8), c[1] + r * math.sin(math.pi / 8 + math.tau * k / 8)) for k in range(8)]
def octa(s, c, y0, prof, mat, **k):
    """A turned shape with eight flat sides: (height, apothem) rings."""
    s.eight = True; bm = bmesh.new(); rings = []
    for h, a in prof: rings.append([bm.verts.new((x, y0 + h, z)) for x, z in octagon(c, a)])
    for j in range(len(prof) - 1):
        for i in range(8): q = (i + 1) % 8; bm.faces.new((rings[j][i], rings[j][q], rings[j + 1][q], rings[j + 1][i]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return s.add(bm, mat, k.pop("bevel", 0.006), **k)

# ---------------------------------------------------------------- cameras: an arm and a turning head, and a dome
def camera(name="camera"):
    """A wall camera. The head turns about its own origin and looks along -z; the arm fixes to a wall behind it at +z 0.28."""
    s = Set(name, 8); s.lathe((0, 0.02, 0.28), (0, 0, -1), [(0, 0.06), (0.012, 0.06), (0.018, 0.048)], "paint_white", 20); s.tube([(0, 0.02, 0.265), (0, 0.02, 0.06), (0, 0.11, 0.0), (0, 0.085, 0)], 0.016, "paint_white", 12, 0.05); s.lathe((0, 0.1, 0), (0, -1, 0), [(0, 0.028), (0.025, 0.028), (0.03, 0.02)], "iron", 18)
    for t in range(4): a = math.tau * (t + 0.5) / 4; s.lathe((0.045 * math.cos(a), 0.02 + 0.045 * math.sin(a), 0.268), (0, 0, -1), [(0, 0.006), (0.005, 0.005)], "steel", 8)
    s.node("head"); s.box(-0.05, 0.05, -0.045, 0.045, -0.15, 0.13, "paint_white", 0.012, seg=2); s.box(-0.058, 0.058, 0.046, 0.054, -0.2, 0.11, "paint_white", 0.003); s.lathe((0, 0, -0.145), (0, 0, -1), [(0, 0.042), (0.03, 0.042), (0.034, 0.038), (0.034, 0.03), (0.012, 0.026)], "plastic", 26); s.lathe((0, 0, -0.148), (0, 0, -1), [(0, 0.028), (0.008, 0.024), (0.012, 0.012), (0.0125, 0.001)], "port", 24)
    s.box(-0.018, 0.018, 0.04, 0.072, -0.015, 0.015, "iron", 0.003); s.tube([(0.03, -0.02, 0.128), (0.03, -0.02, 0.17), (0.0, 0.06, 0.12), (0.0, 0.075, 0.03)], 0.006, "rubber", 8, 0.04); return s
def dome(name="camdome"):
    s = Set(name, 9); s.lathe((0, 0, 0), (0, -1, 0), [(0, 0.12), (0.03, 0.12), (0.045, 0.105), (0.05, 0.098)], "paint_white", 32); s.lathe((0, -0.048, 0), (0, -1, 0), [(0, 0.095)] + [(0.095 * math.sin(t), 0.095 * math.cos(t)) for t in [math.pi / 2 * i / 8 for i in range(1, 9)]], "glass_dark", 28); return s

# ---------------------------------------------------------------- dock gear
def container(s, x0, x1, z0, z1, h, mat, along_x=True):
    """A shipping container: corrugated sides, corner castings, doors with lock rods."""
    e = 0.07; s.box(x0 + e, x1 - e, 0.12, h - 0.05, z0 + e, z1 - e, mat, 0)
    for x in (x0, x1 - 0.1):
        for z in (z0, z1 - 0.1):
            s.box(x, x + 0.1, 0.0, h, z, z + 0.1, mat, 0.008)
            for y in (0, h - 0.12): s.box(x - 0.004, x + 0.104, y, y + 0.12, z - 0.004, z + 0.104, "iron", 0.008)
    for z in (z0, z1 - 0.08): s.box(x0 + 0.1, x1 - 0.1, 0, 0.14, z, z + 0.08, mat, 0.008); s.box(x0 + 0.1, x1 - 0.1, h - 0.09, h, z, z + 0.08, mat, 0.008)
    for x in (x0, x1 - 0.08): s.box(x, x + 0.08, 0, 0.14, z0 + 0.1, z1 - 0.1, mat, 0.008); s.box(x, x + 0.08, h - 0.09, h, z0 + 0.1, z1 - 0.1, mat, 0.008)
    s.box(x0 + 0.05, x1 - 0.05, h - 0.03, h - 0.01, z0 + 0.05, z1 - 0.05, mat, 0)
    sides = [("f", z1 - e, x0 + 0.1, x1 - 0.1), ("b", z0 + e, x0 + 0.1, x1 - 0.1), ("r", x0 + e, z0 + 0.1, z1 - 0.1), ("l", x1 - e, z0 + 0.1, z1 - 0.1)]; door = "r" if along_x else "b"
    for sd, at, a, b in sides:
        u0, u1 = on(s, sd, at, a, b)
        if sd == door:
            m = (u0 + u1) / 2
            for a2, b2 in ((u0 + 0.01, m - 0.005), (m + 0.005, u1 - 0.01)):
                s.plate(a2, b2, 0.16, h - 0.11, 0, 0.03, mat, 0.02, 0.005); [s.prism(rrect(a2 + 0.06, b2 - 0.06, 0.26 + k * 0.42, 0.56 + k * 0.42, 0.03), 0.02, 0.04, mat, 0.008) for k in range(int((h - 0.5) / 0.42))]
                for q in (0.28, 0.72):
                    x = a2 + (b2 - a2) * q; s.cyl((x, 0.1, 0.062), (x, h - 0.07, 0.062), 0.016, "steel", 10); [s.box(x - 0.035, x + 0.035, y, y + 0.05, 0.03, 0.075, "iron", 0.004) for y in (0.3, 1.0, h - 0.5)]; s.box(x - 0.02, x + 0.2, 1.12, 1.16, 0.066, 0.084, "steel", 0.004)
        else:
            n = max(2, round((u1 - u0) / 0.28)); w = (u1 - u0) / n
            for i in range(n): a2, b2 = u0 + i * w + 0.035, u0 + (i + 1) * w - 0.035; s.box(a2, b2, 0.15, h - 0.1, 0, 0.042, mat, 0.03, wear=0.25)
    off(s)
def case(s, x0, x1, z0, z1, y, h, mat, trim="iron"):
    """A transit case with edge strips and catches."""
    s.box(x0 + 0.01, x1 - 0.01, y + 0.05, y + h - 0.01, z0 + 0.01, z1 - 0.01, mat, 0.01); t = 0.035
    for x in (x0, x1 - t):
        for z in (z0, z1 - t): s.box(x, x + t, y + 0.02, y + h, z, z + t, trim, 0.004)
    for q in (y + 0.02, y + h - t):
        for z in (z0, z1 - t): s.box(x0 + t, x1 - t, q, q + t, z, z + t, trim, 0.004)
        for x in (x0, x1 - t): s.box(x, x + t, q, q + t, z0 + t, z1 - t, trim, 0.004)
    for x in (x0 + 0.12, x1 - 0.2): s.box(x, x + 0.08, y, y + 0.05, z0 + 0.04, z1 - 0.04, "rubber", 0.004)
    m = (x0 + x1) / 2
    for z, q in ((z0 - 0.012, 1), (z1, 1)): s.box(m - 0.05, m + 0.05, y + h * 0.62, y + h * 0.62 + 0.09, z, z + 0.012, "steel", 0.003); s.box(m + 0.14, m + 0.34, y + h * 0.3, y + h * 0.3 + 0.13, z + 0.004, z + 0.008, "label", 0)
def barrel(s, c, r, L, axis, mat, end="iron"):
    """A pressure vessel on its side, in cradles."""
    a = V(axis); s.lathe(c, axis, [(0, r * 0.35), (r * 0.12, r * 0.72), (r * 0.32, r * 0.94), (r * 0.5, r), (L - r * 0.5, r), (L - r * 0.32, r * 0.94), (L - r * 0.12, r * 0.72), (L, r * 0.35)], mat, 40); c = V(c)
    for q in (0.25, 0.75): p = c + a * L * q; s.lathe(p - a * 0.04, axis, [(0, r + 0.002), (0.004, r + 0.012), (0.076, r + 0.012), (0.08, r + 0.002)], end, 40); x = V((0, 1, 0)).cross(a); w = x * r * 0.8; b0, b1 = p - w - a * 0.06, p + w + a * 0.06; s.box(min(b0.x, b1.x), max(b0.x, b1.x), 0, c.y - r * 0.72, min(b0.z, b1.z), max(b0.z, b1.z), end, 0.008)
    e = c + a * L; s.lathe(e - a * 0.02, axis, [(0, r * 0.3), (0.05, r * 0.3), (0.06, r * 0.26), (0.06, r * 0.12), (0.14, r * 0.12)], "steel", 20)
def mule(s, x0, x1, z0, z1):
    """A low cargo tractor: cab at the low-z end, flat deck behind."""
    m = (x0 + x1) / 2; s.box(x0 + 0.06, x1 - 0.06, 0.2, 0.42, z0 + 0.05, z1 - 0.05, "iron", 0.02); s.box(x0, x1, 0.42, 0.52, z0 + 1.35, z1, "paint_dark", 0.012); s.box(x0 + 0.08, x1 - 0.08, 0.52, 0.535, z0 + 1.43, z1 - 0.08, "dplate", 0.003)
    for x, q in ((x0 + 0.02, 1), (x1 - 0.02, -1)):
        for z in (z0 + 0.5, z1 - 0.5): s.lathe((x, 0.24, z), (q, 0, 0), [(0, 0.16), (0.01, 0.22), (0.03, 0.24), (0.2, 0.24), (0.22, 0.22), (0.23, 0.15)], "rubber", 30); s.lathe((x - q * 0.004, 0.24, z), (q, 0, 0), [(0, 0.05), (0.004, 0.13), (0.02, 0.14)], "steel", 20); [s.lathe((x - q * 0.006, 0.24 + 0.09 * math.sin(t), z + 0.09 * math.cos(t)), (q, 0, 0), [(0, 0.012), (0.02, 0.012)], "iron", 6) for t in [math.tau * i / 5 for i in range(5)]]
    s.box(x0 + 0.02, x1 - 0.02, 0.42, 0.98, z0 + 0.02, z0 + 0.46, "paint_orange", 0.05, seg=2); s.box(x0 + 0.1, x1 - 0.1, 0.5, 0.9, z0, z0 + 0.03, "iron", 0.006)
    for i in range(7): s.box(x0 + 0.14, x1 - 0.14, 0.53 + i * 0.05, 0.555 + i * 0.05, z0 - 0.008, z0 + 0.012, "paint_dark", 0.003)
    for x in (x0 + 0.17, x1 - 0.17): s.lathe((x, 0.94, z0 + 0.02), (0, 0, -1), [(0, 0.05), (0.02, 0.05), (0.024, 0.04)], "iron", 18); s.lathe((x, 0.94, z0 + 0.0), (0, 0, -1), [(0, 0.039), (0.006, 0.036)], "glow_lamp", 16)
    s.soft(m - 0.28, m + 0.28, 0.52, 0.66, z0 + 0.72, z0 + 1.18, "seat_trim", 0.04); s.soft(m - 0.28, m + 0.28, 0.66, 1.12, z0 + 1.14, z0 + 1.26, "seat_trim", 0.04); s.box(x0 + 0.03, x1 - 0.03, 0.42, 0.53, z0 + 0.46, z0 + 1.32, "paint_dark", 0.01)
    s.cyl((m, 0.9, z0 + 0.4), (m, 1.02, z0 + 0.6), 0.016, "steel", 10); s.tube([(m + 0.16 * math.cos(t), 1.03 + 0.08 * math.sin(t), z0 + 0.6 + 0.12 * math.sin(t)) for t in [math.tau * i / 24 for i in range(25)]], 0.013, "rubber", 8, 0)
    for x in (x0 + 0.06, x1 - 0.06): s.tube([(x, 0.5, z0 + 1.3), (x, 1.96, z0 + 1.3), (x, 1.96, z0 + 0.3), (x, 0.96, z0 + 0.24)], 0.022, "paint_dark", 10, 0.12)
    for z in (z0 + 0.5, z0 + 1.2): s.cyl((x0 + 0.06, 1.96, z), (x1 - 0.06, 1.96, z), 0.018, "paint_dark", 10)
    s.box(x0 + 0.05, x1 - 0.05, 1.97, 1.99, z0 + 0.32, z0 + 1.28, "paint_orange", 0.004); s.lathe((m, 1.99, z0 + 0.8), (0, 1, 0), [(0, 0.06), (0.02, 0.06), (0.025, 0.048), (0.08, 0.045), (0.095, 0.02)], "glow_amber", 18)
    case(s, x0 + 0.2, x0 + 0.9, z1 - 1.0, z1 - 0.25, 0.535, 0.5, "paint_olive")
def pallet(s, x0, x1, z0, z1):
    for i in range(6): a = x0 + (x1 - x0) * i / 6; s.box(a + 0.01, a + (x1 - x0) / 6 - 0.02, 0.1, 0.125, z0, z1, "iron", 0.003)
    for z in (z0, (z0 + z1) / 2 - 0.05, z1 - 0.1): s.box(x0, x1, 0, 0.1, z, z + 0.1, "iron", 0.005)

# ---------------------------------------------------------------- growing things
def blade(s, p, d, L, w, droop, mat, seg=5, fold=0.25):
    """One long leaf: out of p along d, bending down under its own weight."""
    bm = bmesh.new(); d = V(d).normalized(); side = d.cross(V((0, 1, 0))); side = side.normalized() if side.length > 1e-3 else V((1, 0, 0)); p = V(p); rows = []
    for i in range(seg + 1):
        t = i / seg; q = p + d * L * t + V((0, -droop * L * t * t, 0)); k = w * math.sin(math.pi * min(1, t * 0.86 + 0.1)) ** 0.8 if i < seg else 0.001; u = side.cross(d).normalized() * k * fold; rows.append([bm.verts.new(q - side * k + u), bm.verts.new(q), bm.verts.new(q + side * k + u)])
    for a, b in zip(rows, rows[1:]):
        for j in (0, 1): bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
    return s.add(bm, mat, 0)
def plant(s, x, y, z, h, mat="leaf", n=14, keep=None):
    """A clump of arching leaves. keep is the stretch of x it must stay inside."""
    for i in range(n):
        a = math.tau * (i + s.r.random() * 0.7) / n * 2.4; up = s.r.uniform(0.9, 2.6) * (0.6 + i / n); d = V((math.cos(a), up, math.sin(a))).normalized(); L = h * s.r.uniform(0.75, 1.1)
        if keep: m = (keep[1] - x if d.x > 0 else x - keep[0]); d.x = math.copysign(min(abs(d.x), max(0.02, m / L)), d.x)
        blade(s, (x, y, z), d, L, h * s.r.uniform(0.05, 0.085), s.r.uniform(0.15, 0.5), mat)

