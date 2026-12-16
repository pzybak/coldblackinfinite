"""The people on the stations. Bodies and clothes are distance fields (capsules and ellipsoids run together, with folds where cloth bunches) turned into meshes; gear is made of kit shapes.
They stand on y = 0 and look along -z. "head" is a part of its own, so the game can turn it."""
from station import *
import numpy as np
A = np.array
# ---------------------------------------------------------------- distance fields. P is an n x 3 array
def cap(a, b, ra, rb=None):
    a, b = A(a, float), A(b, float); rb = ra if rb is None else rb; ab = b - a; L = ab @ ab
    def f(P): t = np.clip((P - a) @ ab / L, 0, 1); return np.linalg.norm(P - a - t[:, None] * ab, axis=1) - (ra + (rb - ra) * t)
    return f
def ell(c, r):
    c, r = A(c, float), A(r, float)
    def f(P): q = (P - c) / r; k0 = np.linalg.norm(q, axis=1); k1 = np.linalg.norm(q / r, axis=1) + 1e-9; return k0 * (k0 - 1) / k1
    return f
def blk(c, h, r=0.02, m=None):
    c, h = A(c, float), A(h, float) - r
    def f(P): q = P - c; q = q @ m if m is not None else q; q = np.abs(q) - h; return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(axis=1), 0) - r
    return f
def smin(a, b, k): h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h)
def U(*fs, k=0.03):
    def f(P):
        d = fs[0](P)
        for g in fs[1:]: d = smin(d, g(P), k)
        return d
    return f
def sub(a, b, k=0.006): return lambda P: -smin(-a(P), b(P), k)
def shell(a, t): return lambda P: np.abs(a(P)) - t
def grow(a, t): return lambda P: a(P) - t
def above(y, k=0.0): return lambda P: y - P[:, 1]
def both(a, b, k=0.006): return lambda P: -smin(-a(P), -b(P), k)
def bunch(f, a, b, amp, wave, where, width, seed=0):
    """Folds round a limb a..b, strongest at the fractions named in where."""
    a, b = A(a, float), A(b, float); ab = b - a; L = math.sqrt(ab @ ab); d = ab / L; x = np.cross(d, (0.31, 0.2, 0.93)); x /= np.linalg.norm(x); y = np.cross(d, x)
    def g(P):
        q = P - a; s = q @ d; r = q - s[:, None] * d; rad = np.linalg.norm(r, axis=1); an = np.arctan2(r @ y, r @ x); w = sum(np.exp(-((s / L - c) / width) ** 2) for c in where) * np.exp(-(np.maximum(rad - 0.11, 0) / 0.03) ** 2) * ((s > -0.05) & (s < L + 0.05))
        z = 2 * math.pi * s / wave + 1.5 * np.sin(an + seed) + 0.8 * np.sin(2 * an + seed * 2.3); return f(P) - amp * w * (np.sin(z) + 0.4 * np.sin(2.3 * z + 1 + seed))
    return g
def drape(f, amp, seed=0, sx=23, sy=5): return lambda P: f(P) - amp * (np.sin(P[:, 0] * sx + np.sin(P[:, 1] * sy + seed) * 2 + seed) * np.cos(P[:, 2] * sx * 0.8 + seed * 2) + 0.5 * np.sin(P[:, 1] * 17 + P[:, 0] * 9 + seed))
def hang(f, c, y0, y1, n, amp, seed=0):
    """Folds that fall down a skirt or cloak, deeper towards the hem y1."""
    def g(P): an = np.arctan2(P[:, 0] - c[0], P[:, 2] - c[1]); w = np.clip((P[:, 1] - y0) / (y1 - y0), 0, 1); return f(P) - amp * w * (np.sin(an * n + seed) + 0.5 * np.sin(an * n * 1.7 + seed * 3 + P[:, 1] * 4))
    return g
def mesh(s, f, lo, hi, mat, v=0.013, wear=0.0, **k):
    """Surface nets over a box, pulled back on to the surface."""
    lo, hi = A(lo, float), A(hi, float); n = np.ceil((hi - lo) / v).astype(int) + 1; g = np.stack(np.meshgrid(*[lo[i] + np.arange(n[i]) * v for i in range(3)], indexing="ij"), -1).reshape(-1, 3)
    D = np.concatenate([f(c) for c in np.array_split(g, max(1, len(g) // 200000))]).reshape(n); ins = D < 0; cnt = np.zeros(n - 1, int); acc = np.zeros((*(n - 1), 3)); C = [(i, j, l) for i in (0, 1) for j in (0, 1) for l in (0, 1)]
    sl = lambda o: tuple(slice(o[i], n[i] - 1 + o[i]) for i in range(3))
    for p in C:
        for ax in range(3):
            if p[ax]: continue
            q = list(p); q[ax] = 1; a, b = D[sl(p)], D[sl(q)]; x = (a < 0) != (b < 0); t = np.where(x, a / np.where(x, a - b, 1), 0); cnt += x; acc += x[..., None] * (A(p, float) + t[..., None] * A([ax == 0, ax == 1, ax == 2], float))
    act = cnt > 0; idx = -np.ones(n - 1, int); w = np.argwhere(act); idx[act] = np.arange(len(w)); co = lo + (w + acc[act] / cnt[act][:, None]) * v
    for _ in range(2):
        e = v * 0.2; d = f(co); gr = np.stack([f(co + A([e * (i == 0), e * (i == 1), e * (i == 2)])) - d for i in range(3)], 1) / e; m = np.maximum(np.linalg.norm(gr, axis=1), 0.3); co -= np.clip(d / m ** 2, -v, v)[:, None] * gr * 0.8
    bm = bmesh.new(); vs = [bm.verts.new(c) for c in co]
    for ax in range(3):
        b, c = (ax + 1) % 3, (ax + 2) % 3; u = [slice(None)] * 3; u[ax] = slice(0, n[ax] - 1); u[b] = slice(1, n[b] - 1); u[c] = slice(1, n[c] - 1); u2 = list(u); u2[ax] = slice(1, n[ax]); a0, a1 = ins[tuple(u)], ins[tuple(u2)]
        for p in np.argwhere(a0 != a1):
            q = p.copy(); q[b] += 1; q[c] += 1; o = lambda i, j: (lambda r: idx[tuple(r)])([q[x] - (i if x == b else 0) - (j if x == c else 0) for x in range(3)]); F = [o(1, 1), o(0, 1), o(0, 0), o(1, 0)]
            if a1[tuple(p)]: F = F[::-1]
            if min(F) >= 0:
                try: bm.faces.new([vs[i] for i in F])
                except ValueError: pass
    s.add(bm, mat, 0, **k); fs = s.cur["f"]; return s

# ---------------------------------------------------------------- the skeleton
def lerp(a, b, t): return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))
def ik(S, W, up, fore, pole):
    """Where the elbow is, for a shoulder, a wrist and a direction it points."""
    S, W, pole = A(S, float), A(W, float), A(pole, float); d = W - S; L = min(np.linalg.norm(d), up + fore - 0.002); d = d / np.linalg.norm(d); x = (up * up - fore * fore + L * L) / (2 * L); h = math.sqrt(max(up * up - x * x, 0)); p = pole - (pole @ d) * d; p /= np.linalg.norm(p); return tuple(S + d * x + p * h), tuple(S + d * L)
class Pose:
    def __init__(p, left, right, lp=(-1, -0.3, 0.6), rp=(1, -0.3, 0.6), lean=0.0, stance=0.0, wide=0.0, palm=None, curl=1.0):
        """left and right are where the wrists go; lean tips the trunk forward; stance puts one foot ahead."""
        z = -lean; p.palm, p.curl = palm, curl; p.hip = (0, 0.95, 0); p.chest = (0, 1.27, z * 0.6); p.neck = (0, 1.475, 0.015 + z); p.lean = z; p.side = []
        for q, W, pl in ((-1, left, lp), (1, right, rp)):
            S = (q * 0.168, 1.408, 0.012 + z); E, W = ik(S, W, 0.285, 0.255, pl); st = q * stance; p.side.append(dict(q=q, hip=(q * 0.092, 0.93, 0.0), knee=(q * (0.108 + wide * .5), 0.5, -0.014 + st * .5), ankle=(q * (0.115 + wide), 0.095, 0.022 + st), sh=S, el=E, wr=W))
REST = lambda: Pose((-0.265, 0.865, -0.05), (0.265, 0.865, -0.05), stance=0.04); BELT = lambda: Pose((-0.15, 1.0, -0.155), (0.15, 1.0, -0.155), (-1, 0, 0.35), (1, 0, 0.35), wide=0.035); BACK = lambda: Pose((-0.05, 0.96, 0.17), (0.05, 0.94, 0.18), (-1, 0, 0.5), (1, 0, 0.5), wide=0.06)
HOLD = lambda: Pose((-0.12, 1.12, -0.27), (0.13, 1.1, -0.24), (-1, -0.6, 0.2), (1, -0.6, 0.2), stance=-0.03, palm=(0, 1, 0), curl=.6); CLASP = lambda: Pose((-0.055, 0.98, -0.19), (0.055, 0.965, -0.2), (-1, -0.1, 0.4), (1, -0.1, 0.4)); COUNTER = lambda: Pose((-0.25, 1.1, -0.35), (0.25, 1.1, -0.35), (-1, -0.2, 0.5), (1, -0.2, 0.5), lean=0.06); WORK = lambda: Pose((-0.12, 1.2, -0.32), (0.16, 1.04, -0.26), (-1, -0.7, 0.2), (1, -0.5, 0.4), stance=0.05, lean=0.03)

# ---------------------------------------------------------------- clothes
def trousers(s, p, mat, fat=1.0, v=0.014, seed=0):
    f = ell((0, 0.97, 0.005), (0.168 * fat, 0.12, 0.128 * fat)); fs = [f]
    for d in p.side:
        g = U(cap(d["hip"], d["knee"], 0.095 * fat, 0.073 * fat), cap(d["knee"], lerp(d["knee"], d["ankle"], 0.88), 0.073 * fat, 0.073 * fat), k=0.02); g = bunch(g, d["hip"], d["knee"], 0.0045, 0.075, (0.1, 0.95), 0.2, seed + d["q"]); g = bunch(g, d["knee"], d["ankle"], 0.006, 0.055, (0.1, 0.85), 0.2, seed * 2 + d["q"]); fs.append(g)
    mesh(s, drape(U(*fs, k=0.035), 0.002, seed), (-0.27, 0.1, -0.2), (0.27, 1.1, 0.22), mat, v)
def boots(s, p, mat="rubber", sole="plastic", h=0.3):
    for d in p.side:
        x, _, z = d["ankle"]; q = d["q"]; t = (x + q * 0.022, 0.052, z - 0.15); f = U(cap((x, 0.055, z + 0.035), t, 0.046, 0.044), ell((t[0], 0.06, t[2] + 0.005), (0.047, 0.045, 0.056)), cap((x, 0.08, z + 0.012), lerp(d["ankle"], d["knee"], (h - .09) / .4), 0.054, 0.068), k=0.03); f = bunch(f, (x, 0.08, z), lerp(d["ankle"], d["knee"], .5), 0.003, 0.035, (0.25,), 0.25, q); mesh(s, both(f, lambda P: 0.022 - P[:, 1]), (x - .11, 0, z - .24), (x + .11, h + .08, z + .12), mat, 0.011)
        o = [(x - .05, z + .07), (x - .035, z + .09), (x + .035, z + .09), (x + .05, z + .07), (x + q * .012 + .058, z - .13), (x + q * .022 + .04, z - .2), (x + q * .022 - .04, z - .2), (x + q * .012 - .058, z - .13)]; keep = s.at; s.at = facing((0, 0, 0), (0, 1, 0), (0, 0, -1)); s.prism([(a, -b) for a, b in o][::-1], 0, .03, sole, .006); s.at = keep
def top(s, p, mat, hem=0.86, fat=1.0, cuff=0.93, v=0.013, seed=0, sleeve=1.0, k=0.04, flare=0.0):
    """A jacket or the top half of a coverall: trunk and both sleeves."""
    z = p.lean; tr = [ell((0, 1.3, 0.004 + z * .7), (0.166 * fat, 0.19, 0.125 * fat)), ell((0, 1.1, -0.004 + z * .3), (0.154 * fat, 0.2, 0.12 * fat)), ell((0, 0.94, 0.002), ((0.18 + flare) * fat, 0.15, (0.14 + flare) * fat)), cap((-0.13, 1.4, 0.012 + z), (0.13, 1.4, 0.012 + z), 0.064 * fat), cap((-.06, 1.45, 0.014 + z), (.06, 1.45, 0.014 + z), 0.05), cap((0, 1.4, 0.012 + z), (0, 1.5, 0.016 + z), 0.078, 0.062)]; t = U(*tr, k=0.06); t = bunch(t, (0, 0.85, 0), (0, 1.45, z), 0.004, 0.09, (0.25, 0.4), 0.16, seed); arms = []
    for d in p.side:
        W = lerp(d["el"], d["wr"], cuff); a = U(cap(d["sh"], d["el"], 0.062 * sleeve, 0.051 * sleeve), cap(d["el"], W, 0.051 * sleeve, 0.043 * sleeve), k=0.015); a = bunch(a, d["sh"], d["el"], 0.0045, 0.05, (0.25, 0.95), 0.2, seed + d["q"]); arms.append(bunch(a, d["el"], W, 0.005, 0.042, (0.08, 0.85), 0.2, seed * 3 + d["q"]))
    f = U(t, *arms, k=k); f = both(drape(f, 0.0022, seed), lambda P: hem - P[:, 1], 0.012); xs = [abs(c[0]) for d in p.side for c in (d["sh"], d["el"], d["wr"])]; zs = [c[2] for d in p.side for c in (d["sh"], d["el"], d["wr"])]; X = max(max(xs) + .1, .24)
    mesh(s, f, (-X, min(hem - .03, min(d["wr"][1] for d in p.side) - .08), min(min(zs) - .08, -.2)), (X, 1.56, max(max(zs) + .08, .2)), mat, v)
def skirt(s, p, mat, y0, y1, r=0.19, flare=0.07, open_=False, n=11, amp=0.012, seed=0, t=0.0095):
    """The tails of a coat, or a tunic's skirt: a cone of cloth from the belt y1 down to y0."""
    f = cap((0, y1 + .12, 0), (0, y0 - .1, 0.01), r * .93, r + flare); sq = lambda P: f(P * A([1, 1, 1.28])) / 1.15; g = hang(sq, (0, 0), y1, y0, n, amp, seed); g = both(shell(g, t), lambda P: np.maximum(y0 - P[:, 1], P[:, 1] - y1 - .03), .004)
    if open_: g = both(g, lambda P: .045 + .12 * np.clip(y1 - P[:, 1], 0, 1) - np.where(P[:, 2] < 0, np.abs(P[:, 0]), 9), .006)
    mesh(s, g, (-.36, y0 - .03, -.33), (.36, y1 + .06, .33), mat, .0095)
def collar(s, mat, r=0.078, h=0.085, y=1.475, z=0.012, open_=True, t=.0075):
    f = cap((0, y - .05, z), (0, y + h + .1, z - .012), r, r + .012); g = both(shell(f, t), lambda P: np.maximum(y - .03 - P[:, 1], P[:, 1] - y - h + (P[:, 2] - z) * -.25), .005)
    if open_: g = both(g, lambda P: .022 + .25 * np.clip(P[:, 1] - y, 0, 1) - np.where(P[:, 2] < z, np.abs(P[:, 0]), 9), .004)
    mesh(s, g, (-r - .05, y - .06, z - r - .06), (r + .05, y + h + .05, z + r + .05), mat, .0078)
def hands(s, p, mat="rubber", big=1.0, flat=False, cuff=0.0, anat=False):
    """anat puts each thumb where that hand's thumb really is, whatever the pose: a right hand's on the left of the fingers, seen from the back. Without it the thumbs go forward, which suits arms at the sides."""
    for d in p.side:
        q = d["q"]; W, E = A(d["wr"]), A(d["el"]); a = (W - E) / np.linalg.norm(W - E); a = a * .5 + A([0, -.1, -.85]) * .5 if flat else a; a /= np.linalg.norm(a); n = A([0, -1., 0]) if flat else A(p.palm, float) if p.palm else A([-q * 1., -.25, 0.15]); n = n - (n @ a) * a; n /= np.linalg.norm(n); u = np.cross(a, n); u = u if flat or (u[2] < 0 if not p.palm else u[0] * q > 0) else -u
        if anat: u = q * np.cross(a, n)
        if flat: u = A([-q * 1., 0, 0])
        c = W + a * .045; B = np.stack([u, n, a], 1); fs = [blk(c, (.04 * big, .0155 * big, .045 * big), .013, B)]; curl = .12 if flat else .55 * p.curl + .25 * (p.curl == 1)
        for i in range(4):
            b = c + a * .04 + u * (.03 - .02 * i) * big; L = (.034, .04, .038, .03)[i]; m = b + (a * math.cos(curl * .7) + n * math.sin(curl * .7)) * L; e = m + (a * math.cos(curl * 1.9) + n * math.sin(curl * 1.9)) * L * .95; fs += [cap(b, m, .0098 * big, .0092 * big), cap(m, e, .0092 * big, .008 * big)]
        b = c - a * .02 + u * .036; m = b + (u * .7 + a * .6 + n * .25) * .035; fs += [cap(b, m, .013 * big, .011 * big), cap(m, m + (a * .9 + n * .35 + u * .1) * .032, .011 * big, .009 * big)]; fs.append(cap(W - a * (.05 + cuff), W + a * .01, (.031 + cuff * .25) * big, .03 * big)); mesh(s, U(*fs, k=.009), c - .13 - cuff, c + .13 + cuff, mat, .0062)
def face(s, skin="skin_a", beard=None, sleepy=False):
    """A head: skull, jaw, nose, brow, lips, ears, and eyes behind their lids. Origin of the part is the top of the neck."""
    fs = [ell((0, 1.672, 0.006), (.075, .093, .094)), ell((0, 1.625, -.022), (.061, .085, .07)), ell((0, 1.573, -.046), (.039, .03, .04)), cap((-.04, 1.585, -.02), (.04, 1.585, -.02), .024), ell((-.041, 1.622, -.062), (.021, .02, .021)), ell((.041, 1.622, -.062), (.021, .02, .021)), cap((0, 1.45, .022), (0, 1.585, .004), .054, .05)]; f = U(*fs, k=.026)
    f = U(f, cap((-.036, 1.668, -.074), (-.012, 1.665, -.087), .0095), cap((.036, 1.668, -.074), (.012, 1.665, -.087), .0095), cap((0, 1.658, -.09), (0, 1.622, -.107), .0075, .0115), ell((-.011, 1.617, -.1), (.0085, .0075, .01)), ell((.011, 1.617, -.1), (.0085, .0075, .01)), k=.013)
    for q in (-1, 1): f = sub(f, ell((q * .031, 1.647, -.09), (.0185, .0115, .0185)), .006); f = sub(f, ell((q * .0065, 1.609, -.107), (.0035, .003, .004)), .003)
    f = U(f, cap((-.019, 1.585, -.081), (.019, 1.585, -.081), .0058), cap((-.015, 1.5755, -.08), (.015, 1.5755, -.08), .0068), k=.006); f = sub(f, cap((-.022, 1.5805, -.0895), (.022, 1.5805, -.0895), .0016), .003)
    for q in (-1, 1): f = U(f, sub(ell((q * .079, 1.638, .012), (.008, .031, .02)), ell((q * .087, 1.64, .008), (.006, .019, .011)), .004), cap((q * .031 - .0145, 1.6375, -.0815), (q * .031 + .0145, 1.6375, -.0795), .0028), cap((q * .031 - .0155, 1.6548 if not sleepy else 1.651, -.0845), (q * .031 + .0155, 1.6545 if not sleepy else 1.651, -.0815), .0036 if not sleepy else .0056), k=.0035)
    mesh(s, f, (-.11, 1.47, -.135), (.11, 1.785, .125), skin, .0052)
    for q in (-1, 1): s.lathe((q * .031, 1.647, -.0735), (q * .02, -.03, -1), [(-.0125, 0), (-.009, .009), (0, .0125), (.009, .0088), (.0112, .0056)], "eye_white", 18); s.lathe((q * .031, 1.647, -.0735), (q * .02, -.03, -1), [(.0104, .0074), (.0118, .0046), (.0126, .0)], "eye_iris", 16); mesh(s, drape(both(grow(f, .0028), lambda P, q=q: np.maximum(np.abs(P[:, 1] - 1.6705 + np.abs(P[:, 0] * q - .03) * .22) - .0042 + np.clip(P[:, 0] * q - .03, 0, 1) * .1, np.maximum(np.abs(P[:, 0] * q - .031) - .019, P[:, 2] + .05)), .0015), .0008, 2, 420, 100), (q * .031 - .024, 1.655, -.115), (q * .031 + .024, 1.685, -.055), beard or "hair_dark", .003)
    if beard: g = lambda P: np.maximum(np.maximum(P[:, 1] - 1.606 - np.clip(np.abs(P[:, 0]) - .03, 0, 1) * 1.1, P[:, 2] - .006), 1.54 - P[:, 1] + P[:, 2] * .3); mesh(s, drape(both(sub(grow(U(*fs, k=.026), .007), ell((0, 1.581, -.1), (.021, .0065, .02)), .004), g, .008), .0016, 3, 260, 90), (-.1, 1.5, -.13), (.1, 1.68, .03), beard, .0048)
def hair(s, mat="hair_dark", low=1.64): mesh(s, drape(both(sub(ell((0, 1.682, .012), (.083, .096, .1)), ell((0, 1.635, -.085), (.068, .062, .05)), .01), lambda P: low - P[:, 1] - np.clip(P[:, 2], -.05, .1) * .5, .008), .0016, 1, 230, 12), (-.1, 1.55, -.12), (.1, 1.8, .13), mat, .006)
def mask(s, mat, r=1.0, low=1.55, hi=1.632):
    """Cloth over the nose and mouth, tied behind the ears."""
    f = U(ell((0, 1.6, -.045), (.061, .055, .061)), ell((0, 1.615, -.098), (.02, .02, .02)), k=.03); g = both(shell(grow(f, .005), .0046), lambda P: np.maximum(np.maximum(low - P[:, 1], P[:, 1] - hi + np.abs(P[:, 0]) * .12), P[:, 2] + .018), .003); mesh(s, drape(g, .0007, 2, 160, 40), (-.09, 1.52, -.14), (.09, 1.66, .01), mat, .0046); [s.tube([(q * .063, y, -.03), (q * .08, 1.62 + (y - 1.59) * .4, .01), (q * .082, 1.65, .022)], .0015, mat, 5, .01) for q in (-1, 1) for y in (1.572, 1.618)]
def respirator(s, mat="plastic", can="paint_signal"):
    f = U(ell((0, 1.597, -.078), (.047, .046, .042)), ell((0, 1.618, -.1), (.019, .02, .02)), k=.02); mesh(s, f, (-.09, 1.53, -.16), (.09, 1.67, -.01), mat, .0055)
    for q in (-1, 1): d = V((q * .75, -.25, -.6)).normalized(); c = V((q * .037, 1.585, -.1)); s.lathe(c, d, [(0, .018), (.012, .02), (.014, .031), (.036, .031), (.038, .027), (.038, 0)], can, 20); s.lathe(c + d * .038, d, [(0, .023), (.001, .02)], "void", 16); s.tube([(q * .04, 1.61, -.07), (q * .075, 1.615, -.02), (q * .085, 1.62, .05), (q * .04, 1.625, .1)], .005, "rubber", 6, .02)
    s.lathe((0, 1.58, -.115), (0, -.2, -1), [(0, .014), (.01, .014), (.012, .01)], "steel", 14)
def goggles(s, frame_="rubber", lens="lens", y=1.649, up=0.0, two=True):
    for q in (-1, 1) if two else (0,):
        c = V((q * .032, y + up, -.092 + up * .35)); d = V((q * .22, up * 3, -1)).normalized(); s.lathe(c, d, [(-.006, .026), (.01, .027), (.02, .025), (.021, .02), (.016, .02)], frame_, 22); s.lathe(c, d, [(.015, .0205), (.018, .012), (.0185, 0)], lens, 18)
    s.tube([(-.05, y + up, -.085 + up * .3), (-.086, y + up, -.03), (-.088, y + up * .9, .05), (0, y + up * .8, .112), (.088, y + up * .9, .05), (.086, y + up, -.03), (.05, y + up, -.085 + up * .3)], .007, frame_, 6, .03)
def helmet(s, mat, lampon=True, muffs=False):
    f = both(ell((0, 1.688, .006), (.097, .101, .115)), lambda P: 1.692 - P[:, 1], .003); f = U(f, both(ell((0, 1.692, .006), (.011, .106, .118)), lambda P: 1.71 - P[:, 1], .003), *[both(ell((q * .038, 1.692, .006), (.007, .096, .108)), lambda P: 1.715 - P[:, 1], .003) for q in (-1, 1)], k=.004); mesh(s, U(f, both(ell((0, 1.69, -.055), (.075, .008, .09)), lambda P: P[:, 2] + .05, .004), k=.008), (-.12, 1.66, -.17), (.12, 1.81, .14), mat, .0062); pass
    s.tube([(-.096, 1.692, .0), (-.07, 1.692, -.09), (0, 1.692, -.115), (.07, 1.692, -.09), (.096, 1.692, 0), (.07, 1.692, .09), (0, 1.692, .116), (-.07, 1.692, .09), (-.096, 1.692, 0)], .006, mat, 6, .04)
    if lampon: s.box(-.02, .02, 1.715, 1.75, -.128, -.1, "plastic", .006); s.lathe((0, 1.733, -.128), (0, 0, -1), [(0, .015), (.004, .015), (.002, .012), (.002, 0)], "glow_lamp_cold", 16)
    if muffs: [s.lathe((q * .078, 1.638, .012), (q, 0, 0), [(0, .03), (.01, .034), (.026, .031), (.03, .022), (.031, 0)], "paint_slate", 22) or s.tube([(q * .098, 1.65, .012), (q * .104, 1.7, .01)], .005, "steel", 6) for q in (-1, 1)]
def belt(s, mat="hide_black", y=0.985, r=(0.182, 0.148), gear=True, buckle="steel"):
    pts = [(r[0] * math.sin(t), y + .006 * math.sin(2 * t), -r[1] * math.cos(t)) for t in [math.tau * k / 28 for k in range(29)]]
    for a, b in zip(pts, pts[1:]): a, b = V(a), V(b); n = V(((a.x + b.x) / r[0] ** 2, 0, (a.z + b.z) / r[1] ** 2)).normalized(); s.at = frame((a + b) / 2, n.cross(V((0, 1, 0))) * -1, n); L = (b - a).length / 2; s.box(-L - .003, L + .003, -.022, .022, -.004, .005, mat, .0015); s.at = I
    s.box(-.026, .026, y - .026, y + .026, -r[1] - .012, -r[1] - .002, buckle, .004)
    if gear:
        for t, w, h in ((.9, .045, .075), (-1.0, .05, .09), (2.2, .055, .08), (-2.1, .05, .07)): n = V((math.sin(t) / r[0], 0, -math.cos(t) / r[1])).normalized(); s.at = frame((r[0] * math.sin(t) * 1.02, y - .035, -r[1] * math.cos(t) * 1.02), n.cross(V((0, 1, 0))) * -1, n); s.soft(-w, w, -h, h * .45, 0, .048, mat, .012, .004, 5); s.box(-w * 1.02, w * 1.02, h * .05, h * .5, .04, .053, mat, .004); s.at = I
def straps(s, mat="paint_signal", z=0.0, fat=1.0):
    for q in (-1, 1):
        for a, b in (((.085, 1.49, -.02), (.09, 1.0, -.15)), ((.085, 1.49, .05), (.07, 1.0, .15))):
            pts = []; n = 12
            for i in range(n + 1): t = i / n; y = a[1] + (b[1] - a[1]) * t; zz = math.copysign((.085 + .062 * math.sin(min(1, t * 2.2) * 1.57)) * fat, b[2]) if t > .04 else a[2]; pts.append((q * (a[0] + (b[0] - a[0]) * t), y, zz + z * (1 - t)))
            for c, d in zip(pts, pts[1:]): c, d = V(c), V(d); up = (d - c).normalized(); w = V((1, 0, 0)).cross(up) * (1 if b[2] > 0 else -1); w = w if w.z * b[2] > 0 else -w; s.at = Matrix((V((1, 0, 0)), w.cross(V((1, 0, 0))), w)).transposed().to_4x4(); s.at.translation = (c + d) / 2; L = (d - c).length / 2; s.box(-.019, .019, -L - .002, L + .002, -.003, .004, mat, .001); s.at = I
def hood(s, mat, deep=.03, y=0.0, open_=(.072, .1), z=0.0):
    """A hood over the head: a shell with a face opening."""
    f = U(ell((0, 1.685 + y, .012), (.102, .115, .118)), ell((0, 1.6, .02), (.1, .11, .105)), cap((0, 1.49, .02), (0, 1.56, .015), .108, .098), ell((0, 1.7 + y, .075), (.07, .08, .07)), k=.05); f = bunch(f, (0, 1.46, .02), (0, 1.78, .02), .004, .05, (.1, .35), .22, 1); g = both(shell(f, .0078), sub(lambda P: np.full(len(P), -1.), ell((0, 1.635, -.1 - deep), (open_[0], open_[1], .095)), .01), .008); mesh(s, both(drape(g, .0018, 4, 40, 12), lambda P: 1.465 - P[:, 1], .006), (-.14, 1.44, -.15), (.14, 1.83, .17), mat, .0078)
def tablet(s, p):
    a, b = V(p.side[0]["wr"]), V(p.side[1]["wr"]); c = (a + b) / 2 + V((0, .03, -.075)); s.at = frame(c, (1, 0, 0), (0, math.sin(1.0), math.cos(1.0))); s.box(-.12, .12, -.085, .085, -.008, .008, "plastic", .006); s.box(-.105, .105, -.068, .072, .008, .009, "pad_screen2", 0); s.at = I
def apron(s, mat, y0=.5, y1=1.36, w=.17, z=0.0, seed=0):
    r = lambda P: np.where(P[:, 1] > 1.0, .145 + z, .145 + z + (1.0 - P[:, 1]) * .11); f = lambda P: np.sqrt((P[:, 0] * .74) ** 2 + (P[:, 2] - .005) ** 2) - r(P) - .012 + .016 * np.clip((P[:, 1] - 1.2) / .16, 0, 1); g = hang(f, (0, 0), 1.0, y0, 13, .009, seed); wd = lambda P: np.abs(P[:, 0]) - np.where(P[:, 1] > 1.02, w * .62, w); g = both(shell(g, .0082), lambda P: np.maximum(np.maximum(y0 - P[:, 1], P[:, 1] - y1), np.maximum(wd(P), P[:, 2] + .01)), .003); mesh(s, g, (-w - .03, y0 - .02, -.32), (w + .03, y1 + .02, .02), mat, .0086)
    for q in (-1, 1): s.tube([(q * .1, y1 - .01, -.135), (q * .1, 1.46, -.06), (q * .075, 1.5, .03), (0, 1.5, .09)], .007, mat, 6, .03)
def pocket(s, x, y, w, h, z, mat): s.soft(x - w, x + w, y - h, y + h, z - .016, z + .01, mat, .008, .003, 4); s.box(x - w - .003, x + w + .003, y + h * .5, y + h + .004, z - .021, z - .012, mat, .003)
def zipper(s, y0, y1, z=0.0, mat="steel"):
    for i in range(int((y1 - y0) / .03)): y = y0 + .03 * i; t = y + .015; r = -.131 if t > 1.12 else -.128 - (1.12 - t) * .08; s.box(-.006, .006, y, y + .031, r + z * max(0, (y - .95) * 2) - .006, r + z * max(0, (y - .95) * 2) + .01, mat, 0)

# ---------------------------------------------------------------- who they are
def new(name, seed): s = Set("man_" + name, seed); s.limit, s.reach = 9, .3; return s
def head(s, p): s.node("head", (0, 1.5, .01 + p.lean)); s.at = Matrix.Translation((0, 0, p.lean)); return s
def tilt(s, a):
    """Nods the finished head by an angle."""
    c = s.nodes["head"]; o = V((0, 1.52, c["o"].z)); m = Matrix.Rotation(a, 3, "X"); c["v"] = [o + m @ (v - o) for v in c["v"]]; c["n"] = [m @ n for n in c["n"]]
def done(s): s.at = I; s.node("body"); return s
def docker():
    s = new("docker", 301); p = BELT(); trousers(s, p, "cloth_ink", 1.06, seed=1); boots(s, p); top(s, p, "cloth_ink", .9, 1.04, seed=2); hands(s, p, "hide_tan", 1.12, cuff=.02); collar(s, "cloth_ink", .076, .05)
    z = p.lean; v = both(grow(U(ell((0, 1.28, .004), (.19, .2, .136)), ell((0, 1.08, -.002), (.178, .2, .138)), cap((-.11, 1.43, .012), (.11, 1.43, .012), .062), k=.06), .007), lambda P: np.maximum(np.maximum(1.0 - P[:, 1], np.abs(P[:, 0]) - .168), np.where(P[:, 2] < 0, 0.012 + np.clip(P[:, 1] - 1.3, 0, 1) * .5 - np.abs(P[:, 0]), -1)), .006); v = both(v, lambda P: .095 - np.hypot(P[:, 0], P[:, 2] - .01) - np.clip(1.42 - P[:, 1], 0, 1), .006); mesh(s, drape(v, .002, 3), (-.22, .97, -.2), (.22, 1.56, .2), "cloth_signal", .0115)
    for y in (1.1, 1.24): bandround(s, v, y, .05)
    belt(s); pocket(s, -.085, 1.33, .035, .035, -.135, "cloth_signal"); head(s, p); face(s); respirator(s); goggles(s); helmet(s, "paint_signal", True, True); return done(s)
def bandround(s, f, y, h, mat="tape_bright"): mesh(s, both(grow(f, .003), lambda P: np.abs(P[:, 1] - y) - h / 2, .002), (-.23, y - h, -.2), (.23, y + h, .2), mat, .0115)
def clerk(name="clerk", coat="cloth_navy", trim="brass", seed=311, pad=True):
    s = new(name, seed); p = HOLD() if pad else CLASP(); trousers(s, p, "cloth_char", .94, seed=seed); boots(s, p, "hide_black", "plastic", .2); top(s, p, coat, .93, .99, seed=seed); skirt(s, p, coat, .5, .99, .17, .06, True, 9, .012, seed); hands(s, p, "hide_black", .97); collar(s, coat, .077, .085); belt(s, "hide_black", 1.0, (.176, .142), False, trim)
    for i in range(4): [s.lathe((q * .05, 1.08 + i * .085, -.129 - .004 * (i in (1, 2))), (0, 0, -1), [(0, .0095), (.004, .0095), (.006, .006)], trim, 12) for q in (-1, 1)]
    for q in (-1, 1): s.at = frame((q * .165, 1.492, .012 + p.lean), (1, 0, 0), (0, 0, 1)); s.box(-.045, .045, -.006, .006, -.03, .03, trim if pad else coat, .003); s.at = I
    if pad: tablet(s, p)
    head(s, p); face(s, "skin_b" if pad else "skin_a"); hair(s); mask(s, "cloth_char")
    f = U(both(ell((0, 1.715, .004), (.098, .058, .108)), lambda P: 1.70 - P[:, 1], .006), ell((0, 1.755, -.002), (.112, .028, .12)), k=.02); mesh(s, f, (-.13, 1.68, -.14), (.13, 1.81, .14), coat, .0065); s.tube([(.098 * math.sin(t), 1.712, .004 - .108 * math.cos(t)) for t in [math.tau * k / 20 for k in range(21)]], .009, "hide_black", 8, .02); mesh(s, both(shell(ell((0, 1.675, -.05), (.085, .04, .105)), .0046), lambda P: np.maximum(P[:, 2] + .085, 1.688 - P[:, 1]), .002), (-.1, 1.67, -.18), (.1, 1.73, -.07), "plastic_gloss", .0046); s.lathe((0, 1.745, -.118), (0, .15, -1), [(0, .014), (.004, .013), (.006, 0)], trim, 12); return done(s)
def guard_():
    s = new("guard", 321); p = BACK(); trousers(s, p, "cloth_char", 1.06, seed=5); boots(s, p, "rubber", "plastic", .36); top(s, p, "cloth_char", .9, 1.05, seed=6); hands(s, p, "rubber", 1.05); collar(s, "cloth_char", .08, .07, open_=False)
    v = both(grow(U(ell((0, 1.31, .004), (.188, .17, .14)), ell((0, 1.15, .0), (.172, .17, .134)), k=.06), .013), lambda P: np.maximum(1.06 - P[:, 1], np.abs(P[:, 0]) - .165 + np.clip(P[:, 1] - 1.36, 0, 1) * .6), .012); mesh(s, both(v, lambda P: P[:, 1] - 1.455, .01), (-.22, 1.03, -.2), (.22, 1.5, .2), "armour", .0105)
    for q in (-1, 1): s.plate(q * .075 - .06, q * .075 + .06, 1.25, 1.39, .15, .168, "armour", .02, .005) ; s.at = frame((0, 0, 0), (-1, 0, 0), (0, 0, -1)); s.plate(q * .068 - .058, q * .068 + .058, 1.27, 1.395, .148, .166, "armour", .02, .005); s.plate(q * .068 - .055, q * .068 + .055, 1.105, 1.25, .136, .158, "armour", .015, .005); s.at = I
    s.at = frame((0, 0, 0), (-1, 0, 0), (0, 0, -1)); s.box(-.11, -.03, 1.335, 1.365, .166, .168, "tape_bright", 0); s.box(.05, .085, 1.3, 1.38, .166, .18, "plastic", .004); s.lathe((.0675, 1.325, .18), (0, 0, 1), [(0, .008), (.003, .006)], "glow_red", 10); s.at = I
    for d in p.side: c = V(d["sh"]) + V((d["q"] * .03, .01, 0)); mesh(s, both(shell(ell(c, (.084, .082, .09)), .0085), lambda P, c=c, q=d["q"]: np.maximum(c.y - .05 - P[:, 1], c.x * q - .035 - P[:, 0] * q), .004), c - V((.12, .12, .12)), c + V((.12, .12, .12)), "armour", .0085); k = V(d["knee"]); mesh(s, both(shell(ell(k + V((0, .01, -.01)), (.08, .097, .089)), .0085), lambda P, k=k: np.maximum(P[:, 2] - k.z + .02, np.abs(P[:, 1] - k.y - .01) - .075), .004), k - V((.12, .12, .13)), k + V((.12, .13, .06)), "armour", .0085)
    belt(s, "hide_black", .99, (.188, .154)); s.cyl((.2, .99, .05), (.215, .62, .07), .014, "plastic", 12); s.cyl((.2, .99, .05), (.203, .9, .055), .017, "rubber", 12); head(s, p)
    h = U(ell((0, 1.67, .008), (.102, .118, .124)), ell((0, 1.6, -.02), (.085, .075, .098)), k=.04); mesh(s, both(sub(h, blk((0, 1.645, -.13), (.085, .03, .065), .012), .004), lambda P: 1.525 - P[:, 1], .008), (-.13, 1.5, -.15), (.13, 1.81, .15), "armour", .0065); mesh(s, both(grow(h, -.006), lambda P: np.maximum(np.abs(P[:, 1] - 1.645) - .036, P[:, 2] + .03), .003), (-.12, 1.6, -.15), (.12, 1.69, -.01), "lens", .0065); s.box(-.05, .05, 1.643, 1.647, -.123, -.1205, "glow_red", 0)
    for q in (-1, 1): s.lathe((q * .05, 1.575, -.095), (q * .4, -.3, -1), [(0, .02), (.012, .02), (.013, .015), (.008, .0)], "plastic", 16); s.lathe((q * .1, 1.64, .015), (q, 0, 0), [(0, .03), (.008, .03), (.01, .022)], "plastic", 18)
    s.tube([(0, 1.545, .085), (0, 1.5, .12), (.05, 1.4, .15)], .009, "rubber", 8, .03); return done(s)
def banker():
    s = new("banker", 331); p = CLASP(); trousers(s, p, "cloth_char", .93, seed=8); boots(s, p, "hide_black", "plastic", .16); top(s, p, "cloth_wine", .9, .98, seed=9); skirt(s, p, "cloth_wine", .34, .98, .165, .075, True, 8, .014, 4); hands(s, p, "hide_black", .95); collar(s, "cloth_wine", .08, .12, t=.008)
    s.tube([(-.03, 1.5, -.1), (0, 1.2, -.14), (.03, 1.5, -.1)], .004, "brass", 8, .02); s.lathe((0, 1.205, -.142), (0, 0, -1), [(0, .018), (.005, .018), (.008, .01)], "brass", 18); [s.lathe((.0, 1.0 + i * .07, -.143), (0, 0, -1), [(0, .008), (.004, .006)], "brass", 10) for i in range(3)]; head(s, p); face(s); hair(s, "hair_grey", 1.6)
    m = U(ell((0, 1.63, -.024), (.066, .088, .076)), ell((0, 1.58, -.045), (.045, .04, .048)), cap((0, 1.655, -.095), (0, 1.62, -.108), .008, .012), k=.025); g = both(shell(grow(m, .008), .0046), lambda P: np.maximum(P[:, 2] + .03, np.maximum(1.543 - P[:, 1], P[:, 1] - 1.71)), .004)
    for q in (-1, 1): g = sub(g, ell((q * .031, 1.648, -.1), (.0175, .0085, .03)), .003)
    mesh(s, g, (-.09, 1.52, -.14), (.09, 1.73, .0), "mask_pale", .0046); return done(s)
def medic(name="medic", seed=341):
    s = new(name, seed); p = CLASP() if name == "medic" else HOLD(); trousers(s, p, "cloth_sea", .96, seed=3); boots(s, p, "paint_white", "plastic", .12); top(s, p, "cloth_pale", .9, .97, seed=4); skirt(s, p, "cloth_pale", .62, .985, .186, .03, False, 8, .008, 3); hands(s, p, "glove_blue", .93); collar(s, "cloth_pale", .072, .035); belt(s, "cloth_sea", .985, (.176, .142), False, "steel"); pocket(s, -.08, 1.31, .035, .035, -.128, "cloth_pale"); s.at = frame((0, 0, 0), (-1, 0, 0), (0, 0, -1)); s.box(-.1, -.06, 1.35, 1.36, .13, .134, "yard_red", 0); s.box(-.085, -.075, 1.335, 1.375, .13, .134, "yard_red", 0); s.at = I
    s.tube([(-.075, 1.5, -.04), (-.07, 1.34, -.137), (0, 1.22, -.142), (.07, 1.34, -.137), (.075, 1.5, -.04)], .004, "rubber", 8, .05); s.lathe((0, 1.205, -.143), (0, 0, -1), [(0, .018), (.008, .018), (.01, .012)], "steel", 18)
    if name != "medic": tablet(s, p)
    head(s, p); face(s, "skin_c" if name == "medic" else "skin_a"); hair(s); mask(s, "glove_blue"); mesh(s, drape(both(grow(ell((0, 1.69, .012), (.086, .094, .104)), .002), lambda P: 1.684 - P[:, 1] - P[:, 2] * .55, .006), .0012, 5, 60, 30), (-.11, 1.6, -.12), (.11, 1.8, .14), "cloth_sea", .0065); goggles(s, "plastic", "lens_clear", 1.649, .058); return done(s)
def cook():
    s = new("cook", 351); p = COUNTER(); trousers(s, p, "cloth_char", 1.04, seed=7); boots(s, p, "hide_black", "plastic", .15); top(s, p, "cloth_rust", .9, 1.06, .42, seed=2); hands(s, p, "skin_b", 1.0, True)
    for d in p.side: s.lathe(lerp(d["el"], d["wr"], .25), V(d["wr"]) - V(d["el"]), [(0, .044), (.1, .041), (.2, .031)], "skin_b", 20)
    apron(s, "cloth_canvas", .42, 1.33, .19, .012, 5); belt(s, "cloth_canvas", 1.0, (.19, .162), False, "cloth_canvas"); s.soft(.1, .2, .74, .98, -.18, -.155, "cloth_sea", .01, .01, 6, .006); collar(s, "cloth_rust", .076, .03); head(s, p); face(s, "skin_b", "hair_grey"); mesh(s, drape(both(grow(ell((0, 1.688, .01), (.083, .092, .1)), .003), lambda P: 1.69 - P[:, 1] - P[:, 2] * .5, .006), .002, 5, 50, 30), (-.11, 1.6, -.12), (.11, 1.8, .14), "cloth_rust", .0065); s.soft(-.03, .03, 1.62, 1.66, .1, .135, "cloth_rust", .014); [s.soft(q * .03 - .018, q * .03 + .018, 1.54, 1.63, .105, .118, "cloth_rust", .005, .004, 5) for q in (-1, 1)]; return done(s)
def furnace():
    s = new("furnace", 361); p = WORK(); trousers(s, p, "hide_tan", 1.12, seed=2); boots(s, p, "hide_black", "rubber", .38); top(s, p, "foil", .84, 1.12, .85, sleeve=1.15, seed=8); hands(s, p, "hide_tan", 1.28, cuff=.08); apron(s, "hide_oxblood", .36, 1.36, .2, .03, 2); belt(s, "hide_black", 1.0, (.2, .178), False)
    a, b = V(p.side[0]["wr"]), V(p.side[1]["wr"]); d = (a - b).normalized(); s.cyl(b - d * .75, a + d * .75, .011, "iron", 12); s.lathe(a + d * .75, d, [(0, .011), (.02, .03), (.05, .03), (.06, .01)], "iron", 12); head(s, p); h = U(ell((0, 1.67, .005), (.118, .135, .13)), cap((0, 1.48, .015), (0, 1.6, .0), .15, .118), k=.05); mesh(s, both(sub(drape(h, .003, 3, 30, 20), blk((0, 1.65, -.14), (.075, .045, .05), .01), .004), lambda P: 1.43 - P[:, 1], .006), (-.2, 1.4, -.2), (.2, 1.83, .2), "foil", .0095); s.at = frame((0, 1.65, -.105), (-1, 0, 0), (0, 0, -1)); ring(s, -.08, .08, -.05, .05, .012, -.01, .026, "iron", .003); s.box(-.072, .072, -.042, .042, .004, .016, "lens_gold", 0); s.at = I; return done(s)
def grower():
    s = new("grower", 371); p = HOLD(); trousers(s, p, "cloth_moss", 1.05, seed=9); boots(s, p, "rubber", "rubber", .4); top(s, p, "cloth_canvas", .9, 1.02, seed=5, sleeve=1.08); hands(s, p, "cloth_moss", 1.08); apron(s, "cloth_leaf", .56, 1.3, .18, .012, 7); belt(s, "hide_tan", 1.0, (.188, .16)); collar(s, "cloth_canvas", .077, .04)
    c = V((0, p.side[0]["wr"][1] - .01, -.36)); s.lathe(c, (0, 1, 0), [(0, .1), (.005, .13), (.1, .16), (.11, .165), (.1, .152), (.02, .125), (.02, 0)], "sacking", 26); [plantlet(s, c + V((rnd(s, -.08, .08), .03, rnd(s, -.08, .08)))) for _ in range(9)]; head(s, p); face(s, "skin_c"); hair(s); mask(s, "cloth_leaf")
    f = U(both(shell(ell((0, 1.715, .004), (.095, .085, .105)), .0065), lambda P: 1.712 - P[:, 1], .003), lambda P: np.maximum(np.abs(P[:, 1] - 1.712 + (np.hypot(P[:, 0], P[:, 2]) - .1) * .28) - .0062, np.maximum(.09 - np.hypot(P[:, 0], P[:, 2]), np.hypot(P[:, 0], P[:, 2]) - .235)), k=.008); mesh(s, drape(f, .001, 2, 30, 10), (-.26, 1.64, -.26), (.26, 1.82, .26), "straw_hat", .0068); s.tube([(.099 * math.sin(t), 1.724, .004 - .108 * math.cos(t)) for t in [math.tau * k / 20 for k in range(21)]], .008, "cloth_moss", 8, .02); return done(s)
def rnd(s, a, b): return s.r.uniform(a, b)
def plantlet(s, p):
    for i in range(5): a = rnd(s, 0, 6.3); blade(s, p, (math.cos(a) * .5, 1, math.sin(a) * .5), rnd(s, .1, .2), .035, .5, "leaf" if i % 2 else "leaf_pale", 4)
def fitter(name="fitter", suit="cloth_steel", hat="paint_signal", seed=381, pose=None, pad=False):
    s = new(name, seed); p = (pose or WORK)(); trousers(s, p, suit, 1.05, seed=seed); boots(s, p); top(s, p, suit, .88, 1.04, seed=seed + 1); hands(s, p, "hide_tan", 1.12, cuff=.02); collar(s, suit, .077, .05); belt(s, "hide_tan", .99, (.188, .152)); straps(s, "hide_black", p.lean, 1.06); zipper(s, 1.04, 1.45, p.lean); pocket(s, -.085, 1.31, .036, .04, -.13 + p.lean * .6, suit); pocket(s, .085, 1.31, .036, .04, -.13 + p.lean * .6, suit)
    for d in p.side: k = V(d["knee"]); s.soft(k.x - .055, k.x + .055, k.y - .07, k.y + .08, k.z - .095, k.z - .055, "rubber", .02, .006, 6)
    if pad: tablet(s, p)
    else: w = V(p.side[1]["wr"]) + V((0, -.01, -.085)); s.cyl(w + V((.06, -.07, .0)), w + V((-.1, .12, -.02)), .011, "steel", 12); s.lathe(w + V((-.1, .12, -.02)), (-.6, .75, -.1), [(0, .012), (.004, .026), (.03, .026), (.034, .01)], "steel", 6)
    head(s, p); face(s, "skin_a" if pad else "skin_c", None if pad else "hair_dark"); hair(s); helmet(s, hat, not pad)
    if pad: goggles(s); respirator(s, "plastic", "paint_slate")
    return done(s)
def painter():
    s = new("painter", 391); p = WORK(); trousers(s, p, "cloth_pale", 1.12, seed=4); boots(s, p, "rubber", "rubber", .34); top(s, p, "cloth_pale", .86, 1.12, seed=5, sleeve=1.12); hands(s, p, "glove_blue", 1.06, cuff=.03); zipper(s, .95, 1.46, p.lean - .01, "plastic"); belt(s, "rubber", 1.0, (.2, .165), False)
    w = V(p.side[0]["wr"]) + V((0, -.01, -.07)); s.box(w.x - .012, w.x + .012, w.y - .05, w.y + .05, w.z - .02, w.z + .015, "plastic", .005); s.cyl(w + V((0, .05, .03)), w + V((0, .05, -.14)), .014, "steel", 14); s.lathe(w + V((0, .06, -.03)), (0, 1, 0), [(0, .012), (.02, .04), (.1, .042), (.105, .03)], "hull_pale", 18); s.tube([tuple(w + V((0, -.05, 0))), (w.x + .05, .85, -.3), (.25, .7, -.1), (.22, .95, .12)], .009, "rubber", 8, .1)
    head(s, p); face(s); hood(s, "cloth_pale", .015, 0, (.07, .085)); mesh(s, both(grow(ell((0, 1.64, -.03), (.062, .05, .068)), .012), lambda P: P[:, 2] + .035, .004), (-.09, 1.57, -.13), (.09, 1.71, -.02), "lens", .0065); s.tube([(.07 * math.sin(t), 1.64 + .055 * math.cos(t), -.052 - .02 * math.cos(t * 2)) for t in [math.tau * k / 22 for k in range(23)]], .008, "rubber", 8, .02); respirator(s, "rubber", "hull_pale"); return done(s)
def hauler(name="hauler", coat="hide_tan", hat="cloth_rust", seed=401, sleepy=False):
    s = new(name, seed); p = REST() if sleepy else BELT(); trousers(s, p, "cloth_steel", 1.04, seed=seed); boots(s, p, "hide_tan", "rubber", .26); top(s, p, coat, .93, 1.12, seed=seed, sleeve=1.16); hands(s, p, "skin_a" if sleepy else "rubber", 1.02); zipper(s, .98, 1.42, p.lean - .012); mesh(s, drape(shell(ell((0, 1.478, .012), (.09, .045, .098)), .02), .002, 3, 90, 40), (-.16, 1.4, -.15), (.16, 1.56, .16), "fleece", .0085)
    for q in (-1, 1): pocket(s, q * .1, 1.06, .05, .05, -.142, coat)
    head(s, p); face(s, "skin_a" if sleepy else "skin_b", "hair_grey" if sleepy else "hair_dark", sleepy); hair(s, "hair_grey" if sleepy else "hair_dark"); f = both(grow(ell((0, 1.695, .012), (.084, .098, .102)), .004), lambda P: 1.682 - P[:, 1] - P[:, 2] * .28, .008); mesh(s, lambda P: f(P) - .0012 * np.sin(np.arctan2(P[:, 0], P[:, 2] - .01) * 56), (-.11, 1.62, -.12), (.11, 1.81, .13), hat, .0052); mesh(s, both(grow(f, .006), lambda P: np.abs(P[:, 1] - 1.706 + P[:, 2] * .28) - .02, .005), (-.12, 1.63, -.13), (.12, 1.78, .14), hat, .0065)
    if sleepy: tilt(s, -.38)
    return done(s)
def traveller(name="traveller", cloak="cloth_canvas", under="cloth_moss", seed=411):
    s = new(name, seed); p = REST(); trousers(s, p, "cloth_char", .98, seed=seed); boots(s, p, "hide_tan", "rubber", .34); top(s, p, under, .92, .96, seed=seed); hands(s, p, "hide_black", .97); belt(s, "hide_tan", .99, (.178, .146), False)
    f = U(cap((-.16, 1.4, .012), (.16, 1.4, .012), .09), ell((0, 1.3, .02), (.25, .17, .17)), cap((0, 1.2, .03), (0, .5, .06), .2, .29), k=.08); sq = lambda P: f(P * A([1, 1, 1.12])) / 1.06; g = hang(sq, (0, .02), 1.4, .55, 10, .02, seed); g = both(shell(g, .0105), lambda P: np.maximum(np.maximum(.56 + .05 * np.sin(P[:, 0] * 9) - P[:, 1], P[:, 1] - 1.5), np.where(P[:, 2] < .02, .03 + np.clip(1.4 - P[:, 1], 0, 1) * .2 - np.abs(P[:, 0]), -1)), .008); mesh(s, drape(g, .002, seed), (-.4, .46, -.36), (.4, 1.55, .42), cloak, .0105)
    s.lathe((0, 1.42, -.105), (0, 0, -1), [(0, .022), (.006, .022), (.009, .012)], "brass", 18); s.soft(.2, .38, .72, .98, -.13, .11, "hide_tan", .04, .01, 7); s.box(.195, .385, .86, .985, -.14, -.125, "hide_tan", .01); s.tube([(.29, .97, 0), (.26, 1.2, -.12), (.05, 1.46, -.11), (-.13, 1.5, .02), (0, 1.36, .19), (.27, 1.0, .1)], .009, "hide_black", 6, .1); head(s, p); face(s, "skin_c"); hair(s); mask(s, under); hood(s, cloak, .0, .006); return done(s)
TRADES = {"docker": docker, "clerk": clerk, "agent": lambda: clerk("agent", "cloth_moss", "steel", 315, False), "broker": lambda: clerk("broker", "cloth_rust", "brass", 317, True), "guard": guard_, "banker": banker, "medic": medic, "nurse": lambda: medic("nurse", 343), "cook": cook, "furnace": furnace, "grower": grower, "fitter": fitter, "foreman": lambda: fitter("foreman", "cloth_sea", "paint_white", 385, HOLD, True), "painter": painter,
    "hauler": hauler, "sleeper": lambda: hauler("sleeper", "cloth_moss", "cloth_char", 405, True), "traveller": traveller, "visitor": lambda: traveller("visitor", "cloth_wine", "cloth_sea", 415)}
ALL = {"man_" + k: f for k, f in TRADES.items()}
