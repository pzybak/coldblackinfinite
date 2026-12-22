"""The ground hauler: a six-wheeled truck, a closed cab for two over the front axle with a wrap of glass, a three-metre flatbed behind with low sides, and a tail lift folded up at its end. Its origin is the ground under its middle; it faces -z.
Each wheel is its own node (wheel_fl, wheel_fr, wheel_ml, wheel_mr, wheel_rl, wheel_rr), pivoting at its hub; the game turns them as it rolls and steers the front pair. The dash screen's middle is at (-.55, 2.22, -2.52), before the driver, tilted .6 rad back;
the headlights are at (+-.8, 1.32, -3.14). The bed's floor is at 1.2 m from z -.45 to 3.05: what rides on it is drawn by the game."""
import math
from mathutils import Matrix
from kit import *
from salvage import bolts, hose

R, W, X, H = .56, .42, 1.08, .56   # wheel radius and width, half track, hub height
AX = (-2.0, 1.45, 2.55)   # the axles: one under the cab, two under the bed
P, D, G = "paint_signal", "paint_slate", "glass_smoke"

def side(s, poly, x0, x1, mat, bevel=.008):
    """A shape drawn side on, (z, y) points with z as on the truck, given its thickness across from x0 to x1."""
    s.at = Matrix.Rotation(math.pi / 2, 4, "Y"); s.prism([(-z, y) for z, y in poly], x0, x1, mat, bevel); s.at = Matrix.Identity(4)

def slab(s, a, b, x0, x1, t, mat, bevel=.004):
    """A flat panel t thick from (z, y) a to b, across from x0 to x1."""
    (za, ya), (zb, yb) = a, b; s.at = facing((0, ya, za), (0, yb - ya, zb - za)); s.box(x0, x1, -t / 2, t / 2, 0, math.dist(a, b), mat, bevel); s.at = Matrix.Identity(4)

def wheel(s, x, z):
    q = 1 if x > 0 else -1; s.lathe((x - q * W / 2, H, z), (q, 0, 0), [(0, R - .14), (0, R - .04), (.03, R), (W - .03, R), (W, R - .04), (W, R - .14)], "rubber", 44)
    for i in range(22):   # deep tread, in two staggered rows
        a = math.tau * i / 22; c, sn = math.cos(a), math.sin(a)
        for k in (-1, 1):
            s.at = Matrix.Translation((x + k * W * .22, H + sn * (R + .016), z + c * (R + .016))) @ Matrix.Rotation(-a + k * .07, 4, "X"); s.box(-W * .2, W * .2, -.016, .016, -.03, .03, "rubber", .004)
    s.at = Matrix.Identity(4)
    s.lathe((x - q * (W / 2 - .03), H, z), (q, 0, 0), [(0, 0), (0, R - .14), (.04, R - .16), (.07, .24), (.1, .18), (.12, .08), (.13, 0)], "steel", 36)
    for i in range(8): a = math.tau * i / 8; s.bolt(x + q * (W / 2 + .1), H + math.sin(a) * .12, z + math.cos(a) * .12, .016)
    s.lathe((x - q * (W / 2 + .02), H, z), (-q, 0, 0), [(0, .15), (.18, .12), (.22, .08)], "iron", 24)

def cab(s):
    # a hollow shell, so the driver sees its walls from inside: floor, back, roof, sides below the glass, the nose, and the glass in a wrap round the front and sides
    s.box(-1.25, 1.25, .95, 1.05, -3.0, -.6, D, .01); s.box(-1.25, 1.25, 1.05, 3.12, -.72, -.6, P, .012)
    s.box(-1.25, 1.25, 3.04, 3.14, -2.3, -.6, P, .012); slab(s, (-2.98, 2.0), (-2.3, 3.1), -1.25, 1.25, .06, G, .003)
    for x in (-1.25, 1.19):
        s.box(x, x + .06, 1.05, 1.6, -3.0, -.72, D, .008); s.box(x, x + .06, 1.6, 1.95, -3.0, -.72, P, .008); s.box(x, x + .06, 1.95, 3.04, -.9, -.72, P, .008)   # the side below the glass, and the pillar behind the door
        s.box(x + .01, x + .05, 1.95, 3.04, -2.3, -.9, G, .003); side(s, [(-3.0, 1.95), (-3.0, 2.0), (-2.3, 3.04), (-2.3, 1.95)], x + .01, x + .05, G, .003)
        s.box(x - .005, x + .065, 1.62, 1.68, -2.6, -.95, "steel", .004)   # a rubbing strake down the door
        s.cyl((x + (.06 if x > 0 else 0), 1.5, -1.55), (x + (.06 if x > 0 else 0), 1.5, -1.3), .018, "steel", 10)   # the door's handle
    side(s, [(-3.14, 1.0), (-3.14, 1.6), (-2.9, 1.6), (-2.9, 1.0)], -1.25, 1.25, D, .03); side(s, [(-3.14, 1.6), (-3.14, 1.72), (-3.0, 2.0), (-2.9, 2.0), (-2.9, 1.6)], -1.25, 1.25, P, .03)   # the nose under the windscreen, two-tone
    for i in range(7): s.box(-.5 + i * .16 - .05, -.5 + i * .16 + .05, 1.12, 1.5, -3.17, -3.14, "iron", .004)   # the grille over the battery's coolers
    side(s, [(-2.36, 3.1), (-2.2, 3.3), (-.75, 3.36), (-.6, 3.14), (-2.3, 3.14)], -1.18, 1.18, P, .05)   # a fairing over the roof
    s.box(-1.22, 1.22, 3.02, 3.08, -2.42, -2.28, D, .01); slab(s, (-2.44, 3.06), (-2.66, 2.98), -1.2, 1.2, .025, D, .004)   # the visor over the windscreen
    for x in (-1, 1):   # mirrors on stalks ahead of the doors
        s.tube([(x * 1.25, 2.2, -2.75), (x * 1.5, 2.3, -2.85), (x * 1.55, 2.45, -2.85)], .02, "steel", 8, .05); s.box(x * 1.55 - .08, x * 1.55 + .08, 2.35, 2.7, -2.9, -2.82, "paint_dark", .02); s.box(x * 1.55 - .065, x * 1.55 + .065, 2.37, 2.68, -2.825, -2.815, "steel", .003)
    for x in (-1, 1): s.box(x * .64 - .22, x * .64 + .22, 1.24, 1.4, -3.15, -3.12, "paint_dark", .006); s.lathe((x * .8, 1.32, -3.14), (0, 0, -1), [(0, .06), (.003, .06), (.004, 0)], "glow_white", 20); s.lathe((x * .48, 1.32, -3.14), (0, 0, -1), [(0, .045), (.003, .045), (.004, 0)], "glow_white", 16)
    s.box(-.9, .9, 3.14, 3.2, -2.2, -2.1, "paint_dark", .008); s.box(-.85, .85, 3.15, 3.19, -2.215, -2.2, "glow_amber", .002)   # the light bar on the roof
    s.box(-1.2, 1.2, 1.08, 1.13, -3.16, -3.13, "hazard", .004)
    # inside: two seats, the dash with the driver's screen and yoke, a mat, the bulkhead's lockers
    for c in (-.55, .55):
        s.box(c - .22, c + .22, 1.05, 1.82, -1.92, -1.5, "paint_dark", .01); s.soft(c - .24, c + .24, 1.82, 1.95, -1.98, -1.5, "leather", .035, .012); s.soft(c - .24, c + .24, 1.95, 2.75, -1.5, -1.38, "leather", .035, .012)
        for x in (c - .2, c + .2): s.box(x - .015, x + .015, 1.95, 2.55, -1.92, -1.48, "webbing", .002)
    s.box(-1.19, 1.19, 1.05, 2.0, -2.9, -2.6, "paint_dark", .01); s.at = Matrix.Translation((0, 2.0, -2.62)) @ Matrix.Rotation(-.5, 4, "X"); s.box(-1.19, 1.19, 0, .06, -.02, .32, D, .01); s.at = Matrix.Identity(4)
    s.at = Matrix.Translation((-.55, 2.22, -2.52)) @ Matrix.Rotation(-.6, 4, "X"); s.prism(rrect(-.3, .3, -.14, .14, .02, 3), -.06, .02, "paint_cool", .006); s.box(-.24, .24, -.11, .11, .02, .024, "void", .002); s.at = Matrix.Identity(4)
    s.cyl((-.55, 2.05, -2.45), (-.55, 2.2, -2.22), .025, "steel", 12); s.tube([(-.75, 2.2, -2.2), (-.77, 2.27, -2.18), (-.33, 2.27, -2.18), (-.35, 2.2, -2.2)], .018, "rubber", 10, .03)
    s.box(-1.15, 1.15, 1.05, 1.07, -2.6, -2.0, "rubber", .003); s.box(-1.15, 1.15, 2.3, 3.0, -.72, -.6, "paint_cool", .006)
    for x in (-.8, -.27, .27, .8): s.box(x - .24, x + .24, 2.34, 2.96, -.73, -.72, "steel", .003)

def bed(s):
    s.box(-1.25, 1.25, 1.12, 1.2, -.45, 3.05, "dplate", .006)   # the bed, its headboard against the cab, and low sides with tie-down rails
    s.box(-1.25, 1.25, 1.2, 2.3, -.5, -.42, D, .01); [s.box(x - .03, x + .03, 1.2, 2.3, -.42, -.38, "steel", .004) for x in (-1.0, -.5, 0, .5, 1.0)]
    for x in (-1.25, 1.19):
        s.box(x, x + .06, 1.2, 1.5, -.42, 3.05, D, .006); s.tube([(x + .03, 1.5, -.3), (x + .03, 1.62, -.2), (x + .03, 1.62, 2.85), (x + .03, 1.5, 2.95)], .02, "steel", 8, .05)
    s.box(-1.25, 1.25, 1.2, 1.95, 3.05, 3.12, "dplate", .006); s.box(-1.2, 1.2, 1.25, 1.3, 3.12, 3.14, "hazard", .004)   # the tail lift, folded up
    for x in (-1.1, 1.1): s.cyl((x, 1.1, 3.0), (x, 1.85, 3.08), .04, "iron", 12); s.box(x - .1, x + .1, .9, 1.1, 2.9, 3.1, D, .006)
    for x in (-.9, .9): s.box(x - .12, x + .12, .95, 1.07, 3.04, 3.08, "glow_red", .003)

def chassis(s):
    for x in (-.55, .55): s.box(x - .09, x + .09, .7, .95, -2.9, 3.0, D, .008)   # two rails nose to tail, cross members, the battery between them
    for z in (-2.6, -1.0, .2, 1.9, 2.9): s.box(-.55, .55, .74, .9, z - .05, z + .05, D, .006)
    s.box(-.85, .85, .5, 1.05, -.6, .95, "paint_dark", .015); [s.box(-.86, -.85, .58, .98, z - .08, z + .08, "iron", .002) for z in (-.4, -.1, .2, .5, .8)]
    for x in (-X, X):
        q = 1 if x > 0 else -1
        for z in AX:
            s.cyl((q * .6, .78, z), (x - q * (W / 2 + .2), H, z), .05, "steel", 12); s.lathe((q * .7, 1.05, z + .18), V((x - q * .8, H - 1.05, 0)).normalized(), [(0, .07), (.35, .07)], "yard_red", 14)
            pts = [(H + math.sin(a) * (R + .1), z + math.cos(a) * (R + .1)) for a in [math.pi * (.12 + .76 * i / 10) for i in range(11)]]   # the wing over each wheel
            for i in range(10): (y0, z0), (y1, z1) = pts[i], pts[i + 1]; s.at = facing((x, y0, z0), (0, y1 - y0, z1 - z0)); s.box(-W / 2 - .05, W / 2 + .05, -.006, .006, 0, math.dist((y0, z0), (y1, z1)), P, .003)
            s.at = Matrix.Identity(4)
        s.box(min(q * 1.25, q * 1.15), max(q * 1.25, q * 1.15), .62, 1.12, -.55, .7, P, .01)   # the skirt between the cab's wheel and the bed's
        s.box(q * 1.27 - .04, q * 1.27 + .04, .7, .78, -1.3, -.6, "steel", .004); [s.box(q * 1.27 - .04, q * 1.27 + .04, .7 + k * .2, .74 + k * .2, -1.3, -1.0, "steel", .004) for k in (1, 2)]   # steps up to the door
    hose(s, [(-.6, .85, -2.4), (-.7, .9, -1.6), (-.8, .8, -.7)], .02, "cable_blue"); bolts(s, [(-.4, .98), (.4, .98)], -2.95, .014)

def body(s): cab(s); bed(s); chassis(s)

def hauler():
    s = Set("hauler", 705); s.limit, s.reach = 9, .5; body(s)
    for x in (-X, X):
        for z, n in zip(AX, "fmr"): s.node(f"wheel_{n}{'l' if x < 0 else 'r'}", (x, H, z)); wheel(s, x, z)
    s.node("body"); return s

def icon():
    """The same, a sixth the size, in one piece: for the hold's grid."""
    s = Set("item_hauler", 706); s.limit, s.reach = 9, .35; body(s)
    for x in (-X, X):
        for z in AX: wheel(s, x, z)
    for v in s.nodes["body"]["v"]: v *= .17
    return s

ALL = {"hauler": hauler, "item_hauler": icon}
