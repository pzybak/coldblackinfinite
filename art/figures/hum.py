"""Shared: make a human from the CC0 base mesh, with skin, eyes, hair; a small photo studio."""
import bpy, sys, math, os, time
from mathutils import Vector
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService
HERE=os.path.dirname(os.path.abspath(__file__)); W=os.path.join(HERE,"..",".cache","figures","")   # everything made on the way goes here: art/.cache is not in git
S=W+"makehuman/"
def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def human(gender,age,muscle,weight,race,targets=(),height=.5,cup=.4):
    r=dict(asian=0,caucasian=0,african=0); r.update(race)
    return_=HumanService.create_human(macro_detail_dict=dict(gender=gender,age=age,muscle=muscle,weight=weight,proportions=.6,height=height,cupsize=cup,firmness=.5,race=r))
    for n,v in targets: 
        p=TargetService.target_full_path(n); assert p,n; TargetService.load_target(return_,p,weight=v,name=n)
    return return_
def asset(b,kind,name,t="Clothes",sub=1): return HumanService.add_mhclo_asset(f"{S}{kind}/{name}/{name}.mhclo",b,asset_type=t,subdiv_levels=sub)
def skin(b,name): HumanService.set_character_skin(f"{S}skins/{name}/{name}.mhmat",b,skin_type="ENHANCED_SSS")
def studio(samples=48,bg=(.05,.055,.062)):
    sc=bpy.context.scene; sc.render.engine="CYCLES"; sc.cycles.samples=samples; sc.cycles.use_denoising=True
    p=bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type="CUDA"; p.get_devices()
    for d in p.devices: d.use=d.type=="CUDA"
    sc.cycles.device="GPU"; w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(*bg,1); w.node_tree.nodes["Background"].inputs[1].default_value=1
    sc.view_settings.view_transform="AgX"
def light(l,at,e,s,col=(1,1,1)):
    d=bpy.data.lights.new("a","AREA"); d.energy=e; d.size=s; d.color=col; o=bpy.data.objects.new("a",d); o.location=l; bpy.context.scene.collection.objects.link(o); o.rotation_euler=(Vector(at)-Vector(l)).to_track_quat("-Z","Y").to_euler(); return o
def shot(path,at,frm,lens,w,h):
    sc=bpy.context.scene; c=bpy.data.cameras.new("c"); c.lens=lens; o=bpy.data.objects.new("c",c); o.location=frm; o.rotation_euler=(Vector(at)-Vector(frm)).to_track_quat("-Z","Y").to_euler(); sc.collection.objects.link(o); sc.camera=o
    sc.render.resolution_x,sc.render.resolution_y=w,h; sc.render.filepath=path; t=time.time(); bpy.ops.render.render(write_still=True); print("SHOT",path,round(time.time()-t,1),"s")
