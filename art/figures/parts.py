"""Clothes as separate pieces that mix. usage: blender -b -P parts.py -- PIECE...   (names: PIECES below) then light.py with PIECE=1 for each.
Every piece is one of the approved figures' recipes run on one and the same body, with everything that is not the piece hidden. Cloth that can be dyed is made a neutral grey and marked with "own": 1 the piece's main colour, 2 its straps."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cast3 import *
import cast,cast2,kit2,cast3 as C   # after the names, one of which is a C of their own
GREY="8f8f8b"; DARK="6b6b68"; BODY=dict(gender=1,age=.6,muscle=.55,weight=.48,race=dict(caucasian=.75,asian=.25)); OWN={}
_fig,_cloth=C.Fig,C.cloth
def same_body(macro,skn,hair,brow,targets=(),**st): return _fig(BODY,"middleage_caucasian_male",None,"eyebrow001",hands=st.get("hands",True),down=31,turn=0)
def dyed(name,col,*a,**k):
    o=OWN.get(name); m=_cloth(name,{1:GREY,2:GREY,-1:DARK,-2:DARK}.get(o,col),*a,**k)
    if o: m["own"]=abs(o)
    return m
C.Fig=same_body; C.cloth=dyed
def tagged(name,tag):
    f=getattr(C,name)
    def g(*a,**k):
        was=set(o.name for o in bpy.data.objects); r=f(*a,**k)
        for o in bpy.data.objects:
            if o.name not in was and "part" not in o: o["part"]=tag
        return r
    setattr(C,name,g); globals()[name]=g
for n,t in (("boots","boots"),("mag","boots"),("greave","boots"),("toecap","boots"),("glove","none"),("wrist","none"),("harness","gear"),("pouch","gear"),("sling","gear"),("scarf","neck"),("respirator","face"),("earpiece","none"),("skullcap","hat"),("label","top"),("frame3","top")): tagged(n,t)
for m in (cast2,kit2,cast): 
    for n in ("mag","skullcap","glove"):
        if hasattr(m,n): setattr(m,n,getattr(C,n))
def kind(o,z,nz):
    P=[o.matrix_world@Vector(c) for c in o.bound_box]; lo,hi=min(p.z for p in P),max(p.z for p in P); c=(lo+hi)/2; k=o.name.split(".")[0]
    if o.get("part"): return o["part"]
    if k in("jacket","coat","cloak","shell"): return "top" if c>z-.25 else "legs"
    if k=="coverall": return "base"
    if lo>nz+.05: return "hat"
    return "legs" if c<z-.2 else "top"
def take(f,want,base=None):
    """Hides all but one piece. base: which half of the overalls goes with it, "up", "down" or neither."""
    z=f.j("pelvis").z+.1; nz=f.neckplane()[0].z; bpy.context.view_layer.update()
    arms=[(f.j("lowerarm_"+q),f.j("hand_"+q),f.j("thigh_"+q)) for q in "lr"]
    def sleeve(c):
        """Whether a bit of the overalls is round a forearm or a hand: those hang below the waist, and belong to the top all the same."""
        for e,h,t in arms:
            d=h-e; k=max(0,min(1.5,(c-e).dot(d)/d.dot(d)))
            if (c-e-d*k).length<.12 and abs(c.x)>(abs(t.x)+abs((e+d*k).x))/2+.01: return True
        return False
    for o in list(bpy.data.objects):
        if o.type!="MESH": continue
        k="body" if o.name.startswith("Human") or o==f.body or o==f.cut else kind(o,z,nz)
        if k=="base" and base:
            if base=="up": waist=dyed("waist",DARK,.05,.7,.85,dirt=.3); waist["own"]=2; around(On(o),(0,0,z-.012),UP,[(-.034,.002),(-.028,.011),(.026,.011),(.03,.002)],waist,.004,ease=6)["part"]="top"   # a band over the join with the trousers
            bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.bisect_plane(bm,geom=[*bm.verts,*bm.edges,*bm.faces],plane_co=(0,0,z-(.022 if base=="up" else .029)),plane_no=(0,0,1)); bm.to_mesh(o.data); bm.free()   # a clean line, not the edges of whole triangles
            if base!="up":   # the trousers go on up behind the top, drawn in a little, so that no light shows between them
                nn=[(v,v.normal.copy()) for v in o.data.vertices if v.co.z>z-.029+1e-5]
                for v,n_ in nn: v.co-=Vector((n_.x,n_.y,0))*.007
            cutout(o,(lambda c:c.z<z-.022 and not sleeve(c)) if base=="up" else (lambda c:c.z>z+.02 or sleeve(c))); continue
        if k not in want: o.hide_render=True
    return f
V1=dict(v0=1,vs1=-1); CIV=(GREY,GREY,GREY,GREY)
def civ(top,own,kit=(),want=("top",),base=None): OWN.clear(); OWN.update(own); return take(C.civ3(1,.6,"","","",C_,top,CIV,kit),want,base)
def recipe(fn,own,want,base=None): OWN.clear(); OWN.update(own); return take(fn(),want,base)
CREW=dict(faded=1,fseam=-1,canvas=2)
def coveralls(own,want):   # the crew's, for gear to be made on
    return recipe(C.crew3,own,want)
def host(top):
    """A body dressed in a coverall, a jacket or a coat, for gear that has to lie on it; the clothes are hidden afterwards."""
    OWN.clear(); f=C.crew3() if top=="coverall" else C.civ3(1,.6,"","","",C_,top,CIV,()); z,n0,S,y=trunk(f); [o.__setitem__("part","none") for o in bpy.data.objects if o.type=="MESH"]; on=On(*[o for o in bpy.data.objects if o.type=="MESH" and o.name.split(".")[0] in("coverall","jacket","coat","quilt")]); return f,on,z,n0,S,y
def gear(kind_,top):
    f,on,z,n0,S,y=host(top); M=C.M_; web=_cloth("gw",GREY,.05,.7,.85,dirt=.3); web["own"]=1; dk=_cloth("gd",DARK,.05,.7,.85,dirt=.3); dk["own"]=1; low=z-(.05 if top=="jacket" else .02); w=.058 if top=="coverall" else .04; belt=(.02,.76,.0125) if top=="coat" else (0,.6,.007) if top=="coverall" else (0,.55,.003)   # over the belt, and the straps, that some tops have themselves
    if kind_=="1": C.harness(f,on,z,web,M["alu"],legs=False,belt=belt,w=w); [C.pouch(on,low,x,web,w,h,d) for x,w,h,d in ((-.17,.07,.12,.04),(.17,.05,.09,.03))]
    if kind_=="2":
        C.sling(f,("coverall","jacket","coat","quilt"),(.105,y,S.z+.06),(-.185,y,z-.05),.038,web); p=on.ray((0,.0,z-.1),(-1,0,0))[0]; bm_=_cloth("gb",GREY,.07,.8,.92,dirt=.6); bm_["own"]=1; box(p+Vector((-.05,.02,-.05)),(.09,.26,.2),bm_,.028); box(p+Vector((-.058,.02,.02)),(.09,.268,.08),bm_,.022); [box(p+Vector((-.104,.02+k,-.02)),(.004,.022,.1),dk,.001) for k in (-.07,.07)]
    if kind_ in "34":
        C.harness(f,on,z,web,M["alu"],x=.103 if top=="coverall" else .115,legs=False,belt=belt,w=w)
        if kind_=="3":
            for x in (-.095,-.032,.032,.095): p,_=on.ray((x,-1,z+.16),(0,1,0)); box(p+Vector((0,-.02,0)),(.056,.036,.11),web,.009); box(p+Vector((0,-.022,.036)),(.059,.039,.044),dk,.008); box(p+Vector((0,-.043,.02)),(.014,.002,.03),dk,.0006)
        else:
            [C.pouch(on,low,x,web,w,h,d) for x,w,h,d in ((-.17,.09,.14,.05),(.17,.09,.14,.05),(-.1,.06,.1,.035))]
            p=on.ray((0,-.06,z-.02),(1,0,0))[0];   # from within, as a sleeve hangs outside
            bar(p+Vector((.03,-.02,.02)),p+Vector((.03,-.02,-.2)),.022,.014,M["gun"],.004); box(p+Vector((.03,-.02,-.21)),(.03,.05,.04),M["blu"],.006); p,_=on.ray((.1,-1,S.z-.14),(0,1,0)); lathe([(0,.013),(.1,.013),(.105,.017),(.125,.017),(.127,.013),(.127,0)],p+Vector((0,-.022,-.06)),UP,M["gun"],24)
    for o in bpy.data.objects:
        if o.type=="MESH" and o.get("part")=="none": o.hide_render=True
    return f
def hat(kit,keep,own=None): return civ("coverall",own or {},kit,keep)
PIECES={
 "top0":lambda:recipe(C.crew3,CREW,("top",),"up"),
 "top1":lambda:civ("jacket",{**V1,"v2":2}), "top2":lambda:civ("vest",{**V1,"v2":2}),
 "top3":lambda:civ("cloak",dict(v2=1,v0=2,vs1=-2),want=("top","neck")), "top4":lambda:civ("coat",{**V1,"v3":2}), "top5":lambda:civ("robe",{**V1,"v2":2}),
 "top6":lambda:civ("smock",{**V1,"v3":2},("belt",)), "top10":lambda:civ("coverall",{**V1,"v3":2},("harness",),("top","gear"),"up"),
 "top8":lambda:recipe(C.docker3,dict(duck=1,dseam=-1,web=2),("top","gear"),"up"), "top9":lambda:recipe(C.guard3,dict(uni=1,useam=-1,cordura=2),("top",),"up"),
 "top7":lambda:poncho(), "top11":lambda:civ("coat",{**V1,"v3":2},("belt",)),
 "legs0":lambda:recipe(C.crew3,CREW,("legs",),"down"), "legs1":lambda:civ("jacket",dict(v1=1,vs2=-1,web=2),("knees",),("legs",),"down"), "legs2":lambda:recipe(C.guard3,dict(uni=1,useam=-1,hard=2,web=2),("legs",),"down"),
 "boots0":lambda:recipe(C.crew3,dict(blk3=1),("boots",)), "boots1":lambda:civ("jacket",dict(lea3=1),("tan",),("boots",)), "boots2":lambda:armoured(),
 **{f"gear{k}{h}":(lambda k=k,t=t:gear(k,t)) for k in "1234" for h,t in (("a","coverall"),("b","jacket"),("c","coat"))},
 "neck1":lambda:civ("jacket",dict(v2=1),("scarf",),("neck",)), "neck2":lambda:lanyard(), "face1":lambda:hat(("mask",),("face",)),
 "hat1":lambda:hat(("goggles",),("hat",)), "hat2":lambda:recipe(C.medic3,{},("hat",)), "hat3":lambda:recipe(C.docker3,{},("hat",)), "hat4":lambda:hat(("hood",),("hat",),dict(v0=1,vs1=-1)), "hat5":lambda:recipe(C.guard3,{},("hat",)),
}
def poncho():
    OWN.clear(); OWN.update(dict(v2=1,v0=2,vs1=-2)); old=C.cloak; C.cloak=lambda obs,f,z1,mat,**k:old(obs,f,z1-.1,mat,**{**k,"slant":.0,"folds":15,"fold":.013})
    try: return take(C.civ3(1,.6,"","","",C_,"cloak",CIV,()),("top","neck"))
    finally: C.cloak=old
def armoured():
    OWN.clear(); f=C.crew3(); [o.__setitem__("part","none") for o in bpy.data.objects if o.type=="MESH"]; M=C.M_; b=_cloth("bb",GREY,.36,.6,.75,"leather",.55); b["own"]=1; C.mag(f,b,M["web"],M["alu"]); C.toecap(f,M["gun"]); C.greave(f,M["gun"],M["dk"]); return take(f,("boots",))
def lanyard():
    f,on,z,n0,S,y=host("jacket"); M=C.M_; [strap(on,[(q*a,b,c) for a,b,c in ((.075,-.5,n0.z-.03),(.05,-.5,S.z-.08),(.006,-.5,S.z-.2))],.009,M["olive"],.0018,.003,ray=(0,1,0)) for q in (-1,1)]; p,_=on.ray((0,-1,S.z-.24),(0,1,0)); box(p+Vector((0,-.012,0)),(.06,.006,.085),M["gun"],.003); box(p+Vector((0,-.0155,.012)),(.05,.001,.045),M["white"],.0004)
    for o in bpy.data.objects:
        if o.type=="MESH" and o.get("part")=="none": o.hide_render=True
    return f
if __name__=="__main__":
    for n in sys.argv[sys.argv.index("--")+1:]:
        f=PIECES[n](); keep=[o for o in bpy.data.objects if o.type=="MESH" and not o.hide_render]; print("PIECE",n,len(keep),"objects:",sorted({o.name.split(".")[0] for o in keep}),"materials:",sorted({(m.name.split(".")[0],m.get("own",0)) for o in keep for m in o.data.materials if m}),flush=True)
        bpy.ops.wm.save_as_mainfile(filepath=W+"pc_"+n+".blend")
