"""Finds surfaces that lie in the same plane, face the same way and overlap where they can be seen: they fight for the same depth and flicker as the eye moves. A ship's rooms, hull and consoles are put together as the client does.
Usage: blender -b --factory-startup -P art/coplanar.py -- [kestrel|merlin|pelican|model name...]; prints one line a place: where (in the ship's coordinates), how big, how far apart, the models and materials. Leave the arguments out for all three hulls."""
import bpy, sys, os, math
from collections import defaultdict
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
HERE = os.path.dirname(os.path.abspath(__file__)); MODELS = os.path.join(HERE, "../client/models")
SHIPS = {"kestrel": ["cabin", "corridor", "cockpit", "life", "airlock", "workshop", "engineering", "hold", "engconsole", "sensconsole", "hull"],
         "merlin": ["merlin_cabin", "merlin_hold", ("merlin_cockpit", (0, 0, 2.2)), ("merlin_sensconsole", (0, 0, 2.2)), "merlin_engineering", "merlin_engconsole", ("merlin_life", (-0.5, 0, 0)), ("merlin_airlock", (0.5, 0, 0)), "merlin_hull"],
         "pelican": ["pelican_quarters", "pelican_mess", "pelican_hold", ("pelican_cockpit", (0, 0, -2.5)), ("pelican_sensconsole", (0, 0, -2.5)), "pelican_engineering", "pelican_engconsole", ("pelican_life", (-1.2, 0, 0)), ("pelican_airlock", (1.2, 0, 0)), ("pelican_workshop", (1.2, 0, 0)), "pelican_hull"]}
NEAR = 0.00025   # closer than this counts as the same plane
def load(name, off):
    """The model's triangles in game axes: corners, normal, material."""
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=os.path.join(MODELS, name + ".glb")); back = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0))); out = []
    for o in bpy.data.objects:
        if o.type != "MESH": continue
        m = o.data; m.calc_loop_triangles(); w = [back @ (o.matrix_world @ v.co) + V(off) for v in m.vertices]
        for t in m.loop_triangles:
            a, b, c = (w[i] for i in t.vertices); n = (b - a).cross(c - a)
            if n.length > 1e-9: out.append((a, b, c, n.normalized(), (m.materials[t.material_index].name if m.materials else "?").split(".")[0], name))
    return out
def clip(p, q):
    """The part of convex polygon p inside convex polygon q, both counter-clockwise, in the plane."""
    for i in range(len(q)):
        a, b = q[i], q[(i + 1) % len(q)]; r = []; side = lambda s: (b[0] - a[0]) * (s[1] - a[1]) - (b[1] - a[1]) * (s[0] - a[0])
        for j in range(len(p)):
            c, d = p[j], p[(j + 1) % len(p)]; sc, sd = side(c), side(d)
            if sc >= 0: r.append(c)
            if (sc > 0) != (sd > 0) and sc != sd: t = sc / (sc - sd); r.append((c[0] + (d[0] - c[0]) * t, c[1] + (d[1] - c[1]) * t))
        p = r
        if len(p) < 3: return []
    return p
def area(p): return 0.5 * sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))
def check(label, parts):
    tris = [t for p in parts for t in (load(*p) if isinstance(p, tuple) else load(p, (0, 0, 0)))]
    tree = BVHTree.FromPolygons([c for t in tris for c in t[:3]], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(tris))]); dirs = [V((math.cos(a) * math.sin(e), math.sin(a) * math.sin(e), math.cos(e))) for e in (0.3, 0.8, 1.2) for a in [k * math.tau / 8 for k in range(8)]]
    def seen(p, n):   # open to the air: some ray gets away 12 cm without meeting anything, or meets a face from its front
        u = n.orthogonal().normalized(); v = n.cross(u); k = 0
        for d in dirs:
            r = u * d.x + v * d.y + n * d.z; h = tree.ray_cast(p + n * 0.0008, r)
            if h[0] is None or h[3] > 0.12 and h[1].dot(r) < 0: k += 1
        return k >= 5
    cells = defaultdict(list)
    for i, t in enumerate(tris):   # by facing and distance along it, then by 25 cm squares
        n = t[3]; key = tuple(round(x * 50) for x in n); lo = [min(c[k] for c in t[:3]) for k in range(3)]; hi = [max(c[k] for c in t[:3]) for k in range(3)]
        for x in range(math.floor(lo[0] * 4), math.floor(hi[0] * 4) + 1):
            for y in range(math.floor(lo[1] * 4), math.floor(hi[1] * 4) + 1):
                for z in range(math.floor(lo[2] * 4), math.floor(hi[2] * 4) + 1): cells[key, x, y, z].append(i)
    done, found = set(), defaultdict(lambda: [0.0, V((0, 0, 0)), 0.0])
    for ids in cells.values():
        ids.sort(key=lambda i: tris[i][3].dot(tris[i][0]))
        for x, i in enumerate(ids):
            a = tris[i]; n = a[3]; da = n.dot(a[0])
            for j in ids[x + 1:]:
                b = tris[j]
                if b[3].dot(b[0]) - da > 0.003: break
                if a[5] == b[5] and a[5].endswith("hull"): continue   # the backs of the hull's own plates, in the space between hull and rooms
                if (i, j) in done or n.dot(b[3]) < 0.99999 or max(abs(n.dot(c) - da) for c in b[:3]) > NEAR: continue
                done.add((i, j)); u = n.orthogonal().normalized(); v = n.cross(u); P = [[(c.dot(u), c.dot(v)) for c in t[:3]] for t in (a, b)]; o = clip(*P)
                if len(o) < 3 or (s := area(o)) < 4e-6: continue
                m = (sum(c[0] for c in o) / len(o), sum(c[1] for c in o) / len(o)); at = u * m[0] + v * m[1] + n * da
                if not seen(at, n): continue
                k = (tuple(sorted((a[5] + ":" + a[4], b[5] + ":" + b[4]))), tuple(round(c) for c in n), round(da * 200), tuple(round(c * 2) for c in at)); f = found[k]; f[0] += s; f[1] += at * s; f[2] = max(f[2], abs(n.dot(b[0]) - da))
    print(f"== {label}: {len(tris)} triangles, {len(found)} places")
    for (who, n, _, _), (s, at, gap) in sorted(found.items(), key=lambda x: -x[1][0]): at /= s; print(f"  ({at.x:6.2f} {at.y:5.2f} {at.z:6.2f}) faces {n}  {s * 1e4:7.1f} cm2  gap {gap * 1000:.2f} mm  {who[0]} / {who[1]}")
want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for w in want or SHIPS: check(w, SHIPS.get(w, [w]))
