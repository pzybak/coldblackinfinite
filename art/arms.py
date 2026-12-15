"""Firearms: the Kessler-Vance service pistol, held and as an inventory picture, and its rounds.
The held pistol points along -z with the top of the grip at the origin, like the other hand tools; the client draws it at 0.3 scale, close to the eye."""
from salvage import *
import salvage as SV

def pistol(held=True):
    """A plain, heavy service pistol: flat-sided slide, polymer frame with a lamp under the barrel, and a count of rounds left on the back of the slide."""
    s = new("hand_pistol", 700, .12); s.limit = 9; z = (0, 0, -1)
    s.node("slide", (0, .016, 0))
    s.bar([(.05, 0), (-.152, 0), (-.152, .025), (-.146, .033), (.044, .033), (.05, .027)], -.0135, .0135, "paint_slate", .0015)
    for i in range(6): q = .046 - i * .006; s.box(-.0139, .0139, .006, .029, q - .0018, q, "iron", 0)   # grip grooves at the back of the slide
    for i in range(4): q = -.118 - i * .006; s.box(-.0139, .0139, .01, .027, q - .0016, q, "iron", 0)
    s.box(-.014, -.0136, .012, .016, -.1, .01, "paint_signal", 0)   # maker's stripe
    s.box(-.0022, .0022, .033, .039, -.145, -.138, "steel", .0006); [s.box(x - .002, x + .002, .033, .04, .038, .044, "steel", .0006) for x in (-.0045, .0045)]   # sights
    s.box(.0135, .0141, .018, .03, -.045, -.012, "void", 0)   # ejection port, on the right
    s.node("readout", (0, .018, .0505)); s.box(-.0095, .0095, .009, .025, .05, .0515, "void", .0006)
    s.node("body")
    s.lathe((0, .016, -.152), z, [(0, .0068), (.006, .0068), (.006, .0042), (.004, 0)], "steel", 24); s.lathe((0, .016, -.1585), (0, 0, 1), [(0, .0036), (.004, .0036)], "void", 16)
    s.bar([(.046, 0), (-.13, 0), (-.13, -.012), (-.122, -.022), (-.004, -.022), (.012, -.03), (.046, -.03)], -.0125, .0125, "plastic", .002)
    s.box(-.0128, .0128, -.034, -.021, -.13, -.078, "paint_slate", .002); s.lathe((0, -.0275, -.13), z, [(0, .0052), (.0012, .0052), (.0012, 0)], "glow_lamp_cold", 18)   # lamp under the barrel
    s.tube([(0, -.022, -.004), (0, -.05, -.012), (0, -.053, -.046), (0, -.034, -.064), (0, -.022, -.068)], .0034, "plastic", 8, .012)
    s.box(-.0028, .0028, -.043, -.022, -.02, -.013, "steel", .001)   # the trigger: a reach a hand can make
    s.bar([(.046, -.03), (.004, -.03), (.02, -.118), (.064, -.118), (.064, -.106), (.05, -.03)], -.0145, .0145, "rubber", .0095, seg=5)   # rounded front and back, as a hand wants
    for q in (-1, 1): s.bar([(.04, -.04), (.014, -.04), (.026, -.104), (.054, -.104)], *sorted((q * .0145, q * .0158)), "hide_black", .002)   # grip panels
    s.box(.0135, .0158, .002, .008, -.06, -.04, "steel", .001)   # slide release
    s.node("mag", (0, -.118, .042))   # the magazine: its base plate shows under the grip, the rest drops out to reload
    s.bar([(.064, -.118), (.018, -.118), (.016, -.13), (.068, -.13)], -.0152, .0152, "steel", .002); s.bar([(.058, -.118), (.023, -.118), (.008, -.036), (.045, -.036)], -.0105, .0105, "paint_slate", .0015)
    for i in range(3): s.box(-.0108, -.0104, -.1 + i * .02, -.094 + i * .02, .03, .04, "brass", 0)   # witness holes
    s.lathe((0, -.041, .03), (0, 0, -1), [(0, .0046), (.012, .0046), (.019, 0)], "copper", 12)   # the top round
    if held: grip(s)
    s.node("body")
    return s

# ---------------------------------------------------------------- two hands on the grip
import hand as HD
def solid(round_=.0095):
    """The pistol as a distance field, near enough for fingers to close on: slide, frame, grip and panels, magazine base, lamp, trigger guard and trigger."""
    parts = [HD.bar([(.05, 0), (-.152, 0), (-.152, .025), (-.146, .033), (.044, .033), (.05, .027)], -.0135, .0135),
             HD.bar([(.046, 0), (-.13, 0), (-.13, -.012), (-.122, -.022), (-.004, -.022), (.012, -.03), (.046, -.03)], -.0125, .0125),
             HD.bar([(.046, -.03), (.004, -.03), (.02, -.118), (.064, -.118), (.064, -.106), (.05, -.03)], -.0145, .0145, round_),
             HD.bar([(.04, -.04), (.014, -.04), (.026, -.104), (.054, -.104)], -.0158, .0158),
             HD.bar([(.064, -.118), (.018, -.118), (.016, -.13), (.068, -.13)], -.0152, .0152),
             HD.bar([(-.078, -.021), (-.13, -.021), (-.13, -.034), (-.078, -.034)], -.0128, .0128),
             HD.bar([(-.013, -.022), (-.02, -.022), (-.02, -.043), (-.013, -.043)], -.0028, .0028)]
    g = [(0, -.022, -.004), (0, -.05, -.012), (0, -.053, -.046), (0, -.034, -.064), (0, -.022, -.068)]
    parts += [cap(g[i], g[i + 1], .0034) for i in range(4)]
    def f(P):
        d = parts[0](P)
        for q in parts[1:]: d = np.minimum(d, q(P))
        return d
    return f
def fit(h, params, cost, steps=(.2, .1, .05, .025, .012), lim=None):
    """Coordinate descent on a few joint angles, each kept within what the joint can do."""
    for st in steps:
        better = True
        while better:
            better = False
            for i in range(len(params)):
                for d in (st, -st):
                    c0 = cost(); params[i] += d
                    if (lim is None or lim[i][0] <= params[i] <= lim[i][1]) and cost() < c0 - 1e-9: better = True
                    else: params[i] -= d
    return params
def thumb_to(h, G, tip, ip, clear=.0008):
    """Lays a thumb so its tip and last joint come near these points without entering G."""
    def cost():
        tp, tr, _ = h.thumb_(); W = [h.w(p) for p in tp]; segs = [(W[i], W[i + 1], *tr[i]) for i in range(3)]
        return np.sum((W[3] - tip) ** 2) + np.sum((W[2] - ip) ** 2) + 4e4 * max(0, clear - h.gap(G, segs)) ** 2
    import itertools; best = None
    for q in itertools.product(*[np.linspace(a, b, n) for (a, b), n in zip(THUMB_LIMITS, (6, 6, 6, 3, 3))]):
        h.thumb[:] = q; c = cost()
        if best is None or c < best[0]: best = (c, list(q))
    h.thumb[:] = best[1]; fit(h, h.thumb, cost, lim=THUMB_LIMITS)
THUMB_LIMITS = ((-.7, .9), (-.5, 1.0), (-1.6, .8), (-.15, 1.1), (-.35, 1.3))   # swing out, swing across, roll, knuckle, last joint
def hands_on_grip():
    """Thumbs-forward. The shooting hand high on the back strap, the strap in the web of the hand, its fingers closed round the front under the guard and the first finger's pad on the trigger.
    The support hand's heel fills the left panel, its fingers close over the shooting hand's fingers, and both thumbs lie forward along the left of the frame, one above the other."""
    G = solid(); R = HD.Hand(1); L = HD.Hand(-1); R.k = L.k = .94   # a medium glove
    R.cup = .5
    rp = [(HD.FINGERS["index"][1], (.031, -.048, .029), 3), (HD.FINGERS["middle"][1], (.034, -.066, .039), 1), (HD.FINGERS["little"][1], (.032, -.099, .056), 1), ((0, 0, 0), (-.012, -.062, .12), 1)]; R.place(rp); print('  settle', R.settle(G))
    R.spread.update(ring=-.05, little=-.12)   # a closing hand's fingers come together, not fanned
    for n in ("middle", "ring", "little"): R.close(n, G)
    # the trigger finger: clear of the frame at its middle joint, the last joint just past the trigger's corner, the pad on its face
    aim = (A((.0235, -.04, .0005)), A((.0128, -.038, -.0218)), A((-.001, -.037, -.0285)))
    def trig(free=False):
        q = tf; R.flex["index"] = q[:3]; R.spread["index"] = q[3]; pts = R.finger("index")[0]
        c = sum(np.sum((R.w(p) - t) ** 2) for p, t in zip((pts[1], pts[2], pts[2] + (pts[3] - pts[2]) * .55), aim))
        return c if free else c + 4e4 * max(0, .0003 - R.gap(G, R.segs("index"))) ** 2
    tf = [0, .5, .5, -.2]; fit(R, tf, lambda: trig(True)); fit(R, tf, trig); trig()
    thumb_to(R, G, A((-.024, -.012, -.014)), A((-.025, -.016, .014)))
    GR = R.sdf(); GG = lambda P: np.minimum(G(P), GR(P))
    L.cup = .3
    lp = [(HD.FINGERS["index"][1], (-.045, -.068, .006), 2), (HD.FINGERS["little"][1], (-.041, -.111, .02), 1), ((.035, -.014, -.024), (-.032, -.064, .05), 1), ((0, 0, 0), (-.068, -.08, .098), 1)]; L.place(lp)
    for n in HD.FINGERS: L.close(n, GG)
    thumb_to(L, GG, A((-.029, -.044, .002)), A((-.034, -.05, .024)))
    return R, L, G
def sleeve(s, W, E):
    W, E = A(W, float), A(E, float); u = (E - W) / np.linalg.norm(E - W); a, b = W + u * .04, W + u * .42
    mesh(s, cap(W - u * .005, W + u * .05, .033, .037), W - .08, W + .1, "suit_glove", .0055)   # cuff of the glove
    f = bunch(cap(a, b, .042, .055), a, b, .004, .045, (.1, .4, .7), .25, 1); mesh(s, f, np.minimum(a, b) - .09, np.maximum(a, b) + .09, "suit_cloth", .0075)
FOREARM = {"arms": (-.7, .58, .42), "arml": (-.85, .42, .3)}   # each forearm leaves its wrist as a wrist can bend: back of the hand up a little, towards the little finger a little
def grip(s):
    """The shooting hand is "arms", fixed to the gun; the support hand is "arml", turning at its wrist, so it can let go to reload.
    Each forearm runs from its wrist as that wrist can bend, so the right arm comes in from the right and the left from the left."""
    R, L, _ = hands_on_grip(); G = solid(.003); GR = R.surface(G); GG = lambda P: np.minimum(G(P), GR(P))
    for n, h, ob in (("arms", R, G), ("arml", L, GG)):
        W = h.wrist(); d = A(FOREARM[n]) / np.linalg.norm(FOREARM[n]); E = h.w(d * .3 / h.k); u = (E - W) / np.linalg.norm(E - W)
        s.node(n, (0, 0, 0) if n == "arms" else tuple(W))
        hs = h.surface(ob); mesh(s, lambda P: -smin(-smin(hs(P), cap(W - u * .004, W + u * .05, .0185, .021)(P), .012), ob(P) - .0003, .0015), (-.12, -.21, -.1), (.1, .03, .2), "suit_glove", .0022); sleeve(s, W + u * .035, E)
def clearance():
    """Where the hands come inside the gun or each other: printed, so a pose that clips is seen at once."""
    g = pistol(False); R, L, _ = hands_on_grip(); G = solid(.003); r = R.surface(G); l = L.surface(lambda P: np.minimum(G(P), r(P))); pts = []
    for n, c in g.nodes.items():
        vs = c["v"]; pts += [tuple(v) for v in vs]; pts += [tuple(sum((vs[i] for i in f), V((0, 0, 0))) / len(f)) for f in c["f"]]
    P = A(pts, float)
    for name, f in (("right", r), ("left", l)):
        d = f(P); bad = P[d < -.0005]; print(f"  {name} hand inside the gun at {len(bad)} points, deepest {-d.min() * 1000:.1f} mm" + (f", e.g. {np.round(bad[:4], 3).tolist()}" if len(bad) else ""))
    g3 = np.stack(np.meshgrid(*[np.arange(lo, hi, .0015) for lo, hi in ((-.09, .07), (-.17, .01), (-.08, .16))], indexing="ij"), -1).reshape(-1, 3); both = g3[(r(g3) < -.0005) & (l(g3) < -.0005)]
    print(f"  the hands overlap at {len(both)} points" + (f", around {np.round(both.mean(0), 3).tolist()}" if len(both) else ""))
    for n, h in (("right", R), ("left", L)): print(" ", n, {k: np.round(v, 2).tolist() for k, v in h.flex.items()}, "thumb", np.round(h.thumb, 2).tolist(), "wrist", np.round(h.wrist(), 3).tolist())

def pistol_(s, r): paste(s, pistol(False), Matrix.Translation((0, .53, 0)) @ Matrix.Rotation(-math.pi / 2, 4, "Y") @ Matrix.Scale(4.2, 4))
def rounds(s, r):
    """A card box of rounds with its lid off and a few standing loose."""
    s.box(-.34, .34, 0, .26, -.22, .22, "paint_slate", .01); s.box(-.32, .32, .25, .262, -.2, .2, "void", 0); s.box(-.345, .345, .1, .2, .222, .226, "paint_signal", 0)
    for i in range(7):
        for j in range(5):
            if (i * 5 + j) % 7 == 3: continue
            x, y = -.27 + i * .09, -.16 + j * .08; s.lathe((x, .2, y), Y, [(0, .028), (.12, .028), (.13, .024), (.15, .018), (.18, 0)], "brass" if (i + j) % 3 else "copper", 16)
    for k, (x, y, a) in enumerate(((.46, .1, .3), (.5, -.12, 1.4), (.38, -.3, 2.2))): at(s, (x, .03, y), a, math.pi / 2); s.lathe((0, -.09, 0), Y, [(0, .028), (.12, .028), (.13, .024), (.15, .018), (.18, 0)], "brass", 16); home(s)
IT = dict(pistol=pistol_, rounds=rounds)
ALL = {"hand_pistol": pistol, **{"item_" + k: I_(k, 710 + i, f) for i, (k, f) in enumerate(IT.items())}}
