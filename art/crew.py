"""Other players. Like the people on the stations, but every limb is a part of its own with its origin at the joint, so the game can make them walk, float, sit and work.
Built standing with arms and legs straight down, on y = 0, looking along -z. Parts: body, head, arm_l, fore_l, thigh_l, shin_l and the same with _r.
What is made of "crew_band" gets each player's own colour in the game."""
from people import *
SH, EL, WR, HIP, KNEE, ANK = 1.4, 1.115, .86, .93, .5, .095
def stand():
    p = Pose((-.2, WR, 0), (.2, WR, 0))
    for d in p.side: q = d["q"]; d.update(sh=(q * .19, SH, .01), el=(q * .205, EL, .012), wr=(q * .21, WR, .0), hip=(q * .095, HIP, 0), knee=(q * .1, KNEE, -.004), ankle=(q * .1, ANK, .015))
    return p
class One:
    """One side of a pose, for the tools that dress both."""
    def __init__(o, p, d): o.side, o.palm, o.curl, o.lean = [d], p.palm, .55, 0
def ring_(s, a, axis, r, w, mat, lip=.006): s.lathe(a, axis, [(-w, r - lip), (-w * .8, r), (w * .8, r), (w, r - lip)], mat, 28)
def limbs(s, p, mat, fat, suit):
    for d in p.side:
        q = d["q"]; n = "l" if q < 0 else "r"; sh, el, wr, hip, knee, ank = (V(d[k]) for k in ("sh", "el", "wr", "hip", "knee", "ankle")); o = One(p, d); bar = "crew_band"
        s.node("arm_" + n, sh); f = cap(sh, el, .064 * fat, .051 * fat); f = bunch(f, sh, el, .005 if suit else .0045, .045, (.15, .95), .22, q + 3); mesh(s, drape(f, .002, 2 + q), sh - V((.12, .36, .12)), sh + V((.12, .12, .12)), mat, .0115)
        if suit:
            ring_(s, sh + V((q * .012, -.075, 0)), (q * .05, -1, 0), .077 * fat, .012, "hull_pale"); ring_(s, el + V((0, .012, 0)), (0, 1, 0), .058 * fat, .02, "rubber", .01)
            mesh(s, both(grow(cap(sh, el, .064 * fat, .052 * fat), .0042), lambda P: np.abs(P[:, 1] - (SH - .165)) - .022, .003), sh - V((.12, .3, .12)), sh + V((.12, 0, .12)), bar, .0105)
        s.node("fore_" + n, el); w = lerp(el, wr, .93); f = cap(el, w, .052 * fat, .042 * fat); f = bunch(f, el, w, .005, .04, (.1, .8), .22, q * 3 + 1); mesh(s, drape(f, .002, 5 + q), el - V((.11, .32, .11)), el + V((.11, .1, .11)), mat, .0105)
        if suit: ring_(s, wr + V((0, .035, 0)), (0, 1, 0), .05 * fat, .013, "steel"); s.soft(q * .205 - .03, q * .205 + .03, EL - .16, EL - .06, -.062 * fat, -.045, "plastic", .008, .003, 5); s.box(q * .205 - .02, q * .205 + .02, EL - .145, EL - .085, -.0665 * fat, -.06, "pad_screen2", 0)
        hands(s, o, "rubber" if suit else "hide_tan", 1.14 if suit else 1.04, cuff=.015)
        s.node("thigh_" + n, hip); f = cap(hip, knee, .1 * fat, .074 * fat); f = bunch(f, hip, knee, .005, .07, (.12, .94), .2, q + 5); mesh(s, drape(f, .002, 7 + q), hip - V((.15, .56, .15)), hip + V((.15, .13, .15)), mat, .013)
        s.soft(q * .155, q * .192, .66, .82, -.055, .06, mat if not suit else "cloth_canvas", .014, .006, 6); s.box(q * .16 if q > 0 else -.196, .196 if q > 0 else -.16, .795, .825, -.058, .063, mat if not suit else "cloth_canvas", .005)
        if suit: ring_(s, knee + V((0, .03, 0)), (0, 1, 0), .083 * fat, .022, "rubber", .012)
        s.node("shin_" + n, knee); a = lerp(knee, ank, .88); f = cap(knee, a, .075 * fat, .068 * fat); f = bunch(f, knee, a, .006, .052, (.12, .82), .2, q * 2 + 4); mesh(s, drape(f, .002, 9 + q), knee - V((.13, .42, .13)), knee + V((.13, .11, .13)), mat, .013); boots(s, o, "rubber", "plastic", .3 if suit else .24)
        k = V(knee); mesh(s, both(shell(ell(k + V((0, -.02, -.004)), (.082 * fat, .098, .09 * fat)), .0085), lambda P, k=k: np.maximum(P[:, 2] - k.z + .03, np.abs(P[:, 1] - k.y + .02) - .075), .004), k - V((.14, .15, .14)), k + V((.14, .12, .06)), "hull_pale" if suit else "rubber", .0085)
        if suit: s.box(q * .1 - .04, q * .1 + .04, .02, .05, -.135, .075, "steel", .004)   # the magnets in the soles
def band(s, f, y, h):
    """A stripe of tape round the trunk, cut finely enough to have a clean edge."""
    mesh(s, both(grow(f, .0042), lambda P: np.abs(P[:, 1] - y) - h / 2, .002), (-.25, y - h, -.2), (.25, y + h, .2), "crew_band", .0065)
def trunk(s, mat, fat, suit):
    s.node("body", (0, HIP, 0)); t = U(ell((0, 1.29, .004), (.17 * fat, .19, .127 * fat)), ell((0, 1.1, 0), (.158 * fat, .2, .12 * fat)), ell((0, .955, .003), (.172 * fat, .115, .132 * fat)), cap((-.135, SH, .01), (.135, SH, .01), .066 * fat), cap((0, 1.4, .01), (0, 1.49, .014), .08, .066), k=.06); t = bunch(t, (0, .85, 0), (0, 1.45, 0), .005, .08, (.28, .42), .16, 3)
    mesh(s, drape(t, .0024, 4), (-.28, .8, -.22), (.28, 1.56, .22), mat, .0125); return t
def suit():
    """A working pressure suit: patched, with hard rings at the joints, a pack on the back and a helmet with a lamp."""
    s = new("suit", 501); s.name = "crew_suit"; p = stand(); m = "cloth_pale"; t = trunk(s, m, 1.1, True); limbs(s, p, m, 1.12, True); s.node("body"); band(s, t, 1.215, .04); belt(s, "hide_black", .985, (.196, .156)); straps(s, "hide_black", 0, 1.12)
    s.lathe((0, 1.478, .012), (0, 1, 0), [(0, .115), (.004, .122), (.03, .122), (.036, .114), (.036, .098), (0, .098)], "steel", 36)
    # the control box on the chest
    s.soft(-.095, .095, 1.09, 1.195, -.215, -.12, "hull_pale", .014, .003, 6); s.at = frame((0, 0, 0), (-1, 0, 0), (0, 0, -1)); s.box(-.07, .0, 1.125, 1.175, .213, .219, "plastic", .002); s.box(-.064, -.006, 1.131, 1.169, .219, .22, "pad_screen2", 0); [s.button(.028 + i * .022, 1.162, .216, mm, .014, .012) for i, mm in enumerate(("paint_signal", "plastic", "plastic"))]; [s.knob(.034 + i * .032, 1.126, .216, .011) for i in range(2)]; s.at = I
    for q in (-1, 1): s.tube([(q * .085, 1.14, -.17), (q * .16, 1.16, -.17), (q * .205, 1.27, -.06), (q * .185, 1.36, .1), (q * .1, 1.4, .17)], .0125, "rubber", 10, .05); ring_(s, (q * .1, 1.143, -.17), (q, .1, 0), .017, .01, "steel", .003)
    # the pack: oxygen, scrubber, thrusters at the corners
    s.soft(-.165, .165, 1.0, 1.46, .12, .275, "hull_pale", .035, .006, 8); s.box(-.14, .14, 1.06, 1.24, .268, .285, "paint_slate", .006); [s.box(-.11, .11, 1.085 + i * .026, 1.097 + i * .026, .283, .288, "plastic", .001) for i in range(6)]; s.box(-.14, .14, 1.28, 1.325, .27, .281, "crew_band", .003)
    for q in (-1, 1):
        s.cyl((q * .145, 1.02, .2), (q * .145, 1.43, .2), .048, "paint_slate", 22); s.lathe((q * .145, 1.43, .2), (0, 1, 0), [(0, .048), (.02, .036), (.03, .016), (.05, .016), (.052, .0)], "steel", 20)
        for y in (1.03, 1.39): s.box(q * .18 - .025, q * .18 + .025, y - .025, y + .025, .21, .265, "steel", .004); s.lathe((q * .205, y, .238), (q, 0, 0), [(0, .009), (.018, .015), (.018, .012), (.004, .006)], "iron", 14)
    s.box(-.02, .02, 1.455, 1.475, .19, .23, "steel", .004); s.tube([(-.05, 1.45, .2), (-.05, 1.49, .2), (.05, 1.49, .2), (.05, 1.45, .2)], .006, "steel", 8, .01)
    # helmet
    head(s, p); h = U(ell((0, 1.672, .012), (.135, .15, .15)), cap((0, 1.5, .012), (0, 1.58, .012), .108, .122), k=.04); face_ = blk((0, 1.665, -.14), (.1, .068, .1), .045); cut = lambda P: np.maximum(1.512 - P[:, 1], P[:, 1] - 1.9)
    mesh(s, both(sub(h, face_, .005), cut, .004), (-.17, 1.49, -.18), (.17, 1.85, .2), "hull_pale", .0085); mesh(s, both(grow(h, -.006), lambda P: face_(P) - .004, .003), (-.15, 1.56, -.17), (.15, 1.78, .0), "lens", .007)
    mesh(s, both(both(grow(h, .0065), lambda P: np.abs(face_(P)) - .009, .003), lambda P: P[:, 2] + .03, .003), (-.17, 1.56, -.19), (.17, 1.8, -.02), "rubber", .006); mesh(s, both(grow(h, .0035), lambda P: np.maximum(np.abs(P[:, 0]) - .022, -P[:, 2] - .03), .003), (-.05, 1.6, -.1), (.05, 1.85, .2), "crew_band", .007)
    for q in (-1, 1): s.box(q * .128 - .02, q * .128 + .02, 1.7, 1.745, -.08, .0, "plastic", .006); s.lathe((q * .128, 1.7225, -.08), (0, 0, -1), [(0, .017), (.012, .019), (.014, .015), (.006, .012), (.006, 0)], "steel", 18); s.lathe((q * .128, 1.7225, -.0855), (0, 0, -1), [(0, .012), (.002, 0)], "glow_lamp", 14); s.lathe((q * .142, 1.64, .02), (q, 0, 0), [(0, .03), (.01, .03), (.013, .02)], "steel", 20)
    s.tube([(0, 1.6, .16), (0, 1.5, .2), (0, 1.42, .19)], .014, "rubber", 10, .04); return done(s)
def plain():
    """Out of the suit: a ship's coverall and a soft cap."""
    s = new("crew", 511); s.name = "crew_plain"; p = stand(); m = "cloth_steel"; t = trunk(s, m, 1.03, False); limbs(s, p, m, 1.05, False); s.node("body"); collar(s, m, .078, .055); zipper(s, 1.03, 1.45, -.004); belt(s, "hide_tan", .985, (.184, .147)); band(s, t, 1.335, .03); pocket(s, -.085, 1.27, .036, .034, -.132, m); pocket(s, .085, 1.27, .036, .034, -.132, m)
    head(s, p); face(s, "skin_b"); hair(s); f = both(grow(ell((0, 1.695, .012), (.084, .098, .102)), .004), lambda P: 1.684 - P[:, 1] - P[:, 2] * .2, .008); mesh(s, drape(f, .001, 4, 60, 30), (-.11, 1.62, -.12), (.11, 1.81, .13), "cloth_char", .0056); mesh(s, both(shell(ell((0, 1.672, -.05), (.083, .04, .115)), .0045), lambda P: np.maximum(P[:, 2] + .08, 1.687 - P[:, 1]), .002), (-.1, 1.67, -.18), (.1, 1.73, -.06), "cloth_char", .0046); mesh(s, both(grow(f, .0035), lambda P: np.abs(P[:, 1] - 1.702 + P[:, 2] * .2) - .009, .003), (-.12, 1.64, -.13), (.12, 1.78, .14), "crew_band", .0062); return done(s)
ALL = {"crew_suit": suit, "crew_plain": plain}
