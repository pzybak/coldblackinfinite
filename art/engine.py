"""The engineer's console in the engine room: a cabinet on the forward bulkhead, port of the door, with a sloped desk of switches and gauges, two screens under a hood, a grab rail along its front for zero g, and its cables up into the deckhead. Built in Kestrel coordinates; the other hulls keep their engine room where the Kestrel has it and only change the paint."""
from rooms import *

def console(name="engconsole", P="paint_grey"):
    s = Set(name, 83); s.at = wf(3.2); A, B = -1.62, -0.66
    # cabinet: a kick recess, a door with louvres and a pull, a label strip
    s.box(A + 0.03, B - 0.03, 0, 0.07, 0, 0.33, "paint_dark", 0.006); s.box(A, B, 0.07, 0.86, 0, 0.38, P, 0.012)
    s.plate(A + 0.04, B - 0.04, 0.12, 0.8, 0.38, 0.392, P, 0.016, 0.004, (2, 2), 0.022); s.louvres(A + 0.12, B - 0.12, 0.17, 0.36, 0.392, "paint_dark", 0.022, 0.012); pull(s, (A + B) / 2, 0.66, 0.392, 0.16, "steel")
    s.box(A + 0.1, A + 0.34, 0.72, 0.76, 0.392, 0.394, "label", 0.001); [s.screw(u, y, 0.392, 0.004) for u in (A + 0.07, B - 0.07) for y in (0.15, 0.77)]
    # the desk: a sloped top with a lip, and a panel of controls let into it
    s.bar([(0.0, 0.86), (0.47, 0.86), (0.47, 0.945), (0.455, 0.955), (0.15, 1.07), (0.0, 1.07)], A - 0.01, B + 0.01, "paint_dark", 0.006)
    s.at = wf(3.2) @ facing(((A + B) / 2, 1.008, 0.31), (0, 0.311, 0.12), (0, 0.12, -0.311))
    s.box(-0.45, 0.45, -0.15, 0.13, 0, 0.004, "iron", 0.002)
    switches(s, -0.42, -0.1, -0.12, 0.1, 0.004, 0.036, 0.055)
    for k, u in enumerate((0.0, 0.1)): s.gauge(u, 0.04, 0.004, 0.034)
    s.box(-0.04, 0.14, -0.09, -0.06, 0.004, 0.006, "label", 0.001)
    s.knob(0.24, 0.04, 0.004, 0.02, "plastic"); s.knob(0.24, -0.06, 0.004, 0.014, "plastic"); [s.button(0.33 + i * 0.03, 0.06, 0.004, "glow_green" if i == 0 else "glow_amber" if i == 1 else "plastic", 0.018, 0.012) for i in range(3)]
    s.guard(0.38, -0.05, 0.004); s.toggle(0.38, -0.05, 0.006, False)
    s.at = wf(3.2)
    # the screens' housing, two screens and a hood; a strip of lamps above
    s.box(A, B, 1.07, 1.86, 0, 0.14, P, 0.012); s.plate(A + 0.02, B - 0.02, 1.1, 1.62, 0.14, 0.15, "paint_dark", 0.01, 0.004)
    screen(s, A + 0.05, -1.16, 1.18, 1.5, 0.15); screen(s, -1.12, B - 0.05, 1.18, 1.5, 0.15)
    s.bar([(0.14, 1.64), (0.23, 1.64), (0.23, 1.655), (0.14, 1.7)], A, B, P, 0.004)
    for i in range(8): s.button(A + 0.1 + i * 0.05, 1.56, 0.15, ("glow_green", "glow_green", "glow_amber", "plastic", "plastic", "glow_green", "plastic", "plastic")[i], 0.02, 0.014)
    s.box(B - 0.32, B - 0.06, 1.545, 1.58, 0.15, 0.152, "label", 0.001); [s.bolt(u, y, 0.14, 0.007) for u in (A + 0.03, B - 0.03) for y in (1.1, 1.82)]
    s.louvres(A + 0.08, B - 0.08, 1.72, 1.82, 0.14, "paint_dark", 0.02, 0.01)
    # cables and a conduit up into the deckhead, a grab rail along the desk's front
    s.tube([(B - 0.14, 1.86, 0.06), (B - 0.14, 2.42, 0.06)], 0.03, "pipe", 14); flange(s, (B - 0.14, 1.88, 0.06), (0, 1, 0), 0.03)
    for k in range(3): s.tube([(A + 0.14 + k * 0.035, 1.86, 0.05), (A + 0.14 + k * 0.035, 2.0, 0.05), (A + 0.1 + k * 0.035, 2.2, 0.02), (A + 0.1 + k * 0.035, 2.42, 0.02)], 0.009, "rubber", 8, 0.06)
    s.tube([(A + 0.04, 0.9, 0.47), (A + 0.04, 0.9, 0.53), (B - 0.04, 0.9, 0.53), (B - 0.04, 0.9, 0.47)], 0.012, "steel", 10, 0.04)
    return s
