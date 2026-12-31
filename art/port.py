"""A city's spaceport: a long white hangar over four bays with the pads on its roof, a concourse along their doors, and a tall terminal hall glazed onto the city, with a clinic and a bar off it and an airlock onto the street.
Built in a far century for people who fly as others take a tram: pale composite panels with fine seams, light let into the ceilings in lines, stone underfoot, a tree. Sizes follow sim/Port.cs."""
from station import *
import harbour as B, outpost as O
C0, C1, Z, X, S, N, H = 8.0, 18.0, 67.0, 48.0, -24.0, 18.0, 9.0
LX, LL = 33.0, 4.0; L1 = S - 0.4; L0 = L1 - LL   # the street airlock across the hall's south wall
BAYS = (-50.4, -16.8, 16.8, 50.4)
GZ0, GZ1, GH = 4.0, 7.9, 4.2   # the vehicle gate in each bay's back wall, bay axes (sim/BayGates.cs GateBox): x -13 to -12
PAL = dict(deck="deck_grey", plate="dplate", low="concrete_pale", high="corr_white", belt="paint_teal", line="line_white", dark="hull_slate", pier="hull_pale", crane="paint_teal", frame="hull_slate")
def new(name, seed, limit=1.3, reach=1.0): s = Set(name, seed); s.limit, s.reach = limit, reach; return s

def lines(s, x0, x1, z0, z1, y, pitch, along_x=True, glow="glow_panel"):
    """Light let into the ceiling in long thin lines, each in a shallow channel."""
    if along_x:
        n = max(1, round((z1 - z0) / pitch)); [(s.box(x0, x1, y - 0.03, y, z0 + (z1 - z0) * (i + 0.5) / n - 0.09, z0 + (z1 - z0) * (i + 0.5) / n + 0.09, "hull_slate", 0.004), s.box(x0 + 0.05, x1 - 0.05, y - 0.035, y - 0.03, z0 + (z1 - z0) * (i + 0.5) / n - 0.05, z0 + (z1 - z0) * (i + 0.5) / n + 0.05, glow, 0)) for i in range(n)]
    else:
        n = max(1, round((x1 - x0) / pitch)); [(s.box(x0 + (x1 - x0) * (i + 0.5) / n - 0.09, x0 + (x1 - x0) * (i + 0.5) / n + 0.09, y - 0.03, y, z0, z1, "hull_slate", 0.004), s.box(x0 + (x1 - x0) * (i + 0.5) / n - 0.05, x0 + (x1 - x0) * (i + 0.5) / n + 0.05, y - 0.035, y - 0.03, z0 + 0.05, z1 - 0.05, glow, 0)) for i in range(n)]
def shell(s, x0, x1, z0, z1, h, doors, floor_="terrazzo", low="hull_slate", high="hull_pale", top="paint_white", split=0.9, panel=1.6):
    """A room of the port: a stone floor, a dark skirting band to knee height with a lit strip along its top, pale panels above with fine shadow joints, a pale ceiling."""
    slabs(s, x0, x1, z0, z1, floor_, 1.6, bevel=0.002, deep=0.02)
    for side, at, a, b in (("l", x0, z0, z1), ("r", x1, z0, z1), ("f", z0, x0, x1), ("b", z1, x0, x1)):
        Hs = O.hol(side, *doors.get(side, [])); u0, u1 = on(s, side, at, a, b)
        clad(s, u0, u1, 0.0, split, low, panel, split, Hs, 0.004, 0.03, 0.004, wear=0.2); clad(s, u0, u1, split, h, high, panel, min(3.0, h - split), Hs, 0.008, 0.018, 0.003, wear=0.05)
        band(s, u0, u1, split - 0.03, split, 0.035, "glow_panel", 0.0, Hs, 0.0)
        for c0, c1, d0, d1 in Hs: ring(s, c0 - 0.06, c1 + 0.06, d0 - (0.2 if d0 < 0.05 else 0.06), d1 + 0.06, 0.06, -0.2, 0.03, "hull_slate", 0.004)
        off(s)
    panels(s, x0, x1, z0, z1, h, top, 1.6, (), 0.012, 0.008)
def desk(s, x0, x1, z0, z1, h=1.1, face="hull_pale"):
    """A counter of one piece, its front curving under, a strip of light at its foot, a flat screen set into its top facing +x."""
    s.box(x0 + 0.08, x1, 0.1, h - 0.06, z0, z1, face, 0.06); s.box(x0, x1, h - 0.06, h, z0 - 0.02, z1 + 0.02, "marble", 0.01); s.box(x0 + 0.12, x1 - 0.04, 0, 0.1, z0 + 0.04, z1 - 0.04, "hull_slate", 0.004); s.box(x0 + 0.1, x0 + 0.12, 0.02, 0.06, z0 + 0.1, z1 - 0.1, "glow_under", 0)
    c = (z0 + z1) / 2; s.box(x0 + 0.3, x0 + 0.34, h, h + 0.5, c - 0.36, c + 0.36, "glass_dark", 0.004); s.box(x0 + 0.34, x0 + 0.342, h + 0.03, h + 0.47, c - 0.33, c + 0.33, "pad_screen", 0)
def seats(s, x, z, n=6, flip=False):
    """A row of moulded seats on one beam, as in any terminal."""
    w = 0.6; x0 = x - n * w / 2; s.box(x0, x0 + n * w, 0.28, 0.34, z - 0.06, z + 0.06, "steel", 0.01)
    for k in (0.15, n * w - 0.15): s.box(x0 + k - 0.04, x0 + k + 0.04, 0, 0.3, z - 0.2, z + 0.2, "steel", 0.01)
    q = -1 if flip else 1
    for i in range(n): a = x0 + i * w + 0.03; s.soft(a, a + w - 0.06, 0.34, 0.45, z - 0.25, z + 0.25, "plastic_gloss" if i % 3 else "hide_teal", 0.04, 0.02, 6); s.soft(a, a + w - 0.06, 0.45, 0.95, z + q * 0.25 - (0.06 if q > 0 else 0), z + q * 0.25 + (0.0 if q > 0 else 0.06), "plastic_gloss" if i % 3 else "hide_teal", 0.03, 0.02, 6)
def screen(s, x0, x1, y0, y1, z, mat="glow_panel"):
    """A thin screen hung from the ceiling on two rods, both faces lit (the live picture is put on by the client)."""
    s.box(x0, x1, y0, y1, z - 0.03, z + 0.03, "hull_slate", 0.01); s.box(x0 + 0.04, x1 - 0.04, y0 + 0.04, y1 - 0.04, z - 0.035, z + 0.035, "glass_dark", 0)
    for x in (x0 + 0.2, x1 - 0.2): s.cyl((x, y1, z), (x, y1 + 1.6, z), 0.012, "steel", 6)

# ---------------------------------------------------------------- rooms
def concourse():
    s = new("pt_concourse", 201); bays = [(z - 2, z + 2, 0, 3.2) for z in BAYS]; wins = [(a, b, 0.9, 3.4) for z in BAYS for a, b in ((z + 3.75, z + 8.15), (z - 8.15, z - 3.75))]
    shell(s, C0, C1, -Z, Z, 6.0, dict(l=bays + wins, r=[(9, 15, 0, 4.2), (-15, -9, 0, 4.2)]), "terrazzo", "hull_slate", "hull_pale", "paint_white", 0.9, 1.6)
    s.at = frame((0, 0, 0), (0, 0, 1), (-1, 0, 0)); lines(s, -Z + 0.5, Z - 0.5, -C1 + 0.8, -C0 - 0.8, 6.0, 2.2); off(s)
    desk(s, C1 - 2.4, C1 - 1.6, 3, 6); desk(s, C1 - 2.4, C1 - 1.6, -6, -3, face="paint_teal")
    for z in (-36.0, -26.0, 26.0, 36.0, -60.0, 60.0): bench(s, 12.2, 13.8, z - 2.4, z + 2.4, seat="hide_teal", leg="steel", frame_="hull_slate")
    for z in (-33.6, 0.0, 33.6):   # baggage lockers: a wall of small doors, each with its lamp
        s.box(C1 - 0.5, C1, 0, 2.2, z - 1.2, z + 1.2, "hull_pale", 0.01)
        for i in range(4):
            for j in range(5): s.box(C1 - 0.51, C1 - 0.5, 0.1 + i * 0.52, 0.56 + i * 0.52, z - 1.15 + j * 0.46, z - 0.73 + j * 0.46, "hull_bone", 0.004); s.box(C1 - 0.515, C1 - 0.51, 0.5 + i * 0.52, 0.52 + i * 0.52, z - 0.8 + j * 0.46, z - 0.76 + j * 0.46, "glow_green" if (i + j) % 4 else "glow_red", 0)
    # the floor: a lit line down the middle toward the hall, a ring of light at each bay door
    s.box(C0 + 4.95, C0 + 5.05, 0, 0.004, -Z + 1, Z - 1, "glow_under", 0)
    for z in BAYS: ring_(s, C0 + 0.02, C0 + 2.4, z - 2.4, z + 2.4, 0.08, 0, 0.006, "glow_panel", 0)
    # a long screen of departures over each way into the hall
    for z in (12.0, -12.0): s.box(C1 - 0.08, C1, 4.5, 5.5, z - 2.6, z + 2.6, "glass_dark", 0.01)
    return s
def hall():
    s = new("pt_hall", 202, 1.6, 1.4); views = dict(f=[(20, 30.4, 1, 7.4), (35.6, 46, 1, 7.4), (LX - 1, LX + 1, 0, 2.6)], r=[(-20, 14, 1, 8)], l=[(9, 15, 0, 4.2), (-15, -9, 0, 4.2)], b=[(23.6, 26.4, 0, 2.6), (38, 41.2, 0, 2.8)])
    shell(s, C1 + 0.4, X, S, N, H, views, "terrazzo", "hull_slate", "hull_pale", "paint_white", 1.0, 2.0)
    # the glazing: slim mullions, a transom, a deep sill
    for x0, x1 in ((20, 30.4), (35.6, 46)):
        n = round((x1 - x0) / 2.6); [s.box(x0 + (x1 - x0) * i / n - 0.05, x0 + (x1 - x0) * i / n + 0.05, 1, 7.4, S - 0.3, S - 0.02, "hull_slate", 0.004) for i in range(1, n)]; s.box(x0, x1, 4.9, 5.0, S - 0.3, S - 0.02, "hull_slate", 0.004); s.box(x0 - 0.1, x1 + 0.1, 0.94, 1.0, S - 0.3, S - 0.01, "marble", 0.004)
    for i in range(1, 9): z = -20 + 34 * i / 9; s.box(X + 0.02, X + 0.3, 1, 8, z - 0.05, z + 0.05, "hull_slate", 0.004)
    s.box(X + 0.02, X + 0.3, 4.4, 4.5, -20, 14, "hull_slate", 0.004); s.box(X + 0.01, X + 0.3, 0.94, 1.0, -20.1, 14.1, "marble", 0.004)
    # the ceiling: a coffered grid of light, deep beams between
    for x in (24, 30, 36, 42): s.box(x - 0.2, x + 0.2, H - 0.6, H, S, N, "hull_pale", 0.02)
    for z in (-18, -12, -6, 0, 6, 12): s.box(C1 + 0.4, X, H - 0.6, H, z - 0.2, z + 0.2, "hull_pale", 0.02)
    for x in (21, 27, 33, 39, 45):
        for z in (-21, -15, -9, -3, 3, 9, 15): s.box(x - 2.2, x + 2.2, H - 0.62, H - 0.6, z - 2.2, z + 2.2, "glow_sky", 0)
    # the market: a long counter, shelves of what the city makes behind it
    desk(s, X - 2.4, X - 1.6, -12.4, -6.4); O.shelving(s, X - 0.5, X, -13, -6, 2.6)
    # rows of seats facing each other, the tree in its planter, the board's wall
    for x in (24.0, 29.0, 34.0):
        for z in (-4.0, 4.0): seats(s, x, z, 6, z < 0)
    c = (41.0, 0.0); s.box(39.4, 42.6, 0, 0.9, -1.6, 1.6, "marble", 0.03); s.box(39.6, 42.4, 0.84, 0.88, -1.4, 1.4, "soil", 0)
    s.lathe((c[0], 0.86, c[1]), (0, 1, 0), [(0, 0.22), (2.0, 0.16), (4.6, 0.1), (5.2, 0.05)], "bark", 10)
    for k in range(9): a = k * math.tau / 9; L = s.r.uniform(1.6, 2.4); s.cyl((c[0], 3.6 + k * 0.18, c[1]), (c[0] + math.cos(a) * L, 4.6 + k * 0.2, c[1] + math.sin(a) * L), 0.05, "bark", 6)
    for k in range(5): plant(s, c[0] + s.r.uniform(-0.6, 0.6), 4.0 + k * 0.35, c[1] + s.r.uniform(-0.6, 0.6), 2.0, "leaf", 18)
    for x in (39.8, 42.2):
        for z in (-1.2, 1.2): plant(s, x, 0.88, z, 0.5, "fern", 8)
    s.box(25.6, 30.4, 0.7, 2.7, N - 0.06, N, "hull_slate", 0.01)   # the board's frame
    # customs by the lock: a desk, a gate frame of light
    desk(s, LX + 2.6, LX + 4.4, S + 1.0, S + 1.8, 1.1, "hull_slate")
    for x in (LX - 1.2, LX + 1.2): s.box(x - 0.08, x + 0.08, 0, 2.4, S + 0.6, S + 0.8, "hull_slate", 0.01); s.box(x - 0.02, x + 0.02, 0.2, 2.2, S + 0.62, S + 0.78, "glow_panel", 0)
    s.box(LX - 1.28, LX + 1.28, 2.4, 2.56, S + 0.6, S + 0.8, "hull_slate", 0.01)
    return s
def clinic():
    s = new("pt_clinic", 203); shell(s, C1 + 0.4, 32, N + 0.4, 32, 3.4, dict(f=[(23.6, 26.4, 0, 2.6)]), "tile_white", "paint_teal", "paint_white", "paint_white", 1.0, 1.4)
    s.at = frame((0, 0, 0), (1, 0, 0), (0, 0, 1)); lines(s, C1 + 1, 31.4, N + 1, 31.4, 3.4, 1.6, False, "glow_clinic"); off(s)
    for z in (21.4, 25.0):   # the beds: a frame that holds its patient, a screen over each
        s.box(28.6, 30.8, 0.5, 0.62, z - 0.5, z + 0.5, "hull_pale", 0.04); s.soft(28.65, 30.75, 0.62, 0.75, z - 0.46, z + 0.46, "mattress", 0.04, 0.02, 6); s.box(30.6, 30.8, 0.75, 1.0, z - 0.5, z + 0.5, "hull_pale", 0.02)
        s.box(29.2, 30.2, 0, 0.5, z - 0.3, z + 0.3, "hull_slate", 0.04); s.box(31.9, 31.96, 1.4, 2.1, z - 0.45, z + 0.45, "glass_dark", 0); s.box(31.88, 31.9, 1.45, 2.05, z - 0.4, z + 0.4, "pad_screen", 0)
    s.box(C1 + 0.4, C1 + 1.0, 0, 2, 19, 23, "paint_white", 0.01); [s.box(C1 + 1.0, C1 + 1.02, 0.1 + j * 0.47, 0.53 + j * 0.47, 19.1, 22.9, "glass_frost", 0) for j in range(4)]
    s.box(19.2, 20.6, 0, 0.9, 28.6, 30.2, "hull_pale", 0.04); s.box(19.15, 20.65, 0.9, 0.95, 28.55, 30.25, "marble", 0.004); s.box(19.2, 19.4, 0.95, 1.3, 28.8, 30.0, "glass_dark", 0.01); s.box(19.4, 19.402, 1.0, 1.26, 28.9, 29.9, "pad_screen", 0)
    return s
def bar():
    s = new("pt_bar", 204); shell(s, 32.4, X, N + 0.4, 32, 3.8, dict(f=[(38, 41.2, 0, 2.8)]), "walnut_floor", "wall_oxblood", "hull_bone", "ceiling_dark", 1.1, 1.2)
    for x in (35.0, 40.0, 44.5): s.box(x - 1.6, x + 1.6, 3.76, 3.8, 22, 30, "hull_slate", 0.004); s.box(x - 1.5, x + 1.5, 3.755, 3.76, 22.1, 29.9, "glow_bar", 0)
    s.box(X - 3.4, X - 2.6, 0, 1.06, 21, 30.2, "walnut", 0.02); s.box(X - 3.5, X - 2.5, 1.06, 1.1, 20.9, 30.3, "marble", 0.004); s.box(X - 3.42, X - 3.4, 0.05, 0.1, 21.1, 30.1, "glow_under", 0)
    s.box(X - 0.5, X, 0, 2.4, 20, 31.6, "walnut", 0.01)
    for y in (1.2, 1.6, 2.0):
        s.box(X - 0.45, X, y - 0.02, y, 20.2, 31.4, "glass_smoke", 0.002); s.box(X - 0.04, X, y, y + 0.36, 20.2, 31.4, "mirror", 0)
        z = 20.4
        while z < 31.2: s.lathe((X - 0.25, y, z), (0, 1, 0), [(0, 0.04), (0.22, 0.04), (0.26, 0.015), (0.32, 0.012)], s.r.choice(["bottle_amber", "bottle_green", "bottle_clear", "bottle_red"]), 10); z += s.r.uniform(0.12, 0.2)
    for z in (22.0, 24.0, 26.0, 28.0): stool(s, X - 4.0, z, metal="steel")
    for x, z in ((35.6, 22.4), (35.6, 28.0), (40.0, 25.2)):
        table(s, x, z, 0.45, top="marble", metal="steel")
        for a in (0, 2.1, 4.2): stool(s, x + math.cos(a) * 0.85, z + math.sin(a) * 0.85, h=0.46, metal="steel")
    return s
def lock():
    """The airlock onto the street: a short white tube with a grating floor, a lamp over each door, the gauge and the pump grille on the east wall."""
    s = new("pt_lock", 210); hole = [(LX - 1, LX + 1, 0, 2.6)]
    shell(s, LX - 1.8, LX + 1.8, L0, L1, 3.0, dict(f=hole, b=hole), "grate", "hull_slate", "hull_pale", "hull_pale", 1.0, 1.2)
    for z, m in ((L0 + 0.02, "glow_red"), (L1 - 0.02, "glow_green")): s.box(LX - 0.12, LX + 0.12, 2.72, 2.84, z - 0.02, z + 0.02, m, 0.01)
    s.box(LX + 1.76, LX + 1.8, 0.2, 0.8, L0 + 0.6, L0 + 1.2, "iron", 0.004)
    for z in (L0 + 0.8, L0 + 2.0, L0 + 3.2): s.cyl((LX - 1.8, 1.7, z), (LX - 1.65, 1.75, z), 0.02, "steel", 8)
    O.fitting(s, LX - 0.5, LX + 0.5, (L0 + L1) / 2, 2.98)
    return s

# ---------------------------------------------------------------- the vehicle gate
def bay_walls(s, p):
    """The bay's walls as every station has them, with the gate cut through the back one, a surround and a way through the wall to the grounds."""
    for side, at, a, b in (("l", -12, -16, 16), ("r", 16, -16, 16), ("f", -16, -12, 16), ("b", 16, -12, 16)):
        u0, u1 = on(s, side, at, a, b); H = B.HOLES if side == "r" else O.hol("l", (GZ0, GZ1, 0, GH)) if side == "l" else []
        clad(s, u0, u1, 0.25, 2.9, p["low"], 1.4, 1.32, H, 0.012, 0.03, 0.006, wear=0.8); clad(s, u0, u1, 3.5, 10.4, p["high"], 2.0, 1.73, H, 0.014, 0.03, 0.006, wear=0.5); band(s, u0, u1, 0, 0.25, 0.06, "iron", 0.008, H); band(s, u0, u1, 2.9, 3.5, 0.045, p["belt"], 0.006, H); band(s, u0, u1, 2.9, 2.94, 0.055, p["line"], 0.003, H); band(s, u0, u1, 3.46, 3.5, 0.055, p["line"], 0.003, H); band(s, u0, u1, 10.4, 11, 0.12, p["dark"], 0.01)
        for y, r, m in ((9.3, 0.13, "pipe"), (9.65, 0.07, "copper"), (8.95, 0.06, "steel")):
            s.cyl((u0, y, 0.3), (u1, y, 0.3), r, m, 18); n = int((u1 - u0) / 4)
            for i in range(n): x = u0 + 2 + i * 4; B.flange(s, (x, y, 0.3), (1, 0, 0), r, "iron", 8)
        for i in range(int((u1 - u0) / 2)): x = u0 + 1 + i * 2; s.box(x - 0.03, x + 0.03, 8.8, 9.8, 0.02, 0.06, "iron", 0.004); s.box(x - 0.03, x + 0.03, 8.8, 8.86, 0.02, 0.36, "iron", 0.004)
    u0, u1 = on(s, "l", -12, GZ0, GZ1); portalframe(s, u0, u1, 0, GH, p["frame"], p["line"], 0.3, 0.12, 0.2)
    for a, b in ((u0 - 0.3, u0 - 0.06), (u1 + 0.06, u1 + 0.3)): s.box(a, b, 0, 1.2, 0.12, 0.14, "hazard_big", 0)   # struck jambs
    s.box(u0 + 0.6, u1 - 0.6, GH + 0.42, GH + 0.72, 0.0, 0.1, p["dark"], 0.01); s.box(u0 + 0.7, u1 - 0.7, GH + 0.5, GH + 0.64, 0.1, 0.11, "glow_amber", 0)   # the lamp over it
    off(s)
    # the way through the wall: reveals, a lintel and a sill plate, and the lane painted in from it
    for z in (GZ0, GZ1): s.box(-13, -12, 0, GH, z - 0.02 if z == GZ0 else z, z if z == GZ0 else z + 0.02, "hull_slate", 0.004)
    s.box(-13, -12, GH, GH + 0.02, GZ0, GZ1, "hull_slate", 0.004); s.box(-13.02, -11.98, -0.01, 0.006, GZ0, GZ1, "dplate", 0.003); s.box(-12.02, -11.92, 0, 0.012, GZ0, GZ1, "hazard", 0)
    for z in (GZ0 + 0.3, GZ1 - 0.45): s.box(-11.9, -4.2, -0.01, 0.003, z, z + 0.15, "line_white", 0)
    for k in range(6): x = -11.4 + k * 1.2; s.box(x, x + 0.5, -0.01, 0.003, (GZ0 + GZ1) / 2 - 0.08, (GZ0 + GZ1) / 2 + 0.08, "line_white", 0)
def gate():
    """The gate's door, a shutter of ribbed slats with a rubber sill and a struck bottom rail, drawn in its own axes: across z, bottom at y 0, rising into the wall when it opens."""
    s = new("pt_gate", 212, 1.4, 1.2); w = (GZ1 - GZ0) / 2 + 0.06; n = 14; h = (GH + 0.04) / n
    for i in range(n): y = i * h; s.box(-0.04, 0.04, y + 0.01, y + h - 0.01, -w, w, "hull_pale", 0.012, wear=0.5); s.box(-0.055, 0.055, y + h - 0.035, y + h - 0.012, -w, w, "hull_slate", 0.004)
    s.box(-0.07, 0.07, 0, 0.3, -w, w, "hazard_big", 0.01); s.box(-0.06, 0.06, -0.01, 0.02, -w, w, "rubber", 0.004)
    for z in (-w + 0.04, w - 0.04): s.box(-0.06, 0.06, 0, GH, z - 0.04, z + 0.04, "steel", 0.004)
    for z in (-0.9, 0.9): s.box(-0.045, 0.045, 1.6, 2.0, z - 0.5, z + 0.5, "glass_smoke", 0.004)   # two vision panes
    return s

# ---------------------------------------------------------------- outside
def skin(s, x0, x1, z0, z1, y1, holes=None, sides="lrfb", mat="hull_pale", bay=3.2):
    """Outer walls of pale composite panel in tall bays, a slim dark joint between, a lit line under the parapet."""
    for side, at, a, b in (("l", x0, z0, z1), ("r", x1, z0, z1), ("f", z0, x0, x1), ("b", z1, x0, x1)):
        if side not in sides: continue
        u0, u1 = on(s, O.OUT[side], at, a, b); Hs = O.hol(O.OUT[side], *(holes or {}).get(side, []))
        clad(s, u0, u1, -0.5, y1 - 0.5, mat, bay, y1, Hs, 0.03, 0.06, 0.01, wear=0.15)
        s.box(u0, u1, y1 - 0.5, y1, 0.0, 0.3, "hull_slate", 0.02); s.box(u0, u1, y1 - 0.62, y1 - 0.56, 0.06, 0.1, "glow_panel", 0); off(s)
def outer():
    s = new("pt_out", 209, 12.0, 5.0); pads = [(-21.0, 5.0, z - 15, z + 17) for z in BAYS]
    skin(s, -21.4, C0 + 0.2, -Z - 0.6, Z + 0.6, 14.9, dict(l=[(z + GZ0, z + GZ1, -0.5, GH) for z in BAYS]), bay=4.2)
    for z in BAYS:   # each bay's gate seen from the grounds: a deep surround struck with hazard paint, a lamp over it, and a concrete apron
        u0, u1 = on(s, "r", -21.4, z + GZ0, z + GZ1); s.box(u0 - 0.5, u0, -0.5, GH + 0.5, 0, 0.35, "hull_slate", 0.02); s.box(u1, u1 + 0.5, -0.5, GH + 0.5, 0, 0.35, "hull_slate", 0.02); s.box(u0 - 0.5, u1 + 0.5, GH, GH + 0.5, 0, 0.35, "hull_slate", 0.02)
        for a, b in ((u0 - 0.5, u0), (u1, u1 + 0.5)): s.box(a, b, 0, 1.4, 0.35, 0.36, "hazard_big", 0)
        s.box(u0, u1, GH + 0.55, GH + 0.8, 0, 0.3, "hull_slate", 0.01); s.box(u0 + 0.2, u1 - 0.2, GH + 0.6, GH + 0.75, 0.3, 0.31, "glow_amber", 0); off(s)
        s.box(-29.4, -21.4, -0.6, 0.0, z + GZ0 - 1.2, z + GZ1 + 1.2, "concrete_pale", 0.02); s.box(-21.6, -21.4, 0, 0.012, z + GZ0, z + GZ1, "hazard", 0)
    roof = [(-21.4, C0 + 0.2, -Z - 0.6, Z + 0.6)]; [s.box(a, b, 14.5, 14.9, c, d, "hull_pale", 0.02) for a, b, c, d in cut(roof, pads)]
    for a, b, c, d in pads:
        for q in cut([(a, b, c, d)], [(C0 - 16.4 - 9, C0 - 16.4 + 9, c + 2, d - 2)]): s.box(q[0], q[1], 14.5, 14.98, q[2], q[3], "pad_deck", 0.01)   # open over the lift, which carries its own deck: a ship going down passed through a solid one
        ring_(s, a, b, c, d, 1.0, 14.9, 15.1, "hull_slate", 0.04); ring_(s, a + 1.2, b - 1.2, c + 1.2, d - 1.2, 0.3, 14.98, 15.02, "line_big", 0.01)
        for x, z in ((a + 0.6, c + 0.6), (b - 0.6, c + 0.6), (a + 0.6, d - 0.6), (b - 0.6, d - 0.6)): s.box(x - 0.15, x + 0.15, 15, 17.6, z - 0.15, z + 0.15, "hull_slate", 0.02); s.box(x - 0.3, x + 0.3, 17.6, 17.8, z - 0.3, z + 0.3, "glow_panel", 0.02)
    # the concourse: a low glazed band along the hangar
    skin(s, C0, C1 + 0.6, -Z - 0.6, Z + 0.6, 6.6, sides="fb"); u0, u1 = on(s, "l", C1 + 0.6, -Z - 0.6, Z + 0.6)
    clad(s, u0, u1, -0.5, 1.0, "hull_pale", 3.2, 1.5, (), 0.03, 0.06, 0.01); s.box(u0, u1, 1.0, 5.2, 0.0, 0.05, "win_day_out", 0); s.box(u0, u1, 5.2, 6.6, 0.0, 0.3, "hull_slate", 0.02); [s.box(u0 + k * 3.2 - 0.06, u0 + k * 3.2 + 0.06, 1.0, 5.2, 0, 0.12, "hull_slate", 0.004) for k in range(int((u1 - u0) / 3.2) + 1)]; off(s)
    # the hall standing taller, its corners rounded off by a vertical fin, a canopy over the street door
    skin(s, C1 + 0.2, X + 0.6, S - 0.6, N + 0.6, H + 0.6, dict(b=[(20, 30.4, 1, 7.4), (35.6, 46, 1, 7.4), (LX - 2.2, LX + 2.2, -0.5, 3.4)], l=[(-20, 14, 1, 8)]), "lrfb", "hull_pale", 3.0)
    for x, z in ((X + 0.6, S - 0.6), (X + 0.6, N + 0.6)): s.cyl((x, -0.5, z), (x, H + 0.6, z), 0.6, "hull_pale", 16)
    s.box(LX - 6, LX + 6, 3.6, 3.85, L0 - 4.0, S - 0.6, "hull_pale", 0.06); s.box(LX - 5.8, LX + 5.8, 3.56, 3.6, L0 - 3.8, S - 0.8, "glow_sky", 0)
    for x in (LX - 5.6, LX + 5.6): s.cyl((x, 0, L0 - 3.6), (x, 3.6, L0 - 3.6), 0.12, "hull_slate", 12)
    # the wing of clinic and bar
    skin(s, C1 + 0.2, X + 0.6, N, 32.6, 4.6, sides="rb", bay=2.4)
    # the lock's porch, and the apron of the street before it
    skin(s, LX - 2.2, LX + 2.2, L0 - 0.4, S - 0.4, 3.4, dict(f=[(LX - 1, LX + 1, 0, 2.6)]), "lrf", "hull_pale", 2.2)
    s.box(LX - 8, LX + 8, -0.6, 0.0, L0 - 8, S - 0.6, "concrete_pale", 0.02); [s.box(LX - 8, LX + 8, 0, 0.004, L0 - 8 + k * 1.6, L0 - 8 + k * 1.6 + 0.04, "hull_slate", 0) for k in range(5)]
    # the name on the hall's crown and a beacon mast at the hangar's corner
    c = (-20.0, 14.9, -Z); s.cyl(c, (c[0], 34, c[2]), 0.25, "hull_slate", 10); s.box(c[0] - 0.3, c[0] + 0.3, 34, 34.4, c[2] - 0.3, c[2] + 0.3, "glow_red", 0.02)
    return s

ALL = {"pt_concourse": concourse, "pt_hall": hall, "pt_clinic": clinic, "pt_bar": bar, "pt_lock": lock, "pt_out": outer, "pt_bay": lambda: B.bay("pt_bay", 205, dict(PAL, walls=bay_walls)), "pt_gate": gate, "pt_shutter": lambda: B.shutter("pt_shutter", "hull_pale"),
       "pt_leaf_l": lambda: leaf("pt_leaf_l", 1.0, 2.6, "hull_pale", "glass_frost", "hull_slate")}
ROOMS = ["pt_concourse", "pt_hall", "pt_clinic", "pt_bar", "pt_lock"]
