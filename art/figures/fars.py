"""Rough bodies that stand in for people far off and cast their shadows: one for each cut of top. usage: blender -b -P fars.py -- PIECESDIR
Made from the finished pieces: a coarse skin over all of them. Its corners say what they are, and the game gives the colours of the look: red the top, green the trousers, blue skin, no alpha hair, black boots."""
import bpy,bmesh,sys,os,time
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D=sys.argv[sys.argv.index("--")+1]
CUTS=dict(a=("top0",),b=("top4",),c=("top3",)); REST=[("legs0",(0,1,0)),("boots0",(0,0,0)),("head0",(0,0,1)),("hands",(0,0,1)),("hair2",(0,0,0,0))]
for cut,tops in CUTS.items():
    bpy.ops.wm.read_factory_settings(use_empty=True); src=[]; rig=None; sc=bpy.context.scene
    for f,c in [(t,(1,0,0)) for t in tops]+REST:
        was=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f"{D}/{'wr_' if f[:3] in('top','leg','boo') else ''}{f}.glb"); new=[o for o in bpy.data.objects if o not in was]
        for o in new:
            if o.type=="ARMATURE" and rig is None: rig=o; continue
            if o.type!="MESH" or not o.parent or o.name.split(".")[0] not in("outfit","skin","hair"): continue
            me=o.data; src.append((BVHTree.FromPolygons([o.matrix_world@v.co for v in me.vertices],[p.vertices[:] for p in me.polygons]),o,me,c,{g.index:g.name for g in o.vertex_groups}))
    bm=bmesh.new()
    for _,o,me,_,_ in src: k=len(bm.verts); [bm.verts.new(o.matrix_world@v.co) for v in me.vertices]; bm.verts.ensure_lookup_table(); [bm.faces.new([bm.verts[k+i] for i in p.vertices]) for p in me.polygons if len(set(p.vertices))==len(p.vertices)]
    m=bpy.data.meshes.new("far"); bm.to_mesh(m); bm.free(); F=bpy.data.objects.new("far",m); sc.collection.objects.link(F); bpy.context.view_layer.objects.active=F; F.select_set(True)
    s=F.modifiers.new("s","SOLIDIFY"); s.thickness=.02; s.offset=-1; r=F.modifiers.new("r","REMESH"); r.mode="VOXEL"; r.voxel_size=.02; bpy.ops.object.modifier_apply(modifier="s"); bpy.ops.object.modifier_apply(modifier="r")
    b=bmesh.new(); b.from_mesh(m); seen=set(); best=[]   # only the outside: the largest shell
    for v in b.verts:
        if v in seen: continue
        st=[v]; seen.add(v); isl=[]
        while st:
            x=st.pop(); isl.append(x)
            for e in x.link_edges:
                y=e.other_vert(x)
                if y not in seen: seen.add(y); st.append(y)
        if len(isl)>len(best): best=isl
    K=set(best); bmesh.ops.delete(b,geom=[v for v in b.verts if v not in K],context="VERTS"); b.to_mesh(m); b.free(); d=F.modifiers.new("d","DECIMATE"); d.ratio=1100/(2*len(m.polygons)); bpy.ops.object.modifier_apply(modifier="d")
    ca=m.color_attributes.new("Col","FLOAT_COLOR","POINT"); g={}
    for v in m.vertices:
        h,o,me,c,names=min(((t.find_nearest(v.co),o,me,c,n) for t,o,me,c,n in src),key=lambda q:q[0][3]); ca.data[v.index].color=(*c,1)[:4] if len(c)==3 else c; p=min(me.polygons[h[2]].vertices,key=lambda i:((o.matrix_world@me.vertices[i].co)-v.co).length)
        for w in me.vertices[p].groups: n=names[w.group]; g.setdefault(n,F.vertex_groups.get(n) or F.vertex_groups.new(name=n)).add([v.index],w.weight,"REPLACE")
    m.color_attributes.active_color=ca; m.materials.clear(); m.materials.append(bpy.data.materials.new("fig_far")); [setattr(p,"use_smooth",True) for p in m.polygons]; F.parent=rig; F.modifiers.new("a","ARMATURE").object=rig
    bpy.ops.object.select_all(action="DESELECT"); F.select_set(True); rig.select_set(True); bpy.ops.export_scene.gltf(filepath=f"{D}/far_{cut}.glb",export_format="GLB",use_selection=True,export_yup=True,export_animations=False,export_skins=True,export_vertex_color="ACTIVE",export_tangents=False); print("FAR",cut,len(m.polygons),"faces",len(m.vertices),"corners",flush=True)
