"""Puts the pieces (art/.cache/figures/pieces) into the game: models, sheets, and how Godot is to read the sheets."""
import os,shutil,glob
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..",".."); S=R+"/art/.cache/figures/pieces"; M,T=R+"/client/models/people",R+"/client/textures/people"; os.makedirs(M,exist_ok=True); os.makedirs(T,exist_ok=True); n=0
def put(a,b):
    if os.path.exists(b) and open(a,"rb").read()==open(b,"rb").read(): return 0
    shutil.copyfile(a,b); return 1
for f in glob.glob(S+"/*.glb")+[S+"/heads.json"]: n+=put(f,M+"/"+os.path.basename(f))
for f in glob.glob(S+"/textures/*.[jp][pn]g"):
    b=os.path.basename(f)
    if b.endswith("_glow.jpg"): continue
    n+=put(f,T+"/"+b); i=T+"/"+b+".import"
    if not os.path.exists(i): open(i,"w").write(f'[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[deps]\n\nsource_file="res://textures/people/{b}"\n\n[params]\n\ncompress/mode=2\ncompress/high_quality=false\ncompress/normal_map={1 if "_nrm" in b else 2}\nmipmaps/generate=true\nmipmaps/limit=-1\nroughness/mode=0\nprocess/fix_alpha_border=true\ndetect_3d/compress_to=0\n')
print(n,"files new or changed")
