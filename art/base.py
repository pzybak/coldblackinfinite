"""The modules of a player's base (sim/Bases.cs, ModuleDef), and the kit crates they come in. Each stands on its own foot at the origin, X across its front, Y up, its front facing +Z, at the sizes the sim gives:
core 1.4 x 3.0 x 1.4, battery bank 2.2 x 1.3 x 1.1, solar array 3.6 x 2.4 x 2.0, cell charger 1.2 x 1.4 x 0.9. The parts the sim lets people use (ModuleDef.Parts) are modelled where it puts them.
Far century, field kit: white and pale grey composite with dark trim and a band of the module's colour, stencils, rubber feet, lit lines where something works."""
import math
from kit import *

def new(name, seed): s = Set(name, seed); s.limit, s.reach = 5.0, 3.0; return s

def feet(s, w, d, h=0.12):
    """Four levelling feet on screw jacks at the corners of a foot w x d, and the skid frame between them."""
    for x in (-w / 2 + 0.12, w / 2 - 0.12):
        for z in (-d / 2 + 0.12, d / 2 - 0.12): s.cyl((x, 0, z), (x, h, z), 0.07, "rubber", 12); s.cyl((x, h, z), (x, h + 0.1, z), 0.025, "steel", 8)
    for z in (-d / 2 + 0.08, d / 2 - 0.08): s.box(-w / 2 + 0.05, w / 2 - 0.05, h + 0.06, h + 0.14, z - 0.04, z + 0.04, "steel_dark", 0.01)
def handle(s, x, y, z, w=0.3):
    """The pack-up point: a recessed T handle with a yellow ring and a lit dot over it."""
    s.box(x - w / 2, x + w / 2, y - 0.14, y + 0.14, z - 0.06, z - 0.01, "paint_dark", 0.01); s.box(x - w / 2 + 0.03, x + w / 2 - 0.03, y - 0.11, y + 0.11, z - 0.012, z - 0.004, "hazard", 0)
    s.cyl((x, y - 0.02, z - 0.02), (x, y - 0.02, z + 0.05), 0.018, "steel", 8); s.box(x - 0.09, x + 0.09, y - 0.035, y - 0.005, z + 0.03, z + 0.06, "steel", 0.006); s.box(x - 0.015, x + 0.015, y + 0.08, y + 0.11, z - 0.004, z, "glow_amber", 0)
def band(s, x0, x1, y0, y1, z, mat):
    """A painted band in the module's colour across its front."""
    s.box(x0, x1, y0, y1, z - 0.02, z + 0.008, mat, 0)   # standing clear of the shell's front panel, whose face is 12 mm out
def shell(s, x0, x1, y0, y1, z0, z1, mat="paint_white", r=0.06):
    """A cabinet of moulded composite: soft edges, a dark seam round its front panel, vent slots down each side."""
    s.box(x0, x1, y0, y1, z0, z1, mat, r); s.box(x0 + 0.06, x1 - 0.06, y0 + 0.06, y1 - 0.06, z1 - 0.002, z1 + 0.004, "paint_grey", 0.01)
    s.box(x0 + 0.09, x1 - 0.09, y0 + 0.09, y1 - 0.09, z1 + 0.004, z1 + 0.012, mat, 0.01)
    for x in (x0, x1):
        for i in range(5): y = y0 + 0.2 + i * (y1 - y0 - 0.4) / 5; s.box(x - 0.004, x + 0.004, y, y + 0.04, z0 + 0.15, z1 - 0.15, "paint_dark", 0)

def core():
    """A base core: a squat cabinet with the console in its face and a small battery inside, a slim mast rising from its back to a beacon, the base's name lit along a blade at the top, an antenna dish, a power socket on each side."""
    s = new("bm_core", 801); feet(s, 1.3, 1.3); shell(s, -0.65, 0.65, 0.22, 1.95, -0.6, 0.6)
    s.box(-0.45, 0.45, 1.1, 1.8, 0.6, 0.72, "paint_grey", 0.03); s.box(-0.4, 0.4, 1.15, 1.75, 0.71, 0.725, "glass_dark", 0.004); s.node("screen", (0, 1.45, 0.73)); s.node("body")   # the console
    s.box(-0.5, 0.5, 1.05, 1.08, 0.6, 0.74, "steel_dark", 0.006); band(s, -0.62, 0.62, 0.95, 1.0, 0.61, "paint_signal")
    handle(s, 0.45, 0.35, 0.74, 0.28)
    for x in (-0.66, 0.66): s.cyl((x, 0.7, 0), (x * 1.12, 0.7, 0), 0.07, "steel_dark", 12); s.cyl((x * 1.12, 0.7, 0), (x * 1.14, 0.7, 0), 0.05, "glow_cyan", 12)   # sockets for the links
    s.lathe((0, 1.95, -0.25), (0, 1, 0), [(0, 0.12), (0.1, 0.1), (1.0, 0.045), (1.05, 0.04)], "steel_dark", 12)
    s.box(-0.03, 0.03, 2.4, 2.95, -0.32, -0.18, "steel_dark", 0.005); s.box(-0.02, 0.02, 2.45, 2.9, -0.18, -0.15, "glow_cyan", 0)   # the name blade
    s.lathe((0, 3.0, -0.25), (0, 1, 0), [(0, 0.06), (0.04, 0.06), (0.1, 0)], "glow_red", 10)   # the beacon
    s.lathe((0.32, 2.3, -0.25), (1, 0.6, 0), [(0, 0.0), (0.06, 0.16), (0.1, 0.2)], "paint_white", 16); s.cyl((0.05, 2.15, -0.25), (0.3, 2.28, -0.25), 0.015, "steel", 6)
    s.box(-0.62, 0.62, 0.22, 0.3, -0.58, 0.58, "steel_dark", 0.01); return s

def battery():
    """A battery bank: a long low cabinet of cell drawers, a fill gauge in light along its front, the charging port for industrial cells at the right, the pack-up handle at the left, heat fins on its back."""
    s = new("bm_battery", 802); feet(s, 2.1, 1.0); shell(s, -1.1, 1.1, 0.22, 1.3, -0.55, 0.53)
    for i in range(4): x = -0.95 + i * 0.42; s.box(x, x + 0.36, 0.32, 0.72, 0.53, 0.56, "paint_grey", 0.01); s.box(x + 0.12, x + 0.24, 0.62, 0.66, 0.56, 0.58, "steel", 0.004)   # drawers
    s.box(-0.95, 0.75, 0.88, 1.02, 0.53, 0.56, "paint_dark", 0.01); s.node("gauge", (-0.93, 0.95, 0.565)); s.box(-0.93, 0.71, 0.91, 0.99, 0.565, 0.577, "glow_green", 0); s.node("body")
    band(s, -1.08, 1.08, 1.12, 1.18, 0.54, "paint_orange")
    s.box(0.55, 0.85, 0.7, 1.0, 0.53, 0.6, "paint_dark", 0.02); s.cyl((0.7, 0.85, 0.58), (0.7, 0.85, 0.62), 0.09, "steel_dark", 16); s.cyl((0.7, 0.85, 0.615), (0.7, 0.85, 0.62), 0.06, "glow_amber", 16)   # the port
    handle(s, -0.75, 0.35, 0.57)
    for i in range(9): x = -0.9 + i * 0.225; s.box(x, x + 0.02, 0.35, 1.15, -0.62, -0.55, "steel_dark", 0.003)   # fins
    return s

def solar():
    """A solar array: a ground frame with ballast, a post and a yoke carrying two wings of cells that the base turns to follow the sun (the "wing" node turns about X), the control box with the pack-up handle at its foot."""
    s = new("bm_solar", 803); feet(s, 3.4, 1.8, 0.08)
    for z in (-0.85, 0.85): s.box(-1.7, 1.7, 0.08, 0.2, z - 0.06, z + 0.06, "steel_dark", 0.01)
    for x in (-1.6, 1.6): s.box(x - 0.06, x + 0.06, 0.08, 0.2, -0.85, 0.85, "steel_dark", 0.01)
    s.box(-0.3, 0.3, 0.2, 0.42, -0.3, 0.3, "concrete_pale", 0.03); s.cyl((0, 0.42, 0), (0, 1.5, 0), 0.08, "steel_dark", 14); s.box(-0.45, 0.45, 1.45, 1.55, -0.08, 0.08, "steel_dark", 0.01)
    s.box(-0.25, 0.25, 0.35, 0.75, 0.32, 0.6, "paint_white", 0.03); band(s, -0.24, 0.24, 0.66, 0.7, 0.6, "paint_ochre"); s.box(-0.1, 0.1, 0.6, 0.62, 0.59, 0.61, "glow_green", 0); handle(s, 0, 0.5, 0.61, 0.2)
    s.node("wing", (0, 1.6, 0))
    for side in (-1, 1):
        x0, x1 = (0.08, 1.75) if side > 0 else (-1.75, -0.08)
        s.box(x0, x1, 1.56, 1.6, -0.9, 0.9, "paint_white", 0.008); s.box(x0 + 0.03, x1 - 0.03, 1.6, 1.612, -0.87, 0.87, "solar_cell", 0)
        for i in range(1, 6): x = x0 + (x1 - x0) * i / 6; s.box(x - 0.006, x + 0.006, 1.612, 1.616, -0.87, 0.87, "steel", 0)
        for z in (-0.3, 0.3): s.box(x0 + 0.03, x1 - 0.03, 1.612, 1.616, z - 0.006, z + 0.006, "steel", 0)
    s.cyl((-0.1, 1.57, 0), (0.1, 1.57, 0), 0.06, "steel_dark", 12); s.node("body"); return s

def charger():
    """A cell charger: an upright cabinet with a rack of four bays at chest height, each with its own lamp, and the cells standing in them (nodes cell0 to cell3), the pack-up handle low on its face."""
    s = new("bm_charger", 804); feet(s, 1.1, 0.8); shell(s, -0.58, 0.58, 0.22, 1.4, -0.42, 0.42)
    s.box(-0.45, 0.45, 0.82, 1.18, 0.38, 0.47, "paint_dark", 0.02)
    for i in range(4):
        x = -0.33 + i * 0.22; s.box(x - 0.08, x + 0.08, 0.85, 1.12, 0.4, 0.46, "steel_dark", 0.01); s.box(x - 0.05, x + 0.05, 1.13, 1.15, 0.46, 0.47, "glow_cyan", 0)
        s.node(f"cell{i}", (x, 0.88, 0.43)); s.cyl((x, 0.88, 0.43), (x, 1.08, 0.43), 0.055, "paint_orange", 14); s.cyl((x, 1.08, 0.43), (x, 1.11, 0.43), 0.03, "steel", 10); s.node("body")
    band(s, -0.56, 0.56, 1.25, 1.3, 0.43, "paint_teal"); handle(s, 0, 0.3, 0.47, 0.26); return s

def hab():
    """A hab: one room behind an airlock on its front (sim/BaseHab.cs gives the sizes: the room x ±2.88, z -2.33 to 0.83, the lock x ±0.83, z 0.95 to 2.33, the deck at 0.2, doors 1 m by 2.1 m).
    Outside white composite panels on ribs, a window in each side, a lamp over the outer door; inside pale panelling, a lit strip down the ceiling, a bunk, a table and two stools, a locker. Each door is two halves that slide apart (nodes door_in_l, door_in_r, door_out_l, door_out_r)."""
    s = new("bm_hab", 805); s.limit, s.reach = 8.0, 4.0; D = 0.2
    s.box(-3.0, 3.0, 0, D, -2.45, 0.95, "steel_dark", 0.01); s.box(-0.95, 0.95, 0, D, 0.95, 2.45, "steel_dark", 0.01); s.box(-2.86, 2.86, D - 0.004, D, -2.31, 0.81, "rubber_floor", 0); s.box(-0.81, 0.81, D - 0.004, D, 0.97, 2.31, "rubber_floor", 0)
    def wall(x0, x1, y0, y1, z0, z1, inner_face, win=None):
        """A wall slab: composite outside, panelling on the face given ('x-', 'x+', 'z-', 'z+' is the inside), with a window cut where asked (z0, z1, y0, y1 of the glass along a side wall)."""
        if win:
            wz0, wz1, wy0, wy1 = win
            for (a0, a1, b0, b1) in ((z0, wz0, y0, y1), (wz1, z1, y0, y1), (wz0, wz1, y0, wy0), (wz0, wz1, wy1, y1)): s.box(x0, x1, b0, b1, a0, a1, "paint_white", 0.01)
            s.box(x0 + 0.04, x1 - 0.04, wy0, wy1, wz0, wz1, "glass_dark", 0); s.box(x0 - 0.01, x1 + 0.01, wy0 - 0.05, wy0, wz0 - 0.05, wz1 + 0.05, "steel_dark", 0.005)
        else: s.box(x0, x1, y0, y1, z0, z1, "paint_white", 0.01)
    wall(-3.0, -2.88, 0, 2.85, -2.45, 0.95, "x+", (-1.6, -0.2, 1.05, 1.85)); wall(2.88, 3.0, 0, 2.85, -2.45, 0.95, "x-", (-1.6, -0.2, 1.05, 1.85)); wall(-3.0, 3.0, 0, 2.85, -2.45, -2.33, "z+")
    s.box(-3.05, 3.05, 2.73, 2.9, -2.5, 1.0, "paint_white", 0.03)   # the roof
    for x0, x1 in ((-3.0, -0.5), (0.5, 3.0)): s.box(x0, x1, 0, 2.85, 0.83, 0.95, "paint_white", 0.01)
    s.box(-0.5, 0.5, 2.3, 2.85, 0.83, 0.95, "paint_white", 0.01)
    for x in (-0.95, 0.83): s.box(x, x + 0.12, 0, 2.62, 0.95, 2.45, "paint_white", 0.01)
    s.box(-1.0, 1.0, 2.5, 2.68, 0.9, 2.5, "paint_white", 0.03)
    for x0, x1 in ((-0.95, -0.5), (0.5, 0.95)): s.box(x0, x1, 0, 2.62, 2.33, 2.45, "paint_white", 0.01)
    s.box(-0.5, 0.5, 2.3, 2.62, 2.33, 2.45, "paint_white", 0.01)
    for z in (-2.42, -1.3, -0.1, 0.92):   # ribs round the outside: up each side and over the roof
        for x0, x1 in ((-3.05, -3.0), (3.0, 3.05)): s.box(x0, x1, 0.15, 2.9, z - 0.04, z + 0.04, "paint_grey", 0.01)
        s.box(-3.05, 3.05, 2.9, 2.95, z - 0.04, z + 0.04, "paint_grey", 0.01)
    for x0, x1 in ((-3.02, -3.0), (3.0, 3.02)): s.box(x0, x1, 0.9, 0.96, -2.45, 0.95, "paint_signal", 0)   # the base's band, down each side
    s.box(-3.0, 3.0, 0.9, 0.96, -2.47, -2.45, "paint_signal", 0)
    for z in (0.94, 2.44): s.box(-0.6, 0.6, 2.3, 2.38, z, z + 0.04, "steel_dark", 0.005); s.box(-0.6, -0.52, D, 2.38, z, z + 0.04, "steel_dark", 0.005); s.box(0.52, 0.6, D, 2.38, z, z + 0.04, "steel_dark", 0.005)   # door frames
    s.box(-0.4, 0.4, 2.42, 2.48, 2.45, 2.52, "glow_amber", 0)   # the lamp over the outer door
    s.box(0.61, 0.83, 1.2, 1.5, 2.45, 2.5, "paint_dark", 0.01); s.box(0.65, 0.79, 1.27, 1.45, 2.5, 2.505, "glow_panel", 0)   # the panel outside
    s.box(0.79, 0.83, 1.2, 1.5, 1.52, 1.78, "paint_dark", 0.01); s.box(0.785, 0.79, 1.27, 1.45, 1.56, 1.74, "glow_panel", 0)   # in the lock
    s.box(0.61, 0.83, 1.2, 1.5, 0.78, 0.83, "paint_dark", 0.01); s.box(0.65, 0.79, 1.27, 1.45, 0.775, 0.78, "glow_panel", 0)   # in the room by the inner door
    handle(s, 2.0, 0.6, 0.98, 0.28)
    s.box(-2.86, 2.86, 0.21, 2.71, -2.33, -2.31, "paint_ivory", 0); [s.box(x - 0.02, x + 0.02, 0.21, 2.71, -2.33, 0.81, "paint_ivory", 0) for x in (-2.86, 2.86)]   # panelling
    s.box(-2.0, 2.0, 2.68, 2.71, -1.4, -1.2, "glow_lamp", 0); s.box(-0.5, 0.5, 2.46, 2.49, 1.5, 1.8, "glow_lamp", 0)   # ceiling light strips
    s.box(-2.82, -0.9, D, 0.45, -2.3, -1.4, "steel_dark", 0.02); s.soft(-2.8, -0.92, 0.45, 0.62, -2.28, -1.42, "paint_navy", 0.04, 0.01, 6); s.soft(-2.75, -2.35, 0.6, 0.72, -2.2, -1.5, "paint_white", 0.04, 0.01, 6)   # the bunk, its pillow
    s.box(1.0, 2.4, 0.95, 1.0, -2.1, -1.0, "walnut", 0.01); s.cyl((1.7, D, -1.55), (1.7, 0.95, -1.55), 0.05, "steel", 10)   # the table
    for x in (1.3, 2.1): s.cyl((x, D, -0.6), (x, 0.62, -0.6), 0.03, "steel", 8); s.cyl((x, 0.62, -0.6), (x, 0.66, -0.6), 0.18, "paint_dark", 16)   # stools
    s.box(2.3, 2.85, D, 2.2, -0.1, 0.75, "paint_grey", 0.02); s.box(2.29, 2.3, 0.4, 2.0, 0.0, 0.33, "steel_dark", 0); s.box(2.29, 2.3, 0.4, 2.0, 0.37, 0.7, "steel_dark", 0)   # the locker
    for side, d in (("in", 0.89), ("out", 2.39)):
        for half, (x0, x1) in (("l", (-0.5, 0.0)), ("r", (0.0, 0.5))):
            s.node(f"door_{side}_{half}", (x0 if half == "l" else x1, D, d)); s.box(x0, x1, D, 2.3, d - 0.035, d + 0.035, "paint_grey", 0.008); s.box(x0 + 0.08, x1 - 0.08, 1.4, 1.9, d - 0.04, d + 0.04, "glass_dark", 0.004); s.box(x0 + 0.02, x1 - 0.02, 1.0, 1.06, d - 0.04, d + 0.04, "hazard", 0)
    s.node("body"); return s
def tanks():
    """Air tanks: two tall white bottles in a dark frame on a skid, a manifold between them, the filling valve with its gauge at the front right, the pack-up handle at the front left."""
    s = new("bm_tanks", 806); feet(s, 1.5, 1.1)
    for x in (-0.4, 0.4): s.lathe((x, 0.25, -0.05), (0, 1, 0), [(0, 0), (0, 0.32), (0.08, 0.4), (1.5, 0.4), (1.7, 0.3), (1.78, 0.12), (1.82, 0)], "paint_white", 32); s.lathe((x, 1.0, -0.05), (0, 1, 0), [(0, 0.405), (0.1, 0.405)], "paint_sea", 32)
    for y in (0.3, 1.9): s.box(-0.85, 0.85, y, y + 0.08, -0.55, 0.5, "steel_dark", 0.01)
    for x in (-0.82, 0.82):
        for z in (-0.52, 0.47): s.box(x - 0.03, x + 0.03, 0.3, 1.98, z - 0.03, z + 0.03, "steel_dark", 0.005)
    s.cyl((-0.4, 2.02, -0.05), (0.4, 2.02, -0.05), 0.04, "steel", 10); s.cyl((0, 2.02, -0.05), (0, 2.02, 0.4), 0.035, "steel", 10); s.cyl((0, 2.02, 0.4), (0.45, 1.1, 0.55), 0.03, "steel", 8)
    s.box(0.3, 0.6, 0.85, 1.15, 0.5, 0.6, "paint_dark", 0.02); s.lathe((0.45, 1.0, 0.6), (0, 0, 1), [(0, 0.08), (0.03, 0.08), (0.03, 0)], "brass", 16); s.box(0.38, 0.52, 1.17, 1.24, 0.55, 0.6, "glow_green", 0)
    handle(s, -0.45, 0.4, 0.62, 0.26); s.node("body"); return s

def icedrill():
    """An ice drill: a three-legged mast over a hole, a motor head on a carriage that walks down it (node auger, which turns: the auger's flights below it), the hopper at the front with a window on what is in it (node fill, scaled up as it fills), the pack-up handle beside the hopper."""
    s = new("bm_icedrill", 807); s.limit = 6.0
    for a in (90, 210, 330):
        r = math.radians(a); fx, fz = 0.72 * math.cos(r), -0.72 * math.sin(r) * 0.9 - 0.05; s.cyl((fx, 0.02, fz), (0.0, 3.05, -0.05), 0.045, "paint_white", 10); s.cyl((fx, 0, fz), (fx, 0.08, fz), 0.12, "rubber", 14)
    s.lathe((0, 3.0, -0.05), (0, 1, 0), [(0, 0.12), (0.18, 0.12), (0.2, 0.06)], "steel_dark", 16)
    for x in (-0.1, 0.1): s.cyl((x, 0.4, -0.05), (x, 3.0, -0.05), 0.022, "steel", 8)   # the rails the carriage runs on
    s.box(-0.22, 0.22, 2.1, 2.55, -0.27, 0.17, "paint_white", 0.04); s.box(-0.23, 0.23, 2.3, 2.36, -0.28, 0.18, "paint_sea", 0); s.lathe((0, 2.55, -0.05), (0, 1, 0), [(0, 0.12), (0.12, 0.1), (0.16, 0.0)], "steel_dark", 14)
    s.node("auger", (0, 1.2, -0.05)); s.cyl((0, -0.6, -0.05), (0, 2.1, -0.05), 0.05, "steel", 10)
    for i in range(16):
        y = 0.05 + i * 0.12; a = i * 1.1; s.cyl((0.16 * math.cos(a), y, -0.05 + 0.16 * math.sin(a)), (-0.16 * math.cos(a), y + 0.06, -0.05 - 0.16 * math.sin(a)), 0.02, "steel", 6)
    s.node("body")
    s.lathe((0, 0, -0.05), (0, 1, 0), [(0, 0.3), (0.06, 0.32), (0.08, 0.2)], "concrete", 20)   # the collar round the hole
    s.box(-0.4, 0.4, 0.68, 1.3, 0.25, 0.8, "paint_white", 0.04); s.box(-0.36, 0.36, 0.78, 1.22, 0.79, 0.81, "paint_grey", 0.01); s.box(-0.3, 0.3, 0.83, 1.17, 0.805, 0.815, "glass_dark", 0)
    s.node("fill", (0, 0.83, 0.8)); s.box(-0.28, 0.28, 0.83, 1.15, 0.8, 0.805, "ice", 0); s.node("body")
    s.cyl((0, 1.3, 0.5), (0, 1.9, 0.0), 0.08, "paint_grey", 12)   # the chute from the head to the hopper
    for x in (-0.36, 0.36): s.box(x - 0.03, x + 0.03, 0, 0.68, 0.3, 0.76, "steel_dark", 0.005)
    band(s, -0.4, 0.4, 1.32, 1.36, 0.8, "paint_sea"); handle(s, 0.55, 0.35, 0.82, 0.24); s.box(0.45, 0.65, 0.18, 0.5, 0.6, 0.76, "paint_white", 0.02); return s
def melter():
    """An ice melter: a squat cabinet with the melting drum on its back, a glowing window on the heater, a tap and a drip tray at the front right, a level gauge (node level), the pack-up handle at the front left."""
    s = new("bm_melter", 808); feet(s, 1.3, 1.1); shell(s, -0.68, 0.68, 0.22, 1.25, -0.2, 0.58)
    s.lathe((0, 0.22, -0.32), (0, 1, 0), [(0, 0.3), (1.15, 0.3), (1.3, 0.2), (1.38, 0.0)], "paint_white", 28); s.lathe((0, 0.8, -0.32), (0, 1, 0), [(0, 0.305), (0.06, 0.305)], "paint_sea", 28)
    s.cyl((0, 1.38, -0.32), (0, 1.6, -0.32), 0.07, "steel_dark", 10); s.cyl((0, 1.55, -0.32), (0, 1.62, 0.1), 0.06, "paint_grey", 10)   # the ice comes in here
    s.box(-0.5, -0.1, 0.75, 1.05, 0.58, 0.6, "paint_dark", 0.01); s.box(-0.46, -0.14, 0.79, 1.01, 0.6, 0.605, "glow_heat", 0)
    s.box(0.18, 0.52, 0.78, 1.15, 0.58, 0.6, "paint_dark", 0.01); s.cyl((0.35, 1.05, 0.6), (0.35, 1.05, 0.72), 0.035, "steel", 10); s.cyl((0.35, 1.05, 0.72), (0.35, 0.96, 0.72), 0.03, "steel", 10); s.box(0.31, 0.39, 1.08, 1.12, 0.6, 0.66, "paint_sea", 0.01)   # the tap
    s.box(0.2, 0.5, 0.78, 0.8, 0.58, 0.76, "steel", 0.01)
    s.box(0.56, 0.62, 0.3, 1.15, 0.58, 0.6, "glass_dark", 0); s.node("level", (0.59, 0.3, 0.6)); s.box(0.57, 0.61, 0.3, 1.15, 0.6, 0.605, "glow_water", 0); s.node("body")
    band(s, -0.66, 0.66, 1.18, 1.22, 0.59, "paint_sea"); handle(s, -0.4, 0.35, 0.62, 0.24); return s
def electrolyser():
    """An electrolyser: a long cabinet holding a stack of cells behind a window (the ribbed plates lit as it works), two gas domes on top piped to the base, the pack-up handle at the front right."""
    s = new("bm_electrolyser", 809); feet(s, 1.7, 1.1); shell(s, -0.88, 0.88, 0.22, 1.35, -0.5, 0.58)
    s.box(-0.7, 0.3, 0.55, 1.15, 0.58, 0.6, "paint_dark", 0.01); s.box(-0.66, 0.26, 0.59, 1.11, 0.6, 0.605, "glass_dark", 0)
    for i in range(14): x = -0.62 + i * 0.065; s.box(x, x + 0.03, 0.62, 1.08, 0.5, 0.59, "steel" if i % 2 else "copper", 0.004)
    s.box(-0.66, 0.26, 0.6, 0.62, 0.5, 0.59, "glow_cyan", 0)
    for x, mat in ((-0.45, "paint_white"), (0.35, "paint_sea")): s.lathe((x, 1.35, -0.05), (0, 1, 0), [(0, 0.24), (0.18, 0.24), (0.3, 0.16), (0.36, 0)], mat, 24); s.cyl((x, 1.6, -0.05), (x, 1.75, -0.05), 0.03, "steel", 8)
    s.cyl((-0.45, 1.75, -0.05), (0.35, 1.75, -0.05), 0.025, "steel", 8); s.cyl((0.35, 1.75, -0.05), (0.8, 1.75, -0.05), 0.025, "steel", 8); s.cyl((0.8, 1.75, -0.05), (0.8, 0.5, -0.45), 0.025, "steel", 8)
    s.box(0.42, 0.78, 0.9, 1.15, 0.58, 0.6, "paint_dark", 0.01); s.box(0.45, 0.75, 0.93, 1.12, 0.6, 0.605, "glow_panel", 0)
    band(s, -0.86, 0.86, 1.28, 1.32, 0.59, "paint_sea"); handle(s, 0.6, 0.35, 0.62, 0.24); return s

def reactor():
    """A reactor: a squat white containment vessel on a skid with a steel dome and a band of dark cooling fins, two radiator wings out to the sides, the fuel port at the front right behind a hatch with a lit ring, the pack-up handle at the front left."""
    s = new("bm_reactor", 810); feet(s, 1.9, 1.9)
    s.lathe((0, 0.22, 0), (0, 1, 0), [(0, 0.72), (1.5, 0.72), (1.75, 0.6), (1.95, 0.38), (2.05, 0.0)], "paint_white", 40); s.lathe((0, 2.0, 0), (0, 1, 0), [(0, 0.2), (0.14, 0.18), (0.2, 0.0)], "steel_dark", 16)
    for y in (0.48, 1.32): s.lathe((0, y, 0), (0, 1, 0), [(0, 0.735), (0.04, 0.735)], "paint_ochre", 40)
    for i in range(18): a = i * math.tau / 18; s.cyl((0.73 * math.cos(a), 0.55, 0.73 * math.sin(a)), (0.73 * math.cos(a), 1.25, 0.73 * math.sin(a)), 0.03, "steel_dark", 6)
    for sx in (-1, 1):
        a0, a1 = sorted((sx * 0.7, sx * 0.98)); s.box(a0, a1, 0.8, 0.9, -0.08, 0.08, "steel_dark", 0.01)
        x0, x1 = (0.95, 1.0) if sx > 0 else (-1.0, -0.95); s.box(x0, x1, 0.4, 2.2, -0.9, 0.9, "paint_grey", 0.01)   # a radiator wing
        for z in (-0.6, -0.2, 0.2, 0.6): s.box(x0 - 0.01, x1 + 0.01, 0.45, 2.15, z - 0.015, z + 0.015, "steel", 0.003)
    s.box(0.35, 0.75, 0.9, 1.3, 0.62, 1.0, "paint_dark", 0.03); s.lathe((0.55, 1.1, 1.0), (0, 0, 1), [(0, 0.13), (0.02, 0.13), (0.02, 0.0)], "steel", 20); s.lathe((0.55, 1.1, 1.0), (0, 0, 1), [(0, 0.15), (0.012, 0.15), (0.012, 0.13), (0, 0.13)], "glow_cold", 20)
    s.box(-0.85, -0.35, 0.2, 0.55, 0.6, 1.0, "paint_white", 0.03); band(s, -0.8, 0.8, 1.55, 1.6, 0.7, "paint_ochre"); handle(s, -0.6, 0.35, 1.02, 0.24); return s
def silo():
    """An ore silo: a tall ribbed bin on four legs with a cone below it, the chute at the front with a sliding gate and a lamp, a hatch and ladder up its back, and the conveyor head on top where the belts come in (node head)."""
    s = new("bm_silo", 811); s.limit = 7.0
    for x in (-0.85, 0.85):
        for z in (-0.85, 0.85): s.box(x - 0.06, x + 0.06, 0, 1.6, z - 0.06, z + 0.06, "steel_dark", 0.01); s.cyl((x, 0, z), (x, 0.06, z), 0.14, "rubber", 12)
    s.lathe((0, 1.0, 0), (0, 1, 0), [(0, 0.2), (0.6, 0.95), (0.62, 1.0), (2.9, 1.0), (3.0, 0.9), (3.1, 0.0)], "paint_white", 40)
    for y in (1.8, 2.4, 3.0): s.lathe((0, y, 0), (0, 1, 0), [(0, 1.005), (0.05, 1.005)], "paint_grey", 40)
    s.lathe((0, 2.0, 0), (0, 1, 0), [(0, 1.008), (0.08, 1.008)], "paint_orange", 40)
    s.box(-0.32, 0.32, 0.72, 1.18, 0.9, 1.15, "paint_dark", 0.02); s.box(-0.26, 0.26, 0.76, 1.12, 1.15, 1.17, "steel", 0.01); s.box(-0.3, 0.3, 1.2, 1.24, 0.95, 1.15, "glow_amber", 0)   # the chute and its gate
    s.cyl((0, 1.0, 0), (0, 0.85, 0.95), 0.18, "steel_dark", 14)
    s.node("head", (0, 3.1, 0)); s.box(-0.35, 0.35, 3.1, 3.5, -0.35, 0.35, "paint_grey", 0.03); s.cyl((-0.35, 3.3, 0), (0.35, 3.3, 0), 0.12, "steel", 14); s.node("body")
    for y in [0.3 + 0.3 * i for i in range(11)]: s.cyl((-0.2, y, -1.05), (0.2, y, -1.05), 0.018, "steel", 6)
    for x in (-0.2, 0.2): s.cyl((x, 0.2, -1.05), (x, 3.4, -1.05), 0.022, "steel", 6)
    handle(s, 0.75, 0.35, 1.12, 0.24); s.box(0.62, 0.88, 0.18, 0.52, 0.9, 1.06, "paint_white", 0.02); return s
def greenhouse():
    """A greenhouse: a long arched tunnel of frosted glass on ribs over a sealed base, rows of plant beds inside under lit lamps (node lamps), a water tank at one end, the picking hatch at the front right, the pack-up handle at the front left."""
    s = new("bm_greenhouse", 812); s.limit = 7.0
    s.box(-2.0, 2.0, 0, 0.45, -1.5, 1.5, "paint_white", 0.04); s.box(-2.02, 2.02, 0.3, 0.36, -1.52, 1.52, "paint_sea", 0)
    pts = [(1.45 * math.cos(math.pi * k / 16), 0.45 + 1.9 * math.sin(math.pi * k / 16)) for k in range(17)]   # the arch over z, y
    s.bar(pts + [(z * 0.985, 0.45 + (y - 0.45) * 0.985) for z, y in reversed(pts)], -1.95, 1.95, "glass_frost", 0.0)
    for x0, x1 in ((-1.97, -1.95), (1.95, 1.97)): s.bar(pts, x0, x1, "glass_frost", 0.0)   # the end walls
    for x in (-1.95, -0.98, 0.0, 0.98, 1.95): s.tube([(x, y, z) for z, y in pts], 0.035, "paint_white", 8, fillet=0.0)
    for z in (-0.75, 0.0, 0.75):
        s.box(-1.7, 1.4, 0.45, 0.75, z - 0.28, z + 0.28, "steel_dark", 0.02); s.box(-1.66, 1.36, 0.74, 0.78, z - 0.24, z + 0.24, "soil", 0)
        for i in range(9): x = -1.5 + i * 0.33; s.soft(x - 0.13, x + 0.13, 0.78, 1.0, z - 0.17, z + 0.17, "paint_fern", 0.07, 0.02, 4)
    s.node("lamps", (0, 1.9, 0))
    for z in (-0.75, 0.0, 0.75): s.box(-1.6, 1.3, 1.85, 1.9, z - 0.05, z + 0.05, "glow_grow", 0)
    s.node("body")
    s.lathe((1.65, 0.45, -0.7), (0, 1, 0), [(0, 0.22), (1.1, 0.22), (1.2, 0.0)], "paint_sea", 20)
    s.box(0.55, 1.25, 0.6, 1.25, 1.35, 1.5, "paint_dark", 0.02); s.box(0.62, 1.18, 0.68, 1.18, 1.5, 1.52, "glass_dark", 0); s.box(0.62, 1.18, 1.2, 1.23, 1.5, 1.52, "glow_grow", 0)
    handle(s, -1.5, 0.35, 1.52, 0.24); return s

def refinery():
    """A refinery: a long cabinet with a hopper on its back fed from above, a tall column and a stack with a lit band, a furnace window, rollers along the front, and the output bin at the front right with a lit lip; the pack-up handle at the front left."""
    s = new("bm_refinery", 813); feet(s, 2.9, 1.9); shell(s, -1.45, 1.45, 0.22, 1.5, -0.9, 0.95)
    s.lathe((-0.9, 1.5, -0.45), (0, 1, 0), [(0, 0.12), (0.4, 0.42), (0.75, 0.42), (0.8, 0.0)], "paint_grey", 4)   # the hopper, square
    s.lathe((0.55, 1.5, -0.4), (0, 1, 0), [(0, 0.3), (1.5, 0.3), (1.6, 0.22), (1.65, 0.0)], "paint_white", 28); s.lathe((0.55, 2.4, -0.4), (0, 1, 0), [(0, 0.305), (0.08, 0.305)], "glow_heat", 28)
    s.cyl((1.1, 1.5, -0.55), (1.1, 3.15, -0.55), 0.09, "steel_dark", 12); s.cyl((1.1, 3.1, -0.55), (1.1, 3.2, -0.55), 0.12, "steel", 12)
    s.box(-0.9, -0.1, 0.75, 1.2, 0.95, 0.97, "paint_dark", 0.01); s.box(-0.85, -0.15, 0.8, 1.15, 0.97, 0.975, "glow_molten", 0)
    for i in range(7): x = -1.3 + i * 0.16; s.cyl((x, 0.5, 0.9), (x, 0.5, 1.02), 0.05, "steel", 10)
    s.box(0.35, 1.25, 0.5, 1.1, 0.95, 1.05, "paint_dark", 0.02); s.box(0.4, 1.2, 0.55, 1.0, 1.05, 1.06, "steel_dark", 0.01); s.box(0.4, 1.2, 1.06, 1.1, 0.95, 1.06, "glow_amber", 0)
    band(s, -1.43, 1.43, 1.42, 1.46, 0.95, "paint_orange"); handle(s, -1.1, 0.35, 1.02, 0.24); return s
def pad():
    """A landing pad: a square deck of grip plates in a steel frame on short jacks, a painted ring and a cross, edge lights, and a beacon pillar at the front right with a lamp on top (node lamp) and the pack-up handle."""
    s = new("bm_pad", 814); s.limit = 8.0
    for x in (-3.2, 0.0, 3.2):   # screw jacks under it, long enough to reach the ground where it slopes away
        for z in (-3.2, 0.0, 3.2): s.cyl((x, -1.2, z), (x, 0.0, z), 0.06, "steel", 10); s.cyl((x, -0.15, z), (x, 0.0, z), 0.1, "steel_dark", 12); s.cyl((x, -1.2, z), (x, -1.1, z), 0.16, "rubber", 12)
    s.box(-3.5, 3.5, 0, 0.2, -3.5, 3.5, "steel_dark", 0.02); s.box(-3.4, 3.4, 0.2, 0.205, -3.4, 3.4, "deck_grey", 0)
    for i in range(1, 7): c = -3.5 + i; s.box(c - 0.01, c + 0.01, 0.205, 0.208, -3.4, 3.4, "steel_dark", 0); s.box(-3.4, 3.4, 0.205, 0.208, c - 0.01, c + 0.01, "steel_dark", 0)
    s.lathe((0, 0.208, 0), (0, 1, 0), [(0, 2.4), (0.003, 2.4), (0.003, 2.15), (0, 2.15)], "paint_signal", 48)
    s.box(-1.2, 1.2, 0.208, 0.211, -0.12, 0.12, "paint_white", 0); s.box(-0.12, 0.12, 0.208, 0.211, -1.2, 1.2, "paint_white", 0)
    for i in range(8): c = -3.3 + i * 6.6 / 7; [s.box(x - 0.05, x + 0.05, 0.2, 0.24, z - 0.05, z + 0.05, "glow_amber", 0) for x, z in ((c, -3.45), (c, 3.45), (-3.45, c), (3.45, c))]
    s.box(3.05, 3.35, 0, 1.6, 3.05, 3.35, "paint_white", 0.03); band(s, 3.06, 3.34, 1.2, 1.25, 3.35, "paint_orange")
    s.node("lamp", (3.2, 1.7, 3.2)); s.lathe((3.2, 1.6, 3.2), (0, 1, 0), [(0, 0.1), (0.14, 0.1), (0.2, 0.0)], "glow_red", 16); s.node("body")
    handle(s, 3.2, 0.5, 3.42, 0.22); return s

def drone():
    """A maintenance drone on its dock: a low cabinet with a lit landing ring on top and a steel hopper for plate; the drone (node drone) is a flat four-rotor frame with ducted fans, a sensor head and a small arm folded under it, sitting on the ring."""
    s = new("bm_drone", 815); feet(s, 1.1, 1.1); shell(s, -0.58, 0.58, 0.22, 0.72, -0.58, 0.58)
    s.lathe((0, 0.72, 0), (0, 1, 0), [(0, 0.42), (0.02, 0.42), (0.02, 0.36), (0, 0.36)], "glow_cyan", 32); s.box(-0.5, -0.2, 0.72, 0.9, -0.5, -0.2, "steel_dark", 0.02)
    s.node("drone", (0, 0.74, 0))
    s.box(-0.16, 0.16, 0.76, 0.86, -0.2, 0.2, "paint_white", 0.03); s.box(-0.06, 0.06, 0.72, 0.78, 0.12, 0.22, "paint_dark", 0.01); s.box(-0.03, 0.03, 0.73, 0.76, 0.22, 0.24, "glow_red", 0)
    for x, z in ((-0.3, -0.3), (0.3, -0.3), (-0.3, 0.3), (0.3, 0.3)):
        s.cyl((0, 0.81, 0), (x, 0.81, z), 0.02, "steel_dark", 6); s.lathe((x, 0.77, z), (0, 1, 0), [(0, 0.15), (0.09, 0.15), (0.09, 0.13), (0, 0.13)], "paint_grey", 20); s.cyl((x, 0.8, z), (x, 0.82, z), 0.11, "steel", 12)
    s.cyl((0, 0.76, -0.05), (0, 0.66, 0.1), 0.015, "steel", 6); s.node("body")
    band(s, -0.56, 0.56, 0.6, 0.64, 0.58, "paint_sea"); handle(s, 0, 0.3, 0.62, 0.24); return s

def computer():
    """A base computer: a slim pedestal console with a wide screen in its head (node screen, 0.7 x 0.45, its face at z 0.345 where the terminal is drawn), a sloped keyboard ledge under it, cable ducts down its back to the ground, and the pack-up handle low on its front."""
    s = new("bm_computer", 817); feet(s, 0.8, 0.6); shell(s, -0.4, 0.4, 0.22, 0.86, -0.3, 0.26)
    s.box(-0.45, 0.45, 0.86, 1.46, -0.3, 0.3, "paint_white", 0.05); s.box(-0.41, 0.41, 0.9, 1.42, 0.3, 0.335, "paint_dark", 0.02); s.box(-0.37, 0.37, 0.92, 1.4, 0.335, 0.34, "glass_dark", 0.003); s.node("screen", (0, 1.16, 0.345))
    s.box(-0.44, 0.44, 0.8, 0.86, 0.1, 0.5, "paint_grey", 0.02); s.box(-0.36, 0.36, 0.86, 0.875, 0.18, 0.44, "rubber", 0.006)   # the keyboard ledge and its keys
    for i in range(4): s.box(-0.33, 0.33, 0.875, 0.88, 0.2 + i * 0.06, 0.24 + i * 0.06, "steel_dark", 0.003)
    band(s, -0.43, 0.43, 1.43, 1.45, 0.3, "paint_sea"); s.box(0.32, 0.38, 1.43, 1.445, 0.29, 0.305, "glow_green", 0)
    for x in (-0.25, 0.25): s.box(x - 0.05, x + 0.05, 0.12, 1.4, -0.36, -0.3, "steel_dark", 0.01)   # the ducts to the bus
    s.box(-0.3, 0.3, 0.02, 0.1, -0.42, -0.3, "steel_dark", 0.01); s.node("body")
    handle(s, 0.28, 0.32, 0.27, 0.22); return s

def lander():
    """The freight hand's lander: a squat white cargo body over a slung orange container, four ducted jets on outriggers at its corners (their glowing throats in node jets), four splayed legs, a lit cockpit strip for the autopilot's sensors. About 5 m across; its feet at the origin."""
    s = new("bm_lander", 816); s.limit = 8.0
    s.box(-1.3, 1.3, 1.05, 1.95, -1.7, 1.7, "paint_white", 0.12); s.box(-1.0, 1.0, 1.95, 2.25, -1.3, 1.1, "paint_white", 0.1); s.box(-0.9, 0.9, 1.6, 1.75, 1.7, 1.72, "glow_cold", 0)
    s.box(-1.0, 1.0, 0.45, 1.05, -1.3, 1.3, "paint_orange", 0.03)
    for z in (-1.0, -0.33, 0.33, 1.0): s.box(-1.02, 1.02, 0.45, 1.05, z - 0.03, z + 0.03, "steel_dark", 0.005)
    for sx in (-1, 1):
        for sz in (-1, 1):
            x, z = sx * 2.0, sz * 1.9; s.cyl((sx * 1.2, 1.6, sz * 1.4), (x, 1.6, z), 0.08, "steel_dark", 10)
            s.lathe((x, 1.2, z), (0, 1, 0), [(0, 0.5), (0.7, 0.5), (0.7, 0.42), (0, 0.42)], "paint_grey", 24); s.lathe((x, 1.25, z), (0, 1, 0), [(0, 0.12), (0.6, 0.12)], "steel_dark", 10)
            s.cyl((sx * 1.1, 1.05, sz * 1.5), (sx * 1.7, 0.05, sz * 2.2), 0.05, "steel", 8); s.cyl((sx * 1.7, 0.0, sz * 2.2), (sx * 1.7, 0.06, sz * 2.2), 0.2, "rubber", 12)
    s.node("jets", (0, 1.2, 0))
    for sx in (-1, 1):
        for sz in (-1, 1): s.lathe((sx * 2.0, 1.21, sz * 1.9), (0, 1, 0), [(0, 0.4), (0.02, 0.4), (0.02, 0.0)], "glow_heat", 20)
    s.node("body"); return s

KITS = dict(core="paint_signal", battery="paint_orange", solar="paint_ochre", charger="paint_teal", hab="paint_signal", tanks="paint_sea", icedrill="paint_sea", melter="paint_sea", electrolyser="paint_sea", reactor="paint_ochre", silo="paint_orange", greenhouse="paint_fern", refinery="paint_orange", computer="paint_sea", pad="paint_signal", drone="paint_sea")
def kit(kind):
    """The crate a module comes in, 0.9 x 0.75 x 0.7 (sim/Heavy.cs SizeOf): white composite, rubber corners, two handles, a band in the module's colour and a stencil panel."""
    def go():
        s = new("big_kit_" + kind, 810 + list(KITS).index(kind)); w, h, d = 0.45, 0.75, 0.35
        s.box(-w + 0.02, w - 0.02, 0.02, h - 0.02, -d + 0.02, d - 0.02, "paint_white", 0.03, wear=0.7); s.box(-w + 0.015, w - 0.015, h - 0.07, h - 0.055, -d + 0.015, d - 0.015, "paint_dark", 0.004)
        for x in (-w + 0.04, w - 0.04):
            for z in (-d + 0.04, d - 0.04):
                for y0, y1 in ((0, 0.11), (h - 0.11, h)): s.box(x - 0.045, x + 0.045, y0, y1, z - 0.045, z + 0.045, "rubber", 0.015)
        for x in (-w, w): s.box(x - 0.006, x + 0.006, 0.42, 0.52, -0.12, 0.12, "steel_dark", 0.004); s.cyl((x * 1.03, 0.47, -0.09), (x * 1.03, 0.47, 0.09), 0.014, "steel", 10)
        for z in (-d, d): band(s, -w + 0.03, w - 0.03, 0.2, 0.28, z + (0.004 if z > 0 else -0.004), KITS[kind]); s.box(-0.2, 0.2, 0.34, 0.5, z - 0.003 if z < 0 else z, z + 0.003 if z > 0 else z, "label_pale", 0.002)
        return s
    return go

ALL = {"bm_core": core, "bm_battery": battery, "bm_solar": solar, "bm_charger": charger, "bm_hab": hab, "bm_tanks": tanks, "bm_icedrill": icedrill, "bm_melter": melter, "bm_electrolyser": electrolyser, "bm_reactor": reactor, "bm_silo": silo, "bm_greenhouse": greenhouse, "bm_refinery": refinery, "bm_pad": pad, "bm_drone": drone, "bm_lander": lander, "bm_computer": computer, **{"big_kit_" + k: kit(k) for k in KITS}}
