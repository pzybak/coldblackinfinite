"""The derelicts: a looted hauler, a liner with a broken back, a burned tanker. Sizes follow sim/Wrecks.cs."""
from station import *
import hull as K
def rnd(s, a, b): return s.r.uniform(a, b)
def new(name, seed, limit=1.2, reach=1.0): s = Set(name, seed); s.limit, s.reach = limit, reach; return s
def hit(a, b, e=0.0): return a[0] < b[1] - e and a[1] > b[0] + e and a[2] < b[3] - e and a[3] > b[2] + e

# ---------------------------------------------------------------- hull outside
def faces(b):
    """The six sides of a box as (name, frame, u range, v range, projection of a box on it). Frames look outward."""
    x0, x1, y0, y1, z0, z1 = b; zy = lambda q: (-q[5], -q[4], q[2], q[3]); zy2 = lambda q: (q[4], q[5], q[2], q[3]); xy = lambda q: (q[0], q[1], q[2], q[3]); xy2 = lambda q: (-q[1], -q[0], q[2], q[3])
    return {"+x": (frame((x1, 0, 0), (0, 0, -1), (1, 0, 0)), zy, lambda q: q[0] < x1 + .01 and q[1] > x1 - .01), "-x": (frame((x0, 0, 0), (0, 0, 1), (-1, 0, 0)), zy2, lambda q: q[0] < x0 + .01 and q[1] > x0 - .01),
        "+z": (frame((0, 0, z1), (1, 0, 0), (0, 0, 1)), xy, lambda q: q[4] < z1 + .01 and q[5] > z1 - .01), "-z": (frame((0, 0, z0), (-1, 0, 0), (0, 0, -1)), xy2, lambda q: q[4] < z0 + .01 and q[5] > z0 - .01),
        "+y": (facing((0, y1, 0), (0, 1, 0), (0, 0, -1)), lambda q: (q[0], q[1], -q[5], -q[4]), lambda q: q[2] < y1 + .01 and q[3] > y1 - .01), "-y": (facing((0, y0, 0), (0, -1, 0), (0, 0, 1)), lambda q: (q[0], q[1], q[4], q[5]), lambda q: q[2] < y0 + .01 and q[3] > y0 - .01)}
def plating(s, x0, x1, y0, y1, cuts, big, small, mats):
    """Uneven plates like the Kestrel's, but plain ones: cut corners, a few rivets, now and then a hatch or a vent."""
    for r in cut([(x0, x1, y0, y1)], cuts):
        s.box(*r, -0.05, -0.01, "hull_d", 0); todo = [r]
        while todo:
            p = todo.pop(); w, h = p[1] - p[0], p[3] - p[2]
            if (w > big or h > big * 0.62 or (w > small * 2.2 and s.r.random() < 0.25)) and max(w, h * 1.5) > small * 1.4:
                f = s.r.choice((0.35, 0.5, 0.5, 0.65))
                if w > h * 1.5: m = p[0] + w * f; todo += [(p[0], m, *p[2:]), (m, p[1], *p[2:])]
                else: m = p[2] + h * f; todo += [(p[0], p[1], p[2], m), (p[0], p[1], m, p[3])]
                continue
            a, c, d, e = p[0] + .009, p[1] - .009, p[2] + .009, p[3] - .009; z = s.r.choice((.008, .014, .022)); m = s.r.choice(mats)
            if c - a < .02 or e - d < .02: continue
            k = min(.05, (c - a) * .2, (e - d) * .2); s.prism([(a + k, d), (c - k, d), (c, d + k), (c, e - k), (c - k, e), (a + k, e), (a, e - k), (a, d + k)], -.02, z, m, .005); q = s.r.random(); x, y = (a + c) / 2, (d + e) / 2
            if w > .4 and h > .4: [s.lathe((u, v, z), (0, 0, 1), [(0, .013), (.005, .009)], "steel", 4) for u in (a + .04, x, c - .04) for v in (d + .04, e - .04)]
            if w > .6 and h > .45 and q < .07: s.louvres(x - w * .3, x + w * .3, y - h * .25, y + h * .25, z, "hull_d", .06, .025, .02)
            elif w > .6 and h > .45 and q < .16: s.box(x - w * .3, x + w * .3, y - h * .3, y + h * .3, z, z + .014, m, .006); s.box(x + w * .17, x + w * .23, y - .01, y + .01, z + .013, z + .026, "steel", .003)
def shell(s, b, openings, mats, skip=(), missing=0.16, big=2.2, deep=0.3, back="rusty"):
    """Plates over a box. Some are gone, and the ribs, wires and insulation behind them show."""
    for name, (m, proj, on_) in faces(b).items():
        if name in skip: continue
        s.at = m; u0, u1, v0, v1 = proj(b); cuts = [proj(q) for q in openings if on_(q)]; gone = []; area = (u1 - u0) * (v1 - v0)
        for _ in range(int(area * missing / 1.1 * 2)):
            w, h = rnd(s, 0.7, 1.7), rnd(s, 0.45, 0.95); x, y = rnd(s, u0 + 0.15, max(u0 + 0.16, u1 - w - 0.15)), rnd(s, v0 + 0.15, max(v0 + 0.16, v1 - h - 0.15)); r = (x, x + w, y, y + h)
            if x + w > u1 - 0.1 or y + h > v1 - 0.1 or any(hit(r, (c[0] - .2, c[1] + .2, c[2] - .2, c[3] + .2)) for c in cuts) or any(hit(r, g) for g in gone): continue
            gone.append(r)
            if len(gone) > area * missing / 1.1: break
        plating(s, u0, u1, v0, v1, cuts + gone, big, 0.6, mats)
        for a, c, d, e in gone:
            s.box(a - .02, c + .02, d - .02, e + .02, -deep - .02, -deep, "void", 0); [s.box(p - .02, p + .02, d, e, -deep, -.03, back, 0.004) for p in [a + (c - a) * k / max(1, round((c - a) / .4)) for k in range(max(1, round((c - a) / .4)) + 1)]]; s.box(a, c, d - .01, d + .02, -deep, -.03, back, 0); s.box(a, c, e - .02, e + .01, -deep, -.03, back, 0)
            for k in range(s.r.choice((1, 2, 3))): y = rnd(s, d + .08, e - .08); s.cyl((a, y, -.16), (c, y, -.16), s.r.choice((.02, .035, .05)), s.r.choice(("copper", "steel", "rubber", "iron")), 8)
            if s.r.random() < 0.5: s.soft(a + .05, a + (c - a) * .5, d + .05, e - .05, -deep, -.14, "insulation", 0.05, res=4)
            for k in range(3): x = rnd(s, a, c); K.slab(s, [(x - .12, e, 0), (x + .12, e, 0), (x + rnd(s, -.1, .2), e - rnd(s, .06, .2), .03), (x - .1, e - .04, .05)], 0.006, s.r.choice(mats), 0, 0)
    s.at = I
def fairing(s, span, ax, a, b, z0, z1, mats):
    """A slope that runs a big section down into a smaller one. ax says which way it rises, a..b how far."""
    n = max(1, round((span[1] - span[0]) / 1.5)); w = (span[1] - span[0]) / n; P = lambda t, v, z: V((t, v, z)) if ax == "y" else V((v, t, z)); c = V((0, 1, z0 + 3))
    for i in range(n):
        for k in range(2): f, g = k / 2, (k + 1) / 2; t0, t1 = span[0] + i * w, span[0] + (i + 1) * w; m = P((t0 + t1) / 2, b, z1) * 3 - V((0, 0, z0 * 2)); K.slab(s, [P(t0, b + (a - b) * f, z0 + (z1 - z0) * f), P(t1, b + (a - b) * f, z0 + (z1 - z0) * f), P(t1, b + (a - b) * g, z0 + (z1 - z0) * g), P(t0, b + (a - b) * g, z0 + (z1 - z0) * g)], .03, s.r.choice(mats), .012, .006, m)
    for t in span:
        q = [P(t, a, z0), P(t, b, z0), P(t, a, z1)]; bm = bmesh.new(); f = bm.faces.new([bm.verts.new(p) for p in q]); bm.normal_update(); o = V((1 if t > span[0] else -1, 0, 0)) if ax == "y" else V((0, 1 if t > span[0] else -1, 0)); f.normal_flip() if f.normal.dot(o) < 0 else None; s.add(bm, mats[0], 0)
def edges(s, b, mat, r=0.03):
    """Heavy corner angles along every edge of a box."""
    x0, x1, y0, y1, z0, z1 = b
    for x in (x0, x1):
        for y in (y0, y1): s.box(x - r, x + r, y - r, y + r, z0 - r, z1 + r, mat, 0.015)
        for z in (z0, z1): s.box(x - r, x + r, y0, y1, z - r, z + r, mat, 0.015)
    for y in (y0, y1):
        for z in (z0, z1): s.box(x0, x1, y - r, y + r, z - r, z + r, mat, 0.015)
def ragged(s, a, b, d, long=0.6, mats=("rusty",), step=0.3, curl=(0, 0, 0)):
    """Torn plate along the line a..b, sticking out along d and bent towards curl."""
    a, b, d, curl = V(a), V(b), V(d), V(curl); L = (b - a).length; t = 0
    while t < L - 0.02:
        w = min(rnd(s, step * .5, step * 1.5), L - t); p, q = a + (b - a) * (t / L), a + (b - a) * ((t + w) / L); l0, l1 = rnd(s, .04, long), rnd(s, .04, long); k = curl * rnd(s, -.3, 1); m = p.lerp(q, 0.5) + d * max(l0, l1) * 1.1 + k * 0.5
        K.slab(s, [p, q, q + d * l1 + k * l1 * .5, p + d * l0 + k * l0 * .5], 0.012, s.r.choice(mats), 0, 0); t += w
def mouth(s, c, u, v, n, ru, rv, long=0.9, mats=("rusty",), count=34, dark="scorch"):
    """A hole blown outwards: petals of plate round an oval."""
    c, u, v, n = V(c), V(u), V(v), V(n); P = lambda t, k=1.0: c + u * math.cos(t) * ru * k + v * math.sin(t) * rv * k
    for i in range(count):
        a, b = math.tau * i / count, math.tau * (i + 1) / count; m = (a + b) / 2; o = (u * math.cos(m) + v * math.sin(m)); l = rnd(s, .2, long); K.slab(s, [P(a), P(b), P(b) + n * l * rnd(s, .5, 1) + o * l * .5, P(a) + n * l * rnd(s, .5, 1) + o * l * .6], 0.014, s.r.choice(mats), 0, 0); K.slab(s, [P(a, .97), P(b, .97), P(b, 1.35) + n * .02, P(a, 1.35) + n * .02], 0.004, dark, 0, 0, out=c + n * 9)
def wires(s, pts, n=5, sag=0.3, r=0.014):
    """Loose cable from each point, curling where there is no weight to straighten it."""
    for k in range(n):
        p = V(s.r.choice(pts)) + V((rnd(s, -.15, .15), rnd(s, -.1, .1), rnd(s, -.15, .15))); d = V((rnd(s, -1, 1), rnd(s, -1, .4), rnd(s, -1, 1))).normalized(); q = [p]
        for i in range(5): d = (d + V((rnd(s, -.7, .7), rnd(s, -.7, .7), rnd(s, -.7, .7)))).normalized(); q.append(q[-1] + d * sag * rnd(s, .5, 1))
        s.tube(q, r * rnd(s, .6, 1.5), s.r.choice(("rubber", "rubber", "copper", "paint_signal", "yard_red")), 6, 0.1)

# ---------------------------------------------------------------- rooms inside
def room(s, b, doors, st, seedless=None):
    """Lines a room: dado, wall panels, floor, ceiling, with doorways found from the list, and some panels gone."""
    x0, x1, y0, y1, z0, z1 = b; H = y1 - y0
    for side, at, a, c, ax in (("l", x0, z0, z1, 0), ("r", x1, z0, z1, 0), ("f", z0, x0, x1, 2), ("b", z1, x0, x1, 2)):
        near = [q for q in doors if q[ax * 2] < at + .13 and q[ax * 2 + 1] > at - .13 and q[2] < y1 and q[3] > y0]; hs = []
        for q in near: p = (q[4], q[5]) if ax == 0 else (q[0], q[1]); e = sorted((along(side, p[0]), along(side, p[1]))); hs.append((e[0], e[1], q[2], q[3]))
        u0, u1 = on(s, side, at, a, c); big = [(h[0] - .09, h[1] + .09, h[2] - .09, h[3] + .09) for h in hs]; ph = H * 0.36; n = max(1, round((u1 - u0) / st.get("pw", 1.0))); w = (u1 - u0) / n
        s.box(u0, u1, y0, y1, 0, 0.003, st.get("back", "void"), 0) if not hs else [s.box(*r[:4], 0, 0.003, st.get("back", "void"), 0) for r in cut([(u0, u1, y0, y1)], hs)]
        for i in range(n):
            p0, p1 = u0 + i * w, u0 + (i + 1) * w; s.box(p0 - .025, p0 + .025, y0, y1, 0, .045, st["rib"], 0.004) if not any(p0 > h[0] - .05 and p0 < h[1] + .05 for h in hs) else None
            for k, (v0, v1, m) in enumerate(((y0 + .08, y0 + ph, st["dado"]), (y0 + ph, y1 - .05, st["wall"]))):
                parts = cut([(p0 + .02, p1 - .02, v0 + .006, v1 - .006)], big); whole = len(parts) == 1 and abs(parts[0][1] - parts[0][0] - w + .04) < .01
                if whole and s.r.random() < st["miss"]:   # gone: pipes and wires
                    for j in range(3): y = v0 + (v1 - v0) * (j + .6) / 3.4; s.cyl((p0, y, .022), (p1, y, .022), s.r.choice((.011, .016, .02)), s.r.choice(("copper", "rubber", "steel", "paint_signal")), 7)
                    if s.r.random() < .4: wires(s, [((p0 + p1) / 2, (v0 + v1) / 2, .05)], 3, .12, .008)
                    continue
                for r in parts:
                    if r[1] - r[0] < .03 or r[3] - r[2] < .03: continue
                    z = .03 + rnd(s, 0, .008); s.plate(r[0], r[1], r[2], r[3], .004, z, m if s.r.random() > st.get("odd", .08) else st["rib"], .012, .004) if min(r[1] - r[0], r[3] - r[2]) > .12 else s.box(r[0], r[1], r[2], r[3], .004, z, m, .003)
                    if whole and s.r.random() < .5: [s.screw(x, y, z, .007) for x in (r[0] + .035, r[1] - .035) for y in (r[2] + .035, r[3] - .035)]
        band(s, u0, u1, y0, y0 + .08, .042, "iron", .005, hs); band(s, u0, u1, y0 + ph - .015, y0 + ph + .02, .05, st["line"], .004, big)
        for h in hs:   # a frame round each doorway
            f, d = .085, .07; [s.box(a_, b_, c_, d_, -.02, d, st["door"], .008) for a_, b_, c_, d_ in ((h[0] - f, h[0], h[2], h[3] + f), (h[1], h[1] + f, h[2], h[3] + f), (h[0], h[1], h[3], h[3] + f)) if b_ > u0 and a_ < u1 and d_ <= y1 + .1]
    off(s); fl = [(q[0], q[1], q[4], q[5]) for q in doors if q[2] < y0 + .05 and q[3] > y0 - .13 and q[3] < y0 + .5]; ce = [(q[0], q[1], q[4], q[5]) for q in doors if q[3] > y1 - .05 and q[2] < y1 + .13 and q[2] > y1 - .5]
    slabs(s, x0, x1, z0, z1, st["floor"], st.get("fs", 1.0), y=y0 + .004, holes=fl, deep=.02); panels(s, x0, x1, z0, z1, y1, st["ceil"], 1.1, ce, .02, .012)
def pipes(s, z0, z1, x, y, mats=("rusty", "copper", "paint_signal"), r=(.06, .035, .025)):
    for k, (m, q) in enumerate(zip(mats, r)): a = x + (.13 * k if x < 0 else -.13 * k); s.cyl((a, y, z0), (a, y, z1), q, m, 12); [flange(s, (a, y, z0 + .5 + i * 1.6), (0, 0, 1), q, "steel", 6) for i in range(int((z1 - z0) / 1.6))] if q > .05 else None
def flange(s, c, ax, r, mat="steel", bolts=8): s.lathe(c, ax, [(-.03, r), (-.03, r + .045), (.03, r + .045), (.03, r)], mat, 16)
def deadlamp(s, x, y, z, long=1.2, ax="z"):
    e = (.09, long / 2) if ax == "z" else (long / 2, .09); s.box(x - e[0], x + e[0], y - .07, y, z - e[1], z + e[1], "iron", .012); s.box(x - e[0] + .02, x + e[0] - .02, y - .078, y - .07, z - e[1] + .03, z + e[1] - .03, "tube_dead", 0)

# ---------------------------------------------------------------- the things to find
def containers(s, L, style):
    """Bodies in the main part; each lid or door is a node of its own, turning on its hinge."""
    for i, (x0, x1, y, h, z0, z1, f) in enumerate(L):
        tall = h >= 1.2; m = style[i]; s.node("body")
        if not tall:
            t = y + h; s.box(x0 + .02, x1 - .02, y + .05, t - .12, z0 + .02, z1 - .02, m, .02); s.box(x0 + .05, x1 - .05, t - .13, t - .1, z0 + .05, z1 - .05, "void", 0); [s.box(a - .035, a + .035, y, t - .11, b - .035, b + .035, "iron", .01) for a in (x0 + .035, x1 - .035) for b in (z0 + .035, z1 - .035)]; s.box(x0, x1, y, y + .06, z0, z1, "iron", .01)
            for b in (z0 + .02, z1 - .02): q = -1 if b < (z0 + z1) / 2 else 1; [s.box(x0 + (x1 - x0) * (k + .5) / 4 - .03, x0 + (x1 - x0) * (k + .5) / 4 + .03, y + .1, t - .16, *sorted((b, b + q * .018)), m, .006) for k in range(4)]
            hinge = {"+x": (x0, t - .11, (z0 + z1) / 2), "-x": (x1, t - .11, (z0 + z1) / 2), "-z": ((x0 + x1) / 2, t - .11, z1)}[f]; s.node(f"box{i}", hinge); s.box(x0, x1, t - .11, t - .02, z0, z1, m, .018); s.box(x0 + .12, x1 - .12, t - .02, t, z0 + .12, z1 - .12, m, .008); [s.box(a - .03, a + .03, t - .16, t - .04, *((b, b + .02) if b > z0 + .1 else (b - .02, b)), "steel", .004) for a in (x0 + .25, x1 - .25) for b in (z0, z1)]
        else:
            q = 1 if f == "+x" else -1; fx = x1 if q > 0 else x0; bx = fx - q * .07; a, b = sorted((x0 if q > 0 else x1, bx)); [s.box(*p, m, .01) for p in ((a, b, y, y + .06, z0, z1), (a, b, y + h - .06, y + h, z0, z1), (a, b, y + .06, y + h - .06, z0, z0 + .05), (a, b, y + .06, y + h - .06, z1 - .05, z1))]; k = a if q > 0 else b; s.box(min(k, k + q * .04), max(k, k + q * .04), y, y + h, z0, z1, m, 0); [s.box(a + .04, b - .02, y + h * e, y + h * e + .02, z0 + .05, z1 - .05, "steel", .003) for e in (.36, .68)]
            s.node(f"box{i}", (bx, y, z0)); d0, d1 = sorted((bx, fx)); s.box(d0, d1, y + .01, y + h - .01, z0 + .005, z1 - .005, m, .012); o = lambda u, v: sorted((fx + q * u - q * .005, fx + q * v)); c = (z0 + z1) / 2
            if i in (3, 4): s.box(*o(0, .012), y + .12, y + h - .12, z0 + .1, z1 - .1, "iron", .008); s.lathe((fx, y + h * .55, c), (q, 0, 0), [(0, .12), (.02, .12), (.03, .05), (.07, .05)], "steel", 22); [s.cyl((fx + q * .055, y + h * .55, c), (fx + q * .055, y + h * .55 + .17 * math.cos(t), c + .17 * math.sin(t)), .012, "steel", 8) for t in (.3, .3 + math.tau / 3, .3 + math.tau * 2 / 3)]; [s.box(*o(0, .03), e - .06, e + .06, z0 + .02, z0 + .1, "steel", .01) for e in (y + .3, y + h - .3)]
            else: [s.box(*o(0, .006), y + h * .84 + j * .035, y + h * .84 + j * .035 + .014, c - .14, c + .14, "void", 0) for j in range(4)]; s.box(*o(0, .03), y + h * .5, y + h * .5 + .14, z1 - .14, z1 - .1, "steel", .006)
    s.node("body")
def desk(s, y, z, mat, glow="glow_amber"):
    """The terminal's console; the client hangs the picture in front of it. z is the back of its box."""
    s.box(-.78, .78, y, y + .72, z + .04, z + .55, mat, .02); s.box(-.8, .8, y + .72, y + .79, z + .04, z + .7, "iron", .015)
    s.box(-.68, .68, y + .79, y + 1.5, z, z + .44, mat, .03); s.box(-.6, .6, y + .82, y + 1.5 - .04, z + .44, z + .455, "void", 0); [s.box(a, b, c, d, z + .44, z + .49, "iron", .008) for a, b, c, d in ((-.64, .64, y + 1.47, y + 1.52), (-.64, -.57, y + .8, y + 1.5), (.57, .64, y + .8, y + 1.5), (-.64, .64, y + .79, y + .84))]
    for r in range(4): [s.box(-.4 + k * .062 + r * .012, -.4 + k * .062 + .05 + r * .012, y + .79, y + .806, z + .52 + r * .042, z + .555 + r * .042, "plastic", .003) for k in range(13)]
    [s.box(x, x + .03, y + .6, y + .63, z + .55, z + .556, glow if i == 1 else "tube_dead", 0) for i, x in enumerate((.3, .36, .42))]
def recorder(s, x, y, z, sx):
    """An orange armoured ball-ended box in a cradle. The box itself is a node, since it can be taken."""
    s.node("body"); s.box(x - .35, x + .35, y - .08, y - .02, z - .4, z + .4, "iron", .01); [s.box(x + a * .3 - .02, x + a * .3 + .02, y - .5, y - .05, z + b * .34 - .02, z + b * .34 + .02, "iron", .005) for a in (-1, 1) for b in (-1, 1)]
    s.node("recorder", (x, y + .22, z)); s.lathe((x, y + .22, z - .37), (0, 0, 1), [(0, .1), (.03, .19), (.1, .23), (.64, .23), (.71, .19), (.74, .1)], "recorder", 28); [s.lathe((x, y + .22, z + k), (0, 0, 1), [(0, .232), (.005, .245), (.035, .245), (.04, .232)], "line_white", 28) for k in (-.2, .16)]; s.box(x - .2, x + .2, y - .02, y + .06, z - .3, z + .3, "iron", .01); s.tube([(x, y + .44, z - .16), (x, y + .52, z - .14), (x, y + .52, z + .14), (x, y + .44, z + .16)], .014, "steel", 10, .04); s.node("body")
def vault(s, x0, x1, y0, y1, z0, z1):
    """The vault door: thick, ribbed, with its wheel on both faces."""
    s.node("vault", ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)); flat = z1 - z0 < x1 - x0; c = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); s.box(x0, x1, y0, y1, z0, z1, "vaultsteel", .012)
    for q in (-1, 1):
        s.at = frame((c[0], 0, z0 if q < 0 else z1), (q, 0, 0), (0, 0, q)) if flat else frame((x0 if q < 0 else x1, 0, c[2]), (0, 0, -q), (q, 0, 0)); w = ((x1 - x0) if flat else (z1 - z0)) / 2
        s.plate(-w + .08, w - .08, y0 + .1, y1 - .1, 0, .02, "vaultsteel", .06, .006, (4, 6), .05, .012); s.box(-w, w, y0 + .02, y0 + .1, 0, .025, "hazard", .004); s.lathe((0, c[1] + .05, .02), (0, 0, 1), [(0, .2), (.015, .2), (.02, .07), (.05, .06)], "steel", 26); s.tube([(.19 * math.cos(t), c[1] + .05 + .19 * math.sin(t), .055) for t in [math.tau * k / 16 for k in range(17)]], .014, "steel", 8, 0); [s.cyl((0, c[1] + .05, .05), (.19 * math.cos(t), c[1] + .05 + .19 * math.sin(t), .055), .01, "steel", 6) for t in (.5, .5 + math.tau / 3, .5 + math.tau * 2 / 3)]
        for y in (y0 + .4, y1 - .4): [s.cyl((a * .12, y, .03), (a * (w - .06), y, .03), .022, "steel", 10) for a in (-1, 1)]
    s.at = I; s.node("body")
def datapads(s, L):
    for x, y, z in L: s.box(x + .03, x + .32, y + .03, y + .055, z + .05, z + .3, "plastic", .008); s.box(x + .05, x + .3, y + .055, y + .057, z + .07, z + .28, "pad_screen", 0)
def drift(s, spots, kinds, n):
    """Small things that float where their owners left them, each a node the client turns."""
    for i in range(n):
        b = s.r.choice(spots); p = V((rnd(s, b[0], b[1]), rnd(s, b[2], b[3]), rnd(s, b[4], b[5]))); k = s.r.choice(kinds); s.node(f"drift{i}", p); s.at = Matrix.Translation(p) @ Matrix.Rotation(rnd(s, 0, 6), 4, "X") @ Matrix.Rotation(rnd(s, 0, 6), 4, "Z")
        if k == "mug": s.lathe((0, -.05, 0), (0, 1, 0), [(0, .035), (.005, .04), (.09, .042), (.092, .036), (.01, .034)], s.r.choice(("paint_white", "yard_red", "paint_teal")), 18); s.tube([(.04, -.03, 0), (.07, -.02, 0), (.07, .02, 0), (.04, .03, 0)], .006, "paint_white", 6, .02)
        if k == "book": s.box(-.09, .09, -.018, .018, -.065, .065, s.r.choice(("hide_oxblood", "hide_green", "hide_black")), .003); s.box(-.085, .092, -.013, .013, -.06, .06, "paint_white", 0)
        if k == "plate": K.slab(s, [(-.3, 0, -.2), (.25, 0, -.28), (.32, 0.03, .2), (-.2, -.02, .26)], .012, s.r.choice(("rusty", "steel", "paint_cream2")), 0, 0)
        if k == "bolt": s.cyl((0, -.05, 0), (0, .05, 0), .01, "steel", 8); s.lathe((0, .05, 0), (0, 1, 0), [(0, .02), (.015, .02)], "steel", 6)
        if k == "boot": s.soft(-.05, .05, -.08, .02, -.14, .13, "rubber", .04); s.lathe((0, 0, .06), (0, 1, 0), [(0, .055), (.2, .06), (.2, .05), (.02, .045)], "rubber", 14)
        if k == "can": s.lathe((0, -.06, 0), (0, 1, 0), [(0, .03), (.005, .034), (.12, .034), (.125, .03)], s.r.choice(("paint_signal", "steel", "bottle_green")), 14)
        if k == "bottle": s.lathe((0, -.12, 0), (0, 1, 0), [(0, .036), (.005, .04), (.15, .04), (.19, .014), (.25, .014)], s.r.choice(("bottle_green", "bottle_amber", "bottle_clear")), 16)
        if k == "chair": s.soft(-.22, .22, -.03, .03, -.2, .2, "hide_teal", .03); s.soft(-.22, .22, .02, .46, .16, .22, "hide_teal", .03); s.tube([(0, -.03, 0), (0, -.36, 0)], .025, "brass", 10); s.lathe((0, -.36, 0), (0, -1, 0), [(0, .2), (.015, .2)], "brass", 20)
        if k == "tool": s.box(-.012, .012, -.1, .1, -.005, .005, "steel", .003); s.lathe((0, .11, -.006), (0, 0, 1), [(0, .03), (.012, .03)], "steel", 6)
    s.at = I; s.node("body")

# ---------------------------------------------------------------- the hauler
def hauler():
    s = new("wreck0", 201); P = ("hull_ochre",) * 22 + ("hull_rust",); R = ("rusty", "rusty", "hull_rust"); side = (4, 5.5, .6, 3.4, 4, 8); win = (-2, 2, 1, 2.2, -12, -11)
    D = [(4, 5.2, .6, 3.4, 4, 8), (-.6, .6, 0, 2.1, -.2, 0), (-1.2, -1, 0, 2.1, -4.4, -3.2), (-.6, .6, 0, 2.1, -6.4, -6.2), (1, 1.2, 0, 2.1, -4.4, -3.2), win]
    shell(s, (-5, 5, -.6, 4.6, -.2, 10.6), [side, (-3.6, 3.6, -.6, 3.2, -.3, 0)], P, ()); edges(s, (-5, 5, -.6, 4.6, -.2, 10.6), "hull_d", .04); shell(s, (-5, 5, -.6, 3.2, -6.3, -.2), [(-3.6, 3.6, -.6, 3.2, -6.4, -6.2)], P, ("+z",)); edges(s, (-5, 5, -.6, 3.2, -6.3, -.3), "hull_d", .04); shell(s, (-3.6, 3.6, -.6, 3.2, -11.6, -6.3), [win], P, ("+z",)); edges(s, (-3.6, 3.6, -.6, 3.2, -11.6, -6.4), "hull_d", .04)
    for q in (-1, 1):   # ribs outside the hold, a belt of hazard paint
        for z in (1.6, 3.4, 8.8, 10.2): s.box(q * 5.02 - .06, q * 5.02 + .06, -.5, 4.5, z - .09, z + .09, "hull_d", .02) if q < 0 or z not in (8.8,) else None
    fairing(s, (-5, 5), "y", 3.2, 4.6, -.3, -2.6, P); [fairing(s, (-.6, 3.2), "x", q * 3.6, q * 5, -6.3, -8.6, P) for q in (-1, 1)]; fairing(s, (-3.6, 3.6), "y", -.6, -1.1, -2, -9, P)
    for q in (-1, 1): s.box(*sorted((q * 5.0, q * 5.12)), 3.75, 4.15, .1, 10.4, "hazard", .01)
    mouth(s, (5.03, 2, 6), (0, 0, 1), (0, 1, 0), (1, 0, 0), 2.15, 1.5, 1.0, R, 36); wires(s, [(4.6, 3.3, 4.4 + i * .8) for i in range(5)], 9, .4, .02)
    for a, b, d in (((4.1, .6, 4), (4.1, .6, 8), (0, 1, 0)), ((4.1, 3.4, 4), (4.1, 3.4, 8), (0, -1, 0)), ((4.2, .6, 4), (4.2, 3.4, 4), (0, 0, 1)), ((4.2, .6, 8), (4.2, 3.4, 8), (0, 0, -1))): ragged(s, a, b, d, .28, R, .3, (1, 0, 0))
    for y0, y1 in ((.6, 3.4),): [s.box(4.12, 4.98, y, y + .01, 4, 8, "scorch", 0) for y in (.601, 3.389)]; [s.box(4.12, 4.98, .6, 3.4, z, z + .01, "scorch", 0) for z in (4.001, 7.989)]
    # engines: one whole, one gone
    s.lathe((-6.2, 2, 4.5), (0, 0, 1), [(0, .5), (.15, .85), (.5, 1), (4.6, 1), (5.2, .9), (5.6, .7), (7.8, .98), (7.8, .86), (5.8, .5), (5.7, 0)], "hull_rust", 32); [s.lathe((-6.2, 2, 4.5 + z), (0, 0, 1), [(0, 1), (.02, 1.05), (.16, 1.05), (.18, 1)], "hull_ochre", 32) for z in (.8, 2.4, 4.2)]; [s.box(*sorted((q * 4.95, q * 5.5)), 1.62, 2.38, 9, 10.4, "hull_d", .04) for q in (-1, 1)]; s.lathe((-6.2, 2, 4.52), (0, 0, -1), [(0, .52), (.02, .3), (.2, .16), (.3, 0)], "iron", 24)
    ragged(s, (5.5, 1.65, 9.05), (5.5, 2.35, 9.05), (1, 0, 0), .6, R, .2); ragged(s, (5.5, 2.35, 9), (5.5, 2.35, 10.4), (1, 0, 0), .9, R, .3, (0, 1, 0)); ragged(s, (5.5, 1.65, 9), (5.5, 1.65, 10.4), (1, 0, 0), .7, R, .3, (0, -1, 0)); wires(s, [(5.5, 2, 9.4), (5.5, 1.9, 10)], 7, .35, .025); [s.cyl((5.3, 2 + a, 9.7 + b), (5.3 + rnd(s, .4, .9), 2 + a, 9.7 + b), .05, "copper", 10) for a in (-.15, .15) for b in (-.3, .2)]
    s.box(-2.5, 2.5, 4.6, 5.5, 1, 3.4, "hull_rust", .12); [s.box(-2.2 + i * .5, -1.85 + i * .5, 5.5, 5.56, 1.2, 3.2, "hull_d", .01) for i in range(9)]; s.tube([(-1, 5.5, 2), (-1.1, 7, 1.9), (-1.8, 8.4, 1.6)], .05, "steel", 8, .4); s.lathe((1.4, 5.5, 2.2), (.3, 1, .2), [(0, .1), (.6, .08), (.62, .1), (.7, .4), (1.0, .95), (1.02, .95), (.74, .36)], "hull_pale", 26)
    for q in (-1, 1): K.rail(s, [(q * 3.65, 2.4, -10.8), (q * 3.78, 2.4, -10.8), (q * 3.78, 2.4, -7.2), (q * 3.65, 2.4, -7.2)], "steel"); s.lathe((q * 3.6, .3, -10.6), (q, 0, 0), [(0, .2), (.06, .2), (.08, .14), (.02, .12)], "hull_d", 20)
    for q in (-1.02, -.02, .98): s.box(q * 1.95 - .04, q * 1.95 + .06, 1, 2.2, -11.75, -11.6, "iron", .01)
    ragged(s, (-1.95, 1.03, -11.6), (1.95, 1.03, -11.6), (0, 1, 0), .35, ("glass_rail",), .25); ragged(s, (-1.95, 2.17, -11.6), (1.95, 2.17, -11.6), (0, -1, 0), .5, ("glass_rail",), .25)
    # inside
    hold = dict(wall="corr", dado="paint_olive2", rib="rusty", line="paint_ochre", door="iron", floor="deck_steel", ceil="rusty", miss=.14, pw=1.25); live = dict(wall="paint_cream2", dado="paint_olive2", rib="iron", line="iron", door="paint_ochre", floor="deck_steel", ceil="paint_cream2", miss=.16, pw=.8); safe = dict(wall="vaultsteel", dado="vaultsteel", rib="iron", line="steel", door="iron", floor="deck_steel", ceil="vaultsteel", miss=0, pw=1.2, odd=0)
    for b, st in (((-4, 4, 0, 4, 0, 10), hold), ((-1, 1, 0, 2.6, -6.2, -.2), live), ((-4.6, -1.2, 0, 2.6, -6.2, -1.4), safe), ((-3, 3, 0, 2.6, -11, -6.4), live), ((1.2, 4.6, 0, 2.6, -6.2, -1.4), live)): room(s, b, D, st)
    for z in (1, 3, 5.2, 7.4, 9.4): [s.box(x - .08, x + .08, .02, 3.98, z - .07, z + .07, "rusty", .01) for x in (-3.94, 3.94) if x < 0 or z in (1, 3, 9.4)]; s.box(-4, 4, 3.82, 3.98, z - .07, z + .07, "rusty", .01)
    for z in (2, 6.3, 8.4): deadlamp(s, -1.6, 3.82, z); deadlamp(s, 1.6, 3.82, z)
    pipes(s, 0, 10, -3.7, 3.5); pipes(s, 0, 10, 3.7, 3.6); pipes(s, -6.2, -.2, .86, 2.42, ("copper", "rubber"), (.03, .022)); wires(s, [(-2, 3.8, 5), (1, 3.8, 7.2), (0, 2.5, -2)], 7, .35)
    for x in (-2.2, 0, 2.2): s.box(x - .05, x + .05, .004, .016, .3, 9.7, "line_white", 0)
    for i in range(5): z = -5.5 + i * 1.2; s.box(-.35, .35, .012, .02, z, z + .05, "hazard", 0)
    s.box(1.32, 2.28, 0, .6, -6.12, -5.62, "paint_olive2", .02); s.box(2.6, 4.5, 0, .4, -6.12, -5.22, "paint_olive2", .02); s.soft(2.64, 4.46, .4, .58, -6.08, -5.26, "mattress", .05); s.soft(2.9, 4.2, .52, .63, -5.9, -5.22, "blanket_teal", .04, .02, 8, .012); deadlamp(s, 2.9, 2.58, -3.8, .8); deadlamp(s, 0, 2.58, -8.6, 1.4, "x")
    for q in (-1, 1): s.box(q * 2.2 - .6, q * 2.2 + .6, 0, .9, -10.95, -10.55, "paint_olive2", .02); s.box(q * 2.2 - .62, q * 2.2 + .62, .9, .96, -10.97, -10.4, "iron", .01); [s.lathe((q * 2.2 - .4 + k * .27, .97, -10.7), (0, 1, 0), [(0, .07), (.02, .07), (.022, .055)], "glass_dark", 16) for k in range(4)]
    containers(s, [(-3.8, -2.4, 0, 1.1, 7.8, 9.6, "+x"), (-3.8, -2.6, 0, 1, 1, 2.4, "+x"), (1.2, 2.6, 0, 1.1, 8.4, 9.8, "-z"), (-4.5, -3.6, 0, 1.6, -5.9, -4.6, "+x"), (-4.5, -3.6, 0, 1.2, -3, -1.6, "+x"), (3.8, 4.5, 0, 1.8, -3, -1.6, "-x")], ("paint_ochre", "paint_olive2", "paint_ox", "vaultsteel", "vaultsteel", "paint_olive2"))
    desk(s, 0, -10.9, "paint_olive2"); recorder(s, 2.55, .6, -10, 1); vault(s, -1.2, -1, 0, 2.1, -4.4, -3.2); datapads(s, [(1.4, 0, -5.4), (-2.6, 0, -9), (.2, 0, 3)])
    drift(s, [(-2, 3, .6, 3.2, 1, 9), (-2, 2, .6, 2.2, -10, -7), (1.6, 3.6, .7, 2.2, -5, -2)], ("plate", "bolt", "can", "boot", "tool", "mug", "bolt"), 16); return s

# ---------------------------------------------------------------- the liner
PORTS = (-11, -9.2, -7.4, -5.6); SEATS = ((-2.9, -8.8), (2.9, -8.8), (-2.9, -5.4), (2.9, -5.4))
def liner():
    s = new("wreck1", 202); P = ("hull_pale",) * 24 + ("hull_rust",); R = ("rusty", "hull_rust", "hull_pale"); U, L = 2.9, -1.2; A = (-5.4, 5.4, -.7, 6.1, -16, -3); C = (-4.4, 5.8, -1.9, 4, 3.5, 18); win = (-2.6, 2.6, 3.9, 5, -16.1, -15)
    ports = [(*sorted((q * 4.6, q * 5.5)), .9, 1.9, z, z + 1.2) for q in (-1, 1) for z in PORTS]
    D = [(-3.4, 4.8, -.8, 3, 3.4, 4.2), (-.9, .9, 3, 5.2, -3.2, -2.9), (-2.4, -1.2, L, .9, 13.1, 13.3), (-.6, .6, U, 5, -10.4, -10.2), (1, 1.2, U, 5, -7.4, -6.2), (-4, 4, .2, 2.3, -3.2, -2.9), (2.2, 3.4, L, .9, 13.1, 13.3), (-.7, .7, 2.5, U, -6, -4.6), win] + ports
    shell(s, A, [win] + ports, P, ("+z",), .1); shell(s, C, [], P, ("-z",), .12); edges(s, A, "hull_d", .03); edges(s, C, "hull_d", .03)
    fairing(s, (-5.4, 5.4), "y", 5.0, 6.1, -16, -18.4, P); fairing(s, (-5.4, 5.4), "y", 0.8, -.7, -16, -18.4, P)
    for b in (A, C):   # a navy band with a gold line runs the length of her
        y = 2.7 if b is A else 1.5
        for q, x in ((-1, b[0]), (1, b[1])): z = b[4] + .05; [s.box(*sorted((x + q * .015, x + q * .035)), y - .34, y + .34, b[4] + (b[5] - b[4]) * k / 8 + .02, b[4] + (b[5] - b[4]) * (k + 1) / 8 - .02, "hull_navy", .006) for k in range(8) if s.r.random() < .88]; s.box(*sorted((x + q * .02, x + q * .042)), y - .42, y - .37, b[4], b[5], "hull_gold", .004)
    for q in (-1, 1):
        for z in PORTS:
            s.at = frame((q * 5.42, 0, 0), (0, 0, -q), (q, 0, 0)); e = sorted((-q * z, -q * (z + 1.2))); ring(s, e[0] - .08, e[1] + .08, .82, 1.98, .08, -.06, .07, "hull_gold", .01); off(s)
            if s.r.random() < .5: ragged(s, (q * 5.2, .93, z), (q * 5.2, .93, z + 1.2), (0, 1, 0), .5, ("glass_rail",), .25)
        for k, z in enumerate((-13.6, -8.5, -6)): s.box(*sorted((q * 5.4, q * 5.43)), 3.7, 4.5, z, z + .7, "port", .01)
    [s.box(x - .04, x + .04, 3.9, 5, -16.12, -15.95, "iron", .01) for x in (-2.55, -.87, .87, 2.55)]; ragged(s, (-2.6, 5, -16), (2.6, 5, -16), (0, -1, 0), .5, ("glass_rail",), .3)
    # the break: plating, decks and everything that ran through them, torn off
    def torn(b, z, d, decks):
        x0, x1, y0, y1 = b[:4]
        for a, c, curl in (((x0, y0, z), (x0, y1, z), (-1, 0, 0)), ((x1, y0, z), (x1, y1, z), (1, 0, 0)), ((x0, y0, z), (x1, y0, z), (0, -1, 0)), ((x0, y1, z), (x1, y1, z), (0, 1, 0))): ragged(s, a, c, (0, 0, d), .95, ("hull_pale", "hull_pale", "rusty"), 1.0, curl); e = V(((x0 + x1) / 2, (y0 + y1) / 2, z)); k = .9; ragged(s, e + (V(a) - e) * k, e + (V(c) - e) * k, (0, 0, d), .5, ("rusty",), .6)
        for y in decks: ragged(s, (x0 + .4, y, z), (x1 - .4, y, z), (0, 0, d), .7, ("rusty", "plate"), .8, (0, -1, 0)); [s.box(x - .05, x + .05, y - .12, y, *sorted((z, z + d * rnd(s, .2, 1.0))), "rusty", .006) for x in [x0 + .6 + i * .8 for i in range(int((x1 - x0 - 1) / .8) + 1)]]; [s.cyl((x, y - .2, z - d * .1), (x, y - .2 + rnd(s, -.1, .1), z + d * rnd(s, .2, .9)), s.r.choice((.03, .05, .08)), s.r.choice(("copper", "steel", "duct")), 10) for x in [rnd(s, x0 + .6, x1 - .6) for _ in range(7)]]; wires(s, [(rnd(s, x0 + .6, x1 - .6), y - .1, z + d * .1) for _ in range(8)], 10, .4, .018)
        for i in range(8): x = x0 if i % 2 else x1; s.box(x - .1, x + .1, y0 + (i // 2) * (y1 - y0) / 4 + .5, y0 + (i // 2) * (y1 - y0) / 4 + .62, *sorted((z - d * .02, z + d * rnd(s, .3, 1.2))), "rusty", .01)
    torn(A, -3, 1, (0, 2.75, 5.5)); torn(C, 3.5, -1, (-1.25, 3.4))
    cover = lambda b, z, q, holes: [s.box(r[0], r[1], r[2], r[3], *sorted((z, z + q * .012)), "scorch", 0) for r in cut([b], [(h[0], h[1], h[2], h[3]) for h in holes])]
    cover((-5.3, 5.3, -.6, 6), -3, 1, [D[1], D[5]]); cover((-4.3, 5.7, -1.8, 3.9), 3.5, -1, [D[0]]); ragged(s, (-4, .2, -2.95), (4, .2, -2.95), (0, 1, .4), .25, ("rusty",), .3); ragged(s, (-3.4, 3, 3.6), (4.8, 3, 3.6), (0, -1, -.3), .5, ("rusty",), .35); ragged(s, (4.8, -.8, 3.6), (4.8, 3, 3.6), (-1, 0, 0), .4, ("rusty",), .35)
    # engines at the stern, a torn mast above the bridge
    for x in (-.8, 2.2): s.lathe((x, 1.1, 18), (0, 0, 1), [(0, .6), (.2, .7), (.5, .5), (2.6, 1.2), (2.6, 1.1), (.6, .42), (.55, 0)], "nozzle", 30); s.lathe((x, 1.1, 18), (0, 0, 1), [(0, .9), (.15, .9), (.2, .7)], "hull_d", 30)
    s.tube([(0, 6.1, -12), (0, 8, -12.1), (.5, 9.2, -12.6)], .07, "steel", 10, .4); s.box(-1.2, 1.2, 6.1, 6.6, -14, -11, "hull_pale", .15); s.lathe((-2.6, 6.1, -9), (0, 1, 0), [(0, .9), (.1, .9), (.5, .7), (.75, .3), (.8, 0)], "hull_pale", 28)
    # inside: she was a good ship once
    fine = dict(wall="paint_cream2", dado="walnut", rib="brass", line="brass", door="walnut", floor="carpet_red", ceil="paint_cream2", miss=.08, pw=1.15, fs=2.3); crew = dict(wall="paint_cream2", dado="paint_teal", rib="iron", line="steel", door="paint_teal", floor="rubber_floor", ceil="paint_cream2", miss=.12, pw=.85); hold = dict(wall="paint_cool", dado="paint_teal", rib="rusty", line="hazard", door="iron", floor="deck_steel", ceil="corr", miss=.14, pw=1.15); safe = dict(wall="vaultsteel", dado="vaultsteel", rib="iron", line="brass", door="iron", floor="deck_steel", ceil="vaultsteel", miss=0, pw=1.2, odd=0); eng = dict(wall="plate", dado="paint_olive2", rib="rusty", line="hazard", door="iron", floor="deck_steel", ceil="rusty", miss=.2, pw=.9)
    for b, st in (((-4.6, 4.6, 0, 2.5, -12, -3.1), fine), ((-1, 1, U, 5.3, -10.2, -3.1), fine), ((-3.6, -.2, L, 1.4, 13.3, 17), safe), ((-3.4, 3.4, U, 5.4, -15, -10.4), crew), ((1.2, 4.6, U, 5.3, -9, -4.5), fine), ((-3.8, 5.2, L, 3.4, 4.1, 13.1), hold), ((.2, 5.2, L, 2.8, 13.3, 17.4), eng)): room(s, b, D, st)
    for q in (-1, 1):
        for z in PORTS:   # reveals through the hull, curtains still on their rails
            for y in (.9, 1.9): s.box(*sorted((q * 4.6, q * 5.4)), y - .012 if y > 1 else y, y if y > 1 else y + .012, z, z + 1.2, "brass", 0)
            s.cyl((q * 4.5, 2.1, z - .25), (q * 4.5, 2.1, z + 1.45), .014, "brass", 8); [s.soft(*sorted((q * 4.44, q * 4.55)), .6, 2.08, a, a + .22, "velvet", .03, .02, 8, .01) for a in (z - .22, z + 1.2) if s.r.random() < .7]
    for i, (x, z) in enumerate(SEATS):
        s.lathe((x, .72, z), (0, 1, 0), [(0, .58), (.01, .6), (.035, .6), (.04, .59)], "walnut", 36); s.lathe((x, 0, z), (0, 1, 0), [(0, .28), (.02, .28), (.05, .06), (.7, .05), (.72, .2)], "brass", 24); s.lathe((x, .76, z), (0, 1, 0), [(0, .07), (.02, .075), (.03, .03), (.1, .025)], "brass", 18); s.lathe((x, .86, z), (0, 1, 0), [(0, .05), (.06, .09), (.14, .07), (.15, .05)], "glass_frost", 18)
        for a in (0, 1, 2, 3):
            if (i * 4 + a) % 5 == 2: continue
            t = math.tau * a / 4 + .6; c, d = x + 0.86 * math.cos(t), z + .86 * math.sin(t); s.lathe((c, 0, d), (0, 1, 0), [(0, .17), (.015, .17), (.03, .025), (.4, .025)], "brass", 18); s.soft(c - .2, c + .2, .4, .48, d - .2, d + .2, "hide_teal", .03)
    s.box(-2.4, 2.4, 0, .98, -11.6, -11.05, "walnut", .02); s.box(-2.46, 2.46, .98, 1.05, -11.64, -10.95, "marble", .012); [s.box(-2.3 + i * .8, -1.6 + i * .8, .15, .85, -11.06, -11.03, "walnut", .015) for i in range(6)]; s.cyl((-2.3, .2, -10.95), (2.3, .2, -10.95), .02, "brass", 12); s.box(-3.4, -1.2, 0, 2.1, -12, -11.82, "walnut", .015)
    for y in (.6, 1.1, 1.6): s.box(-3.35, -1.25, y, y + .02, -11.84, -11.72, "brass", .003); [s.lathe((-3.2 + i * .2, y + .02, -11.78), (0, 1, 0), [(0, .03), (.005, .034), (.16, .034), (.2, .012), (.26, .012)], s.r.choice(("bottle_green", "bottle_amber", "bottle_clear", "bottle_red")), 12) for i in range(10) if s.r.random() < .55]
    s.lathe((0, 2.48, -8.6), (0, -1, 0), [(0, .1), (.05, .12), (.08, .03), (.3, .03)], "brass", 20); [s.lathe((.4 * math.cos(t), 2.1, -8.6 + .4 * math.sin(t)), (0, 1, 0), [(0, .03), (.04, .08), (.1, .06)], "glass_frost", 14) or s.tube([(0, 2.2, -8.6), (.25 * math.cos(t), 2.0, -8.6 + .25 * math.sin(t)), (.4 * math.cos(t), 2.1, -8.6 + .4 * math.sin(t))], .012, "brass", 8, .08) for t in [math.tau * k / 6 for k in range(6)]]
    for z in (-4.2, -8.6): deadlamp(s, 0, 5.28, z, .9)
    s.box(3.6, 4.6, U, U + .36, -9, -7, "walnut", .02); s.soft(3.64, 4.56, U + .36, U + .54, -8.96, -7.04, "mattress", .05); s.soft(3.62, 4.5, U + .46, U + .6, -8.4, -7.0, "velvet", .05, .03, 8, .012); s.soft(3.75, 4.4, U + .5, U + .64, -8.9, -8.5, "sheet", .05); s.box(1.5, 2.3, U + 1.2, U + 1.9, -8.96, -8.93, "mirror", .006); deadlamp(s, 2.9, 5.28, -6.6, .7)
    for q in (-1, 1): s.box(q * 2.25 - .8, q * 2.25 + .8, U, U + .85, -14.95, -14.4, "paint_teal", .02); s.box(q * 2.25 - .82, q * 2.25 + .82, U + .85, U + .91, -14.97, -14.3, "iron", .01); [s.lathe((q * 2.25 - .6 + k * .24, U + .91, -14.65), (0, 1, 0), [(0, .08), (.02, .08), (.022, .06)], "glass_dark", 16) for k in range(6)]
    deadlamp(s, 0, 5.38, -12.6, 1.6, "x"); pipes(s, 4.1, 13.1, -3.5, 3.0); pipes(s, 4.1, 13.1, 4.9, 3.0); [deadlamp(s, x, 3.38, z) for x in (-1.6, 2.6) for z in (6, 10)]; [s.box(-3.8, 5.2, 3.22, 3.38, z - .06, z + .06, "rusty", .01) for z in (5, 7.4, 9.8, 12.2)]
    s.box(-.2, 1.8, L, -.35, 10.6, 12, "paint_cool", .03); s.soft(-.1, 1.7, -.38, .0 - .3, 10.7, 11.9, "sacking", .04, .03)   # a baggage trolley under its cover
    s.box(.32, 1.98, L, -.2, 15.22, 17.36, "paint_olive2", .04); s.lathe((1.15, -.2, 16.3), (0, 1, 0), [(0, .6), (.1, .6), (.15, .45), (.9, .45), (1.0, .3), (1.0, 0)], "iron", 26); [s.tube([(1.15, .2 + k * .25, 16.3), (1.15 + .9, .25 + k * .25, 16.3 - .4 * k), (4.6, .3 + k * .25, 17.2)], .05, ("copper", "steel", "rusty")[k], 12, .2) for k in range(3)]
    containers(s, [(-3.7, -2.3, L, 1.1, 9, 10.8, "+x"), (3.7, 5.1, L, 1.1, 6, 7.4, "-x"), (4, 5.2, L, 1.1, 15.8, 17.2, "-x"), (-3.6, -2.7, L, 1.6, 14, 15.3, "+x"), (-3.6, -2.7, L, 1.2, 15.6, 17, "+x"), (3.9, 4.6, U, 1.8, -6.4, -5, "-x")], ("hide_oxblood", "paint_teal", "paint_olive2", "vaultsteel", "vaultsteel", "walnut"))
    desk(s, U, -14.9, "paint_teal"); recorder(s, 3.05, U + .6, -12.6, 1); vault(s, -2.4, -1.2, L, .9, 13.1, 13.3); datapads(s, [(1.6, U, -8.4), (-2.6, U, -13), (-.4, 0, -8)])
    drift(s, [(-3.5, 3.5, .8, 2.2, -10.5, -4), (-.7, .7, 3.2, 5, -9.5, -4), (-2, 3.5, -.6, 2.6, 5, 12), (-2, 2, 3.4, 5, -13.8, -11), (-3, 3, 0, 4, -2, 2.4)], ("chair", "bottle", "book", "mug", "plate", "bottle", "book", "plate"), 24); return s

# ---------------------------------------------------------------- the tanker
def tanker():
    s = new("wreck2", 203); P = ("hull_bone",) * 16 + ("hull_soot",); Q = ("hull_soot",) * 12 + ("hull_rust",) * 2; R = ("rusty", "hull_soot", "hull_rust"); A = (-3.4, 3.4, -.6, 3.1, -16.7, -6.4); N = (-1.4, 1.4, -.4, 2.8, -6.4, 5.8); C = (-3.6, 3.6, -1.1, 3.6, 5.8, 15); win = (-2.2, 2.2, 1.1, 2.1, -16.8, -16); side = (.9, 1.5, .3, 2.1, .4, 3.4)
    D = [side, (-.6, .6, .1, 2.1, -7.1, -6.9), (-.6, .6, 0, 2.1, 11, 11.2), (-.6, .6, 0, 2.1, -11.4, -11.2), (-.6, .6, .1, 2.1, 6.1, 6.3), win]; tube_ = (-1.4, 1.4, -.4, 2.8, -6.6, 6)
    shell(s, A, [win, tube_], P, (), .1); edges(s, A, "hull_d", .04); shell(s, N, [side], Q, ("+z", "-z"), .3, 1.4); shell(s, C, [tube_], Q, (), .2); edges(s, C, "hull_d", .04)
    [s.box(x - .05, x + .05, 1.1, 2.1, -16.82, -16.66, "iron", .01) for x in (-2.15, -.72, .72, 2.15)]; ragged(s, (-2.2, 1.12, -16.7), (2.2, 1.12, -16.7), (0, 1, 0), .4, ("glass_rail",), .3)
    def tank(x, z0, z1, mat, n=24):
        r, c = 2.95, V((x, 1.2, 0)); L = z1 - z0; s.lathe((x, 1.2, z0), (0, 0, 1), [(0, .3), (.06, 1.2), (.3, 2.2), (.7, 2.75), (1.1, r), (L - 1.1, r), (L - .7, 2.75), (L - .3, 2.2), (L - .06, 1.2), (L, .3)], mat, 40)
        for z in (z0 + 1.1, (z0 + z1) / 2, z1 - 1.1): s.lathe((x, 1.2, z - .07), (0, 0, 1), [(0, r), (0, r + .07), (.14, r + .07), (.14, r)], "hull_d", 40)
        q = 1 if x > 0 else -1; [s.box(*sorted((q * 1.4, q * 1.9)), y - .12, y + .12, z - .12, z + .12, "rusty", .02) for y in (.2, 2.2) for z in (z0 + 1.1, z1 - 1.1)]; s.tube([(x - q * 1.2, 1.2 + 2.7, z0 + 1.6), (x - q * 1.6, 4.4, z0 + 1.6), (q * .4, 4.2, z0 + 1.6), (q * .25, 3.6, z0 + 1.6)], .09, "copper", 12, .25); s.lathe((x, 1.2 + r, (z0 + z1) / 2 + .6), (0, 1, 0), [(0, .35), (.12, .35), (.14, .3), (.16, .3)], "hull_d", 20)
    tank(-4.7, -6, -.6, "hull_bone"); tank(-4.7, 0, 5.4, "hull_soot"); tank(4.7, -6, -.6, "hull_soot")
    # what is left of the fourth: its after end, and strips of its skin
    s.lathe((4.7, 1.2, 4.8), (0, 0, 1), [(-.4, 2.95), (-.4, 2.9), (0, 2.7), (.3, 2.2), (.5, 1.2), (.56, 0), (.6, 0), (.58, 1.2), (.4, 2.25), (.1, 2.75), (-.4, 2.96)], "hull_rust", 40); P4 = lambda t, z: V((4.7 + 2.93 * math.cos(t), 1.2 + 2.93 * math.sin(t), z))
    for i in range(40):
        a, b = math.tau * i / 40, math.tau * (i + 1) / 40; l = rnd(s, .2, 1.6) if abs(math.cos(a)) < .8 else rnd(s, .05, .4); o = V((math.cos(a), math.sin(a), 0)); K.slab(s, [P4(a, 4.45), P4(b, 4.45), P4(b, 4.45 - l * rnd(s, .6, 1)) + o * l * .35, P4(a, 4.45 - l) + o * l * .35], .02, s.r.choice(R), 0, 0)
    for i in range(7): t = math.tau * i / 7 + .3; s.tube([P4(t, 4.6), P4(t, 3.2) + V((math.cos(t), math.sin(t), 0)) * rnd(s, 0, .5), P4(t, 2.2) + V((math.cos(t), math.sin(t), 0)) * rnd(s, .3, 1.3)], .07, "rusty", 8, .3)
    mouth(s, (1.43, 1.2, 1.9), (0, 0, 1), (0, 1, 0), (1, 0, 0), 1.6, 1.0, .5, R, 30); [ragged(s, a, b, d, .25, R, .25, (-1, 0, 0)) for a, b, d in (((.95, .3, .4), (.95, .3, 3.4), (0, 1, 0)), ((.95, 2.1, .4), (.95, 2.1, 3.4), (0, -1, 0)))]; wires(s, [(1.5, 2.2, .8), (1.5, .4, 3), (1.5, 2.4, 2.6)], 8, .4, .02)
    # the truss above, with ladders and lamps; engines behind
    for x in (-.28, .28):
        for y in (3.22, 3.78): s.cyl((x, y, -6.4), (x, y, 5.8), .05, "rusty", 8)
    for i in range(15): z = -6.4 + i * .87; [s.cyl(a, b, .025, "rusty", 6) for a, b in (((-.28, 3.22, z), (.28, 3.22, z)), ((-.28, 3.78, z), (.28, 3.78, z)), ((-.28, 3.22, z), (-.28, 3.78, min(z + .87, 5.8))), ((.28, 3.78, z), (.28, 3.22, min(z + .87, 5.8))))]
    for x, y in ((-1.2, .2), (1.2, .2), (0, 2.1)): s.lathe((x, y, 15), (0, 0, 1), [(0, .9), (.2, .95), (.3, .6), (.7, .45), (2.8, 1.15), (2.8, 1.06), (.8, .38), (.75, 0)], "nozzle", 30)
    s.tube([(-2.4, 3.1, -14), (-2.4, 4.4, -14), (-2.6, 5.2, -13.6)], .05, "steel", 8, .3); s.box(.6, 2.6, 3.1, 3.5, -13, -10, "hull_bone", .1)
    # inside: soot, bare metal, and one clean end
    burnt = dict(wall="scorch", dado="scorch", rib="rusty", line="rusty", door="rusty", floor="deck_steel", ceil="scorch", miss=.42, pw=.75, odd=.25); half = dict(wall="paint_soot", dado="paint_ox", rib="iron", line="iron", door="iron", floor="deck_steel", ceil="scorch", miss=.2, pw=.8, odd=.15); ok = dict(wall="paint_cream2", dado="paint_ox", rib="iron", line="iron", door="iron", floor="rubber_floor", ceil="paint_soot", miss=.1, pw=.8); safe = dict(wall="vaultsteel", dado="vaultsteel", rib="iron", line="steel", door="iron", floor="deck_steel", ceil="vaultsteel", miss=0, pw=1.1, odd=0)
    for b, st in (((-.9, .9, .1, 2.3, -6.9, 6.1), burnt), ((-3, 3, -.5, 3, 6.3, 11), burnt), ((-2.2, 2.2, 0, 2.4, 11.2, 14.4), safe), ((-2.8, 2.8, 0, 2.5, -16, -11.4), ok), ((-2.8, 2.8, 0, 2.5, -11.2, -7.1), half)): room(s, b, D, st)
    for i in range(14): z = -6.4 + i * .93; ring_z(s, z) if not .2 < z < 3.6 else None
    pipes(s, -6.9, 6.1, -.78, 2.16, ("copper", "steel"), (.04, .025)); pipes(s, -6.9, .3, .78, 2.16, ("rusty",), (.05,)); wires(s, [(0, 2.2, -4), (0, 2.2, 1), (-.6, 1, 4), (0, 2.8, 8)], 10, .3)
    for x0, x1, z1 in ((-3, -1.8, 8.2), (1.8, 3, 8.6)):   # pumps
        m = (x0 + x1) / 2; s.box(x0, x1, -.5, -.3, 6.42, z1, "iron", .02); s.lathe((m, .35, 6.5), (0, 0, 1), [(0, .3), (.05, .5), (.9, .5), (.95, .35), (1.1, .35), (1.15, .45), (z1 - 6.55, .45), (z1 - 6.5, .25)], "paint_soot", 28); [s.box(m - .5, m + .5, -.32, .1, z, z + .12, "iron", .02) for z in (6.7, 7.2)]; s.tube([(m, .8, 7), (m, 1.4, 7), (m, 1.42, 7.6), (x0 if x0 < 0 else x1, 1.42, 7.6)], .11, "rusty", 14, .2); flange(s, (m, 1.0, 7), (0, 1, 0), .11); s.lathe((m, 1.5, 7.3), (0, 1, 0), [(0, .02), (.1, .02)], "steel", 8)
    s.box(-2.8, -2.1, 0, .89, -11.1, -9.2, "paint_soot", .015); s.box(-2.82, -2.06, .89, .95, -11.12, -9.18, "steel", .01); [s.lathe((-2.45, .95, z), (0, 1, 0), [(0, .13), (.12, .14), (.13, .12)], "iron", 18) for z in (-10.7, -10.1)]; deadlamp(s, 0, 2.48, -9.2, 1.2, "x"); deadlamp(s, 0, 2.48, -13.6, 1.4, "x"); deadlamp(s, 0, 2.98, 8.6, 1.4, "x")
    for q in (-1, 1): s.box(q * 1.95 - .8, q * 1.95 + .8, 0, .85, -15.95, -15.4, "paint_ox", .02); s.box(q * 1.95 - .82, q * 1.95 + .82, .85, .91, -15.97, -15.3, "iron", .01); [s.lathe((q * 1.95 - .6 + k * .24, .91, -15.65), (0, 1, 0), [(0, .08), (.02, .08), (.022, .06)], "glass_dark", 16) for k in range(6)]
    containers(s, [(-3, -1.6, -.5, 1.1, 8.8, 10.6, "+x"), (-2.8, -1.6, 0, 1, -8.7, -7.3, "+x"), (1.7, 3, -.5, 1.1, 9.4, 10.8, "-x"), (-2.2, -1.3, 0, 1.6, 11.8, 13.1, "+x"), (1.3, 2.2, 0, 1.2, 12.2, 13.6, "-x"), (2.1, 2.8, 0, 1.8, -10.6, -9.2, "-x")], ("paint_soot", "paint_ox", "paint_soot", "vaultsteel", "vaultsteel", "paint_ox"))
    desk(s, 0, -15.9, "paint_ox"); recorder(s, 2.45, .6, -13.8, 1); vault(s, -.6, .6, 0, 2.1, 11, 11.2); datapads(s, [(-1, 0, -9.6), (-2.1, 0, -13), (-.7, .1, -3)])
    drift(s, [(-.6, .6, .5, 2, -6, 5.5), (-1.4, 1.4, 0, 2.4, 7, 10.4), (-1.8, 1.8, .6, 2.2, -10.5, -8), (-1.8, 1.8, .6, 2.2, -15, -12)], ("plate", "bolt", "can", "tool", "boot", "mug", "plate"), 18); return s
def ring_z(s, z):
    """One of the hoops that hold the spine together."""
    for a, b, c, d in ((-.9, -.82, .1, 2.3), (.82, .9, .1, 2.3), (-.9, .9, 2.22, 2.3)): s.box(a, b, c, d, z - .04, z + .04, "rusty", .008)
def debris():
    """What a ship sheds coming down on the ground: torn hull plates, a buckled girder, part of a tank, a cable loom, a ribbed panel, a bell from a thruster, brackets. Each piece is a node (deb0 to deb7) lying on y = 0 round its own origin; the client strews them along the scar (client/src/WreckView.cs)."""
    s = Set("crash_debris", 291); s.limit, s.reach = 1.2, .8
    def piece(i): s.node(f"deb{i}", (0, 0, 0)); s.at = I
    piece(0)   # a torn hull plate, folded along a seam
    K.slab(s, [(-1.3, 0.02, -0.7), (0.1, 0.02, -0.8), (0.0, 0.02, 0.75), (-1.2, 0.02, 0.6)], .03, "hull_rust", 0, 0); K.slab(s, [(0.1, 0.02, -0.8), (0.9, 0.38, -0.6), (0.8, 0.42, 0.55), (0.0, 0.02, 0.75)], .03, "hull_soot", 0, 0)
    for z in (-0.5, 0.0, 0.5): s.box(-1.1, -0.95, 0.04, 0.12, z - 0.04, z + 0.04, "iron", .006)
    piece(1)   # a smaller plate, scorched
    K.slab(s, [(-0.6, 0.02, -0.4), (0.55, 0.05, -0.35), (0.6, 0.02, 0.45), (-0.5, 0.08, 0.38)], .025, "hull_soot", 0, 0)
    piece(2)   # a girder, buckled in the middle
    for a, b, rot in ((-1.6, 0.0, 0.0), (0.0, 1.5, 0.22)):
        s.at = Matrix.Rotation(rot, 4, "Z"); s.box(a, b, 0.0, 0.03, -0.11, 0.11, "rusty", .004); s.box(a, b, 0.25, 0.28, -0.11, 0.11, "rusty", .004); s.box(a, b, 0.03, 0.25, -0.012, 0.012, "rusty", .002)
    s.at = I
    piece(3)   # the end of a tank, split
    s.lathe((0, 0.42, 0), (1, 0, 0), [(-0.7, 0.4), (-0.6, 0.42), (0.5, 0.42), (0.55, 0.38)], "hull_pale", 20); s.lathe((-0.72, 0.42, 0), (1, 0, 0), [(0, 0.0), (0.05, 0.3), (0.08, 0.4)], "hull_pale", 20); s.lathe((0.1, 0.42, 0), (1, 0, 0), [(-0.08, 0.425), (0.08, 0.425)], "hazard", 20)
    piece(4)   # a loom of cable torn out with its ties
    for k, m in enumerate(("copper", "rubber", "cable_blue", "rubber", "paint_signal")): o = (k - 2) * 0.03; s.tube([(-1.0, 0.03, o), (-0.5, 0.06, o + 0.15), (0.0, 0.03, o - 0.1), (0.4, 0.1 + k * 0.02, o + 0.2), (0.7, 0.03, o + 0.05)], 0.014, m, 8, 0.12)
    for x in (-0.6, 0.1): s.lathe((x, 0.05, 0.0), (1, 0, 0), [(-0.02, 0.07), (0.02, 0.07)], "plastic", 10)
    piece(5)   # a ribbed panel off the inside of the hull
    s.box(-0.7, 0.7, 0.0, 0.03, -0.45, 0.45, "hull_d", .006)
    for x in (-0.5, -0.15, 0.2, 0.55): s.box(x - 0.025, x + 0.025, 0.03, 0.12, -0.45, 0.45, "iron", .004)
    piece(6)   # a thruster bell, on its side
    s.lathe((0, 0.3, 0), (0, 0, 1), [(-0.35, 0.12), (-0.2, 0.14), (0.0, 0.2), (0.25, 0.3), (0.4, 0.33)], "iron", 22); s.lathe((0, 0.3, -0.35), (0, 0, 1), [(-0.12, 0.13), (0, 0.13)], "scorch", 18)
    piece(7)   # brackets and a few bolts
    for k in range(5): x, z = (k * 0.37) % 1.0 - 0.5, (k * 0.61) % 1.0 - 0.5; s.box(x - 0.08, x + 0.08, 0.0, 0.02, z - 0.05, z + 0.05, "steel", .003); s.box(x - 0.08, x - 0.06, 0.02, 0.12, z - 0.05, z + 0.05, "steel", .003)
    s.node("body"); return s

ALL = {"crash_debris": debris, "wreck0": hauler, "wreck1": liner, "wreck2": tanker}; ROOMS = {"wreck0", "wreck1", "wreck2"}
