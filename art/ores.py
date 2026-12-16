"""What is out among the rocks: three kinds of ore seam, loose stones, and the hand drill with the hands that hold it.
A seam sits on y = 0 with y pointing out of the rock. lump0 is in the middle and goes last."""
from people import *
import numpy as np
def uni(r): v = A([r.gauss(0, 1) for _ in range(3)]); return v / np.linalg.norm(v)
def chunk(r, c, size, flat=.75, k=.02, n=11, rough=.0):
    """A broken stone: a ball cut by planes."""
    c = A(c, float); P_ = [(uni(r), r.uniform(.62, .95) * size) for _ in range(n)]; sc = A([1, r.uniform(flat, 1), r.uniform(flat, 1)]); sd = r.uniform(0, 9)
    def f(P):
        q = (P - c) / sc; d = np.linalg.norm(q, axis=1) - size
        for m, h in P_: e = q @ m - h; d = -smin(-d, -e, k * size * 5)
        return d * .8 + rough * (np.sin(P[:, 0] * 41 + sd) * np.sin(P[:, 1] * 37 + sd * 2) * np.sin(P[:, 2] * 43 + sd * 3))
    return f
def spots(r, n=12):
    """Where the lumps stand: one in the middle, then rings."""
    o = [(0., 0., 1.)]
    for m, R, z in ((4, .33, .85), (7, .62, .66)): a0 = r.uniform(0, 6); o += [(math.cos(a0 + math.tau * i / m) * R * r.uniform(.88, 1.1), math.sin(a0 + math.tau * i / m) * R * r.uniform(.88, 1.1), z * r.uniform(.85, 1.15)) for i in range(m)]
    return o[:n]
def bed(s, r):
    s.node("body"); fs = [chunk(r, (math.cos(a) * R, r.uniform(-.1, -.02), math.sin(a) * R), r.uniform(.12, .24), .7, .02) for R, n in ((.15, 2), (.5, 7), (.86, 12)) for a in [math.tau * (i + r.uniform(-.3, .3)) / n for i in range(n)]]
    g = U(*fs, k=.012); mesh(s, both(g, lambda P: -.2 - P[:, 1]), (-1.2, -.22, -1.2), (1.2, .26, 1.2), "rock_broken", .026)
def seam(name, seed, lump):
    def go():
        s = Set(name, seed); s.limit, s.reach = 9, .3; r = s.r; bed(s, r)
        for i, (x, z, k) in enumerate(spots(r)): s.node(f"lump{i}", (x, 0, z)); lump(s, r, x, z, k)
        s.node("body"); return s
    return go
def ferrite(s, r, x, z, k):
    bs = [chunk(r, (x + r.gauss(0, .08) * k, r.uniform(.0, .12) * k, z + r.gauss(0, .08) * k), r.uniform(.07, .14) * k, .6, .012, 9, .002) for _ in range(9)]; f = U(ell((x, -.02, z), (.15 * k, .09 * k, .15 * k)), *bs, k=.007); mesh(s, drape(f, .0025, r.uniform(0, 9), 90, 40), (x - .32, -.1, z - .32), (x + .32, .34, z + .32), "ore_ferrite", .0135)
def crystal(s, c, d, R, L, n, mat, r, tip=.5):
    """A prism with a pointed end."""
    d = V(d).normalized(); t = d.orthogonal().normalized(); b = d.cross(t); bm = bmesh.new(); a0 = r.uniform(0, 6); R2 = [R * r.uniform(.85, 1.15) for _ in range(n)]; ring_ = lambda h, q: [bm.verts.new(V(c) + d * (h + r.uniform(-.05, .05) * R * (h > 0)) + (t * math.cos(a0 + math.tau * i / n) + b * math.sin(a0 + math.tau * i / n)) * R2[i] * q) for i in range(n)]; lo, hi, top_ = ring_(-.03, .9), ring_(L * (1 - .22 * tip), 1), ring_(L, 1 - tip)
    for p, q in ((lo, hi), (hi, top_)): [bm.faces.new((p[i], p[(i + 1) % n], q[(i + 1) % n], q[i])) for i in range(n)]
    bm.faces.new(top_); s.limit = 9; bm.normal_update(); s.add(bm, mat, .0025, 1)
def cuprite(s, r, x, z, k):
    f = U(*[ell((x + r.gauss(0, .07) * k, r.uniform(-.02, .06) * k, z + r.gauss(0, .07) * k), [r.uniform(.05, .1) * k] * 3) for _ in range(9)], ell((x, -.02, z), (.16 * k, .08 * k, .16 * k)), k=.02); mesh(s, drape(f, .003, r.uniform(0, 9), 70, 50), (x - .32, -.1, z - .32), (x + .32, .24, z + .32), "ore_verdigris", .0155)
    for _ in range(9): a = r.uniform(0, 6.3); R = r.uniform(0, .11) * k; w = r.uniform(.03, .062) * k; d = V((r.gauss(0, .5), 1, r.gauss(0, .5))).normalized(); c = V((x + math.cos(a) * R, r.uniform(.04, .1) * k, z + math.sin(a) * R)); crystal(s, c, d, w * 1.2, w * 1.9, 4, "ore_cuprite", r, r.choice((.12, .12, .75)))
def rareearth(s, r, x, z, k):
    f = U(*[ell((x + r.gauss(0, .07) * k, -.02, z + r.gauss(0, .07) * k), (.09 * k, .07 * k, .09 * k)) for _ in range(6)], k=.03); mesh(s, drape(f, .004, r.uniform(0, 9), 60, 60), (x - .3, -.1, z - .3), (x + .3, .14, z + .3), "ore_matrix", .017)
    for i in range(8): a = r.uniform(0, 6.3); R = r.uniform(0, .1) * k; lean = V((math.cos(a) * R * 5 + r.gauss(0, .15), 1, math.sin(a) * R * 5 + r.gauss(0, .15))); L = r.uniform(.13, .34) * k * (1.25 if i == 0 else 1); crystal(s, V((x + math.cos(a) * R, 0, z + math.sin(a) * R)), lean, r.uniform(.02, .042) * k, L, 6, "ore_crystal", r, .7)
def stones():
    s = Set("stones", 520); s.limit, s.reach = 9, .4; r = s.r
    for i in range(4): s.node(f"stone{i}"); mesh(s, chunk(r, (0, 0, 0), .5, .6, .018, 13, .004), (-.6, -.6, -.6), (.6, .6, .6), "rock_broken", .06)
    s.node("body"); return s
def gloves(s):
    class P: pass
    p = P(); p.palm = None; p.curl = 2.0; p.side = [dict(q=1, wr=(.034, -.083, .192), el=(.15, -.2, .45)), dict(q=-1, wr=(-.04, -.118, -.1), el=(-.2, -.26, .14))]; hands(s, p, "suit_glove", 1.12, anat=True, cuff=.02)
    for d in p.side:
        W, E = V(d["wr"]), V(d["el"]); u = (E - W).normalized(); f = bunch(cap(W + u * .055, W + u * .42, .047, .062), W + u * .05, W + u * .42, .004, .045, (.1, .4, .7), .25, d["q"]); mesh(s, f, [min(W[i], (W + u * .42)[i]) - .09 for i in range(3)], [max(W[i], (W + u * .42)[i]) + .09 for i in range(3)], "suit_cloth", .0085); s.lathe(W + u * .03, u, [(0, .036), (.0, .05), (.005, .0545), (.026, .0545), (.032, .05), (.032, .04)], "paint_signal", 32); s.lathe(W + u * .066, u, [(0, .049), (.003, .0515), (.008, .0515), (.011, .049)], "steel", 32)
def drill(held=True):
    """Points along -z. The bit turns on its own."""
    s = Set("hand_drill", 530); s.limit, s.reach = 9, .16
    z = (0, 0, -1)
    s.lathe((0, 0, .16), z, [(.006, .046), (.01, .054), (.1, .056), (.11, .06), (.3, .06), (.315, .054), (.36, .05), (.4, .036), (.41, .036)], "paint_signal", 40, .0015); [s.lathe((0, 0, .155 - .012 * i), z, [(0, .0565), (.003, .0585), (.006, .0565)], "plastic", 40) for i in range(1, 7)]
    s.lathe((0, 0, .168), z, [(0, 0), (0, .03), (.004, .036), (.006, .046), (.02, .046)], "plastic", 40); [s.lathe((0, 0, .1685), (0, 0, 1), [(0, q), (.002, q), (.002, q + .003), (0, q + .003)], "steel", 36) for q in (.012, .02, .028)]
    s.lathe((0, 0, -.25), z, [(0, .04), (.02, .04), (.024, .034), (.06, .034), (.066, .028)], "steel", 32); s.box(-.028, .028, .05, .078, -.12, .08, "plastic", .006); s.box(-.018, .018, .0775, .0795, -.06, .02, "pad_screen2", 0); s.lathe((.0, .064, -.12), z, [(0, .011), (.004, .011), (.006, .008), (.004, 0)], "glow_lamp_cold", 16)
    for y in (-.012, .012): s.tube([(.05, y + .03, .1), (.075, y + .03, .05), (.07, y + .03, -.1), (.04, y + .03, -.2)], .005, "rubber", 8, .03)
    s.soft(-.019, .019, -.165, -.045, .085, .135, "rubber", .014, .004, 6); s.soft(-.03, .03, -.235, -.16, .06, .16, "paint_slate", .012, .004, 6); s.box(-.032, .032, -.2, -.192, .058, .162, "tape_bright", .001); s.box(-.006, .006, -.085, -.055, .068, .086, "yard_red", .003); s.tube([(0, -.055, .07), (0, -.11, .05), (0, -.15, .065)], .005, "steel", 8, .02)
    s.lathe((0, 0, -.16), z, [(0, .062), (.004, .066), (.026, .066), (.03, .062)], "steel", 36); s.cyl((0, -.06, -.175), (0, -.175, -.175), .0165, "rubber", 20); s.lathe((0, -.175, -.175), (0, -1, 0), [(0, .0165), (.004, .022), (.014, .022), (.018, .015), (.018, 0)], "plastic", 20)
    if held: s.node("arms"); gloves(s); s.node("body")
    s.node("bit", (0, 0, -.316)); s.lathe((0, 0, -.31), z, [(0, .013), (.02, .013), (.024, .017), (.13, .017), (.136, .026), (.16, .03), (.18, .024), (.186, 0)], "steel", 24)
    for k in range(3): s.tube([(.0175 * math.cos(a), .0175 * math.sin(a), -.335 - .1 * t) for t in [i / 24 for i in range(25)] for a in [t * 9 + k * math.tau / 3]], .0032, "iron", 5)
    for k in range(9): a = math.tau * k / 9; R = .024 if k % 3 else .012; s.lathe((R * math.cos(a), R * math.sin(a), -.487 + (.006 if k % 3 else 0)), z, [(0, .0055), (.006, .0045), (.01, 0)], "lens_gold", 8)
    s.node("body"); return s
ALL = {"ore0": seam("ore0", 501, ferrite), "ore1": seam("ore1", 502, cuprite), "ore2": seam("ore2", 503, rareearth), "stones": stones, "hand_drill": drill}
