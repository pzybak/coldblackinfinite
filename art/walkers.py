"""People walking a city's pavements: light bodies, drawn by the thousand by client/src/PeopleView.cs and walked by client/shaders/people.gdshader.
Built from the same distance fields as the station people (art/people.py) on a coarse grid, then decimated. They stand on y = 0 and look along -z, arms at their sides,
so the shader can swing the legs about the hips (y 0.93, x = +-0.09) and the arms about the shoulders (y 1.41, x = +-0.17): nothing but an arm reaches out past |x| = 0.19 above the hips.
The materials name the parts the shader colours, each person's own from a hash: wk_skin, wk_hair, wk_top, wk_legs, wk_shoe, wk_trim (a second colour on the top)."""
from station import *
import people as P
from people import cap, ell, U, both, drape, grow, A, np

def new(name, seed): s = Set(name, seed); s.limit, s.reach = 9, .3; return s
class Grab:
    """Stands in for a Set to catch the mesh people.mesh would add."""
    def __init__(g): g.cur = {"f": []}
    def add(g, bm, *a, **k): g.bm = bm
def decimate(bm, ratio):
    me = bpy.data.meshes.new("dec"); bm.to_mesh(me); ob = bpy.data.objects.new("dec", me); bpy.context.scene.collection.objects.link(ob); m = ob.modifiers.new("d", 'DECIMATE'); m.ratio = ratio
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); out = bmesh.new(); out.from_mesh(ev.to_mesh()); ev.to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me); return out
def part(s, f, lo, hi, mat, v=0.024, ratio=0.1):
    g = Grab(); P.mesh(g, f, lo, hi, mat, v); s.add(decimate(g.bm, ratio) if ratio < 1 else g.bm, mat, 0); return s

POSE = P.Pose((-0.255, 0.84, -0.02), (0.255, 0.84, -0.02), (-1, -0.2, 0.3), (1, -0.2, 0.3))
def legs(s, fat=1.0, mat="wk_legs"):
    fs = [ell((0, 0.97, 0.005), (0.165 * fat, 0.12, 0.125 * fat))]
    for d in POSE.side: fs.append(U(cap(d["hip"], d["knee"], 0.088 * fat, 0.066 * fat), cap(d["knee"], d["ankle"], 0.066 * fat, 0.052 * fat), k=0.02))
    part(s, U(*fs, k=0.035), (-0.27, 0.07, -0.2), (0.27, 1.08, 0.2), mat)
    for d in POSE.side:
        x, _, z = d["ankle"]; part(s, U(cap((x, 0.05, z + 0.03), (x, 0.05, z - 0.13), 0.048), cap((x, 0.06, z), (x, 0.14, z), 0.055), k=0.03), (x - 0.08, -0.01, z - 0.2), (x + 0.08, 0.2, z + 0.1), "wk_shoe", 0.022, 0.2)
def body(s, hem=0.88, fat=1.0, mat="wk_top", flare=0.0, sleeve=1.0):
    t = U(ell((0, 1.3, 0.004), (0.162 * fat, 0.19, 0.122 * fat)), ell((0, 1.1, -0.004), (0.15 * fat, 0.2, 0.118 * fat)), ell((0, 0.95, 0.002), ((0.165 + flare) * fat, 0.16, (0.13 + flare) * fat)), cap((-0.13, 1.4, 0.012), (0.13, 1.4, 0.012), 0.062 * fat), k=0.05)
    arms = [U(cap(d["sh"], d["el"], 0.058 * sleeve, 0.05 * sleeve), cap(d["el"], d["wr"], 0.05 * sleeve, 0.042 * sleeve), k=0.015) for d in POSE.side]
    part(s, both(U(t, *arms, k=0.03), lambda Q: hem - Q[:, 1], 0.012), (-0.33, hem - 0.03, -0.2), (0.33, 1.52, 0.2), mat)
    for d in POSE.side: W = A(d["wr"]); part(s, U(cap(tuple(W - A([0, 0.02, 0])), tuple(W - A([0, 0.13, 0.0])), 0.032), ell(tuple(W - A([0, 0.09, 0.0])), (0.024, 0.05, 0.04)), k=0.02), tuple(W - A([0.06, 0.2, 0.06])), tuple(W + A([0.06, 0.03, 0.06])), "wk_skin", 0.018, 0.25)
def head(s, hair="short"):
    part(s, U(cap((0, 1.44, 0.01), (0, 1.56, 0.0), 0.045), ell((0, 1.655, 0.004), (0.077, 0.096, 0.095)), ell((0, 1.6, -0.03), (0.06, 0.07, 0.065)), ell((0, 1.63, -0.095), (0.013, 0.02, 0.018)), k=0.025), (-0.11, 1.38, -0.14), (0.11, 1.78, 0.13), "wk_skin", 0.016, 0.12)
    if hair == "short": f = both(grow(ell((0, 1.67, 0.012), (0.081, 0.096, 0.1)), 0.006), lambda Q: 1.645 - Q[:, 1] - np.clip(Q[:, 2], -0.06, 0.1) * 0.9, 0.01)
    elif hair == "long": f = both(U(grow(ell((0, 1.67, 0.012), (0.082, 0.098, 0.102)), 0.008), cap((0, 1.62, 0.07), (0, 1.43, 0.07), 0.07), k=0.04), lambda Q: np.maximum(1.645 - Q[:, 1] - np.clip(Q[:, 2] + 0.02, -0.06, 0.15) * 1.4, -0.1 - Q[:, 2] * 1.0), 0.012)
    else: f = both(grow(ell((0, 1.69, 0.012), (0.082, 0.085, 0.098)), 0.012), lambda Q: 1.665 - Q[:, 1] - np.clip(Q[:, 2], -0.06, 0.1) * 0.3, 0.008)   # a close cap
    part(s, f, (-0.12, 1.4, -0.14), (0.12, 1.8, 0.2), "wk_hair" if hair != "cap" else "wk_trim", 0.016, 0.12)

def jacket():
    """Trousers, a short jacket with a contrasting yoke, short hair."""
    s = new("wk_a", 701); legs(s); body(s, 0.9); part(s, both(grow(U(ell((0, 1.36, 0.0), (0.165, 0.1, 0.125)), cap((-0.13, 1.4, 0.012), (0.13, 1.4, 0.012), 0.062), k=0.05), 0.006), lambda Q: np.maximum(1.3 - Q[:, 1], np.abs(Q[:, 0]) - 0.17), 0.01), (-0.22, 1.25, -0.18), (0.22, 1.5, 0.18), "wk_trim")
    head(s, "short"); return s
def tunic():
    """Slim trousers, a long flared tunic to below the hips, long hair."""
    s = new("wk_b", 702); legs(s, 0.92); body(s, 0.74, 0.95, flare=0.03); part(s, both(grow(ell((0, 0.98, 0.002), (0.17, 0.05, 0.135)), 0.004), lambda Q: np.abs(Q[:, 1] - 0.98) - 0.02, 0.004), (-0.22, 0.93, -0.18), (0.22, 1.03, 0.18), "wk_trim", 0.016)
    head(s, "long"); return s
def suit():
    """A one-piece work suit, a pack on the back, a close cap."""
    s = new("wk_c", 703); legs(s, 1.04, "wk_top"); body(s, 0.88, 1.04)
    part(s, U(ell((0, 1.22, 0.17), (0.13, 0.17, 0.07)), k=0.02), (-0.16, 1.0, 0.08), (0.16, 1.42, 0.27), "wk_trim", 0.02)
    for q in (-1, 1): s.cyl((q * 0.1, 1.42, 0.1), (q * 0.11, 1.08, 0.14), 0.018, "wk_trim", 6, 0)
    head(s, "cap"); return s

def far():
    """Anyone further off: one rough body, coloured as the near ones are."""
    s = new("wk_far", 704); fs = [ell((0, 0.97, 0.005), (0.165, 0.12, 0.125))]
    for d in POSE.side: fs.append(U(cap(d["hip"], d["knee"], 0.088, 0.066), cap(d["knee"], (d["ankle"][0], 0.02, d["ankle"][2]), 0.066, 0.055), k=0.02))
    part(s, U(*fs, k=0.035), (-0.27, -0.05, -0.2), (0.27, 1.08, 0.2), "wk_legs", 0.06, 0.12)
    t = U(ell((0, 1.25, 0.0), (0.162, 0.26, 0.122)), cap((-0.13, 1.4, 0.012), (0.13, 1.4, 0.012), 0.062), *[cap(d["sh"], d["wr"], 0.055, 0.045) for d in POSE.side], k=0.04)
    part(s, both(t, lambda Q: 0.9 - Q[:, 1], 0.01), (-0.33, 0.7, -0.2), (0.33, 1.52, 0.2), "wk_top", 0.06, 0.12)
    part(s, U(cap((0, 1.44, 0.01), (0, 1.56, 0.0), 0.045), ell((0, 1.655, 0.004), (0.08, 0.1, 0.097)), k=0.03), (-0.11, 1.38, -0.14), (0.11, 1.78, 0.13), "wk_skin", 0.05, 0.25)
    return s

def dot():
    """Anyone further off still (client/src/PeopleView.cs, beyond Mid): four boxes, legs, body and head, a few pixels high there; the shader swings the legs as it does the others'."""
    s = new("wk_dot", 705)
    for q in (-1, 1): s.box(q * 0.04, q * 0.15, 0.03, 0.95, -0.07, 0.07, "wk_legs", 0)
    s.box(-0.18, 0.18, 0.9, 1.46, -0.12, 0.12, "wk_top", 0); s.box(-0.08, 0.08, 1.47, 1.76, -0.095, 0.095, "wk_skin", 0)
    return s

ALL = {"wk_a": jacket, "wk_b": tunic, "wk_c": suit, "wk_far": far, "wk_dot": dot}
