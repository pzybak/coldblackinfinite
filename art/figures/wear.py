"""Posing, garments cut from the body and draped by cloth simulation."""
from hum import *
import bmesh, numpy as np
def pose(b,rig,rots):
    """rots: bone -> (world axis, degrees), in order"""
    from mathutils import Matrix
    bpy.context.view_layer.update()
    for n,ax,deg in rots:
        pb=rig.pose.bones[n]; bpy.context.view_layer.update(); m=pb.matrix.copy(); piv=m.translation.copy(); R=Matrix.Rotation(math.radians(deg),4,Vector(ax)); pb.matrix=Matrix.Translation(piv)@R@Matrix.Translation(-piv)@m
    bpy.context.view_layer.update()
def stand(b,rig,down=33,bend=-12,curl=30,roll=22,turn=0):
    L=[]
    for s,q in (("l",1),("r",-1)):
        L+=[("clavicle_"+s,(0,1,0),q*3),("upperarm_"+s,(0,1,0),q*down),("upperarm_"+s,(1,0,0),4),("lowerarm_"+s,(1,0,0),-bend),("lowerarm_"+s,(0,1,0),q*4),("thigh_"+s,(0,1,0),q*1.5),("foot_"+s,(0,0,1),q*4)]
        for f in ("index","middle","ring","pinky"):
            for k in (1,2,3): L.append((f"{f}_0{k}_{s}","curl",curl*(.6+.25*k)*(1 if f!="index" else .75)))
    sg={}; fin=[l for l in L if l[1]=="curl"]; pose(b,rig,[l for l in L if l[1]!="curl"]); k=rig.pose.bones
    for s,q in (("l",1),("r",-1)):
        ax=(k["hand_"+s].head-k["lowerarm_"+s].head).normalized(); pose(b,rig,[("lowerarm_"+s,ax,q*roll*.35),("hand_"+s,ax,q*roll*.65)])
    if turn: pose(b,rig,[("head",(0,0,1),turn)])
    for n,_,deg in fin:
        # curl about the axis across the palm: found from the row of knuckles
        s=n[-1]; k=rig.pose.bones; ax=(k["index_01_"+s].head-k["pinky_01_"+s].head).normalized(); th=k["thumb_03_"+s].tail.copy(); tip=n[:-4]+"03_"+s
        if "_01_" in n:
            d0=(k[tip].tail-th).length; pose(b,rig,[(n,ax,20)]); sg[s]=1 if (k[tip].tail-th).length<d0 else -1; pose(b,rig,[(n,ax,-20)])
            nn=ax.cross(k["middle_01_"+s].tail-k["middle_01_"+s].head).normalized(); m=(k["middle_01_"+s].tail-k["middle_01_"+s].head).normalized(); v=(k[n].tail-k[n].head).normalized(); v-=nn*v.dot(nn); a=math.degrees(math.atan2(v.cross(m).dot(nn),v.dot(m))); pose(b,rig,[(n,nn,a*.75)])
        pose(b,rig,[(n,ax,deg*sg[s])])
    return rig
def baked(o,name,sub=None):
    """A plain mesh of an object as it is posed now, keeping its vertex groups."""
    for m in o.modifiers:
        if m.type=="SUBSURF": m.levels=m.render_levels=sub if sub is not None else m.levels
    dg=bpy.context.evaluated_depsgraph_get(); dg.update(); e=o.evaluated_get(dg); me=bpy.data.meshes.new_from_object(e,preserve_all_data_layers=True,depsgraph=dg); n=bpy.data.objects.new(name,me); n.matrix_world=o.matrix_world; bpy.context.scene.collection.objects.link(n)
    for g in o.vertex_groups: n.vertex_groups.new(name=g.name)
    return n
def weights(o,names):
    ix={o.vertex_groups[n].index for n in names if n in o.vertex_groups}; w=np.zeros(len(o.data.vertices))
    for v in o.data.vertices:
        for g in v.groups:
            if g.group in ix: w[v.index]+=g.weight
    return w
FING=[f"{f}_0{k}_{s}" for f in ("thumb","index","middle","ring","pinky") for k in (1,2,3) for s in "lr"]
HANDS=["hand_l","hand_r"]+FING; FEET=["foot_l","foot_r","ball_l","ball_r"]; NECK=["neck_01","head"]
def garment(body,name,cut,off,smooth=12,res=.011,planes2=(),skirt=None,slit=None):
    """cut: groups and the weight above which the body is bare. off(co, normal) -> how far the cloth stands off."""
    out=np.zeros(len(body.data.vertices),bool)
    for names,lim in cut: out|=weights(body,names)>lim
    bm=bmesh.new(); bm.from_mesh(body.data); bm.transform(body.matrix_world); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if out[v.index]],context="VERTS")
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bm.normal_update()
    # only the biggest piece
    seen=set(); best=[]
    for v in bm.verts:
        if v in seen: continue
        st=[v]; seen.add(v); isl=[]
        while st:
            x=st.pop(); isl.append(x)
            for e in x.link_edges:
                y=e.other_vert(x)
                if y not in seen: seen.add(y); st.append(y)
        if len(isl)>len(best): best=isl
    best=set(best); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v not in best],context="VERTS")
    rims=[]
    edges=[e for e in bm.edges if e.is_boundary]; left=set(edges)
    while left:
        e=left.pop(); loop={*e.verts}; st=list(e.verts)
        while st:
            x=st.pop()
            for f in x.link_edges:
                if f in left: left.discard(f); y=f.other_vert(x); loop.add(y); st.append(y)
        c=sum((v.co for v in loop),Vector())/len(loop); rims.append((c,[v for v in loop]))
    for _ in range(smooth): bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if not v.is_boundary],factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    bm.normal_update(); mv=[(v,v.normal.copy()*off(v.co,v.normal)) for v in bm.verts]
    for v,d in mv: v.co+=d
    planes=[]
    for c,vs in rims:
        c=sum((v.co for v in vs),Vector())/len(vs); r=sum((v.co-c).length for v in vs)/len(vs); M=np.array([v.co-c for v in vs]); n=Vector(np.linalg.svd(M)[2][2]); 
        near=[v.co for v in bm.verts if (v.co-c).length<r*2.2]; m=sum(near,Vector())/len(near); n=n if n.dot(c-m)>0 else -n; planes.append((c,n.normalized(),r))
    bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0); bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]); bm.normal_update()
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); own=list(planes2)
    if own: planes=[p for p in planes if not any((p[0]-Vector(q[0])).length<.16 for q in own)]+[(Vector(c),Vector(n).normalized(),r) for c,n,r in own]
    if skirt:
        N=48; sm=bmesh.new(); rr=[[sm.verts.new((rx*math.cos(a/N*math.tau),y+ry*math.sin(a/N*math.tau),z)) for a in range(N)] for z,rx,ry,y in skirt]
        for a,b_ in zip(rr,rr[1:]): [sm.faces.new((a[i],a[(i+1)%N],b_[(i+1)%N],b_[i])) for i in range(N)]
        sm.faces.new(rr[0]); sm.faces.new(rr[-1][::-1]); bmesh.ops.recalc_face_normals(sm,faces=sm.faces); k=bpy.data.meshes.new("k"); sm.to_mesh(k); ko=bpy.data.objects.new("k",k); bpy.context.scene.collection.objects.link(ko)
        q=o.modifiers.new("b","BOOLEAN"); q.operation="UNION"; q.solver="EXACT"; q.use_self=True; q.object=ko; z,rx,ry,y=skirt[-1]; planes=[p for p in planes if p[0].z>skirt[0][0]]+[(Vector((0,y,z+.02)),Vector((0,0,-1)),max(rx,ry))]
    r=o.modifiers.new("r","REMESH"); r.mode="VOXEL"; r.voxel_size=res; s=o.modifiers.new("s","SMOOTH"); s.iterations=4; s.factor=.5
    m2=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=m2
    if skirt: bpy.data.objects.remove(ko)
    bm=bmesh.new(); bm.from_mesh(m2)
    for c,n,r in planes:
        fs=[f for f in bm.faces for d in (f.calc_center_median()-c,) if d.length<r*3.2 and -.03<d.dot(n)<(.05 if r<.08 else .3) and (d-n*d.dot(n)).length<r*1.25]; g=list({*fs,*(e for f in fs for e in f.edges),*(v for f in fs for v in f.verts)}); bmesh.ops.bisect_plane(bm,geom=g,plane_co=c,plane_no=n,clear_outer=True)
    if slit: top,w=slit; fs=[f for f in bm.faces if f.calc_center_median().z<top and abs(f.calc_center_median().x)<w and f.calc_center_median().y<0]; bmesh.ops.delete(bm,geom=fs,context="FACES")
    seen=set(); isl=[]
    for v in bm.verts:
        if v in seen: continue
        st=[v]; seen.add(v); one=[]
        while st:
            x=st.pop(); one.append(x)
            for e in x.link_edges:
                y=e.other_vert(x)
                if y not in seen: seen.add(y); st.append(y)
        isl.append(one)
    big=max(isl,key=len); bmesh.ops.delete(bm,geom=[v for i in isl if i is not big for v in i],context="VERTS"); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.002); bm.to_mesh(m2); bm.free()
    o["rims"]=[[*c,*n,r] for c,n,r in planes]; return o
def drape_(o,body,pin,waist=None,grow=.05,frames=36,move=20,stiff=12,bend=.4,gap=.003,grav=1.0,quality=5,pres=0.):
    """pin(co) -> 0..1. grow: how much bigger the cloth is than the shape it was cut on."""
    sc=bpy.context.scene; t=time.time(); from mathutils.kdtree import KDTree
    if not any(m.type=="COLLISION" for m in body.modifiers): body.modifiers.new("c","COLLISION"); body.collision.cloth_friction=8
    body.collision.thickness_outer=gap; A=body.data.shape_keys.key_blocks["Basis"].data; B=body.data.shape_keys.key_blocks["stand"].data; kd=KDTree(len(A)); [kd.insert(v.co,i) for i,v in enumerate(A)]; kd.balance(); o.shape_key_add(name="Basis"); key=o.shape_key_add(name="stand",from_mix=False); body["n"]=1
    for v in o.data.vertices: h=kd.find_n(v.co,12); w=[1/(d+.004) for _,_,d in h]; key.data[v.index].co=v.co+sum(((B[i].co-A[i].co)*k for (_,i,_),k in zip(h,w)),Vector())/sum(w)
    for kb in (key,body.data.shape_keys.key_blocks["stand"]): kb.value=0; kb.keyframe_insert("value",frame=2); kb.value=1; kb.keyframe_insert("value",frame=move)
    g=o.vertex_groups.new(name="pin"); s=o.vertex_groups.new(name="slack")
    for v in o.data.vertices: p=pin(v.co); g.add([v.index],p,"REPLACE"); s.add([v.index],1-p,"REPLACE")
    m=o.modifiers.new("cl","CLOTH"); c=m.settings; c.quality=quality; c.mass=.25; c.tension_stiffness=c.compression_stiffness=stiff; c.shear_stiffness=stiff*.4; c.bending_stiffness=bend; c.tension_damping=c.compression_damping=8; c.air_damping=3
    c.vertex_group_mass="pin"; c.pin_stiffness=1; c.shrink_min=-grow; c.shrink_max=-grow;
    if waist:
        h=o.vertex_groups.new(name="waist"); [h.add([v.index],max(0,1-(abs(v.co.z-waist[0])/.035)**2),"REPLACE") for v in o.data.vertices if abs(v.co.x)<waist[2]]; c.vertex_group_shrink="waist"; c.shrink_max=waist[1]
    c.effector_weights.gravity=grav
    if pres: c.use_pressure=True; c.uniform_pressure_force=pres
    m.collision_settings.distance_min=gap; m.collision_settings.collision_quality=2; m.collision_settings.use_self_collision=False; m.point_cache.frame_end=frames; sc.frame_start=1; sc.frame_end=frames
    for f in range(1,frames+1): sc.frame_set(f)
    dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.shape_key_clear(); o.data=me; print("draped",o.name,len(me.vertices),"verts",round(time.time()-t,1),"s"); sc.frame_set(1); return o
def follows(o,body):
    """Notes for each corner of a garment which bones it goes with, while the arms are still held out as it was cut. Once it hangs, a skirt is as near to the hand as to the leg. light.py reads the groups called "w:"."""
    from mathutils.kdtree import KDTree
    A=body.data.shape_keys.key_blocks["Basis"].data; names={g.index:g.name for g in body.vertex_groups if g.name.split("_")[0] in("pelvis","spine","clavicle","neck","head","upperarm","lowerarm","hand","thigh","calf","foot","ball","thumb","index","middle","ring","pinky")}; own=[[(names[g.group],g.weight) for g in v.groups if g.group in names and g.weight>.01] for v in body.data.vertices]; kd=KDTree(len(A)); [kd.insert(v.co,i) for i,v in enumerate(A) if own[i]]; kd.balance(); L=[]
    for v in o.data.vertices:
        d={}; h=kd.find_n(v.co,8); q=[1/(x+.004)**2 for *_,x in h]; t=sum(q)
        for (_,i,_),w in zip(h,q):
            for n,x in own[i]: d[n]=d.get(n,0)+x*w/t
        L.append(d)
    return L
def drape(o,body,pin,**k):
    L=follows(o,body); n=len(L); o=drape__(o,body,pin,**k); assert len(o.data.vertices)==n; o.vertex_groups.clear(); G={}
    for i,d in enumerate(L):
        for b,w in d.items(): (G.get(b) or G.setdefault(b,o.vertex_groups.new(name="w:"+b))).add([i],w,"REPLACE")
    return o
def drape__(o,body,pin,**k):
    """The same cloth on the same body is only simulated once: kept with what went in, and used again when that matches to a tenth of a millimetre."""
    import hashlib
    def co(m): a=np.empty(len(m)*3,np.float32); m.foreach_get("co",a); return a
    a=np.concatenate([co(o.data.vertices),co(body.data.shape_keys.key_blocks["stand"].data),np.array([pin(v.co) for v in o.data.vertices],np.float32)*.01]); n=len(o.data.vertices)
    os.makedirs(W+"drape",exist_ok=True); p=W+"drape/"+hashlib.sha1((o.name.split(".")[0]+repr(sorted(k.items()))+str(len(a))+str(n)).encode()).hexdigest()[:20]
    if os.path.exists(p+".npz"):
        from mathutils.kdtree import KDTree
        z=np.load(p+".npz"); A=z["a"][:n*3].reshape(-1,3); B=z["b"].reshape(-1,3); kd=KDTree(n); [kd.insert(v,i) for i,v in enumerate(A)]; kd.balance(); H=[kd.find(v.co) for v in o.data.vertices]; w=max(h[2] for h in H)   # the voxels come out in another order each time
        if w<6e-4 and len({h[1] for h in H})==n and np.abs(z["a"][n*3:-n]-a[n*3:-n]).max()<2e-4:
            for v,h in zip(o.data.vertices,H): v.co=B[h[1]]
            o.data.update(); print("draped",o.name,"from the cache"); return o
        print("draped again: differs by",w)
    drape_(o,body,pin,**k); np.savez(p,a=a,b=co(o.data.vertices)); return o
def cinch(o,c,ax,r,w=.05,reach=.16,full=0):
    """Draws a limb of cloth in to a ring of radius r, over w each way along it."""
    c,ax=Vector(c),Vector(ax).normalized()
    for v in o.data.vertices:
        d=v.co-c; h=d.dot(ax); l=d-ax*h; m=l.length
        if abs(h)<w+full and m<reach and m>1e-4: k=1 if abs(h)<full else .5+.5*math.cos(math.pi*(abs(h)-full)/w); v.co=c+ax*h+l*((1-k)+k*r/m)
def tuck(inner,outer,depth=.045,gap=.007):
    """Cloth that pokes out through the garment over it goes back inside."""
    t=On(outer).t; n=0
    for v in inner.data.vertices:
        d=v.normal; a=t.ray_cast(v.co,d,depth); b=t.ray_cast(v.co,-d,depth)
        if not a[0] and b[0]: v.co=b[0]-d*gap; n+=1
        elif a[0] and a[3]<gap: v.co-=d*(gap-a[3])
    print("tucked",n)
def vcut(o,z0,half,slope,below=True):
    """Opens the front: straight up to z0, then a clean V."""
    bm=bmesh.new(); bm.from_mesh(o.data)
    for q in (-1,1):
        for co,no,up in (((q*half,0,z0),Vector((1,0,0)),False),((q*half,0,z0),Vector((1,0,-q*slope)).normalized(),True)):
            if not up and not below: continue
            fs=[f for f in bm.faces if f.calc_center_median().y<-.02 and (f.calc_center_median().z>z0-.02 if up else f.calc_center_median().z<z0+.02)]; bmesh.ops.bisect_plane(bm,geom=list({*fs,*(e for f in fs for e in f.edges),*(v for f in fs for v in f.verts)}),plane_co=co,plane_no=no)
    bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[f for f in bm.faces for c in (f.calc_center_median(),) if c.y<-.02 and abs(c.x)<half+max(0,c.z-z0)*slope and (below or c.z>z0)],context="FACES"); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0015); bm.to_mesh(o.data); bm.free()
def cutout(o,test):
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if test(f.calc_center_median())],context="FACES"); bm.to_mesh(o.data); bm.free()
def finish(o,mat,thick=.0025,sub=1,relax=1):
    o.data.materials.clear(); o.data.materials.append(mat)
    if relax: s=o.modifiers.new("s","SMOOTH"); s.iterations=relax; s.factor=.4
    if thick: t=o.modifiers.new("t","SOLIDIFY"); t.thickness=thick; t.offset=0
    if sub: u=o.modifiers.new("u","SUBSURF"); u.levels=u.render_levels=sub
    for p in o.data.polygons: p.use_smooth=True
T=os.path.join(HERE,"..","..","client","textures","")
def cloth(name,col,size=.1,bump=.5,rough=.85,scan="fabric",dirt=.35):
    m=bpy.data.materials.new(name); m["cbi"]=f"{scan}:{col}:{rough}:0"; m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; b=n["Principled BSDF"]; tc=n.new("ShaderNodeTexCoord")
    def tex(file,sz,cs):
        mp=n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value=(1/sz,)*3; l.new(tc.outputs["Object"],mp.inputs[0]); t=n.new("ShaderNodeTexImage"); t.image=bpy.data.images.load(T+file,check_existing=True); t.image.colorspace_settings.name=cs; t.projection="BOX"; t.projection_blend=.3; l.new(mp.outputs[0],t.inputs[0]); return t
    c=[(int(col[i:i+2],16)/255)**2.2 for i in (0,2,4)]; f=tex(scan+"_col.jpg",size,"sRGB"); bw=n.new("ShaderNodeRGBToBW"); l.new(f.outputs[0],bw.inputs[0])
    mr=n.new("ShaderNodeMapRange"); mr.inputs[1].default_value=.0; mr.inputs[2].default_value=.5; mr.inputs[3].default_value=.65; mr.inputs[4].default_value=1.2; l.new(bw.outputs[0],mr.inputs[0])
    g=tex("grime_col.jpg",.9,"sRGB"); gb=n.new("ShaderNodeRGBToBW"); l.new(g.outputs[0],gb.inputs[0]); gm=n.new("ShaderNodeMapRange"); gm.inputs[1].default_value=.1; gm.inputs[2].default_value=.6; gm.inputs[3].default_value=1-dirt; gm.inputs[4].default_value=1; l.new(gb.outputs[0],gm.inputs[0])
    mu=n.new("ShaderNodeMath"); mu.operation="MULTIPLY"; l.new(mr.outputs[0],mu.inputs[0]); l.new(gm.outputs[0],mu.inputs[1]); mx=n.new("ShaderNodeVectorMath"); mx.operation="SCALE"; mx.inputs[0].default_value=c; l.new(mu.outputs[0],mx.inputs["Scale"]); l.new(mx.outputs[0],b.inputs["Base Color"])
    bp=n.new("ShaderNodeBump"); bp.inputs["Strength"].default_value=bump; bp.inputs["Distance"].default_value=.001; l.new(bw.outputs[0],bp.inputs["Height"]); l.new(bp.outputs[0],b.inputs["Normal"]); b.inputs["Roughness"].default_value=rough; return m
def plain(name,col,rough=.5,metal=0.): 
    m=bpy.data.materials.new(name); m["cbi"]=f"plain:{col}:{rough}:{metal}"; m.use_nodes=True; b=m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value=(*[(int(col[i:i+2],16)/255)**2.2 for i in (0,2,4)],1); b.inputs["Roughness"].default_value=rough; b.inputs["Metallic"].default_value=metal; return m

from mathutils.bvhtree import BVHTree
class On:
    """The surface of a finished garment, for things to be sewn or strapped on to."""
    def __init__(s,*obs):
        so=[m for o in obs for m in o.modifiers if m.type=="SOLIDIFY"]
        for m in so: m.show_viewport=False
        dg=bpy.context.evaluated_depsgraph_get(); dg.update(); V=[];F=[];A=[]
        for o in obs:
            me=o.evaluated_get(dg).to_mesh(); k=len(V); V+=[o.matrix_world@v.co for v in me.vertices]; F+=[tuple(i+k for i in p.vertices) for p in me.polygons]; g={x.index for x in o.vertex_groups if x.name.startswith(("w:upperarm","w:lowerarm","w:hand"))}; a=[sum(e.weight for e in v.groups if e.group in g)>.5 for v in me.vertices] if g else None; A+=[bool(a) and all(a[i] for i in p.vertices) for p in me.polygons]
        s.V,s.F,s.A=V,F,A; s.t=BVHTree.FromPolygons(V,F)
        for m in so: m.show_viewport=True
    def also(s,*obs):
        """The same with more things on it, as thick as they are."""
        o=On(*obs); k=len(s.V); r=On.__new__(On); r.V=s.V+o.V; r.F=s.F+[tuple(i+k for i in f) for f in o.F]; r.A=s.A+o.A; r.t=BVHTree.FromPolygons(r.V,r.F); return r
    def armless(s):
        """The same without the sleeves: they hang beside the waist, and a belt does not go round them."""
        if not any(s.A): return s
        r=On.__new__(On); r.V=s.V; r.F=[f for f,a in zip(s.F,s.A) if not a]; r.A=[False]*len(r.F); r.t=BVHTree.FromPolygons(r.V,r.F); return r
    def ray(s,p,d): h=s.t.ray_cast(Vector(p),Vector(d).normalized()); return h[0],h[1]
def new(name,bm,mat,thick=0,bevel=0,sub=0,smooth=True,offset=1):
    me=bpy.data.meshes.new(name); bm.normal_update(); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat)
    for p in me.polygons: p.use_smooth=smooth
    if thick: t=o.modifiers.new("t","SOLIDIFY"); t.thickness=thick; t.offset=offset
    if bevel: b=o.modifiers.new("b","BEVEL"); b.width=bevel; b.segments=2; b.limit_method="ANGLE"; b.angle_limit=.7; b.harden_normals=False
    if sub: u=o.modifiers.new("u","SUBSURF"); u.levels=u.render_levels=sub
    return o
def patch(on,c,d,w,h,mat,thick=.006,up=(0,0,1),r=.012,lift=.001,n=14,bulge=0,name="patch",follow=.6):
    """A rounded rectangle sewn on: c a point in front of the garment, d the way to it."""
    hit=on.t.ray_cast(Vector(c),Vector(d).normalized())[2]; on=on.armless() if hit is not None and any(on.A) and not on.A[hit] else on   # a pocket on the hip is not laid over the sleeve beside it
    d=Vector(d).normalized(); u=Vector(up); x=d.cross(u).normalized(); u=x.cross(d); bm=bmesh.new(); g={}; D=[]
    for i in range(n+1):
        for j in range(n+1):
            a,b=i/n*2-1,j/n*2-1; px,py=a*w/2,b*h/2; ex,ey=max(0,abs(px)-(w/2-r)),max(0,abs(py)-(h/2-r)); q=math.hypot(ex,ey); 
            if q>r: k=r/q; px=math.copysign(w/2-r+ex*k,px); py=math.copysign(h/2-r+ey*k,py)
            o=Vector(c)+x*px+u*py; p,_=on.ray(o,d); D.append((i,j,o,(p-o).dot(d) if p else None,a,b))
    ok=[e[3] for e in D if e[3] is not None]; m=sorted(ok)[len(ok)//2]
    for i,j,o,t,a,b in D: t=m if t is None or abs(t-m)>.05 else m+(t-m)*follow; g[i,j]=bm.verts.new(o+d*(t-lift-bulge*(1-a**4)*(1-b**4)))
    for i in range(n):
        for j in range(n): bm.faces.new((g[i,j],g[i,j+1],g[i+1,j+1],g[i+1,j]))
    bm.normal_update()
    if sum((f.normal for f in bm.faces),Vector()).dot(d)>0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    return new(name,bm,mat,thick,min(thick*.4,.0025),0)
def strap(on,pts,w,mat,thick=.003,lift=.001,step=.008,name="strap",smooth=3,closed=False,ray=None):
    """A strip along points near the surface, laid on to it."""
    P=[Vector(p) for p in pts]; P=P+[P[0]] if closed else P; path=[]
    def cr(a,b,c,d,t): return .5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)
    n=len(P)
    for i in range(n-1):
        a,b,c,d=(P[(i-1)%(n-1)] if closed else P[max(i-1,0)]),P[i],P[i+1],(P[(i+2)%(n-1)] if closed else P[min(i+2,n-1)]); k=max(1,int((c-b).length/step)); path+=[cr(a,b,c,d,j/k) for j in range(k)]
    if not closed: path.append(P[-1])
    L=[]
    for p in path:
        q=on.ray(p,ray) if ray else on.t.find_nearest(p)
        if q[0]: L.append([q[0],-q[1] if ray and q[1].dot(Vector(ray))>0 else q[1]])
    m=len(L); ix=(lambda i:i%m) if closed else (lambda i:min(max(i,0),m-1))
    for _ in range(smooth): L=[[(L[ix(i-1)][0]+L[i][0]*2+L[ix(i+1)][0])/4,(L[ix(i-1)][1]+L[i][1]*2+L[ix(i+1)][1]).normalized()] for i in range(m)]
    wide=w>.02; k_=max(4,int(w/.007)+1) if wide else 4; fs=[j/(k_-1)-.5 for j in range(k_)] if wide else (-.5,-.17,.17,.5); lift+=.002*wide   # a wide strap follows the cloth closely and lies on its ridges, or they come through it
    bm=bmesh.new(); R=[]
    for i,(p,nn) in enumerate(L):
        t=(L[ix(i+1)][0]-L[ix(i-1)][0]).normalized(); s=t.cross(nn).normalized(); row=[]
        
        for f in fs:
            e=p+s*f*w; q=on.t.ray_cast(e+nn*.013,-nn,.02) if wide else (None,); q=q if q[0] else on.t.find_nearest(e); h=(q[0]-e).dot(nn); row.append(bm.verts.new(e+nn*(max(-.006,min(.012,h))+lift)))
        R.append(row)
    for i in range(m if closed else m-1):
        for j in range(len(fs)-1): bm.faces.new((R[i][j],R[ix(i+1)][j],R[ix(i+1)][j+1],R[i][j+1]))
    bm.normal_update()
    if sum(f.normal.dot(L[min(k//(len(fs)-1),m-1)][1]) for k,f in enumerate(bm.faces))<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    return new(name,bm,mat,thick,min(.0012,thick*.35))
def taut(on,way,w,mat,thick=.003,lift=.004,name="strap",near=4,reach=.6):
    """A flat strap pulled tight over whatever lies in its way: it bridges creases and padding, and does not dip into them. way: for each step a point inside, the way out from there, and the way across the strap."""
    n=max(4,int(w/.009)+1); fs=[j/(n-1)-.5 for j in range(n)]; m=len(way); H=[]
    for A,d,u in way:
        r=[]
        for f in fs:
            p=A+u*f*w; q=on.ray(p+d*reach,-d)[0]; r.append((q-p).dot(d) if q else None)
        H.append(r)
    for j in range(n):   # where a ray missed, as the last that did not
        last=next(r[j] for r in H if r[j] is not None)
        for r in H: last=r[j]=last if r[j] is None else r[j]
    ix=lambda i:min(max(i,0),m-1); K=range(-near,near+1)
    for j in range(n):
        c=[r[j] for r in H]; hi=[max(c[ix(i+k)] for k in K) for i in range(m)]; hi=[min(hi[ix(i+k)] for k in K) for i in range(m)]
        for i in range(m): H[i][j]=hi[i]
    ab=[]; ff=sum(f*f for f in fs)
    for r in H: a=sum(r)/n; b=max(-.5*w,min(.5*w,sum(f*q for f,q in zip(fs,r))/ff)); ab.append([a+max(0,max(q-a-b*f for f,q in zip(fs,r))),b])   # flat from edge to edge, resting on the highest
    top=[x[0] for x in ab]
    for _ in range(12): ab=[[(ab[ix(i-1)][k]+2*ab[i][k]+ab[ix(i+1)][k])/4 for k in (0,1)] for i in range(m)]
    ab=[[max(x[0],t-.0015),x[1]] for x,t in zip(ab,top)]; bm=bmesh.new(); R=[[bm.verts.new(A+u*f*w+d*(a+b*f+lift)) for f in fs] for (A,d,u),(a,b) in zip(way,ab)]
    for p,q in zip(R,R[1:]): [bm.faces.new((p[j],q[j],q[j+1],p[j+1])) for j in range(n-1)]
    bm.normal_update()
    if sum(f.normal.dot(way[i//(n-1)][1]) for i,f in enumerate(bm.faces))<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    return new(name,bm,mat,thick,min(.0012,thick*.35))
def overway(c,front,back,step=.008):
    """The way of a strap from the front of the waist over the shoulder to the back of it, for taut. c: (y, z) of the middle of the shoulder; front and back: (x, z) of either end; at the shoulder it is front's third number across."""
    (xf,zf,xs),(xb,zb)=front,back; y,z=c; out=[]; across=Vector((1,0,0)); n=int((z-zf)/step)
    for i in range(n): k=i/n; k=k*k*(3-2*k); out.append((Vector((xf+(xs-xf)*k,y,zf+(z-zf)*i/n)),Vector((0,-1,0)),across))
    n=int(math.pi*.12/step)
    for i in range(n): a=math.pi*i/n; out.append((Vector((xs,y,z)),Vector((0,-math.cos(a),math.sin(a))),across))
    n=int((z-zb)/step)
    for i in range(n+1): k=i/n; out.append((Vector((xs+(xb-xs)*k,y,z+(zb-z)*k)),Vector((0,1,0)),across))
    return out
def around(on,c,ax,rows,mat,thick=.003,n=72,name="band",ease=2,maxr=.4,inside=True):
    """A band round a limb or trunk: rows of (along the axis, how far off the surface)."""
    c,ax=Vector(c),Vector(ax).normalized(); x=ax.cross(Vector((0,1,0)) if abs(ax.y)<.9 else Vector((1,0,0))).normalized(); y=ax.cross(x); bm=bmesh.new(); R=[]
    if maxr>.3 and abs(ax.z)>.9: on=on.armless()
    for h,o in rows:
        rad=[]
        for i in range(n):
            a=i/n*math.tau; d=x*math.cos(a)+y*math.sin(a); p,_=on.ray(c+ax*h,d) if inside else on.ray(c+ax*h+d*maxr,-d); 
            waist_=maxr>.3 and abs(ax.z)>.9
            for _ in range(8 if p and inside else 0):   # over the outermost of folded cloth: round the waist whatever hangs there, round a limb only small folds, or it would jump to what is beside it
                q,_n=on.ray(p+d*.001,d)
                if not q or (q-p).dot(d)>(.03 if waist_ else .012): break
                p=q
            w=(p-c-ax*h).dot(d) if p else None; rad.append(w if w and 0<w<maxr else None)
        good=sorted(r for r in rad if r is not None) or [.05]; med=good[len(good)//2]; rad=[med if r is None or r>med*1.7 or r<med*.45 else r for r in rad]
        for _ in range(ease): rad=[max(rad[i],(rad[i-1]+rad[i]*2+rad[(i+1)%n])/4) if o>=0 else rad[i] for i in range(n)]
        R.append([bm.verts.new(c+ax*h+(x*math.cos(i/n*math.tau)+y*math.sin(i/n*math.tau))*(rad[i]+o)) for i in range(n)])
    for a,b in zip(R,R[1:]): [bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for i in range(n)]
    bm.normal_update()
    if sum((f.normal.dot(f.calc_center_median()-c) for f in bm.faces))<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    return new(name,bm,mat,thick,min(.0015,thick*.35))
def box(c,size,mat,r=.008,rot=None,name="box",seg=4):
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); bmesh.ops.scale(bm,vec=size,verts=bm.verts); bmesh.ops.bevel(bm,geom=bm.edges[:],offset=min(r,min(size)*.49),segments=seg,profile=.5,affect="EDGES")
    o=new(name,bm,mat); o.location=c
    if rot: o.rotation_euler=[math.radians(a) for a in rot]
    w=o.modifiers.new("w","WEIGHTED_NORMAL"); return o
def lathe(prof,c,ax,mat,n=64,name="lathe",thick=0):
    """prof: (along, radius)"""
    c,ax=Vector(c),Vector(ax).normalized(); x=ax.orthogonal().normalized(); y=ax.cross(x); bm=bmesh.new(); R=[[bm.verts.new(c+ax*h+(x*math.cos(i/n*math.tau)+y*math.sin(i/n*math.tau))*max(r,1e-4)) for i in range(n)] for h,r in prof]
    for a,b in zip(R,R[1:]): [bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for i in range(n)]
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); o=new(name,bm,mat,thick); e=o.modifiers.new("e","EDGE_SPLIT"); e.split_angle=math.radians(40); return o
def tube(pts,r,mat,name="tube",ribs=0,amp=.0,res=12):
    """r a number or a function of 0..1 along it; ribs makes a bellows."""
    P=[Vector(p) for p in pts]; path=[]; n=len(P)
    for i in range(n-1):
        a,b,c,d=P[max(i-1,0)],P[i],P[i+1],P[min(i+2,n-1)]; k=max(4,int((c-b).length/(.004 if ribs else .01)))
        for j in range(k): t=j/k; path.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    path.append(P[-1]); bm=bmesh.new(); R=[]; m=len(path); ref=None
    for i,p in enumerate(path):
        t=(path[min(i+1,m-1)]-path[max(i-1,0)]).normalized(); x=(ref-t*ref.dot(t)).normalized() if ref else t.orthogonal().normalized(); ref=x; y=t.cross(x); f=i/(m-1); rr=(r(f) if callable(r) else r)+(amp*(abs(math.sin(f*ribs*math.pi))**.6-.5) if ribs else 0); N=res if not ribs else 40; R.append([bm.verts.new(p+(x*math.cos(a/N*math.tau)+y*math.sin(a/N*math.tau))*rr) for a in range(N)])
    N=len(R[0])
    for a,b in zip(R,R[1:]): [bm.faces.new((a[i],a[(i+1)%N],b[(i+1)%N],b[i])) for i in range(N)]
    bm.faces.new(R[0]); bm.faces.new(R[-1]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); return new(name,bm,mat)
def boot(body,rig,s,mat,sole,top=.26,off=.011):
    if s!="l": return boot_(body,rig,s,mat,sole,top,off)
    old=set(bpy.data.objects); o=boot_(body,rig,"r",mat,sole,top,off); bpy.context.view_layer.update()
    from mathutils import Matrix
    for x in set(bpy.data.objects)-old: x.data.transform(Matrix.Scale(-1,4,(1,0,0))@x.matrix_basis); x.matrix_basis=Matrix(); x.data.flip_normals()
    return o
def boot_(body,rig,s,mat,sole,top=.26,off=.011):
    """A boot shaped on the foot: the toes smoothed into one toecap, on a cut sole."""
    q=1 if s=="l" else -1; hot=rig.matrix_world@rig.pose.bones["calf_"+s].head; bm=bmesh.new(); bm.from_mesh(body.data); bm.transform(body.matrix_world)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z>top or v.co.x*q<0],context="VERTS"); pts=[v.co.copy() for v in bm.verts]
    bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0); bm.normal_update()
    me=bpy.data.meshes.new("b"); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new("boot",me); bpy.context.scene.collection.objects.link(o); r=o.modifiers.new("r","REMESH"); r.mode="VOXEL"; r.voxel_size=.006; k=o.modifiers.new("k","SMOOTH"); k.iterations=6; k.factor=.5; dd=o.modifiers.new("d","DISPLACE"); dd.mid_level=0; dd.strength=off+.004; r2=o.modifiers.new("r2","REMESH"); r2.mode="VOXEL"; r2.voxel_size=.006; k=o.modifiers.new("k2","SMOOTH"); k.iterations=12; k.factor=.5
    m2=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=m2; bm=bmesh.new(); bm.from_mesh(m2); bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,0,top-.02),plane_no=(0,0,1),clear_outer=True); bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=(0,0,.012),plane_no=(0,0,-1),clear_outer=True)
    for v in bm.verts:   # creases where the ankle bends
        z=v.co.z; v.co+=Vector((0,-1,0))*.0025*math.sin(z*210)*max(0,1-abs(z-.12)/.05)
    bm.to_mesh(m2); bm.free(); m2.materials.append(mat); [setattr(p,"use_smooth",True) for p in m2.polygons]; t=o.modifiers.new("t","SOLIDIFY"); t.thickness=.004; t.offset=-1
    # the sole follows the outline of the boot near the ground
    foot=[Vector((v.co.x,v.co.y)) for v in m2.vertices if v.co.z<.06]; import mathutils; hull=[foot[i] for i in mathutils.geometry.convex_hull_2d(foot)]; c=sum(hull,Vector((0,0)))/len(hull)
    N=80; ring=[]
    for i in range(N):
        a=i/N*math.tau; d=Vector((math.cos(a),math.sin(a))); best=max((p-c).dot(d) for p in hull); ring.append((d,best))
    out=[]
    for i in range(N):   # the envelope of the support lines
        d,h=ring[i]; dh=(ring[(i+1)%N][1]-ring[i-1][1])/(2*math.tau/N); out.append(c+d*(h+.003)+Vector((-d.y,d.x))*dh)
    for _ in range(3): out=[(out[i-1]+out[i]*2+out[(i+1)%N])/4 for i in range(N)]
    bm=bmesh.new(); ys=[p.y for p in out]; y0,y1=min(ys),max(ys); L=[]
    for z,g in ((.0,-.004),(.004,0),(.026,.002),(.032,-.002)): L.append([bm.verts.new((p.x+(p.x-c.x)*g*8,p.y+(p.y-c.y)*g*3,z+(.012*max(0,(y0+.05-p.y)/.05)**2 if z<.03 else .006*max(0,(y0+.05-p.y)/.05)))) for p in out])
    for a,b in zip(L,L[1:]): [bm.faces.new((a[i],a[(i+1)%N],b[(i+1)%N],b[i])) for i in range(N)]
    bm.faces.new(L[0][::-1]); bm.faces.new(L[-1]); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); so=new("sole",bm,sole); e=so.modifiers.new("e","EDGE_SPLIT"); e.split_angle=.6
    h=box(((c.x),y1-.045,.008),(.07,.085,.018),sole,.003); return o
def glove(body,rig,s,mat,off=.0035,smooth=3,cuff=.06):
    w=weights(body,["hand_"+s]+[f for f in FING if f.endswith("_"+s)]); fw=weights(body,["lowerarm_"+s]); a=rig.matrix_world@rig.pose.bones["hand_"+s].head; e=rig.matrix_world@rig.pose.bones["lowerarm_"+s].head; ax=(a-e).normalized()
    bm=bmesh.new(); bm.from_mesh(body.data); bm.transform(body.matrix_world); bm.verts.ensure_lookup_table(); keep=[(w[v.index]>.05 or fw[v.index]>.5) and (v.co-a).dot(ax)>-cuff for v in bm.verts]; bmesh.ops.delete(bm,geom=[v for v,k in zip(list(bm.verts),keep) if not k],context="VERTS")
    for _ in range(smooth): bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if not v.is_boundary],factor=.4,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    bm.normal_update()
    for v,d in [(v,v.normal.copy()) for v in bm.verts]: t=max(0,-(v.co-a).dot(ax))/cuff; v.co+=d*(off+.007*t)
    return new("glove",bm,mat,.002,0,1)
def bare(b,rig,z,hands=True):
    """Keep only the skin that shows: no body under the clothes to poke through."""
    b.vertex_groups.new(name="bare"); g=b.vertex_groups["bare"]; wh=weights(b,HANDS); hd=b.vertex_groups["body"].index
    inv=rig.matrix_world
    dg=bpy.context.evaluated_depsgraph_get(); keep=weights(b,NECK)
    sp=weights(b,["spine_03","clavicle_l","clavicle_r"]); a=[inv@rig.pose.bones["hand_"+s].head for s in "lr"]; e=[inv@rig.pose.bones["lowerarm_"+s].head for s in "lr"]; fo=weights(b,["lowerarm_l","lowerarm_r"])
    for v in b.data.vertices:
        if keep[v.index]>.02 or (hands and wh[v.index]>.02) or sp[v.index]>.4 and z: g.add([v.index],1,"REPLACE")
    m=b.modifiers.new("bare","MASK"); m.vertex_group="bare"; m.threshold=.5
