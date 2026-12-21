"""Mining and salvage: the extractor and its canisters, the machines cut out of wrecks with what holds them, things to strip, and the cutting torch.
Machines stand on y = 0 facing +z. Sizes and places follow sim/Heavy.cs, sim/Extractors.cs and sim/Salvage.cs."""
from items import *
import items as IT
X = (1, 0, 0)
def new(name, seed, reach=.3): s = Set(name, seed); s.limit, s.reach = 2, reach; return s
def bolts(s, pts, z, r=.011, mat="steel"): [s.bolt(x, y, z, r, mat) for x, y in pts]
def corners(w, h, cx=0, cy=0): return [(cx + a * w, cy + b * h) for a in (-1, 1) for b in (-1, 1)]
def hose(s, pts, r, mat="rubber", cuff="steel"):
    s.tube(pts, r, mat, 14, .12, 8)
    for a, b in ((pts[0], pts[1]), (pts[-1], pts[-2])): d = (V(b) - V(a)).normalized(); s.cyl(V(a), V(a) + d * r * 2.4, r * 1.22, cuff, 18, .003)
def handle(s, x0, x1, y, z, out=.05, r=.011, mat="steel"): s.tube([(x0, y, z), (x0, y, z + out), (x1, y, z + out), (x1, y, z)], r, mat, 10, .02); [s.lathe((x, y, z), Z, [(0, .024), (.006, .024), (.008, .016)], mat, 14) for x in (x0, x1)]
def skids(s, w, d, h=.05, mat="iron"):
    for x in (-w, w): s.prism([(x - .028, 0), (x + .028, 0), (x + .028, h), (x - .028, h)], -d, d, mat, .004)
    for z in (-d * .7, d * .7): s.box(-w, w, h * .25, h * .9, z - .022, z + .022, mat, .003)

# ---------------------------------------------------------------- canister
def canister(s):
    """Ten pieces of ore in a ribbed drum with a window. 44 cm across, 62 high."""
    s.lathe((0, 0, 0), Y, [(.0, 0), (0, .17), (.012, .188), (.03, .192), (.05, .192), (.06, .18)], "rubber", 48)
    prof = [(.05, .18)]
    for i in range(3): y = .12 + i * .14; prof += [(y, .18), (y + .012, .19), (y + .032, .19), (y + .044, .18)]
    s.lathe((0, 0, 0), Y, prof + [(.5, .18), (.515, .168)], "paint_cool", 56); s.lathe((0, .5, 0), Y, [(0, .186), (.004, .196), (.03, .196), (.036, .188), (.04, .12), (.052, .11), (.052, 0)], "steel", 48)
    for a in range(3): t = math.tau * a / 3 + .5; c, q = math.cos(t), math.sin(t); s.at = frame((c * .19, .5, q * .19), (-q, 0, c), (c, 0, q)); s.box(-.018, .018, -.055, .035, 0, .014, "steel", .003); s.box(-.012, .012, -.02, .026, .014, .022, "iron", .002); home(s)
    s.tube([(-.13, .535, 0), (-.13, .605, 0), (.13, .605, 0), (.13, .535, 0)], .011, "steel", 12, .03); s.cyl((-.06, .605, 0), (.06, .605, 0), .0165, "rubber", 16)
    s.prism(rrect(-.052, .052, .15, .41, .03, 4), .17, .198, "steel", .004); s.prism(rrect(-.034, .034, .168, .392, .02, 4), .196, .2005, "glass_rail", .001); s.box(-.036, .036, .165, .395, .194, .1965, "void", 0)
    for i in range(5): s.box(.037, .047, .19 + i * .044, .193 + i * .044, .198, .1986, "white", 0)
    for k, m in enumerate(("ore_ferrite", "ore_verdigris", "ore_crystal")):
        s.node(f"ore{k}"); r = s.r
        for j in range(14): x, y = r.uniform(-.026, .026), r.uniform(.172, .37); mesh(s, chunk(r, (x, y, .194), r.uniform(.012, .02), .8, .01, 8), (x - .022, y - .022, .18), (x + .022, y + .022, .206), m, .0055)
        s.lathe((0, .448, 0), Y, [(0, .1805), (.0, .183), (.034, .183), (.034, .1805)], ("paint_rust", "paint_teal", "curtain")[k], 48)
    s.node("body")

# ---------------------------------------------------------------- extractor
def rig_head(s, y=0.0):
    """Motor and gearbox over the drill, with its own struts."""
    s.lathe((0, .96 + y, -.36), Y, [(0, .12), (.02, .17), (.1, .18), (.12, .15), (.2, .15), (.21, .175), (.5, .175), (.52, .16), (.56, .15), (.57, .06), (.6, .05), (.6, 0)], "paint_signal", 44)
    [s.lathe((0, 1.2 + y + i * .03, -.36), Y, [(0, .175), (.003, .19), (.009, .19), (.012, .175)], "iron", 44) for i in range(8)]; bs = [(.15 * math.cos(a), .15 * math.sin(a)) for a in [math.tau * k / 8 for k in range(8)]]; [s.cyl((x, 1.07 + y, z - .36), (x, 1.09 + y, z - .36), .011, "steel", 8) for x, z in bs]
def extractor():
    """Stands on a seam. Rack of four in front, control box and power cell above it, drill behind."""
    s = new("extractor", 601, .4); s.limit = 9; D = "paint_slate"
    for x in (-.78, .78):   # skids, and a frame that everything hangs on
        s.prism(rrect(x - .05, x + .05, .28, .38, .012, 2), -.78, .88, D, .004)
        for z in (-.6, .74): s.box(x - .038, x + .038, .34, 1.06 if z < 0 else .98, z - .038, z + .038, D, .005)
        s.box(x - .035, x + .035, .98, 1.05, -.62, .76, D, .005); s.tube([(x, .4, -.56), (x, .96, .34)], .018, "steel", 10)
    for z in (-.6, .74): s.box(-.78, .78, .29, .36, z - .035, z + .035, D, .005); s.box(-.78, .78, .98, 1.04, z - .035, z + .035, D, .005)
    # feet that reach for uneven ground, each pinned with a bolt into the rock
    for x in (-.78, .78):
        for z in (-.66, .78):
            o = 1 if x > 0 else -1; q = 1 if z > 0 else -1; s.cyl((x, .33, z), (x + o * .1, .0, z + q * .06), .03, "steel", 16); s.cyl((x, .37, z), (x + o * .05, .16, z + q * .03), .046, D, 18); e = V((x + o * .12, -.04, z + q * .07)); s.lathe(e, Y, [(-.04, 0), (-.04, .1), (-.01, .115), (.012, .11), (.03, .05), (.03, 0)], "iron", 26); [s.cyl(e + V((.075 * math.cos(a), -.06, .075 * math.sin(a))), e + V((.075 * math.cos(a), .035, .075 * math.sin(a))), .011, "steel", 8) for a in (0.4, 2.5, 4.6)]
    # the drill's guide: two round columns and a crown, motor between them
    for x in (-.25, .25): s.cyl((x, .3, -.36), (x, 2.02, -.36), .032, "steel", 24); s.lathe((x, .3, -.36), Y, [(0, .065), (.03, .065), (.04, .045), (.1, .045), (.1, .032)], "iron", 22); [s.lathe((x, yy, -.36), Y, [(0, .032), (0, .058), (.09, .058), (.09, .032)], "paint_signal", 24) for yy in (1.22, 1.42)]; s.box(min(x * .6, x), max(x * .6, x), 1.24, 1.29, -.4, -.32, "paint_signal", .006); s.box(min(x * .6, x), max(x * .6, x), 1.44, 1.49, -.4, -.32, "paint_signal", .006)
    s.box(-.32, .32, 2.0, 2.07, -.43, -.29, D, .01); s.cyl((0, 1.56, -.36), (0, 2.01, -.36), .024, "steel", 20); s.lathe((0, 1.72, -.36), Y, [(0, .04), (.01, .05), (.2, .05), (.21, .04)], "iron", 24); s.box(-.3, .3, .29, .36, -.43, -.29, D, .006); s.lathe((0, .22, -.36), Y, [(0, .11), (.0, .14), (.1, .14), (.12, .1)], "iron", 32); rig_head(s)
    hose(s, [(.16, 1.3, -.4), (.36, 1.34, -.52), (.5, 1.2, -.4), (.5, 1.06, -.1)], .022); hose(s, [(.12, 1.16, -.24), (.2, 1.02, -.1), (.2, 1.04, .06)], .016, "cable_blue")
    # hopper and belt that carries ore forward over the rack
    s.box(-.72, .72, .99, 1.02, .46, .78, "dplate", .004)
    for i in range(4): x = -.6 + i * .4; s.lathe((x, .985, .62), (0, -1, 0), [(0, .15), (.03, .15), (.045, .1), (.05, .09)], "iron", 32); s.lathe((x, .3, .62), Y, [(.06, 0), (.06, .2), (.07, .21), (.1, .21), (.1, .197)], "iron", 36)
    s.box(-.78, .78, .5, .56, .43, .46, D, .005); [s.box(x - .012, x + .012, .36, .98, .43, .47, "steel", .003) for x in (-.4, 0, .4)]
    # control box, screen tilted up at whoever stands in front
    s.prism(rrect(-.3, .3, 1.04, 1.5, .02, 3), .0, .28, "paint_cool", .008); s.prism(rrect(-.255, .255, 1.14, 1.46, .02, 3), .276, .305, "rubber", .006); s.box(-.225, .225, 1.17, 1.43, .3, .307, "void", 0)
    for x in (-.27, .27): bolts(s, [(x, 1.07), (x, 1.47)], .28, .009)
    s.box(-.2, -.06, 1.065, 1.11, .28, .2815, "label", 0); s.lathe((.0, 1.088, .28), Z, [(0, .03), (.008, .03), (.012, .022), (.026, .02), (.028, 0)], "red", 22); s.box(.06, .2, 1.07, 1.106, .28, .284, "hazard", .001)
    s.tube([(-.31, 1.5, .14), (-.31, 1.62, .14), (.31, 1.62, .14), (.31, 1.5, .14)], .014, "steel", 12, .04)
    s.cyl((-.2, 1.5, .1), (-.2, 1.78, .1), .012, "steel", 12); s.lathe((-.2, 1.78, .1), Y, [(0, .0), (0, .04), (.015, .044), (.02, .04)], "plastic", 24); s.lathe((.16, 1.5, .1), Y, [(0, .008), (.5, .004), (.5, 0)], "plastic", 8)   # lamp mast, whip aerial
    # power bay on the right, anchor winch on the left
    s.box(.5, .94, 1.05, 1.1, .02, .4, D, .008); ring_(s, .5, .94, .02, .4, .018, 1.1, 1.2, D, .004); hose(s, [(.52, 1.16, .1), (.4, 1.2, .06), (.3, 1.2, .1)], .015)
    s.box(-.9, -.7, .84, 1.06, -.26, -.04, "paint_signal", .01); s.lathe((-.9, .95, -.15), (-1, 0, 0), [(0, .07), (.02, .07), (.03, .05), (.04, .05), (.04, 0)], "steel", 28); s.tube([(-.93, .95, -.15), (-.97, .95, -.15), (-.97, 1.12, -.1)], .014, "steel", 10, .02); s.lathe((-.97, 1.12, -.1), Y, [(0, 0), (0, .018), (.02, .026), (.06, .026), (.07, 0)], "rubber", 18); s.box(-.895, -.705, .82, .84, -.262, -.038, "hazard", .002)
    for z in (-.6, .74): s.box(-.2, .2, .985, 1.035, z + (.036 if z > 0 else -.037), z + (.0365 if z > 0 else -.0365), "hazard", 0)
    s.node("cell", (.72, 1.1, .2)); cellbody(s, .72, 1.1, .2, .9)
    s.node("bit", (0, 0, -.36)); s.cyl((0, -.35, -.36), (0, .96, -.36), .038, "steel", 20)
    for k in range(2): s.tube([(.07 * math.cos(a), -.32 + .0 + t * 1.1, -.36 + .07 * math.sin(a)) for t in [i / 70 for i in range(71)] for a in [t * 34 + k * math.pi]], .015, "iron", 6)
    s.lathe((0, -.35, -.36), (0, -1, 0), [(0, .04), (.0, .1), (.05, .1), (.12, .03), (.12, 0)], "iron", 24)
    s.node("lamp", (-.2, 1.8, .1)); s.lathe((-.2, 1.8, .1), Y, [(0, .03), (.05, .03), (.066, .018), (.066, 0)], "lens", 24); s.node("body"); return s
def cellbody(s, x, y, z, k=1.0):
    """An industrial cell: 30 cm high, finned, with a carrying handle and two pins."""
    b = lambda a0, a1, b0, b1, c0, c1, m, r=.006: s.box(x + a0 * k, x + a1 * k, y + b0 * k, y + b1 * k, z + c0 * k, z + c1 * k, m, r)
    b(-.17, .17, 0, .04, -.12, .12, "rubber"); b(-.16, .16, .04, .25, -.11, .11, "paint_blue", .012); b(-.17, .17, .25, .3, -.12, .12, "plastic", .01)
    for i in range(9): b(-.14 + i * .035 - .006, -.14 + i * .035 + .006, .07, .225, .11, .126, "iron", .002)
    for q in (-.1, .1): s.lathe((x + q * k, y + .3 * k, z - .05 * k), Y, [(0, .026 * k), (.012, .026 * k), (.014, .016 * k), (.045, .016 * k), (.047, 0)], "copper", 18)
    s.tube([(x - .11 * k, y + .3 * k, z + .05 * k), (x - .11 * k, y + .36 * k, z + .05 * k), (x + .11 * k, y + .36 * k, z + .05 * k), (x + .11 * k, y + .3 * k, z + .05 * k)], .012 * k, "steel", 10, .02); b(-.06, .06, .258, .285, .12, .1215, "tape_bright", 0)
def folded(s):
    """An extractor struck for carrying: frame folded flat round the motor, legs strapped along the side. 90 x 80 x 80."""
    skids(s, .36, .38, .05); D = "paint_slate"
    for x in (-.4, .4): s.box(x - .03, x + .03, .05, .74, -.34, -.28, D, .005); s.box(x - .03, x + .03, .05, .74, .28, .34, D, .005); s.box(x - .03, x + .03, .68, .74, -.34, .34, D, .005); [s.cyl((x * 1.1, .12 + i * .12, -.36), (x * 1.1, .12 + i * .12, .36), .026, "steel", 14) for i in range(3)]; [s.box(x * 1.1 - .035, x * 1.1 + .035, .07, .43, z - .02, z + .02, "webbing", .004) for z in (-.2, .2)]
    for z in (-.31, .31): s.box(-.4, .4, .68, .74, z - .03, z + .03, D, .005)
    s.at = Matrix.Translation((0, .33, -.5)) @ Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Translation((0, -.95, .36)); rig_head(s); home(s)
    s.prism(rrect(-.28, .28, .42, .66, .02, 3), .12, .33, "paint_cool", .008); s.prism(rrect(-.23, .23, .45, .63, .015, 3), .328, .34, "rubber", .003); s.box(-.2, .2, .47, .61, .338, .343, "void", 0); s.cyl((-.28, .12, .2), (.28, .12, .2), .045, "iron", 20); s.cyl((-.34, .12, .2), (.34, .12, .2), .022, "steel", 16)
    for z in (-.12, .06): s.box(-.4, .4, .742, .748, z, z + .05, "webbing", .002)
    handle(s, -.12, .12, .71, .34, .05)

# ---------------------------------------------------------------- machines out of wrecks
def pump(s):
    """90 wide, 70 high, 60 deep: motor, volute, two flanged mouths."""
    skids(s, .36, .26, .06); s.box(-.4, .4, .06, .09, -.24, .24, "paint_slate", .005)
    s.lathe((.43, .35, 0), (-1, 0, 0), [(0, 0), (0, .12), (.02, .16), (.06, .17), (.42, .17), (.44, .155), (.47, .14), (.5, .08)], "paint_sea", 48); s.box(.03, .39, .345, .355, -.205, .205, "paint_sea", .002)
    for k in range(18):
        a = math.tau * k / 18; s.at = frame((0, .35, 0), X, (0, math.sin(a), math.cos(a))) ; s.box(.04, .36, -.004, .004, .165, .2, "paint_sea", .001); home(s)
    s.lathe((-.03, .35, 0), (-1, 0, 0), [(0, .07), (.06, .07), (.07, .2), (.09, .22), (.2, .22), (.23, .2), (.25, .12), (.26, .1), (.34, .1), (.34, .135), (.375, .135), (.375, .085), (.3, .08)], "iron", 52)
    s.cyl((-.17, .44, .1), (-.17, .62, .1), .07, "iron", 32, .004); s.lathe((-.17, .62, .1), Y, [(0, .07), (0, .115), (.035, .115), (.035, .06), (-.08, .058)], "iron", 36)
    for k in range(6): a = math.tau * k / 6; s.cyl((-.17 + .093 * math.cos(a), .615, .1 + .093 * math.sin(a)), (-.17 + .093 * math.cos(a), .672, .1 + .093 * math.sin(a)), .009, "steel", 8); s.cyl((-.365, .35 + .115 * math.sin(a), .115 * math.cos(a)), (-.425, .35 + .115 * math.sin(a), .115 * math.cos(a)), .009, "steel", 8)
    s.box(.1, .3, .5, .6, -.09, .09, "paint_sea", .012); s.box(.13, .27, .53, .58, .09, .093, "tag", 0); hose(s, [(.2, .6, 0), (.2, .67, 0), (.04, .66, -.12), (-.03, .5, -.14)], .014); s.at = frame((-.16, .35, .219), X, Z); s.gauge(0, .02, 0, .045); home(s); handle(s, -.12, .12, .075, .24, .045)
    for x in (.08, .32): s.box(x - .03, x + .03, .09, .24, -.15, .15, "paint_slate", .006)
def avionics(s):
    """60 x 70 x 50: a rack of drawers in a shock frame."""
    for x in (-.27, .27):
        for z in (-.21, .21): s.box(x - .022, x + .022, .0, .7, z - .022, z + .022, "steel", .004); s.lathe((x, 0, z), Y, [(0, .03), (.02, .03), (.024, .02)], "rubber", 16)
    for y in (.04, .67): [s.box(-.27, .27, y - .02, y + .02, z - .018, z + .018, "steel", .004) for z in (-.21, .21)]; [s.box(x - .018, x + .018, y - .02, y + .02, -.21, .21, "steel", .004) for x in (-.27, .27)]
    s.box(-.245, .245, .06, .65, -.2, .17, "paint_dark", .006); y = .075
    for h, kind in ((.13, 0), (.1, 1), (.16, 2), (.1, 3), (.06, 4)):
        s.box(-.24, .24, y, y + h - .008, .17, .205, "paint_cream" if kind % 2 == 0 else "paint_slate", .004); m = y + h / 2 - .004; [s.box(x - .012, x + .012, m - .02, m + .02, .205, .235, "steel", .004) for x in (-.215, .215)]; bolts(s, [(a, b) for a in (-.23, .23) for b in (y + .012, y + h - .02)], .205, .005)
        if kind == 0: [s.lathe((-.14 + i * .07, m, .205), Z, [(0, .02), (.012, .02), (.014, .012), (.02, .012), (.02, 0)], "brass", 18) for i in range(5)]
        if kind == 1: s.box(-.16, .05, m - .022, m + .022, .205, .208, "pad_screen2", 0); [s.knob(.09 + i * .035, m, .205, .011) for i in range(3)]
        if kind == 2: [s.box(-.18 + i * .03, -.162 + i * .03, m - .05, m + .05, .205, .212, "pcb" if i % 3 else "paint_signal", .001) for i in range(12)]
        if kind == 3: [s.toggle(-.15 + i * .04, m, .205, i % 3 != 1) for i in range(8)]
        if kind == 4: s.box(-.16, .16, m - .012, m + .012, .205, .209, "label", 0)
        y += h
    for i in range(5): hose(s, [(-.16 + i * .08, .12 + .09 * i, -.2), (-.16 + i * .08, .12 + .09 * i, -.25), (-.1 + i * .05, .62, -.25)], .009, ("cable_blue", "rubber", "red", "rubber", "cable_blue")[i])
    s.tube([(-.12, .69, 0), (-.12, .745, 0), (.12, .745, 0), (.12, .69, 0)], .011, "steel", 10, .02); s.box(-.27, .27, .662, .69, -.02, .02, "steel", .003)
def thruster(s):
    """80 cm cube: gimbal ring, chamber and a bell pointing forward."""
    skids(s, .3, .32, .05); s.at = Matrix.Translation((0, .42, 0))
    s.lathe((0, 0, -.02), Z, [(0, .11), (.05, .105), (.09, .11), (.17, .18), (.28, .25), (.4, .3), (.41, .305), (.41, .295), (.28, .238), (.17, .165), (.06, .09), (.0, .06)], "nozzle", 64); [s.lathe((0, 0, .08 + i * .06), Z, [(0, .13 + i * .035), (.004, .165 + i * .034), (.014, .165 + i * .034), (.018, .14 + i * .035)], "iron", 56) for i in range(4)]
    s.lathe((0, 0, -.02), (0, 0, -1), [(0, .12), (.02, .16), (.06, .17), (.18, .17), (.22, .13), (.24, .13), (.25, .17), (.28, .17), (.28, 0)], "steel", 48); s.lathe((0, 0, -.14), (0, 0, -1), [(0, .172), (.0, .185), (.03, .185), (.03, .172)], "copper", 48)
    ring(s, -.36, .36, -.34, .36, .05, -.3, -.24, "paint_slate", .006)
    for x, y in corners(.335, .325, 0, .01): s.tube([(x, y, -.27), (x * .4, y * .4, -.27)], .022, "steel", 12); bolts(s, [(x, y)], -.24, .014)
    for a in (.8, 2.5, 4.2): s.cyl((.3 * math.cos(a), .3 * math.sin(a), -.26), (.19 * math.cos(a), .19 * math.sin(a), .1), .016, "steel", 12); s.cyl((.3 * math.cos(a), .3 * math.sin(a), -.26), (.24 * math.cos(a), .24 * math.sin(a), -.06), .028, "paint_signal", 16)
    for q, m in ((-1, "copper"), (1, "steel")): s.tube([(q * .08, .12, -.29), (q * .08, .12, -.36), (q * .24, .2, -.36), (q * .24, .2, -.1), (q * .15, .08, -.06)], .018, m, 12, .05); s.lathe((q * .24, .2, -.3), (0, 0, 1), [(0, .018), (.0, .04), (.06, .04), (.06, .018)], "brass", 20)
    home(s); s.box(-.3, .3, .05, .12, -.3, -.22, "paint_slate", .006); s.box(-.12, .12, .07, .105, -.2195, -.219, "tag", 0); [s.box(x - .02, x + .02, .05, .3, -.1, -.04, "paint_slate", .005) for x in (-.2, .2)]; s.box(-.22, .22, .24, .28, -.1, -.04, "paint_slate", .005)
def capacitor(s):
    """70 x 70 x 50: six cans in a cradle, bus bars across the top."""
    s.box(-.34, .34, .0, .06, -.23, .23, "paint_dark", .008)
    for x in (-.21, 0, .21):
        for z in (-.11, .11): s.lathe((x, .05, z), Y, [(0, 0), (0, .085), (.01, .092), (.44, .092), (.45, .085), (.455, .07), (.455, 0)], "paint_blue" if x else "duct", 36); s.lathe((x, .5, z), Y, [(0, .04), (.02, .04), (.025, .022), (.07, .022), (.07, 0)], "hide_oxblood", 22); s.cyl((x, .57, z), (x, .615, z), .016, "brass", 12)
    for z in (-.11, .11): s.box(-.25, .25, .59, .603, z - .025, z + .025, "copper", .002)
    s.tube([(-.25, .6, -.11), (-.3, .6, -.11), (-.3, .6, .11), (-.25, .6, .11)], .012, "copper", 10, .02); ring_(s, -.335, .335, -.225, .225, .014, .2, .25, "steel", .003); ring_(s, -.335, .335, -.225, .225, .014, .4, .45, "steel", .003)
    for x in (-.328, .328):
        for z in (-.218, .218): s.box(x - .014, x + .014, .05, .69, z - .014, z + .014, "steel", .003)
    for x in (-.328, .328): s.box(x - .012, x + .012, .665, .69, -.218, .218, "steel", .003)
    for z in (-.218, .218): s.box(-.328, .328, .668, .69, z - .012, z + .012, "steel", .003)
    s.box(-.12, .12, .27, .39, .23, .236, "hazard", .002); s.box(-.095, .095, .29, .37, .2362, .237, "label", 0); hose(s, [(.25, .6, .0), (.3, .62, 0), (.31, .5, .16), (.31, .34, .2)], .016, "red")
def crate(s):
    """70 x 55 x 42 (sim/Heavy.cs SizeOf): a freight case of ribbed teal composite, rubber corner guards, two drop handles on the ends, four latches, a label panel and a struck band."""
    w, h, d = .35, .55, .21
    s.box(-w + .02, w - .02, .02, h - .02, -d + .02, d - .02, "paint_teal", .02, wear=.6)
    for y in (.14, .27, .40): s.box(-w + .01, w - .01, y - .012, y + .012, -d + .01, d - .01, "paint_teal", .006, wear=.8)   # ribs round it
    s.box(-w + .015, w - .015, h - .05, h - .035, -d + .015, d - .015, "paint_dark", .004)   # the lid's seam
    for x in (-w + .03, w - .03):
        for z in (-d + .03, d - .03):
            for y0, y1 in ((0, .09), (h - .09, h)): s.box(x - .035, x + .035, y0, y1, z - .035, z + .035, "rubber", .012)
    for x in (-w, w):
        s.box(x - .006 if x > 0 else x - .004, x + .004 if x > 0 else x + .006, .3, .4, -.1, .1, "steel_dark", .004); s.cyl((x * 1.03, .36, -.07), (x * 1.03, .36, .07), .012, "steel", 10)   # a handle each end
    for x in (-.18, .18):
        for z in (-d - .004, d + .004): s.box(x - .03, x + .03, h - .1, h - .02, z - .006, z + .006, "steel", .003)   # latches over the seam
    s.box(-.16, .16, .17, .3, d - .002, d + .004, "label_pale", .002); s.box(-.14, .02, .2, .27, d + .004, d + .005, "label", 0)
    s.box(-w + .02, w - .02, .44, .48, d - .002, d + .003, "hazard", 0); s.box(-w + .02, w - .02, .44, .48, -d - .003, -d + .002, "hazard", 0)
BIG = dict(pump=(pump, .9, .7, .6), avionics=(avionics, .6, .7, .5), thruster=(thruster, .8, .8, .8), capacitor=(capacitor, .7, .7, .5), extractor=(folded, .9, .8, .8))
def big(n, f, seed):
    def go(): s = new("big_" + n, seed); f(s); return s
    return go
def mount(n, seed):
    """What stays behind: a bearing plate on the wall, two arms, cut ends of pipe and cable."""
    def go():
        _, w, h, d = BIG[n]; s = new("mount_" + n, seed); b = -d / 2
        s.prism(rrect(-w / 2 - .06, w / 2 + .06, -.1, h + .1, .03, 3), b - .0, b + .016, "rusty", .004); bolts(s, corners(w / 2 + .02, h / 2 + .06, 0, h / 2), b + .016, .016); s.prism(rrect(-w / 2 + .06, w / 2 - .06, .04, h - .04, .03, 3), b + .012, b + .02, "scorch", .001)
        for x in (-w / 2 - .03, w / 2 + .03): s.box(x - .02, x + .02, -.07, -.02, b + .01, d / 2 + .02, "iron", .004); s.box(x - .02, x + .02, h + .02, h + .07, b + .01, d / 2 + .02, "iron", .004)
        s.box(-w / 2 - .05, w / 2 + .05, -.07, -.03, d / 2 - .05, d / 2 - .01, "iron", .004)
        for i, (x, y, r, m) in enumerate(((-.16, .2, .035, "copper"), (.05, .42, .026, "steel"), (.2, .24, .05, "rusty"))): s.lathe((x, y, b + .016), Z, [(0, r + .025), (.012, r + .025), (.014, r), (.07 + .02 * i, r), (.07 + .02 * i, r * .8), (.03, r * .8), (.03, 0)], m, 24)
        K = __import__("wrecks"); K.wires(s, [(-.05, .3, b + .05), (.12, .5, b + .05)], 5); return s
    return go
def clampy():
    """A toggle clamp that bites a corner of the machine: jaw, screw, pad. 22 cm. "cut" is what the torch leaves."""
    s = new("clamp", 640); s.box(-.05, .05, -.075, .075, -.1, -.07, "iron", .006); s.node("whole"); s.prism([(-.045, -.07), (.045, -.07), (.045, -.02), (.02, .04), (.02, .075), (-.02, .075), (-.02, .04), (-.045, -.02)], -.075, .02, "paint_signal", .006); s.box(-.03, .03, .03, .09, -.04, .07, "paint_signal", .008); s.cyl((0, .06, .06), (0, -.0, .06), .016, "steel", 18); s.lathe((0, .0, .06), (0, -1, 0), [(0, .026), (.015, .032), (.03, .032), (.03, 0)], "rubber", 22); s.lathe((0, .09, .06), Y, [(0, .022), (.025, .022), (.025, 0)], "steel", 6); bolts(s, [(0, -.045)], .02, .014)
    s.node("cut"); r = s.r; s.prism([(-.045, -.07), (.045, -.07), (.045, -.035), (.02, -.022), (-.005, -.034), (-.025, -.02), (-.045, -.03)], -.075, .02, "paint_signal", .004)
    for i in range(16): x = r.uniform(-.042, .042); s.lathe((x, -.032 + r.uniform(-.004, .01), r.uniform(-.07, .015)), Y, [(-.004, 0), (0, r.uniform(.005, .01)), (.005, 0)], "scorch", 8)
    s.node("body"); return s
def isolator():
    """Red handle on a grey box: 30 x 36."""
    s = new("isolator", 641); s.prism(rrect(-.14, .14, -.17, .17, .02, 3), -.15, -.05, "paint_cool", .008); s.prism(rrect(-.115, .115, -.145, .145, .015, 3), -.052, -.04, "paint_signal", .004); s.lathe((0, 0, -.04), Z, [(0, .075), (.012, .075), (.018, .06), (.03, .06)], "iron", 36); s.box(-.11, -.03, .09, .13, -.04, -.0385, "label", 0); s.box(.03, .11, -.13, -.09, -.04, -.0385, "label", 0)
    for y in (-.17, .17): s.lathe((0, y, -.1), (0, 1 if y > 0 else -1, 0), [(-.01, .035), (.02, .035), (.022, .024), (.06, .024)], "steel", 22)
    bolts(s, corners(.1, .13), -.04, .009); s.node("handle", (0, 0, 0)); s.lathe((0, 0, -.012), Z, [(0, .05), (.03, .05), (.04, .035), (.04, 0)], "red", 28); s.box(-.026, .026, 0, .13, -.005, .022, "red", .01); s.lathe((0, .13, .008), Y, [(-.01, .02), (0, .026), (.03, .026), (.04, 0)], "red", 20); s.node("body"); return s

# ---------------------------------------------------------------- things to strip, 90 cm square, flat on a wall at z = 0
def strip(name, seed, n, piece, under):
    def go():
        s = new(name, seed); under(s, s.r)
        for i in range(n): s.node(f"piece{i}"); piece(s, s.r, i)
        s.node("body"); return s
    return go
def ribs(s, r):
    s.box(-.45, .45, -.45, .45, .0, .012, "scorch", 0)
    for x in (-.44, -.15, .15, .44): s.box(x - .016, x + .016, -.45, .45, .012, .07, "rusty", .003); s.box(x - .03, x + .03, -.45, .45, .066, .076, "rusty", .002)
    for y in (-.2, .23): s.tube([(-.45, y, .04), (.45, y, .04)], .014, "copper" if y > 0 else "paint_soot", 10)
def plates(s, r, i):
    x, y = -.3 + (i % 3) * .3, .225 - (i // 3) * .45; w, h = .144, .218; s.at = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(r.uniform(-.012, .012), 4, "Z"); c = .03; s.prism([(-w + c, -h), (w, -h), (w, h - c), (w - c, h), (-w, h), (-w, -h + c)], .078, .092, ("hull_e", "hull_b", "hull_a", "rusty")[r.randrange(4)], .004)
    bolts(s, [(a * (w - .022), b * (h - .035)) for a in (-1, 1) for b in (-1, 0, 1)], .092, .0085); s.box(-.05, .05, h - .07, h - .045, .092, .0926, "label", 0) if i % 2 else None; home(s)
def tray(s, r):
    s.box(-.43, .43, -.45, .45, .0, .008, "paint_dark", 0); [s.box(x - .01, x + .01, -.45, .45, .0, .11, "zinc", .002) for x in (-.43, .43)]; [s.box(-.43, .43, y - .02, y + .02, .008, .02, "zinc", .002) for y in (-.34, 0, .34)]
def loom(s, r, i):
    x = -.35 + i * .14; m = ("cable_blue", "rubber", "red", "copper", "rubber", "cable_blue")[i]
    for k in range(5): a = math.tau * k / 5; p = [(x + .027 * math.cos(a + t * 2) + .008 * math.sin(t * 7 + i), -.45 + t * .9, .055 + .027 * math.sin(a + t * 2) + .008 * math.sin(t * 5 + i * 2)) for t in [j / 14 for j in range(15)]]; s.tube(p, .0155, m, 10, .0)
    for y in (-.34, 0, .34): s.lathe((x + .003, y - .015, .055), Y, [(0, .03), (0, .05), (.03, .05), (.03, .03)], "plastic", 20)
def pipes_(s, r):
    for x, q in ((-.24, .07), (.06, .07), (.33, .05)): s.cyl((x, -.45, q + .03), (x, .45, q + .03), q, "rusty", 26); [s.box(x - q - .03, x + q + .03, y - .02, y + .02, 0, .04, "iron", .004) for y in (-.4, .4)]
def lag(s, r, i):
    x, q = ((-.24, .07), (.06, .07), (.33, .05))[i % 3]; y0 = -.42 + (i // 3) * .43; s.at = Matrix.Translation((x, y0, q + .03)); n = 5
    for k in range(n): s.lathe((0, k * .08, 0), Y, [(0, q), (.004, q + .03), (.04, q + .037), (.074, q + .03), (.078, q)], "insulation" if (i + k) % 5 else "foil", 26)
    for y in (.08, .31): s.lathe((0, y, 0), Y, [(0, q + .03), (0, q + .041), (.018, q + .041), (.018, q + .03)], "steel", 26)
    home(s)
def cabinet(s, r):
    s.prism(rrect(-.4, .4, -.36, .36, .02, 3), 0, .03, "paint_grey", .006); ring(s, -.42, .42, -.38, .38, .03, 0, .16, "paint_grey", .006); [s.box(-.39, .39, y - .012, y + .012, .03, .06, "zinc", .002) for y in (-.3, 0, .3)]; s.box(-.36, .36, .345, .375, .16, .1615, "hazard", 0)
    K = __import__("wrecks"); K.wires(s, [(-.2, -.2, .08), (.2, .1, .08)], 4, .2, .006)
def board(s, r, i):
    x = -.19 + .38 * i; s.box(x - .17, x + .17, -.31, .31, .065, .071, "pcb", .001); [s.box(x - .17, x + .17, y, y + .02, .05, .09, "plastic", .002) for y in (-.33, .31)]
    for k in range(26): w, h = r.uniform(.012, .05), r.uniform(.01, .04); a, b = x + r.uniform(-.12, .12), r.uniform(-.27, .27); s.box(a - w, a + w, b - h, b + h, .071, .071 + r.uniform(.006, .02), r.choice(("plastic_gloss", "plastic_gloss", "paint_cream", "iron", "brass")), .001)
    for k in range(5): s.lathe((x - .12 + k * .03, .25 - i * .46, .071), Z, [(0, .011), (.05, .011), (.052, 0)], "paint_blue", 16)
    for k in range(9): s.cyl((x + .1 + .0, -.2 + k * .03, .074), (x + .14, -.2 + k * .03, .074), .004, "copper", 6)

# ---------------------------------------------------------------- torch
def torch(held=True):
    """Points along -z: a cranked lance, two hoses, gauge and trigger."""
    s = new("hand_torch", 650, .16); s.limit = 9; z = (0, 0, -1)
    s.lathe((0, 0, .14), z, [(0, 0), (0, .03), (.01, .038), (.05, .04), (.06, .034), (.24, .032), (.25, .04), (.3, .04), (.31, .03), (.34, .024)], "paint_slate", 36); [s.lathe((0, 0, .04 - i * .016), z, [(0, .032), (.003, .0355), (.009, .0355), (.012, .032)], "rubber", 32) for i in range(7)]
    s.box(-.018, .018, .03, .062, -.12, .02, "paint_slate", .006); s.at = frame((0, .062, -.06), X, (0, .8, .6)); s.lathe((0, 0, 0), Z, [(0, .032), (.02, .034), (.024, .03)], "brass", 30); s.gauge(0, 0, .02, .026); home(s)
    s.tube([(0, 0, -.18), (0, 0, -.36), (0, -.035, -.47)], .0115, "copper", 14, .05); s.tube([(0, .024, -.17), (0, .024, -.37), (0, -.012, -.475)], .0065, "steel", 10, .05); [s.box(-.016, .016, -.014, .034, q, q + .01, "steel", .002) for q in (-.25, -.34)]
    d = V((0, -.3, -.95)).normalized(); p = V((0, -.033, -.465)); s.lathe(p, d, [(0, .0115), (.0, .019), (.03, .02), (.036, .015), (.09, .012), (.094, .006), (.085, 0)], "brass", 26); s.lathe(p + d * .036, d, [(0, .0155), (.03, .0145), (.03, .012)], "scorch", 24)
    s.box(-.006, .006, -.07, -.034, -.07, -.05, "red", .003); s.tube([(0, -.034, -.02), (0, -.088, -.03), (0, -.088, -.1), (0, -.034, -.11)], .005, "steel", 8, .02)
    for q, m in ((-.014, "cable_blue"), (.014, "red")): s.tube([(q, -.008, .13), (q * 1.4, -.02, .22), (q * 2 + .03, -.12, .34), (q * 2 + .09, -.3, .42)], .0095, m, 12, .08); s.cyl((q, -.008, .12), (q * 1.1, -.011, .155), .013, "brass", 6)
    if held: s.node("arms"); gloves_t(s); s.node("body")
    s.node("tip", tuple(p + d * .094)); s.box(p.x - .0005, p.x + .0005, p.y - .0345, p.y - .0335, p.z - .0905, p.z - .0895, "brass", 0); s.node("body"); return s
def carry():
    """The carrier's own hands, one node each, gripping at x = 0."""
    s = new("carry_hands", 651, .1); s.limit = 9
    for n, q in (("right", 1), ("left", -1)): s.node(n); gloves_t(s, [dict(q=q, wr=(q * .012, -.01, .05), el=(q * .1, -.13, .42))])
    s.node("body"); return s
def gloves_t(s, side=(dict(q=1, wr=(.034, -.083, .092), el=(.15, -.2, .37)), dict(q=-1, wr=(-.04, -.07, -.09), el=(-.2, -.24, .14)))):
    class P: pass
    p = P(); p.palm = None; p.curl = 2.0; p.side = side; hands(s, p, "suit_glove", 1.08, cuff=.02, anat=True)
    for d in p.side:
        W, E = V(d["wr"]), V(d["el"]); u = (E - W).normalized(); f = bunch(cap(W + u * .055, W + u * .42, .047, .062), W + u * .05, W + u * .42, .004, .045, (.1, .4, .7), .25, d["q"]); mesh(s, f, [min(W[i], (W + u * .42)[i]) - .09 for i in range(3)], [max(W[i], (W + u * .42)[i]) + .09 for i in range(3)], "suit_cloth", .012)

# ---------------------------------------------------------------- pictures for the inventory
def paste(s, k, m, skip=()):
    """Copies another model in, moved by m."""
    for c in k.nodes.values():
        st = 0; b = len(s.cur["v"]); s.cur["v"] += [m @ v for v in c["v"]]; R = m.to_3x3(); R.normalize()
        for i, f in enumerate(c["f"]):
            q = range(st, st + len(f)); st += len(f)
            if c["mat"][i] in skip: continue
            s.cur["f"].append([b + j for j in f]); s.cur["mat"].append(c["mat"][i]); s.cur["rnd"].append(c["rnd"][i]); s.cur["uv"] += [c["uv"][j] for j in q]; s.cur["wear"] += [c["wear"][j] for j in q]; s.cur["n"] += [(R @ c["n"][j]).normalized() for j in q]
def pic(f, k):
    def go(s, r): t = Set("t", 1); t.limit = 9; f(t); paste(s, t, Matrix.Scale(k, 4))
    return go
def torch_(s, r): paste(s, torch(False), Matrix.Translation((.02, .42, .0)) @ Matrix.Rotation(-math.pi / 2, 4, "Y") @ Matrix.Scale(1.5, 4))
def icell(s, r): cellbody(s, 0, 0, 0, 2.2)
IT_ = dict(torch=torch_, icell=icell, crate=pic(crate, 1.02 / 0.7), **{n: pic(f, 1.02 / max(w, h)) for n, (f, w, h, d) in BIG.items()})
def can_():
    s = new("canister", 600); canister(s); return s
ALL = {"canister": can_, "extractor": extractor, "clamp": clampy, "isolator": isolator, "hand_torch": torch, "carry_hands": carry, "strip0": strip("strip0", 620, 6, plates, ribs), "strip1": strip("strip1", 621, 6, loom, tray), "strip2": strip("strip2", 622, 6, lag, pipes_), "strip3": strip("strip3", 623, 2, board, cabinet),
    **{"big_" + n: big(n, v[0], 660 + i) for i, (n, v) in enumerate(BIG.items())}, "big_crate": big("crate", crate, 666), **{"mount_" + n: mount(n, 670 + i) for i, n in enumerate(BIG) if n != "extractor"}, **{"item_" + k: I_(k, 680 + i, f) for i, (k, f) in enumerate(IT_.items())}}
