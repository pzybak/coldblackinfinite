"""Ship weapons on their hardpoints: the 20 mm autocannon, the pulse laser, the rocket pod, the twin turret and the point-defence mount.
Each is built with its mounting point at the origin, the hull below (-y) and the barrel along -z, as the hardpoints in sim/Weaponry.cs place them; a turret's moving part is the node "head", turned by the client to where it aims."""
from salvage import *
import math

def gun_autocannon():
    """A fixed cannon in a faired pod: a squat receiver on a pylon, a long barrel with a cooling jacket and a muzzle brake, and the feed chute coming down from the hull."""
    s = new("gun_autocannon", 901, .5); s.limit = 6; z = (0, 0, -1)
    s.box(-.12, .12, -.02, .14, -.45, .55, "paint_dark", .02)   # pylon to the hull
    s.box(-.2, .2, -.42, -.02, -.65, .7, "hull_slate", .035); s.box(-.205, .205, -.38, -.06, -.4, .4, "iron", .01)   # receiver and its access panel
    for i in range(5): q = -.3 + i * .15; s.box(-.207, .207, -.36, -.08, q - .012, q + .012, "steel", .004)
    s.cyl((0, -.22, -.65), (0, -.22, -1.3), .095, "iron", 20); s.cyl((0, -.22, -1.3), (0, -.22, -2.25), .055, "steel", 16)   # jacket, barrel
    for i in range(6): q = -.72 - i * .1; s.lathe((0, -.22, q), z, [(0, .102), (.02, .102)], "paint_dark", 20)   # cooling rings
    s.lathe((0, -.22, -2.25), z, [(0, .075), (.18, .075), (.18, .03)], "iron", 16); [s.box(-.08, .08, -.235 + k * .03, -.205 + k * .03, -2.4, -2.28, "void", 0) for k in (-1, 1)]   # muzzle brake and its ports
    s.tube([(0, .1, .5), (.12, -.05, .62), (.18, -.2, .5)], .045, "rubber", 8, .06); s.box(-.03, .03, -.44, -.41, -.2, .2, "paint_signal", 0)
    return s

def gun_pulselaser():
    """A fixed laser: a finned radiator body round the lasing head, focusing rings down a short barrel, and the lens behind a dark guard."""
    s = new("gun_pulselaser", 902, .5); s.limit = 6; z = (0, 0, -1)
    s.box(-.12, .12, -.02, .14, -.4, .5, "paint_dark", .02)
    s.box(-.17, .17, -.4, -.02, -.5, .62, "hull_pale", .04)
    for i in range(9): q = -.35 + i * .1; s.box(-.26, .26, -.37, -.05, q - .01, q + .01, "steel", .003)   # radiator fins
    s.cyl((0, -.21, -.5), (0, -.21, -1.25), .085, "paint_slate", 20)
    for i in range(4): q = -.62 - i * .16; s.lathe((0, -.21, q), z, [(0, .11), (.05, .11)], "copper", 20)   # focusing coils
    s.lathe((0, -.21, -1.25), z, [(0, .1), (.06, .1), (.06, .06)], "iron", 20); s.lathe((0, -.21, -1.305), z, [(0, .058), (.004, .058)], "glow_lamp_cold", 20)
    s.box(-.03, .03, -.42, -.39, -.3, .3, "paint_signal", 0)
    return s

def gun_rocketpod():
    """Seven tubes in a box with rounded corners: dark mouths in front, a blast plate behind, the latch rail on top."""
    s = new("gun_rocketpod", 903, .5); s.limit = 6
    s.box(-.12, .12, -.02, .14, -.4, .4, "paint_dark", .02)
    s.box(-.32, .32, -.62, -.02, -.75, .75, "hull_slate", .06); s.box(-.3, .3, -.6, -.04, .75, .8, "iron", .01)
    c = (0, -.32); pts = [(0, 0)] + [(math.cos(a) * .19, math.sin(a) * .19) for a in [math.tau * k / 6 for k in range(6)]]
    for x, y in pts: s.lathe((x, c[1] + y, -.75), (0, 0, -1), [(0, .085), (.03, .085), (.03, .07)], "iron", 16); s.lathe((x, c[1] + y, -.78), (0, 0, 1), [(0, .068), (.3, .068)], "void", 16)
    s.box(-.04, .04, -.025, 0, -.6, .6, "steel", .004); s.box(-.33, -.32, -.5, -.14, -.5, -.2, "hazard", 0); s.box(.32, .33, -.5, -.14, -.5, -.2, "hazard", 0)
    return s

def gun_turret():
    """A twin cannon turret: a low ring on the hull, and on it a faceted head with two barrels and a sight box; the head turns as one."""
    s = new("gun_turret", 904, .7); s.limit = 8; z = (0, 0, -1)
    s.lathe((0, -.05, 0), (0, 1, 0), [(0, .78), (.12, .72), (.18, .6), (.2, 0)], "hull_slate", 32); s.lathe((0, .13, 0), (0, 1, 0), [(0, .62), (.05, .6)], "iron", 32)
    s.node("head", (0, .18, 0))
    s.box(-.5, .5, .18, .58, -.35, .55, "hull_slate", .03); s.bar([(-.35, .2), (-.75, .26), (-.75, .5), (-.35, .58)], -.34, .34, "hull_slate", .02)   # the head and its sloped nose
    s.box(-.46, .46, .58, .62, -.3, .5, "paint_dark", .01)
    for x in (-.22, .22):
        s.box(x - .09, x + .09, .26, .48, -.9, -.6, "iron", .015); s.cyl((x, .37, -.9), (x, .37, -2.0), .05, "steel", 14)
        s.lathe((x, .37, -2.0), z, [(0, .065), (.12, .065), (.12, .03)], "iron", 14)
    s.box(.32, .48, .58, .74, -.45, -.15, "paint_dark", .01); s.box(.33, .47, .6, .72, -.46, -.45, "glass_dark", 0)   # the sight
    s.box(-.5, -.49, .22, .5, -.2, .3, "paint_signal", 0)
    s.node("body")
    return s

def gun_pointdef():
    """A small ball mount with a short rotary gun, for rockets close in."""
    s = new("gun_pointdef", 905, .5); s.limit = 6; z = (0, 0, -1)
    s.lathe((0, -.05, 0), (0, 1, 0), [(0, .42), (.1, .38), (.14, 0)], "hull_slate", 24)
    s.node("head", (0, .3, 0))
    s.lathe((0, .14, 0), (0, 1, 0), [(0, 0), (.04, .22), (.16, .3), (.3, .26), (.38, .12), (.4, 0)], "paint_slate", 24)
    s.cyl((0, .32, -.25), (0, .32, -.45), .1, "iron", 16)
    for k in range(6): a = math.tau * k / 6; s.cyl((math.cos(a) * .045, .32 + math.sin(a) * .045, -.45), (math.cos(a) * .045, .32 + math.sin(a) * .045, -1.05), .016, "steel", 8)
    s.lathe((0, .32, -.95), z, [(0, .085), (.03, .085)], "iron", 16)
    s.node("body")
    return s

ALL = {"gun_autocannon": gun_autocannon, "gun_pulselaser": gun_pulselaser, "gun_rocketpod": gun_rocketpod, "gun_turret": gun_turret, "gun_pointdef": gun_pointdef}

from items import I_
def shells(s, r):
    """A steel ammunition can of linked cannon shells, lid open on the belt."""
    s.box(-.4, .4, 0, .42, -.2, .2, "paint_olive", .012); s.box(-.41, .41, .38, .44, -.21, .21, "iron", .006); s.box(-.12, .12, .44, .47, -.03, .03, "steel", .01)
    for i in range(9): x = -.34 + i * .085; s.box(x - .03, x + .03, .44, .46, -.17, .17, "steel", .004); s.lathe((x, .47, -.17), (0, 0, 1), [(0, .025), (.2, .025), (.26, .016), (.32, 0)], "brass", 12)
    s.box(-.41, -.39, .12, .3, -.205, .205, "paint_signal", 0)
def rockets(s, r):
    """An unguided rocket in its transport cradle, fins folded."""
    s.box(-.42, .42, 0, .06, -.14, .14, "iron", .01); [s.box(x - .03, x + .03, .06, .2, -.14, .14, "paint_dark", .01) for x in (-.3, .3)]
    s.lathe((-.52, .24, 0), (1, 0, 0), [(0, 0), (.14, .07), (.2, .085), (.9, .085), (1.0, .07)], "paint_slate", 16); s.lathe((-.4, .24, 0), (1, 0, 0), [(0, .086), (.06, .086)], "paint_signal", 16)
    for k in range(4): a = math.tau * k / 4 + .785; s.box(.34, .5, .24 + math.sin(a) * .02 - .004, .24 + math.sin(a) * .13 + .004, -.004 + math.cos(a) * .02, .004 + math.cos(a) * .13, "iron", 0)
ALL.update({"item_shells": I_("shells", 906, shells), "item_rockets": I_("rockets", 907, rockets)})
