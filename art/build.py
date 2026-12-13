"""Builds every model. Run through art/build.sh, which passes the names wanted, or none for all."""
import sys, os, json
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import kestrel as k, rooms as r, hull as h
OUT = os.path.join(HERE, "../client/models"); os.makedirs(OUT, exist_ok=True)
ALL = {"door100": lambda: k.door("door100", 1.0), "door120": lambda: k.door("door120", 1.2), "doorpad": k.pad, "corridor": k.corridor, "cockpit": k.cockpit, **r.ALL, **h.ALL}
want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; solids = os.path.join(HERE, ".cache/kestrel.json"); solids = json.load(open(solids)) if os.path.exists(solids) else None
for n, f in ALL.items():
    if not want or n in want:
        s = f(); s.save(OUT)
        if solids and n in r.ROOMS: s.check(solids)
