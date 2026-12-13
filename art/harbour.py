"""Docks: the parts of a bay, in the bay's own axes (the way out at +x), the stores standing in it, the lift and its doors. Every station dresses the same shape its own way. Sizes follow sim/Berths.cs."""
from station import *
HOLES = [(-2.02, 2.02, 0, 3.22), (3.73, 8.17, 0.93, 3.12), (-8.17, -3.73, 0.93, 3.12)]; WIN = ((3.75, 8.15), (-8.15, -3.75))
def new(name, seed, limit=1.1, reach=1.1): s = Set(name, seed); s.limit, s.reach = limit, reach; return s
def deck(s, p):
    holes = [(-6.2, 6.2, -10.7, 13.7)]
    slabs(s, -12, 16, -16, 16, p["deck"], 2.0, holes=holes, bevel=0.004); slabs(s, -6.2, 6.2, -10.7, 13.7, p["plate"], 1.55, bevel=0.003, sz=1.53)
    for x0, x1, z0, z1 in ((-6.5, -6.2, -11, 14), (6.2, 6.5, -11, -2.4), (6.2, 6.5, 2.4, 14), (-6.2, 6.2, -11, -10.7), (-6.2, 6.2, 13.7, 14)): s.box(x0, x1, -0.01, 0.004, z0, z1, "hazard", 0)
    for z in (-2.2, 2.2): s.box(7.7, 16, -0.01, 0.003, z - 0.05, z + 0.05, "line_white", 0)
    for i in range(9): s.box(8.1 + i * 0.9, 8.5 + i * 0.9, -0.01, 0.003, -0.06, 0.06, "line_white", 0)
    for x in (-6.35, 6.35):   # lights let into the deck
        for i in range(9):
            z = -10 + i * 2.9
            if not (x > 0 and abs(z) < 2.5): s.lathe((x, 0.0, z), (0, 1, 0), [(0, 0.085), (0.008, 0.085), (0.012, 0.075), (0.012, 0.055), (0.006, 0.05)], "steel", 24); s.lathe((x, 0.004, z), (0, 1, 0), [(0, 0.05), (0.004, 0.046)], "glow_lamp", 16)
def walls(s, p):
    # walls: painted sheet below, pale panels above, a navy belt between
    for side, at, a, b, door in (("l", -12, -16, 16, None), ("r", 16, -16, 16, True), ("f", -16, -12, 16, None), ("b", 16, -12, 16, None)):
        u0, u1 = on(s, side, at, a, b); H = HOLES if door else []
        clad(s, u0, u1, 0.25, 2.9, p["low"], 1.4, 1.32, H, 0.012, 0.03, 0.006, wear=0.8); clad(s, u0, u1, 3.5, 10.4, p["high"], 2.0, 1.73, H, 0.014, 0.03, 0.006, wear=0.5); band(s, u0, u1, 0, 0.25, 0.06, "iron", 0.008, H); band(s, u0, u1, 2.9, 3.5, 0.045, p["belt"], 0.006, H); band(s, u0, u1, 2.9, 2.94, 0.055, p["line"], 0.003, H); band(s, u0, u1, 3.46, 3.5, 0.055, p["line"], 0.003, H); band(s, u0, u1, 10.4, 11, 0.12, p["dark"], 0.01)
        for y, r, m in ((9.3, 0.13, "pipe"), (9.65, 0.07, "copper"), (8.95, 0.06, "steel")):
            s.cyl((u0, y, 0.3), (u1, y, 0.3), r, m, 18); n = int((u1 - u0) / 4)
            for i in range(n): x = u0 + 2 + i * 4; flange(s, (x, y, 0.3), (1, 0, 0), r, "iron", 8)
        for i in range(int((u1 - u0) / 2)): x = u0 + 1 + i * 2; s.box(x - 0.03, x + 0.03, 8.8, 9.8, 0.02, 0.06, "iron", 0.004); s.box(x - 0.03, x + 0.03, 8.8, 8.86, 0.02, 0.36, "iron", 0.004)
    off(s)
def piers(s, p):
    for side, at in (("l", -12), ("r", 16)):   # piers
        for z in (3.2, 8.7, 14.2, -3.2, -8.7, -14.2):
            u0, u1 = on(s, side, at, z - 0.4, z + 0.4); m = (u0 + u1) / 2; s.box(u0, u1, 0, 10.9, 0, 0.16, p["pier"], 0.012, wear=0.8); s.box(u0 + 0.1, u0 + 0.16, 0, 10.9, 0.1, 0.46, p["pier"], 0.008, wear=0.8); s.box(u1 - 0.16, u1 - 0.1, 0, 10.9, 0.1, 0.46, p["pier"], 0.008, wear=0.8); s.box(u0, u1, 0, 10.9, 0.42, 0.5, p["pier"], 0.01, wear=0.8)
            s.box(u0 - 0.04, u1 + 0.04, 0, 0.5, 0, 0.54, "hazard", 0.012); s.box(u0 - 0.05, u1 + 0.05, 0, 0.06, 0, 0.58, "iron", 0.008)
            s.box(m - 0.07, m + 0.07, 3.8, 8.0, 0.498, 0.53, p["dark"], 0.006); s.box(m - 0.035, m + 0.035, 3.9, 7.9, 0.528, 0.538, "glow_panel", 0)
            for y in (0.7, 3.2, 8.4, 10.6):
                for x in (u0 + 0.08, u1 - 0.08): s.bolt(x, y, 0.5, 0.022)
            s.prism([(u0 + 0.1, 8.6), (u1 - 0.1, 8.6), (u1 - 0.1, 8.65), (u0 + 0.1, 8.65)], 0.5, 0.52, "iron", 0.003)
    off(s)
def ceiling(s, p):
    # ceiling round the shaft, with the crane rails
    shaft = [(-9, 9, -13, 15)]; panels(s, -12, 16, -16, 16, 11, p["dark"], 2.0, shaft, 0.06, 0.02); ring_(s, -9.3, 9.3, -13.3, 15.3, 0.3, 10.55, 11, "hazard", 0.01)
    for x in (-10.6, 12.5):
        s.box(x - 0.16, x + 0.16, 10.1, 10.16, -16, 16, p["crane"], 0.006); s.box(x - 0.16, x + 0.16, 10.5, 10.56, -16, 16, p["crane"], 0.006); s.box(x - 0.03, x + 0.03, 10.16, 10.5, -16, 16, p["crane"], 0)
        for i in range(8): z = -14 + i * 4; s.box(x - 0.12, x + 0.12, 10.56, 10.94, z - 0.06, z + 0.06, "iron", 0.006)
    s.box(11.9, 13.1, 9.55, 10.08, -11.2, -9.9, p["crane"], 0.03); s.box(12.1, 12.9, 9.35, 9.55, -10.9, -10.2, "iron", 0.02); [s.cyl((12.5 + q, 9.4, -10.55), (12.5 + q, 6.4, -10.55), 0.012, "steel", 8) for q in (-0.12, 0.12)]; s.box(12.3, 12.7, 6.1, 6.42, -10.65, -10.45, "hazard", 0.02); s.tube([(12.5, 6.1, -10.55), (12.5, 5.9, -10.55), (12.62, 5.78, -10.55), (12.5, 5.66, -10.55), (12.38, 5.76, -10.55)], 0.028, "iron", 10, 0.06)
def platform(s, p):
    # boarding platform
    s.box(3.0, 6.0, 1.2, 1.28, -2, 2, "iron", 0.01)
    for i in range(4):
        for j in range(5): s.box(3.02 + i * 0.742, 3.744 + i * 0.742, 1.28, 1.3, -1.98 + j * 0.794, -1.2 + j * 0.794, "dplate", 0.003)
    for z in (-2, 1.96): s.box(3, 6, 1.12, 1.3, z, z + 0.04, "hazard", 0.004)
    for x in (3.06, 4.5, 5.9):
        for z in (-1.92, 1.92): s.box(x - 0.05, x + 0.05, 0, 1.2, z - 0.05, z + 0.05, "paint_dark", 0.008); s.box(x - 0.1, x + 0.1, 0, 0.02, z - 0.1, z + 0.1, "iron", 0.004)
    for z in (-1.92, 1.92): s.tube([(3.06, 0.1, z), (4.5, 1.15, z)], 0.022, "paint_dark", 10); s.tube([(5.9, 0.1, z), (4.5, 1.15, z)], 0.022, "paint_dark", 10)
    s.box(3.1, 5.9, 0.02, 1.15, -1.8, 1.8, "void", 0)
    for z in (-1.94, 1.94):
        s.tube([(3.08, 1.3, z), (3.08, 2.35, z), (5.94, 2.35, z), (5.94, 1.3, z)], 0.024, "hazard", 12, 0.1); s.cyl((3.08, 1.85, z), (5.94, 1.85, z), 0.016, "hazard", 10); s.cyl((4.5, 1.3, z), (4.5, 2.35, z), 0.02, "hazard", 10)
    for i in range(4):
        x, y = 6 + i * 0.4, 1.3 - 0.325 * (i + 1); s.box(x, x + 0.41, y - 0.05, y, -1.2, 1.2, "dplate", 0.004); s.box(x + 0.37, x + 0.415, y - 0.055, y + 0.003, -1.2, 1.2, "hazard", 0.003); s.box(x, x + 0.02, max(0, y - 0.3), y + 0.28, -1.18, 1.18, "iron", 0.003)
    for z in (-1.2, 1.17): s.prism([(6, 0), (7.6, 0), (7.6, 0.08), (6, 1.3)], z, z + 0.03, "paint_dark", 0.005); s.tube([(5.98, 1.3, z + 0.015), (5.98, 2.3, z + 0.015), (7.5, 1.02, z + 0.015), (7.5, 0, z + 0.015)], 0.022, "hazard", 12, 0.08)
def cabin(s, p):
    # berth control: a glazed cabin
    x0, x1, z0, z1 = -12, -9.6, -2.6, 1.8; s.box(x0, x1, 0, 0.95, z0, z1, p["belt"], 0.02); s.box(x0, x1 + 0.06, 0.95, 1.0, z0 - 0.06, z1 + 0.06, p["line"], 0.006); s.box(x0, x1 + 0.14, 2.5, 2.8, z0 - 0.14, z1 + 0.14, p["high"], 0.03); s.box(x0 + 0.02, x0 + 0.06, 1.0, 2.5, z0, z1, p["dark"], 0)
    for x, z in ((x1 - 0.05, z0 + 0.05), (x1 - 0.05, z1 - 0.05), (x1 - 0.05, (z0 + z1) / 2), (x0 + 0.1, z0 + 0.05), (x0 + 0.1, z1 - 0.05)): s.box(x - 0.05, x + 0.05, 1.0, 2.5, z - 0.05, z + 0.05, p["dark"], 0.008)
    s.box(x1 - 0.06, x1 - 0.045, 1.0, 2.5, z0 + 0.1, z1 - 0.1, "glass_smoke", 0); [s.box(x0 + 0.1, x1 - 0.1, 1.0, 2.5, z - 0.007, z + 0.007, "glass_smoke", 0) for z in (z0 + 0.05, z1 - 0.05)]
    s.box(x0 + 0.3, x1 - 0.5, 0.96, 1.04, z0 + 0.3, z1 - 0.3, "iron", 0.01); [s.box(x0 + 0.5, x0 + 0.54, 1.14, 1.6, z, z + 0.75, "glow_desk", 0) or s.box(x0 + 0.46, x0 + 0.5, 1.1, 1.64, z - 0.04, z + 0.79, "plastic", 0.005) for z in (-2.2, -1.3, -0.4, 0.5)]; s.box(x0 + 0.5, x1 - 0.4, 2.44, 2.5, -1.5, 0.7, "glow_panel", 0)
def wayout(s, p):
    """The door and the windows beside it, seen from inside the bay."""
    u0, u1 = on(s, "r", 16, -2, 2); portalframe(s, u0, u1, 0, 3.2, p["frame"], p["line"], 0.3, 0.12)
    for a, b in WIN: window(s, "r", 16, a, b, p["frame"], p["line"], True)
    off(s)
def window(s, side, at, a, b, mat, line, glass=False, y0=0.95, y1=3.1):
    u0, u1 = on(s, side, at, a, b); w = 0.14
    ring(s, u0 - w, u1 + w, y0 - w, y1 + w, w, 0, 0.07, mat, 0.008); ring(s, u0 - 0.012, u1 + 0.012, y0 - 0.012, y1 + 0.012, 0.016, 0, 0.08, line, 0.003)
    for q in ((u0 - 0.004, u0 + 0.014, y0, y1), (u1 - 0.014, u1 + 0.004, y0, y1), (u0, u1, y0 - 0.004, y0 + 0.014), (u0, u1, y1 - 0.014, y1 + 0.004)): s.box(*q, -0.2, 0, mat, 0.002)
    for i in (1, 2): x = u0 + (u1 - u0) * i / 3; s.box(x - 0.03, x + 0.03, y0, y1, -0.2, -0.02, mat, 0.004)
    if glass: s.box(u0, u1, y0, y1, -0.205, -0.195, "glass_rail", 0)
def bay(name, seed, p, extra=None):
    s = new(name, seed, 1.6, 1.4); deck(s, p); (p.get("walls") or walls)(s, p); (p.get("piers") or piers)(s, p); ceiling(s, p); platform(s, p); cabin(s, p); wayout(s, p)
    if extra: extra(s, p)
    off(s); return s

# ---------------------------------------------------------------- what stands about: three arrangements
def stores(k):
    s = new(f"stores{k}", 40 + k, 1.2, 0.9)
    if k == 0:
        container(s, 10.2, 15.3, -15.7, -13.3, 2.5, "paint_olive"); container(s, -11.4, -9, 9.4, 13.6, 2.5, "paint_rust", False)
        pallet(s, 12.6, 15.2, -12.3, -10.9); case(s, 12.65, 13.85, -12.25, -10.95, 0.125, 0.72, "paint_grey"); case(s, 13.95, 15.15, -12.25, -10.95, 0.125, 0.72, "paint_navy"); case(s, 13.0, 14.1, -12.1, -11.1, 0.845, 0.45, "paint_olive")
        pallet(s, 10.2, 12.0, 13.4, 15.2); case(s, 10.25, 11.95, 13.45, 15.15, 0.125, 0.7, "paint_orange"); case(s, 10.4, 11.4, 13.7, 14.7, 0.825, 0.375, "paint_grey"); tanks(s, -13.3); mule(s, 12.5, 14.1, 10, 12.9)
    elif k == 1:
        container(s, -11.4, -9, 9.4, 13.6, 2.5, "paint_blue", False); raised(s, 2.5, lambda: container(s, -11.4, -9, 9.4, 13.6, 2.5, "paint_orange", False))
        container(s, -11.4, -9, -13.8, -9.4, 2.5, "paint_grey", False); container(s, 10.6, 15.4, 12.6, 15.0, 2.5, "paint_rust"); pallet(s, 12.4, 14.2, -15.2, -13.4); case(s, 12.45, 14.15, -15.15, -13.45, 0.125, 1.05, "paint_navy"); pallet(s, 10.2, 12.0, -15.2, -13.4); case(s, 10.25, 11.1, -15.15, -13.45, 0.125, 0.75, "paint_olive"); case(s, 11.12, 11.95, -15.15, -13.45, 0.125, 0.75, "paint_orange")
    else:
        container(s, 10.2, 15.3, 13.2, 15.6, 2.5, "paint_grey"); tanks(s, 9.7, False); tanks(s, -13.3); mule(s, 12.5, 14.1, -13.0, -10.1); pallet(s, 12.6, 15.2, 9.8, 11.2); case(s, 12.65, 13.85, 9.85, 11.15, 0.125, 0.72, "paint_olive"); case(s, 13.95, 15.15, 9.85, 11.15, 0.125, 0.72, "paint_grey"); case(s, 13.1, 14.2, 10.0, 11.0, 0.845, 0.45, "paint_orange")
    return s
def raised(s, y, f):
    """Draws something a given height up, whatever frames it uses itself."""
    n = {k: len(c["v"]) for k, c in s.nodes.items()}; f()
    for k, c in s.nodes.items():
        for i in range(n.get(k, 0), len(c["v"])): c["v"][i] = c["v"][i] + V((0, y, 0))
def tanks(s, z, hose=True):
    for q in (0, 2.0): barrel(s, (-10.7, 0.85, z + q), 0.66, 1.75, (0, 0, 1), "paint_white")
    if hose: s.tube([(-10.7, 0.85, z + 1.8), (-10.0, 0.5, z + 1.85), (-9.9, 0.06, z + 2.3), (-8.6, 0.05, z + 4.3), (-7.2, 0.05, z + 5.1)], 0.045, "rubber", 12, 0.4); s.lathe((-7.2, 0.06, z + 5.1), (1, 0, 0.6), [(0, 0.07), (0.14, 0.07), (0.16, 0.1), (0.24, 0.1), (0.25, 0.07)], "steel", 20)

# ---------------------------------------------------------------- the lift and the doors under its shaft
def shutter(name="dock_shutter", mat="paint_navy"):
    """One half of the doors under the lift shaft, drawn closed on the +x side."""
    s = new(name, 29, 1.6, 1.2); s.box(0, 9.4, 11.28, 11.4, -13.4, 15.4, "iron", 0)
    for i in range(9):
        z = -13.4 + i * 3.2
        for j in range(3): x = 0.35 + j * 2.95; s.box(x + 0.03, x + 2.92, 11.21, 11.3, z + 0.05, z + 3.15, mat, 0.03, wear=0.8); [s.box(x + 0.25, x + 2.7, 11.17, 11.22, z + 0.5 + q * 0.8, z + 0.75 + q * 0.8, mat, 0.02, wear=0.8) for q in range(3)]
    s.box(0.0, 0.34, 11.18, 11.42, -13.4, 15.4, "hazard_big", 0.02); return s
def lift(name="dock_lift"):
    s = new(name, 30, 2.0, 1.2); s.box(-8.96, 8.96, 14.75, 14.96, -12.96, 14.96, "iron", 0.01); nx, nz = 8, 12
    for i in range(nx):
        for j in range(nz): x, z = -8.9 + i * 17.8 / nx, -12.9 + j * 27.8 / nz; s.box(x + 0.02, x + 17.8 / nx - 0.02, 14.95, 15, z + 0.02, z + 27.8 / nz - 0.02, "pad_deck", 0.01)
    for a, b, c, d in ((-0.12, 0.12, -12.8, 14.8), (-8.8, 8.8, -0.12, 0.12)): s.box(a, b, 14.99, 15.004, c, d, "line_big", 0)
    for x in (-8.9, 8.55): s.box(x, x + 0.35, 14.99, 15.006, -12.9, 14.9, "hazard_big", 0)
    for z in (-12.9, 14.55): s.box(-8.5, 8.5, 14.99, 15.006, z, z + 0.35, "hazard_big", 0)
    for k in range(40): a = math.tau * k / 40; b = math.tau * (k + 0.7) / 40; inlay(s, [(5 * math.cos(a), 1 + 5 * math.sin(a)), (5.25 * math.cos(a), 1 + 5.25 * math.sin(a)), (5.25 * math.cos(b), 1 + 5.25 * math.sin(b)), (5 * math.cos(b), 1 + 5 * math.sin(b))], 15, "line_big", 0.005)
    return s
ALL = {"stores0": lambda: stores(0), "stores1": lambda: stores(1), "stores2": lambda: stores(2), "dock_shutter": shutter, "dock_lift": lift}
