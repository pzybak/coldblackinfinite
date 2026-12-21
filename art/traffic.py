"""A city's traffic, near the eye: three cars and two flyers. Drawn by client/src/TrafficView.cs through client/shaders/traffic.gdshader, which paints them and lights them by part:
each material here names a part (tr_paint the body in the car's own colour, tr_glass, tr_head and tr_tail the light bars, tr_under the glow beneath, tr_trim dark trim, tr_tyre, tr_metal).
X runs forward, Y up, Z to the right. A car stands on the ground at Y = 0, about 4.5 m long; a flyer is centred on its lane, Y = 0 at its middle.
Far century: smooth shells, wheels half hidden in their spats, lights as thin lines; flyers carried by ducted fans."""
import math, bmesh
from kit import Set, V

def new(name, seed): s = Set(name, seed); s.limit, s.reach = 9.0, 1.2; return s

def edge(f, a, b):
    """1 along the middle of a length, easing to nought over the last a (fraction) at the back and b at the front."""
    r = f / a if f < a else (1 - f) / b if f > 1 - b else 1.0; return math.sqrt(max(0.0, 1 - (1 - r) ** 2))
def loft(s, x0, x1, nx, nr, pw, mat, shape, dz=0.0):
    """A shell lofted along X: rings of a rounded square (superellipse of power pw), each with the half width, bottom and top that shape(fraction along) gives."""
    bm = bmesh.new(); rings = []
    for i in range(nx + 1):
        f = i / nx; x = x0 + (x1 - x0) * f; w, y0, y1 = shape(f); hc, hh, w = (y0 + y1) / 2, max((y1 - y0) / 2, 0.004), max(w, 0.004); ring = []
        for r in range(nr):
            a = math.tau * r / nr; c, sn = math.cos(a), math.sin(a); cy = math.copysign(abs(c) ** (2 / pw), c); cz = math.copysign(abs(sn) ** (2 / pw), sn); ring.append(bm.verts.new((x, hc + hh * cy, dz + w * cz)))
        rings.append(ring)
    for i in range(nx):
        for r in range(nr): bm.faces.new((rings[i][r], rings[i][(r + 1) % nr], rings[i + 1][(r + 1) % nr], rings[i + 1][r]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1][::-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); s.add(bm, mat, 0); return s
def wheels(s, xs, z, r, w):
    """A wheel at each x on both sides: a tyre, a turbine-bladed hub, a dark arch liner behind."""
    for x in xs:
        for side in (1, -1):
            zo = side * z; ax = (0, 0, side)
            s.lathe((x, r, zo - side * w / 2), ax, [(0, r * 0.82), (0.02, r * 0.97), (w * 0.5, r), (w - 0.02, r * 0.97), (w, r * 0.82), (w, r * 0.62), (w * 0.6, r * 0.6)], "tr_tyre", 18)
            s.lathe((x, r, zo + side * (w / 2 - 0.03)), ax, [(0, r * 0.62), (0.02, r * 0.6), (0.035, r * 0.2), (0.04, 0)], "tr_metal", 14)
def strip(s, x0, x1, y0, y1, z0, z1, mat): s.box(x0, x1, y0, y1, z0, z1, mat, 0)

def sedan():
    """A four-seat saloon: a long low shell, a glass canopy that runs from the nose line to the tail, a light bar across each end."""
    s = new("tr_car_a", 501)
    loft(s, -2.3, 2.3, 22, 20, 3.2, "tr_paint", lambda f: (0.95 * (0.62 + 0.38 * edge(f, 0.1, 0.16)), 0.3 + 0.06 * (1 - edge(f, 0.1, 0.1)), 0.6 + 0.26 * edge(f, 0.12, 0.42)))
    loft(s, -1.35, 1.05, 16, 18, 2.4, "tr_glass", lambda f: (0.82 * (0.7 + 0.3 * edge(f, 0.3, 0.3)), 0.76, 0.84 + 0.58 * edge(f, 0.38, 0.5)))
    loft(s, -0.95, 0.45, 10, 16, 3.0, "tr_paint", lambda f: (0.7 * (0.8 + 0.2 * edge(f, 0.3, 0.3)), 1.34 + 0.02 * edge(f, 0.4, 0.4), 1.36 + 0.07 * edge(f, 0.35, 0.45)))
    wheels(s, (-1.45, 1.45), 0.72, 0.34, 0.24)
    strip(s, 2.08, 2.2, 0.6, 0.66, -0.62, 0.62, "tr_head"); strip(s, -2.2, -2.1, 0.68, 0.74, -0.76, 0.76, "tr_tail")
    strip(s, -1.6, 1.6, 0.27, 0.3, -0.8, 0.8, "tr_under")
    for z in (-0.935, 0.905): strip(s, -1.75, 1.75, 0.34, 0.42, z, z + 0.03, "tr_trim")
    for x in (-0.95, 0.15):
        for z in (-0.95, 0.94): strip(s, x, x + 0.012, 0.42, 0.82, z, z + 0.012, "tr_trim")
    return s
def pod():
    """A tall people carrier: a rounded box on small wheels, glass all round above the waist, a sliding door line."""
    s = new("tr_car_b", 502)
    loft(s, -2.15, 2.15, 20, 20, 3.6, "tr_paint", lambda f: (0.96 * (0.7 + 0.3 * edge(f, 0.08, 0.14)), 0.28 + 0.05 * (1 - edge(f, 0.1, 0.1)), 0.95 + 0.12 * edge(f, 0.1, 0.3)))
    loft(s, -1.95, 1.75, 18, 18, 3.4, "tr_glass", lambda f: (0.9 * (0.85 + 0.15 * edge(f, 0.12, 0.3)), 0.98, 1.05 + 0.72 * edge(f, 0.15, 0.55)))
    loft(s, -1.85, 1.2, 14, 18, 3.4, "tr_paint", lambda f: (0.86 * (0.9 + 0.1 * edge(f, 0.2, 0.3)), 1.72, 1.86 * (0.97 + 0.03 * edge(f, 0.2, 0.4))))
    wheels(s, (-1.35, 1.35), 0.74, 0.3, 0.22)
    strip(s, 2.02, 2.14, 0.72, 0.78, -0.7, 0.7, "tr_head"); strip(s, -2.12, -2.02, 0.9, 0.98, -0.78, 0.78, "tr_tail"); strip(s, -2.0, 1.9, 1.8, 1.82, -0.6, 0.6, "tr_head")
    strip(s, -1.5, 1.5, 0.25, 0.28, -0.8, 0.8, "tr_under")
    for z in (-0.97, 0.955):
        strip(s, -1.9, 1.9, 0.32, 0.4, z, z + 0.015, "tr_trim"); strip(s, -0.4, -0.388, 0.4, 1.0, z, z + 0.015, "tr_trim"); strip(s, 0.6, 0.612, 0.4, 1.0, z, z + 0.015, "tr_trim")
    return s
def coupe():
    """A low two-seater: a long nose, the canopy well back, broad wheels at the corners."""
    s = new("tr_car_c", 503)
    loft(s, -2.25, 2.35, 22, 20, 2.8, "tr_paint", lambda f: (0.98 * (0.6 + 0.4 * edge(f, 0.12, 0.2)), 0.26 + 0.05 * (1 - edge(f, 0.1, 0.1)), 0.5 + 0.22 * edge(f, 0.15, 0.5)))
    loft(s, -1.15, 0.75, 14, 18, 2.2, "tr_glass", lambda f: (0.74 * (0.65 + 0.35 * edge(f, 0.35, 0.35)), 0.64, 0.7 + 0.5 * edge(f, 0.45, 0.55)))
    wheels(s, (-1.45, 1.5), 0.76, 0.33, 0.28)
    strip(s, 2.16, 2.26, 0.52, 0.56, -0.7, 0.7, "tr_head"); strip(s, -2.16, -2.06, 0.6, 0.66, -0.84, 0.84, "tr_tail")
    strip(s, -1.6, 1.7, 0.23, 0.26, -0.84, 0.84, "tr_under")
    for z in (-0.975, 0.945): strip(s, -1.7, 1.85, 0.3, 0.36, z, z + 0.03, "tr_trim")
    return s
def duct(s, x, z, r, h, y=0.0):
    """A lift fan in its duct: a ring of shell, a hub and blades inside, a lit lip."""
    s.lathe((x, y - h / 2, z), (0, 1, 0), [(0, r * 0.86), (0, r), (h, r), (h, r * 0.86), (h * 0.6, r * 0.84), (h * 0.4, r * 0.84)], "tr_paint", 24)
    s.lathe((x, y - h * 0.1, z), (0, 1, 0), [(0, 0.0), (0, r * 0.18), (0.08, r * 0.18), (0.1, 0)], "tr_metal", 10)
    for k in range(6):
        a = math.tau * k / 6; c, sn = math.cos(a), math.sin(a)
        s.cyl((x, y, z), (x + c * r * 0.84, y, z + sn * r * 0.84), 0.035, "tr_metal", 5, 0)
    s.lathe((x, y + h / 2, z), (0, 1, 0), [(0, r * 1.0), (0.015, r * 1.0)], "tr_under", 24)
def flyer():
    """A four-seat flyer: a teardrop body with a bubble canopy forward, a lift fan in a duct at each corner on short arms, fins at the tail, light bars at each end and a glow beneath."""
    s = new("tr_fly_a", 511)
    loft(s, -3.6, 3.4, 24, 20, 2.6, "tr_paint", lambda f: (1.0 * max(math.sin(math.pi * f ** 0.8), 0.04) + 0.04, -0.55 * max(math.sin(math.pi * f ** 0.8), 0.04), 0.45 * max(math.sin(math.pi * f ** 0.8), 0.04)))
    loft(s, 0.1, 2.6, 14, 18, 2.4, "tr_glass", lambda f: (0.72 * max(math.sin(math.pi * f), 0.05), 0.1, 0.3 + 0.52 * max(math.sin(math.pi * f), 0.05)))
    for x in (-1.9, 1.5):
        for z in (-2.15, 2.15): duct(s, x, z, 0.72, 0.3); s.box(x - 0.18, x + 0.18, -0.06, 0.06, math.copysign(0.4, z), math.copysign(1.45, z), "tr_trim", 0)
    for z in (-0.35, 0.35): s.prism([(-3.5, 0.15), (-2.5, 0.2), (-3.2, 0.95), (-3.6, 0.95)], z - 0.03, z + 0.03, "tr_paint", 0)
    strip(s, 3.2, 3.36, -0.1, 0.06, -0.4, 0.4, "tr_head"); strip(s, -3.62, -3.5, -0.1, 0.1, -0.45, 0.45, "tr_tail"); strip(s, -2.4, 2.2, -0.56, -0.52, -0.3, 0.3, "tr_under")
    return s
def bus():
    """A flying bus: a long rounded hull with a band of windows down each side, six fans on two long sponsons, a light bar fore and aft."""
    s = new("tr_fly_b", 512)
    loft(s, -4.6, 4.6, 24, 22, 3.6, "tr_paint", lambda f: (1.25 * (0.55 + 0.45 * edge(f, 0.15, 0.25)), -0.85 * (0.6 + 0.4 * edge(f, 0.1, 0.2)), 0.95 * (0.6 + 0.4 * edge(f, 0.1, 0.3))))
    loft(s, -3.8, 3.7, 20, 20, 3.6, "tr_glass", lambda f: (1.27 * (0.6 + 0.4 * edge(f, 0.08, 0.3)), 0.05, 0.6 * (0.6 + 0.4 * edge(f, 0.1, 0.4))))
    for z in (-1.95, 1.95):
        s.box(-3.4, 3.4, -0.3, 0.0, z * 0.5, z * 0.85, "tr_trim", 0)
        for x in (-2.8, 0.0, 2.8): duct(s, x, z * 1.15, 0.8, 0.34, -0.15)
    strip(s, 4.3, 4.5, -0.1, 0.1, -0.8, 0.8, "tr_head"); strip(s, -4.5, -4.32, 0.0, 0.2, -0.9, 0.9, "tr_tail"); strip(s, -3.5, 3.5, -0.86, -0.82, -0.5, 0.5, "tr_under")
    return s

ALL = {"tr_car_a": sedan, "tr_car_b": pod, "tr_car_c": coupe, "tr_fly_a": flyer, "tr_fly_b": bus}
