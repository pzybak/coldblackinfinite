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
    s.box(-.0028, .0028, -.043, -.022, -.031, -.024, "steel", .001)
    s.bar([(.046, -.03), (.004, -.03), (.02, -.118), (.064, -.118), (.064, -.106), (.05, -.03)], -.0145, .0145, "rubber", .004)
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
# The grip, as built above: its front edge runs from z .004 at the frame (y -.03) to z .02 at the base (y -.118), its back from .05 to .064, and it is .032 wide.
def front(y): return .004 + .016 * (-.03 - y) / .088
def back(y): return .05 + .014 * (-.03 - y) / .088
RAKE = math.atan2(.016, .088)
def finger(pts, r0, r1):
    """A finger through its joints, knuckle to tip, thinning as it goes."""
    n = len(pts) - 1; return [cap(pts[i], pts[i + 1], r0 + (r1 - r0) * i / n, r0 + (r1 - r0) * (i + 1) / n) for i in range(n)]
def palm(c, h):
    """A palm standing along the grip, leaning back with it: two soft lobes, the knuckle end fuller than the heel."""
    c, h = A(c, float), A(h, float); t = math.tan(RAKE); return U(*[ell(c + (0, dy, -dy * t), h * (1, .62, k)) for dy, k in ((h[1] * .42, 1.08), (-h[1] * .42, .94))], k=.012)
def hands_on_grip():
    """Thumbs-forward: the shooting hand high on the back of the grip, its trigger finger through the guard; the support hand over the shooting hand's fingers, and both thumbs along the left side of the frame, one above the other."""
    R, L = [], []
    # shooting hand (right): palm on the right panel, three fingers round the front under the guard, the first on the trigger
    R.append(palm((.03, -.074, (front(-.074) + back(-.074)) / 2 + .002), (.0125, .042, .028)))
    R.append(U(ell((.012, -.05, .066), (.026, .02, .0135)), cap((.03, -.046, .062), (.034, -.085, .07), .014, .018), k=.014))   # the web and the back of the hand, high round the back strap
    R.append(ell((-.0275, -.045, .044), (.0095, .018, .017)))                                     # the pad of the thumb, on the left panel
    for y, k in ((-.066, 1), (-.084, .96), (-.102, .88)):
        z = front(y); R += finger([(.03, y, z + .012), (.017, y - .002, z - .013), (-.006, y - .003, z - .016), (-.022, y - .004, z - .002)], .0092 * k, .0078 * k)
    R += finger([(.029, -.034, .01), (.021, -.034, -.019), (.009, -.035, -.041), (-.004, -.036, -.047)], .0088, .0074)   # on the trigger
    R += finger([(-.029, -.046, .05), (-.0285, -.026, .038), (-.028, -.011, .014), (-.027, -.006, -.01)], .0115, .009)     # thumb, forward along the left of the frame
    R.append(cap((.037, -.09, .072), (.036, -.112, .094), .02, .023))                          # heel and wrist
    # support hand (left): heel against the left panel, fingers over the shooting hand's fingers, index pressed under the guard
    L.append(palm((-.051, -.092, (front(-.092) + back(-.092)) / 2 + .004), (.0125, .034, .027)))
    for y, k in ((-.068, 1), (-.086, .97), (-.104, .9), (-.12, .78)):
        z = front(y); L += finger([(-.048, y, z + .006), (-.03, y - .001, z - .032), (.008, y - .002, z - .042), (.03, y - .003, z - .034)], .0092 * k, .0078 * k)
    L += finger([(-.056, -.082, .046), (-.045, -.06, .028), (-.033, -.041, -.002), (-.028, -.035, -.03)], .0115, .0088)    # thumb, under the shooting thumb
    L.append(cap((-.048, -.105, .045), (-.055, -.125, .07), .022, .024))
    return U(*R, k=.009), U(*L, k=.009)
def sleeve(s, W, E):
    W, E = A(W, float), A(E, float); u = (E - W) / np.linalg.norm(E - W); a, b = W + u * .04, W + u * .42
    mesh(s, cap(W - u * .005, W + u * .05, .033, .037), W - .08, W + .1, "suit_glove", .0055)   # cuff of the glove
    f = bunch(cap(a, b, .042, .055), a, b, .004, .045, (.1, .4, .7), .25, 1); mesh(s, f, np.minimum(a, b) - .09, np.maximum(a, b) + .09, "suit_cloth", .0075)
def grip(s):
    """The shooting hand is "arms", fixed to the gun; the support hand is "arml", turning at its wrist, so it can let go to reload."""
    r, l = hands_on_grip()
    for n, f, w, e in (("arms", r, (.036, -.112, .094), (.12, -.25, .42)), ("arml", l, (-.055, -.125, .07), (-.2, -.27, .37))):
        s.node(n, (0, 0, 0) if n == "arms" else w); W = A(w, float); mesh(s, U(f, cap(W, W + (A(e, float) - W) * .12, .027, .031), k=.016), (-.1, -.16, -.08), (.09, .03, .14), "suit_glove", .0024); sleeve(s, W, e)
def clearance():
    """Where the hands come within a millimetre of the gun or of each other: printed, so a pose that clips is seen at once."""
    g = pistol(False); r, l = hands_on_grip(); pts = []
    for n, c in g.nodes.items():
        o = c["o"]; vs = c["v"]; pts += [tuple(v) for v in vs]; pts += [tuple(sum((vs[i] for i in f), V((0, 0, 0))) / len(f)) for f in c["f"]]
    P = A(pts, float)
    for name, f in (("right", r), ("left", l)):
        d = f(P); bad = P[d < -.0005]; print(f"  {name} hand inside the gun at {len(bad)} points, deepest {-d.min() * 1000:.1f} mm" + (f", e.g. {np.round(bad[:4], 3).tolist()}" if len(bad) else ""))
    g3 = np.stack(np.meshgrid(*[np.arange(lo, hi, .0015) for lo, hi in ((-.08, .06), (-.14, .01), (-.07, .11))], indexing="ij"), -1).reshape(-1, 3); both = g3[(r(g3) < 0) & (l(g3) < 0)]
    print(f"  the hands overlap at {len(both)} points" + (f", around {np.round(both.mean(0), 3).tolist()}" if len(both) else ""))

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
