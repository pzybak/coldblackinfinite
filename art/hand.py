"""A human hand built on its bones, in a thin glove: four metacarpals under a palm, three phalanges to a finger, and a thumb growing out of the thenar pad.
It is posed by joint angles, set on what it holds by putting a few landmarks where they belong, and then each finger closes joint by joint until it touches.

Hand space, for a right hand: x runs from the wrist joint (the origin) to the fingers, y out of the back of the hand, z to the little-finger side.
A left hand is the right one mirrored in z, so the same poses serve both."""
import math
import numpy as np
from people import cap, ell, smin, A

def rot(axis, a):
    """Rotation by a radians about an axis (Rodrigues)."""
    x, y, z = A(axis, float) / np.linalg.norm(axis); c, s = math.cos(a), math.sin(a); C = 1 - c
    return A([[c + x * x * C, x * y * C - z * s, x * z * C + y * s], [y * x * C + z * s, c + y * y * C, y * z * C - x * s], [z * x * C - y * s, z * y * C + x * s, c + z * z * C]])
def unit(v): v = A(v, float); return v / np.linalg.norm(v)
def frame(x, y):
    """Axes as columns: x as given, y made square to it, z = x × y."""
    x = unit(x); y = unit(A(y, float) - x * (x @ y)); return np.stack([x, y, np.cross(x, y)], 1)
def oell(c, R, r):
    """An ellipsoid lying along the axes R (columns)."""
    f = ell((0, 0, 0), r); c = A(c, float); return lambda P: f((P - c) @ R)
def SU(fs, k):
    def f(P):
        d = fs[0](P)
        for g in fs[1:]: d = smin(d, g(P), k)
        return d
    return f

# A large hand. Each finger: the base of its metacarpal, the knuckle, its three phalanges, its radius at the knuckle, and how far it spreads from the metacarpal's line.
FINGERS = {
    "index":  ((.030, .004, -.012), (.094, .002, -.0255), (.041, .024, .021), .0097, -.04),
    "middle": ((.030, .005, -.003), (.098, .003, -.0075), (.046, .028, .022), .0100, 0.0),
    "ring":   ((.028, .004, .006), (.093, .001, .0105), (.043, .027, .021), .0095, .04),
    "little": ((.026, .002, .014), (.085, -.002, .027), (.034, .021, .019), .0085, .1),
}
OBLIQUE = {"index": 0.0, "middle": .1, "ring": .2, "little": .32}   # the joints' axes lean, so closing fingers come towards the thumb, as in a fist
CMC = A((.022, -.008, -.018))      # where the thumb's metacarpal leaves the wrist
THUMB = (.046, .033, .028)         # its metacarpal and two phalanges
TAPER = ((1, .93), (.9, .85), (.84, .78))   # radius along each phalanx, as a share of the knuckle's

class Hand:
    """side 1 is a right hand, -1 a left. O and M put hand space in the world: world = O + M @ (p * S), S mirroring z for a left hand."""
    def __init__(s, side=1):
        s.side = side; s.k = 1.0; s.S = A((1, 1, side), float); s.O = np.zeros(3); s.M = np.eye(3)
        s.flex = {n: [.2, .3, .2] for n in FINGERS}; s.spread = {n: 0.0 for n in FINGERS}
        s.thumb = [0.0, 0.0, 0.0, .2, .2]      # swing away from the palm, swing across it, roll, bend at the knuckle, bend at the last joint
        s.cup = 0.0                            # the ring and little metacarpals come forward a little round what is held
    # ---- the skeleton, in hand space
    def finger(s, n):
        """Joint points knuckle to tip, and the radius at each."""
        base, k, L, r, sp = FINGERS[n]; base, k = A(base), A(k)
        c = {"ring": .5, "little": 1.0}.get(n, 0) * s.cup
        if c: d = k - base; k = base + rot((0, 0, 1), -c * .25) @ d   # a cupped palm: these knuckles come down
        R = frame(k - base, (0, 1, 0)) @ rot((0, 1, 0), -(sp + s.spread[n])) @ rot((1, 0, 0), OBLIQUE[n])
        pts, rad = [k], []
        for i, (a, l) in enumerate(zip(s.flex[n], L)):
            R = R @ rot((0, 0, 1), -a); l = l - (r * TAPER[2][1] * .9 if i == 2 else 0); pts.append(pts[-1] + R[:, 0] * l); rad.append((r * TAPER[i][0], r * TAPER[i][1]))
        return pts, rad, R
    def thumb_(s):
        a, b, roll, m, ip = s.thumb
        R = frame((.6, -.32, -.73), (.1, .55, -.83)) @ rot((0, 1, 0), a) @ rot((0, 0, 1), -b) @ rot((1, 0, 0), roll)
        pts, rad, Rs = [CMC], [], [R]
        for i, (ang, l, r) in enumerate(zip((0, m, ip), THUMB, ((.0128, .0108), (.0105, .0097), (.0097, .0087)))):
            R = R @ rot((0, 0, 1), -ang); l = l - (.0087 * .9 if i == 2 else 0); pts.append(pts[-1] + R[:, 0] * l); rad.append(r); Rs.append(R)
        return pts, rad, Rs
    def local(s):
        """The hand's surface in hand space."""
        palm = []
        for n, (b, k0, L, r, sp) in FINGERS.items():
            k = s.finger(n)[0][0]; palm.append(cap(b, k, r * 1.22, r * 1.18))   # the metacarpals, close enough to make one palm
        ki, kl = s.finger("index")[0][0], s.finger("little")[0][0]
        palm.append(cap(ki + (-.009, -.007, .004), kl + (-.008, -.006, -.003), .0105))          # the pad under the knuckles
        palm.append(oell((.046, -.008, .023), frame((1, 0, .12), (0, 1, 0)), (.036, .0125, .0115)))   # the heel on the little-finger side
        palm.append(cap((.012, -.001, -.013), (.012, -.001, .013), .0175))                       # the wrist bones
        for z in (-.009, .009): palm.append(cap((.004, 0, z), (-.012, 0, z * 1.05), .0185))       # and the wrist joint; the forearm is the arm's
        tp, tr, TR = s.thumb_()
        thenar = oell(CMC + TR[1][:, 0] * .018 + (0, -.006, .009), TR[1], (.024, .013, .0145))   # the ball of the thumb: it ends at the thumb's knuckle
        web = cap(*s.web(), .0058)   # the skin between thumb and first finger
        base = SU(palm + [thenar, web], .014); s._base = base
        th = SU([cap(tp[i], tp[i + 1], *tr[i]) for i in range(3)], .003)
        parts = []
        for n in FINGERS:
            pts, rad, _ = s.finger(n); knuckle = lambda P, k=pts[0], r=FINGERS[n][3]: np.linalg.norm(P - k - (0, .002, 0), axis=1) - r * 1.06
            parts.append(SU([knuckle] + [cap(pts[i], pts[i + 1], *rad[i]) for i in range(3)], .0025))
        def f(P):
            b = base(P); d = smin(b, th(P), .009)
            for g in parts: d = smin(d, smin(b, g(P), .007), .0035)   # fingers pressed together meet softly, as in a glove
            return d
        return f
    # ---- in the world
    def w(s, p): return s.O + s.M @ (A(p, float) * s.S * s.k)
    def sdf(s):
        f = s.local(); return lambda P: f(((P - s.O) @ s.M) * s.S / s.k) * s.k
    def place(s, pairs):
        """Puts the hand so that each (point in hand space, point in the world, weight) comes as close as it can (Kabsch)."""
        a = A([A(p, float) * s.S * s.k for p, _, _ in pairs]); b = A([q for _, q, _ in pairs], float); wt = A([w for _, _, w in pairs], float)[:, None]
        ca, cb = (a * wt).sum(0) / wt.sum(), (b * wt).sum(0) / wt.sum(); H = ((a - ca) * wt).T @ (b - cb); U_, _, Vt = np.linalg.svd(H)
        D = np.diag([1, 1, np.sign(np.linalg.det(Vt.T @ U_.T))]); s.M = Vt.T @ D @ U_.T; s.O = cb - s.M @ ca
    def wrist(s): return s.w((0, 0, 0))
    def web(s):
        """The skin between thumb and first finger, as a segment in hand space."""
        tp = s.thumb_()[0]; return tp[1] * .8 + tp[2] * .2, A((.058, .002, -.019))
    def settle(s, G, give=.003, press=.0015):
        """Moves and turns the placed hand as little as it can so the web sits pressed on the thing, the rest of the palm sinking no deeper than flesh gives."""
        s.local(); g = np.stack(np.meshgrid(np.arange(-.01, .11, .0025), np.arange(-.03, .025, .0025), np.arange(-.05, .045, .0025), indexing="ij"), -1).reshape(-1, 3)
        inside = g[s._base(g) < 0]; a, b = s.web(); ab = b - a; t = np.clip((inside - a) @ ab / (ab @ ab), 0, 1); near = np.linalg.norm(inside - a - t[:, None] * ab, axis=1) < .008
        pts = inside * s.S * s.k; wp = pts[near]; O0, M0 = s.O.copy(), s.M.copy(); c = pts.mean(0); q = [0.0] * 6
        def put():
            r = A(q[3:]); n = np.linalg.norm(r); s.M = (rot(r, n) if n > 0 else np.eye(3)) @ M0; s.O = O0 + A(q[:3]) + M0 @ c - s.M @ c
        def cost():
            put(); deep = np.maximum(0, -give - G(s.O + pts @ s.M.T)).max(); web = G(s.O + wp @ s.M.T).min()
            return np.sum(A(q[:3]) ** 2) + np.sum((A(q[3:]) * .05) ** 2) + 50 * deep ** 2 + 5 * (web + press) ** 2
        for k in (.002, .001, .0005, .00025):
            better = True
            while better:
                better = False
                for i in range(6):
                    for d in (k, -k):
                        c0 = cost(); q[i] += d * (1 if i < 3 else 10)
                        if cost() < c0 - 1e-14: better = True
                        else: q[i] -= d * (1 if i < 3 else 10)
        put(); return round(float(G(s.O + pts @ s.M.T).min()) * 1000, 1), round(float(G(s.O + wp @ s.M.T).min()) * 1000, 1), np.round(q, 4).tolist()
    def surface(s, G, k=.0015):
        """The hand with what it holds pressed into it: where flesh meets the thing it flattens on it, so there is neither a gap nor a finger through it."""
        f = s.sdf(); return lambda P: -smin(-f(P), G(P) - .0003, k)

    # ---- closing on a thing
    def segs(s, n):
        pts, rad, _ = s.finger(n); return [(s.w(pts[i]), s.w(pts[i + 1]), *rad[i]) for i in range(3)]
    @staticmethod
    def gap(G, segs, m=9):
        """How far the nearest of these capsules is from the thing G (negative inside it)."""
        t = np.linspace(0, 1, m)[:, None]; best = 9.0
        for a, b, r0, r1 in segs: best = min(best, float((G(a + (b - a) * t) - (r0 + (r1 - r0) * t[:, 0])).min()))
        return best
    def close(s, n, G, lim=(1.45, 1.75, 1.2), step=.015, clear=.0008):
        """Curls a finger round a grip as a hand closes: the knuckle until the first phalanx lies against the thing;
        then the tightest curl of the two outer joints together (the last following the middle) that stays out of it; then the last joint snug."""
        f = [0.0, 0.0, 0.0]; s.flex[n] = f
        def gap(*i): sg = s.segs(n); return min(s.gap(G, [sg[k]]) for k in i)
        while f[0] < lim[0] and gap(0) > clear: f[0] += step
        while f[0] > 0 and gap(0) < clear * .5: f[0] -= step * .5
        while True:
            t = lim[1]
            while t > 0:
                f[1], f[2] = t, t * .68
                if gap(1, 2) > clear * .5: break
                t -= step
            if t > 0 or f[0] <= 0: break
            f[0] = max(0, f[0] - step)
        f[1], f[2] = max(t, 0), max(t, 0) * .68
        while f[2] < min(lim[2], f[1] * 1.0 + .25) and gap(2) > clear: f[2] += step
        while f[2] > 0 and gap(2) < clear * .5: f[2] -= step * .5
        return f

def smin_(f, g, k): return lambda P: smin(f(P), g(P), k)
def poly(V):
    """Signed distance to a polygon in the plane (after Quilez)."""
    V = A(V, float)
    def f(Q):
        d = ((Q - V[0]) ** 2).sum(1); s = np.ones(len(Q))
        for i in range(len(V)):
            e = V[i - 1] - V[i]; w = Q - V[i]; b = w - e * np.clip((w @ e) / (e @ e), 0, 1)[:, None]; d = np.minimum(d, (b * b).sum(1))
            c1, c2, c3 = Q[:, 1] >= V[i][1], Q[:, 1] < V[i - 1][1], e[0] * w[:, 1] > e[1] * w[:, 0]
            s[(c1 & c2 & c3) | (~c1 & ~c2 & ~c3)] *= -1
        return s * np.sqrt(d)
    return f
def bar(pts, x0, x1, r=0.0):
    """The solid a kit bar makes: a profile in (z, y) run along x, its edges rounded by r."""
    p = poly(pts)
    def f(P):
        a = p(np.stack([P[:, 2], P[:, 1]], 1)) + r; b = np.abs(P[:, 0] - (x0 + x1) / 2) - (x1 - x0) / 2 + r; w = np.stack([a, b], 1)
        return np.minimum(w.max(1), 0) + np.linalg.norm(np.maximum(w, 0), axis=1) - r
    return f
