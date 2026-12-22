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
    s.box(x0, x1, y0, y1, z - 0.004, z + 0.002, mat, 0)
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

KITS = dict(core="paint_signal", battery="paint_orange", solar="paint_ochre", charger="paint_teal")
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

ALL = {"bm_core": core, "bm_battery": battery, "bm_solar": solar, "bm_charger": charger, **{"big_kit_" + k: kit(k) for k in KITS}}
