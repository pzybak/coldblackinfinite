"""Modelling kit for the game's Blender scripts. Coordinates are the game's: X right, Y up, -Z forward, metres.
Every vertex carries a colour the surface shader reads: red = exposed edge (paint wears off), green = openness (dirt gathers where it is low), blue = a number per part (varies tone and texture offset)."""
import bpy, bmesh, math, random, os, collections
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.geometry import tessellate_polygon

SOFT = {'vine', 'fern', 'moss', 'bark', 'leaf_pale', 'leaf', 'leaf_dark', 'broad', 'petal'}   # leaves a player may brush through
SMOOTH = math.cos(math.radians(38))

def frame(origin, u, w):
    """A working frame on a wall: x along u, y up, z out along w. u x up must equal w."""
    u, w = V(u).normalized(), V(w).normalized(); up = w.cross(u); m = Matrix((u, up, w)).transposed().to_4x4(); m.translation = V(origin); return m
def facing(origin, w, up=(0, 1, 0)):
    """A frame whose z points along w."""
    w = V(w).normalized(); u = V(up).cross(w).normalized(); return frame(origin, u, w)

class Set:
    def __init__(s, name, seed=1):
        s.name, s.r, s.at, s.nodes, s.ghost = name, random.Random(seed), Matrix.Identity(4), {}, []; s.node("body")
    def node(s, n, origin=(0, 0, 0)): s.cur = s.nodes.setdefault(n, dict(o=V(origin), v=[], f=[], n=[], uv=[], wear=[], mat=[], rnd=[], part=[])); return s
    # ------------------------------------------------------------------ turning a shape into stored faces
    def add(s, bm, mat, bevel=0.0, seg=1, wear=1.0, rnd=None, uvscale=1.0):
        bm.normal_update(); soft = set()
        if bevel > 0:
            e = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 0.5]
            if e: soft = set(bmesh.ops.bevel(bm, geom=e, offset=bevel, segments=seg, profile=0.5, affect='EDGES', clamp_overlap=True)["faces"]); bm.normal_update()
        c, base = s.cur, len(s.cur["v"]); rnd = s.r.random() if rnd is None else rnd; uvl = bm.loops.layers.uv.active; ou, ov = s.r.random() * 3, s.r.random() * 3; m = s.at; rot = m.to_3x3(); bm.verts.index_update()
        for v in bm.verts: c["v"].append(m @ v.co)
        for f in bm.faces:
            if f.calc_area() < 1e-10: continue
            n, a = f.normal, [abs(x) for x in f.normal]; ax = a.index(max(a)); c["f"].append([base + v.index for v in f.verts]); c["part"].append(base); c["mat"].append(mat); c["rnd"].append(rnd)
            for l in f.loops:
                p = l.vert.co; near = [g for g in l.vert.link_faces if g not in soft] if f in soft and seg == 1 else [g for g in l.vert.link_faces if g.normal.dot(n) > SMOOTH and (seg > 1 or g not in soft)]
                k = V((0, 0, 0))
                for g in near or [f]: k += g.normal * (g.calc_area() if f not in soft or seg > 1 else 1)
                c["n"].append((rot @ (k if k.length > 1e-9 else n)).normalized()); t = l[uvl].uv if uvl else (p.z, p.y) if ax == 0 else (p.x, p.z) if ax == 1 else (p.x, p.y); c["uv"].append(((t[0] + ou) * uvscale, (t[1] + ov) * uvscale)); c["wear"].append(wear if f in soft else 0.0)
        bm.free(); return s
    # ------------------------------------------------------------------ shapes
    def box(s, x0, x1, y0, y1, z0, z1, mat, bevel=0.004, **k):
        bm = bmesh.new(); q = [bm.verts.new((x, y, z)) for z in sorted((z0, z1)) for y in sorted((y0, y1)) for x in sorted((x0, x1))]
        for f in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)): bm.faces.new([q[i] for i in f])
        return s.add(bm, mat, min(bevel, 0.45 * min(abs(x1 - x0), abs(y1 - y0), abs(z1 - z0))), **k)
    def prism(s, poly, z0, z1, mat, bevel=0.004, **k):
        """An outline in x,y (anticlockwise) pulled from z0 to z1."""
        bm = bmesh.new(); a = [bm.verts.new((x, y, z0)) for x, y in poly]; b = [bm.verts.new((x, y, z1)) for x, y in poly]; n = len(poly); bm.faces.new(a[::-1]); bm.faces.new(b)
        for i in range(n): j = (i + 1) % n; bm.faces.new((a[i], a[j], b[j], b[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return s.add(bm, mat, bevel, **k)
    def bar(s, prof, x0, x1, mat, bevel=0.003, **k):
        """A profile in (z, y) run along x."""
        bm = bmesh.new(); a = [bm.verts.new((x0, y, z)) for z, y in prof]; b = [bm.verts.new((x1, y, z)) for z, y in prof]; n = len(prof); bm.faces.new(a); bm.faces.new(b[::-1])
        for i in range(n): j = (i + 1) % n; bm.faces.new((a[j], a[i], b[i], b[j]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return s.add(bm, mat, bevel, **k)
    def lathe(s, p0, axis, prof, mat, n=20, wear=1.0, **k):
        """Rings of (distance along the axis, radius)."""
        bm = bmesh.new(); uvl = bm.loops.layers.uv.new(); ax = V(axis).normalized(); x = ax.cross(V((0, 1, 0)) if abs(ax.y) < 0.9 else V((1, 0, 0))).normalized(); y = ax.cross(x); p0 = V(p0); rings = []; run = [0]
        for i in range(1, len(prof)): run.append(run[-1] + math.dist(prof[i], prof[i - 1]))
        R = max(r for _, r in prof)
        for h, r in prof: rings.append([bm.verts.new(p0 + ax * h + (x * math.cos(math.tau * i / n) + y * math.sin(math.tau * i / n)) * max(r, 1e-5)) for i in range(n)])
        for j in range(len(prof) - 1):
            for i in range(n):
                q = (i + 1) % n; f = bm.faces.new((rings[j][i], rings[j][q], rings[j + 1][q], rings[j + 1][i])); uv = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
                for l, (a, b) in zip(f.loops, uv): l[uvl].uv = (a / n * math.tau * R, run[b])
        for ring, flip in ((rings[0], True), (rings[-1], False)):
            f = bm.faces.new(ring[::-1] if flip else ring)
            for l in f.loops: l[uvl].uv = ((l.vert.co - p0).dot(x), (l.vert.co - p0).dot(y))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return s.add(bm, mat, **k)
    def cyl(s, a, b, r, mat, n=20, ch=0.002, r2=None, **k):
        a, b = V(a), V(b); L = (b - a).length; r2 = r if r2 is None else r2; ch = min(ch, L * 0.4, r * 0.5, r2 * 0.5); return s.lathe(a, b - a, [(0, r - ch), (ch, r), (L - ch, r2), (L, r2 - ch)], mat, n, **k)
    def tube(s, pts, r, mat, n=10, fillet=0.05, arc=5, **k):
        """A pipe or cable through points, with bent corners."""
        pts = [V(p) for p in pts]; path = [pts[0]]
        for i in range(1, len(pts) - 1):
            a, b, c = pts[i - 1], pts[i], pts[i + 1]; d0, d1 = (a - b), (c - b); f = min(fillet, d0.length * 0.49, d1.length * 0.49); p, q = b + d0.normalized() * f, b + d1.normalized() * f
            if fillet <= 0 or d0.normalized().dot(d1.normalized()) < -0.999: path.append(b); continue
            for t in range(arc + 1): t /= arc; path.append(p * (1 - t) ** 2 + b * 2 * t * (1 - t) + q * t ** 2)
        path.append(pts[-1]); bm = bmesh.new(); uvl = bm.loops.layers.uv.new(); t0 = (path[1] - path[0]).normalized(); x = t0.cross(V((0, 1, 0)) if abs(t0.y) < 0.9 else V((1, 0, 0))).normalized(); rings, run = [], [0]
        for i, p in enumerate(path):
            t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized(); x = (x - t * x.dot(t)).normalized(); y = t.cross(x); rings.append([bm.verts.new(p + (x * math.cos(math.tau * j / n) + y * math.sin(math.tau * j / n)) * r) for j in range(n)])
            if i: run.append(run[-1] + (p - path[i - 1]).length)
        for i in range(len(path) - 1):
            for j in range(n):
                q = (j + 1) % n; f = bm.faces.new((rings[i][j], rings[i][q], rings[i + 1][q], rings[i + 1][j]))
                for l, (a, b) in zip(f.loops, ((j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1))): l[uvl].uv = (a / n * math.tau * r, run[b])
        bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return s.add(bm, mat, **k)
    def soft(s, x0, x1, y0, y1, z0, z1, mat, r=0.04, puff=0.015, res=8, crease=0.0, **k):
        """A padded, rounded block: cushions, grips, bolsters."""
        bm = bmesh.new(); h = V(((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2)); c = V(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)); r = min(r, *h); seen = {}; seed = s.r.random() * 50
        def vert(p):
            q = tuple(round(v, 5) for v in p)
            if q in seen: return seen[q]
            e = V(p); co = V((e.x * h.x, e.y * h.y, e.z * h.z)); inner = V([max(-h[i] + r, min(h[i] - r, co[i])) for i in range(3)]); d = co - inner; n = d.normalized() if d.length > 1e-6 else V((0, 0, 0)); co = inner + n * r if d.length > 1e-6 else co
            for i in range(3):
                if abs(e[i]) > 0.999: j, l = (i + 1) % 3, (i + 2) % 3; co[i] += math.copysign(puff * (1 - e[j] ** 4) * (1 - e[l] ** 4) + crease * math.sin(e[j] * 9 + seed) * math.sin(e[l] * 7 + seed * 2) * (1 - e[j] ** 4) * (1 - e[l] ** 4), e[i])
            seen[q] = bm.verts.new(c + co); return seen[q]
        def warp(t): return math.copysign(1 - (1 - abs(t)) ** 1.6, t)
        g = [warp(i / res * 2 - 1) for i in range(res + 1)]
        for ax in range(3):
            for sd in (-1, 1):
                for i in range(res):
                    for j in range(res):
                        def P(a, b): p = [0, 0, 0]; p[ax] = sd; p[(ax + 1) % 3] = a; p[(ax + 2) % 3] = b; return vert(p)
                        q = [P(g[i], g[j]), P(g[i + 1], g[j]), P(g[i + 1], g[j + 1]), P(g[i], g[j + 1])]
                        if len(set(q)) == 4: bm.faces.new(q if sd > 0 else q[::-1])
        return s.add(bm, mat, **k)
    def quilt(s, x0, x1, y0, y1, depth, mat, nx=2, ny=3, res=8, base=0.006, crumple=0.0025, **k):
        """A padded wall panel stitched into cells, rising from z = 0."""
        bm = bmesh.new(); X, Y = nx * res, ny * res; sd = s.r.random() * 90; g = []
        for j in range(Y + 1):
            for i in range(X + 1):
                a, b = i / res, j / res; u, v = (a % 1) * 2 - 1, (b % 1) * 2 - 1; edge = i in (0, X) or j in (0, Y); pf = ((1 - abs(u) ** 3) * (1 - abs(v) ** 3)) ** 0.55 if abs(u) < 1 and abs(v) < 1 else 0; w = math.sin(a * 5.1 + sd) * math.sin(b * 4.3 + sd * 1.7) + 0.5 * math.sin(a * 11 + b * 7 + sd)
                g.append(bm.verts.new((x0 + (x1 - x0) * i / X, y0 + (y1 - y0) * j / Y, 0 if edge else base + (depth - base) * pf + crumple * w * pf)))
        for j in range(Y):
            for i in range(X): p = j * (X + 1) + i; bm.faces.new((g[p], g[p + 1], g[p + X + 2], g[p + X + 1]))
        return s.add(bm, mat, **k)
    # ------------------------------------------------------------------ hardware
    def bolt(s, x, y, z, r=0.0075, mat="steel", washer=True):
        """A hex head on a face that points along local z."""
        if washer: s.lathe((x, y, z), (0, 0, 1), [(0, r * 1.5), (0.0012, r * 1.5), (0.0018, r * 1.35)], mat, 12)
        return s.lathe((x, y, z + (0.0015 if washer else 0)), (0, 0, 1), [(0, r), (r * 0.62, r), (r * 0.85, r * 0.8)], mat, 6)
    def screw(s, x, y, z, r=0.004, mat="steel"): return s.lathe((x, y, z), (0, 0, 1), [(0, r), (r * 0.25, r * 0.95), (r * 0.5, r * 0.55)], mat, 8)
    def plate(s, x0, x1, y0, y1, z0, z1, mat, r=0.03, bevel=0.005, bolts=None, inset=0.03, bolt=0.0075, bmat="steel", **k):
        """A round-cornered panel with fixings near its edge."""
        s.prism(rrect(x0, x1, y0, y1, r, getattr(s, "round", 4)), z0, z1, mat, bevel, **k)
        if bolts:
            for i in range(bolts[0]):
                for j in range(bolts[1]):
                    if 0 < i < bolts[0] - 1 and 0 < j < bolts[1] - 1: continue
                    s.bolt(x0 + inset + (x1 - x0 - 2 * inset) * i / max(1, bolts[0] - 1), y0 + inset + (y1 - y0 - 2 * inset) * j / max(1, bolts[1] - 1), z1, bolt, bmat)
        return s
    def louvres(s, x0, x1, y0, y1, z, mat, pitch=0.022, depth=0.014, fr=0.012):
        s.box(x0, x1, y0, y1, z - 0.002, z + 0.001, "void", 0); ring(s, x0, x1, y0, y1, fr, z, z + depth + 0.003, mat, 0.003); n = int((y1 - y0 - 2 * fr) / pitch)
        for i in range(n): y = y0 + fr + (i + 0.5) * (y1 - y0 - 2 * fr) / n; s.bar([(z + 0.001, y + pitch * 0.45), (z + depth, y - pitch * 0.25), (z + depth, y - pitch * 0.42), (z + 0.001, y + pitch * 0.2)], x0 + fr, x1 - fr, mat, 0)
        return s
    def toggle(s, x, y, z, up=True):
        s.lathe((x, y, z), (0, 0, 1), [(0, 0.0065), (0.004, 0.0065), (0.005, 0.005)], "steel", 6); d = V((0, 0.5 if up else -0.5, 1)).normalized(); s.lathe((x, y, z + 0.003), d, [(0, 0.0018), (0.013, 0.0024), (0.016, 0.0032), (0.019, 0.0026)], "steel", 8)
    def guard(s, x, y, z, mat="red"): s.box(x - 0.011, x + 0.011, y - 0.02, y + 0.02, z, z + 0.003, "iron", 0.001); s.bar([(z + 0.003, y + 0.018), (z + 0.026, y + 0.004), (z + 0.026, y - 0.004), (z + 0.018, y - 0.018), (z + 0.003, y - 0.018)], x - 0.0095, x + 0.0095, mat, 0.002)
    def knob(s, x, y, z, r=0.012, mat="plastic"):
        s.lathe((x, y, z), (0, 0, 1), [(0, r * 1.25), (0.002, r * 1.25), (0.0025, r), (r * 1.1, r * 0.88), (r * 1.25, r * 0.7)], mat, 18); a = s.r.uniform(-2, 2); s.cyl((x, y, z + r * 1.2), (x + math.sin(a) * r * 0.75, y + math.cos(a) * r * 0.75, z + r * 1.2), 0.0012, "white", 5, 0)
    def button(s, x, y, z, mat="plastic", w=0.014, h=0.011): s.box(x - w / 2 - 0.002, x + w / 2 + 0.002, y - h / 2 - 0.002, y + h / 2 + 0.002, z, z + 0.002, "iron", 0); s.box(x - w / 2, x + w / 2, y - h / 2, y + h / 2, z, z + 0.006, mat, 0.0015)
    def gauge(s, x, y, z, r=0.03):
        s.lathe((x, y, z), (0, 0, 1), [(0, r * 1.18), (0.01, r * 1.18), (0.013, r * 1.08), (0.013, r), (0.006, r)], "iron", 28); s.lathe((x, y, z), (0, 0, 1), [(0, r), (0.0062, r)], "glow_dial", 24); a = s.r.uniform(-2, 1.2); s.cyl((x, y, z + 0.008), (x + math.sin(a) * r * 0.8, y + math.cos(a) * r * 0.8, z + 0.008), 0.0012, "red", 5, 0)
    def clamp(s, p, along, r, up=(0, 1, 0)):
        """A saddle holding a pipe at p."""
        a = V(along).normalized(); p = V(p); s.lathe(p - a * 0.011, a, [(0, r + 0.001), (0.001, r + 0.006), (0.021, r + 0.006), (0.022, r + 0.001)], "iron", 14)
    # ------------------------------------------------------------------ output
    def settle(s, gap=0.0003, same=0.00025):
        """Lifts apart faces of different parts that lie in one plane, face the same way and overlap: left there, which one is drawn changes with the view. The part added later goes on top, a third of a millimetre up. art/coplanar.py finds any that are left."""
        K = 5 if getattr(s, "limit", 0.35) < 3 else 0.5; gap = gap if K == 5 else 0.002; near = 0.87 / K + 0.01   # cells of 20 cm to find neighbours by; 2 m for an outer hull, whose faces run to hundreds of metres, and a wider gap, as it is seen from far off
        for c in s.nodes.values():
            part = c["part"] if len(c["part"]) == len(c["f"]) else c["rnd"]   # a model put together from others' faces: each part's own random number tells them apart
            cells = collections.defaultdict(list); info = []; rank = {}
            for i, (f, p) in enumerate(zip(c["f"], part)):
                p = rank.setdefault(p, len(rank))
                q = [c["v"][k] for k in f]; n = sum((q[k].cross(q[(k + 1) % len(q)]) for k in range(len(q))), V((0, 0, 0))); info.append(None)
                if n.length < 8e-6: continue
                n.normalize(); u = n.orthogonal().normalized(); v = n.cross(u); lo = [min(a[k] for a in q) for k in range(3)]; hi = [max(a[k] for a in q) for k in range(3)]; info[-1] = (p, n, n.dot(q[0]))
                for x in range(math.floor(lo[0] * K), math.floor(hi[0] * K) + 1):
                    for y in range(math.floor(lo[1] * K), math.floor(hi[1] * K) + 1):
                        for z in range(math.floor(lo[2] * K), math.floor(hi[2] * K) + 1):
                            if abs((n.x * (x + 0.5) + n.y * (y + 0.5) + n.z * (z + 0.5)) / K - info[-1][2]) <= near: cells[tuple(round(a * 20) for a in n), x, y, z].append(i)
            def over(i, j):   # the area two faces in one plane share, as triangles
                n = info[i][1]; u = n.orthogonal().normalized(); v = n.cross(u); T = []
                for k in (i, j): q = [c["v"][a] for a in c["f"][k]]; P = [V((a.dot(u), a.dot(v))) for a in q]; T.append([[P[a] for a in t] for t in (tessellate_polygon([[V((a.x, a.y, 0)) for a in P]]) if len(P) > 3 else [(0, 1, 2)])])
                return any(lap(a, b) > 4e-6 for a in T[0] for b in T[1])
            pairs = set()
            for ids in cells.values():
                ids.sort(key=lambda i: info[i][2])
                for x, i in enumerate(ids):
                    for j in ids[x + 1:]:
                        if info[j][2] - info[i][2] > 0.002: break
                        a, b = (i, j) if info[i][0] < info[j][0] else (j, i)
                        if info[i][0] == info[j][0] or (a, b) in pairs or info[i][1].dot(info[j][1]) < 0.99999 or max(abs(info[i][1].dot(c["v"][k]) - info[i][2]) for k in c["f"][j]) > same: continue
                        if over(i, j): pairs.add((a, b))
            group = lambda i: (info[i][0], tuple(round(a * 200) for a in info[i][1]), round(info[i][2] * 5000)); under = collections.defaultdict(set)   # a part's faces in one plane move together
            for a, b in pairs: under[group(b)].add(group(a))
            lift = {}
            def up(g): lift[g] = 0.0; lift[g] = max((up(h) if h not in lift else lift[h]) for h in under[g]) + gap if under.get(g) else 0.0; return lift[g]
            for g in sorted(under): lift.get(g) or up(g)
            moved = set()
            for i, t in enumerate(info):
                if t and (h := lift.get(group(i), 0)):
                    for k in c["f"][i]:
                        if (k, group(i)[1]) not in moved: moved.add((k, group(i)[1])); c["v"][k] = c["v"][k] + t[1] * h
    def carve(s):
        """Cuts away whatever lies inside the boxes in s.holes (x0, x1, y0, y1, z0, z1): an outer hull drawn round rooms of its own must not run through them, for while a ship goes down into a bay both are drawn."""
        for x0, x1, y0, y1, z0, z1 in getattr(s, "holes", ()):
            planes = ((0, x0, 1), (0, x1, -1), (1, y0, 1), (1, y1, -1), (2, z0, 1), (2, z1, -1))
            for c in s.nodes.values():
                out = dict(f=[], n=[], uv=[], wear=[], mat=[], rnd=[]); k = 0; V_ = c["v"]
                def keep(q, m, rn):
                    out["f"].append([a[0] for a in q]); out["mat"].append(m); out["rnd"].append(rn)
                    for a in q: out["n"].append(a[1]); out["uv"].append(a[2]); out["wear"].append(a[3])
                for f, m, rn in zip(c["f"], c["mat"], c["rnd"]):
                    q = [(v, c["n"][k + i], c["uv"][k + i], c["wear"][k + i]) for i, v in enumerate(f)]; k += len(f); ps = [V_[v] for v in f]
                    if any(max((p[a] - at) * d for p in ps) <= 1e-4 for a, at, d in planes): keep(q, m, rn); continue   # wholly to one side
                    for a, at, d in planes:   # what is outside each side in turn is kept, the rest goes on to the next
                        g = [(V_[t[0]][a] - at) * d for t in q]; ins, outs = [], []
                        for i in range(len(q)):
                            j = (i + 1) % len(q); A, B, ga, gb = q[i], q[j], g[i], g[j]
                            if ga >= -1e-5: ins.append(A)
                            if ga <= 1e-5: outs.append(A)
                            if ga * gb < 0 and min(abs(ga), abs(gb)) > 1e-5:
                                t = ga / (ga - gb); V_.append(V_[A[0]].lerp(V_[B[0]], t)); M = (len(V_) - 1, A[1].lerp(B[1], t).normalized(), tuple(x + (y - x) * t for x, y in zip(A[2], B[2])), A[3] + (B[3] - A[3]) * t); ins.append(M); outs.append(M)
                        if len(outs) >= 3 and min(g) < -1e-5: keep(outs, m, rn)
                        q = ins
                        if len(q) < 3: break
                c.update(out)
    def split(s, limit=0.35):
        """Cut long flat faces so corner dirt has vertices to live on."""
        for c in s.nodes.values():
            out = dict(f=[], n=[], uv=[], wear=[], mat=[], rnd=[]); k = 0
            for f, m, rn in zip(c["f"], c["mat"], c["rnd"]):
                L = range(k, k + len(f)); k += len(f); todo = [[(f[i - L.start], c["n"][i], c["uv"][i], c["wear"][i]) for i in L]]
                while todo:
                    q = todo.pop()
                    if len(q) == 4:
                        e = [(c["v"][q[i][0]] - c["v"][q[(i + 1) % 4][0]]).length for i in range(4)]; a = 0 if min(e[0], e[2]) > min(e[1], e[3]) else 1
                        if min(e[a], e[a + 2]) > limit:
                            if a: q = q[1:] + q[:1]
                            def mid(A, B): c["v"].append((c["v"][A[0]] + c["v"][B[0]]) / 2); return (len(c["v"]) - 1, (A[1] + B[1]).normalized(), ((A[2][0] + B[2][0]) / 2, (A[2][1] + B[2][1]) / 2), (A[3] + B[3]) / 2)
                            g, h = mid(q[0], q[1]), mid(q[2], q[3]); todo += [[q[0], g, h, q[3]], [g, q[1], q[2], h]]; continue
                    out["f"].append([x[0] for x in q]); out["mat"].append(m); out["rnd"].append(rn)
                    for x in q: out["n"].append(x[1]); out["uv"].append(x[2]); out["wear"].append(x[3])
            c.update(out)
    def check(s, solids, slack=0.13):
        """Names every place where the model stands well clear of anything solid, so a player could walk into it. The eye stays 0.28 m from solids."""
        bad = {}; inside = lambda p: any(b[0] - slack <= p.x <= b[3] + slack and b[1] - slack <= p.y <= b[4] + slack and b[2] - slack <= p.z <= b[5] + slack for b in solids); c = s.nodes["body"]
        for f, m in zip(c["f"], c["mat"]):
            p = sum((c["v"][i] for i in f), V((0, 0, 0))) / len(f)
            if m not in SOFT and 0.12 < p.y < 1.85 and not inside(p): bad.setdefault(tuple(round(v * 5) for v in p), []).append((p, m))
        while bad:
            todo, got = [next(iter(bad))], []
            while todo:
                k = todo.pop()
                if k in bad: got += bad.pop(k); todo += [(k[0] + i, k[1] + j, k[2] + l) for i in (-1, 0, 1) for j in (-1, 0, 1) for l in (-1, 0, 1)]
            lo, hi = [[g(p[i] for p, _ in got) for i in range(3)] for g in (min, max)]; print("  no collision: " + ", ".join(f"{'xyz'[i]} {lo[i]:.2f}..{hi[i]:.2f}" for i in range(3)) + "  " + " ".join(sorted({m for _, m in got})))
    def save(s, folder, rays=28):
        s.settle(); s.carve(); s.split(getattr(s, "limit", 0.35)); reach = getattr(s, "reach", 0.45); body = s.nodes["body"]; trees = {}
        for n, c in s.nodes.items():
            vs, fs = list(c["v"]), list(c["f"])
            if n == "body":
                for x0, x1, y0, y1, z0, z1 in s.ghost:
                    b = len(vs); vs += [V((x, y, z)) for z in (z0, z1) for y in (y0, y1) for x in (x0, x1)]; fs += [[b + i for i in q] for q in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5))]
            trees[n] = BVHTree.FromPolygons(vs, fs)
        rr = random.Random(5); dirs = []
        while len(dirs) < rays:
            d = V((rr.uniform(-1, 1), rr.uniform(-1, 1), rr.uniform(-1, 1)))
            if 0.1 < d.length < 1: dirs.append(d.normalized())
        bpy.ops.wm.read_factory_settings(use_empty=True); tris = 0; mats = {}
        for n, c in s.nodes.items():
            if not c["f"]: continue
            me = bpy.data.meshes.new(n); me.from_pydata([(v.x, -v.z, v.y) for v in (p - c["o"] for p in c["v"])], [], c["f"]); names = sorted(set(c["mat"]))
            for m in names: mats.setdefault(m, bpy.data.materials.get(m) or bpy.data.materials.new(m)); me.materials.append(mats[m])
            for p, m in zip(me.polygons, c["mat"]): p.material_index = names.index(m); p.use_smooth = True
            uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", [x for t in c["uv"] for x in t]); col = me.color_attributes.new(name="Color", type='FLOAT_COLOR', domain='CORNER'); cache = {}; tree = trees[n]; k = 0; buf = []
            for f, rn in zip(c["f"], c["rnd"]):
                for v in f:
                    nn = c["n"][k]; key = (v, round(nn.x, 1), round(nn.y, 1), round(nn.z, 1))
                    if key not in cache:
                        o = c["v"][v] + nn * 0.004; hit = tot = 0.0
                        for d in dirs:
                            w = d.dot(nn)
                            if w < 0: d, w = -d, -w
                            t = tree.ray_cast(o, d, reach)[3]; tot += w; hit += w * (1 - t / reach) if t is not None else 0
                        cache[key] = 1 - hit / tot if tot else 1
                    buf += [c["wear"][k], cache[key], rn, 1.0]; k += 1
            col.data.foreach_set("color", buf); me.color_attributes.active_color = col; me.normals_split_custom_set([(q.x, -q.z, q.y) for q in c["n"]]); ob = bpy.data.objects.new(n, me); ob.location = (c["o"].x, -c["o"].z, c["o"].y); bpy.context.scene.collection.objects.link(ob); me.calc_loop_triangles(); tris += len(me.loop_triangles)
        path = os.path.join(folder, s.name + ".glb"); bpy.ops.export_scene.gltf(filepath=path, export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_tangents=False, export_animations=False, export_yup=True)
        if os.environ.get("COUNT"): k = {}; [k.__setitem__(m, k.get(m, 0) + len(f) - 2) for c in s.nodes.values() for f, m in zip(c["f"], c["mat"])]; print("  triangles by material:", sorted(k.items(), key=lambda x: -x[1]))
        print(f"{s.name}: {tris} triangles, {len(mats)} materials, {os.path.getsize(path) // 1024} KB")

def lap(p, q):
    """The area two triangles in a plane share."""
    turn = lambda t: t if (t[1] - t[0]).cross(t[2] - t[0]) > 0 else t[::-1]; p, q = turn(p), turn(q)
    for i in range(3):
        a, e = q[i], q[(i + 1) % 3] - q[i]; r = []
        for j in range(len(p)):
            c, d = p[j], p[(j + 1) % len(p)]; sc, sd = e.cross(c - a), e.cross(d - a)
            if sc >= 0: r.append(c)
            if (sc > 0) != (sd > 0) and sc != sd: r.append(c + (d - c) * (sc / (sc - sd)))
        p = r
        if len(p) < 3: return 0.0
    return 0.5 * abs(sum(p[i].cross(p[(i + 1) % len(p)]) for i in range(len(p))))
def rrect(x0, x1, y0, y1, r, n=4):
    r = min(r, (x1 - x0) / 2 - 1e-4, (y1 - y0) / 2 - 1e-4)
    if r <= 0: return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    return [(cx + r * math.cos(a0 + math.pi / 2 * i / n), cy + r * math.sin(a0 + math.pi / 2 * i / n)) for cx, cy, a0 in ((x1 - r, y0 + r, -math.pi / 2), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, math.pi / 2), (x0 + r, y0 + r, math.pi)) for i in range(n + 1)]
def ring(s, x0, x1, y0, y1, w, z0, z1, mat, bevel=0.004, **k):
    """Four bars round an opening."""
    s.box(x0, x1, y0, y0 + w, z0, z1, mat, bevel, **k); s.box(x0, x1, y1 - w, y1, z0, z1, mat, bevel, **k); s.box(x0, x0 + w, y0 + w, y1 - w, z0, z1, mat, bevel, **k); s.box(x1 - w, x1, y0 + w, y1 - w, z0, z1, mat, bevel, **k)
