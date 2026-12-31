"""Heads, hair, beards and hands that go with any clothes. usage: blender -b -P heads.py -- OUTDIR
All heads are the same base mesh in other shapes, so one layout of texture serves them all, and hair and hats made on the first head are carried to the others by a plain transform (heads.json).
Every head has two more shapes, "old" and "fat", for the sliders. Skin and hair textures are divided by their own mean colour (0.5 is the mean), so the game sets the colour. Colours at the corners: red where a beard grows, green the lips, blue the scalp, alpha wherever the sheets have cropped hair of their own."""
import sys,os,json; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from hum import *
import bmesh,numpy as np
OUT=sys.argv[sys.argv.index("--")+1]; T=OUT+"/textures"; os.makedirs(T,exist_ok=True); t0=time.time()
C_,A_,F_=dict(caucasian=1),dict(asian=1),dict(african=1); CANON=dict(gender=1,muscle=.55,weight=.48,race=dict(caucasian=.75,asian=.25))
HEADS=[(CANON,"caucasian_male",()),(dict(gender=0,muscle=.5,weight=.5,race=A_),"asian_female",()),(dict(gender=1,muscle=.5,weight=.6,race=F_),"african_male",()),(dict(gender=0,muscle=.5,weight=.6,race=C_),"caucasian_female",(("nose-hump-incr",.4),("chin-width-incr",.5))),
 (dict(gender=0,muscle=.5,weight=.5,race=F_),"african_female",()),(dict(gender=1,muscle=.5,weight=.5,race=A_),"asian_male",()),(dict(gender=1,muscle=.5,weight=.6,race=A_),"asian_male",(("chin-width-incr",.6),("nose-scale-horiz-incr",.5))),(dict(gender=0,muscle=.5,weight=.45,race=C_),"caucasian_female",()),
 (dict(gender=0,muscle=.5,weight=.6,race=F_),"african_female",(("mouth-scale-horiz-incr",.4),("chin-height-incr",.4))),(dict(gender=1,muscle=.7,weight=.5,race=C_),"caucasian_male",(("chin-prominent-incr",.4),)),(dict(gender=1,muscle=.6,weight=.6,race=dict(caucasian=.7,african=.3)),"caucasian_male",(("nose-hump-incr",.4),)),(dict(gender=1,muscle=.6,weight=.5,race=dict(caucasian=.4,african=.6)),"african_male",())]
HAIR=["short02","bob02","short01","ponytail01","afro01","short04"]; BROWS=["eyebrow009","eyebrow001","eyebrow007"]; EYES=["brown","brownlight","green","bluegreen","blue","grey"]; YOUNG,OLD=.5,.85
def say(*a): print("HEAD",round(time.time()-t0,1),*a,flush=True)
def co(o):
    me=o.data; a=np.empty(len(me.vertices)*3); ks=me.shape_keys
    if not ks: me.vertices.foreach_get("co",a); return a.reshape(-1,3)@np.array(o.matrix_world.to_3x3()).T+np.array(o.matrix_world.translation)
    b=np.empty_like(a); ks.key_blocks[0].data.foreach_get("co",b); r=b.copy()
    for k in ks.key_blocks[1:]: k.data.foreach_get("co",a); r+=k.value*(a-b)
    return r.reshape(-1,3)@np.array(o.matrix_world.to_3x3()).T+np.array(o.matrix_world.translation)
def make(m,age,fat=0,targets=(),hair=()):
    """A bare head's worth: where everything of it is, and the joints."""
    clear(); g=dict(m); g["weight"]=min(1,g["weight"]+fat); b=human(age=age,targets=targets,**g); P={}
    for k,kind,n,t in [("eyes","eyes","high-poly","Eyes"),("lashes","eyelashes","eyelashes02","Eyelashes")]+[(f"brows{i}","eyebrows",n,"Eyebrows") for i,n in enumerate(BROWS)]+[(f"hair{i}","hair",n,"Hair") for i,n in enumerate(HAIR) if hair]: P[k]=asset(b,kind,n,t,0)
    rig=HumanService.add_builtin_rig(b,"game_engine"); bpy.context.view_layer.update(); J={p.name:np.array(rig.matrix_world@p.head) for p in rig.pose.bones}; P["skin"]=b; return P,{k:co(o) for k,o in P.items()},J
def polys(o): return [tuple(p.vertices) for p in o.data.polygons]
def uvs(o): l=o.data.uv_layers.active.data; return [[tuple(l[i].uv) for i in p.loop_indices] for p in o.data.polygons]
def image(o):
    for m in o.data.materials:
        for n in [x for x in m.node_tree.nodes]+[y for x in m.node_tree.nodes if x.type=="GROUP" and x.node_tree for y in x.node_tree.nodes]:
            if n.type=="TEX_IMAGE" and n.image and not any(k in n.image.filepath.lower() for k in("normal","bump","rough","spec","gloss")): return n.image
def save(a,f):
    h,w=a.shape[:2]; d=bpy.data.images.new("t",w,h,alpha=a.shape[2]==4 and f.endswith("png")); d.colorspace_settings.name="Non-Color"; d.alpha_mode="STRAIGHT"; x=np.ones((h,w,4),np.float32); x[...,:a.shape[2]]=a; d.pixels.foreach_set(x.ravel()); d.filepath_raw=f"{T}/{f}"; d.file_format="PNG" if f.endswith("png") else "JPEG"; bpy.context.scene.render.image_settings.quality=90; d.save(); bpy.data.images.remove(d)
def load(im,box=None,size=None):
    w,h=im.size; a=np.empty(w*h*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(h,w,4)
    if box: a=a[int(box[1]*h):int(box[3]*h),int(box[0]*w):int(box[2]*w)]
    if size: d=bpy.data.images.new("r",a.shape[1],a.shape[0],alpha=True); d.pixels.foreach_set(a.ravel()); d.scale(size,size); b=np.empty(size*size*4,np.float32); d.pixels.foreach_get(b); a=b.reshape(size,size,4); bpy.data.images.remove(d)
    return a.copy()
def even(a,known):
    """Divided by its mean, which becomes 0.5. In linear light, kept as sRGB."""
    lin=np.where(a[...,:3]<=.04045,a[...,:3]/12.92,((a[...,:3]+.055)/1.055)**2.4); m=np.maximum(np.median(lin[known],0),1e-4); r=np.clip(lin/m*.214,0,1); a[...,:3]=np.where(r<=.0031308,r*12.92,1.055*r**(1/2.4)-.055); return a
# ---- the first head: joints, scale, and which part of the base mesh is wanted
P,X,J0=make(CANON,.6); eyez=X["eyes"][:,2].mean(); K=1.65/eyez; FLIP=np.array([[-1,0,0],[0,-1,0],[0,0,1]])*K; b=P["skin"]; N=len(b.data.vertices); G={g.index:g.name for g in b.vertex_groups}; W=[{G[g.group]:g.weight for g in v.groups} for v in b.data.vertices]
body=np.array(["body" in w for w in W]); neck=np.array([w.get("neck_01",0)+w.get("head",0) for w in W]); chest_=np.array([w.get("spine_03",0)+w.get("clavicle_l",0)+w.get("clavicle_r",0) for w in W]); hand=np.array([sum(v for k,v in w.items() if k.split("_")[0] in("hand","thumb","index","middle","ring","pinky")) for w in W])
FA=polys(b); UV=uvs(b); keep=body&((neck>.5)|((neck>.02)|(chest_>.3))&(X["skin"][:,2]>J0["neck_01"][2]-.06)&(np.abs(X["skin"][:,0])<.078)); HF=[i for i,f in enumerate(FA) if all(keep[v] for v in f)]
q=np.array([p for i in HF for p in UV[i]]); BOX=(max(0,q[:,0].min()-.004),max(0,q[:,1].min()-.004),min(1,q[:,0].max()+.004),min(1,q[:,1].max()+.004)); say("head faces",len(HF),"texture box",[round(x,3) for x in BOX])
def moved(targets):   # which corners a shape of the base moves: how the lips and the jaw are found
    clear(); a=co(human(1,.6,.5,.5,C_)); clear(); c=co(human(1,.6,.5,.5,C_,targets=targets)); d=np.linalg.norm(c-a,axis=1); return d/d.max()
lips=np.clip(np.maximum(moved((("mouth-lowerlip-volume-incr",1),)),moved((("mouth-upperlip-volume-incr",1),)))*2.2-.25,0,1); nose=moved((("nose-scale-horiz-incr",1),))
def marks(x,e,J):
    """Where the beard and the scalp are on a head: x its corners, e the middle of its eyes."""
    m=x[(lips>.5)&body]; mz,my=m[:,2].mean(),m[:,1].min(); n=x[(nose>.5)&body]; nz=n[:,2].min(); s=lambda v,a,b:np.clip((v-a)/(b-a),0,1); r=x-e; ye=e[1]+.071; ze=e[2]-.05; ear=(x[:,1]>ye)&(x[:,2]>ze); mc=np.abs(m[:,0]).max(); u=np.clip((x[:,1]-(my+.012))/(ye-my-.012),0,1.1)*(np.abs(x[:,0])>mc*.9)   # u goes from the corner of the mouth (0) to the front of the ear (1)
    ch=mz+.014; k_=s(u,.62,.97); top=np.where(np.abs(x[:,0])>mc*.9,ch+(nz+.002-ch)*(1-s(u,0,.25))+(e[2]-.008-ch)*k_*k_,nz+.002); front=s(ye+.004-x[:,1],0,.008)*(~ear); low=s(x[:,2],J["neck_01"][2]+.028,J["neck_01"][2]+.05); cheek=s(np.hypot(np.abs(x[:,0])-.046,(x[:,2]-(mz+.026))*1.1),.012,.026)
    front=np.maximum(front,s(ze-x[:,2],0,.012)*s(ye+.022-x[:,1],0,.02)*(~ear)); beard=s(top-x[:,2],0,.01)*front*low*(1-lips)*np.maximum(cheek,s(mz+.004-x[:,2],0,.012)); global LONG; LONG=(.3+.7*s(mz+.006-x[:,2],0,.03))*(1-.75*s(u,.35,.9)); hair_=s(r[:,2]-.055+np.clip(r[:,1]-.03,0,.09)*1.05,0,.02); global CROP; CROP=s(r[:,2]-.03+np.clip(r[:,1]-.03,0,.09)*1.35,0,.02); return beard,hair_   # CROP: wherever the sheets themselves have hair, down to the nape and the temples
BON=["hips","spine","chest","neck","head"]+[f"{a}_{s}" for s in "lr" for a in("arm","fore","hand","thigh","shin","foot")]; TW=[(1. if w.get("head",0)>.5 else w.get("head",0),w.get("neck_01",0)) for w in W]
def put(n,co_,faces,uv,keys={},col=None,wt=None):
    me=bpy.data.meshes.new(n); me.from_pydata([tuple(v) for v in co_],[],faces); l=me.uv_layers.new(name="UVMap").data; i=0
    for u in uv:
        for c in u: l[i].uv=c; i+=1
    o=bpy.data.objects.new(n,me); bpy.context.scene.collection.objects.link(o); [setattr(p,"use_smooth",True) for p in me.polygons]; m=bpy.data.materials.new("fig_"+n); me.materials.append(m)
    if col is not None: c=me.color_attributes.new("Col","FLOAT_COLOR","POINT"); c.data.foreach_set("color",np.concatenate([col,np.ones((len(col),4-col.shape[1]))],1).astype(np.float32).ravel()); me.color_attributes.active_color=c
    if keys:
        o.shape_key_add(name="Basis")
        for k,v in keys.items(): s=o.shape_key_add(name=k,from_mix=False); s.data.foreach_set("co",np.asarray(v,np.float32).ravel())
    gs=[o.vertex_groups.new(name=x) for x in BON]
    for i in range(len(co_)):
        for j,w in (wt[i] if wt else [(BON.index("head"),1.)]):
            if w>.01: gs[j].add([i],float(w),"REPLACE")
    return o
def sub(co_,faces,uv,use):
    ids=sorted({v for i in use for v in faces[i]}); at={v:k for k,v in enumerate(ids)}; return ids,[tuple(at[v] for v in faces[i]) for i in use],[uv[i] for i in use]
def export(obs,name):
    ad=bpy.data.armatures.new("rig"); A=bpy.data.objects.new("rig",ad); bpy.context.scene.collection.objects.link(A); bpy.ops.object.select_all(action="DESELECT"); bpy.context.view_layer.objects.active=A; A.select_set(True); bpy.ops.object.mode_set(mode="EDIT"); par=dict(spine="hips",chest="spine",neck="chest",head="neck")
    for n in BON: s=n[-2:] if n[-2] =="_" else ""; k=n[:-2] if s else n; j=JB[n]; e=ad.edit_bones.new(n); e.head=Vector(j); e.tail=e.head+Vector((0,0,.08)); e.roll=0; p=par.get(k) or {"arm":"chest","fore":"arm"+s,"hand":"fore"+s,"thigh":"hips","shin":"thigh"+s,"foot":"shin"+s}.get(k); e.parent=ad.edit_bones[p] if p else None
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in obs: o.parent=A; o.modifiers.new("a","ARMATURE").object=A
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in obs+[A]]; bpy.ops.export_scene.gltf(filepath=f"{OUT}/{name}.glb",export_format="GLB",use_selection=True,export_yup=True,export_animations=False,export_skins=True,export_morph=True,export_morph_normal=True,export_vertex_color="ACTIVE",export_tangents=False)
    say("OUT",name,{o.name:sum(len(p.vertices)-2 for p in o.data.polygons) for o in obs},os.path.getsize(f"{OUT}/{name}.glb")//1024,"KB")
# ---- the skeleton is the one the clothes were made on, as they left it: read back from a piece
import struct
def bones_of(f):
    d=open(f,"rb").read(); n=struct.unpack("<I",d[12:16])[0]; g=json.loads(d[20:20+n]); R={}; par={c:i for i,x in enumerate(g["nodes"]) for c in x.get("children",[])}
    def at(i): t=np.array(g["nodes"][i].get("translation",[0,0,0]),float); return t+(at(par[i]) if i in par else 0)
    for i,x in enumerate(g["nodes"]):
        if x.get("name") in BON: a=at(i); R[x["name"]]=(a[0],-a[2],a[1])
    return R
JB=bones_of(OUT+"/wr_top0.glb"); NK=np.array(JB["neck"]); say("neck",NK.round(3),"unposed",(FLIP@J0["neck_01"]).round(3))
fit={}; ref=None; box_uv=lambda U:[[((u-BOX[0])/(BOX[2]-BOX[0]),(v-BOX[1])/(BOX[3]-BOX[1])) for u,v in f] for f in U]
for hi,(m,kind,tg) in enumerate([] if "hands" in sys.argv else HEADS):
    # the shapes first, as numbers; then the scene is emptied and the head put together
    V={}
    for k,(age,fat) in dict(old=(OLD,0),fat=(YOUNG,.42),base=(YOUNG,0)).items(): P,X,J=make(m,age,fat,tg,hi==0 and k=="base"); V[k]=(X,J)
    X,J=V["base"]; e=X["eyes"].mean(0); place0=lambda x,j:(x-j["neck_01"])@FLIP.T+NK; ep=place0(e[None],J)[0]
    def place(x,j):   # a skull a little wider over the ears and fuller behind than the base mesh has it; hair goes the same way
        x=place0(x,j).copy(); r=x-ep; st=lambda v,a,b:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1)); x[:,0]*=1+.035*st(r[:,2],.0,.06); x[:,1]-=.007*st(-r[:,1],.1,.16)*st(r[:,2],-.03,.03)*(1-st(r[:,2],.07,.11)); return x
    SH={k:{n:place(x,j) for n,x in v.items()} for k,(v,j) in V.items()}; beard,scalp=marks(X["skin"],e,J)
    k=np.clip((SH["base"]["skin"][:,2]-1.5)/.045,0,1)[:,None]; SH["fat"]["skin"]=SH["base"]["skin"]+(SH["fat"]["skin"]-SH["base"]["skin"])*k*k*(3-2*k)   # a heavy neck stays as it was under the collar, or it comes through the back of it
    q=np.clip((1.568-SH["base"]["skin"][:,2])/.03,0,1); c=SH["base"]["skin"][:,:2]; mid=c[q>0].mean(0); r=c-mid; r/=np.maximum(np.linalg.norm(r,axis=1,keepdims=True),1e-6)   # and any neck is a little slimmer where the collar covers it
    for k in SH: SH[k]["skin"][:,:2]-=r*(q*q*(3-2*q))[:,None]*.006
    geo={n:(polys(P[n]),uvs(P[n])) for n in P}; hairs=[(n,geo[n],SH["base"][n],image(P[n]).filepath) for n in P if n.startswith("hair")]; imgs={n:image(P[n]) for n in P if n!="skin"}
    if hi==0:
        for i in range(3): save(load(imgs[f"brows{i}"],size=256),f"brows{i}.png")
        save(load(imgs["lashes"],size=256),"lashes.png")
        for i,(n,_,_,f) in enumerate(hairs): a=load(bpy.data.images.load(f),size=1024); save(even(a,a[...,3]>.5),f"hair{i}.png")
        for i,n in enumerate(EYES): a=load(bpy.data.images.load(f"{S}eyes/materials/{n}_eye.png"),size=256); g=a[...,:3].mean(2,keepdims=True); a[...,:3]=((g+(a[...,:3]-g)*.5)*[1.04,.98,.92] if i<2 else a[...,:3])*np.where(g>.5,.82,.8 if i<2 else .95); save(a,f"eyes{i}.png")
    clear(); ids,F,U=sub(None,*geo["skin"],HF); col=np.stack([beard,lips,scalp,CROP],1)[ids]; wt=[[(BON.index("head"),TW[i][0]),(BON.index("neck"),max(0,1-TW[i][0]))] if neck[i]>.3 else [(BON.index("neck"),neck[i]),(BON.index("chest"),1-neck[i])] for i in ids]
    B=SH["base"]; obs=[put("skin",B["skin"][ids],F,box_uv(U),{k:SH[k]["skin"][ids] for k in("old","fat")},col,wt)]
    for n in ["eyes","lashes","brows0","brows1","brows2"]: obs.append(put(n,B[n],*geo[n],{k:SH[k][n] for k in("old","fat")}))
    # the beard: the skin where it grows, eight times over; the shapes "short" and "full" are how far each stands out, green the layer
    BF=[k for k,i in enumerate(HF) if max(beard[v] for v in FA[i])>.05]; iv,bf,bu=sub(None,F,box_uv(U),BF); n=len(iv); L=8; src=[ids[i] for i in iv]
    # which way the hairs stand: out from the skin, evened over the whole beard, so that nothing tears at the lips
    x=B["skin"][src]; no=np.zeros((n,3)); near=[set() for _ in range(n)]
    for f in bf:
        for i,v in enumerate(f): a,c=x[f[i-1]]-x[v],x[f[(i+1)%len(f)]]-x[v]; no[v]+=np.cross(c,a); near[v]|=set(f)-{v}
    near=[sorted(q) for q in near]; even_=lambda a,k:a if k==0 else even_(.4*a+.6*np.array([a[q].mean(0) for q in near]),k-1); no/=np.maximum(np.linalg.norm(no,axis=1,keepdims=True),1e-9); mid=ep-[0,.085,.06]; no*=np.sign((no*(x-mid)).sum(1,keepdims=True)); no=even_(no,14); no/=np.maximum(np.linalg.norm(no,axis=1,keepdims=True),1e-9); th=even_((beard*LONG)[src],3)*np.clip(even_(beard[src],2)*1.6,0,1); fr=(np.arange(L)+1)/L; dn=np.array([0,0,-1.])
    grow=lambda out,down:np.concatenate([x+(no*(out*f)+dn*(down*f*f))*th[:,None]+no*.0004*(j+1) for j,f in enumerate(fr)])
    o=put("beard",np.tile(B["skin"][src],(L,1)),[tuple(v+n*j for v in f) for j in range(L) for f in bf],bu*L,{**{k:np.tile(SH[k]["skin"][src],(L,1)) for k in("old","fat")},"short":grow(.0075,.002),"full":grow(.019,.026)},np.concatenate([np.stack([beard[src],np.full(n,(j+1)/L),np.zeros(n)],1) for j in range(L)])); obs.append(o)
    export(obs,f"head{hi}"); s=(scalp>.5)&body&(neck>.5)
    if hi==0:
        ref=B["skin"][s]; use=s; clear()
        for i,(n,g,x,_) in enumerate(hairs): clear(); export([put("hair",x,*g)],f"hair{i}")
    A=np.concatenate([ref,np.ones((len(ref),1))],1); M=np.linalg.lstsq(A,B["skin"][use],rcond=None)[0].T; err=np.linalg.norm(A@M.T-B["skin"][use],axis=1); fit[hi]=M.round(5).tolist(); say(hi,"scalp off by",round(err.mean()*1000,1),"mm, at most",round(err.max()*1000,1))
# ---- bare hands, from the crew figure as it stands
bpy.ops.wm.open_mainfile(filepath=HERE+"/../.cache/figures/crew3.blend"); h=bpy.data.objects["Human"]; im=image(h); [setattr(x,"levels",0) for x in h.modifiers if x.type=="SUBSURF"]; dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(h.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); say("crew skin",len(me.vertices),h.hide_render,[(m.type,m.show_viewport,m.show_render) for m in h.modifiers]); GN={g.index:g.name for g in h.vertex_groups}
hw=[sum(g.weight for g in v.groups if GN[g.group].split("_")[0] in("hand","thumb","index","middle","ring","pinky")) for v in me.vertices]; x=np.array([h.matrix_world@v.co for v in me.vertices])@FLIP.T; hf=[p for p in me.polygons if all(hw[v]>.02 for v in p.vertices)]; ul=me.uv_layers.active.data; hu=[[tuple(ul[i].uv) for i in p.loop_indices] for p in hf]; q=np.array([c for u in hu for c in u]); BX=(max(0,q[:,0].min()-.01),max(0,q[:,1].min()-.01),min(1,q[:,0].max()+.01),min(1,q[:,1].max()+.01))
ids=sorted({v for p in hf for v in p.vertices}); at={v:i for i,v in enumerate(ids)}; sd=["_l" if (x[i][0]>0)==(JB["hand_l"][0]>0) else "_r" for i in ids]; a=load(im,BX,512)[...,:3]; save(even(a,a.max(2)>.05),"hands.jpg")
export([put("skin",x[ids],[tuple(at[v] for v in p.vertices) for p in hf],[[((u-BX[0])/(BX[2]-BX[0]),(v-BX[1])/(BX[3]-BX[1])) for u,v in f] for f in hu],wt=[[(BON.index("hand"+s_),min(1,hw[i])),(BON.index("fore"+s_),1-min(1,hw[i]))] for i,s_ in zip(ids,sd)])],"hands")
# ---- skins: young, middle and old of each kind, only the head's part of the sheet
for kind in sorted({h[1] for h in HEADS} if "hands" not in sys.argv else ()):
    for age in("young","middleage","old"):
        d=f"{S}skins/{age}_{kind}/"; f=[x for x in os.listdir(d) if x.endswith(".png") and "diffuse" in x.lower()] or [x for x in os.listdir(d) if x.endswith((".png",".jpg"))]; a=load(bpy.data.images.load(d+f[0]),BOX,1024)[...,:3]; save(even(a,a.max(2)>.05),f"skin_{kind}_{age}.jpg")
"hands" in sys.argv or json.dump(dict(heads=[dict(skin=h[1],fit=fit[i]) for i,h in enumerate(HEADS)]),open(OUT+"/heads.json","w")); say("done")
