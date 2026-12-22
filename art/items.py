"""Every item a person can carry. About one unit across, standing on y = 0, front towards +z. The inventory icon is a photograph of the same model."""
from ores import *
Y = (0, 1, 0); Z = (0, 0, 1); TAU = math.tau
def I_(name, seed, fn):
    def go(): s = Set("item_" + name, seed); s.limit, s.reach = 9, .35; fn(s, s.r); return s
    return go
def at(s, p=(0, 0, 0), ry=0., rx=0., rz=0.): s.at = Matrix.Translation(p) @ Matrix.Rotation(ry, 4, "Y") @ Matrix.Rotation(rx, 4, "X") @ Matrix.Rotation(rz, 4, "Z")
def home(s): s.at = I
def disc(s, p, ax, r, mat, h=.004, n=28): s.lathe(p, ax, [(0, r), (h, r), (h, 0)], mat, n)
def can(s, x, z, r, y0, y1, mat, shoulder=.05, n=36): s.lathe((x, y0, z), Y, [(0, 0), (0, r * .86), (.02, r), (y1 - y0 - shoulder, r), (y1 - y0 - shoulder * .4, r * .86), (y1 - y0, r * .5), (y1 - y0, 0)], mat, n)
def cross(s, x, y, z, w, mat, t=.006): s.box(x - w / 2, x + w / 2, y - w / 6, y + w / 6, z, z + t, mat, 0); s.box(x - w / 6, x + w / 6, y - w / 2, y + w / 2, z, z + t * .98, mat, 0)
def lies(s, r, fn, n):
    for x, z, k in spots(r, n): fn(s, r, x * .58, z * .58, k * .95)
def ore(fn):
    def go(s, r): mesh(s, U(chunk(r, (-.08, .16, 0), .4, .8, .012, 12, .004), chunk(r, (.28, .11, .16), .22, .8, .012, 10, .004), chunk(r, (.16, .1, -.26), .2, .8, .012, 10, .004), k=.012), (-.6, 0, -.6), (.6, .65, .6), "rock_broken", .022); keep = s.at; s.at = Matrix.Translation((-.08, .34, .04)); [fn(s, r, x * .5, z * .5, k * .95) for x, z, k in spots(r, 5)]; s.at = Matrix.Translation((.27, .22, .2)) @ Matrix.Rotation(.5, 4, "X"); fn(s, r, 0, 0, .75); s.at = keep
    return go
def steel_(s, r):
    for i in range(5): at(s, (r.uniform(-.015, .015), .035 + i * .085, r.uniform(-.012, .012)), r.uniform(-.05, .05)); s.box(-.5, .5, -.028, .028, -.32, .32, "steel", .007)
    home(s)
    for x in (-.26, .26): s.box(x - .026, x + .026, -.002 + .002, .437, .325, .334, "iron", .002); s.box(x - .026, x + .026, 0, .437, -.334, -.325, "iron", .002); s.box(x - .026, x + .026, .416, .424, -.334, .334, "iron", .002); s.box(x - .04, x + .04, .18, .26, .33, .345, "zinc", .004)
    s.box(-.1, .1, .423, .426, -.1, .1, "tag", 0); s.box(-.1, .1, .4262, .4268, .06, .1, "paint_signal", 0)
def wire(s, r):
    for y in (.0, .64): s.lathe((0, y, 0), Y, [(0, .0), (0, .48), (.01, .5), (.05, .5), (.06, .48), (.06, 0)], "plastic", 48)
    s.lathe((0, .06, 0), Y, [(0, .2), (.58, .2)], "plastic", 30)
    for i in range(15): y = .085 + i * .038; s.tube([((.385 + .006 * (i % 2)) * math.cos(a), y + a * .038 / TAU, (.385 + .006 * (i % 2)) * math.sin(a)) for a in [TAU * k / 44 for k in range(45)]], .0205, "copper", 10, .0)
    for k in range(5): a = TAU * k / 5 + .3; s.box(.25 * math.cos(a) - .05, .25 * math.cos(a) + .05, .7, .703, .25 * math.sin(a) - .05, .25 * math.sin(a) + .05, "void", 0)
    disc(s, (0, .7, 0), Y, .11, "tag"); disc(s, (0, .703, 0), Y, .05, "void"); s.tube([(.39, .6, .05), (.43, .5, .2), (.46, .3, .24), (.43, .12, .28)], .02, "copper", 10, .06)
def polymer(s, r):
    for x, z, y, a in ((-.27, .06, 0, .06), (.27, .03, 0, -.05), (0, 0, .33, .03)):
        at(s, (x, y, z), a); s.soft(-.25, .25, 0, .33, -.31, .31, "foil", .05, .02, 9, .006); s.box(-.16, .16, .06, .25, .318, .352, "tag", .002); s.box(-.16, .16, .19, .25, .3522, .3528, "paint_sea", 0); s.box(-.255, .255, .32, .336, -.02, .02, "plastic", .004)
    home(s)
def chem(s, r):
    s.lathe((0, 0, 0), Y, [(0, 0), (0, .34), (.02, .36), (.05, .355), (.3, .355), (.315, .378), (.335, .378), (.35, .355), (.6, .355), (.615, .378), (.635, .378), (.65, .355), (.87, .355), (.9, .36), (.93, .35), (.92, .325), (.9, .325), (.9, 0)], "paint_blue", 56); s.lathe((.17, .9, .1), Y, [(0, .06), (.02, .06), (.022, .05), (.04, .05), (.042, 0)], "steel", 20); s.lathe((-.2, .9, -.08), Y, [(0, .035), (.02, .035), (.022, 0)], "steel", 16)
    for a0, a1, y0, y1, mat, q in ((-.55, .55, .38, .58, "tag", .3575), (-.2, .2, .42, .56, "paint_signal", .3585)):
        n = 12; P_ = [(q * math.sin(a0 + (a1 - a0) * i / n), q * math.cos(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]; bm = bmesh.new(); lo = [bm.verts.new((x, y0, z)) for x, z in P_]; hi = [bm.verts.new((x, y1, z)) for x, z in P_]; [bm.faces.new((lo[i], lo[i + 1], hi[i + 1], hi[i])) for i in range(n)]; bm.normal_update(); s.add(bm, mat, 0)
def crate(s, w, h, d, mat="planks_pale", sl=3):
    for q in (-1, 1):
        for i in range(sl): y = h * i / sl; s.box(-w, w, y + .008, y + h / sl - .008, q * d - .012, q * d + .012, mat, .004); s.box(q * w - .012, q * w + .012, y + .008, y + h / sl - .008, -d, d, mat, .004)
        for z in (-d + .03, d - .03): s.box(q * (w - .04) - .025, q * (w - .04) + .025, 0, h + .01, z - .018, z + .018, mat, .004)
    s.box(-w, w, 0, .02, -d, d, mat, .003)
def organics(s, r):
    crate(s, .48, .34, .34); s.box(-.46, .46, .02, .2, -.32, .32, "soil", 0)
    for i in range(15):
        x, z = -.36 + (i % 5) * .18 + r.uniform(-.02, .02), -.2 + (i // 5) * .2 + r.uniform(-.02, .02); m = ("tomato", "cabbage", "ore_pear")[(i * 7 + i // 5) % 3]; q = .105
        if m == "cabbage": mesh(s, drape(ell((x, .29, z), (.115, .1, .115)), .006, i, 60, 30), (x - .15, .15, z - .15), (x + .15, .43, z + .15), "cabbage", .014); [blade(s, V((x, .26, z)), (math.cos(a) * 1.2, .9, math.sin(a) * 1.2), .15, .07, .9, "cabbage", 4) for a in [TAU * k / 5 for k in range(5)]]
        elif m == "tomato": mesh(s, ell((x, .29, z), (q, q * .85, q)), (x - .13, .17, z - .13), (x + .13, .41, z + .13), "tomato", .014); [blade(s, V((x, .375, z)), (math.cos(a), .25, math.sin(a)), .05, .014, .3, "leaf", 3) for a in [TAU * k / 5 for k in range(5)]]
        else: mesh(s, U(ell((x, .27, z), (.085, .085, .085)), ell((x + .01, .36, z), (.045, .08, .045)), k=.06), (x - .12, .15, z - .12), (x + .12, .47, z + .12), "tomato2", .014); s.cyl((x + .01, .43, z), (x + .025, .48, z), .006, "bark", 6)
def textile(s, r):
    for y, z, m in ((.165, .19, "cloth_sea"), (.165, -.18, "cloth_rust"), (.455, .0, "cloth_canvas")):
        s.cyl((-.52, y, z), (.52, y, z), .045, "sacking", 18); s.lathe((-.5, y, z), (1, 0, 0), [(0, .045)] + [(0.0 if k % 2 else .006, .05 + k * .0095) for k in range(12)] + [(.012, .163), (.988, .163)] + [(1.0 if k % 2 else .994, .155 - k * .0095) for k in range(12)] + [(1, .045)], m, 40); s.bar([(z + .155, y + .02), (z + .17, y - .02), (z + .168, y - .09), (z + .156, y - .09), (z + .158, y - .02), (z + .145, y + .02)], -.49, .49, m, .002)
    for x in (-.28, .28): s.tube([(x, .165 + .17 * math.sin(a), .19 + .17 * math.cos(a)) for a in [TAU * k / 28 for k in range(29)]], .006, "tag", 6)
def electronics(s, r):
    s.box(-.5, .5, .06, .078, -.36, .36, "pcb", .002)
    for x in (-.46, .46):
        for z in (-.32, .32): s.cyl((x, 0, z), (x, .095, z), .016, "brass", 10)
    s.box(-.2, .1, .078, .1, -.14, .16, "plastic", .003); s.box(-.15, .05, .1, .112, -.09, .11, "steel", .003)
    for i in range(14): p = -.18 + i * .0202; [s.box(p - .004, p + .004, .078, .084, q, q + .03, "brass", 0) for q in (-.17, .16)]; z = p + .06 - .02; [s.box(q, q + .03, .078, .084, z - .004 + .03, z + .004 + .03, "brass", 0) for q in (-.23, .1)]
    for x, z, w, d in ((.32, .22, .09, .045), (.32, .08, .09, .045), (.32, -.06, .09, .045), (-.36, -.22, .06, .06), (-.36, .0, .05, .05)): s.box(x - w, x + w, .078, .11, z - d, z + d, "plastic", .004); [s.box(x - w + .014 + i * (2 * w - .028) / 5 - .005, x - w + .014 + i * (2 * w - .028) / 5 + .005, .078, .088, z - d - .02, z + d + .02, "steel", 0) for i in range(6)]
    for i, x in enumerate((-.42, -.33, -.24)): s.lathe((x, .078, .27), Y, [(0, .034), (.004, .036), (.008, .032), (.012, .036), (.13, .036), (.135, .03), (.133, 0)], "paint_navy" if i < 2 else "copper", 20)
    s.lathe((.14, .078, -.26), Y, [(0, .07), (.02, .085), (.06, .085), (.08, .07), (.08, .035), (0, .035)], "copper", 30); s.box(.26, .46, .078, .15, -.33, -.22, "plastic", .004); [s.box(.275 + i * .035, .295 + i * .035, .1, .13, -.335, -.329, "brass", 0) for i in range(5)]
    for i in range(16): x, z = r.uniform(-.1, .22), r.choice((.22, .25, .28, .31, -.2)); s.box(x - .012, x + .012, .078, .09, z - .007, z + .007, r.choice(("plastic", "sacking", "steel")), .001)
def gear(s, c, ax, R, w, n, mat, hole=.3):
    k = s.at; s.at = facing(c, ax); pts = []
    for i in range(n): a = TAU * i / n; d = TAU / n; pts += [(R * .84 * math.cos(a), R * .84 * math.sin(a)), (R * .86 * math.cos(a + d * .18), R * .86 * math.sin(a + d * .18)), (R * math.cos(a + d * .32), R * math.sin(a + d * .32)), (R * math.cos(a + d * .62), R * math.sin(a + d * .62)), (R * .86 * math.cos(a + d * .78), R * .86 * math.sin(a + d * .78))]
    s.prism(pts, -w, w, mat, .004); s.lathe((0, 0, w), Z, [(0, R * .66), (-.012, R * .64), (-.012, R * .42), (.004, R * .4), (.02, R * hole), (.02, 0)], "iron", 40); s.at = k
def machine(s, r):
    gear(s, (-.06, .43, -.06), Z, .43, .075, 24, "steel"); s.cyl((-.06, .43, -.2), (-.06, .43, .3), .07, "steel", 28, .008); s.box(-.075, -.045, .495, .51, .1, .28, "iron", .002); gear(s, (.36, .2, .16), Z, .2, .06, 13, "brass"); s.cyl((.36, .2, .0), (.36, .2, .32), .035, "steel", 18)
    s.lathe((-.36, .0, .28), Y, [(0, 0), (0, .15), (.01, .16), (.09, .16), (.1, .15), (.1, .105), (.085, .1), (.085, .075), (.1, .07), (.1, .05), (0, .05)], "steel", 36); [s.lathe((-.36 + .0875 * math.cos(a), .092, .28 + .0875 * math.sin(a)), Y, [(-.02, 0), (-.014, .014), (0, .0165), (.01, .012), (.015, 0)], "mirror", 10) for a in [TAU * k / 10 for k in range(10)]]
    s.lathe((.08, .0, .36), Y, [(0, 0), (0, .055), (.035, .055), (.036, .03), (.16, .03), (.165, .026), (.165, 0)], "zinc", 6)
def arms(s, r):
    s.box(-.56, .56, .0, .2, -.26, .26, "paint_olive", .018); s.box(-.56, .56, .206, .29, -.26, .26, "paint_olive", .018); s.box(-.55, .55, .195, .212, -.25, .25, "rubber", .004)
    for x in (-.45, -.15, .15, .45): s.box(x - .03, x + .03, 0, .29, .258, .27, "paint_olive", .005); s.box(x - .03, x + .03, .284, .296, -.25, .25, "paint_olive", .005)
    for x in (-.31, .31): s.box(x - .045, x + .045, .13, .26, .26, .278, "steel", .005); s.box(x - .03, x + .03, .16, .23, .278, .29, "steel", .004)
    s.tube([(-.1, .16, .262), (-.1, .16, .31), (.1, .16, .31), (.1, .16, .262)], .012, "rubber", 10, .02); s.box(-.24, .24, .291, .294, -.1, .12, "tag", 0); s.box(-.24, .24, .2942, .2948, .06, .12, "yard_red", 0); s.tube([(.31, .2, .29), (.34, .12, .3), (.4, .08, .29)], .004, "steel", 6); s.box(.385, .44, .03, .09, .275, .285, "yard_red", .003)
def spirits(s, r):
    s.lathe((0, 0, 0), Y, [(.02, 0), (0, .16), (.008, .2), (.02, .215), (.5, .215), (.58, .2), (.66, .12), (.7, .075), (.72, .068), (.9, .066), (.9, .078), (.93, .078), (.935, .06), (.935, 0)], "bottle_amber", 44); s.lathe((0, .905, 0), Y, [(0, .082), (.005, .085), (.1, .08), (.105, .07), (.105, 0)], "hide_oxblood", 28); s.lathe((0, .13, 0), Y, [(0, .2165), (.0, .2185), (.3, .2185), (.3, .2165)], "tag", 44); s.lathe((0, .37, 0), Y, [(0, .2187), (.02, .2192), (.03, .2187)], "brass", 44); s.lathe((0, .16, 0), Y, [(0, .2187), (.01, .2192), (.015, .2187)], "brass", 44)
def scrap(s, r):
    for i, (m, a) in enumerate((("hull_steel", .1), ("paint_signal", .9), ("rusty", 2.0), ("zinc", 2.8), ("hull_navy", 3.9), ("rusty", 5.0))):
        at(s, (math.cos(a) * .14, .1 + .065 * i, math.sin(a) * .12), a, r.uniform(-.5, .5), r.uniform(-.45, .45)); w, h = r.uniform(.2, .34), r.uniform(.14, .24); n = 11; P_ = [((w * (1 if k < n else 1) * (math.copysign(1, math.cos(t)) * min(1, abs(math.cos(t)) * 1.35)) * r.uniform(.82, 1.05)), h * math.copysign(1, math.sin(t)) * min(1, abs(math.sin(t)) * 1.35) * r.uniform(.8, 1.08)) for k, t in enumerate([TAU * q / n for q in range(n)])]; s.at = s.at @ Matrix.Rotation(-1.57, 4, "X"); s.prism(P_, -.012, .012, m, .004); [s.lathe((r.uniform(-w, w) * .6, h * .6 * q, .012), Z, [(0, .014), (.008, .012), (.012, 0)], "steel", 10) for q in (-1, 1)]
    home(s); s.tube([(-.4, .05, .25), (-.15, .18, .36), (.2, .1, .34), (.38, .28, .2), (.45, .5, .05)], .03, "copper", 12, .08); s.tube([(-.3, .4, -.2), (-.1, .62, 0), (.12, .55, .12), (.2, .42, .25)], .012, "yard_red", 8, .1); gear(s, (-.3, .17, .34), (.3, .4, 1), .14, .03, 11, "iron")
def ration(s, r):
    s.soft(-.34, .34, .02, .66, -.13, .13, "foil", .05, .03, 14, .012); [s.box(-.33 + .0, .33, y, y + .012, -.02, .02, "foil", .002) for y in (0, .012, .655, .668, .681)]; s.box(-.335, .335, .68, .74, -.012, .012, "foil", .003); s.box(-.22, .22, .12, .5, .152, .182, "tag", .002); s.box(-.22, .22, .38, .5, .1822, .184, "paint_ochre", 0); s.lathe((.12, .22, .182), Z, [(0, .06), (.002, .06), (.002, 0)], "paint_ochre", 24)
def water(s, r):
    s.lathe((0, 0, 0), Y, [(.01, 0), (0, .2), (.02, .225), (.07, .235), (.5, .235), (.58, .21), (.64, .13), (.66, .115), (.72, .115), (.72, 0)], "flask", 48); s.lathe((0, .7, 0), Y, [(0, .13), (.005, .135), (.12, .135), (.13, .12), (.13, 0)], "plastic", 24); [s.box(.133 * math.cos(a) - .006, .133 * math.cos(a) + .006, .715, .81, .133 * math.sin(a) - .006, .133 * math.sin(a) + .006, "plastic", .002) for a in [TAU * k / 16 for k in range(16)]]
    s.tube([(-.1, .83, 0), (-.085, .95, 0), (.085, .95, 0), (.1, .83, 0)], .018, "plastic", 10, .05); s.lathe((0, .17, 0), Y, [(0, .236), (.003, .246), (.16, .246), (.163, .236)], "rubber", 48); s.lathe((0, .4, 0), Y, [(0, .2355), (.0, .2375), (.035, .2375), (.035, .2355)], "white", 48); s.lathe((0, .0, 0), Y, [(0, .2), (-.0, .215), (.015, .229), (.025, .229)], "steel", 48)
def feast(s, r):
    s.lathe((0, 0, 0), Y, [(0, 0), (0, .3), (.01, .32), (.035, .5), (.045, .52), (.05, .515), (.04, .48), (.02, .33), (.018, 0)], "tile", 56); mesh(s, drape(U(ell((-.12, .09, -.02), (.25, .1, .18)), ell((.08, .08, .04), (.12, .08, .11)), k=.06), .008, 3, 40, 40), (-.42, .0, -.26), (.26, .25, .22), "roast", .014)
    for i in range(7): a = r.uniform(0, 6); x, z = .26 + r.uniform(-.07, .1), r.uniform(-.2, .16); s.cyl((x, .06, z), (x + .09 * math.cos(a), .075, z + .09 * math.sin(a)), .026, "tomato2", 12, .006, .014)
    for i in range(11): x, z = .05 + r.uniform(-.14, .14), -.28 + r.uniform(-.06, .06); mesh(s, ell((x, .06, z), (.03, .03, .03)), (x - .045, .015, z - .045), (x + .045, .105, z + .045), "cabbage", .011)
    for i in range(6): blade(s, V((-.12 + r.uniform(-.1, .1), .17, r.uniform(-.06, .06))), (r.uniform(-1, 1), .6, r.uniform(-1, 1)), .1, .02, .6, "leaf", 4)
    for i in range(3): mesh(s, drape(ell((.02 + i * .1 - .2, .065, .27 - abs(i - 1) * .02), (.065, .05, .05)), .004, i, 50, 50), (-.32 + i * .1, 0, .16), (.0 + i * .1 + .02, .14, .36), "potato", .013)
    s.box(-.62, -.6, .0, .012, -.3, .26, "steel", .003)
    for x in (-.64, -.62, -.6, -.58): s.box(x - .003, x + .003, .002, .012, -.42, -.28, "steel", .001)
def bandage(s, r):
    s.lathe((-.19, .3, 0), (1, 0, 0), [(0, .06)] + [((.0 if k % 2 else .008), .07 + k * .0135) for k in range(17)] + [(.01, .3), (.37, .3)] + [((.38 if k % 2 else .372), .29 - k * .0135) for k in range(17)] + [(.38, .06)], "gauze", 48); s.bar([(.02, 0), (.62, 0), (.625, .012), (.02, .014)], -.19, .19, "gauze", .002); s.bar([(.0, .0), (.05, 0), (.29, .22), (.3, .3), (.29, .3), (.27, .23)], -.19, .19, "gauze", .002); s.box(-.05, .05, .014, .018, .36, .5, "yard_red", 0); s.box(-.07 + .0, .07, .0142, .0182, .4, .46, "yard_red", 0); s.box(-.13, -.06, .595, .61, -.06, .06, "steel", .003)
def splint(s, r):
    for z in (-.15, .15): s.soft(-.55, .55, .1, .17, z - .075, z + .075, "foil", .03, .004, 8); s.soft(-.54, .54, .165, .2, z - .07, z + .07, "cloth_canvas", .015, .006, 8)
    for x in (-.34, .0, .34): s.box(x - .055, x + .055, .2, .214, -.25, .25, "cloth_navy", .004); s.box(x - .055, x + .055, .06, .075, -.25, .25, "cloth_navy", .004); [s.box(x - .055, x + .055, .06, .214, q * .25 - .007, q * .25 + .007, "cloth_navy", .004) for q in (-1, 1)]; ring(s, x - .065, x + .065, .1, .18, .014, .255, .268, "plastic", .003)
def case(s, w, h, d, mat, lid=.36):
    s.box(-w, w, 0, lid - .006, -d, d, mat, .022); s.box(-w, w, lid + .006, h, -d, d, mat, .022); s.box(-w + .008, w - .008, lid - .01, lid + .01, -d + .008, d - .008, "rubber", .002)
    for x in (-w * .6, w * .6): s.box(x - .05, x + .05, lid - .07, lid + .05, d, d + .016, "steel", .005); s.box(x - .035, x + .035, lid - .05, lid - .01, d + .016, d + .026, "plastic", .004)
    s.tube([(-.15, h, 0), (-.15, h + .09, 0), (.15, h + .09, 0), (.15, h, 0)], .02, "plastic", 12, .03); [s.box(x - .035, x + .035, h - .004, h + .012, -.03, .03, "steel", .004) for x in (-.15, .15)]
def medkit(s, r): case(s, .46, .56, .19, "yard_red"); cross(s, 0, .18, .19, .26, "white")
def trauma(s, r): case(s, .54, .6, .26, "paint_signal", .4); cross(s, -.2, .18, .26, .26, "white"); s.box(.04, .44, .08, .28, .26, .264, "tag", 0); s.box(-.545, .545, .46, .5, -.265, .265, "tape_bright", .002); [s.box(q * .54 - .012, q * .54 + .012, 0, .6, z - .05, z + .05, "plastic", .006) for q in (-1, 1) for z in (-.2, .2)]
def stim(s, r):
    at(s, (0, .17, 0), 0, 0, .12); a = (1, 0, 0); s.lathe((-.34, 0, 0), a, [(0, 0), (0, .06), (.01, .12), (.04, .125), (.05, .11), (.05, .1)], "plastic", 32); s.lathe((-.3, 0, 0), a, [(0, .1), (.5, .1), (.53, .085), (.56, .05), (.56, 0)], "lens_clear", 32); s.lathe((-.14, 0, 0), a, [(0, 0), (0, .086), (.33, .086), (.36, .07), (.37, 0)], "stim_fluid", 32); s.lathe((-.2, 0, 0), a, [(0, 0), (0, .092), (.05, .092), (.05, 0)], "rubber", 28); s.cyl((-.5, 0, 0), (-.18, 0, 0), .03, "steel", 14); s.lathe((-.56, 0, 0), a, [(0, 0), (0, .1), (.01, .11), (.035, .11), (.04, .1), (.04, 0)], "paint_signal", 28); s.lathe((.25, 0, 0), a, [(0, .055), (.02, .06), (.1, .05), (.13, .025), (.14, .012)], "plastic", 20); s.lathe((.38, 0, 0), a, [(0, .008), (.2, .006), (.225, 0)], "steel", 10); [s.box(-.2 + i * .07, -.197 + i * .07, -.03, .03, .1, .1015, "plastic", 0) for i in range(6)]; home(s)
def patch(s, r):
    at(s, (0, .42, 0), 0, -.45); s.prism(rrect(-.44, .44, -.42, .42, .1, 5), -.016, .016, "paint_signal", .008); s.prism(rrect(-.33, .33, -.31, .31, .07, 5), .014, .032, "steel", .006); [s.bolt(x, y, .016, .026) for x in (-.385, 0, .385) for y in (-.365, 0, .365) if x or y]; s.box(-.16, .16, -.08, .1, .032, .035, "tag", 0); s.box(-.3, .3, -.2, -.16, .032, .0335, "hazard", 0); s.prism(rrect(-.43, .43, -.41, .41, .09, 5), -.035, -.014, "rubber", .006); home(s); s.tube([(-.25, .02, -.2), (.25, .02, -.2)], .02, "rubber", 8)
def cable(s, r):
    pts = [((.33 + .035 * math.sin(a * 1.31)) * math.cos(a), .06 + .042 * a / TAU * 1.6 + .015 * math.sin(a * 2.3), (.33 + .035 * math.sin(a * 1.31)) * math.sin(a)) for a in [TAU * k / 30 for k in range(30 * 5 + 1)]]; s.tube(pts, .04, "cable_blue", 12); s.tube([pts[-1], (.36, .42, .16), (.34, .46, .36)], .04, "cable_blue", 12, .06)
    for a in (1.1, 3.3, 5.2): c = V((.33 * math.cos(a), .21, .33 * math.sin(a))); s.at = frame(c, (math.cos(a), 0, math.sin(a)), (-math.sin(a), 0, math.cos(a))); ring(s, -.095, .095, -.21, .21, .014, -.025, .025, "cloth_signal", .004); home(s)
    s.lathe((.335, .46, .35), (0, 0, 1), [(0, .04), (.01, .06), (.03, .068), (.14, .068), (.15, .075), (.2, .075), (.2, .062), (.18, .06), (.18, 0)], "plastic", 28); [s.cyl((.335 + .03 * math.cos(a), .46 + .03 * math.sin(a), .52), (.335 + .03 * math.cos(a), .46 + .03 * math.sin(a), .585), .0095, "brass", 10) for a in (.5, 2.6, 4.7)]
def sealant(s, r): s.lathe((0, 0, 0), Y, [(.01, 0), (.0, .15), (.005, .17), (.03, .175), (.64, .175), (.65, .18), (.67, .18), (.68, .15), (.69, .07), (.72, .05), (.78, .048), (.98, .016), (.98, .008), (.9, 0)], "white", 40); s.lathe((0, .17, 0), Y, [(0, .176), (0, .178), (.34, .178), (.34, .176)], "paint_fern", 40); s.lathe((0, .3, 0), Y, [(0, .1785), (.0, .1795), (.1, .1795), (.1, .1785)], "tag", 40); s.lathe((0, .7, 0), Y, [(0, .06), (.005, .072), (.03, .072), (.035, .055)], "paint_fern", 20)
def parts(s, r):
    ring_(s, -.47, .47, -.33, .33, .02, 0, .12, "plastic", .006); s.box(-.46, .46, 0, .015, -.32, .32, "plastic", 0); s.box(-.46, .46, .015, .06, -.3, .3, "sacking", .004); s.lathe((-.26, .06, -.04), Y, [(0, .15), (.02, .16), (.04, .16), (.05, .13), (.4, .13), (.42, .12), (.42, .05), (.5, .045), (.5, 0)], "steel", 32); [s.box(-.26 + .13 * math.cos(a) - .008, -.26 + .13 * math.cos(a) + .008, .13, .42, -.04 + .13 * math.sin(a) - .012, -.04 + .13 * math.sin(a) + .012, "paint_slate", .002) for a in [TAU * k / 14 for k in range(14)]]
    gear(s, (.12, .1, .12), Y, .17, .035, 16, "brass"); s.lathe((.31, .06, -.14), Y, [(0, .09), (.05, .09), (.055, .06), (.26, .06), (.265, .075), (.3, .075), (.3, .04), (.1, .04)], "copper", 26); [s.lathe((x, .06, z), Y, [(0, 0), (0, .045), (.05, .045), (.05, .025), (.02, .025)], "zinc", 6) for x, z in ((.34, .1), (.38, .22), (.28, .25))]; s.tube([(.02 + .05 * math.cos(a), .09 + .012 * a, -.2 + .05 * math.sin(a)) for a in [TAU * k / 14 for k in range(60)]], .0085, "steel", 8); s.tube([(-.4, .085, .26), (-.1, .09, .24), (.1, .085, .28)], .016, "yard_red", 8, .05)
def o2can(s, r): s.lathe((0, 0, 0), Y, [(.02, 0), (0, .12), (.02, .18), (.06, .2), (.62, .2), (.72, .17), (.78, .1), (.8, .06), (.82, .06), (.82, 0)], "white", 44); s.lathe((0, .46, 0), Y, [(0, .201), (0, .203), (.12, .203), (.12, .201)], "paint_sea", 44); s.lathe((0, .1, 0), Y, [(0, .201), (0, .2025), (.26, .2025), (.26, .201)], "tag", 44); s.lathe((0, .8, 0), Y, [(0, .07), (.05, .07), (.06, .05), (.1, .045), (.1, 0)], "brass", 8); s.lathe((.04, .86, 0), (1, 0, 0), [(0, .032), (.09, .032), (.095, .04), (.12, .04), (.12, 0)], "steel", 18); s.lathe((0, .9, 0), Y, [(0, .04), (.01, .09), (.02, .095), (.035, .095), (.045, .085), (.05, .03), (.05, 0)], "yard_red", 10); s.gauge(-.0, .84, .07, .04); s.lathe((0, -.0, 0), Y, [(0, .17), (0, .205), (.05, .209), (.055, .2)], "rubber", 44)
def cell(s, r):
    s.box(-.26, .26, .03, .5, -.19, .19, "paint_signal", .02); s.box(-.27, .27, .48, .74, -.2, .2, "plastic", .018); s.box(-.27, .27, 0, .05, -.2, .2, "plastic", .012); [s.lathe((x, .735, 0), Y, [(0, .07), (.015, .07), (.018, .05), (.08, .05), (.085, .042), (.085, 0)], m, 24) for x, m in ((-.13, "copper"), (.13, "steel"))]; s.box(-.19, .19, .54, .68, .199, .204, "void", .002); [s.box(-.165 + i * .085, -.1 + i * .085, .565, .655, .204, .207, "glow_green", 0) for i in range(4)]; s.box(-.17, .17, .12, .38, .19, .193, "tag", 0); s.prism([(-.02, .3), (.05, .3), (.02, .22), (.07, .22), (-.03, .08), (-.005, .18), (-.06, .18)], .193, .1945, "void", 0); [s.box(x - .01, x + .01, .07, .46, q * .19 - .012, q * .19 + .012, "paint_signal", .004) for x in (-.22, .22) for q in (-1, 1)]
def suit(s, r):
    s.soft(-.36, .36, .0, .2, -.28, .28, "suit", .07, .02, 12, .01); s.soft(-.34, .34, .17, .34, -.26, .26, "suit", .07, .02, 12, .01); s.box(-.045, .045, .0, .35, -.3, .3, "hide_black", .01); s.box(-.06, .06, .12, .2, .29, .31, "steel", .004)
    s.lathe((0, .33, 0), Y, [(0, .24), (.01, .255), (.04, .255), (.05, .24)], "steel", 44); h = U(ell((0, .62, 0), (.27, .28, .28)), cap((0, .4, 0), (0, .5, 0), .22, .24), k=.05); w = ell((0, .63, .2), (.2, .155, .2)); mesh(s, both(sub(h, grow(w, .004), .008), lambda P: .37 - P[:, 1], .01), (-.32, .34, -.32), (.32, .93, .34), "suit_shell", .012); mesh(s, both(grow(h, -.004), grow(w, .012), .004), (-.3, .4, .0), (.3, .85, .34), "visor", .012)
    for q in (-1, 1): s.lathe((q * .255, .6, -.02), (q, 0, 0), [(0, .08), (.02, .08), (.03, .065), (.035, 0)], "plastic", 26); s.box(q * .165 - .03, q * .165 + .03, .78, .835, .06, .17, "plastic", .01); s.lathe((q * .165, .808, .17), Z, [(0, .018), (.004, .018), (.004, 0)], "glow_lamp_cold", 14)
def drill_(s, r):
    k = drill(False); m = Matrix.Translation((.02, .42, .0)) @ Matrix.Rotation(-math.pi / 2 - .0, 4, "Y") @ Matrix.Scale(1.65, 4)
    for c in k.nodes.values():
        keep = [i for i, x in enumerate(c["mat"]) if x not in ("suit_glove", "suit_cloth")]; st = 0; starts = []
        for f in c["f"]: starts.append(st); st += len(f)
        b = len(s.cur["v"]); s.cur["v"] += [m @ v for v in c["v"]]
        for i in keep: f = c["f"][i]; s.cur["f"].append([b + j for j in f]); s.cur["mat"].append(c["mat"][i]); s.cur["rnd"].append(c["rnd"][i]); q = range(starts[i], starts[i] + len(f)); s.cur["uv"] += [c["uv"][j] for j in q]; s.cur["wear"] += [c["wear"][j] for j in q]; s.cur["n"] += [(m.to_3x3() @ c["n"][j]).normalized() for j in q]
def recorder(s, r):
    s.box(-.5, .5, 0, .05, -.26, .26, "steel", .008); s.box(-.46, .12, .05, .46, -.24, .24, "recorder", .016); s.lathe((.12, .27, 0), (1, 0, 0), [(0, .21), (.3, .21), (.34, .19), (.37, .12), (.37, 0)], "recorder", 44); [s.lathe((x, .27, 0), (1, 0, 0), [(0, .2105), (.0, .214), (.03, .214), (.03, .2105)], "tape_bright", 44) for x in (.2, .3)]; s.box(-.462, .122, .2, .25, -.242, .242, "tape_bright", .001); s.box(-.38, .04, .29, .42, .24, .243, "tag", 0); s.box(-.38, -.1, .08, .16, .24, .243, "plastic", .003); s.lathe((.04, .12, .24), Z, [(0, .02), (.006, .018), (.01, 0)], "glow_red", 16)
    s.tube([(-.36, .46, .0), (-.36, .56, 0), (.02, .56, 0), (.02, .46, 0)], .018, "steel", 10, .04); s.cyl((-.5, .3, .08), (-.46, .3, .08), .05, "steel", 18); s.cyl((-.5, .3, -.08), (-.46, .3, -.08), .04, "brass", 18); [s.bolt(x, y, .24, .014) for x in (-.43, .09) for y in (.08, .43)]
def parcel(s, r):
    """A courier's parcel: a box in a grey composite wrap, a strap round it each way, a printed label."""
    s.box(-.42, .42, 0, .44, -.3, .3, "cloth_canvas", .03)
    s.box(-.06, .06, -.005, .445, -.305, .305, "webbing", .004); s.box(-.425, .425, -.005, .445, -.05, .05, "webbing", .004); s.box(.1, .34, .44, .446, .08, .26, "label", .004)
def blue(mat):
    def go(s, r):
        at(s, (0, .44, 0), 0, -.35); s.prism(rrect(-.36, .36, -.44, .44, .05, 4), -.03, .03, "plastic", .008); s.prism(rrect(-.31, .31, -.2, .39, .02, 3), .028, .033, "void", .002); s.box(-.29, .29, -.18, .37, .033, .0345, mat, 0)
        for i in range(5): s.box(-.25, -.25 + .5 * (1, .7, .85, .5, .62)[i], -.14 + i * .05, -.125 + i * .05, .0346, .0352, "void", 0)
        gear(s, (.08, .23, .035), Z, .1, .0015, 14, "void"); [s.box(-.26, -.1, .15 + i * .06, .155 + i * .06, .0346, .0352, "void", 0) for i in range(3)]; s.box(-.12, .12, -.38, -.28, .03, .045, "brass", .003); [s.box(-.1 + i * .032, -.084 + i * .032, -.37, -.29, .045, .0465, "plastic", 0) for i in range(7)]; [s.box(q * .35 - .02, q * .35 + .02, -.2, .2, -.033, .036, "rubber", .006) for q in (-1, 1)]; home(s)
    return go
def airtank(s, r):
    """An air bottle for a base's tanks: a fat white cylinder with a sea-blue band and a label, a brass valve and a steel guard ring over it."""
    s.lathe((0, 0, 0), Y, [(.02, 0), (0, .2), (.03, .27), (.08, .28), (.66, .28), (.76, .23), (.82, .12), (.84, .06), (.86, .06), (.86, 0)], "white", 44); s.lathe((0, .5, 0), Y, [(0, .281), (0, .283), (.1, .283), (.1, .281)], "paint_sea", 44)
    s.lathe((0, .16, 0), Y, [(0, .281), (0, .2825), (.24, .2825), (.24, .281)], "tag", 44); s.lathe((0, .86, 0), Y, [(0, .06), (.05, .06), (.07, .045), (.12, .04), (.12, 0)], "brass", 10); s.lathe((.03, .93, 0), (1, 0, 0), [(0, .03), (.08, .03), (.085, .038), (.11, .038), (.11, 0)], "steel", 16)
    s.lathe((0, .84, 0), Y, [(0, .17), (.015, .17), (.015, .155), (0, .155)], "steel", 24)
def fuelrod(s, r):
    """A reactor fuel rod in its carrying cask: a long steel cylinder with black and yellow rings at each end, a lit window down its side, lifting lugs on its cap."""
    s.lathe((0, 0, 0), Y, [(.02, 0), (0, .1), (.03, .12), (.9, .12), (.94, .1), (.96, .05), (.96, 0)], "steel", 32)
    for y in (.1, .82): s.lathe((0, y, 0), Y, [(0, .121), (0, .123), (.06, .123), (.06, .121)], "hazard", 32)
    s.box(-.02, .02, .3, .7, .118, .125, "glow_cold", 0)
    for x in (-.06, .06): s.box(x - .012, x + .012, .96, 1.02, -.02, .02, "steel_dark", .004)
    s.cyl((-.07, 1.01, 0), (.07, 1.01, 0), .012, "steel_dark", 8)
def greens(s, r):
    """Fresh greens from a base's greenhouse: a clear tray of leaves and sprouts."""
    s.box(-.16, .16, 0, .06, -.11, .11, "glass_frost", .01)
    for i in range(9):
        a = r.uniform(0, 6.28); d = r.uniform(0, .08); x, z = d * math.cos(a) * 1.3, d * math.sin(a); s.soft(x - .04, x + .04, .05, .1 + r.uniform(0, .04), z - .03, z + .03, "paint_fern", .02, .01, 3)
def helium3(s, r):
    """Helium-3 from a giant's air: two squat pressure flasks, white with a cold blue band and hazard rings, in a dark steel cradle with a lit gauge window."""
    s.box(-.46, .46, 0, .06, -.24, .24, "steel_dark", .01)
    for x in (-.22, .22):
        s.lathe((x, .06, 0), Y, [(.02, 0), (0, .16), (.03, .2), (.08, .21), (.56, .21), (.64, .17), (.69, .09), (.7, .05), (.72, .05), (.72, 0)], "white", 40); s.lathe((x, .36, 0), Y, [(0, .211), (0, .213), (.08, .213), (.08, .211)], "paint_blue", 40)
        for y in (.14, .6): s.lathe((x, y, 0), Y, [(0, .211), (0, .2125), (.03, .2125), (.03, .211)], "hazard", 40)
        s.lathe((x, .78, 0), Y, [(0, .05), (.04, .05), (.06, .035), (.09, .03), (.09, 0)], "brass", 10); s.box(x - .02, x + .02, .28, .48, .205, .215, "glow_cold", 0)
    for y in (.2, .55): s.box(-.46, .46, y - .02, y + .02, -.03, .03, "steel_dark", .006)
def iridium(s, r):
    """Iridium ingots: six small grey bars stacked crosswise, each stamped with a tag, tied with a steel band."""
    for k, (x, y, z, a) in enumerate(((-.2, 0, -.12, 0), (.2, 0, -.12, 0), (-.2, 0, .12, 0), (.2, 0, .12, 0), (0, .12, -.17, 1.5708), (0, .12, .17, 1.5708))):
        at(s, (x + r.uniform(-.01, .01), y, z), a + r.uniform(-.03, .03)); s.box(-.17, .17, 0, .11, -.095, .095, "zinc", .02); s.box(-.07, .07, .11, .113, -.04, .04, "tag", 0)
    home(s); s.box(-.012, .012, -.002, .235, -.3, .3, "steel", .003)
def vintage(s, r):
    """Orbital vintage: a pale wooden case of six wine bottles, their dark necks and red seals standing out of it."""
    crate(s, .42, .3, .28)
    for x in (-.27, 0, .27):
        for z in (-.13, .13): s.lathe((x, .02, z), Y, [(0, .11), (.4, .11), (.47, .06), (.5, .045), (.62, .042), (.62, 0)], "bottle_amber", 20); s.lathe((x, .6, z), Y, [(0, .046), (.05, .046), (.05, 0)], "hide_oxblood", 16)
def relics(s, r):
    """Salvaged relics: an old brass-cornered trunk, scratched and dented, with a ship's bell and a framed plate tied to its lid."""
    case(s, .44, .42, .26, "rusty", .3)
    for x in (-.44, .44):
        for z in (-.26, .26): s.box(x - .03, x + .03, 0, .42, z - .03, z + .03, "brass", .006)
    s.lathe((-.18, .42, 0), Y, [(0, .1), (.04, .1), (.16, .08), (.2, .04), (.22, .02), (.22, 0)], "brass", 24); s.box(.05, .36, .42, .44, -.16, .14, "steel_dark", .006); s.box(.08, .33, .44, .445, -.13, .11, "label", 0)
FN = dict(ferrite=ore(ferrite), cuprite=ore(cuprite), rareearth=ore(rareearth), steel=steel_, wire=wire, polymer=polymer, chem=chem, organics=organics, textile=textile, electronics=electronics, machine=machine, arms=arms, spirits=spirits, scrap=scrap, ration=ration, water=water, feast=feast, bandage=bandage, splint=splint, medkit=medkit, trauma=trauma, stim=stim, patch=patch, cable=cable, sealant=sealant, parts=parts, o2can=o2can, cell=cell, suit=suit, drill=drill_, recorder=recorder, bp_fab=blue("glow_amber"), bp_elec=blue("glow_blue"), bp_med=blue("glow_med"), parcel=parcel, airtank=airtank, fuelrod=fuelrod, greens=greens, helium3=helium3, iridium=iridium, vintage=vintage, relics=relics)
ALL = {"item_" + k: I_(k, 600 + i, f) for i, (k, f) in enumerate(FN.items())}
