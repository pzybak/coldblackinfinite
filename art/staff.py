"""What the people of the stations hold (client/src/People.cs, sim/Trades.cs). Each stands with its grip at the origin, as somebody looking along -z holds it."""
from station import *

def pad():
    """A slate held in both hands, its screen up towards the face."""
    s = Set("staff_pad", 811); s.limit = 9; s.at = frame((0, 0, 0), (1, 0, 0), (0, math.sin(1.0), math.cos(1.0))); s.soft(-.115, .115, -.08, .08, -.009, .007, "rubber", .012, .004, 4); s.box(-.1, .1, -.064, .066, .0065, .0078, "pad_screen2", 0)
    for q in (-1, 1): s.soft(q * .112 - .008, q * .112 + .008, -.05, .05, -.012, .01, "hide_black", .004, .003, 3)
    s.cyl((-.06, .086, 0), (-.06, .078, 0), .004, "steel", 10); s.at = I; return s
def rod():
    """A furnace rod: from the right hand down across the body, its hook burnt."""
    s = Set("staff_rod", 812); s.limit = 9; d = V((-.62, .7, -.35)).normalized(); s.cyl(-d * .75, d * .8, .0105, "iron", 12); s.cyl(-d * .75, -d * .5, .015, "hide_tan", 12); s.lathe(d * .8, d, [(0, .0105), (.02, .026), (.05, .026), (.06, .01)], "iron", 12); return s
def tray():
    """Seedlings in a shallow tray, held by its ends."""
    s = Set("staff_tray", 813); s.limit = 9; w, d, h = .2, .13, .055
    s.box(-w, w, 0, .006, -d, d, "plastic", .002); [s.box(q * w - .005, q * w + .005, 0, h, -d, d, "plastic", .002) for q in (-1, 1)]; [s.box(-w, w, 0, h, q * d - .005, q * d + .005, "plastic", .002) for q in (-1, 1)]; s.box(-w + .006, w - .006, .006, h - .014, -d + .006, d - .006, "sacking", 0)
    for i in range(5):
        for k in range(3):
            p = V((-.15 + i * .075, h - .014, -.08 + k * .08))
            for _ in range(5): a = s.r.uniform(0, 6.3); blade(s, p, (math.cos(a) * .5, 1, math.sin(a) * .5), s.r.uniform(.06, .13), .022, .5, "leaf" if _ % 2 else "leaf_pale", 4)
    return s
def mug():
    s = Set("staff_mug", 814); s.limit = 9; s.lathe((0, -.045, 0), (0, 1, 0), [(0, 0), (0, .034), (.004, .038), (.09, .04), (.092, .038), (.09, .036), (.012, .034), (.012, 0)], "steel", 28); s.lathe((0, .03, 0), (0, 1, 0), [(0, .0365), (.0005, 0)], "hide_oxblood", 24)
    s.tube([(.036, .03, 0), (.066, .026, 0), (.066, -.02, 0), (.036, -.026, 0)], .0045, "steel", 8, .02); return s
def key():
    """A long spanner."""
    s = Set("staff_key", 815); s.limit = 9; s.at = frame((0, 0, 0), (1, 0, 0), (0, .35, 1)); s.box(-.011, .011, -.06, .2, -.005, .005, "steel", .003); s.lathe((0, -.075, -.007), (0, 0, 1), [(0, .012), (0, .023), (.014, .023), (.014, .012), (0, .012)], "steel", 24)
    for q in (-1, 1): s.box(q * .019 - .009, q * .019 + .009, .195, .255, -.007, .007, "steel", .003)
    s.box(-.028, .028, .185, .215, -.007, .007, "steel", .003); s.at = I; return s
def gun():
    """A paint gun: grip, pot below, nozzle ahead, its hose hanging."""
    s = Set("staff_gun", 816); s.limit = 9; s.soft(-.014, .014, -.06, .05, -.018, .02, "rubber", .008, .006, 4); s.soft(-.018, .018, .04, .085, -.11, .045, "zinc", .01, .006, 4); s.cyl((0, .063, -.11), (0, .063, -.15), .013, "steel", 16, .008); s.lathe((0, .04, -.075), (0, -1, 0), [(0, .014), (.02, .014), (.022, .042), (.12, .042), (.125, .036), (.125, 0)], "steel", 28)
    s.tube([(0, -.06, .005), (0, -.14, .03), (.03, -.34, .1), (.06, -.6, .12)], .008, "rubber", 8, .06); return s
ALL = {"staff_" + k: f for k, f in dict(pad=pad, rod=rod, tray=tray, mug=mug, key=key, gun=gun).items()}
