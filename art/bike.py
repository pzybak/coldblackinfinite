"""The ground bike: a light two-wheeler for one, a long low shell over its battery, a gyro in the hub of each wheel to keep it upright, a saddle, bars and a small screen. Its origin is the ground under its middle; it faces -z.
Each wheel is its own node (wheel_f, wheel_r), pivoting at its hub, so the game turns them as it rolls and steers the front one. The screen's middle is at (0, 1.0, -.5), tilted .9 rad back; the headlight is at (0, .8, -.93): the game puts its text and light there."""
import math
from mathutils import Matrix
from kit import *
from salvage import bolts, hose

R, W, Z, H = .36, .17, .72, .36   # wheel radius and width, half base, hub height
P, D = "paint_signal", "paint_slate"

def side(s, poly, x0, x1, mat, bevel=.008):
    """A shape drawn side on, (z, y) points with z as on the bike, given its thickness across from x0 to x1."""
    s.at = Matrix.Rotation(math.pi / 2, 4, "Y"); s.prism([(-z, y) for z, y in poly], x0, x1, mat, bevel); s.at = Matrix.Identity(4)

def wheel(s, z):
    s.lathe((-W / 2, H, z), (1, 0, 0), [(0, R - .07), (.0, R - .02), (.02, R), (W - .02, R), (W, R - .02), (W, R - .07)], "rubber", 44)
    for i in range(24):   # tread: blocks across the tyre
        a = math.tau * i / 24; s.at = Matrix.Translation((0, H + math.sin(a) * (R + .008), z + math.cos(a) * (R + .008))) @ Matrix.Rotation(-a, 4, "X"); s.box(-W * .38, W * .38, -.008, .008, -.018, .018, "rubber", .003)
    s.at = Matrix.Identity(4)
    for q in (-1, 1):   # the rim, dished in, and the gyro's drum filling the hub
        s.lathe((q * (W / 2 - .015), H, z), (q, 0, 0), [(0, 0), (0, R - .07), (.02, R - .085), (.03, .2), (.035, .16), (.03, 0)], "steel", 36)
    s.lathe((-W / 2 - .02, H, z), (1, 0, 0), [(0, .13), (.02, .15), (W + .02, .15), (W + .04, .13)], "paint_dark", 28)
    for q in (-1, 1):
        s.lathe((q * (W / 2 + .02), H, z), (q, 0, 0), [(0, .136), (.006, .136), (.006, .118), (0, .118)], "glow_cyan", 32)   # a thin lit ring round the gyro's cap
        s.lathe((q * (W / 2 + .02), H, z), (q, 0, 0), [(0, .118), (.012, .11), (.016, .05), (.018, 0)], "paint_dark", 24)
        for i in range(5): a = math.tau * i / 5; s.bolt(q * (W / 2 + .033), H + math.sin(a) * .07, z + math.cos(a) * .07, .009)

def body(s):
    # the shell: a long low hull from nose to tail over the battery, a hump ahead of the saddle where the knees grip
    side(s, [(-.98, .66), (-.92, .8), (-.7, .9), (-.48, 1.0), (-.2, .98), (-.05, .86), (.5, .84), (.86, .9), (1.02, .86), (1.0, .76), (.7, .6), (.3, .5), (-.3, .48), (-.72, .52)], -.16, .16, P, .02)
    side(s, [(-.5, .78), (-.2, .78), (.2, .62), (.4, .62), (.4, .52), (-.4, .5)], -.2, .2, D, .01)   # the battery's case, wider, low between the wheels
    for x in (-.2, .2):   # cooling louvres down the case's sides
        for i in range(6): z = -.3 + i * .09; s.box(x - .004 if x < 0 else x, x if x < 0 else x + .004, .56, .7, z, z + .045, "iron", .002)
    side(s, [(-.86, .82), (-.66, .9), (-.48, .99), (-.46, 1.01), (-.7, .93), (-.9, .84)], -.12, .12, "glass_smoke", .004)   # a low screen of glass over the nose
    s.box(-.17, .17, .84, .86, .52, .98, D, .006)   # a rack behind the saddle
    # the saddle, and its stitching
    s.soft(-.15, .15, .84, .92, -.04, .5, "leather", .035, .012); s.box(-.16, .16, .83, .845, -.05, .51, D, .003)
    # the fork: two legs from the front hub up to the steering head, the bars across, grips, and the small screen between them
    for x in (-.11, .11): s.cyl((x, H, -Z), (x * .8, .98, -.5), .028, "steel", 14); s.cyl((x, H + .05, -Z + .02), (x * .85, .62, -.62), .04, "iron", 14)
    s.cyl((0, .9, -.5), (0, 1.04, -.46), .04, "paint_dark", 16)
    s.tube([(-.34, 1.05, -.38), (-.2, 1.06, -.44), (.2, 1.06, -.44), (.34, 1.05, -.38)], .016, "steel", 10, .05)
    for x in (-1, 1): s.cyl((x * .26, 1.055, -.41), (x * .36, 1.05, -.37), .022, "rubber", 14); s.box(x * .2 - .02, x * .2 + .02, 1.07, 1.09, -.46, -.42, "red" if x < 0 else "plastic", .004)
    s.at = Matrix.Translation((0, 1.0, -.5)) @ Matrix.Rotation(-.9, 4, "X"); s.prism(rrect(-.11, .11, -.065, .065, .015, 3), -.04, .012, "paint_cool", .005); s.box(-.095, .095, -.052, .052, .012, .015, "void", .002); s.at = Matrix.Identity(4)
    # the headlight in the nose, a tail light, and the swing arm to the back hub
    s.lathe((0, .8, -.9), (0, 0, -1), [(0, .075), (.04, .075), (.05, .06), (.05, 0)], "paint_dark", 24); s.lathe((0, .8, -.95), (0, 0, -1), [(0, .06), (.002, .06), (.003, 0)], "glow_white", 24)
    s.box(-.1, .1, .82, .86, 1.0, 1.03, "glow_red", .003)
    for x in (-.12, .12): s.box(x - .025, x + .025, H - .03, H + .05, .2, Z, D, .006); s.cyl((x, H + .05, .3), (x * .5, .62, .12), .025, "yard_red", 12)
    # mudguards over the tops of both wheels
    for z in (-Z, Z):
        pts = [(H + math.sin(a) * (R + .05), z + math.cos(a) * (R + .05)) for a in [math.pi * (.2 + .6 * i / 8) for i in range(9)]]
        for i in range(8): (y0, z0), (y1, z1) = pts[i], pts[i + 1]; s.at = facing((0, y0, z0), (0, y1 - y0, z1 - z0)); s.box(-W / 2 - .02, W / 2 + .02, -.004, .004, 0, math.dist((y0, z0), (y1, z1)), P, .002)
        s.at = Matrix.Identity(4)
    for x in (-1, 1): s.box(x * .17, x * .27, .38, .41, -.1, .02, "steel", .004); s.box(x * .2, x * .28, .41, .43, -.1, .02, "rubber", .002)   # foot pegs
    hose(s, [(-.12, .62, -.3), (-.17, .7, -.45), (-.1, .86, -.52)], .012, "cable_blue"); bolts(s, [(-.08, .9), (.08, .9)], .99, .01)

def bike():
    s = Set("bike", 703); s.limit, s.reach = 9, .5; body(s)
    for z in (-Z, Z): s.node(f"wheel_{'f' if z < 0 else 'r'}", (0, H, z)); wheel(s, z)
    s.node("body"); return s

def icon():
    """The same, a third the size, in one piece: for the hold's grid."""
    s = Set("item_bike", 704); s.limit, s.reach = 9, .35; body(s)
    for z in (-Z, Z): wheel(s, z)
    for v in s.nodes["body"]["v"]: v *= .33
    return s

ALL = {"bike": bike, "item_bike": icon}
