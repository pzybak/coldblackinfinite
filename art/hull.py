"""The Kestrel from outside: plated hull, nose, engine pods, landing gear. Collision is sim/Structures.cs; corners are cut in from its boxes."""
from kestrel import *
I = Matrix.Identity(4); PAINTS = ("hull_a",) * 14 + ("hull_e",) * 5 + ("hull_b",) * 1

def slab(s, q, t, mat, gap=0.012, bevel=0.008, out=None, **k):
    """A plate over four points, shrunk by gap and raised by t; a sheet (t below 0) reaches deeper than the plates on it, or their backs, seen from the cockpit, lie in one plane and flicker. out is any point on the outer side."""
    q = [V(p) for p in q]; m = sum(q, V((0, 0, 0))) / 4; n = (q[2] - q[0]).cross(q[3] - q[1]).normalized(); n = n if out is None or n.dot(V(out) - m) > 0 else -n; r = []
    for i in range(4):
        a, b, c = q[i - 1], q[i], q[(i + 1) % 4]; d, e = (a - b), (c - b)
        if d.length < 1e-4 or e.length < 1e-4: r.append(b); continue
        d, e = d.normalized(), e.normalized(); sn = max(0.3, d.cross(e).length); r.append(b + (d + e) * (gap / sn))
    bm = bmesh.new(); lo = [bm.verts.new(p - n * (0.02 if t > 0 else 0.026)) for p in r]; hi = [bm.verts.new(p + n * t) for p in r]; bm.faces.new(lo); bm.faces.new(hi)
    for i in range(4): j = (i + 1) % 4; bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); s.add(bm, mat, bevel, **k); return m, n
def sheet(s, q, mat="hull_d", out=None): return slab(s, q, -0.015, mat, 0, 0, out)

def plating(s, x0, x1, y0, y1, cuts=(), keep=(), big=1.5, small=0.45, mats=PAINTS):
    """Covers a flat face in uneven plates. cuts stay open, keep become one plain plate each."""
    xs = sorted({x0, x1, *(c for b in (*cuts, *keep) for c in b[:2] if x0 < c < x1)}); ys = sorted({y0, y1, *(c for b in (*cuts, *keep) for c in b[2:] if y0 < c < y1)}); hit = lambda a, b, c, d, L: any(a < q[1] - 1e-4 and b > q[0] + 1e-4 and c < q[3] - 1e-4 and d > q[2] + 1e-4 for q in L)
    for a, b in zip(xs, xs[1:]):
        for c, d in zip(ys, ys[1:]):
            if hit(a, b, c, d, cuts): continue
            s.box(a, b, c, d, -0.05, -0.01, "hull_d", 0)
            if hit(a, b, c, d, keep): continue
            todo = [(a, b, c, d)]
            while todo:
                p = todo.pop(); w, h = p[1] - p[0], p[3] - p[2]
                if (w > big or h > big * 0.62 or (w > small * 2.2 and s.r.random() < 0.3)) and max(w, h * 1.5) > small * 1.4:
                    f = s.r.choice((0.35, 0.5, 0.5, 0.65))
                    if w > h * 1.5: m = p[0] + w * f; todo += [(p[0], m, *p[2:]), (m, p[1], *p[2:])]
                    else: m = p[2] + h * f; todo += [(p[0], p[1], p[2], m), (p[0], p[1], m, p[3])]
                    continue
                plate(s, *p, mats)
    for q in keep: s.plate(q[0] + 0.008, q[1] - 0.008, q[2] + 0.008, q[3] - 0.008, -0.02, 0.02, "hull_a", 0.04, 0.008, (9, 3), 0.045, 0.011)
def plate(s, a, b, c, d, mats=PAINTS):
    g = 0.009; a, b, c, d = a + g, b - g, c + g, d - g; w, h = b - a, d - c; z = s.r.choice((0.008, 0.014, 0.014, 0.022)); m = s.r.choice(mats); s.plate(a, b, c, d, -0.02, z, m, min(0.035, w * 0.2, h * 0.2), 0.006); x, y = (a + b) / 2, (c + d) / 2
    if w > 0.3 and h > 0.3: n = max(2, round(w / 0.28)); [s.lathe((a + 0.035 + (w - 0.07) * i / (n - 1), e, z), (0, 0, 1), [(0, 0.0105), (0.005, 0.008)], "steel", 6) for i in range(n) for e in (c + 0.035, d - 0.035)]
    k = s.r.random()
    if w > 0.5 and h > 0.38 and k < 0.12: s.louvres(x - w * 0.32, x + w * 0.32, y - h * 0.28, y + h * 0.28, z, "hull_d", 0.045, 0.025, 0.02)
    elif w > 0.5 and h > 0.38 and k < 0.24:
        s.plate(x - w * 0.3, x + w * 0.3, y - h * 0.3, y + h * 0.3, z, z + 0.012, m, 0.05, 0.006); s.box(x + w * 0.16, x + w * 0.24, y - 0.03, y + 0.03, z + 0.011, z + 0.0135, "void", 0); s.box(x + w * 0.17, x + w * 0.23, y - 0.008, y + 0.008, z + 0.012, z + 0.022, "steel", 0.003)
        for q in (-0.2, 0.2): s.box(x - w * 0.3 - 0.02, x - w * 0.3 + 0.03, y + q * h - 0.025, y + q * h + 0.025, z, z + 0.026, "steel", 0.006)
    elif w > 0.4 and h > 0.3 and k < 0.36: [s.prism(rrect(a + w * 0.15, b - w * 0.15, c + h * (0.2 + 0.22 * i), c + h * (0.32 + 0.22 * i), 0.02), z - 0.002, z + 0.012, m, 0.006) for i in range(3)]
    elif k < 0.42 and w > 0.35: s.plate(a + 0.07, a + min(0.27, w - 0.07), c + 0.07, c + 0.14, z, z + 0.001, "label", 0.004, 0)
def rail(s, pts, mat="hazard"):
    """A handhold for people outside: posts every half metre."""
    s.tube(pts, 0.017, mat, 12, 0.05)
def thruster(s, p, w):
    """A block of four small nozzles."""
    s.at = facing(p, w); s.box(-0.17, 0.17, -0.17, 0.17, -0.1, 0.1, "hull_d", 0.03); s.plate(-0.2, 0.2, -0.2, 0.2, -0.1, 0.02, "hull_b", 0.04, 0.008, (2, 2), 0.03, 0.009)
    for d, o in (((1, 0, 0.2), (0.17, 0, 0.05)), ((-1, 0, 0.2), (-0.17, 0, 0.05)), ((0, 1, 0.2), (0, 0.17, 0.05)), ((0, 0, 1), (0, 0, 0.1))): s.lathe(o, d, [(0, 0.028), (0.02, 0.03), (0.09, 0.062), (0.095, 0.058), (0.03, 0.02), (0.028, 0.0)], "nozzle", 20)
    s.at = I

BODY = [(2.55, -0.5), (2.9, -0.15), (2.9, 0.62), (2.9, 2.45), (2.45, 2.9)]; BODY += [(-x, y) for x, y in BODY[::-1]]
NECK = [(1.5, -0.42), (1.88, 0.0), (1.86, 0.6), (1.5, 2.36), (1.38, 2.47)]; NECK += [(-x, y) for x, y in NECK[::-1]]
def hull():
    s = Set("hull", 101); s.limit, s.round = 0.9, 1; Z0, Z1 = -6.1, 12.5; mid = V((0, 1.2, 3))
    # sides. Frames look outward: starboard u = -z, port u = z
    door = (-0.82, 0.62, -0.06, 2.2); s.at = frame((2.9, 0, 0), (0, 0, -1), (1, 0, 0)); plating(s, -Z1, -Z0, -0.15, 2.2, (door,), ((1.75, 5.25, 1.22, 2.2),)); plating(s, -Z1, -Z0, 2.2, 2.45, (), (), 2.2, 0.6, ("hull_c",))
    # the airlock mouth
    ring(s, *door, 0.12, -0.04, 0.07, "hull_d", 0.02); ring(s, door[0] + 0.12, door[1] - 0.12, 0, 2.05, 0.035, 0.0, 0.085, "hazard", 0.006); [s.bolt(u, y, 0.07, 0.014) for u in (door[0] + 0.06, door[1] - 0.06) for y in (0.1, 0.5, 0.9, 1.3, 1.7, 2.1)]
    for u in (door[0] - 0.14, door[1] + 0.14): rail(s, [(u, 0.35, 0), (u, 0.35, 0.11), (u, 1.75, 0.11), (u, 1.75, 0)]); [s.lathe((u, y, 0), (0, 0, 1), [(0, 0.04), (0.02, 0.04), (0.024, 0.028)], "iron", 14) for y in (0.35, 1.05, 1.75)]; s.tube([(u, 1.05, 0), (u, 1.05, 0.11)], 0.012, "hazard", 8)
    s.box(-0.5, 0.3, 2.24, 2.32, 0, 0.12, "hull_d", 0.012); s.box(-0.45, 0.25, 2.232, 2.242, 0.02, 0.1, "glow_cold", 0); s.box(door[0], door[1], -0.13, -0.06, 0, 0.14, "steel", 0.012)
    s.at = frame((-2.9, 0, 0), (0, 0, 1), (-1, 0, 0)); win = (-4.28, -3.12, 1.07, 1.83); plating(s, Z0, Z1, -0.15, 2.2, (win,), ((1.15, 4.65, 1.22, 2.2),)); plating(s, Z0, Z1, 2.2, 2.45, (), (), 2.2, 0.6, ("hull_c",)); ring(s, *win, 0.08, -0.04, 0.06, "hull_d", 0.015); [s.bolt(u, y, 0.06, 0.012) for u in (-4.24, -3.95, -3.7, -3.45, -3.16) for y in (1.11, 1.79)]
    ring(s, -4.203, -3.197, 1.147, 1.753, 0.01, -0.3, 0.02, "iron", 0)   # a hair outside the cabin's own lining of the same opening
    # roof and belly
    s.at = facing((0, 2.9, 0), (0, 1, 0), (0, 0, -1)); plating(s, -2.45, 2.45, -Z1, -Z0, (), (), 1.7); s.at = facing((0, -0.5, 0), (0, -1, 0), (0, 0, 1)); plating(s, -2.55, 2.55, Z0, Z1, (), (), 2.0, 0.6); s.at = I
    # cut corners, in long strips
    for (x0, y0), (x1, y1) in ((BODY[3], BODY[4]), (BODY[0], BODY[1])):
        for q in (-1, 1):
            z = Z0
            while z < Z1 - 0.01:
                L = min(s.r.choice((0.9, 1.4, 1.9, 2.4)), Z1 - z); L = Z1 - z if Z1 - z - L < 0.5 else L; c = [(q * x0, y0, z), (q * x1, y1, z), (q * x1, y1, z + L), (q * x0, y0, z + L)]; sheet(s, c, out=(q * 9, y0 * 6 - 5, z)); slab(s, c, s.r.choice((0.012, 0.02)), s.r.choice(PAINTS), 0.01, 0.007, (q * 9, (y0 - 1.2) * 9, z + L / 2)); z += L
    # shoulders down to the cockpit, and the stern
    def loft(A, B, za, zb, t=0.016, n=1, mats=PAINTS):
        for i in range(10):
            j = (i + 1) % 10; a, b, c, d = V((*A[i], za)), V((*A[j], za)), V((*B[j], zb)), V((*B[i], zb)); k = 3 if i in (4, 9) else n
            for w in range(k): e, f = w / k, (w + 1) / k; q = [a.lerp(b, e), a.lerp(b, f), d.lerp(c, f), d.lerp(c, e)]; o = sum(q, V((0, 0, 0))) / 4; o = V((o.x * 5, (o.y - 1.2) * 5, o.z * 1.5)); sheet(s, q, out=o); slab(s, q, t, s.r.choice(mats), 0.01, 0.007, o)
    loft(BODY, NECK, Z0, -6.62, 0.016, 1, ("hull_a", "hull_a", "hull_e"))
    for i in range(10): j = (i + 1) % 10; a, b = V((*NECK[i], -6.62)), V((*NECK[j], -6.62)); c = V((0, 1.1, -6.62)); slab(s, [a, b, b.lerp(c, 0.045), a.lerp(c, 0.045)], 0.01, "hull_d", 0, 0.004, (0, 1, -99))
    TAIL = [(x * 0.9, 1.2 + (y - 1.2) * 0.88) for x, y in BODY]; loft(BODY, TAIL, Z1, 12.85); s.at = frame((0, 0, 12.85), (1, 0, 0), (0, 0, 1)); s.box(-2.6, 2.6, -0.28, 2.69, -0.1, -0.02, "hull_d", 0); plating(s, -2.28, 2.28, -0.26, 2.66, ((-1.35, 1.35, 0.1, 2.3),))
    # stern cargo hatch: shut for good, with ribs, hinges and a light bar
    s.plate(-1.33, 1.33, 0.12, 2.28, -0.06, -0.02, "hull_d", 0.06, 0.01); s.plate(-1.22, 1.22, 0.22, 2.18, -0.03, 0.02, "hull_b", 0.08, 0.012, (6, 4), 0.06, 0.014); [s.bar([(0.018, y - 0.05), (0.07, y - 0.035), (0.07, y + 0.035), (0.018, y + 0.05)], -1.12, 1.12, "hull_b", 0.008) for y in (0.6, 1.2, 1.8)]; s.box(-1.16, 1.16, 0.25, 0.36, 0.02, 0.026, "hazard", 0.002); [s.box(x - 0.09, x + 0.09, 2.16, 2.3, -0.02, 0.1, "iron", 0.02) for x in (-0.9, 0, 0.9)]; [s.box(*sorted((q * 1.5, q * 1.75)), 1.9, 2.05, 0.02, 0.12, "hull_d", 0.02) for q in (-1, 1)]; [s.box(*sorted((q * 1.53, q * 1.72)), 1.93, 2.02, 0.118, 0.123, "glow_red", 0) for q in (-1, 1)]; s.at = I
    # nose: a faceted tub under the glass
    R = [V((1.8, 0.585, -6.6)), V((1.8, 0.585, -8.53)), V((1.0, 0.585, -9.94))]; M = [V((1.88, 0.02, -6.62)), V((1.83, 0.02, -8.6)), V((0.92, 0.02, -10.0))]; B = [V((1.5, -0.42, -6.62)), V((1.3, -0.46, -8.3)), V((0.5, -0.42, -9.45))]
    def full(L): return L + [V((-p.x, p.y, p.z)) for p in L[::-1]]
    for U, W in ((full(R), full(M)), (full(M), full(B))):
        for i in range(5):
            n = 2 if i in (0, 4) else 1
            for k in range(n): q = [U[i].lerp(U[i + 1], k / n), U[i].lerp(U[i + 1], (k + 1) / n), W[i].lerp(W[i + 1], (k + 1) / n), W[i].lerp(W[i + 1], k / n)]; o = sum(q, V((0, 0, 0))) / 4; o = o + (o - V((0, 0.3, -7.8))) * 5; sheet(s, q, out=o); slab(s, q, 0.018, s.r.choice(("hull_a", "hull_a", "hull_e")), 0.01, 0.008, o)
    f = full(B); [(sheet(s, q, out=(0, -9, -8)), slab(s, q, 0.014, "hull_b", 0.01, 0.007, (0, -9, -8))) for q in ([f[0], f[1], f[4], f[5]], [f[1], f[2], f[3], f[4]])]
    e = full(R)   # sill under the glass
    for i in range(5): s.tube([e[i] - V((0, 0.015, 0)), e[i + 1] - V((0, 0.015, 0))], 0.04, "hull_d", 8, 0)   # its top stays under the ledge the client builds at 0.62
    for q in (-1, 1):   # nose lights and sensors
        p = V((q * 1.4, 0.2, -9.38)); w = V((q * 0.87, 0, -0.5)).normalized(); s.at = facing(p, w); s.plate(-0.24, 0.24, -0.12, 0.12, -0.04, 0.05, "hull_d", 0.04, 0.012); [(s.lathe((x, 0, 0.05), (0, 0, 1), [(0, 0.085), (0.04, 0.09), (0.05, 0.08), (0.03, 0.07)], "steel", 24), s.lathe((x, 0, 0.05), (0, 0, 1), [(0, 0.07), (0.032, 0.07)], "glow_cold", 20)) for x in (-0.11, 0.11)]; s.at = I
    s.at = frame((0, 0.3, -10.0), (-1, 0, 0), (0, 0, -1)); s.plate(-0.5, 0.5, -0.17, 0.17, -0.05, 0.02, "hull_d", 0.05, 0.01, (4, 2), 0.035); s.lathe((-0.28, 0, 0.02), (0, 0, 1), [(0, 0.1), (0.05, 0.1), (0.06, 0.085), (0.06, 0.07), (0.03, 0.06)], "iron", 28); s.lathe((-0.28, 0, 0.02), (0, 0, 1), [(0, 0.06), (0.035, 0.05)], "visor", 20); s.louvres(0.0, 0.42, -0.1, 0.1, 0.02, "iron", 0.03, 0.02); s.at = I; s.tube([(0.3, 0.3, -9.95), (0.3, 0.3, -10.8)], 0.014, "steel", 10); s.lathe((0.3, 0.3, -10.75), (0, 0, -1), [(0, 0.02), (0.05, 0.02), (0.1, 0.008)], "iron", 10)
    # roof gear: radiators, dish, masts, hatch, handrails
    for q in (-1, 1):
        a, b = sorted((q * 0.7, q * 2.2)); s.box(a, b, 2.9, 2.97, 4.2, 10.6, "hull_d", 0.02); ring_at = s.at; s.at = facing((0, 2.96, 0), (0, 1, 0), (0, 0, -1)); ring(s, a, b, -10.6, -4.2, 0.07, 0, 0.12, "hull_b", 0.015); [s.box(a + 0.07, b - 0.07, -5.82 - k * 1.6, -5.76 - k * 1.6, 0, 0.12, "hull_b", 0.01) for k in range(3)]; s.at = ring_at
        for k in range(88): z = 4.3 + k * 0.0705; s.box(a + 0.07, b - 0.07, 2.97, 3.06, z, z + 0.008, "iron", 0)
    s.at = facing((0, 2.92, 0), (0, 1, 0), (0, 0, -1))
    for k in range(13): z = -2.6 - k * 0.62; s.tube([(-0.28, z, -0.01), (-0.28, z, 0.07), (0.28, z, 0.07), (0.28, z, -0.01)], 0.013, "hazard", 10, 0.03)   # ladder rungs along the spine
    s.at = I; s.lathe((0.0, 2.9, -3.4), (0, 1, 0), [(0, 0.48), (0.03, 0.48), (0.05, 0.42), (0.09, 0.4), (0.12, 0.34), (0.13, 0.05)], "hull_b", 36); s.tube([(math.cos(t * math.tau / 24) * 0.2, 3.1, -3.4 + math.sin(t * math.tau / 24) * 0.2) for t in range(25)], 0.016, "hazard", 10, 0); s.lathe((0, 3.0, -3.4), (0, 1, 0), [(0, 0.04), (0.12, 0.04)], "steel", 12); [s.cyl((math.cos(t) * 0.2, 3.1, -3.4 + math.sin(t) * 0.2), (0, 3.1, -3.4), 0.01, "hazard", 8) for t in (0, 2.1, 4.2)]
    s.box(1.0, 1.8, 2.9, 3.08, 1.6, 2.4, "hull_d", 0.04); s.lathe((1.4, 3.08, 2.0), (0, 1, 0), [(0, 0.12), (0.05, 0.12), (0.06, 0.06), (0.3, 0.05)], "steel", 20); s.lathe((1.4, 3.42, 2.0), (0.25, 0.75, -0.6), [(-0.02, 0.05), (0.0, 0.2), (0.06, 0.42), (0.14, 0.6), (0.15, 0.6), (0.075, 0.42), (0.02, 0.2), (0.015, 0.02)], "hull_a", 44); d = V((0.25, 0.75, -0.6)).normalized(); c = V((1.4, 3.42, 2.0)); s.cyl(c, c + d * 0.42, 0.012, "steel", 8); s.lathe(c + d * 0.4, d, [(0, 0.02), (0.02, 0.045), (0.07, 0.045), (0.09, 0.02)], "iron", 14)
    for x, z, h in ((-1.3, 1.6, 2.1), (-1.05, 2.0, 1.2), (-1.6, 1.9, 0.8)): s.lathe((x, 2.9, z), (0, 1, 0), [(0, 0.09), (0.03, 0.09), (0.05, 0.05), (0.12, 0.035), (0.14, 0.02), (h * 0.6, 0.016), (h * 0.6 + 0.02, 0.01), (h, 0.006)], "steel", 12)
    for k in range(3): s.box(-1.5, -1.12, 4.3 + k * 0.14, 4.31 + k * 0.14, 1.597, 1.603, "steel", 0)
    s.box(-2.0, -0.9, 2.9, 3.14, -0.9, 0.7, "hull_b", 0.05); s.at = facing((-1.45, 3.14, -0.1), (0, 1, 0), (0, 0, -1)); s.louvres(-0.45, 0.45, -0.65, 0.65, 0, "hull_d", 0.07, 0.04, 0.03); s.at = I; s.box(0.7, 2.1, 2.9, 3.05, -1.2, 0.6, "hull_a", 0.04); s.tube([(1.0, 3.04, -1.0), (1.0, 3.2, -1.0), (1.0, 3.2, 0.4), (1.0, 3.04, 0.4)], 0.05, "copper", 16, 0.12); s.tube([(1.3, 3.04, -1.0), (1.3, 3.16, -1.0), (1.3, 3.16, 0.4), (1.3, 3.04, 0.4)], 0.035, "pipe", 14, 0.1)
    for q in (-1, 1): s.tube([(q * 2.35, 2.9, -5.6), (q * 2.35, 3.0, -5.6), (q * 2.35, 3.0, 3.6), (q * 2.35, 2.9, 3.6)], 0.017, "hazard", 10, 0.05); [s.tube([(q * 2.35, 2.9, -5.0 + k), (q * 2.35, 3.0, -5.0 + k)], 0.012, "hazard", 8) for k in range(9)]
    d = 1 / math.sqrt(2)
    for q in (-1, 1):
        for z in (-5.3, 11.7): thruster(s, (q * 2.72, 2.72, z), (q * d, d, 0)); thruster(s, (q * 2.78, -0.36, z), (q * d, -d, 0))
        # service runs along the waterline
        s.tube([(q * 2.93, 0.12, 1.3 if q > 0 else -5.6), (q * 2.96, 0.12, 1.3 if q > 0 else -5.6), (q * 2.96, 0.12, 6.3), (q * 2.96, 0.95, 6.3)], 0.035, "pipe", 12, 0.1); s.tube([(q * 2.93, 0.03, 1.5 if q > 0 else -5.4), (q * 2.95, 0.03, 1.5 if q > 0 else -5.4), (q * 2.95, 0.03, 10.8), (q * 2.95, 0.7, 10.8)], 0.022, "copper", 12, 0.1); [s.box(*sorted((q * 2.9, q * 3.0)), 0.0, 0.17, z - 0.03, z + 0.03, "iron", 0.008) for z in [1.9 + k * 1.05 for k in range(5)]]
    # belly: keel beams and gear bays
    for x in (-1.2, 1.2): s.box(x - 0.12, x + 0.12, -0.62, -0.5, -5.6, 12.0, "hull_d", 0.03)
    for x, z in ((-2.2, 9.5), (2.2, 9.5)): s.box(x - 0.4, x + 0.4, -0.56, -0.5, z - 0.5, z + 0.5, "hull_d", 0.02)
    # pods
    for q in (-1, 1):
        C = V((q * 4.5, 1.1, 0)); N = 14; prof = [(4.1, 0.78), (4.75, 0.98), (6.0, 1.0), (7.5, 1.0), (9.3, 1.0), (10.8, 1.0), (12.0, 0.97), (12.9, 0.84)]; P = lambda z, r, i: C + V((math.cos(math.tau * (i + 0.5) / N) * r, math.sin(math.tau * (i + 0.5) / N) * r, z))
        s.lathe(C + V((0, 0, 4.05)), (0, 0, 1), [(0, 0.74), (0.65, 0.94), (1.95, 0.96), (7.95, 0.93), (8.85, 0.8)], "hull_d", N * 2)
        for (z0, r0), (z1, r1) in zip(prof, prof[1:]):
            i = 0
            while i < N:
                k = 1 if s.r.random() < 0.65 or i == N - 1 else 2
                for w in range(k): a = i + w; c = [P(z0, r0, a), P(z0, r0, a + 1), P(z1, r1, a + 1), P(z1, r1, a)]; m = sum(c, V((0, 0, 0))) / 4; slab(s, c, s.r.choice((0.01, 0.018)), "hull_c" if z0 == 10.8 else s.r.choice(PAINTS), 0.011, 0.006, m + (m - C - V((0, 0, m.z))))
                i += k
        for z, r in ((4.75, 1.0), (7.5, 1.025), (10.8, 1.025)): s.lathe(C + V((0, 0, z - 0.05)), (0, 0, 1), [(0, r - 0.03), (0.01, r + 0.02), (0.09, r + 0.02), (0.1, r - 0.03)], "hull_b", 56)
        # front: a guarded intake for reaction mass
        s.lathe(C + V((0, 0, 4.12)), (0, 0, -1), [(0, 0.8), (0.1, 0.8), (0.2, 0.74), (0.22, 0.68), (0.18, 0.62), (0.0, 0.58), (-0.25, 0.5)], "steel", 48); s.lathe(C + V((0, 0, 4.3)), (0, 0, -1), [(0, 0.56), (0.001, 0.56)], "void", 32); s.lathe(C + V((0, 0, 4.25)), (0, 0, -1), [(0, 0.24), (0.1, 0.24), (0.3, 0.16), (0.42, 0.04)], "hull_c", 32)
        for k in range(16): t = math.tau * k / 16; a = C + V((math.cos(t) * 0.22, math.sin(t) * 0.22, 4.12)); b = C + V((math.cos(t + 0.25) * 0.62, math.sin(t + 0.25) * 0.62, 4.06)); s.cyl(a, b, 0.016, "iron", 8)
        # bell
        s.lathe(C + V((0, 0, 12.85)), (0, 0, 1), [(0, 0.78), (0.1, 0.8), (0.12, 0.7), (0.3, 0.68), (0.7, 0.82), (1.05, 0.96), (1.08, 0.95), (1.06, 0.92), (0.7, 0.77), (0.3, 0.55), (0.1, 0.3)], "nozzle", 56); s.lathe(C + V((0, 0, 12.97)), (0, 0, 1), [(0, 0.3), (0.02, 0.29)], "glow_water", 28); [s.lathe(C + V((0, 0, 13.2 + k * 0.16)), (0, 0, 1), [(0, 0.7 + k * 0.065), (0.005, 0.745 + k * 0.065), (0.03, 0.75 + k * 0.065), (0.035, 0.72 + k * 0.065)], "iron", 56) for k in range(4)]
        for k in range(10): t = math.tau * k / 10; e = V((math.cos(t), math.sin(t), 0)); s.tube([C + e * 0.82 + V((0, 0, 12.7)), C + e * 0.86 + V((0, 0, 13.1)), C + e * 0.84 + V((0, 0, 13.4))], 0.018, "copper" if k % 2 else "steel", 8, 0.1)
        # outboard blister with the yard's mark, lamp, top fins
        s.at = frame((q * 5.5, 1.1, 0), (0, 0, -q), (q, 0, 0)); u = -q * 8.7; s.prism(rrect(u - 0.75, u + 0.75, -0.6, 0.6, 0.15), -0.2, 0.03, "hull_a", 0.03); [s.bolt(u + a, b, 0.03, 0.013) for a in (-0.65, 0.65) for b in (-0.5, 0.5)]; u = -q * 5.2; s.prism(rrect(u - 0.25, u + 0.25, -0.14, 0.14, 0.05), -0.12, 0.04, "hull_d", 0.02); s.at = I
        for k in range(4): z = 5.5 + k * 1.7; s.box(q * 4.5 - 0.5, q * 4.5 + 0.5, 2.06, 2.2, z, z + 0.8, "hull_d", 0.02); [s.box(q * 4.5 - 0.46 + j * 0.0767, q * 4.5 - 0.45 + j * 0.0767, 2.18, 2.27, z + 0.04, z + 0.76, "iron", 0) for j in range(13)]
        # pylon
        a, b = sorted((q * 2.85, q * 3.62)); s.box(a, b, 0.78, 1.42, 6.6, 10.4, "hull_d", 0.02)
        for k in range(4):
            z0, z1 = 6.55 + k * 0.95, 7.5 + k * 0.95
            for y, o in ((1.46, 99), (0.74, -99)): slab(s, [(a, y, z0), (b, y, z0), (b, y, z1), (a, y, z1)], 0.02, s.r.choice(PAINTS), 0.01, 0.007, (0, o, 8))
        for z, o in ((6.55, -99), (10.45, 99)): slab(s, [(a, 0.74, z), (b, 0.74, z), (b, 1.46, z), (a, 1.46, z)], 0.02, "hull_c", 0.01, 0.01, (0, 1.1, o))
        for k, (y, m) in enumerate(((1.56, "copper"), (1.56, "pipe"), (1.55, "steel"))): z = 7.3 + k * 0.22; s.tube([(q * 2.85, y, z), (q * 3.7, y, z)], 0.045 - k * 0.008, m, 14)
    return s

def gear(name="gear", legs=((0, -7.4), (-2.2, 9.5), (2.2, 9.5)), seed=111):
    """Landing legs, one at each (x, z); the game shows them only when they are down."""
    s = Set(name, seed)
    for x, z in legs:
        top = -0.42 if z < 0 else -0.5; s.lathe((x, top, z), (0, -1, 0), [(0, 0.16), (0.12, 0.16), (0.14, 0.115), (0.42, 0.115), (0.44, 0.13), (0.48, 0.13), (0.49, 0.07), (0.76, 0.07)], "hull_b", 24); s.lathe((x, -1.0, z), (0, -1, 0), [(0, 0.072), (0.2, 0.072)], "steel", 24)
        s.lathe((x, -1.15, z), (0, -1, 0), [(0, 0.1), (0.06, 0.13), (0.08, 0.13)], "iron", 20); s.box(x - 0.3, x + 0.3, -1.27, -1.2, z - 0.4, z + 0.4, "hull_d", 0.03); s.box(x - 0.31, x + 0.31, -1.3, -1.26, z - 0.41, z + 0.41, "rubber", 0.01)
        for q in (-1, 1): s.tube([(x + q * 0.26, top, z + 0.3), (x + q * 0.1, -0.85, z + 0.05)], 0.028, "steel", 12); s.box(x + q * 0.2 - 0.02, x + q * 0.2 + 0.02, -1.22, -1.14, z - 0.35, z + 0.35, "hull_b", 0.01)
        s.tube([(x + 0.1, top, z - 0.1), (x + 0.18, -0.7, z - 0.16), (x + 0.1, -1.1, z - 0.1)], 0.014, "rubber", 8, 0.1); s.box(x - 0.17, x + 0.17, top - 0.1, top - 0.02, z - 0.2, z + 0.2, "hull_d", 0.02)
    return s
ALL = {"hull": hull, "gear": gear}
