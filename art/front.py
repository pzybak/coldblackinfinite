"""The ground floors of city buildings, near the eye: shopfronts, a cafe, lobbies, an arcade, service walls, loading docks, and the doors and windows of flats. Drawn many times over by client/src/FrontView.cs.
Each module is one bay of a face, 6 m along it (stretched a little to fit), its origin at the foot of the face in the middle of the bay: X runs along the face, Y up, Z out to the street. The face of the building is at Z = 0.
Behind the glazing each bay has a room of its own, closed on every side, so what shows through the glass is a place and not the inside of a box. Far century, civil: pale stone and ceramic, dark bronze frames, thin lines of light, signs in light."""
from station import *

W = 3.0          # half a bay
HI, LO = 6.0, 4.5   # the ground storey of offices, towers, podiums and works; of flats

def new(name, seed): s = Set(name, seed); s.limit, s.reach = 6.0, 2.5; return s

def piers(s, H, mat, z0=-0.3, z1=0.12):
    """The pier at each end of the bay: with the next bay's, a 0.3 m pier between them."""
    for x in (-W, W - 0.15): s.box(x, x + 0.15, 0, H, z0, z1, mat, 0.008)
def fascia(s, y0, H, zb, mat, seams=2.0):
    """The wall above the openings, up to the storey's top, from the glazing line out to the face; a slab edge of dark metal at the top, fine seams."""
    s.box(-W + 0.15, W - 0.15, y0, H, zb, 0.05, mat, 0)
    s.box(-W, W, H - 0.28, H - 0.2, 0.05, 0.1, "steel_dark", 0)
    x = -W + seams
    while x < W - 0.3: s.box(x - 0.01, x + 0.01, y0 + 0.05, H - 0.3, 0.05, 0.058, "steel_dark", 0); x += seams
def room(s, H, zg, D, floor="shop_floor", wall="shop_wall", ceil="shop_wall", light="glow_shop", rows=2):
    """The room behind the glass, D deep: floor, back and side walls, ceiling with panels of light."""
    x0, x1 = -W + 0.15, W - 0.15
    s.box(x0, x1, -0.06, 0.0, zg - D, zg, floor, 0); s.box(x0, x1, 0, H, zg - D - 0.08, zg - D, wall, 0)
    for x in (x0, x1 - 0.06): s.box(x, x + 0.06, 0, H, zg - D, zg, wall, 0)
    s.box(x0, x1, H, H + 0.06, zg - D, zg, ceil, 0)
    for k in range(rows): z = zg - D * (k + 0.5) / rows; s.box(x0 + 0.5, x1 - 0.5, H - 0.02, H, z - 0.12, z + 0.12, light, 0)
def glazing(s, x0, x1, y0, y1, z, mulls=(), mat="steel_dark", w=0.05):
    """A pane in a slim frame, with mullions at the given x."""
    s.box(x0, x1, y0, y1, z - 0.012, z, "glass_shop", 0)
    for a, b, c, d in ((x0 - w, x0, y0 - w, y1 + w), (x1, x1 + w, y0 - w, y1 + w), (x0, x1, y0 - w, y0), (x0, x1, y1, y1 + w)): s.box(a, b, c, d, z - 0.06, z + 0.02, mat, 0)
    for x in mulls: s.box(x - w / 2, x + w / 2, y0, y1, z - 0.06, z + 0.02, mat, 0)
def door(s, x0, x1, h, z, mat="steel_dark"):
    """A glazed door in a frame, a long pull of bronze."""
    glazing(s, x0, x1, 0.02, h, z, (), mat, 0.07); s.box(x0, x1, 0, 0.12, z - 0.05, z + 0.01, mat, 0)
    xm = x1 - 0.18 if x1 - x0 < 1.3 else (x0 + x1) / 2
    s.cyl((xm, 0.8, z + 0.07), (xm, 1.8, z + 0.07), 0.016, "brass", 8); s.box(xm - 0.01, xm + 0.01, 0.85, 0.87, z + 0.02, z + 0.07, "brass", 0); s.box(xm - 0.01, xm + 0.01, 1.73, 1.75, z + 0.02, z + 0.07, "brass", 0)
    if x1 - x0 > 1.3: s.box(xm - 0.02, xm + 0.02, 0.02, h, z - 0.06, z + 0.02, mat, 0)
def reveal(s, x0, x1, y0, y1, zg, mat):
    """The sides, head and sill of an opening set back from the face to the glazing line."""
    s.box(x0 - 0.12, x0, y0, y1, zg, 0.05, mat, 0); s.box(x1, x1 + 0.12, y0, y1, zg, 0.05, mat, 0); s.box(x0 - 0.12, x1 + 0.12, y1, y1 + 0.12, zg, 0.05, mat, 0)
    if y0 > 0.05: s.box(x0 - 0.12, x1 + 0.12, y0 - 0.12, y0, zg, 0.1, mat, 0)
def sign(s, x0, x1, y0, y1, z, glow):
    """A band of dark glass for a shop's name in light, a lit line under it, here and there a mark."""
    r = s.r; s.box(x0, x1, y0, y1, z, z + 0.04, "glass_dark", 0); h = (y1 - y0) * 0.55; ym = (y0 + y1) / 2
    s.box(x0, x1, y0 - 0.02, y0, z, z + 0.05, glow, 0)   # a line of light under it; the name itself is written on in the game (client/src/FrontView.cs)
    if r.random() < 0.6: cx = x0 + 0.25; s.lathe((cx, ym, z + 0.04), (0, 0, 1), [(0, h * 0.55), (0.02, h * 0.55)], glow, 12)
def canopy(s, y, out, mat="steel_dark"):
    """A thin blade of a canopy over the pavement, a line of light under its edge."""
    s.box(-W + 0.1, W - 0.1, y, y + 0.1, 0.05, out, mat, 0.01); s.box(-W + 0.3, W - 0.3, y - 0.015, y, out - 0.22, out - 0.12, "glow_street", 0)
    for x in (-W + 0.6, W - 0.6): s.cyl((x, y + 0.1, 0.1), (x, y + 1.0, 0.1), 0.012, "steel", 6); s.cyl((x, y + 1.0, 0.1), (x, y + 0.1, out - 0.2), 0.012, "steel", 6)
def goods(s, zb, D):
    """Shelves of goods along the back wall, an island of them in the middle, a counter."""
    r = s.r; cols = ["plastic_red", "plastic_blue", "plastic_white", "plastic_yellow", "plastic_green", "cardboard", "bottle_green", "label_pale"]
    s.box(-2.6, 2.6, 0, 2.2, zb + 0.02, zb + 0.45, "steel_dark", 0)
    for y in (0.3, 0.85, 1.4, 1.95):
        x = -2.5
        while x < 2.4: w = r.uniform(0.12, 0.3); s.box(x, x + w - 0.02, y, y + r.uniform(0.18, 0.38), zb + 0.47, zb + 0.75, r.choice(cols), 0); x += w
    zi = zb + D * 0.55; s.box(-1.5, 1.0, 0, 1.0, zi - 0.35, zi + 0.35, "paint_white", 0)
    for x in [-1.35 + 0.28 * i for i in range(8)]: s.box(x, x + 0.22, 1.0, 1.0 + r.uniform(0.15, 0.3), zi - 0.25, zi + 0.25, r.choice(cols), 0)
    s.box(1.6, 2.6, 0, 1.05, zb + D - 1.6, zb + D - 0.8, "walnut", 0); s.box(1.62, 2.58, 1.05, 1.08, zb + D - 1.6, zb + D - 0.8, "marble", 0)
def cloth(s, zb, D):
    """Rails of clothes along the walls, a low table of folded ones, a long mirror."""
    r = s.r; cols = ["cloth_ink", "cloth_char", "cloth_navy", "cloth_moss", "cloth_rust", "cloth_sea", "cloth_wine", "cloth_pale", "cloth_canvas"]
    for z in (zb + 0.6, zb + 1.9):
        s.cyl((-2.4, 1.75, z), (2.4, 1.75, z), 0.015, "brass", 6)
        for x in (-2.4, 2.4): s.cyl((x, 0, z), (x, 1.75, z), 0.015, "brass", 6)
        x = -2.3
        while x < 2.25: s.box(x, x + 0.035, 0.75, 1.7, z - 0.25, z + 0.25, r.choice(cols), 0); x += r.uniform(0.07, 0.12)
    zt = zb + D * 0.75; s.box(-1.0, 1.0, 0, 0.6, zt - 0.4, zt + 0.4, "walnut", 0)
    for i in range(5): x = -0.9 + i * 0.36; s.box(x, x + 0.3, 0.6, 0.6 + r.uniform(0.06, 0.2), zt - 0.2, zt + 0.15, r.choice(cols), 0)
    s.box(-2.75, -2.7, 0.2, 2.6, zb + 0.4, zb + 1.4, "mirror", 0)
def cafe_inside(s, zb, D):
    """A counter along the back with a lit edge, coffee machines, tables and stools."""
    s.box(-2.6, 1.6, 0, 1.05, zb + 0.1, zb + 0.75, "walnut", 0); s.box(-2.62, 1.62, 1.05, 1.1, zb + 0.08, zb + 0.8, "marble", 0); s.box(-2.6, 1.6, 0.05, 0.09, zb + 0.75, zb + 0.77, "glow_bar", 0)
    for x in (-2.2, -1.4): s.box(x, x + 0.55, 1.1, 1.55, zb + 0.15, zb + 0.55, "steel", 0.01)
    s.box(-2.6, 2.6, 1.9, 2.5, zb + 0.0, zb + 0.04, "pad_screen", 0)
    for x, z in ((-1.6, zb + D - 0.9), (0.3, zb + D - 0.8), (1.9, zb + D - 1.0), (1.4, zb + 2.0)): 
        s.cyl((x, 0.72, z), (x, 0.76, z), 0.34, "marble", 12, 0); s.cyl((x, 0, z), (x, 0.72, z), 0.03, "brass", 6, 0)
        for d in (-0.48, 0.48): s.cyl((x + d, 0.42, z), (x + d, 0.47, z), 0.18, "hide_green", 10, 0); s.cyl((x + d, 0, z), (x + d, 0.42, z), 0.02, "brass", 5, 0)
def lights_down(s, y, pts, r=0.08):
    for x, z in pts: s.lathe((x, y, z), (0, -1, 0), [(0, r), (0.012, r)], "glow_street", 10)

def glass_canopy(s, band):
    """A cantilevered canopy of tinted glass that sweeps out from the fascia and curves down at its tip, on four steel ribs, a band of the shop's colour along its edge and a lit line under it."""
    arc = [(0.05 + 1.6 * math.sin(t * math.pi / 2), 3.98 - 0.55 * (1 - math.cos(t * math.pi / 2)) ** 1.6) for t in (i / 10 for i in range(11))]
    s.bar(arc + [(z, y - 0.025) for z, y in reversed(arc)], -W + 0.15, W - 0.15, "glass_rail", 0)
    for x in (-W + 0.4, -W / 3, W / 3, W - 0.4): s.tube([(x, y - 0.06, z) for z, y in arc[::2]], 0.03, "steel_dark", 8, 0.2, 4)
    z1, y1 = arc[-1]; s.box(-W + 0.15, W - 0.15, y1 - 0.16, y1 - 0.02, z1 - 0.04, z1 + 0.02, band, 0.006); s.box(-W + 0.3, W - 0.3, y1 - 0.175, y1 - 0.16, z1 - 0.03, z1, "glow_street", 0)
def shop(name, seed, glow, inside, awning=None):
    """A shop: a stall riser of stone, the window set back in a bronze frame, a door to one side; its name in light on the fascia above; a canopy, or an awning, over the pavement. Inside, its goods."""
    s = new(name, seed); H, zg, D = HI, -0.6, 3.6; clad = s.r.choice(["stone", "marble", "concrete_pale"])
    piers(s, H, clad); fascia(s, 3.9, H, zg, clad)
    s.box(-W + 0.15, W - 0.15, 0, 0.35, zg - 0.05, -0.2, "granite", 0)
    glazing(s, -2.85, 1.0, 0.35, 3.75, zg, (-0.95,)); door(s, 1.08, 2.4, 2.6, zg); glazing(s, 1.08, 2.4, 2.68, 3.75, zg); glazing(s, 2.48, 2.85, 0.02, 3.75, zg)
    s.box(-2.85, 2.85, 3.75, 3.9, zg - 0.06, 0.05, clad, 0)
    room(s, 3.75, zg, D); inside(s, zg - D, D)
    sign(s, -2.5, 2.5, 4.15, 4.75, 0.05, glow)
    if awning: glass_canopy(s, awning)
    else: canopy(s, 3.9, 1.35)
    return s
def lobby():
    """The way into a tower: a tall wall of glass set well back under a deep lit canopy, a revolving door, a stone floor running in; a desk, a tree, the building's mark in light on the back wall."""
    s = new("fr_lobby", 411); H, zg, D = HI, -1.2, 3.4
    piers(s, H, "granite"); fascia(s, 5.2, H, zg, "granite", 3.0)
    glazing(s, -2.85, 2.85, 0.02, 5.1, zg, (-1.9, -0.95, 0.95, 1.9)); s.box(-2.85, 2.85, 2.65, 2.7, zg - 0.06, zg + 0.02, "steel_dark", 0)
    s.lathe((0, 0, zg), (0, 1, 0), [(0, 0.95), (2.4, 0.95)], "glass_shop", 20); s.lathe((0, 2.4, zg), (0, 1, 0), [(0, 1.0), (0.18, 1.0), (0.18, 0)], "steel_dark", 20)
    s.cyl((0, 0.05, zg), (0, 2.35, zg), 0.04, "steel_dark", 8); s.box(-0.9, 0.9, 0.05, 2.35, zg - 0.01, zg + 0.01, "glass_shop", 0); s.box(-0.01, 0.01, 0.05, 2.35, zg - 0.9, zg + 0.9, "glass_shop", 0)
    s.box(-2.85, 2.85, 0, 0.012, zg, 0.05, "marble_floor", 0)
    room(s, 5.1, zg, D, floor="lobby_stone", wall="lobby_stone", light="glow_shop", rows=3)
    zb = zg - D; s.box(-1.6, 1.6, 3.0, 3.25, zb, zb + 0.03, "glow_lobby", 0); s.box(-1.5, 1.5, 1.6, 2.7, zb, zb + 0.02, "walnut", 0)
    s.box(-2.2, -0.4, 0, 1.1, zb + 1.2, zb + 1.8, "walnut", 0); s.box(-2.25, -0.35, 1.1, 1.14, zb + 1.15, zb + 1.85, "marble", 0); s.box(-2.2, -0.4, 0.05, 0.08, zb + 1.8, zb + 1.82, "glow_street", 0)
    s.box(1.6, 2.4, 0, 0.6, zb + 0.4, zb + 1.2, "concrete_pale", 0); plant(s, 2.0, 0.6, zb + 0.8, 1.9, "broad", 16)
    s.box(-W + 0.15, W - 0.15, 4.55, 4.7, zg, 2.6, "steel_dark", 0.01); s.box(-W + 0.15, W - 0.15, 4.53, 4.55, zg + 0.1, 2.5, "ceiling_dark", 0)
    lights_down(s, 4.53, [(x, z) for x in (-2.0, 0, 2.0) for z in (-0.3, 1.0, 2.2)])
    s.box(-W + 0.15, W - 0.15, 4.7, 4.74, 2.5, 2.6, "glow_street", 0)
    sign(s, -1.2, 1.2, 5.35, 5.75, 0.05, "sign_d")
    return s
def arcade():
    """A colonnade: a round stone column in each bay holding the storey above, a lit soffit, the shops set back behind a covered walk."""
    s = new("fr_arcade", 412); H, zg, D = HI, -2.6, 3.0
    piers(s, H, "stone"); s.box(-W + 0.15, W - 0.15, 5.2, H, -0.3, 0.05, "stone", 0); s.box(-W, W, H - 0.28, H - 0.2, 0.05, 0.1, "steel_dark", 0)
    s.lathe((0, 0, -0.35), (0, 1, 0), [(0, 0.42), (0.3, 0.42), (0.34, 0.34), (5.0, 0.3), (5.05, 0.4), (5.2, 0.4)], "stone", 20)
    s.box(-W + 0.15, W - 0.15, 5.1, 5.2, zg, -0.3, "ceiling_dark", 0); lights_down(s, 5.1, [(-1.8, -1.4), (1.8, -1.4)], 0.12)
    s.box(-W + 0.15, W - 0.15, 4.1, 5.1, zg - 0.05, zg, "stone", 0); sign(s, -2.0, 2.0, 4.35, 4.85, zg, "sign_a")
    s.box(-W + 0.15, W - 0.15, 0, 0.3, zg - 0.05, zg + 0.05, "granite", 0); glazing(s, -2.85, 0.6, 0.3, 4.05, zg, (-1.15,)); door(s, 0.68, 2.0, 2.6, zg); glazing(s, 0.68, 2.0, 2.68, 4.05, zg); glazing(s, 2.08, 2.85, 0.02, 4.05, zg)
    s.box(-W + 0.15, W - 0.15, -0.01, 0.01, zg, -0.3, "stone_path", 0)
    room(s, 4.05, zg, D, floor="shop_wood", wall="shop_wall"); (goods if s.r.random() < 0.5 else cloth)(s, zg - D, D)
    return s
def service():
    """A blank stretch: ceramic panels, a louvred intake, a steel door with a lamp over it and a plate beside."""
    s = new("fr_service", 413); H = HI; r = s.r; clad = r.choice(["concrete_pale", "stone"])
    piers(s, H, clad); s.box(-W + 0.15, W - 0.15, 0, H, -0.3, 0.0, clad, 0); s.box(-W, W, H - 0.28, H - 0.2, 0.0, 0.05, "steel_dark", 0)
    for y in (1.5, 3.0, 4.5): s.box(-W + 0.15, W - 0.15, y - 0.01, y + 0.01, 0.0, 0.008, "steel_dark", 0)
    for x in (-1.5, 0.0, 1.5): s.box(x - 0.01, x + 0.01, 0.2, H - 0.3, 0.0, 0.008, "steel_dark", 0)
    s.box(-2.4, -0.6, 2.2, 3.8, -0.06, 0.02, "steel_dark", 0); s.louvres(-2.35, -0.65, 2.25, 3.75, 0.02, "steel", 0.06, 0.04, 0.03)
    s.box(0.7, 1.9, 0, 2.4, -0.14, -0.1, "paint_slate", 0); s.box(0.62, 1.98, 2.4, 2.48, -0.14, 0.02, "steel_dark", 0); s.box(0.62, 0.7, 0, 2.4, -0.14, 0.02, "steel_dark", 0); s.box(1.9, 1.98, 0, 2.4, -0.14, 0.02, "steel_dark", 0)
    s.box(1.65, 1.75, 1.0, 1.2, -0.1, -0.07, "steel", 0); s.box(0.9, 1.7, 2.62, 2.68, 0.0, 0.18, "steel_dark", 0); s.box(0.95, 1.65, 2.6, 2.62, 0.04, 0.16, "glow_street", 0)
    s.box(2.1, 2.4, 1.3, 1.6, 0.0, 0.02, "brass", 0)
    return s
def dock():
    """A loading door of a works: a ribbed shutter in a deep steel frame, striped jambs, buffers, a lamp, the bay's number."""
    s = new("fr_dock", 414); H = HI
    piers(s, H, "corr_white"); s.box(-W + 0.15, W - 0.15, 5.0, H, -0.3, 0.0, "corr_white", 0); s.box(-W, W, H - 0.28, H - 0.2, 0.0, 0.05, "steel_dark", 0)
    s.box(-2.85, -2.5, 0, 5.0, -0.5, 0.05, "steel_dark", 0); s.box(2.5, 2.85, 0, 5.0, -0.5, 0.05, "steel_dark", 0); s.box(-2.85, 2.85, 4.8, 5.0, -0.5, 0.05, "steel_dark", 0)
    for x in (-2.86, 2.5): s.box(x, x + 0.36, 0.05, 1.3, 0.05, 0.07, "hazard", 0)
    for i in range(24): y = i * 0.2; s.box(-2.5, 2.5, y, y + 0.18, -0.45, -0.4, "corr_tin" if i % 6 else "steel", 0)
    s.box(-2.5, 2.5, 4.8, 4.85, -0.45, -0.38, "steel_dark", 0)
    for x in (-2.2, 2.0): s.box(x, x + 0.25, 0.9, 1.3, 0.05, 0.22, "rubber", 0.02)
    s.box(-0.25, 0.25, 5.15, 5.35, 0.0, 0.35, "steel_dark", 0); s.box(-0.22, 0.22, 5.13, 5.15, 0.05, 0.32, "glow_street", 0)
    s.box(1.6, 2.4, 5.2, 5.7, 0.0, 0.03, "paint_dark", 0); s.box(1.7, 2.3, 5.3, 5.6, 0.03, 0.035, "line_white", 0)
    return s
def window(s, x0, x1, y0, y1, zg, clad, planter=False):
    reveal(s, x0, x1, y0, y1, zg, clad); glazing(s, x0, x1, y0, y1, zg, ((x0 + x1) / 2,))
    s.box(x0 - 0.15, x1 + 0.15, y0 - 0.16, y0 - 0.1, zg, 0.12, "steel_dark", 0)
    if planter:
        s.box(x0, x1, y0 - 0.55, y0 - 0.16, 0.05, 0.4, "steel_dark", 0); s.box(x0 + 0.05, x1 - 0.05, y0 - 0.2, y0 - 0.17, 0.1, 0.35, "soil", 0)
        for i in range(int((x1 - x0) / 0.3)): plant(s, x0 + 0.15 + i * 0.3, y0 - 0.17, 0.22, 0.35, "leaf" if i % 2 else "fern", 7)
def home_room(s, zg, x0, x1, H=3.0, D=3.2):
    """A small room behind a flat's window: walls, a lamp, a shelf, a curtain drawn back."""
    s.box(x0, x1, 0.0, 0.06, zg - D, zg, "walnut_floor", 0); s.box(x0, x1, 0, H, zg - D - 0.06, zg - D, "home_wall", 0); s.box(x0, x1, H, H + 0.06, zg - D, zg, "home_wall", 0)
    for x in (x0, x1 - 0.06): s.box(x, x + 0.06, 0, H, zg - D, zg, "home_wall", 0)
    zb = zg - D; s.box(x0 + 0.3, x0 + 1.1, 1.6, 2.1, zb + 0.06, zb + 0.08, "glow_home", 0); s.box(x1 - 1.4, x1 - 0.2, 0, 0.75, zb + 0.06, zb + 0.5, "walnut", 0)
    s.box(x1 - 0.5, x1 - 0.1, 0.2, 2.5, zg - 0.15, zg - 0.05, "curtain_thin", 0)
def home_door():
    """The street door of a block of flats: set back in a stone surround under a glass hood, its number in light, the bells beside; a window to each side with a room behind."""
    s = new("fr_home_door", 421); H, zg = LO, -1.0; clad = s.r.choice(["render_cream", "brick_lime", "stone"])
    piers(s, H, clad); s.box(-W + 0.15, W - 0.15, 0, H, -0.3, 0.0, clad, 0); s.box(-W, W, H - 0.28, H - 0.2, 0.0, 0.05, "steel_dark", 0)
    s.box(-0.8, 0.8, 0, 0.012, zg, 0.1, "stone_path", 0); s.box(-0.85, -0.75, 0, 2.7, zg, 0.02, "stone", 0); s.box(0.75, 0.85, 0, 2.7, zg, 0.02, "stone", 0); s.box(-0.85, 0.85, 2.7, 2.8, zg, 0.02, "stone", 0)
    s.box(-0.75, 0.15, 0, 2.4, zg - 0.06, zg, "walnut", 0.005); glazing(s, 0.2, 0.72, 0.05, 2.4, zg); s.box(-0.75, 0.75, 2.4, 2.7, zg - 0.06, zg, "glass_dark", 0)
    s.cyl((-0.08, 0.9, zg + 0.06), (-0.08, 1.4, zg + 0.06), 0.014, "brass", 8); s.box(0.3, 0.62, 1.1, 1.5, zg + 0.0, zg + 0.03, "steel", 0)
    s.box(-0.62, 0.62, 2.5, 2.62, zg + 0.0, zg + 0.02, "sign_d", 0)
    s.box(-1.0, 1.0, 2.95, 3.0, -0.3, 1.0, "glass_shop", 0); s.box(-1.0, 1.0, 2.9, 2.95, 0.85, 1.0, "steel_dark", 0); s.cyl((-0.9, 3.0, 0.0), (-0.9, 3.5, 0.0), 0.012, "steel", 6); s.cyl((0.9, 3.0, 0.0), (0.9, 3.5, 0.0), 0.012, "steel", 6)
    s.box(-0.85, 0.85, 0, 2.7, zg - 3.0, zg - 2.94, "home_wall", 0); s.box(-0.85, 0.85, 2.7, 2.76, zg - 3.0, zg, "home_wall", 0); s.box(-0.5, 0.5, 2.6, 2.7, zg - 1.5, zg - 1.0, "glow_home", 0)
    for x in (-0.85, 0.79): s.box(x, x + 0.06, 0, 2.7, zg - 3.0, zg, "home_wall", 0)
    s.box(-0.85, 0.85, 0, 0.02, zg - 3.0, zg, "terrazzo", 0)
    for x0, x1 in ((-2.6, -1.2), (1.2, 2.6)): window(s, x0, x1, 0.9, 2.6, -0.3, clad, False); home_room(s, -0.3, x0 - 0.1, x1 + 0.1)
    return s
def home_win():
    """The ground-floor windows of a flat, a planter on each sill, the rooms behind."""
    s = new("fr_home_win", 422); H, zg = LO, -0.3; clad = s.r.choice(["render_cream", "brick_lime", "render_blue"])
    piers(s, H, clad); s.box(-W + 0.15, W - 0.15, 0, H, -0.3, 0.0, clad, 0); s.box(-W, W, H - 0.28, H - 0.2, 0.0, 0.05, "steel_dark", 0)
    s.box(-W + 0.15, W - 0.15, 0, 0.45, 0.0, 0.03, "granite", 0)
    for x0, x1 in ((-2.6, -0.4), (0.4, 2.6)): window(s, x0, x1, 1.0, 2.8, zg, clad, True); home_room(s, zg, x0 - 0.1, x1 + 0.1)
    return s
def home_shop():
    """A corner shop under the flats: a low window and door, its name over them."""
    s = new("fr_home_shop", 423); H, zg, D = LO, -0.45, 3.0; clad = s.r.choice(["render_cream", "stone"])
    piers(s, H, clad); fascia(s, 3.0, H, zg, clad, 1.5)
    s.box(-W + 0.15, W - 0.15, 0, 0.3, zg - 0.05, -0.2, "granite", 0); glazing(s, -2.85, 1.0, 0.3, 2.9, zg, (-0.9,)); door(s, 1.08, 2.2, 2.4, zg); glazing(s, 1.08, 2.2, 2.48, 2.9, zg); glazing(s, 2.28, 2.85, 0.02, 2.9, zg)
    s.box(-2.85, 2.85, 2.9, 3.0, zg - 0.06, 0.05, clad, 0)
    room(s, 2.9, zg, D, rows=1); goods(s, zg - D, D)
    sign(s, -2.2, 2.2, 3.2, 3.65, 0.05, "sign_b"); s.bar([(0.05, 3.05), (1.2, 2.65), (1.2, 2.5), (1.15, 2.5), (1.15, 2.62), (0.05, 2.98)], -W + 0.15, W - 0.15, "awn_blue", 0)
    return s

ALL = {"fr_shop_a": lambda: shop("fr_shop_a", 401, "sign_b", goods), "fr_shop_b": lambda: shop("fr_shop_b", 402, "sign_c", cloth), "fr_cafe": lambda: shop("fr_cafe", 403, "sign_a", cafe_inside, "awn_green"),
       "fr_lobby": lobby, "fr_arcade": arcade, "fr_service": service, "fr_dock": dock, "fr_home_door": home_door, "fr_home_win": home_win, "fr_home_shop": home_shop}
