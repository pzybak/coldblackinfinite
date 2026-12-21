"""An outpost: a mining camp on an airless moon. A steel hangar over two bays with the pads on its roof, a long ready room along their doors where suits are kept, and behind it a low hab of mess, bunks and sick bay with regolith banked against its walls. Sizes follow sim/Outpost.cs."""
from station import *
import harbour as B
R, M, Z, H = 8.0, 30.0, 34.0, 3.6
OX, LL = 12.0, 3.2; L1 = -Z - 0.4; L0 = L1 - LL   # the airlock onto the ground: across the ready room's south end, room z L0..L1, the outer door just past L0
LOCKERS = (-30, -26.8, -19, -15.8, 15.8, 19, 26.8, 30); TANKS = (-16, -9.5, 9.5, 16); MAST = 38.0; BUNKS = ((10.4, 0), (10.4, 2), (18.0, 0), (18.0, 1), (18.0, 2))
PAL = dict(deck="deck_steel", plate="dplate", low="concrete_cool", high="corr_cool", belt="paint_signal", line="iron", dark="plate", pier="paint_slate", crane="paint_ochre", frame="plate")
def new(name, seed, limit=1.3, reach=1.0): s = Set(name, seed); s.limit, s.reach = limit, reach; return s
def rnd(s, a, b): return s.r.uniform(a, b)
def hol(side, *hs): return [(min(along(side, a), along(side, b)), max(along(side, a), along(side, b)), c, d) for a, b, c, d in hs]

# ---------------------------------------------------------------- the inside of a hab: sheet walls on studs, a skirting of kick plate, cable trays overhead
def shell(s, x0, x1, z0, z1, h, doors, low="paint_slate", high="wall_grey", floor_="rubber_floor", split=1.1, top="paint_cream"):
    slabs(s, x0, x1, z0, z1, floor_, 1.2, bevel=0.002, deep=0.02)
    for side, at, a, b in (("l", x0, z0, z1), ("r", x1, z0, z1), ("f", z0, x0, x1), ("b", z1, x0, x1)):
        Hs = hol(side, *doors.get(side, [])); u0, u1 = on(s, side, at, a, b)
        clad(s, u0, u1, 0.15, split, low, 1.2, split - 0.15, Hs, 0.004, 0.02, 0.003, wear=0.7); clad(s, u0, u1, split, h, high, 1.2, h - split, Hs, 0.006, 0.016, 0.002, wear=0.3)
        band(s, u0, u1, 0, 0.15, 0.024, "dplate", 0.002, Hs, 0.8); band(s, u0, u1, split - 0.02, split + 0.02, 0.03, "iron", 0.002, Hs, 0.5)
        for c0, c1, d0, d1 in Hs: ring(s, c0 - 0.07, c1 + 0.07, d0 - (0.2 if d0 < 0.05 else 0.07), d1 + 0.07, 0.07, -0.15, 0.04, "paint_signal", 0.004)
        off(s)
    panels(s, x0, x1, z0, z1, h, top, 1.2, (), 0.015, 0.01)
def tray(s, x0, x1, z, y):
    """An open cable tray under the ceiling with its cables."""
    s.box(x0, x1, y - 0.012, y, z - 0.15, z + 0.15, "pipe_grey", 0.002); [s.box(x0, x1, y - 0.07, y, z + q - 0.006, z + q + 0.006, "pipe_grey", 0.001) for q in (-0.15, 0.15)]
    for i, m in enumerate(("cable_red", "cable_blue", "rubber", "rubber", "cable_blue")): q = -0.11 + i * 0.055; s.cyl((x0, y - 0.03, z + q), (x1, y - 0.03, z + q), 0.014, m, 6)
    n = max(1, round((x1 - x0) / 1.8)); [s.cyl((x0 + (x1 - x0) * (i + 0.5) / n, y, z), (x0 + (x1 - x0) * (i + 0.5) / n, y + 0.4, z), 0.008, "iron", 6) for i in range(n)]
def fitting(s, x0, x1, z, y):
    """A caged work light under the ceiling."""
    s.box(x0, x1, y - 0.06, y, z - 0.09, z + 0.09, "paint_grey", 0.006); s.box(x0 + 0.04, x1 - 0.04, y - 0.075, y - 0.06, z - 0.06, z + 0.06, "glow_lamp_cold", 0)
    n = max(2, round((x1 - x0) / 0.15)); [s.box(x0 + (x1 - x0) * i / n - 0.004, x0 + (x1 - x0) * i / n + 0.004, y - 0.1, y - 0.06, z - 0.08, z + 0.08, "iron", 0) for i in range(1, n)]
def locker(s, x, z, h=2.1, w=2.4, d=0.7, open_=False):
    """A suit locker against the +x wall: two doors of mesh over a hanging suit, helmet on the shelf, boots below."""
    x1 = x; x0 = x - d; z0, z1 = z - w / 2, z + w / 2; s.box(x0, x1, 0, 0.1, z0, z1, "iron", 0.004); s.box(x0 + 0.03, x1, h - 0.04, h, z0, z1, "paint_slate", 0.006)
    for q in (z0, z1 - 0.04, z0 + w / 2 - 0.02): s.box(x0, x1, 0, h, q, q + 0.04, "paint_slate", 0.004)
    for a, b in ((z0 + 0.04, z0 + w / 2 - 0.02), (z0 + w / 2 + 0.02, z1 - 0.04)):
        c = (a + b) / 2; m = x0 + 0.34; s.box(x1 - 0.12, x1 - 0.04, 0.6, 1.5, c - 0.22, c + 0.22, "suit_shell", 0.03)   # the pack, against the back
        s.soft(m - 0.15, m + 0.15, 1.0, 1.52, c - 0.24, c + 0.24, "suit_cloth", 0.08, 0.03, 8); s.box(m - 0.17, m + 0.17, 1.4, 1.56, c - 0.27, c + 0.27, "suit_shell", 0.04)   # torso and the yoke the helmet seals to
        for q in (-1, 1): s.soft(m - 0.09, m + 0.09, 0.12, 1.02, c + q * 0.13 - 0.085, c + q * 0.13 + 0.085, "suit_cloth", 0.06, 0.02, 6); s.soft(m - 0.07, m + 0.07, 0.85, 1.48, c + q * 0.31 - 0.065, c + q * 0.31 + 0.065, "suit_cloth", 0.05, 0.02, 6); s.box(m - 0.07, m + 0.07, 0.8, 0.9, c + q * 0.31 - 0.06, c + q * 0.31 + 0.06, "suit_glove", 0.03)
        s.lathe((x0 + 0.33, 1.72, c), (0, 1, 0), [(0, 0.06), (0.02, 0.15), (0.12, 0.16), (0.26, 0.12), (0.3, 0.02)], "suit_shell", 18)
        s.box(x0 + 0.1, x0 + 0.45, 0.1, 0.32, a + 0.15, c - 0.03, "rubber", 0.04); s.box(x0 + 0.1, x0 + 0.45, 0.1, 0.32, c + 0.03, b - 0.15, "rubber", 0.04); s.box(x0 + 0.08, x1 - 0.06, 1.7, 1.72, a, b, "steel", 0.002)
        if not open_: n = int((b - a) / 0.07); [s.box(x0 - 0.016, x0 - 0.004, 0.12, h - 0.06, a + (b - a) * (k + 0.5) / n - 0.008, a + (b - a) * (k + 0.5) / n + 0.008, "steel", 0) for k in range(n)]; [s.box(x0 - 0.02, x0, y0, y0 + 0.02, a, b, "steel", 0) for y0 in (0.6, 1.2)]; [s.box(x0 - 0.03, x0, y0, y0 + 0.04, a, b, "paint_slate", 0.003) for y0 in (0.12, h - 0.1)]
        s.box(x0 - 0.05, x0 - 0.01, 0.9, 1.2, b - 0.12, b - 0.09, "steel", 0.004)
    s.box(x0 + 0.1, x1 - 0.1, h - 0.03, h + 0.002, z0 + 0.1, z1 - 0.1, "label_pale", 0)
def steelbench(s, x0, x1, z0, z1, h=0.46):
    s.box(x0, x1, h - 0.04, h, z0, z1, "dplate", 0.004)
    for z in (z0 + 0.15, z1 - 0.15): s.box(x0 + 0.04, x1 - 0.04, 0, h - 0.04, z - 0.025, z + 0.025, "paint_slate", 0.003)
    s.box(x0 + 0.08, x1 - 0.08, 0.12, 0.15, z0 + 0.15, z1 - 0.15, "paint_slate", 0.003)
def desk(s, x0, x1, z0, z1, h=1.15, face="paint_slate", top="laminate"):
    """A counter with a screen on it, the screen facing +x (towards whoever stands behind it)."""
    s.box(x0 + 0.04, x1 - 0.04, 0, h - 0.05, z0 + 0.04, z1 - 0.04, face, 0.01, wear=0.6); s.box(x0, x1, h - 0.05, h, z0, z1, top, 0.006); s.box(x0 - 0.01, x1 + 0.01, 0, 0.1, z0 + 0.02, z1 - 0.02, "rubber", 0.004)
    c = (z0 + z1) / 2; s.box(x0 + 0.35, x0 + 0.4, h, h + 0.42, c - 0.32, c + 0.32, "plastic", 0.01); s.box(x0 + 0.4, x0 + 0.402, h + 0.04, h + 0.38, c - 0.28, c + 0.28, "pad_screen", 0); s.box(x0 + 0.42, x0 + 0.6, h, h + 0.02, c - 0.22, c + 0.22, "plastic", 0.004)
def shelving(s, x0, x1, z0, z1, h, fill=True):
    """Steel shelving with tins, boxes and bagged stores on it."""
    for x in (x0, x1 - 0.04):
        for z in (z0, z1 - 0.04): s.box(x, x + 0.04, 0, h, z, z + 0.04, "steel", 0.002)
    n = 5; [s.box(x0, x1, 0.15 + i * (h - 0.2) / (n - 1), 0.17 + i * (h - 0.2) / (n - 1), z0, z1, "steel", 0.002) for i in range(n)]
    if not fill: return
    for i in range(n - 1):
        y = 0.17 + i * (h - 0.2) / (n - 1); z = z0 + 0.05
        while z < z1 - 0.25:
            k = s.r.random(); w = rnd(s, 0.18, 0.45)
            if k < 0.35: [s.lathe((x0 + (x1 - x0) * q, y, z + w / 2), (0, 1, 0), [(0, 0.06), (0.14, 0.06)], s.r.choice(["label", "plastic_white", "label_pale"]), 10) for q in (0.3, 0.7)]
            elif k < 0.75: s.box(x0 + 0.05, x1 - 0.05, y, y + rnd(s, 0.15, 0.34), z, z + w, s.r.choice(["cardboard", "cardboard", "plastic_white", "plastic_blue"]), 0.008)
            else: s.soft(x0 + 0.06, x1 - 0.06, y, y + rnd(s, 0.14, 0.26), z, z + w, s.r.choice(["sacking", "sacking", "cloth_canvas"]), 0.04, 0.02, 6)
            z += w + rnd(s, 0.03, 0.12)

# ---------------------------------------------------------------- rooms
def ready():
    s = new("op_ready", 101); bays = [(z - 2, z + 2, 0, 3.2) for z in (-16.8, 16.8)]; wins = [(a, b, 0.95, 3.1) for z in (-16.8, 16.8) for a, b in ((z + 3.75, z + 8.15), (z - 8.15, z - 3.75))]
    shell(s, R, R + 8, -Z, Z, 4.2, dict(l=bays + wins, r=[(-1.6, 1.6, 0, 2.6)], f=[(OX - 0.8, OX + 0.8, 0, 2.2)]), "paint_slate", "wall_grey", "rubber_floor", 1.2, "paint_cream")
    for z in LOCKERS: locker(s, R + 8, z, open_=z in (-19, 26.8))
    for z in (-24.0, -10.0, 10.0, 24.0): steelbench(s, R + 5.6, R + 6.2, z - 1.4, z + 1.4)
    desk(s, R + 5.6, R + 6.4, 3.2, 6.2); desk(s, R + 5.6, R + 6.4, -6.4, -3.4, face="paint_signal")
    # grating to stamp the dust off on, at each bay door, and the hazard line on the floor
    for z in (-16.8, 16.8):
        s.box(R + 0.02, R + 2.2, 0, 0.02, z - 2.2, z + 2.2, "grate", 0); ring_(s, R + 0.02, R + 2.3, z - 2.3, z + 2.3, 0.1, 0, 0.022, "hazard", 0.002)
    for z in (-Z + 0.6, Z - 0.6): s.box(R + 0.2, R + 7.8, 0, 0.004, z - 0.05, z + 0.05, "line_white", 0)
    s.at = frame((0, 0, 0), (0, 0, 1), (-1, 0, 0)); [tray(s, -Z + 0.3, Z - 0.3, -x, 4.1) for x in (R + 1.2, R + 6.8)]; off(s)
    for z in range(-30, 31, 6): fitting(s, R + 3.0, R + 5.2, z + 0.0, 4.18)
    # a suit charging rack, an extinguisher, the board of who is outside
    s.at = frame((R, 0, 0), (0, 0, -1), (1, 0, 0))
    for z in (-2.2, 9.0, 29.5): s.box(-z - 0.2, -z + 0.2, 1.2, 1.75, 0.02, 0.2, "paint_orange", 0.02); s.cyl((-z, 1.25, 0.11), (-z, 1.68, 0.11), 0.07, "red", 14)
    off(s); s.at = frame((R + 8, 0, 0), (0, 0, 1), (-1, 0, 0)); s.box(7.0, 9.4, 1.1, 2.4, 0.02, 0.05, "plastic_white", 0.01); [s.box(7.1 + i * 0.36, 7.38 + i * 0.36, 1.2, 2.3, 0.05, 0.055, "label", 0) for i in range(6)]; off(s)   # beside the door to the hab, not across it
    # the airlock's control beside its inner door: a steel box, a gauge, a lamp
    s.box(OX + 1.3, OX + 1.7, 1.15, 1.65, -Z, -Z + 0.05, "paint_dark", 0.01); s.lathe((OX + 1.5, 1.45, -Z + 0.05), (0, 0, 1), [(0, 0.08), (0.01, 0.085), (0.02, 0.08)], "label", 20); s.box(OX + 1.42, OX + 1.58, 1.22, 1.28, -Z + 0.05, -Z + 0.06, "glow_green", 0)
    return s
def lock():
    """The airlock out onto the moon: a steel box with a grating floor, benches to sit on while it cycles, a lamp over each door and the gauge between them."""
    s = new("op_lock", 110); hole = [(OX - 0.8, OX + 0.8, 0, 2.2)]
    shell(s, OX - 1.6, OX + 1.6, L0, L1, 2.6, dict(f=hole, b=hole), "paint_slate", "dplate", "grate", 1.0, "dplate")
    for x0, x1 in ((OX - 1.6, OX - 1.15), (OX + 1.15, OX + 1.6)): s.box(x0, x1, 0.42, 0.48, L0 + 0.5, L1 - 0.5, "steel", 0.004); [s.box(x0 + 0.05, x1 - 0.05, 0, 0.42, z - 0.04, z + 0.04, "iron", 0.004) for z in (L0 + 0.7, L1 - 0.7)]
    for z, m in ((L0 + 0.02, "glow_red"), (L1 - 0.02, "glow_green")): s.box(OX - 0.12, OX + 0.12, 2.32, 2.44, z - 0.02, z + 0.02, m, 0.01)
    for z in (L0 + 0.05, L1 - 0.05): ring_(s, OX - 0.95, OX + 0.95, z - 0.35 if z > L0 + 1 else z, z if z > L0 + 1 else z + 0.35, 0.08, 0, 0.012, "hazard", 0.002)
    # the gauge and the pump's grille on the east wall, hooks for helmets on the west
    s.box(OX + 1.56, OX + 1.6, 1.3, 1.9, -Z - 2.3, -Z - 1.7, "paint_dark", 0.01); s.lathe((OX + 1.55, 1.6, -Z - 2.0), (-1, 0, 0), [(0, 0.07), (0.01, 0.075), (0.02, 0.07)], "label", 20); s.box(OX + 1.54, OX + 1.56, 1.58, 1.62, -Z - 2.08, -Z - 2.0, "red", 0)
    s.box(OX + 1.56, OX + 1.6, 0.2, 0.8, -Z - 3.2, -Z - 2.6, "iron", 0.004)
    for z in (-Z - 1.6, -Z - 2.4, -Z - 3.2): s.cyl((OX - 1.6, 1.7, z), (OX - 1.45, 1.75, z), 0.02, "steel", 8)
    fitting(s, OX - 0.5, OX + 0.5, (L0 + L1) / 2, 2.58)
    return s
def mess():
    s = new("op_mess", 102); shell(s, R + 8.4, M, -9, 9, H, dict(l=[(-1.6, 1.6, 0, 2.6)], b=[(19.2, 20.6, 0, 2.2)], f=[(19.2, 20.6, 0, 2.2)], r=[(-6, 6, 1.0, 2.4)]), "paint_cool", "plaster_warm", "floor_grey", 1.0, "paint_cream")
    # the window over the ground outside: a deep frame, three panes
    u0, u1 = on(s, "r", M, -6, 6); ring(s, u0 - 0.1, u1 + 0.1, 0.9, 2.5, 0.1, -0.2, 0.06, "paint_slate", 0.004); [s.box(u0 + i * 4 - 0.05, u0 + i * 4 + 0.05, 1.0, 2.4, -0.2, 0.04, "paint_slate", 0.004) for i in (1, 2)]; s.box(u0, u1, 0.95, 1.0, -0.2, 0.12, "laminate", 0.004); off(s)
    # the store: a counter, the till, shelves of everything behind
    desk(s, M - 2.6, M - 1.8, -8.6, -3.0, 1.1, "paint_cool", "laminate"); shelving(s, M - 0.4, M, -9, -2.6, 2.4)
    s.box(M - 2.3, M - 1.9, 1.1, 1.14, -4.2, -3.6, "plastic", 0.004)
    # two long tables, benches each side
    for z in (-1.0, 3.6):
        s.box(19.5, 26.5, 0.71, 0.75, z - 0.45, z + 0.45, "laminate", 0.006); [s.box(x - 0.03, x + 0.03, 0, 0.71, z - 0.35, z + 0.35, "steel", 0.004) for x in (19.8, 23.0, 26.2)]
        for q in (-0.85, 0.85): s.box(19.5, 26.5, 0.41, 0.45, z + q - 0.18, z + q + 0.18, "laminate", 0.004); [s.box(x - 0.03, x + 0.03, 0, 0.41, z + q - 0.12, z + q + 0.12, "steel", 0.003) for x in (19.8, 23.0, 26.2)]
        for i in range(5): x = 20.2 + i * 1.4; s.lathe((x, 0.75, z + (0.2 if i % 2 else -0.2)), (0, 1, 0), [(0, 0.035), (0.1, 0.045), (0.105, 0.045)], "plastic_white" if i % 3 else "plastic_blue", 12)
    # the galley along the north wall: steel worktop, a range under a hood, a water boiler
    s.box(22.5, M - 0.8, 0, 0.86, 8.4, 9, "steel", 0.006); s.box(22.5, M - 0.8, 0.86, 0.92, 8.36, 9, "steel", 0.004); s.box(25, 26.4, 0.92, 0.94, 8.45, 8.95, "iron", 0.004); [s.lathe((25.35 + i * 0.7, 0.94, 8.7), (0, 1, 0), [(0, 0.12), (0.01, 0.12)], "glow_heat", 12) for i in range(2)]
    s.box(24.9, 26.5, 1.9, 2.3, 8.3, 9, "steel", 0.006); s.lathe((23.4, 0.92, 8.7), (0, 1, 0), [(0, 0.16), (0.5, 0.16), (0.55, 0.1)], "steel", 16)
    s.box(M - 0.8, M, 0, 1.9, 2, 9, "steel", 0.006); s.box(M - 0.82, M - 0.8, 0.2, 1.7, 2.2, 5.4, "iron", 0.002)
    for z in (-6.0, 0.0, 6.0): fitting(s, 21.5, 24.5, z, H - 0.02)
    s.at = frame((0, 0, -9), (1, 0, 0), (0, 0, 1)); s.box(23, 25.8, 1.2, 2.4, 0.02, 0.04, "planks", 0.004); [s.box(23.2 + i * 0.5, 23.55 + i * 0.5, 1.5 + (i % 2) * 0.4, 1.95 + (i % 2) * 0.4, 0.04, 0.045, "newsprint", 0) for i in range(5)]; off(s)
    return s
def bunk():
    s = new("op_bunk", 103); shell(s, R + 8.4, M - 4, 9.4, 19, 2.8, dict(f=[(19.2, 20.6, 0, 2.2)]), "paint_cool", "plaster_warm", "carpet_grey", 1.0, "paint_cream")
    for z, i in BUNKS:
        x0, x1 = 17.2 + i * 2.1, 19.0 + i * 2.1; z0, z1 = z - 0.5, z + 0.5
        for x in (x0, x1 - 0.05):
            for q in (z0, z1 - 0.05): s.box(x, x + 0.05, 0, 1.9, q, q + 0.05, "steel", 0.003)
        for y in (0.32, 1.32): s.box(x0, x1, y, y + 0.05, z0, z1, "steel", 0.004); s.soft(x0 + 0.06, x1 - 0.06, y + 0.05, y + 0.18, z0 + 0.04, z1 - 0.04, "mattress", 0.04, 0.02, 6); s.soft(x0 + 0.5 + rnd(s, 0, 0.3), x1 - 0.06, y + 0.17, y + 0.24, z0 + 0.03, z1 - 0.03, s.r.choice(["blanket", "blanket_teal", "cloth_navy", "fleece"]), 0.05, 0.02, 6)
        s.soft(x0 + 0.1, x0 + 0.5, 0.37, 0.48, z0 + 0.1, z1 - 0.1, "sheet", 0.04, 0.02, 6); s.soft(x0 + 0.1, x0 + 0.5, 1.37, 1.48, z0 + 0.1, z1 - 0.1, "sheet", 0.04, 0.02, 6)
    for i in range(4): z0 = 9.4 + i * 2.4; [s.box(24.82, M - 4, 0, 2.1, z0 + 0.02, z0 + 2.38, "paint_slate", 0.008, wear=0.6)]; s.box(24.78, 24.82, 1.0, 1.2, z0 + 2.1, z0 + 2.15, "steel", 0.002)
    for x in (19.0, 23.0): fitting(s, x - 1, x + 1, 14.2, 2.78)
    return s
def sick():
    s = new("op_sick", 104); shell(s, R + 8.4, M - 6, -17, -9.4, 2.8, dict(b=[(19.2, 20.6, 0, 2.2)]), "paint_cool", "paint_white", "floor_grey", 1.0, "paint_cream")
    for z in (-11.8, -15.0):
        s.box(21.6, 23.8, 0.5, 0.58, z - 0.5, z + 0.5, "steel", 0.006); s.soft(21.65, 23.75, 0.58, 0.72, z - 0.46, z + 0.46, "mattress", 0.04, 0.02, 6); s.soft(21.7, 22.2, 0.7, 0.8, z - 0.35, z + 0.35, "sheet", 0.04, 0.02, 6)
        for x in (21.7, 23.7):
            for q in (-0.42, 0.42): s.cyl((x, 0.08, z + q), (x, 0.5, z + q), 0.02, "steel", 8); s.lathe((x, 0.0, z + q), (0, 1, 0), [(0, 0.04), (0.08, 0.04)], "rubber", 10)
        s.box(23.62, 23.78, 0.58, 1.0, z - 0.5, z + 0.5, "steel", 0.006)
    s.box(M - 6.6, M - 6, 0, 2, -17, -12.6, "paint_white", 0.008, wear=0.3); [s.box(M - 6.62, M - 6.6, 0.1 + j * 0.47, 0.53 + j * 0.47, -16.9, -12.7, "glass_frost", 0) for j in range(4)]
    # the medical station: a frame over a couch, a screen and the drawers of what it can do
    s.box(17.2, 18.6, 0, 0.9, -16.8, -15.2, "paint_white", 0.02); s.box(17.15, 18.65, 0.9, 0.95, -16.85, -15.15, "steel", 0.004); s.box(17.2, 17.4, 0.95, 1.3, -16.6, -15.4, "plastic", 0.01); s.box(17.4, 17.402, 1.0, 1.26, -16.5, -15.5, "pad_screen", 0)
    for i in range(3): s.box(18.6, 18.62, 0.1 + i * 0.25, 0.32 + i * 0.25, -16.6, -15.4, "glass_frost", 0)
    for x in (19.5, 22.5): fitting(s, x - 0.9, x + 0.9, -13.2, 2.78)
    return s

# ---------------------------------------------------------------- outside
OUT = {"l": "r", "r": "l", "f": "b", "b": "f"}   # a wall seen from outside
def berm(s, side, at, a, b, h, out):
    """Regolith pushed up against a wall: a bank sloping away from it, rough on top."""
    u0, u1 = on(s, OUT[side], at, a, b); s.bar([(0, h), (0.5, h - 0.15), (out, -0.3), (out, -0.8), (0, -0.8)], u0, u1, "rock", 0.05, wear=0.9); off(s)
def walls_out(s, x0, x1, z0, z1, y1, mat="corr_cool", bay=4.0, holes=None, sides="lrfb"):
    for side, at, a, b in (("l", x0, z0, z1), ("r", x1, z0, z1), ("f", z0, x0, x1), ("b", z1, x0, x1)):
        if side not in sides: continue
        u0, u1 = on(s, OUT[side], at, a, b)
        clad(s, u0, u1, -0.5, y1, mat, bay, y1 + 0.5, hol(OUT[side], *(holes or {}).get(side, [])), 0.02, 0.06, 0.01, wear=0.8)
        n = max(1, round((u1 - u0) / bay)); [s.box(u0 + (u1 - u0) * i / n - 0.15, u0 + (u1 - u0) * i / n + 0.15, -0.5, y1, 0.06, 0.32, "hull_steel", 0.02, wear=0.5) for i in range(n + 1)]
        s.box(u0, u1, y1 - 0.4, y1, 0.06, 0.4, "hull_steel", 0.02); off(s)
def outer():
    s = new("op_out", 109, 12.0, 5.0); pads = [(-21.0, 5.0, z - 15, z + 17) for z in (-16.8, 16.8)]
    # the hangar over both bays: portal frames under a flat roof, the pads let into it
    walls_out(s, -21.4, R + 0.2, -Z - 0.6, Z + 0.6, 14.9, "corr_cool", 4.25)
    roof = [(-21.4, R + 0.2, -Z - 0.6, Z + 0.6)]; [s.box(a, b, 14.5, 14.9, c, d, "hull_steel", 0.02) for a, b, c, d in cut(roof, pads)]
    for a, b, c, d in pads:
        s.box(a, b, 14.5, 14.98, c, d, "pad_deck", 0.01); ring_(s, a, b, c, d, 1.2, 14.9, 15.1, "hull_slate", 0.04); ring_(s, a + 1.2, b - 1.2, c + 1.2, d - 1.2, 0.5, 14.98, 15.02, "hazard_big", 0.01)
        for x, z in ((a + 0.6, c + 0.6), (b - 0.6, c + 0.6), (a + 0.6, d - 0.6), (b - 0.6, d - 0.6)): s.box(x - 0.2, x + 0.2, 15, 18.6, z - 0.2, z + 0.2, "hull_steel", 0.02); s.box(x - 0.45, x + 0.45, 18.6, 19.0, z - 0.4, z + 0.4, "hull_trim", 0.04); s.box(x - 0.36, x + 0.36, 18.56, 18.61, z - 0.3, z + 0.3, "glow_panel", 0)
    for z in (-Z - 0.6, -0.15, Z + 0.45): s.box(-21.4, R + 0.2, 14.9, 15.3, z, z + 0.15, "hull_trim", 0.01)
    # the ready room and the hab: low, half buried, the bank of regolith over their shoulders
    walls_out(s, R, R + 8.8, -Z - 0.6, Z + 0.6, 4.8, "corr_cool", 3.5, dict(f=[(OX - 1.8, OX + 1.8, -0.5, 2.8)])); s.box(R, R + 8.8, 4.6, 4.8, -Z - 0.6, Z + 0.6, "hull_steel", 0.02)
    walls_out(s, R + 8.4, M + 0.6, -17.6, 19.6, 4.2, "corr_cool", 3.0); s.box(R + 8.4, M + 0.6, 4.0, 4.2, -17.6, 19.6, "hull_steel", 0.02)
    for side, at, a, b, h in (("l", R, -Z - 0.6, -18.8 - 0.4, 3.0), ("r", M + 0.6, -17.6, -6.8, 3.2), ("r", M + 0.6, 6.8, 19.6, 3.2), ("f", -17.6, R + 8.8, M + 0.6, 3.2), ("b", 19.6, R + 8.8, M + 0.6, 3.2), ("f", -Z - 0.6, R, OX - 1.8, 3.6), ("f", -Z - 0.6, OX + 1.8, R + 8.8, 3.6), ("b", Z + 0.6, R, R + 8.8, 3.6)):
        berm(s, side, at, a, b, h, 4.5)
    # the airlock's porch out of the bank: corrugated sides, a lamp over the door, a concrete apron to stamp the dust off on
    z0 = L0 - 0.2; walls_out(s, OX - 1.8, OX + 1.8, z0, -Z - 0.6, 2.8, "corr_cool", 1.8, dict(f=[(OX - 0.8, OX + 0.8, 0, 2.2)]), "lrf"); s.box(OX - 1.9, OX + 1.9, 2.8, 3.0, z0 - 0.1, -Z - 0.6, "hull_steel", 0.02)
    for x0, x1, y0, y1 in ((OX - 0.95, OX - 0.8, 0, 2.35), (OX + 0.8, OX + 0.95, 0, 2.35), (OX - 0.95, OX + 0.95, 2.2, 2.35)): s.box(x0, x1, y0, y1, z0 - 0.08, z0 + 0.02, "paint_signal", 0.006)
    s.box(OX - 0.2, OX + 0.2, 2.45, 2.6, z0 - 0.2, z0 - 0.02, "glow_lamp_cold", 0.01); s.box(OX - 1.2, OX + 1.2, -0.6, 0.0, z0 - 1.4, z0, "concrete_cool", 0.02); ring_(s, OX - 1.2, OX + 1.2, z0 - 1.4, z0, 0.12, 0, 0.012, "hazard", 0.002)
    for side, at in (("l", OX - 1.8), ("r", OX + 1.8)): berm(s, side, at, z0, -Z - 0.6, 2.0, 2.6)
    # where the window looks out: a cut in the bank, sandbagged
    s.box(M + 0.6, M + 1.2, -0.5, 0.9, -6.8, 6.8, "sacking", 0.08)
    # tanks on their skirts, piped to the hab
    for z in TANKS:
        c = (M + 6, 0, z); s.lathe(c, (0, 1, 0), [(0, 2.6), (0.6, 2.6), (0.6, 2.9), (5.2, 2.9), (5.7, 2.3), (6.0, 0.5), (6.02, 0)], "iron_white", 28, wear=0.7)
        for k in range(6): t = k * math.tau / 6; s.box(c[0] + 2.3 * math.cos(t) - 0.15, c[0] + 2.3 * math.cos(t) + 0.15, 0, 0.9, z + 2.3 * math.sin(t) - 0.15, z + 2.3 * math.sin(t) + 0.15, "hull_steel", 0.02)
        s.tube([(c[0] - 2.9, 1.2, z), (M + 1.6, 1.2, z), (M + 1.6, 1.2, z * 0.5), (M + 0.6, 1.2, z * 0.5)], 0.12, "pipe_grey", 10, 0.3)
    # radiators on the hab roof, edge on to the sun
    for z in (-12.0, -4.0, 4.0, 12.0): s.box(R + 11, M - 2, 4.2, 4.5, z - 0.2, z + 0.2, "hull_steel", 0.02); s.box(R + 11.2, M - 2.2, 4.5, 6.8, z - 0.04, z + 0.04, "foil", 0.004); [s.box(R + 11.2 + i * 2.5, R + 11.3 + i * 2.5, 4.5, 6.8, z - 0.08, z + 0.08, "hull_steel", 0.004) for i in range(5)]
    # the mast: a lattice of three legs, the dish and the whip on top
    c = (R + 18.5, 4.2, 22.5); L = MAST - 4.2
    for k in range(3): t = k * math.tau / 3; s.cyl((c[0] + 0.7 * math.cos(t), 4.2, c[2] + 0.7 * math.sin(t)), (c[0] + 0.3 * math.cos(t), MAST, c[2] + 0.3 * math.sin(t)), 0.06, "paint_signal", 8)
    for i in range(int(L / 1.6)):
        y0, y1 = 4.2 + i * 1.6, 4.2 + (i + 1) * 1.6; r0, r1 = 0.7 - 0.4 * (y0 - 4.2) / L, 0.7 - 0.4 * (y1 - 4.2) / L
        for k in range(3): t, u = k * math.tau / 3, (k + 1) * math.tau / 3; s.cyl((c[0] + r0 * math.cos(t), y0, c[2] + r0 * math.sin(t)), (c[0] + r1 * math.cos(u), y1, c[2] + r1 * math.sin(u)), 0.02, "paint_signal", 5)
    s.lathe((c[0] - 0.4, MAST - 6, c[2]), (-1, 0.25, 0), [(0, 0.1), (0.25, 1.2), (0.32, 1.25)], "iron_white", 28); s.cyl((c[0], MAST, c[2]), (c[0], MAST + 4, c[2]), 0.03, "steel", 6); s.box(c[0] - 0.2, c[0] + 0.2, MAST, MAST + 0.3, c[2] - 0.2, c[2] + 0.2, "glow_red", 0.02)
    # solar: two rows of panels on posts south of the hab
    for row in (0, 1):
        xc = R + 12 + row * 7
        for i in range(4):
            zc = -20 - i * 3.8
            s.at = Matrix.Translation((xc, 1.6, zc)) @ Matrix.Rotation(0.5, 4, 'Z'); s.box(-1.6, 1.6, -0.03, 0.03, -1.7, 1.7, "hull_steel", 0.01); s.box(-1.55, 1.55, 0.03, 0.05, -1.65, 1.65, "glass_dark", 0); off(s)
            s.cyl((xc, 0, zc), (xc, 1.6, zc), 0.08, "hull_steel", 8)
    return s

def charger():
    """A charging point for rovers on the outside wall: a steel cabinet on standoffs, a status lamp and a meter, a heavy lead coiled on a hook below with its plug hung beside. Its back is on z = 0, its front faces +z."""
    s = new("op_charger", 113, 1.0, 0.4)
    s.box(-0.32, 0.32, 0.55, 1.55, 0.04, 0.24, "paint_signal", 0.02); s.box(-0.3, 0.3, 0.57, 1.53, 0.24, 0.255, "paint_dark", 0.01); s.box(-0.36, 0.36, 1.55, 1.6, 0.0, 0.3, "hull_steel", 0.01)
    for x in (-0.25, 0.25):
        for y in (0.7, 1.4): s.box(x - 0.03, x + 0.03, y - 0.03, y + 0.03, 0, 0.04, "steel", 0.004)
    s.box(-0.2, 0.2, 1.18, 1.42, 0.255, 0.262, "glass_dark", 0.004); s.box(-0.17, 0.05, 1.26, 1.34, 0.262, 0.264, "glow_green", 0); s.lathe((0.13, 1.3, 0.255), (0, 0, 1), [(0, 0.035), (0.015, 0.035), (0.02, 0.025)], "glow_green", 16)
    s.box(-0.22, 0.22, 0.98, 1.06, 0.255, 0.26, "hazard", 0.002); s.box(-0.18, 0.18, 0.66, 0.9, 0.255, 0.259, "label", 0.002)
    s.lathe((0, 0.62, 0.14), (0, -1, 0), [(0, 0.05), (0.08, 0.05), (0.1, 0.03), (0.16, 0.03)], "rubber", 14)
    s.box(-0.04, 0.04, 0.3, 0.38, 0.0, 0.2, "steel", 0.006); s.lathe((0, 0.3, 0.2), (0, 0, 1), [(-0.03, 0.04), (0.03, 0.04)], "steel", 12)
    for k in range(5): r = 0.13 + k * 0.012; s.lathe((0, 0.18, 0.2), (0, 0, 1), [(-0.02 + k * 0.012, r + 0.012), (k * 0.012 - 0.008, r + 0.012)], "cable_blue", 24)
    s.tube([(0, 0.46, 0.14), (0.02, 0.4, 0.18), (0.1, 0.3, 0.22)], 0.014, "cable_blue", 8); s.tube([(0.2, 0.2, 0.22), (0.26, 0.1, 0.22), (0.3, 0.3, 0.12)], 0.014, "cable_blue", 8)
    s.box(0.26, 0.36, 0.3, 0.48, 0.05, 0.13, "paint_dark", 0.015); s.lathe((0.31, 0.3, 0.09), (0, -1, 0), [(0, 0.03), (0.04, 0.03)], "copper", 10)
    return s

ALL = {"op_charger": charger, "op_lock": lock, "op_ready": ready, "op_mess": mess, "op_bunk": bunk, "op_sick": sick, "op_out": outer, "op_bay": lambda: B.bay("op_bay", 105, PAL), "op_shutter": lambda: B.shutter("op_shutter", "paint_signal"),
       "op_leaf": lambda: leaf("op_leaf", 1.6, 2.6, "paint_slate", "glass_frost", "dplate"), "op_leaf_s": lambda: leaf("op_leaf_s", 0.7, 2.2, "paint_slate", "glass_frost", "dplate"),
       "op_leaf_l": lambda: leaf("op_leaf_l", 0.8, 2.2, "paint_signal", "dplate", "dplate")}
ROOMS = ["op_ready", "op_mess", "op_bunk", "op_sick", "op_lock"]
