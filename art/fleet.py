"""The hulls after the Kestrel: the Merlin (a light prospector) and the Pelican (a heavy lander). Their engine rooms, life support, airlocks and flight decks are the Kestrel's modules, moved; these are the rooms between them and the hulls round them. Collision is sim/HullPlans.cs."""
from rooms import *
import rooms as R, hull as H
from drover import sides, flat, ends
I = Matrix.Identity(4)
def T(x, y, z): return Matrix.Translation((x, y, z))
def Ry(z_from, z_to, x=0.0): return T(x, 0, z_to) @ Matrix.Rotation(math.pi, 4, 'Y') @ T(-x, 0, -z_from)    # turned to face the other wall, about a line across the room
def door_side(s, m, W=1.0, h=(0.558, 0.7)):
    """A doorway in a side wall with the steel strips its pads are fixed to."""
    s.at = m; portal(s, W); [strip(s, *sorted((q * h[0], q * h[1]))) for q in (-1, 1)]
def lamps(s, xs, zs, L): return tuple((x, z, L) for x in xs for z in zs)

# ---------------------------------------------------------------- Merlin: one long cabin
def merlin_cabin():
    s = Set("merlin_cabin", 103); shell(s, -1.2, 1.2, -3.8, 3)
    end(s, wf(-3.8)); wall(s, 0.7, 1.2, 2, "flat"); wall(s, -1.2, -0.7, 1, "flat")
    end(s, wb(3)); wall(s, -1.2, -0.7, 0, "flat"); wall(s, 0.7, 1.2, 2, "flat")
    # port: the bunk forward, padding, the door to life support, the interlock aft
    bunk(s, T(-1.2, 0, 0) @ Matrix.Diagonal((0.78, 1, 1, 1)) @ T(1.2, 0, 0) @ T(1.2, 0, 2.22)); s.at = wl(-1.2); back(s, 1.68, 3.8); wall(s, -0.442, 1.68, 1, "pads"); door_side(s, wl(-1.2, 1.0)); s.at = wl(-1.2); wall(s, -3.0, -1.7, 2, "flat"); strip(s, -1.7, -1.558)   # the bunk narrowed to clear the cockpit doorway
    plc(s, T(1.2, 0, 4.6))
    # starboard: galley, the ship computer, the airlock door
    galley(s, T(-1.2, 0, 2.22)); s.at = wr(1.2); back(s, -3.8, -2.22); wall(s, -2.22, -1.74, 0, "flat"); terminal(s, T(-1.2, 0, 1.9)); s.at = wr(1.2); back(s, -1.74, -0.46)
    door_side(s, wr(1.2, 0.1)); s.at = wr(1.2); wall(s, 0.8, 3.0, 1, "pads"); strip(s, 0.658, 0.8)
    # a coat of things a prospector keeps to hand: a rock hammer on hooks, sample bags, a chart pinned up
    s.at = wl(-1.2); [s.box(u - 0.012, u + 0.012, 1.62, 1.66, 0.0, 0.06, "steel", 0.004) for u in (0.2, 0.62)]; s.tube([(0.1, 1.67, 0.05), (0.72, 1.67, 0.05)], 0.014, "iron", 10); s.box(0.72, 0.8, 1.6, 1.74, 0.02, 0.08, "iron", 0.01)
    for k in range(3): u = 0.95 + k * 0.17; s.tube([(u, 1.72, 0.03), (u, 1.6, 0.05)], 0.003, "rubber", 6); s.soft(u - 0.06, u + 0.06, 1.38, 1.6, 0.01, 0.09, "webbing", 0.03, 0.01, 8, 0.006)
    s.box(-0.3, 0.3, 1.05, 1.5, 0.004, 0.01, "label", 0.002)
    for q, m in ((1, wl(-1.2)), (0, wr(1.2))): s.at = m; soffit(s, -3.0 if q else -3.8, 3.8 if q else 3.0, q)
    ceiling(s, -0.97, 0.97, -3.8, 3, (-2.6, -0.62, 1.4, 2.85), lamps(s, (0,), (-2.9, -0.3, 2.1), 1.0), ((0, -1.6, 0.4, 0.6), (0, 0.9, 0.4, 0.6))); s.at = I
    for x in (-0.42, 0.42): s.tube([(x, 2.36, -3.8), (x, 2.36, 3)], 0.012, "pipe", 10)
    deck(s, -1.2, 1.2, -3.8, 3, 2, 6, "dplate"); s.at = facing((0.25, 0, -0.9), (0, 1, 0), (0, 0, -1)); s.prism(rrect(-0.34, 0.34, -0.55, 0.55, 0.02), 0, 0.007, "rug", 0.002); s.at = I
    return s

def merlin_hold():
    s = Set("merlin_hold", 107); shell(s, -1.8, 1.8, 7.2, 10.6); P = "paint_grey"
    end(s, wf(7.2)); ribbed(s, -1.8, -0.7); ribbed(s, 0.7, 1.8); s.at = wb(10.6); ribbed(s, -1.8, 1.8); s.box(-1.57, 1.57, 2.15, 2.4, -0.004, 0.012, "paint_dark", 0.004); s.at = wl(-1.8); ribbed(s, -10.6, -7.2); s.at = wr(1.8); ribbed(s, 7.2, 10.6)
    manifest(s, T(0.6, 0, -0.2), P)
    for m, us in ((wl(-1.8), (-10.56, -8.3, -7.24)), (wr(1.8), (7.24, 8.3, 10.56))):
        s.at = m
        for u in us: s.bar([(0, 0), (0.06, 0), (0.06, 2.2), (0, 2.2)], u - 0.04, u + 0.04, "paint_dark", 0.01); [s.bolt(u, y, 0.06, 0.008) for y in (0.25, 0.8, 1.38, 1.95)]
    # an ore sack, a core-sample rack by the door, and an extinguisher
    s.at = wr(1.8); s.box(7.32, 7.98, 0, 0.06, 0.02, 0.4, "paint_dark", 0.008); [s.lathe((7.42 + k * 0.105, 0.06, 0.2), (0, 1, 0), [(0, 0.04), (0.6 + 0.1 * (k % 3), 0.04), (0.62 + 0.1 * (k % 3), 0.03)], ("iron", "paint_orange", "steel")[k % 3], 12) for k in range(6)]
    s.box(7.32, 7.98, 0.06, 0.82, 0.36, 0.4, "paint_dark", 0.008); s.lathe((8.15, 0.5, 0.12), (0, 1, 0), [(0, 0.05), (0.01, 0.07), (0.36, 0.07), (0.42, 0.04), (0.45, 0.022), (0.48, 0.022)], "red", 24); s.at = I
    deck(s, -1.8, 1.8, 7.2, 10.6, 3, 3, "dplate")
    for x in (-0.45, 0.45): s.box(x - 0.05, x + 0.05, 0, 0.008, 7.4, 10.55, "steel", 0.003); [s.box(x - 0.02, x + 0.02, 0.008, 0.0085, 7.46 + k * 0.15, 7.54 + k * 0.15, "void", 0) for k in range(20)]
    for a, b, c, d in ((-0.8, 0.8, 9.14, 9.2), (-0.8, -0.74, 9.14, 10.55), (0.74, 0.8, 9.14, 10.55)): s.box(a, b, 0.0, 0.0085, c, d, "hazard", 0)
    for q, m in ((0, wl(-1.8)), (1, wr(1.8))): s.at = m; soffit(s, -10.6 if q == 0 else 7.2, -7.2 if q == 0 else 10.6, q)
    ceiling(s, -1.57, 1.57, 7.2, 10.6, (7.4, 9.0, 10.45), ((0, 8.2, 1.2), (0, 9.8, 1.0)), ((1.0, 9.0, 0.5, 0.6),), P); s.at = I
    s.box(-0.9, -0.82, 2.25, 2.34, 7.2, 10.6, "paint_orange", 0.008)
    return s

# ---------------------------------------------------------------- Pelican: crew quarters, a mess, a big hold
def pelican_quarters():
    s = Set("pelican_quarters", 109); shell(s, -2.4, 2.4, -8.5, -3.4)
    end(s, wf(-8.5)); wall(s, 0.7, 1.7, 2, "flat"); back(s, 1.7, 2.4); wall(s, -1.75, -0.7, 1, "flat"); back(s, -2.4, -1.75)
    end(s, wb(-3.4)); wall(s, -2.4, -0.7, 0, "pads"); wall(s, 0.7, 2.4, 2, "pads")
    # port: galley forward, a bunk aft
    galley(s, Ry(-5.21, -7.7)); s.at = wl(-2.4); back(s, 6.98, 8.5); wall(s, 6.26, 6.98, 1, "flat"); bunk(s, T(0, 0, -0.26)); s.at = wl(-2.4); back(s, 4.16, 6.26); wall(s, 3.4, 4.16, 2, "flat")
    # starboard: the ship computer forward, the other bunk aft
    terminal(s, T(0, 0, -4.6)); s.at = wr(2.4); back(s, -8.5, -6.94); wall(s, -6.94, -6.26, 0, "flat"); bunk(s, Ry(-4.93, -5.19)); s.at = wr(2.4); back(s, -6.26, -4.1); wall(s, -4.1, -3.4, 1, "flat")
    for q, m in ((1, wl(-2.4)), (0, wr(2.4))): s.at = m; soffit(s, 3.4 if q else -8.5, 8.5 if q else -3.4, q)
    ceiling(s, -2.17, 2.17, -8.5, -3.4, (-7.3, -5.95, -4.6), ((0, -7.6, 1.3), (0, -5.0, 1.3)), ((1.1, -6.6, 0.6, 0.7), (-1.1, -4.0, 0.6, 0.7))); s.at = I
    for x in (-0.5, 0.5): s.tube([(x, 2.36, -8.5), (x, 2.36, -3.4)], 0.012, "pipe", 10)
    deck(s, -2.4, 2.4, -8.5, -3.4, 4, 4, "dplate"); s.at = facing((0, 0, -5.2), (0, 1, 0), (0, 0, -1)); s.prism(rrect(-0.55, 0.55, -0.9, 0.9, 0.02), 0, 0.007, "rug", 0.002); s.at = I
    # a footlocker at each bunk's foot
    for q in (-1, 1): x0, x1 = sorted((q * 1.45, q * 0.95)); s.box(x0, x1, 0, 0.42, -4.05, -3.62, "paint_olive", 0.02); s.box(x0 - 0.01, x1 + 0.01, 0.4, 0.44, -4.06, -3.61, "iron", 0.01); [s.box(x - 0.03, x + 0.03, 0.3, 0.36, -3.6, -3.58, "steel", 0.004) for x in (x0 + 0.1, x1 - 0.1)]
    return s

def pelican_mess():
    s = Set("pelican_mess", 113); shell(s, -1.9, 1.9, -3.2, 3)
    end(s, wf(-3.2)); wall(s, 0.7, 1.9, 2, "flat"); wall(s, -1.9, -0.7, 1, "flat")
    end(s, wb(3)); wall(s, -1.9, -0.7, 0, "flat"); wall(s, 0.7, 1.9, 2, "flat")
    # port: the interlock, a notice board, the door to life support
    s.at = wl(-1.9); wall(s, -0.442, 3.2, 1, "flat"); door_side(s, wl(-1.9, 1.0)); s.at = wl(-1.9); wall(s, -3.0, -1.7, 2, "flat"); strip(s, -1.7, -1.558); plc(s, T(0.5, 0, -0.5))
    s.at = wl(-1.9); s.plate(-0.1, 1.5, 1.05, 1.85, 0.02, 0.045, "cardboard", 0.02, 0.006); ring(s, -0.12, 1.52, 1.03, 1.87, 0.03, 0.02, 0.06, "paint_dark", 0.008)
    # starboard: the airlock and the workshop
    door_side(s, wr(1.9, 0.1)); door_side(s, wr(1.9, 2.2)); s.at = wr(1.9); wall(s, -3.2, -0.458, 0, "pads"); wall(s, 0.8, 1.642, 1); strip(s, 2.758, 3.0)
    # the table along the port wall, clear of the way between the doors fore and aft: steel top on two pedestals, a bench each side bolted to the deck
    s.at = T(-1.15, 0, -0.3); s.box(-0.35, 0.35, 0.72, 0.76, -1.6, 0.4, "steel", 0.012); s.box(-0.37, 0.37, 0.7, 0.72, -1.62, 0.42, "paint_dark", 0.008)
    for z in (-1.1, -0.1): s.lathe((0, 0, z), (0, 1, 0), [(0, 0.2), (0.03, 0.2), (0.05, 0.06), (0.68, 0.05), (0.7, 0.12)], "paint_dark", 20)
    for q in (-1, 1):
        a, b = sorted((q * 0.48, q * 0.72)); s.box(a, b, 0.4, 0.45, -1.5, 0.3, "paint_dark", 0.01); s.soft(a + 0.01, b - 0.01, 0.44, 0.5, -1.48, 0.28, "vinyl", 0.02, 0.01, 10, 0.004)
        for z in (-1.3, 0.1): s.cyl(((a + b) / 2, 0, z), ((a + b) / 2, 0.4, z), 0.03, "steel", 10)
    for k, (x, z, m) in enumerate(((-0.2, -1.2, "white"), (0.15, -0.9, "red"), (-0.05, 0.1, "white"))): s.lathe((x, 0.76, z), (0, 1, 0), [(0, 0.03), (0.004, 0.038), (0.09, 0.04), (0.092, 0.034), (0.015, 0.032)], m, 18)
    s.box(-0.12, 0.12, 0.76, 0.9, -0.55, -0.45, "steel", 0.006); s.at = I
    for q, m in ((1, wl(-1.9)), (0, wr(1.9))): s.at = m; soffit(s, -3.0 if q else -3.2, 3.2 if q else 3.0, q)
    ceiling(s, -1.67, 1.67, -3.2, 3, (-1.9, -0.2, 1.4, 2.85), ((0, -2.3, 1.2), (0, -0.6, 1.2), (0, 2.0, 0.9)), ((0.9, 0.7, 0.5, 0.6), (-0.9, -2.7, 0.5, 0.6))); s.at = I
    deck(s, -1.9, 1.9, -3.2, 3, 3, 6, "dplate")
    return s

def pelican_hold():
    s = Set("pelican_hold", 127); shell(s, -3.6, 3.6, 7.2, 14.4); P = "paint_grey"
    s.at = wf(7.2); portal(s, 1.2); [strip(s, *sorted((q * 0.658, q * 0.8))) for q in (-1, 1)]; header(s); ribbed(s, -3.6, -0.8); ribbed(s, 0.8, 3.6)
    s.at = wb(14.4); ribbed(s, -3.6, 3.6); s.at = wl(-3.6); ribbed(s, -14.4, -7.2); s.at = wr(3.6); ribbed(s, 7.2, 14.4)
    manifest(s, T(-1.2, 0, 0), P)
    for m, us in ((wl(-3.6), (-14.36, -12.0, -9.6, -7.24)), (wr(3.6), (7.24, 9.6, 12.0, 14.36))):
        s.at = m
        for u in us: s.bar([(0, 0), (0.08, 0), (0.08, 2.2), (0, 2.2)], u - 0.06, u + 0.06, "paint_dark", 0.012); [s.bolt(u, y, 0.08, 0.009) for y in (0.25, 0.8, 1.38, 1.95)]
    # the stowage: a cage of posts and nets in the port quarter
    s.at = I
    for x in (-0.9,):
        for k in range(8): y = 0.12 + k * 0.22; s.box(x - 0.002, x + 0.002, y, y + 0.022, 10.22, 14.38, "webbing", 0)
        for k in range(22): z = 10.24 + k * 0.19; s.box(x - 0.0025, x + 0.0025, 0.05, 1.74, z, z + 0.022, "webbing", 0)
    for z in (10.2, 12.3, 14.36): s.box(-0.94, -0.86, 0, 2.39, z - 0.04, z + 0.04, P, 0.008)
    s.box(-0.94, -0.86, 1.74, 1.8, 10.16, 14.4, P, 0.01)
    # deck: plate, cargo rails, tie-down rings, the painted lane to the stowage
    deck(s, -3.6, 3.6, 7.2, 14.4, 6, 6, "dplate")
    for x in (-2.9, -1.6, 0.4, 1.6, 2.8):
        s.box(x - 0.05, x + 0.05, 0, 0.008, 7.4, 14.35, "steel", 0.003); [s.box(x - 0.02, x + 0.02, 0.008, 0.0085, 7.46 + k * 0.15, 7.54 + k * 0.15, "void", 0) for k in range(46)]
    for x in (-2.3, 1.0, 2.2):
        for z in (8.6, 11.0, 13.4): s.lathe((x, 0.008, z), (0, 1, 0), [(0, 0.045), (0.008, 0.045), (0.01, 0.036)], "iron", 20); s.tube([(x - 0.03, 0.02, z), (x - 0.025, 0.035, z + 0.03), (x, 0.03, z + 0.05), (x + 0.025, 0.035, z + 0.03), (x + 0.03, 0.02, z)], 0.007, "steel", 8, 0.015)
    for a, b, c, d in ((-3.4, -0.9, 10.1, 10.16), (2.62, 2.68, 7.5, 9.5), (2.62, 3.6, 9.46, 9.5)): s.box(a, b, 0.0, 0.0085, c, d, "hazard", 0)
    for q, m in ((0, wl(-3.6)), (1, wr(3.6))): s.at = m; soffit(s, -14.4 if q == 0 else 7.2, -7.2 if q == 0 else 14.4, q)
    ceiling(s, -3.37, 3.37, 7.2, 14.4, (7.4, 9.6, 12.0, 14.25), lamps(s, (-1.8, 1.8), (8.4, 10.8, 13.2), 1.2), ((0, 9.6, 0.7, 0.7), (0, 12.0, 0.7, 0.7)), P); s.at = I
    for z in (9.6, 12.0): s.box(-3.6, 3.6, 2.22, 2.39, z - 0.09, z + 0.09, "paint_dark", 0.012); [s.prism([(e, 2.22), (e + d, 2.22), (e, 1.95)], z - 0.05, z + 0.05, "paint_dark", 0.006) for e, d in ((-3.6, 0.3), (3.6, -0.3))]
    s.box(0.82, 0.9, 2.25, 2.34, 7.2, 14.4, "paint_orange", 0.008); s.box(-0.9, -0.82, 2.25, 2.34, 7.2, 14.4, "pipe", 0.008)
    return s

# ---------------------------------------------------------------- flight decks and engine rooms of their own
# The seat, desk, screens, glass, switchboard and machines stay where the Kestrel has them (the game finds them there); the paint, the floor and what is fitted round them belong to each hull.
import kestrel as KS
def merlin_flight(s):
    """A prospector's flight deck: a survey readout over the port shelf and a cased ore sample on the desk wing."""
    s.at = frame((-1.3, 0, -7.05), (0, 0, -1), (1, 0, 0)); s.box(-0.24, 0.24, 1.9, 2.28, 0.0, 0.2, "paint_slate", 0.012); s.plate(-0.2, 0.2, 1.95, 2.2, 0.2, 0.21, "paint_dark", 0.01, 0.003)
    s.prism(rrect(-0.17, 0.11, 1.98, 2.17, 0.006), 0.21, 0.214, "glass_dark", 0.001); [s.box(0.13, 0.17, 2.0 + k * 0.045, 2.03 + k * 0.045, 0.21, 0.216, ("glow_green", "glow_amber", "glow_green", "plastic")[k], 0.001) for k in range(4)]
    for x in (-0.2, 0.2): s.tube([(x, 2.28, 0.1), (x, 2.33, 0.1)], 0.01, "steel", 8)
    s.at = I; c = (0.88, 0.62, -7.84); s.box(c[0] - 0.09, c[0] + 0.09, 0.602, 0.64, c[2] - 0.12, c[2] + 0.12, "paint_slate", 0.006); s.box(c[0] - 0.08, c[0] + 0.08, 0.64, 0.7, c[2] - 0.11, c[2] + 0.11, "glass_smoke", 0.004)
    s.lathe((c[0], 0.64, c[2]), (0, 1, 0), [(0, 0.035), (0.03, 0.04), (0.045, 0.028), (0.05, 0.0)], "rock", 9)
    s.at = I

def pelican_flight(s):
    """A heavy lander's flight deck: a camera monitor looking down past the legs, a strip of guarded lift switches overhead, a jump seat folded against the bulkhead, hazard paint at the step."""
    c = V((1.02, 2.05, -7.3)); s.at = facing(c, KS.EYE - c); s.box(-0.24, 0.24, -0.16, 0.16, -0.08, 0.0, "paint_olive", 0.012); s.plate(-0.21, 0.21, -0.13, 0.13, 0.0, 0.01, "paint_dark", 0.01, 0.003)
    s.prism(rrect(-0.19, 0.19, -0.11, 0.11, 0.006), 0.01, 0.014, "glass_dark", 0.001); s.box(-0.03, 0.03, 0.16, 0.26, -0.05, -0.02, "steel", 0.004); s.at = I
    for q in (-1, 1):
        a, b = sorted((q * 0.55, q * 1.2)); s.box(a, b, 2.18, 2.29, -6.42, -6.3, "paint_olive", 0.008); s.at = facing(((a + b) / 2, 2.235, -6.42), (0, 0, -1)); s.plate(-(b - a) / 2 + 0.02, (b - a) / 2 - 0.02, -0.045, 0.045, 0, 0.006, "plastic", 0.008, 0.002)
        for k in range(6): s.guard(-(b - a) / 2 + 0.06 + k * (b - a - 0.12) / 5, 0, 0.006, "red" if k % 3 == 0 else "paint_signal")
        s.at = I
    s.at = frame((0, 0, -6.2), (-1, 0, 0), (0, 0, -1)); s.box(0.76, 1.3, 0.45, 0.52, 0.0, 0.1, "paint_olive", 0.01); s.soft(0.78, 1.28, 0.52, 1.0, 0.03, 0.09, "seat", 0.03, 0.01, 8); [s.tube([(x, 1.0, 0.05), (x, 1.1, 0.02)], 0.008, "steel", 8) for x in (0.85, 1.2)]
    s.box(0.8, 1.26, 1.05, 1.08, 0.0, 0.05, "hazard", 0.003); s.at = I
    for z0, z1 in ((-6.3, -6.22),): s.box(-1.2, 1.2, 0.0, 0.004, z0, z1, "hazard", 0)

def merlin_engine(s):
    """A light hull's engine room: three feed lines overhead, one to each bell; an ore assay rack on the forward bulkhead; the radiator panel's gauges."""
    s.at = I
    for k, (x, m) in enumerate(((1.25, "paint_signal"), (1.42, "copper"), (1.59, "pipe"))): s.tube([(x, 2.1, 4.6), (x, 2.3, 4.8), (x, 2.3, 6.4), (-1.2 + k * 1.2, 2.3, 6.7), (-1.2 + k * 1.2, 2.3, 6.98)], 0.028, m, 12, 0.12)
    s.at = wf(3.2); s.box(0.82, 2.28, 0.82, 1.72, 0.0, 0.09, "paint_slate", 0.01); s.plate(0.86, 1.5, 1.3, 1.66, 0.09, 0.1, "paint_dark", 0.01, 0.003); s.prism(rrect(0.9, 1.46, 1.34, 1.62, 0.006), 0.1, 0.104, "glass_dark", 0.001)
    for k in range(7): x = 1.6 + k * 0.095; s.box(x - 0.03, x + 0.03, 1.2, 1.24, 0.05, 0.1, "steel", 0.003); s.lathe((x, 1.24, 0.075), (0, 1, 0), [(0, 0.018), (0.34, 0.018), (0.36, 0.012)], ("glass_smoke", "rock", "glass_smoke", "rock", "rock", "glass_smoke", "rock")[k], 10)
    switches(s, 0.9, 1.46, 0.88, 1.24, 0.09); s.at = I
    s.at = wr(2.4); s.plate(3.3, 3.82, 1.12, 1.82, 0.0, 0.03, "paint_cool", 0.02, 0.004, (2, 2), 0.02); [s.gauge(3.42 + k * 0.14, 1.6, 0.03, 0.05) for k in range(3)]; s.plate(3.36, 3.76, 1.2, 1.36, 0.03, 0.034, "label", 0.004, 0.0005); s.at = I
    for a, b, c, d in ((-0.7, 0.7, 3.25, 3.3), (-0.7, 0.7, 6.9, 6.95)): s.box(a, b, 0, 0.003, c, d, "paint_signal", 0)

def pelican_engine(s):
    """A heavy hull's engine room: twin coolant mains overhead with their handwheels, a chain hoist over the reactor, a second cell cabinet on the forward bulkhead, grating underfoot."""
    s.at = I
    for x in (1.0, 2.0):
        s.tube([(x, 2.1, 4.6), (x, 2.28, 4.75), (x, 2.28, 6.98)], 0.075, "paint_signal" if x < 1.5 else "pipe", 16, 0.14); [s.lathe((x, 2.28, z), (0, 0, 1), [(0, 0.075), (0.0, 0.1), (0.035, 0.1), (0.035, 0.075)], "iron", 16) for z in (5.4, 6.4)]
        s.tube([(x, 2.2, 5.9), (x, 1.98, 5.9)], 0.02, "steel", 8); s.lathe((x, 1.96, 5.9), (0, 1, 0), [(0, 0.11), (0.012, 0.12), (0.024, 0.11)], "red", 20)
    s.box(1.0, 2.0, 2.33, 2.39, 4.55, 4.65, "paint_olive", 0.008); s.box(1.42, 1.58, 2.24, 2.33, 4.52, 4.68, "iron", 0.01)
    for k in range(9): y = 2.22 - k * 0.045; s.lathe((1.5, y, 4.6), (0, 1, 0), [(0, 0.012), (0.035, 0.012)], "iron", 6)
    s.tube([(1.5, 1.82, 4.6), (1.5, 1.78, 4.6), (1.52, 1.74, 4.62), (1.5, 1.72, 4.66)], 0.012, "hazard", 8)
    s.at = wf(3.2); s.box(0.82, 2.3, 0.08, 1.8, 0.0, 0.1, "paint_olive", 0.012)
    for k in range(6): y = 0.15 + k * 0.27; s.plate(0.86, 2.26, y, y + 0.24, 0.1, 0.11, "paint_white", 0.012, 0.004); s.lathe((2.12, y + 0.12, 0.11), (0, 0, 1), [(0, 0.025), (0.01, 0.025), (0.014, 0.018)], "red" if k % 2 else "rubber", 14); s.plate(0.92, 1.2, y + 0.08, y + 0.16, 0.11, 0.112, "label", 0.004, 0.0005)
    s.at = I
    for a, b, c, d in ((-0.72, -0.68, 3.2, 7.0), (0.68, 0.72, 3.2, 6.25)): s.box(a, b, 0, 0.004, c, d, "hazard", 0)

# ---------------------------------------------------------------- outsides
PAINT = ("hull_a",) * 12 + ("hull_e",) * 4 + ("hull_b",) * 2; DARK = ("hull_b",) * 8 + ("hull_d",) * 2; BAND = ("hull_c",)
def collar(s, z, w=1.92, y0=-0.5, y1=2.9):
    """Where a flight deck meets the hull behind it: a heavy frame round the canopy's back edge."""
    for q in (-1, 1): s.box(*sorted((q * 1.63, q * w)), y0, y1, z - 0.04, z + 0.36, "hull_c", 0.03)   # outside the cockpit's own side walls (1.6) and roof (2.34) and under its deck plates (0.03 thick), so none of it shows inside
    s.box(-w, w, 2.36, y1, z - 0.04, z + 0.36, "hull_c", 0.03); s.box(-w, w, y0, -0.035, z - 0.04, z + 0.36, "hull_c", 0.03)
def airlock_mouth(s, x, z0=-0.5, z1=0.7):
    """The outer airlock door's surround: a raised frame, hazard stripes, a grab rail."""
    s.at = frame((x, 0, 0), (0, 0, -1), (1, 0, 0)); a, b = -z1, -z0; ring(s, a - 0.02, b + 0.02, -0.08, 2.1, 0.14, -0.04, 0.09, "hull_d", 0.02)
    for k in range(6): s.prism([(a - 0.16 + k * 0.06, 2.1), (a - 0.13 + k * 0.06, 2.1), (a - 0.16 + k * 0.06, 2.05)], 0.0, 0.02, "hazard", 0) if False else None
    s.box(a - 0.16, b + 0.16, 2.12, 2.2, -0.04, 0.05, "hazard", 0.01); H.rail(s, [(b + 0.3, 0.6, 0.0), (b + 0.3, 0.6, 0.12), (b + 0.3, 1.8, 0.12), (b + 0.3, 1.8, 0.0)]); s.at = I
def nozzle(s, c, r, L, glow="glow_water"):
    """A main engine bell pointing aft."""
    c = V(c); s.lathe(c, (0, 0, 1), [(0, r * 0.82), (0.1, r * 0.84), (0.12, r * 0.72), (0.3, r * 0.7), (L * 0.55, r * 0.86), (L, r), (L + 0.03, r * 0.98), (L, r * 0.95), (L * 0.55, r * 0.78), (0.3, r * 0.5), (0.1, r * 0.3)], "nozzle", 40); s.lathe(c + V((0, 0, 0.13)), (0, 0, 1), [(0, r * 0.28), (0.02, r * 0.27)], glow, 24)
    for z in (0.35, L * 0.6): s.lathe(c + V((0, 0, z)), (0, 0, 1), [(0, r * 0.8 + 0.01), (0.01, r * 0.8 + 0.04), (0.08, r * 0.8 + 0.04), (0.09, r * 0.8 + 0.01)], "hull_b", 36)
def lift(s, x0, x1, z0, z1, n):
    """A bank of belly thrusters: grilles in the hull's underside over downward nozzles."""
    for i in range(n):
        za, zb = z0 + (z1 - z0) * i / n + 0.06, z0 + (z1 - z0) * (i + 1) / n - 0.06; s.box(x0, x1, -0.62, -0.5, za, zb, "hull_d", 0.03); xc, zc = (x0 + x1) / 2, (za + zb) / 2
        s.lathe((xc, -0.5, zc), (0, -1, 0), [(0, min(x1 - x0, zb - za) * 0.42), (0.05, min(x1 - x0, zb - za) * 0.4), (0.16, min(x1 - x0, zb - za) * 0.46), (0.18, min(x1 - x0, zb - za) * 0.44)], "nozzle", 28); s.lathe((xc, -0.56, zc), (0, -1, 0), [(0, min(x1 - x0, zb - za) * 0.2), (0.01, min(x1 - x0, zb - za) * 0.19)], "glow_water", 20)
        [s.box(x0 + 0.02, x1 - 0.02, -0.64, -0.62, zz - 0.012, zz + 0.012, "steel", 0.003) for zz in (za + 0.05, zb - 0.05)]

# ---------------------------------------------------------------- hulls: sections with their long edges chamfered, joined by tapering rings instead of flat steps
def octo(w, y0, y1, c, cb):
    """A hull section's outline: w half-width, c the chamfer on the roof edges, cb on the belly edges. Anticlockwise from the belly's left."""
    return [(-w + cb, y0), (w - cb, y0), (w, y0 + cb), (w, y1 - c), (w - c, y1), (-w + c, y1), (-w, y1 - c), (-w, y0 + cb)]
def ring_loft(s, z0, sec0, z1, sec1, mat="hull_a", bevel=0.02):
    """The tapering skin from one section to the next, open at both ends so nothing shows inside the rooms."""
    bm = bmesh.new(); a = [bm.verts.new((x, y, z0)) for x, y in octo(*sec0)]; b = [bm.verts.new((x, y, z1)) for x, y in octo(*sec1)]; yc = (sec0[1] + sec0[2]) / 2
    for i in range(8):
        j = (i + 1) % 8; f = bm.faces.new((a[i], a[j], b[j], b[i])); f.normal_update(); c = f.calc_center_median()
        if f.normal.dot(V((c.x, c.y - yc, 0))) < 0: f.normal_flip()
    return s.add(bm, mat, bevel)
def chamfers(s, w, z0, z1, y0, y1, c, cb, mats):
    """Plating on the four slanted strips along a section's long edges."""
    for q in (-1, 1):
        for top, cc in ((True, c), (False, cb)):
            if cc < 0.05: continue
            p0 = V((q * w, y1 - cc if top else y0 + cc, 0)); d = V((-q, 1 if top else -1, 0)).normalized(); n = V((q, 1 if top else -1, 0)).normalized(); u = d.cross(n)
            s.at = frame(p0, u, n); sg = 1 if u.z > 0 else -1; a, b = sorted((sg * z0, sg * z1)); H.plating(s, a, b, 0, cc * math.sqrt(2), (), (), 1.6, 0.5, mats); s.at = I
def section(s, w, z0, z1, y0, y1, c, cb, cuts=None, roof=PAINT, belly=DARK, big=1.6):
    """One straight length of hull: flanks (cuts per side, +1 or -1: (a, b, y0, y1) in the flank's own along-coordinates), roof, belly and the chamfers between them."""
    for q in (-1, 1): s.at = frame((q * w, 0, 0), (0, 0, -q), (q, 0, 0)); a, b = sorted((-q * z0, -q * z1)); H.plating(s, a, b, y0 + cb, y1 - c, (cuts or {}).get(q, []), (), big, 0.45, PAINT); s.at = I
    flat(s, -w + c, w - c, z0, z1, y1, True, roof); flat(s, -w + cb, w - cb, z0, z1, y0, False, belly); chamfers(s, w, z0, z1, y0, y1, c, cb, PAINT)
def cap(s, w, z, y0, y1, c, cb, front, mats, cuts=()):
    """A section's end: the plated middle band, and the two trapezoids the chamfers leave above and below it."""
    ends(s, -w, w, y0 + cb, y1 - c, z, front, mats, cuts); t = 0.04 if not front else -0.04
    for lo, hi, ins in ((y1 - c, y1, c), (y0, y0 + cb, cb)):
        if ins < 0.05: continue
        top = lo == y1 - c; poly = [(-w, lo), (w, lo), (w - ins, hi), (-w + ins, hi)] if top else [(-w + ins, lo), (w - ins, lo), (w, hi), (-w, hi)]; s.prism(poly, min(z, z + t), max(z, z + t), mats[0], 0.01)

def merlin_hull():
    """Slim and short: a cabin spine that swells round life support and the airlock, narrows over the engine room and again over the hold, every edge chamfered; a sensor mast and ore clamps on the belly."""
    s = Set("merlin_hull", 131); s.limit, s.round = 0.9, 1; Y0, Y1, C, CB = -0.5, 2.9, 0.55, 0.3
    collar(s, -4.36)
    # the spine, the swell round life support and the airlock, the engine room, the hold; tapering rings where they meet
    section(s, 1.72, -4.0, -2.5, Y0, Y1, 0.4, 0.25); ring_loft(s, -2.5, (1.72, Y0, Y1, 0.4, 0.25), -1.1, (3.4, Y0, Y1, C, CB))
    section(s, 3.4, -1.1, 3.1, Y0, Y1, C, CB, {1: [(-0.7, 0.5, -0.1, 2.2)]}); ring_loft(s, 3.1, (3.4, Y0, Y1, C, CB), 3.6, (2.9, Y0, Y1, C, CB))
    section(s, 2.9, 3.6, 7.1, Y0, Y1, C, CB); ring_loft(s, 7.1, (2.9, Y0, Y1, C, CB), 7.8, (2.3, Y0, Y1, C, CB))
    section(s, 2.3, 7.8, 11.0, Y0, Y1, C, CB); cap(s, 2.3, 11.0, Y0, Y1, C, CB, False, DARK, [(-1.1, 1.1, 0.0, 2.1)])
    # a chin under the canopy, sloping back into the spine's belly
    s.prism([(-1.5, -0.5), (1.5, -0.5), (1.2, -0.85), (-1.2, -0.85)], -4.3, -2.6, "hull_b", 0.04); s.at = frame((0, -0.5, -4.3), (1, 0, 0), (0, -0.6, -1)); s.box(-1.4, 1.4, -0.32, 0.0, -0.03, 0.0, "hull_d", 0.01); s.at = I
    airlock_mouth(s, 3.4)
    # main engines: two bells under the hold, a third high, each in a tapering cowl
    for x, y in ((-1.2, 0.5), (1.2, 0.5), (0, 2.1)):
        r = 0.5 if y < 1 else 0.42; s.lathe((x, y, 10.6), (0, 0, 1), [(0, r + 0.32), (0.4, r + 0.3), (0.62, r + 0.12), (0.64, r + 0.06)], "hull_b", 28); nozzle(s, (x, y, 11.2), r, 1.1)
    # radiators on the engine room's flanks, a sensor mast on the spine, ore clamps under the belly
    for q in (-1, 1):
        x0, x1 = sorted((q * 2.95, q * 3.05)); s.box(x0, x1, 0.4, 2.2, 3.9, 6.7, "hull_d", 0.01); [s.box(x0 - 0.01, x1 + 0.01, 0.45, 2.15, z, z + 0.04, "steel", 0.004) for z in [4.0 + k * 0.12 for k in range(23)]]
        H.thruster(s, (q * 1.75, 1.4, -3.4), (q, 0.1, -0.3)); H.thruster(s, (q * 2.35, 1.9, 10.5), (q, 0.3, 0.2)); s.at = I
    s.lathe((0, 2.9, -0.4), (0, 1, 0), [(0, 0.22), (0.06, 0.2), (0.1, 0.08), (1.1, 0.05), (1.14, 0.09), (1.3, 0.09)], "hull_b", 16); s.lathe((0, 4.2, -0.4), (0, 1, 0), [(0, 0.16), (0.05, 0.18), (0.12, 0.05)], "glow_amber", 14)
    s.box(-1.0, 1.0, 2.9, 3.05, 4.0, 6.4, "hull_d", 0.03); s.at = facing((0, 3.05, 5.2), (0, 1, 0), (0, 0, -1)); s.louvres(-0.85, 0.85, -1.05, 1.05, 0.0, "hull_d", 0.08, 0.05, 0.04); s.at = I
    for z in (0.5, 5.6):
        for q in (-1, 1): s.box(*sorted((q * 0.6, q * 1.1)), -0.75, -0.5, z - 0.5, z + 0.5, "hull_c", 0.03); s.box(*sorted((q * 0.95, q * 1.15)), -1.0, -0.75, z - 0.45, z + 0.45, "hazard", 0.02)
    lift(s, -1.0, 1.0, -3.6, -1.6, 2); lift(s, -1.95, -1.15, 8.0, 10.6, 2); lift(s, 1.15, 1.95, 8.0, 10.6, 2)
    return s

def pelican_hull():
    """Broad and built round its hold: a narrow crew deck forward flaring into the wide body, the roof edges chamfered, the belly flat for the legs; banks of belly thrusters, engines in nacelles."""
    s = Set("pelican_hull", 137); s.limit, s.round = 1.2, 1; Y0, Y1, C = -0.5, 2.9, 0.6
    collar(s, -8.86)
    section(s, 2.9, -8.5, -4.3, Y0, Y1, 0.45, 0, {q: [tuple(sorted((-q * -6.0, -q * -4.4))) + (1.2, 1.7)] for q in (-1, 1)}); cap(s, 2.9, -8.5, Y0, Y1, 0.45, 0, True, BAND, [(-1.92, 1.92, -0.5, 2.9)])
    for q in (-1, 1): s.at = frame((q * 2.9, 0, 0), (0, 0, -q), (q, 0, 0)); a, b = sorted((q * 6.0, q * 4.4)); ring(s, a, b, 1.2, 1.7, 0.06, -0.03, 0.05, "hull_d", 0.02); s.box(a, b, 1.2, 1.7, -0.06, -0.04, "port", 0); s.at = I
    ring_loft(s, -4.3, (2.9, Y0, Y1, 0.45, 0), -2.6, (4.1, Y0, Y1, C, 0))
    section(s, 4.1, -2.6, 14.8, Y0, Y1, C, 0, {1: [(-0.7, 0.5, -0.1, 2.2)]}, PAINT, DARK, 1.6)
    cap(s, 4.1, 14.8, Y0, Y1, C, 0, False, DARK, [(-3.0, 3.0, -0.4, 2.4)])
    # the cargo ramp: a hinged plate across the stern
    s.at = frame((0, 0, 14.8), (1, 0, 0), (0, 0, 1)); s.plate(-2.98, 2.98, -0.38, 2.28, -0.05, 0.04, "hull_c", 0.06, 0.012, (12, 6), 0.05, 0.012); [s.box(-2.9, 2.9, y - 0.03, y + 0.03, 0.04, 0.06, "hull_d", 0.008) for y in (0.3, 0.9, 1.5, 2.1)]; s.box(-3.0, 3.0, -0.44, -0.36, -0.04, 0.12, "steel", 0.02); s.at = I
    for q in (-1, 1): s.cyl((q * 3.05, -0.4, 14.9), (q * 3.05, 2.3, 14.9), 0.08, "steel", 12); s.box(*sorted((q * 3.0, q * 3.4)), 1.9, 2.3, 14.6, 15.0, "hazard", 0.02)
    airlock_mouth(s, 4.1)
    # four engines in two nacelles on the shoulders, faired into the flank with a tapering pylon
    for q in (-1, 1):
        s.prism([(q * 4.1, 1.1), (q * 4.1, 2.7), (q * 4.75, 2.45), (q * 4.75, 1.35)], 8.4, 13.4, "hull_d", 0.04)
        for y in (1.4, 2.5): c = V((q * 5.2, y, 0)); s.lathe(c + V((0, 0, 7.4)), (0, 0, 1), [(0, 0.05), (0.5, 0.42), (1.0, 0.55), (5.4, 0.56), (6.1, 0.5)], "hull_b", 28); [s.lathe(c + V((0, 0, z)), (0, 0, 1), [(0, 0.57), (0.01, 0.6), (0.1, 0.6), (0.11, 0.57)], "hull_c", 28) for z in (9.0, 11.2)]; nozzle(s, c + V((0, 0, 13.5)), 0.48, 0.9)
        for z in (-1.8, 14.2): H.thruster(s, (q * 4.15, 2.0, z), (q, 0.2, 0))
    # belly: three banks of lift thrusters, and the hold's floor beams showing between them
    lift(s, -3.6, -1.6, -2.0, 2.6, 3); lift(s, 1.6, 3.6, -2.0, 2.6, 3); lift(s, -3.6, -1.6, 6.0, 12.6, 4); lift(s, 1.6, 3.6, 6.0, 12.6, 4); lift(s, -1.2, 1.2, -7.8, -4.4, 2)
    for z in (3.1, 7.1, 14.7): s.box(-4.15, 4.15, -0.62, -0.5, z - 0.12, z + 0.12, "hull_c", 0.02)
    # roof: a long radiator, the antenna farm, a crane rail over the hold
    s.at = facing((0, 2.9, 4.0), (0, 1, 0), (0, 0, -1)); s.louvres(-1.8, 1.8, -3.4, 3.4, 0.03, "hull_d", 0.09, 0.05, 0.05); s.at = I
    for x in (-3.0, 3.0): s.tube([(x, 2.9, 7.4), (x, 3.25, 7.4), (x, 3.25, 14.4), (x, 2.9, 14.4)], 0.09, "hazard", 12, 0.2)
    for k, (x, z, hgt) in enumerate(((-1.6, -6.4, 1.4), (-1.1, -6.0, 0.9), (1.4, -6.8, 1.1))): s.cyl((x, 2.9, z), (x, 2.9 + hgt, z), 0.03, "steel", 8)
    s.lathe((1.2, 2.9, -4.6), (0, 1, 0), [(0, 0.7), (0.06, 0.66), (0.14, 0.4), (0.16, 0.05)], "hull_b", 36)
    return s

# ---------------------------------------------------------------- life support, airlocks and the workshop of each hull's own
def merlin_life(s):
    """A light hull's life support: a gas analyser on the aft panel with its sample line to the deckhead, a spare scrubber cartridge clipped above it, signal-orange floor lines."""
    s.at = wb(3); s.box(0.98, 1.66, 1.1, 1.6, 0.02, 0.11, "paint_slate", 0.012); s.plate(1.04, 1.42, 1.3, 1.54, 0.11, 0.114, "glass_dark", 0.006, 0.002); s.plate(1.04, 1.42, 1.16, 1.24, 0.11, 0.113, "label", 0.004, 0.0005)
    [s.button(1.53, 1.48 - i * 0.07, 0.11, m, 0.025, 0.012) for i, m in enumerate(("glow_green", "glow_amber", "plastic"))]; s.tube([(1.3, 1.6, 0.06), (1.3, 2.3, 0.06)], 0.008, "copper", 8); s.tube([(1.12, 1.1, 0.06), (1.12, 0.95, 0.06), (0.95, 0.95, 0.06)], 0.006, "rubber", 8, 0.03)
    for x in (1.06, 1.56): s.box(x - 0.02, x + 0.02, 1.68, 1.9, 0.02, 0.15, "steel", 0.004)
    s.lathe((0.98, 1.79, 0.09), (1, 0, 0), [(0, 0.03), (0.02, 0.06), (0.66, 0.06), (0.68, 0.03)], "paint_signal", 18); s.box(1.2, 1.4, 1.73, 1.85, 0.148, 0.152, "label", 0.002)
    s.at = I
    for a, b, c, d in ((-1.0, -0.96, -0.9, 0.4), (-1.0, -0.96, 1.6, 2.9)): s.box(a, b, 0, 0.003, c, d, "paint_signal", 0)

def pelican_life(s):
    """A heavy hull's life support, for a crew: an emergency mask cabinet on the aft panel, a pressure log board, grating underfoot."""
    s.at = wb(3); s.box(0.98, 1.68, 1.1, 1.92, 0.02, 0.03, "paint_white", 0.004); ring(s, 0.98, 1.68, 1.1, 1.92, 0.03, 0.03, 0.15, "paint_white", 0.008); s.box(0.98, 1.68, 1.8, 1.88, 0.15, 0.154, "red", 0.002); s.prism(rrect(1.03, 1.63, 1.14, 1.76, 0.01), 0.15, 0.156, "glass_smoke", 0.002)
    for i in range(4): u, y = 1.17 + (i % 2) * 0.32, 1.28 + (i // 2) * 0.28; s.lathe((u, y, 0.04), (0, 0, 1), [(0, 0.06), (0.03, 0.065), (0.07, 0.05), (0.09, 0.0)], "hazard", 16); s.tube([(u, y - 0.06, 0.06), (u + 0.04, y - 0.1, 0.06), (u + 0.1, y - 0.06, 0.05)], 0.008, "rubber", 6, 0.02)
    s.knob(1.6, 1.45, 0.156, 0.014); s.at = wf(-1); s.plate(-1.68, -1.2, 1.2, 1.7, 0.0, 0.02, "paint_olive", 0.02, 0.004, (2, 2), 0.02); s.plate(-1.62, -1.26, 1.26, 1.62, 0.02, 0.024, "label", 0.004, 0.0005); s.tube([(-1.44, 1.7, 0.03), (-1.44, 1.76, 0.03)], 0.004, "steel", 6); s.at = I

def merlin_lock(s):
    """A prospector's airlock: core tubes and sample bags clipped beside the cycle control, signal-orange floor lines."""
    s.at = wb(1.2); s.box(-1.33, -0.95, 0.95, 1.86, 0.0, 0.025, "paint_slate", 0.006)
    for j in range(3): u = -1.25 + j * 0.11; s.box(u - 0.03, u + 0.03, 1.5, 1.53, 0.025, 0.08, "steel", 0.003); s.lathe((u, 1.02, 0.055), (0, 1, 0), [(0, 0.024), (0.48, 0.024), (0.5, 0.012)], "glass_smoke", 10); s.lathe((u, 1.04, 0.055), (0, 1, 0), [(0, 0.02), (0.18 + 0.12 * j, 0.02)], "rock", 10)
    for j in range(3): u = -1.25 + j * 0.11; s.box(u - 0.006, u + 0.006, 1.78, 1.82, 0.025, 0.05, "steel", 0.002); s.soft(u - 0.045, u + 0.045, 1.58, 1.78, 0.03, 0.085, ("webbing", "paint_signal", "webbing")[j], 0.02, 0.008, 6)
    s.at = I
    for a, b, c, d in ((0.96, 1.0, -0.9, 1.1), (2.2, 2.36, 0.9, 1.1)): s.box(a, b, 0, 0.003, c, d, "paint_signal", 0)

def pelican_lock(s):
    """A heavy hull's airlock: a tether reel on the aft bulkhead with its hook clipped off, magnetic boots on a shelf below."""
    s.at = wb(1.2); s.box(-1.34, -0.95, 1.2, 1.74, 0.0, 0.02, "paint_olive", 0.006); s.lathe((-1.145, 1.47, 0.02), (0, 0, 1), [(0, 0.19), (0.02, 0.19), (0.02, 0.13), (0.11, 0.13), (0.11, 0.19), (0.13, 0.19)], "paint_olive", 28); s.lathe((-1.145, 1.47, 0.04), (0, 0, 1), [(0, 0.14), (0.07, 0.14)], "hazard", 28)
    s.lathe((-1.145, 1.47, 0.13), (0, 0, 1), [(0, 0.03), (0.03, 0.03)], "steel", 12); s.tube([(-1.0, 1.34, 0.08), (-0.99, 1.24, 0.09), (-1.02, 1.12, 0.08)], 0.008, "hazard", 6); s.box(-1.05, -0.99, 1.04, 1.12, 0.05, 0.11, "steel", 0.008)
    s.box(-1.34, -0.95, 0.4, 0.43, 0.0, 0.26, "steel", 0.004); [s.soft(u, u + 0.15, 0.43, 0.68, 0.03, 0.25, "rubber", 0.03, 0.01, 6) for u in (-1.3, -1.12)]; [s.box(u + 0.01, u + 0.14, 0.43, 0.46, 0.02, 0.26, "iron", 0.006) for u in (-1.3, -1.12)]; s.at = I

def pelican_shop(s):
    """A heavy hull's workshop: a welding set strapped in the corner with its torch and goggles on the dark board, a lamp hung on a chain, grating underfoot."""
    s.at = wf(1.4)
    for u, m in ((2.1, "paint_olive"), (2.27, "red")): R.tank(s, (u, 0.02, 0.1), 0.78, 0.065, m, "hazard"); s.lathe((u, 0.86, 0.1), (0, 1, 0), [(0, 0.02), (0.08, 0.02)], "steel", 10)
    s.box(2.0, 2.38, 0.5, 0.55, 0.0, 0.175, "webbing", 0.004); s.tube([(2.1, 0.94, 0.1), (2.1, 1.06, 0.12), (1.96, 1.3, 0.06), (2.04, 1.52, 0.03)], 0.009, "rubber", 8, 0.08); s.tube([(2.27, 0.94, 0.1), (2.24, 1.08, 0.12), (1.98, 1.32, 0.065), (2.05, 1.52, 0.035)], 0.009, "red", 8, 0.08)
    s.box(2.0, 2.1, 1.52, 1.58, 0.02, 0.06, "iron", 0.004); s.lathe((2.05, 1.58, 0.06), (0, 1, 0), [(0, 0.014), (0.2, 0.012), (0.24, 0.005)], "steel", 10)
    for u in (2.2, 2.31): s.lathe((u, 1.78, 0.02), (0, 0, 1), [(0, 0.042), (0.02, 0.042), (0.025, 0.036)], "glass_dark", 16)
    s.box(2.24, 2.27, 1.77, 1.79, 0.02, 0.04, "rubber", 0.002); s.at = I
    for k in range(6): s.lathe((1.65, 2.4 - k * 0.03, 2.2), (0, 1, 0), [(0, 0.008), (0.028, 0.008)], "iron", 6)
    s.lathe((1.65, 2.2, 2.2), (0, -1, 0), [(0, 0.02), (0.02, 0.07), (0.07, 0.09), (0.075, 0.0)], "paint_olive", 18); s.lathe((1.65, 2.13, 2.2), (0, 1, 0), [(0, 0.06), (0.004, 0.06)], "glow_lamp", 18)

ROOMS = ("merlin_cabin", "merlin_hold", "pelican_quarters", "pelican_mess", "pelican_hold")
ALL = {"merlin_cockpit": lambda: KS.cockpit("merlin_cockpit", "paint_cool", "paint_slate", 0.9, merlin_flight), "pelican_cockpit": lambda: KS.cockpit("pelican_cockpit", "paint_white", "paint_olive", 1.35, pelican_flight),
       "merlin_life": lambda: R.life("merlin_life", "paint_cool", "dplate", merlin_life), "pelican_life": lambda: R.life("pelican_life", "paint_white", "grate", pelican_life), "merlin_airlock": lambda: R.airlock("merlin_airlock", "paint_cool", "dplate", merlin_lock), "pelican_airlock": lambda: R.airlock("pelican_airlock", "paint_white", "grate", pelican_lock), "pelican_workshop": lambda: R.workshop("pelican_workshop", "paint_olive", "grate", pelican_shop),
       "merlin_engineering": lambda: R.engineering("merlin_engineering", "paint_cool", "dplate", merlin_engine), "pelican_engineering": lambda: R.engineering("pelican_engineering", "paint_olive", "grate", pelican_engine), "merlin_cabin": merlin_cabin, "merlin_hold": merlin_hold, "pelican_quarters": pelican_quarters, "pelican_mess": pelican_mess, "pelican_hold": pelican_hold, "merlin_hull": merlin_hull, "pelican_hull": pelican_hull,
       "merlin_gear": lambda: H.gear("merlin_gear", ((0, -5.4), (-1.9, 8.6), (1.9, 8.6)), 141), "pelican_gear": lambda: H.gear("pelican_gear", ((-2.6, -6.6), (2.6, -6.6), (-3.2, 11.8), (3.2, 11.8)), 143)}
