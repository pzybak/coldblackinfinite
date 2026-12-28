"""City walkers: whole outfits put together from the finished pieces, each made light enough to draw by the hundred. usage: blender -b -P walk.py -- PIECESDIR OUTDIR N
Writes walkN.glb and two sheets. Materials name the part (wk_skin wk_hair wk_top wk_legs wk_shoe wk_hat); the corners' colour says what moves them: red the whole arm, green the forearm, blue the whole leg, alpha the shin.
The sheet's red is how light the thing is against its own colour (0.4 is even), green its straps, blue what cannot be dyed. client/shaders/people.gdshader reads both."""
import bpy,bmesh,sys,os
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D,OUT,N=sys.argv[sys.argv.index("--")+1:]; N=int(N); TX=D+"/textures/"; EVEN=.4
# top, legs, boots, head, hair (or None), what else
WHO=[("top0","legs0","boots0",0,0,["gear1a"]),("top1","legs1","boots1",9,5,[]),("top3","legs1","boots0",1,1,[]),("top4","legs1","boots0",3,3,["gear2c"]),("top5","legs1","boots0",5,2,[]),("top6","legs0","boots1",2,None,["hat4"]),
 ("top7","legs0","boots1",4,4,[]),("top11","legs1","boots0",7,1,["neck1"]),("top8","legs0","boots1",11,None,["hat3"]),("top10","legs0","boots1",8,3,[]),("top2","legs2","boots1",6,2,[]),("top1","legs0","boots1",10,0,["face1","hat1"])]
SIZE=dict(top=900,legs=420,boots=200,head=520,hands=200,hair=260,gear=220,hat=200,neck=140,face=110)
top,legs,boots,head,hair,more=WHO[N]; import json; H=json.load(open(D+"/heads.json"))["heads"][head]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; rig=None; lows=[]; highs=[]
def image(f,data=False):
    i=bpy.data.images.load(TX+f,check_existing=True); i.colorspace_settings.name="Non-Color" if data else "sRGB"; return i
def mat(name,kind,f=None,mean=.24):
    """What a piece shows to the bake: its lightness, straps and undyed parts as one plain colour."""
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); n=t.nodes.new; out=n("ShaderNodeOutputMaterial"); em=n("ShaderNodeEmission"); t.links.new(em.outputs[0],out.inputs[0]); ao=n("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value=.12; ao.samples=8
    def tex(f,data=False): x=n("ShaderNodeTexImage"); x.image=image(f,data); return x.outputs[0]
    def op(k,a,b):
        x=n("ShaderNodeMath"); x.operation=k
        for i,v in enumerate((a,b)):
            if isinstance(v,(int,float)): x.inputs[i].default_value=v
            else: t.links.new(v,x.inputs[i])
        return x.outputs[0]
    def split(c): x=n("ShaderNodeSeparateColor"); t.links.new(c,x.inputs[0]); return x.outputs
    lum=n("ShaderNodeRGBToBW"); shade=op("MULTIPLY",ao.outputs["AO"],.55); shade=op("ADD",shade,.45); g,b=0.,0.
    if kind=="flat": v=mean
    else: t.links.new(tex(f),lum.inputs[0]); v=op("MULTIPLY",lum.outputs[0],EVEN/mean)
    if kind=="cloth":
        s=split(tex(f.replace("_col","_msk"),True)); g=s[1]; b=op("SUBTRACT",1,op("ADD",s[0],s[1])); shade=op("MULTIPLY",shade,op("ADD",op("MULTIPLY",split(tex(f.replace("_col","_orm"),True))[0],.5),.5)); nm=n("ShaderNodeNormalMap"); t.links.new(tex(f.replace("_col","_nrm"),True),nm.inputs["Color"])
    c=n("ShaderNodeCombineColor"); t.links.new(op("MULTIPLY",v,shade),c.inputs[0])
    for i,v in ((1,g),(2,b)):
        if isinstance(v,float): c.inputs[i].default_value=v
        else: t.links.new(v,c.inputs[i])
    t.links.new(c.outputs[0],em.inputs[0]); return m
def alpha(o,f,cut=.4):
    """Cuts away what a card's sheet leaves clear."""
    i=image(f); w,h=i.size; A=np.array(i.pixels[:],np.float32).reshape(h,w,-1); A=A[:,:,3] if A.shape[2]>3 else np.ones((h,w)); bm=bmesh.new(); bm.from_mesh(o.data)
    if len(bm.faces)<6000: bmesh.ops.subdivide_edges(bm,edges=bm.edges[:],cuts=2,use_grid_fill=True)
    uv=bm.loops.layers.uv.active; dead=[]
    for q in bm.faces: c=sum((l[uv].uv for l in q.loops),Vector((0,0)))/len(q.loops); dead+=[q] if A[int(c.y%1*h)%h,int(c.x%1*w)%w]<cut else []
    bmesh.ops.delete(bm,geom=dead,context="FACES"); bm.to_mesh(o.data); bm.free()
def load(f):
    global rig
    was=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f"{D}/{f}.glb"); r={}
    for o in [o for o in bpy.data.objects if o not in was]:
        if o.type=="ARMATURE" and rig is None: rig=o
        if o.type!="MESH" or not o.parent: continue
        if o.data.shape_keys:
            K=o.data.shape_keys.key_blocks; on=[k for k in (f"on{head}",f"hair{6 if hair is None else hair}") if k in K]; on=[v.co+sum((K[k].data[i].co-v.co for k in on),Vector()) for i,v in enumerate(o.data.vertices)] if on else None; o.shape_key_clear()   # hair and goggles as they lie on this head
            if on: [setattr(v,"co",c) for v,c in zip(o.data.vertices,on)]
        r[o.name.split(".")[0]]=o
    return r
from mathutils import Matrix
fit=Matrix(H["fit"]+[[0,0,0,1]] if len(H["fit"])==3 else H["fit"])
def light(o,part,name,n,solid=False):
    """A light copy of a piece, and the piece itself to bake it from."""
    m=o.data.copy(); c=bpy.data.objects.new("low_"+name,m); sc.collection.objects.link(c); c.matrix_world=o.matrix_world.copy(); c.vertex_groups.clear()
    for g in o.vertex_groups: c.vertex_groups.new(name=g.name)
    bpy.context.view_layer.objects.active=c; bpy.ops.object.select_all(action="DESELECT"); c.select_set(True)
    if solid:
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); s=c.modifiers.new("s","SOLIDIFY"); s.thickness=.012; s.offset=0; r=c.modifiers.new("r","REMESH"); r.mode="VOXEL"; r.voxel_size=.009; [bpy.ops.object.modifier_apply(modifier=q) for q in "sr"]
        m=c.data; bm=bmesh.new(); bm.from_mesh(m); seen=set(); keep=set()   # only the outside of each lump, and no crumbs
        for v in bm.verts:
            if v in seen: continue
            st=[v]; seen.add(v); isl=[]
            while st:
                x=st.pop(); isl.append(x)
                for e in x.link_edges:
                    y=e.other_vert(x)
                    if y not in seen: seen.add(y); st.append(y)
            if len(isl)>len(keep): keep=set(isl)
        bmesh.ops.delete(bm,geom=[v for v in bm.verts if v not in keep],context="VERTS"); bm.to_mesh(m); bm.free()
    else:
        bm=bmesh.new(); bm.from_mesh(m); bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.0004); bm.to_mesh(m); bm.free()
    m=c.data; tri=sum(len(p.vertices)-2 for p in m.polygons)
    if tri>n: d=c.modifiers.new("d","DECIMATE"); d.ratio=n/tri; bpy.ops.object.modifier_apply(modifier="d")
    m=c.data; m.materials.clear(); pm=bpy.data.materials.get(part) or bpy.data.materials.new(part); m.materials.append(pm)
    for p in m.polygons: p.use_smooth=True; p.material_index=0
    lows.append((c,o)); highs.append(o)
def cloth(f,part,kind,fitted=False):
    r=load("wr_"+f); o=r["outfit"]
    if fitted: o.data.transform(o.matrix_world.inverted()@fit@o.matrix_world)
    o.data.materials.clear(); o.data.materials.append(mat(f,"cloth",f"wr_{f}_col.jpg")); light(o,part,f,SIZE[kind])
cloth(top,"wk_top","top"); cloth(legs,"wk_legs","legs"); cloth(boots,"wk_shoe","boots")
r=load(f"head{head}"); o=r["skin"]; o.data.materials.clear(); o.data.materials.append(mat("skin","skin",f"skin_{H['skin']}_young.jpg",.214)); 
if hair is not None:   # the scalp drawn in under the hair, as skin.gdshader does it
    ca=o.data.color_attributes[0]; at=[0.]*len(o.data.vertices)
    for l in o.data.loops: at[l.vertex_index]=(ca.data[l.index] if ca.domain=="CORNER" else ca.data[l.vertex_index]).color[2]
    NN=[v.normal.copy() for v in o.data.vertices]
    for v,n_,a in zip(o.data.vertices,NN,at): k=max(0,min(1,(a-.25)/.65)); v.co-=n_*.014*k*k*(3-2*k)
light(o,"wk_skin","head",SIZE["head"])
if "eyes" in r: e=r["eyes"]; alpha(e,"eyes0.png"); e.data.materials.clear(); e.data.materials.append(mat("eyes","skin","eyes0.png",.3)); highs.append(e)
if "brows1" in r: e=r["brows1"]; alpha(e,"brows1.png",.35); e.data.materials.clear(); e.data.materials.append(mat("brows","flat",mean=.1)); highs.append(e)
r=load("hands"); o=r["skin"]; o.data.materials.clear(); o.data.materials.append(mat("hands","skin","hands.jpg",.214)); light(o,"wk_skin","hands",SIZE["hands"])
if hair is not None:
    r=load(f"hair{hair}"); o=r["hair"]; o.data.transform(o.matrix_world.inverted()@fit@o.matrix_world); alpha(o,f"hair{hair}.png"); o.data.materials.clear(); o.data.materials.append(mat("hair","skin",f"hair{hair}.png",.214)); light(o,"wk_hair","hair",SIZE["hair"],True)
for f in more: k="".join(c for c in f if c.isalpha())[:4]; k=dict(gear="gear",hat="hat",neck="neck",face="face")[k if k in("gear","neck","face") else "hat"]; cloth(f,"wk_helm" if f=="hat3" else "wk_hat" if k!="neck" else "wk_top",k,k in("hat","face"))
# legs under a long coat are left out down to its hem, or they would come through it in mid stride
if top in("top4","top5","top6","top11"):
    c=lows[0][0]; low_=[(c.matrix_world@v.co) for v in c.data.vertices]; low_=sorted(p.z for p in low_ if abs(p.x)<.15); hem=low_[len(low_)//50]+.05; c=lows[1][0]; bm=bmesh.new(); bm.from_mesh(c.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if (c.matrix_world@f.calc_center_median()).z>hem+.03],context="FACES"); bm.to_mesh(c.data); bm.free(); print("HEM",round(hem,3),len(c.data.polygons),flush=True)
# what moves each corner: from the nearest corner of the piece it was made from
for c,o in lows:
    names={g.index:g.name for g in o.vertex_groups}; t=BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[p.vertices[:] for p in o.data.polygons]); ca=c.data.color_attributes.new("Col","FLOAT_COLOR","POINT")
    for v in c.data.vertices:
        w=c.matrix_world@v.co; h=t.find_nearest(w); p=min(o.data.polygons[h[2]].vertices,key=lambda i:((o.matrix_world@o.data.vertices[i].co)-w).length); a=[0.]*4; s=0.
        for g in o.data.vertices[p].groups:
            n=names[g.group].split("_")[0]; s+=g.weight; a[0]+=g.weight*(n in("arm","fore","hand")); a[1]+=g.weight*(n in("fore","hand")); a[2]+=g.weight*(n in("thigh","shin","foot")); a[3]+=g.weight*(n in("shin","foot"))
        a=[x/max(s,1e-6) for x in a]
        if top in("top3","top7"): a[0]*=.2; a[1]=0.   # arms under a cloak keep still, or they would come through it
        ca.data[v.index].color=a
    c.data.color_attributes.active_color=ca; c.vertex_groups.clear()
    while c.data.uv_layers: c.data.uv_layers.remove(c.data.uv_layers[0])
bpy.ops.object.select_all(action="DESELECT"); [c.select_set(True) for c,_ in lows]; bpy.context.view_layer.objects.active=lows[0][0]; bpy.ops.object.join(); low=bpy.context.view_layer.objects.active; low.name=f"walk{N}"; bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
low.data.uv_layers.new(name="uv"); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=1.25,island_margin=.004); bpy.ops.uv.average_islands_scale()
# faces are looked at: the head gets more of the sheet
bm=bmesh.from_edit_mesh(low.data); uv=bm.loops.layers.uv.active; hi=[i for i,m in enumerate(low.data.materials) if m.name.startswith("wk_skin")]
for f in bm.faces:
    if f.material_index in hi and f.calc_center_median().z>1.4:
        for l in f.loops: l[uv].uv*=1.8
bmesh.update_edit_mesh(low.data); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(margin=.004); bpy.ops.object.mode_set(mode="OBJECT")
S=512; sc.render.engine="CYCLES"; sc.cycles.device="CPU"; sc.cycles.samples=6; sc.render.bake.use_selected_to_active=True; sc.render.bake.cage_extrusion=.022; sc.render.bake.max_ray_distance=.05; sc.render.bake.margin=6
for o in bpy.data.objects:
    if o.type=="MESH": o.hide_render=o is not low and o not in highs
keep=[m.name for m in low.data.materials]
for kind,data in (("EMIT","col"),("NORMAL","nrm")):
    img=bpy.data.images.new(data,S*2,S*2,alpha=False,float_buffer=False); img.colorspace_settings.name="Non-Color"
    for m in low.data.materials: m.use_nodes=True; x=m.node_tree.nodes.new("ShaderNodeTexImage"); x.image=img; m.node_tree.nodes.active=x
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in highs]; low.select_set(True); bpy.context.view_layer.objects.active=low; bpy.ops.object.bake(type=kind); img.scale(S,S); img.filepath_raw=f"{OUT}/walk{N}_{data}.png"; img.file_format="PNG"; img.save()
for m in low.data.materials: m.node_tree.nodes.clear()
bpy.ops.object.select_all(action="DESELECT"); low.select_set(True); bpy.ops.export_scene.gltf(filepath=f"{OUT}/walk{N}.glb",export_format="GLB",use_selection=True,export_yup=True,export_animations=False,export_skins=False,export_vertex_color="ACTIVE",export_tangents=True); print("WALK",N,sum(len(p.vertices)-2 for p in low.data.polygons),"triangles",keep,flush=True)
