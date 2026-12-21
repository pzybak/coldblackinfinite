"""The ground rover: an open four-wheeled runabout with two seats side by side (the driver's on the left), a roll cage, a cargo tray and a scanner mast. Its origin is the ground under its middle; it faces -z.
Each wheel is its own node, pivoting at its hub, so the game turns them as it rolls and steers. The dash screen's middle is at (-.27, 1.12, -.8), before the driver, tilted .75 rad back; the headlights are at (+-.45, .86, -1.7): the game puts its text and lights there."""
import math
from mathutils import Matrix
from kit import *
from salvage import bolts, hose

R, W, X, Z, H = .42, .26, .85, 1.2, .42   # wheel radius and width, half track, half base, hub height
P = "paint_signal"   # the yard paints its runabouts so they can be seen from orbit

def wheel(s, x, z):
    q = 1 if x > 0 else -1; s.lathe((x - q * W / 2, H, z), (q, 0, 0), [(0, R - .1), (.0, R - .03), (.02, R), (W - .02, R), (W, R - .03), (W, R - .1)], "rubber", 40)
    for i in range(20):   # tread: chevrons standing out of the tyre
        a = math.tau * i / 20; c, sn = math.cos(a), math.sin(a)
        for side in (-1, 1):
            m = Matrix.Translation((x + side * W * .22, H + sn * (R + .012), z + c * (R + .012))) @ Matrix.Rotation(-a, 4, "X") @ Matrix.Rotation(side * .35, 4, "Y"); s.at = m; s.box(-W * .2, W * .2, -.012, .012, -.022, .022, "rubber", .004)
    s.at = Matrix.Identity(4)
    s.lathe((x - q * (W / 2 - .02), H, z), (q, 0, 0), [(0, .0), (0, R - .1), (.03, R - .12), (.05, .16), (.08, .12), (.1, .06), (.11, 0)], "steel", 32)   # the wheel itself, dished to the outside
    for i in range(6): a = math.tau * i / 6; s.bolt(x + q * (W / 2 + .07), H + math.sin(a) * .08, z + math.cos(a) * .08, .012)
    s.lathe((x - q * (W / 2 + .02), H, z), (-q, 0, 0), [(0, .09), (.12, .07), (.14, .05)], "iron", 20)   # the hub motor, turned to the frame

def body(s, icon=False):
    D = "paint_slate"
    for x in (-.55, .55):   # two rails nose to tail, and the cross members between them
        s.box(x - .05, x + .05, .52, .64, -1.62, 1.66, D, .008)
    for z in (-1.55, -1.2, -.4, .45, 1.2, 1.6): s.box(-.55, .55, .54, .62, z - .04, z + .04, D, .006)
    s.box(-.52, .52, .6, .63, -1.0, .62, "dplate", .004)   # the floor under the seat and the feet
    for x in (-X, X):   # suspension arms out to the hubs, and the springs over them
        q = 1 if x > 0 else -1
        for z in (-Z, Z):
            for dz in (-.1, .1): s.cyl((q * .56, .58, z + dz * 2.2), (x - q * (W / 2 + .14), H, z + dz * .3), .025, "steel", 12)
            s.cyl((q * .58, .95, z), (x - q * (W / 2 + .14), H + .06, z), .035, "iron", 14); s.lathe((q * .62, .9, z), V((x - q * .6, H - .82, 0)).normalized(), [(0, .055), (.25, .055)], "yard_red", 14)
            # the mudguard: a curved strip over the top half of the wheel
            pts = [(x, H + math.sin(a) * (R + .08), z + math.cos(a) * (R + .08)) for a in [math.pi * (.15 + .7 * i / 8) for i in range(9)]]
            for i in range(8): (a0, b0, c0), (a1, b1, c1) = pts[i], pts[i + 1]; s.at = facing((a0, b0, c0), (0, b1 - b0, c1 - c0)); s.box(-W / 2 - .03, W / 2 + .03, -.004, .004, 0, math.dist((b0, c0), (b1, c1)), P, .002)
            s.at = Matrix.Identity(4); s.box(min(q * .58, x - q * .02), max(q * .58, x - q * .02), .98, 1.0, z - .03, z + .03, D, .004)
    # the battery box under the seat, the seat and its back
    s.box(-.48, .48, .63, .92, -.05, .6, "paint_dark", .012); s.box(-.44, .44, .92, .95, 0, .56, D, .004); [s.box(-.2 + .2 * i - .01, -.2 + .2 * i + .01, .7, .9, .6, .605, "hazard", 0) for i in range(3)]
    for c in (-.27, .27):   # two seats, each with its harness straps down its sides
        s.soft(c - .2, c + .2, .95, 1.05, -.05, .5, "leather", .03, .012); s.soft(c - .2, c + .2, 1.05, 1.68, .46, .56, "leather", .03, .012)
        for x in (c - .17, c + .17): s.box(x - .015, x + .015, 1.05, 1.42, .1, .5, "webbing", .002)
    s.box(-.5, .5, 1.0, 1.7, .56, .6, D, .006)
    # the dash: a post up from the floor, a console on it, the screen tilted up at the driver, a yoke in front of them
    s.box(-.33, -.21, .63, 1.0, -.86, -.74, D, .006); s.at = Matrix.Translation((-.27, 1.12, -.8)) @ Matrix.Rotation(-.75, 4, "X")
    s.prism(rrect(-.3, .3, -.14, .14, .02, 3), -.06, .02, "paint_cool", .006); s.box(-.24, .24, -.11, .11, .02, .024, "void", .002); s.at = Matrix.Identity(4)
    s.cyl((-.27, .98, -.7), (-.27, 1.1, -.48), .02, "steel", 12); s.tube([(-.44, 1.12, -.46), (-.46, 1.18, -.44), (-.08, 1.18, -.44), (-.1, 1.12, -.46)], .016, "rubber", 10, .03); s.box(-.32, -.22, 1.08, 1.14, -.5, -.44, "plastic", .006)
    s.box(.1, .44, 1.0, 1.03, -.6, -.52, "steel", .004)   # a grab bar before the passenger
    s.box(-.5, .5, .63, .66, -.75, -.45, "rubber", .003)   # the foot well's mat
    # the roll cage: a hoop behind the seat, a lower one ahead of the dash, rails between their tops
    for (z, top) in ((.62, 1.98), (-.95, 1.6)): s.tube([(-.56, .64, z), (-.56, top - .12, z), (-.44, top, z), (.44, top, z), (.56, top - .12, z), (.56, .64, z)], .028, "steel", 12, .12)
    for x in (-.5, .5): s.tube([(x, 1.97, .62), (x, 1.59, -.95)], .022, "steel", 10); s.tube([(x * 1.12, .64, .3), (x, 1.5, .62)], .018, "steel", 10)
    # the cargo tray over the back wheels, with low sides and tie-down rails
    s.box(-.62, .62, .66, .7, .72, 1.62, "dplate", .004)
    for x in (-.62, .62): s.box(x - .02, x + .02, .7, .9, .72, 1.62, D, .004); s.tube([(x, .9, .76), (x, .98, .8), (x, .98, 1.54), (x, .9, 1.58)], .012, "steel", 8, .03)
    s.box(-.62, .62, .7, .88, 1.6, 1.64, D, .004)   # what rides on it is drawn by the game (client/src/RoverViews.cs)
    # the scanner mast at the back corner: a pole, a dish turned to the ground ahead, a whip aerial
    s.cyl((.5, .9, 1.5), (.5, 2.35, 1.5), .024, "steel", 12); s.lathe((.5, 2.2, 1.5), V((0, -.4, -1)).normalized(), [(0, .0), (.0, .02), (.06, .17), (.08, .19), (.085, 0)], "white", 28); s.cyl((.5, 2.35, 1.5), (.5, 3.2, 1.5), .004, "steel", 6)
    s.lathe((.5, 3.2, 1.5), (0, 1, 0), [(0, .012), (.02, .012), (.03, 0)], "red", 10)
    # the nose: a bumper, the headlights on it, a winch
    s.box(-.72, .72, .58, .72, -1.74, -1.62, D, .01); s.box(-.6, .6, .5, .56, -1.7, -1.58, "hazard", .004)
    for x in (-.45, .45): s.lathe((x, .86, -1.6), (0, 0, -1), [(0, .09), (.08, .09), (.1, .07), (.1, 0)], "paint_dark", 24); s.lathe((x, .86, -1.7), (0, 0, -1), [(0, .07), (.003, .07), (.004, 0)], "glow_white", 24); s.box(x - .03, x + .03, .62, .78, -1.62, -1.56, "steel", .004)
    s.lathe((0, .64, -1.73), (1, 0, 0), [(-.12, .06), (.12, .06)], "paint_dark", 18); s.box(-.2, .2, .46, .52, 1.62, 1.72, D, .006)   # the winch, and a towing hitch at the tail
    hose(s, [(-.3, .7, .58), (-.4, .76, .7), (-.52, .7, .9)], .016, "cable_blue"); bolts(s, [(-.4, .72), (.4, .72)], 1.64, .012)

def rover():
    s = Set("rover", 701); s.limit, s.reach = 9, .5; body(s)
    for x in (-X, X):
        for z in (-Z, Z): s.node(f"wheel_{'f' if z < 0 else 'r'}{'l' if x < 0 else 'r'}", (x, H, z)); wheel(s, x, z)
    s.node("body"); return s

def icon():
    """The same, a quarter the size, in one piece: for the hold's grid."""
    s = Set("item_rover", 702); s.limit, s.reach = 9, .35; body(s)
    for x in (-X, X):
        for z in (-Z, Z): wheel(s, x, z)
    for v in s.nodes["body"]["v"]: v *= .27
    return s

ALL = {"rover": rover, "item_rover": icon}
