"""The sensor station in the starboard window corner of every flight deck: a low pedestal console against the side rail, its screen laid back into a raked desk so it hides little of the glass, a shelf of keys, a trackball and the radio's knobs, a headset on a hook, and the operator's swivel seat with a short back, cut down from the pilot's. Built in Kestrel coordinates round the fixture in sim/Structures.cs (x 1.08 to 1.45, z -7.34 to -6.68); the other hulls only change the paint. The client lays the live screen on the glass (client/src/SensorConsole.cs)."""
from rooms import *

W, D, X1, ZC = 0.33, 0.37, 1.45, -7.01            # half width, desk depth, the wall side and the middle of the fixture
SLOPE = ((0.21, 0.745), (0.035, 1.02))            # the raked screen face, (out from the wall, up)
SEAT = (0.80, -7.01)                              # World.SensorSeat: the middle of the desk's front, out by StoolOut and a little

def base(): return wr(X1, ZC)                     # x along the desk (towards the door), y up, z out from the wall towards the operator
def side(q):
    """A frame on one end of the console: q = 1 the end towards the door, -1 the end towards the nose. x runs away from the wall times -q."""
    return frame((X1, 0, ZC + q * W), (q, 0, 0), (0, 0, q))

def console(name="sensconsole", P1="paint_cream", P2="paint_grey"):
    s = Set(name, 61); B = base(); s.at = B
    # plinth and pedestal: a kick recess under a cabinet that stops short of the desk's front, for the knees
    s.box(-W + 0.03, W - 0.03, 0, 0.07, 0.01, 0.17, "paint_dark", 0.006); s.box(-W + 0.01, W - 0.01, 0.07, 0.64, 0, 0.2, P2, 0.012)
    s.plate(-W + 0.04, W - 0.04, 0.1, 0.58, 0.2, 0.212, P1, 0.025, 0.004, (3, 3), 0.025); s.louvres(-0.2, 0.2, 0.14, 0.3, 0.212, "paint_dark", 0.022, 0.012)
    s.box(-0.2, 0.0, 0.5, 0.53, 0.212, 0.214, "label", 0.001); pull(s, 0.16, 0.5, 0.212, 0.1)
    # the desk: a lip with a padded front, a shelf, and the screen's face raked back, all one pressing
    prof = [(0.0, 0.62), (0.2, 0.62), (0.355, 0.655), (0.38, 0.675), (0.38, 0.705), (0.365, 0.722), *SLOPE, (0.0, 1.02)]
    s.bar(prof, -W, W, P2, 0.006)
    for q in (-1, 1): s.bar([(z + (0.004 if z > 0.1 else -0.004), y + (0.004 if y > 0.9 else -0.006 if y < 0.63 else 0)) for z, y in prof], *sorted((q * W, q * (W + 0.012))), "paint_dark", 0.004)   # end cheeks, proud of the pressing
    for q in (-1, 1): s.bar([(0.2, 0.44), (0.2, 0.62), (0.34, 0.645)], *sorted((q * (W - 0.035), q * (W - 0.015))), P2, 0.003)   # gussets under the overhang
    s.soft(-W + 0.025, W - 0.025, 0.678, 0.728, 0.336, 0.392, "vinyl", 0.022, 0.006, 8)   # wrist roll
    s.bar([(0.0, 0.62), (0.03, 0.62), (0.03, 0.6), (0.0, 0.6)], -W + 0.02, W - 0.02, "iron", 0.002)   # the desk's seam onto the pedestal
    # the shelf: keys, trackball, the radio's knobs, lamps
    n = V((-0.128, 0.992, 0)); s.at = frame((X1 - 0.278, 0.736, ZC), (0, 0, 1), n)
    s.plate(-0.3, 0.3, -0.056, 0.056, 0, 0.004, "plastic", 0.01, 0.0015)
    for r in range(4):
        for c in range(11): x = -0.282 + c * 0.0245 + r * 0.004; y = -0.046 + r * 0.023; s.box(x, x + 0.021, y, y + 0.019, 0.004, 0.013, "key_b" if c in (0, 10) or (r == 0 and 3 < c < 8) else "key", 0.003)
    s.lathe((0.13, 0, 0.004), (0, 0, 1), [(0, 0.036), (0.004, 0.036), (0.009, 0.03), (0.009, 0.026)], "iron", 24)
    s.lathe((0.13, 0, 0.0), (0, 0, 1), [(0.0, 0.0), *[(0.021 - 0.021 * math.cos(a * math.pi / 8), 0.021 * math.sin(a * math.pi / 8)) for a in range(1, 8)], (0.042, 0.0)], "glass_smoke", 20)
    for k, x in enumerate((0.085, 0.175)): s.button(x, -0.042, 0.004, "plastic", 0.03, 0.012)
    s.knob(0.235, 0.022, 0.004, 0.017, "plastic"); s.knob(0.235, -0.028, 0.004, 0.013, "plastic"); s.knob(0.278, 0.022, 0.004, 0.011, "plastic"); s.guard(0.278, -0.028, 0.004); s.toggle(0.278, -0.028, 0.006, True)
    for i in range(4): s.button(-0.26 + i * 0.03, 0.05, 0.004, ("glow_green", "plastic", "glow_amber", "plastic")[i], 0.016, 0.007)
    s.box(-0.13, 0.04, 0.045, 0.054, 0.004, 0.0052, "label", 0.0005); s.box(0.205, 0.3, 0.046, 0.054, 0.004, 0.0052, "label", 0.0005)
    # the screen in the raked face, under a short brow
    a, b = SLOPE; mid = V((X1 - (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, ZC)); sn = V((-(b[1] - a[1]), -(b[0] - a[0]), 0)).normalized(); sn = V((-abs(sn.x), abs(sn.y), 0))
    s.at = frame(mid, (0, 0, 1), sn); w, h = 0.25, 0.1465
    s.plate(-0.3, 0.3, -0.158, 0.158, -0.002, 0.012, "plastic", 0.012, 0.004)
    s.prism(rrect(-w, w, -h, h, 0.006), 0.012, 0.0135, "glass_dark", 0); ring(s, -w - 0.012, w + 0.012, -h - 0.01, h + 0.01, 0.012, 0.012, 0.018, "plastic", 0.002)
    for x in (-0.288, 0.288):
        for y in (-0.146, 0.146): s.screw(x, y, 0.012, 0.004)
    for i in range(5): s.box(-0.287, -0.281, -0.06 + i * 0.03, -0.044 + i * 0.03, 0.012, 0.014, "glow_green" if i < 3 else "glow_amber" if i == 3 else "plastic", 0.001)
    s.at = B; s.bar([(0.03, 1.02), (0.0, 1.02), (0.0, 1.035), (0.05, 1.05), (0.07, 1.045)], -W - 0.012, W + 0.012, "paint_dark", 0.004)   # the brow: a cap over the screen's top edge, cutting glare from the canopy
    # the wall side, seen through the glass: an exhaust grille and the cable gland
    s.at = frame((X1, 0, ZC), (0, 0, -1), (1, 0, 0))
    s.plate(-W + 0.03, W - 0.03, 0.65, 0.99, 0, 0.008, P1, 0.02, 0.004, (3, 2), 0.022); s.louvres(-0.22, 0.12, 0.7, 0.94, 0.008, "paint_dark", 0.02, 0.012)
    s.lathe((0.21, 0.82, 0.008), (0, 0, 1), [(0, 0.03), (0.01, 0.03), (0.014, 0.022), (0.03, 0.02)], "iron", 6)
    s.box(-W + 0.01, W - 0.01, 0.07, 0.62, -0.004, 0.003, "iron", 0)
    for q in (-1, 1): ends(s, q, P1, P2)
    # the cable run out of the pedestal's back, down behind it and along the foot of the side wall to the bulkhead racks
    s.at = I
    for k, (r, m) in enumerate(((0.026, "pipe"), (0.011, "rubber"), (0.009, "rubber"))):
        y, z = 0.3 - k * 0.07, ZC + 0.22 + k * 0.03; f = X1 + 0.075 - k * 0.025; s.tube([(X1 - 0.01, y, z), (f, y, z), (f, 0.035 + r, z + 0.1), (f, 0.035 + r, -6.21)], r, m, 12 if k == 0 else 8, 0.07)
    flange(s, (X1 + 0.012, 0.3, ZC + 0.22), (1, 0, 0), 0.026)
    for z in (-6.52, -6.3): s.clamp((X1 + 0.075, 0.061, z), (0, 0, 1), 0.026); s.box(X1 + 0.03, X1 + 0.12, 0, 0.006, z - 0.012, z + 0.012, "iron", 0.002)
    s.at = I
    stool(s, P1, P2)
    return s

def ends(s, q, P1, P2):
    """One end of the console. Towards the door (q = 1): an access panel and a grab handle, what a player sees coming in. Towards the nose: the radio's headset on its hook."""
    s.at = side(q); X = lambda z: -q * z
    # the cheek's panel: a pressed plate following the desk's line, with its fixings
    poly = [(X(0.025), 0.645), (X(0.19), 0.645), (X(0.33), 0.672), (X(0.335), 0.7), (X(0.2), 0.722), (X(0.045), 0.985), (X(0.025), 0.985)]
    s.prism(poly if q < 0 else poly[::-1], 0.012, 0.02, P1, 0.003); [s.screw(X(z), y, 0.02, 0.0045) for z, y in ((0.045, 0.665), (0.17, 0.665), (0.045, 0.95), (0.3, 0.685))]
    # the pedestal's end: an access door on quarter-turn latches, a louvred foot, a plate
    s.plate(*sorted((X(0.02), X(0.185))), 0.1, 0.59, 0.01, 0.022, P1, 0.02, 0.004)
    for y in (0.16, 0.53): s.lathe((X(0.16), y, 0.022), (0, 0, 1), [(0, 0.011), (0.003, 0.011), (0.004, 0.008)], "steel", 12); s.box(X(0.16) - 0.002, X(0.16) + 0.002, y - 0.008, y + 0.008, 0.026, 0.028, "void", 0)
    s.louvres(*sorted((X(0.04), X(0.14))), 0.15, 0.3, 0.022, "paint_dark", 0.02, 0.01)
    s.plate(*sorted((X(0.04), X(0.14))), 0.42, 0.47, 0.022, 0.0235, "label", 0.004, 0.0006)
    if q > 0:
        s.plate(*sorted((X(0.04), X(0.14))), 0.35, 0.39, 0.022, 0.0235, "hazard", 0.004, 0.0006)
        # a grab handle up the cheek, for zero g, in the deck's faded rail colour
        s.tube([(X(0.07), 0.66, 0.018), (X(0.07), 0.66, 0.06), (X(0.07), 0.93, 0.06), (X(0.07), 0.93, 0.018)], 0.011, "hazard", 10, 0.03)
        for y in (0.66, 0.93): s.lathe((X(0.07), y, 0.012), (0, 0, 1), [(0, 0.02), (0.006, 0.02), (0.008, 0.014)], "iron", 12)
    else:
        # the headset on a hook, its curly lead into the pedestal
        hx, hy = X(0.12), 0.9; s.box(hx - 0.015, hx + 0.015, hy - 0.03, hy + 0.01, 0.012, 0.02, "iron", 0.003); s.tube([(hx, hy, 0.02), (hx, hy, 0.06), (hx, hy + 0.025, 0.07)], 0.005, "steel", 8, 0.015)
        band = [(hx + 0.075 * math.cos(t), hy - 0.005 + 0.06 * math.sin(t), 0.06) for t in [math.pi * i / 10 for i in range(11)]]; s.tube(band, 0.008, "rubber", 8, 0)
        for e in (1, -1):
            ex = hx + e * 0.075; s.lathe((ex, hy - 0.06, 0.06 - 0.022), (0, 0, 1), [(0, 0.03), (0.02, 0.034), (0.036, 0.03), (0.04, 0.02)], "plastic", 18); s.cyl((ex, hy - 0.06, 0.06), (ex, hy - 0.005, 0.06), 0.004, "steel", 6)
        s.tube([(hx - 0.075, hy - 0.06, 0.08), (hx - 0.1, hy - 0.1, 0.085), (hx - 0.11, hy - 0.16, 0.06)], 0.003, "steel", 6, 0.02); s.lathe((hx - 0.11, hy - 0.16, 0.06), (0, -1, 0), [(0, 0.008), (0.02, 0.008), (0.024, 0.004)], "rubber", 10)
        s.tube([(hx + 0.075, hy - 0.09, 0.04), *[(hx + 0.075 + 0.012 * math.sin(i * 1.6), hy - 0.12 - i * 0.022, 0.04 + 0.012 * math.cos(i * 1.6)) for i in range(16)], (X(0.16), 0.5, 0.025)], 0.0035, "rubber", 6, 0.01)
        s.lathe((X(0.16), 0.5, 0.022), (0, 0, 1), [(0, 0.012), (0.012, 0.012), (0.016, 0.008)], "iron", 12)

def stool(s, P1, P2):
    """The operator's seat: a swivel on a bolted foot, a pan and cushion with side bolsters like the pilot's, and a short padded back."""
    x, z = SEAT; s.node("stool", (x, 0, z)); s.at = wr(x, z)
    s.lathe((0, 0, 0), (0, 1, 0), [(0, 0.17), (0.012, 0.17), (0.02, 0.15), (0.035, 0.07), (0.07, 0.048)], "iron", 28)
    for i in range(6): t = math.tau * (i + 0.5) / 6; s.at = wr(x, z) @ facing((0.13 * math.cos(t), 0.016, 0.13 * math.sin(t)), (0, 1, 0), (0, 0, -1)); s.bolt(0, 0, 0, 0.008); s.at = wr(x, z)
    s.cyl((0, 0.06, 0), (0, 0.3, 0), 0.042, "iron", 18); s.cyl((0, 0.29, 0), (0, 0.42, 0), 0.026, "steel", 14); s.lathe((0, 0.29, 0), (0, 1, 0), [(0, 0.046), (0.012, 0.046), (0.016, 0.03)], "rubber", 18)
    s.box(-0.07, 0.07, 0.41, 0.435, -0.07, 0.07, "iron", 0.006); s.box(-0.016, 0.016, 0.39, 0.43, 0.07, 0.12, "iron", 0.004); s.soft(-0.012, 0.012, 0.36, 0.39, 0.1, 0.16, "plastic", 0.01, 0.002, 6)   # swivel plate and its height lever
    s.box(-0.2, 0.2, 0.43, 0.47, -0.19, 0.17, P2, 0.012); s.soft(-0.17, 0.17, 0.46, 0.555, -0.18, 0.15, "seat", 0.045, 0.016, 10, 0.002)
    for q in (-1, 1): s.soft(*sorted((q * 0.155, q * 0.21)), 0.465, 0.575, -0.17, 0.14, "seat_trim", 0.035, 0.006, 8)
    # the back: two flat bars up from the pan, a shell and a lumbar pad, raked back a little
    for u in (-0.09, 0.09): s.bar([(0.12, 0.44), (0.17, 0.44), (0.2, 0.62), (0.2, 0.66), (0.18, 0.66), (0.15, 0.47), (0.12, 0.47)], u - 0.012, u + 0.012, "steel", 0.003)
    s.at = wr(x, z) @ Matrix.Translation((0, 0.63, 0.19)) @ Matrix.Rotation(math.radians(10), 4, 'X')
    s.box(-0.15, 0.15, -0.01, 0.21, 0.0, 0.03, P2, 0.012); s.prism(rrect(-0.11, 0.11, 0.03, 0.17, 0.03), 0.03, 0.035, P1, 0.003)
    s.soft(-0.135, 0.135, 0.005, 0.195, -0.05, 0.004, "seat", 0.035, 0.012, 8, 0.0015)
    s.at = I; s.node("body")

ALL = {"sensconsole": console, "merlin_sensconsole": lambda: console("merlin_sensconsole", "paint_cool", "paint_slate"), "pelican_sensconsole": lambda: console("pelican_sensconsole", "paint_white", "paint_olive")}
