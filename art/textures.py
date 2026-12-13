#!/usr/bin/env python3
"""Fetch the scanned materials (all CC0, from ambientcg.com) and pack them for the game.
usage: art/textures.py [download cache folder]
Each material becomes three files in client/textures: _col colour, _nrm normal, _orm height / roughness / metal."""
import os, subprocess, sys, urllib.request, zipfile
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, "../client/textures"); CACHE = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, ".cache")
SETS = {  # name in the game: scan, resolution
    "paint": ("PaintedMetal004", 2), "chipped": ("PaintedMetal012", 2), "steel": ("Metal009", 1), "iron": ("Metal046B", 1), "dplate": ("DiamondPlate008C", 2),
    "terrazzo": ("Terrazzo005", 2), "marble": ("Marble006", 2), "stone": ("Travertine009", 2), "walnut": ("Wood026", 2), "carpet": ("Carpet013", 1), "tile": ("Tiles107", 1),
    "rubber": ("Rubber004", 1), "leather": ("Leather026", 1), "fabric": ("Fabric030", 1), "plastic": ("Plastic018A", 1), "grime": ("Metal049A", 1),
    "brick": ("Bricks059", 2), "concrete": ("Concrete048", 2), "corrugated": ("CorrugatedSteel005", 1), "rust": ("Metal053C", 1), "soil": ("Ground048", 1), "planks": ("Planks023A", 2), "rock": ("Rock030", 2), "slab": ("Rock058", 2),
}
IMPORT = """[remap]
importer="texture"
type="CompressedTexture2D"
[deps]
source_file="res://textures/{f}"
[params]
compress/mode=2
compress/high_quality=false
compress/normal_map={n}
mipmaps/generate=true
roughness/mode=0
process/size_limit=0
detect_3d/compress_to=0
"""
os.makedirs(CACHE, exist_ok=True); os.makedirs(OUT, exist_ok=True)
for name, (scan, k) in SETS.items():
    z = os.path.join(CACHE, f"{scan}_{k}K.zip")
    if not os.path.exists(z):
        rq = urllib.request.Request(f"https://ambientcg.com/get?file={scan}_{k}K-JPG.zip", headers={"User-Agent": "Mozilla/5.0"}); data = urllib.request.urlopen(rq, timeout=120).read(); open(z, "wb").write(data)
    with zipfile.ZipFile(z) as a:
        def take(kind):
            n = f"{scan}_{k}K-JPG_{kind}.jpg"
            if n not in a.namelist(): return None
            p = os.path.join(CACHE, n); open(p, "wb").write(a.read(n)); return p
        col, nrm, rough, metal, disp = (take(x) for x in ("Color", "NormalGL", "Roughness", "Metalness", "Displacement"))
    size = f"{k * 1024}x{k * 1024}!"; blank = ["-size", size[:-1], "xc:black"]
    subprocess.run(["magick", col, "-resize", size, "-quality", "90", f"{OUT}/{name}_col.jpg"], check=True)
    subprocess.run(["magick", nrm, "-resize", size, "-quality", "92", f"{OUT}/{name}_nrm.jpg"], check=True)
    chan = lambda p, grey: (["(", p, "-colorspace", "Gray", "-resize", size, ")"] if p else ["(", "-size", size[:-1], f"xc:gray({grey}%)", ")"])
    subprocess.run(["magick", *chan(disp, 50), *chan(rough, 50), *chan(metal, 0), "-set", "colorspace", "sRGB", "-combine", "-quality", "92", f"{OUT}/{name}_orm.jpg"], check=True)
    for s in ("col", "nrm", "orm"):
        if not os.path.exists(f"{OUT}/{name}_{s}.jpg.import"): open(f"{OUT}/{name}_{s}.jpg.import", "w").write(IMPORT.format(f=f"{name}_{s}.jpg", n=1 if s == "nrm" else 2))
    print(name, scan)
open(f"{OUT}/CREDITS.txt", "w").write("Scanned materials from ambientCG (https://ambientcg.com), released under CC0 1.0.\n" + "".join(f"{n}: {s}\n" for n, (s, _) in SETS.items()))
