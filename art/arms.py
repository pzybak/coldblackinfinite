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
    s.box(-.0141, -.0135, .018, .03, -.045, -.012, "void", 0)   # ejection port
    s.node("readout", (0, .018, .0505)); s.box(-.0095, .0095, .009, .025, .05, .0515, "void", .0006)
    s.node("body")
    s.lathe((0, .016, -.152), z, [(0, .0068), (.006, .0068), (.006, .0042), (.004, 0)], "steel", 24); s.lathe((0, .016, -.1585), (0, 0, 1), [(0, .0036), (.004, .0036)], "void", 16)
    s.bar([(.046, 0), (-.13, 0), (-.13, -.012), (-.122, -.022), (-.004, -.022), (.012, -.03), (.046, -.03)], -.0125, .0125, "plastic", .002)
    s.box(-.0128, .0128, -.034, -.021, -.13, -.078, "paint_slate", .002); s.lathe((0, -.0275, -.13), z, [(0, .0052), (.0012, .0052), (.0012, 0)], "glow_lamp_cold", 18)   # lamp under the barrel
    s.tube([(0, -.022, -.004), (0, -.05, -.012), (0, -.053, -.046), (0, -.034, -.064), (0, -.022, -.068)], .0034, "plastic", 8, .012)
    s.box(-.0028, .0028, -.043, -.022, -.031, -.024, "steel", .001)
    s.bar([(.046, -.03), (.004, -.03), (.02, -.118), (.064, -.118), (.064, -.106), (.05, -.03)], -.0145, .0145, "rubber", .004)
    for q in (-1, 1): s.bar([(.04, -.04), (.014, -.04), (.026, -.104), (.054, -.104)], *sorted((q * .0145, q * .0158)), "hide_black", .002)   # grip panels
    s.bar([(.02, -.118), (.066, -.118), (.066, -.126), (.02, -.126)], -.015, .015, "steel", .002)
    s.box(.0135, .0158, .002, .008, -.06, -.04, "steel", .001)   # slide release
    if held:
        s.node("arms"); gloves_t(s, (dict(q=1, wr=(.032, -.088, .07), el=(.13, -.2, .36)), dict(q=-1, wr=(-.042, -.104, .058), el=(-.21, -.23, .3)))); s.node("body")
    return s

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
