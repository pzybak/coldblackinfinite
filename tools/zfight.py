#!/usr/bin/env python3
"""Marks where surfaces fight for the same depth, from the pictures a shot run with CBI_ZFIGHT=1 writes: NAME.za.png and NAME.zc.png with the camera's near plane where it is,
NAME.zb.png between them with it moved. No pixel moves when only the near plane does, but coplanar faces swap: a pixel counts where the middle picture differs and the first and last agree,
so animation (shaders keep their own time) is left out. Writes NAME.zf.png, the pixels in red over a dimmed picture, and prints how many. Usage: tools/zfight.py DIR"""
import sys, glob
from PIL import Image, ImageChops
def moved(x, y, t=24): return ImageChops.difference(x, y).convert("L").point(lambda v: 255 if v > t else 0)
for a in sorted(glob.glob(f"{sys.argv[1]}/*.za.png")):
    A, B, C = (Image.open(a.replace(".za.", f".z{k}.")).convert("RGB") for k in "abc")
    d = ImageChops.multiply(moved(A, B), ImageChops.invert(moved(A, C, 10)))
    n = sum(1 for v in d.get_flattened_data() if v) if hasattr(d, "get_flattened_data") else sum(1 for v in d.getdata() if v)
    out = Image.blend(A, Image.new("RGB", A.size), 0.55); out.paste(Image.new("RGB", A.size, (255, 40, 40)), mask=d)
    out.save(a.replace(".za.png", ".zf.png")); print(f"{a.split('/')[-1][:-7]}: {n} pixels ({100 * n / (A.size[0] * A.size[1]):.2f}%)")
