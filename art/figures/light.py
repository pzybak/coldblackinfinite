"""Makes a figure light enough for the game. usage: blender -b -P light.py -- FIGURE.blend OUTDIR NAME [triangles] [texture size]
With PIECE=1 in the environment it makes one piece of clothing (parts.py): no head and no rough body, and a mask of what can be dyed.
What nobody can see is dropped, whatever lies flat on the cloth (seams, webbing, labels, bolts) is baked into textures, the rest is thinned out and bound to a small skeleton.
The clothes are one mesh with one material; the head and hands, the eyes and the hair stay meshes of their own, so that heads and hair can be changed for others. A rough body of about a thousand triangles casts the shadows and stands in far off.
Every bone's rest turn is none at all, so the game only has to say where a limb points. The figure stands on y = 0 and looks along -z."""
import bpy,bmesh,sys,os,math,time,random
import numpy as np
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
src,out,name,*r=sys.argv[sys.argv.index("--")+1:]; TRIS=int(r[0]) if r else 26000; SIZE=int(r[1]) if len(r)>1 else 2048; SUIT=bool(os.environ.get("SUIT")); PIECE=bool(os.environ.get("PIECE")); EYE=1.65; t0=time.time(); random.seed(1)
def say(*a): print("LIGHT",round(time.time()-t0,1),*a,flush=True)
bpy.ops.wm.open_mainfile(filepath=src); sc=bpy.context.scene; dg=bpy.context.evaluated_depsgraph_get(); rig=next(o for o in bpy.data.objects if o.type=="ARMATURE"); col=bpy.data.objects["col"]
# a poncho is closed all round and the arms hang in it: nothing of the jacket under it is kept, or its sleeves come through and are printed on it
keep=[o for o in bpy.data.objects if o.type=="MESH" and not o.hide_render and not o.name.startswith("fl") and (name!="wr_top7" or o.name.split(".")[0] in("cloak","scarf","collar"))]; own=[o for o in keep if o.name.startswith("Human")]; worn=[o for o in keep if o not in own]
J={b.name:rig.matrix_world@b.head for b in rig.pose.bones}; eyes=next(o for o in bpy.data.objects if "high-poly" in o.name).evaluated_get(dg); ez=np.mean([(eyes.matrix_world@v.co).z for v in eyes.data.vertices]); K=EYE/ez; TURN=Matrix.Scale(K,4)@Matrix.Rotation(math.pi,4,"Z"); say("eyes at",round(ez,3),"scale",round(K,4))
# ---- the bones, and who follows which
BONES=[("hips",None,"pelvis"),("spine","hips","spine_01"),("chest","spine","spine_03"),("neck","chest","neck_01"),("head","neck","head")]+[x for s in "lr" for x in ((f"arm_{s}","chest",f"upperarm_{s}"),(f"fore_{s}",f"arm_{s}",f"lowerarm_{s}"),(f"hand_{s}",f"fore_{s}",f"hand_{s}"),(f"thigh_{s}","hips",f"thigh_{s}"),(f"shin_{s}",f"thigh_{s}",f"calf_{s}"),(f"foot_{s}",f"shin_{s}",f"foot_{s}"))]
def bone(g):
    s=g[-2:] if g[-2:] in("_l","_r") else ""
    for k,v in (("pelvis","hips"),("spine_01","spine"),("spine_02","spine"),("spine_03","chest"),("clavicle","chest"),("neck","neck"),("upperarm","arm"),("lowerarm","fore"),("thigh","thigh"),("calf","shin"),("foot","foot"),("ball","foot")):
        if g.startswith(k): return v+(s if v in("arm","fore","thigh","shin","foot") else "")
    if g=="head": return "head"
    if g.split("_")[0] in("hand","thumb","index","middle","ring","pinky"): return "hand"+s
NB=[b[0] for b in BONES]; W=np.zeros((len(col.data.vertices),len(NB))); G={g.index:bone(g.name) for g in col.vertex_groups}
for v in col.data.vertices:
    for g in v.groups:
        b=G.get(g.group)
        if b: W[v.index,NB.index(b)]+=g.weight
some=W.sum(1)>.2; W[some]/=W[some].sum(1)[:,None]; tris=[t.vertices[:] for t in (col.data.calc_loop_triangles() or col.data.loop_triangles) if all(some[i] for i in t.vertices)]; CV=[col.matrix_world@v.co for v in col.data.vertices]; tree=BVHTree.FromPolygons(CV,tris)
# garments know themselves whom they follow (wear.py, follows); what lies on them follows them
def noted(me,groups):
    """The bones each corner of a garment goes with, as noted when it was cut."""
    g={x.index:bone(x.name[2:]) for x in groups if x.name.startswith("w:")}; w=np.zeros((len(me.vertices),len(NB)))
    for v in me.vertices:
        for e in v.groups:
            if g.get(e.group): w[v.index,NB.index(g[e.group])]+=e.weight
    s=w.sum(1,keepdims=True); return w/np.maximum(s,1e-6),s[:,0]>.2
GP=[];GW=[];GT=[]
for o in bpy.data.objects:
    if o.type=="MESH" and any(x.name.startswith("w:") for x in o.vertex_groups):
        w,ok=noted(o.data,o.vertex_groups); k=len(GP); GP+=[o.matrix_world@v.co for v in o.data.vertices]; GW.append(w); GT+=[tuple(i+k for i in t.vertices) for t in (o.data.calc_loop_triangles() or o.data.loop_triangles) if all(ok[i] for i in t.vertices)]
gtree=BVHTree.FromPolygons(GP,GT) if GT else None; GW=np.concatenate(GW) if GW else None; say("cloth that knows whom it follows",len(GP))
LIMB=[i for i,n_ in enumerate(NB) if n_.split("_")[0] in("arm","fore","hand")]; sides=[]
if gtree:
    al=GW[:,LIMB].sum(1); part_=[[t for t in GT if (al[list(t)].mean()>.5)==q] for q in (False,True)]; sides=[(BVHTree.FromPolygons(GP,t),t) if t else None for t in part_]
def weigh(p,side=None):
    if gtree:
        tr,T_=(gtree,GT) if side is None or not sides[side] else sides[side]; h=tr.find_nearest(p,.05 if side is None else .3)
        if h[2] is not None: return GW[list(T_[h[2]])].mean(0)
    h=tree.find_nearest(p)
    if h[2] is None: say('NO SKIN NEAR',tuple(p)); return np.eye(len(NB))[NB.index('chest')]
    a,b,c=tris[h[2]]; q=h[0]; A,B,C=CV[a],CV[b],CV[c]; n=(B-A).cross(C-A); d=max(n.dot(n),1e-12); u=max(0,(C-B).cross(q-B).dot(n)/d); v=max(0,(A-C).cross(q-C).dot(n)/d); w=max(0,1-u-v); return u*W[a]+v*W[b]+w*W[c]
SOFT=("coverall","jacket","coat","cloak","quilt","glove","collar","scarf","belt","strap","band","patch","tube","boot")
def bake_only(o):
    if name.startswith(("wr_gear","wr_neck")): return False   # there is no cloth of its own under it to bake a strap into
    k=o.name.split(".")[0]; m=o.data.materials[0].name.split(".")[0] if o.data.materials else ""; d=max(o.dimensions)
    if k=="strap" and any(x.type=="SOLIDIFY" and abs(x.thickness)>=.006 for x in o.modifiers): return False   # a thick strap stands too far off the cloth: painted on to it, its edges are torn
    if PIECE and k=="band" and (m=="orgc" or m!="waist" and o.dimensions.x>.28 and o.dimensions.y>.15): return False   # armbands, and sashes round the waist: folds tear a painted one
    return k in("strap","band","bolt","stripe") or m in("white","label") or d<.03 or "seam" in m
def world(o,sub=None):
    for m in o.modifiers:
        if m.type=="SUBSURF" and sub is not None: m.levels=sub
    dg.update(); return bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg)
def put(me,n,mw): o=bpy.data.objects.new(n,me); sc.collection.objects.link(o); me.transform(mw); return o
def join(obs,n):
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active=obs[0]; bpy.ops.object.join(); o=bpy.context.view_layer.objects.active; o.name=n; return o
def isglass(m): return m.name.split(".")[0] in("visor3","shield3","visor") or str(m.get("cbi","")).startswith("glass")
# ---- everything as it was made: what the textures are taken from, and what hides what
def outward(me):
    """Closed things made inside out are turned the right way round."""
    bm=bmesh.new(); bm.from_mesh(me); seen_=set(); bad=[]
    for f in bm.faces:
        if f in seen_: continue
        st=[f]; seen_.add(f); isl=[]; closed=True
        while st:
            g=st.pop(); isl.append(g)
            for e in g.edges:
                if len(e.link_faces)!=2: closed=False
                for k in e.link_faces:
                    if k not in seen_: seen_.add(k); st.append(k)
        if closed:
            c=isl[0].verts[0].co.copy(); vol=0
            for g in isl:
                v=[x.co-c for x in g.verts]
                for i in range(1,len(v)-1): vol+=v[0].dot(v[i].cross(v[i+1]))
            if vol<0: bad+=isl
    if bad: bmesh.ops.reverse_faces(bm,faces=bad); bm.to_mesh(me)
    bm.free(); return len(bad)
HV=[];HF=[];HA=[]; HW=[]; hi=[]; glass=[]; turned=0
ARM=[i for i,n_ in enumerate(NB) if n_.split("_")[0] in("arm","fore","hand")]
def armw(o,me,mw):
    """How far each corner goes with the arms, 0 to 1."""
    if any(x.name.startswith("w:") for x in o.vertex_groups) and len(me.vertices): w,ok=noted(me,o.vertex_groups); return w[:,ARM].sum(1)
    if o.name.startswith("Human"): return np.array([weigh(mw@v.co)[ARM].sum() for v in me.vertices])
    p=[mw@v.co for v in me.vertices]; return np.full(len(p),float(np.mean([weigh(x)[ARM].sum() for x in p[::max(1,len(p)//40)]])>.5) if p else 0.)
def onarm(o,me,mw): return armw(o,me,mw)>.5
AWAY=name.startswith("wr_top") and name not in("wr_top3","wr_top7")
def swing(co,w):
    """Where a corner is with the arms held off the body, as they are while the textures are taken: a sleeve lies in the folds of a coat, and each was printed with the other."""
    co.x+=(1 if co.x>0 else -1)*.14*w*max(0,min(1,(J["upperarm_l"].z-co.z)/.4))
for o in keep:
    me=world(o); turned+=outward(me); mw=o.matrix_world.copy(); g=o.data.materials and isglass(o.data.materials[0])
    if not g and not (o in worn and bake_only(o)): k=len(HV); HV+=[mw@v.co for v in me.vertices]; HF+=[tuple(i+k for i in p.vertices) for p in me.polygons]; a_=onarm(o,me,mw); HA+=[2 if o.name.startswith("cloak") else int(a_[list(p.vertices)].mean()>.5) for p in me.polygons]
    if o in worn and not g: hi.append(put(me,"hi",mw)); hi[-1]["flat"]=int(bake_only(o)); HW.append(armw(o,me,Matrix()) if AWAY else None); hi[-1]["cloak"]=int(o.name.split(".")[0] in("cloak","scarf","collar"))
hide=BVHTree.FromPolygons(HV,HF); HA=np.array(HA)
# an arm hides nothing of the body for long, nor the body of an arm: what is dropped must be hidden by its own side, or there is a torn hole under every arm that moves
apart=[BVHTree.FromPolygons(HV,[f for f,a in zip(HF,HA) if a in(q,2)]) if ((HA==q)|(HA==2)).any() else hide for q in (0,1)]
CP=[];CF=[]
for o in worn:
    if o.name.split(".")[0] in("coverall","jacket","coat","cloak","quilt"): me=world(o); k=len(CP); CP+=[o.matrix_world@v.co for v in me.vertices]; CF+=[tuple(i+k for i in p.vertices) for p in me.polygons]
cloth_=BVHTree.FromPolygons(CP,CF) if CF else hide
for o in hi:   # what is painted on to the cloth is lifted clear of its folds first, or its edges come out ragged
    if o["flat"]:
        for v in o.data.vertices:
            h=cloth_.find_nearest(v.co,.03)
            if h[2] is not None: n_=h[1] if (v.co-h[0]).dot(h[1])>=-.004 else -h[1]; v.co+=n_*(.005 if hide.ray_cast(h[0]+n_*.0015,n_,.02)[0] is None else -.005)   # not what runs under a strap or a belt
KP=[];KF=[]
for o in worn:
    if o.name.startswith("cloak"):
        th=[m for m in o.modifiers if m.type=="SOLIDIFY"]; [setattr(m,"show_viewport",False) for m in th]; me=world(o); [setattr(m,"show_viewport",True) for m in th]; k=len(KP); KP+=[o.matrix_world@v.co for v in me.vertices]; KF+=[tuple(i+k for i in p.vertices) for p in me.polygons]
ktree=BVHTree.FromPolygons(KP,KF) if KF else None
def under_cloak(p):
    """Where a point of the clothes under a cloak has to be so as not to come through it."""
    q,n_,_,d=ktree.find_nearest(p,.05)
    if q is None: return p
    if (q-Vector((0,0,q.z))).dot(n_)<0: n_=-n_
    s=(p-q).dot(n_); return p-n_*(s+.024) if s>-.024 and abs(s)>.7*d else p
if ktree:
    for o in hi:
        if o.name.startswith("hi") and not o["cloak"]:
            for v in o.data.vertices: v.co=under_cloak(v.co)
say("on the arms",int((HA==1).sum())); say("made of",sum(len(f)-2 for f in HF),"triangles,",turned,"faces turned round")
R=[]
while len(R)<22: d=Vector((random.gauss(0,1),random.gauss(0,1),random.gauss(0,1))).normalized(); R.append(d)
def seen(c,n,two=False,by=None):
    by=by or hide
    for d in R:
        if d.dot(n)<0: d=-d
        for e in ((d,-d) if two else (d,)):
            if by.ray_cast(c+e*.0012,e,.45)[0] is None: return True
    return False
low=[]; rough=[]
for o in worn:
    if o.data.materials and isglass(o.data.materials[0]): me=world(o,0); x=put(me,"glass",o.matrix_world.copy()); x["src"]=o.name.split(".")[0]; glass.append(x); continue
    if bake_only(o): continue
    k=o.name.split(".")[0]; thin=[m for m in o.modifiers if m.type=="SOLIDIFY"]
    if k in("coverall","jacket","coat","cloak","boot","glove","quilt"): [setattr(m,"show_viewport",False) for m in thin]
    me=world(o,0); outward(me); [setattr(m,"show_viewport",True) for m in thin]; mw=o.matrix_world.copy(); bm=bmesh.new(); bm.from_mesh(me); bm.transform(mw); bmesh.ops.delete(bm,geom=[v for v in bm.verts if any(math.isnan(c) for c in v.co)],context='VERTS'); bm.normal_update(); cloth=k in("coverall","jacket","coat","cloak","boot","glove","quilt")
    if cloth and thin:   # as smooth as it was drawn, and its outer face where the thickness puts it, or cuffs and belts sink into it
        bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if not v.is_boundary],factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True); bm.normal_update(); IN=[(v,v.normal.copy()) for v in bm.verts]; up_=sum(m.thickness*(m.offset+1)/2 for m in thin)
        for v,n_ in IN: v.co+=n_*up_
    bmesh.ops.triangulate(bm,faces=bm.faces)
    under=cloth and k!="cloak" and any(x.name.startswith("cloak") for x in worn); L_=bm.verts.layers.deform.active; AG={x.index for x in o.vertex_groups if x.name.startswith("w:") and (bone(x.name[2:]) or "").split("_")[0] in("arm","fore","hand")}; TG={x.index for x in o.vertex_groups if x.name.startswith("w:")}; whole=None if TG and L_ else onarm(o,me,mw).mean()>.5
    def side(f): return whole if whole is not None else sum(w for v in f.verts for g,w in v[L_].items() if g in AG)>.5*sum(w for v in f.verts for g,w in v[L_].items() if g in TG)
    kill=[] if os.environ.get("NOCULL") or name.startswith("wr_face") else [f for f in bm.faces if not seen(f.calc_center_median()+f.normal*(.004 if cloth else 0),f.normal,by=hide if under else apart[int(side(f))])]
    if cloth or k=="collar": kill=[f for f in kill if f.calc_center_median().z<J["neck_01"].z-.13]   # nothing is cut away about the neck: collars stand off it
    if len(kill)<len(bm.faces):
        if (cloth or k=="patch") and not under:   # keep a margin of what is only just covered
            for _ in range(3 if cloth else 1): K_=set(kill); kill=[f for f in kill if all(g in K_ for v in f.verts for g in v.link_faces)]
        bmesh.ops.delete(bm,geom=kill,context="FACES"); done=set(); crumbs=[]
        if under:   # sleeves under a cloak are drawn in, or they come through it when it moves
            bm.normal_update(); IN=[(v,v.normal.copy()) for v in bm.verts if hide.ray_cast(v.co+v.normal*.004,v.normal,.06)[0] is not None]; say("drawn in under the cloak",len(IN),"of",len(bm.verts))
            for v,n_ in IN: v.co-=n_*.016
        for f in list(bm.faces):   # crumbs seen through a crack
            if f in done: continue
            st=[f]; done.add(f); isl=[]
            while st:
                g=st.pop(); isl.append(g)
                for e in g.edges:
                    for q in e.link_faces:
                        if q not in done: done.add(q); st.append(q)
            if sum(g.calc_area() for g in isl)<(.0004 if cloth else .00004): crumbs+=isl
        bmesh.ops.delete(bm,geom=crumbs,context="FACES")
        if not bm.faces: bm.free(); continue
    else: say('hidden whole:',o.name,m_:=o.data.materials[0].name,[round(x,3) for x in o.dimensions]); bm.free(); continue
    if ktree and k not in("cloak","scarf","collar"):
        for v in bm.verts: v.co=under_cloak(v.co)
    bm.to_mesh(me); bm.free(); x=bpy.data.objects.new("low",me); sc.collection.objects.link(x); x["src"]=k; low.append(x); [x.vertex_groups.new(name=g.name) for g in o.vertex_groups]
n0=sum(len(o.data.polygons) for o in low); say("seen",n0,"triangles in",len(low),"parts")
# ---- weights: cloth follows the skin under it; a hard thing follows one bone, whole
def bind(o,soft):
    P=[v.co.copy() for v in o.data.vertices]
    if any(x.name.startswith("w:") for x in o.vertex_groups): w,ok=noted(o.data,o.vertex_groups); say(o["src"],"follows as noted:",int(ok.sum()),"of",len(ok)); w[~ok]=[weigh(P[i]) for i in np.where(~ok)[0]] if (~ok).any() else 0
    else:
        w=np.array([weigh(p) for p in P])
        if gtree:   # a pocket on the hip does not follow the sleeve hanging beside it: each thing is on the arm or on the body, whole
            a=w[:,LIMB].sum(1); q=a.mean()>.5
            for i in np.where((a>.5)!=q)[0]: w[i]=weigh(P[i],int(q))
            if not q:   # and below the armpits nothing on the body goes with the arms even a little, or a belt is pulled out at the sides
                for i,p in enumerate(P):
                    if p.z<J['upperarm_l'].z-.16: w[i,LIMB]=0; s=w[i].sum(); w[i]=w[i]/s if s>.05 else np.eye(len(NB))[NB.index('spine')]
    if not soft: m=w.mean(0); j=m.argmax(); w[:]=0; w[:,j]=1
    o.vertex_groups.clear(); g=[o.vertex_groups.new(name=n) for n in NB]
    for i in range(len(P)):
        for j in np.argsort(-w[i])[:4]:
            if w[i,j]>.02: g[j].add([i],float(w[i,j]),"REPLACE")
SK=("dome","frame","shade","hinge","lamp","visor")
for o in low+glass: bind(o,o["src"] in SOFT) if o["src"] not in SK else (o.vertex_groups.clear(),[o.vertex_groups.new(name=n) for n in NB],o.vertex_groups["head"].add(range(len(o.data.vertices)),1,"REPLACE"))
for o in low: o.data.materials.clear()
# ---- thinned out, joined, laid flat
cl=[o for o in low if o["src"] in SOFT]; hd=[o for o in low if o not in cl]; nc,nh=(sum(len(o.data.polygons) for o in q) for q in (cl,hd)); hh=min(nh,int(TRIS*.34)); rc=min(1,(TRIS-hh)/max(1,nc)); rh=hh/max(1,nh)
def thin(o,ratio):
    if ratio<1: m=o.modifiers.new("d","DECIMATE"); m.ratio=ratio; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier="d")
for o in low:
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0002); bm.to_mesh(o.data); bm.free(); thin(o,rc if o in cl else rh)
L=join(low,"outfit"); me=L.data
if AWAY:
    for o,w in zip(hi,HW):
        for v,q in zip(o.data.vertices,w): swing(v.co,q)
    ag={g.index for g in L.vertex_groups if NB.index(g.name) in ARM}; HOME=[v.co.copy() for v in me.vertices]
    for v in me.vertices: swing(v.co,sum(e.weight for e in v.groups if e.group in ag))
if 1: say("outfit",len(me.polygons),"triangles")
for p in me.polygons: p.use_smooth=True
bpy.context.view_layer.objects.active=L; [me.uv_layers.remove(u) for u in list(me.uv_layers)]; me.uv_layers.new(name="UVMap"); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.0025,area_weight=.2); bpy.ops.object.mode_set(mode="OBJECT"); say("laid flat")
# ---- the textures
mat=bpy.data.materials.new("fig_"+name); mat.use_nodes=True; nt=mat.node_tree; me.materials.clear(); me.materials.append(mat); imn=nt.nodes.new("ShaderNodeTexImage"); nt.nodes.active=imn
sc.render.engine="CYCLES"; sc.cycles.use_denoising=False; sc.cycles.device="GPU"; pr=bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type="CUDA"; pr.get_devices(); [setattr(d,"use",d.type=="CUDA") for d in pr.devices]
H=join(hi,"high"); HM=[m for m in H.data.materials if m]
bpy.ops.object.select_all(action="DESELECT"); H.select_set(True); L.select_set(True); bpy.context.view_layer.objects.active=L; [setattr(o,"hide_render",o not in (H,L)) for o in bpy.data.objects if o.type=="MESH"]; H.hide_render=False
def emit(which):
    """Every material of the high mesh gives out one of its inputs as light."""
    for m in HM:
        n=m.node_tree.nodes; l=m.node_tree.links; b=next((x for x in n if x.type=="BSDF_PRINCIPLED"),None); o=next(x for x in n if x.type=="OUTPUT_MATERIAL"); e=n.get("bk") or n.new("ShaderNodeEmission"); e.name="bk"; [l.remove(k) for k in list(e.inputs[0].links)]; e.inputs[1].default_value=1
        if which in("Base Color","Roughness","Metallic") and b:
            i=b.inputs[which]
            if i.links: l.new(i.links[0].from_socket,e.inputs[0])
            else: v=i.default_value; e.inputs[0].default_value=tuple(v) if hasattr(v,"__len__") else (v,v,v,1)
        elif which=="hit": e.inputs[0].default_value=(1,1,1,1)
        elif which=="mask": k=int(m.get("own",0)); v=1. if m.name.split(".")[0] in("orgc","band") else 0.; e.inputs[0].default_value=(k==1,k==2,0,1) if PIECE else (v,v,v,1)
        elif which in("id1","id2"): e.inputs[0].default_value=dict(id1=dict(beta=(1,0,0,1),cer=(0,1,0,1),orgc=(0,0,1,1)),id2=dict(orgp=(1,0,0,1),lampg=(0,1,0,1)))[which].get(m.name.split(".")[0],(0,0,0,1))
        elif which=="at":
            q=n.get("bkp") or n.new("ShaderNodeNewGeometry"); q.name="bkp"; a=n.get("bka") or n.new("ShaderNodeVectorMath"); a.name="bka"; a.operation="MULTIPLY_ADD"; a.inputs[1].default_value=(.25,)*3; a.inputs[2].default_value=(.5,)*3; l.new(q.outputs["Position"],a.inputs[0]); l.new(a.outputs[0],e.inputs[0])
        elif which=="glow": g=str(m.get("cbi","")).startswith("glow"); e.inputs[0].default_value=tuple(b.inputs["Base Color"].default_value) if g and b else (0,0,0,1)
        l.new(e.outputs[0],o.inputs[0])
def bake(kind,size,samples,which=None,cage=.016,ray=.034,margin=6):
    im=bpy.data.images.new(f"{name}_{which or kind}",size,size,alpha=False,float_buffer=which=="at"); im.colorspace_settings.name="sRGB" if which in("Base Color","glow") else "Non-Color"; imn.image=im; sc.cycles.samples=samples
    if which: emit(which)
    bpy.ops.object.bake(type=kind,use_selected_to_active=True,cage_extrusion=cage,max_ray_distance=ray,margin=margin,normal_space="TANGENT"); a=np.empty(size*size*4,np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(size,size,4)
def restore():
    for m in HM: n=m.node_tree.nodes; m.node_tree.links.new(next(x for x in n if x.type=="BSDF_PRINCIPLED").outputs[0],next(x for x in n if x.type=="OUTPUT_MATERIAL").inputs[0])
H1=bake("EMIT",SIZE,1,"hit",margin=0)[...,0]>.5; say("texels",round(H1.mean(),3))
def spread(a,known,n=60):
    """What no ray reached takes after its neighbours."""
    a=a.copy(); k=known.copy()
    for _ in range(n):
        S=np.zeros_like(a); c=np.zeros(k.shape)
        for ax,d in ((0,1),(0,-1),(1,1),(1,-1)): q=np.roll(k,d,ax); S+=np.roll(a,d,ax)*q[...,None]; c+=q
        if k.all(): break
        w=~k&(c>0); a[w]=S[w]/c[w][:,None]; k|=w
    return a,k
def full(kind,samples,which=None,rest=(0,0,0,1)):
    a=bake(kind,SIZE,samples,which,margin=0); a,k=spread(a,H1); a[~k]=rest; say("baked",which or kind); return a
restore(); nrm=full("NORMAL",6,rest=(.5,.5,1,1)); ao=bake("AO",SIZE//2,24); ao=np.repeat(np.repeat(ao,2,0),2,1); ao=spread(ao,H1&(ao[...,0]>.06),40)[0][...,:1]   # a ray that landed inside something saw no light at all
base=full("EMIT",3,"Base Color"); rough=full("EMIT",1,"Roughness",(.8,.8,.8,1)); metal=full("EMIT",1,"Metallic"); mask=full("EMIT",1,"mask"); glow=bake("EMIT",SIZE//2,1,"glow")
base[...,:3]*=.5+.5*np.clip(ao,0,1); orm=np.concatenate([ao if PIECE else mask[...,:1],rough[...,:1],metal[...,:1],np.ones_like(ao)],2)
T=out+"/textures"; os.makedirs(T,exist_ok=True)
def save(a,k,q=92):
    s=a.shape[0]; im=bpy.data.images.new("s",s,s,alpha=False); im.colorspace_settings.name="Non-Color"; im.pixels.foreach_set(a.astype(np.float32).ravel()); im.filepath_raw=f"{T}/{name}_{k}.jpg"; im.file_format="JPEG"; sc.render.image_settings.quality=q; im.save(quality=q)
for a,k in ((base,"col"),(nrm,"nrm"),(orm,"orm"))+(() if PIECE else ((glow,"glow"),)): save(a,k)
if PIECE:   # the dye mask by magick: Blender's jpegs keep red and green at half the sharpness
    import subprocess; h=SIZE//2; q=mask[...,:3].reshape(h,2,h,2,3).mean((1,3))[::-1]; q=np.stack([q[...,0]+q[...,1],q[...,1],q[...,2]*0],2);   # red: dyed at all, green: a strap. Kept as main against strap, the card's compression breaks their edges into blocks
    subprocess.run(["magick","-size",f"{h}x{h}","-depth","8","rgb:-","-sampling-factor","4:4:4","-quality","92",f"{T}/{name}_msk.jpg"],input=(np.clip(q,0,1)*255+.5).astype(np.uint8).tobytes(),check=True)
if PIECE and glow[...,:3].max()>.05: save(glow,"glow")
def paint():
    """What of a pressure suit can be painted, and the patterns there are for it, worked out from where on the suit each texel is."""
    def step(v,a,b): return (v>a)&(v<b)
    q=(full("EMIT",1,"at",(0,0,0,1))[...,:3]-.5)*4; i1=full("EMIT",1,"id1"); i2=full("EMIT",1,"id2"); hd=(q[...,2]>J["neck_01"].z-.03)&(q[...,1]<J["head"].y+.165); x,y,z=q[...,0],q[...,1],q[...,2]; hc=J["head"]+Vector((0,-.01,.09)); up=(z>hc.z-.02)|(y>hc.y); arc=np.arctan2(y-hc.y,z-hc.z)*.16
    shell=np.clip(i1[...,1]+i1[...,2],0,1)*hd; save(np.stack([i1[...,0],i1[...,1]*~hd,i1[...,2]*~hd,np.ones_like(x)],2),"id1"); save(np.stack([shell,i2[...,0],i2[...,1]*(x>0),np.ones_like(x)],2),"id2"); save(np.stack([i2[...,1]*(x<=0),x*0,x*0,np.ones_like(x)],2)[::2,::2],"id3")
    on=(shell>.5)&up; ax=np.abs(x); save(np.stack([on&(ax<.02),on&step(ax,.012,.032),on&(ax<.034)&((np.floor(x/.0113+100)+np.floor(arc/.0113+100))%2<1),np.ones_like(x)],2)[::2,::2],"crest")
    s1,s2,s3,t1,t2=[np.zeros(x.shape,bool) for _ in range(5)]; soft=i1[...,0]>.5
    for s,sg in (("l",1),("r",-1)):
        def along(a,b,reach):
            a,b=np.array(J[a]),np.array(J[b]); u=b-a; L=np.linalg.norm(u); u/=L; d=q-a; t=d@u; r=d-t[...,None]*u; return t,L,r,(np.linalg.norm(r,axis=2)<reach)&(t>-.02)&(t<L+.02)
        t,L,r,near=along("upperarm_"+s,"lowerarm_"+s,.14); near&=soft&(ax>.16); out=np.array([sg,0,.35]); u=np.array(J["lowerarm_"+s])-np.array(J["upperarm_"+s]); u/=np.linalg.norm(u); out=out-u*(out@u); out/=np.linalg.norm(out); an=np.arccos(np.clip((r@out)/np.maximum(np.linalg.norm(r,axis=2),1e-6),-1,1))
        s1|=near&step(t,.085,.103); s2|=near&(step(t,.075,.09)|step(t,.102,.117)); s3|=near&(an<1.15)&(step(t-.03*(1-an),.05,.065)|step(t-.03*(1-an),.08,.095))
        t,L,r,near=along("lowerarm_"+s,"hand_"+s,.12); t1|=near&soft&step(t/L,.5,.6); t,L,r,near=along("calf_"+s,"foot_"+s,.16); t2|=near&soft&step(t/L,.3,.37); t,L,r,near=along("thigh_"+s,"calf_"+s,.18); t2|=near&soft&step(t/L,.52,.58)
    save(np.stack([s1,s2,s3,np.ones_like(x)],2)[::2,::2],"stripe"); save(np.stack([t1,t2,x*0,np.ones_like(x)],2)[::2,::2],"tape"); say("painted parts",[round(float(k.mean()),4) for k in (soft,shell,s1,s2,s3,t1,t2)])
if SUIT: paint()
if AWAY:
    for v,c in zip(L.data.vertices,HOME): v.co=c
    L.data.update()
# ---- the head and hands, the eyes, the hair: as they come, without what is covered
P=[]
def tex(o):
    for m in o.data.materials:
        for n in [x for x in m.node_tree.nodes]+[y for x in m.node_tree.nodes if x.type=="GROUP" and x.node_tree for y in x.node_tree.nodes]:
            if n.type=="TEX_IMAGE" and n.image and not any(k in n.image.filepath.lower() for k in("normal","bump","rough","spec","gloss")): return n.image
for o in own:
    k="skin" if o.name=="Human" else "eyes" if "high-poly" in o.name else "brows" if "eyebrow" in o.name else "lashes" if "lash" in o.name else "hair"; im=tex(o); [setattr(m,"levels",0) for m in o.modifiers if m.type=="SUBSURF"]; me=world(o,0); bm=bmesh.new(); bm.from_mesh(me); bm.transform(o.matrix_world); bm.normal_update()
    if k=="skin": bmesh.ops.triangulate(bm,faces=bm.faces); F=[f for f in bm.faces if not seen(f.calc_center_median(),f.normal,True)]; S_=set(F); F=[f for f in F if all(g in S_ for v in f.verts for g in v.link_faces)]; bmesh.ops.delete(bm,geom=F,context="FACES")
    bm.to_mesh(me); bm.free(); x=bpy.data.objects.new(k,me); sc.collection.objects.link(x); 
    if k=="skin": bind(x,True)
    else: x.vertex_groups.clear(); [x.vertex_groups.new(name=n) for n in NB]; x.vertex_groups["head"].add(range(len(me.vertices)),1,"REPLACE")
    m=bpy.data.materials.new(f"fig_{k}"); me.materials.clear(); me.materials.append(m)
    for p in me.polygons: p.material_index=0; p.use_smooth=True
    if im:
        s=1024 if k in("skin","hair") else 256; c=im.copy(); c.scale(s,s); f=f"{T}/{name}_{k}.{'jpg' if k=='skin' else 'png'}"; a=np.empty(s*s*4,np.float32); c.pixels.foreach_get(a); d=bpy.data.images.new("t",s,s,alpha=True); d.colorspace_settings.name="Non-Color"; d.alpha_mode="STRAIGHT"; d.pixels.foreach_set(a); d.filepath_raw=f; d.file_format="JPEG" if k=="skin" else "PNG"; d.save(); 
    thin(x,dict(skin=.55,eyes=.5).get(k,1)); me=x.data
    P.append(x); say(k,sum(len(p.vertices)-2 for p in me.polygons),"triangles",im and im.name)
if glass: g=join(glass,"glass"); m=bpy.data.materials.new("fig_glass"); g.data.materials.clear(); g.data.materials.append(m); [setattr(p,"use_smooth",True) for p in g.data.polygons]; thin(g,min(1,1500/max(1,len(g.data.polygons)))); P.append(g)
# ---- the rough body: a coarse skin over everything, its colours from the textures
def rough_body():
    global F,bm
    bm=bmesh.new()
    for o in [L]+[x for x in P if x.name in("skin","hair","glass")]: bm.from_mesh(o.data)
    fm=bpy.data.meshes.new("far"); bm.to_mesh(fm); bm.free(); F=bpy.data.objects.new("far",fm); sc.collection.objects.link(F); bpy.context.view_layer.objects.active=F; fm.materials.clear()
    s=F.modifiers.new("s","SOLIDIFY"); s.thickness=.02; s.offset=-1; m=F.modifiers.new("r","REMESH"); m.mode="VOXEL"; m.voxel_size=.02; m=F.modifiers.new("d","DECIMATE"); m.ratio=1; bpy.ops.object.modifier_apply(modifier="s"); bpy.ops.object.modifier_apply(modifier="r"); m.ratio=2600/max(2600,sum(len(p.vertices)-2 for p in F.data.polygons)); bpy.ops.object.modifier_apply(modifier="d"); fm=F.data
    bmesh_=bmesh.new(); bmesh_.from_mesh(fm); parts=[]; bmesh.ops.triangulate(bmesh_,faces=bmesh_.faces); bmesh_.to_mesh(fm); bmesh_.free(); bind(F,True)
    src_=[(x,x.data) for x in [L]+[x for x in P if x.name in("skin","hair","glass")]]; ca=fm.color_attributes.new("Col","FLOAT_COLOR","POINT"); trees=[(BVHTree.FromPolygons([v.co for v in m.vertices],[p.vertices[:] for p in m.polygons]),o,m) for o,m in src_]
    def average(f): im=bpy.data.images.load(f); n=im.size[0]; a=np.empty(n*n*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(-1,4); k=a[:,3]>.5; return a[k][:,:3].mean(0)
    sk=average(f"{T}/{name}_skin.jpg")
    hr=average(f"{T}/{name}_hair.png") if os.path.exists(f"{T}/{name}_hair.png") else sk
    for v in fm.vertices:
        b=min(((t.find_nearest(v.co),o,m) for t,o,m in trees),key=lambda q:q[0][3]); h,o,m=b; c=(.05,.045,.04) if o.name=="glass" else sk if o.name=="skin" else hr; tint=0.
        if o==L: p=m.polygons[h[2]]; uv=m.uv_layers[0].data; u=sum((uv[i].uv for i in p.loop_indices),Vector((0,0)))/len(p.loop_indices); x_,y_=(min(SIZE-1,max(0,int(q*SIZE))) for q in u); c=base[max(0,y_-3):y_+4,max(0,x_-3):x_+4,:3].mean((0,1)); tint=float(mask[y_,x_,0])
        c=[q/12.92 if q<=.04045 else ((q+.055)/1.055)**2.4 for q in map(float,c)]; ca.data[v.index].color=(*c,1-tint)
    fm.materials.append(bpy.data.materials.new("fig_far")); [setattr(p,"use_smooth",True) for p in fm.polygons]; P.append(F); say("far",len(fm.polygons),"triangles")
if not PIECE: rough_body()
# ---- the skeleton, and out
ad=bpy.data.armatures.new("rig"); A=bpy.data.objects.new("rig",ad); sc.collection.objects.link(A); bpy.ops.object.select_all(action="DESELECT"); bpy.context.view_layer.objects.active=A; A.select_set(True); bpy.ops.object.mode_set(mode="EDIT")
for b,p,j in BONES: e=ad.edit_bones.new(b); e.head=TURN@J[j]; e.tail=e.head+Vector((0,0,.08)); e.roll=0; e.parent=ad.edit_bones[p] if p else None
bpy.ops.object.mode_set(mode="OBJECT"); ALL=[L]+[x for x in P if not SUIT or x.name in("glass","far")]   # the head in a suit is the wearer's own (heads.py)
if SUIT:
    for n,a,d in (("chest",(.115,-1,J["upperarm_l"].z-.055),(0,1,0)),("pack",(0,1,J["upperarm_l"].z+.0),(0,-1,0)),("name",(0,1,J["upperarm_l"].z-.115),(0,-1,0))): h=hide.ray_cast(Vector(a),Vector(d)); p_=TURN@h[0]; n_=TURN.to_3x3()@h[1]; say("PLACE",n,[round(c,4) for c in (p_.x,p_.z,-p_.y)],"facing",[round(c,3) for c in (n_.x,n_.z,-n_.y)])
for o in ALL: o.data.transform(TURN); o.parent=A; m=o.modifiers.new("a","ARMATURE"); m.object=A
bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in ALL+[A]]
for o in ALL:   # only names: the game gives the surfaces
    for m in o.data.materials: m.use_nodes=True; [m.node_tree.nodes.remove(n) for n in list(m.node_tree.nodes) if n.type=="TEX_IMAGE"]
bpy.ops.export_scene.gltf(filepath=f"{out}/{name}.glb",export_format="GLB",use_selection=True,export_yup=True,export_animations=False,export_skins=True,export_vertex_color="NAME",export_vertex_color_name="Col",export_all_vertex_colors=False,export_tangents=False)
for o in ALL: say("OUT",o.name,sum(len(p.vertices)-2 for p in o.data.polygons))
say("OUT file",os.path.getsize(f"{out}/{name}.glb")//1024,"KB",[(f,os.path.getsize(T+"/"+f)//1024) for f in sorted(os.listdir(T)) if f.startswith(name)])
