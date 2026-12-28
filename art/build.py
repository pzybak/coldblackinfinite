"""Builds every model. Run through art/build.sh, which passes the names wanted, or none for all."""
import sys, os, json
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import staff as stf, engine as eng, outfit as ofit, sensors as sens, kestrel as k, fleet as fl, arms as am, bike as bk, hauler as hl, rooms as r, hull as h, harbour as w, drover as dr, exchange as x, smelter as sm, gardens as g, works as wk, warren as wa, wrecks as wr, outpost as op, port as pt, street as stt, front as frt, traffic as trf, roof as rof, walkers as wlk, ores as oe, items as it, salvage as sv, shipguns as sg, rover as rv, base as bse
OUT = os.path.join(HERE, "../client/models"); os.makedirs(OUT, exist_ok=True)
ALL = {**stf.ALL, **ofit.ALL, **sens.ALL, "engconsole": eng.console, "merlin_engconsole": lambda: eng.console("merlin_engconsole", "paint_cool"), "pelican_engconsole": lambda: eng.console("pelican_engconsole", "paint_olive"), "door100": lambda: k.door("door100", 1.0), "door120": lambda: k.door("door120", 1.2), **{f"{h}_door{w}": (lambda h=h, w=w, P=P: k.door(f"{h}_door{w}", w / 100, P=P)) for h, P in (("merlin", "paint_slate"), ("pelican", "paint_olive")) for w in (100, 120)}, "doorpad": k.pad, "corridor": k.corridor, "cockpit": k.cockpit, **r.ALL, **h.ALL, **w.ALL, **dr.ALL, **x.ALL, **sm.ALL, **g.ALL, **wk.ALL, **wa.ALL, **op.ALL, **pt.ALL, **stt.ALL, **frt.ALL, **trf.ALL, **rof.ALL, **wlk.ALL, **wr.ALL, **oe.ALL, **it.ALL, **sv.ALL, **fl.ALL, **am.ALL, **sg.ALL, **rv.ALL, **bk.ALL, **hl.ALL, **bse.ALL}
want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; CHECK = {"kestrel": (*r.ROOMS, "engconsole", "sensconsole"), "merlin": ("merlin_cabin", "merlin_hold", ("merlin_cockpit", (0, 0, 2.2)), "merlin_engineering", ("merlin_life", (-0.5, 0, 0)), ("merlin_airlock", (0.5, 0, 0))), "pelican": ("pelican_quarters", "pelican_mess", "pelican_hold", ("pelican_cockpit", (0, 0, -2.5)), "pelican_engineering", ("pelican_life", (-1.2, 0, 0)), ("pelican_airlock", (1.2, 0, 0)), ("pelican_workshop", (1.2, 0, 0))), "exchange": x.ROOMS, "smelter": sm.ROOMS, "outpost": op.ROOMS, "port": pt.ROOMS, "gardens": g.ROOMS, "works": wk.ROOMS, "warren": wa.ROOMS, "bay": ["exch_bay", "smelt_bay", "gard_bay", "works_bay", "warr_bay"], "bay0": ["stores0"], "bay1": ["stores1"], "bay2": ["stores2"]}   # which models to compare with which layout's collision boxes
for n, f in ALL.items():
    if not want or n in want:
        s = f(); bp = os.path.join(HERE, ".cache/berths.json")
        if n.endswith("_out") and os.path.exists(bp):   # the outer hull of a station: nothing of it may stand in its bays or their shafts
            def at(b, x0, x1, y0, y1, z0, z1): sp = [(x0, x1, z0, z1), (z0, z1, -x1, -x0), (-x1, -x0, -z1, -z0), (-z1, -z0, x0, x1)][int(b[3])]; return (b[0] + sp[0], b[0] + sp[1], b[1] + y0, b[1] + y1, b[2] + sp[2], b[2] + sp[3])
            s.holes = [h for b in json.load(open(bp)).get(n[:-4], []) for h in (at(b, -11.98, 16.38, 0.0, 11.0, -15.98, 15.98), at(b, -9, 9, 10.9, 14.9, -13, 15))]
        s.save(OUT)
        for d, rooms in CHECK.items():
            p = os.path.join(HERE, f".cache/{d}.json")
            off = next((o for r in rooms if isinstance(r, tuple) and r[0] == n for o in [r[1]]), None)   # a Kestrel module built in Kestrel coordinates, checked where this hull has moved it
            if (n in rooms or off) and os.path.exists(p): sol = json.load(open(p)); s.check([[b[0] - off[0], b[1] - off[1], b[2] - off[2], b[3] - off[0], b[4] - off[1], b[5] - off[2]] for b in sol] if off else sol)
