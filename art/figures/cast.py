"""The cast put up for approval. usage: blender -b -P cast.py -- name..."""
import sys,os,random; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from wear import *
UP=Vector((0,0,1)); GREY=False; Q=(("l",1),("r",-1))
def grey(m,n):
    i=n.inputs["Base Color"]
    if not i.links: return
    l=i.links[0].from_socket; h=m.node_tree.nodes.new("ShaderNodeMix"); h.data_type="RGBA"; h.inputs[0].default_value=.8; a=[x for x in h.inputs if x.type=="RGBA"]; m.node_tree.links.new(l,a[0]); a[1].default_value=(.3,.29,.28,1); m.node_tree.links.new([x for x in h.outputs if x.type=="RGBA"][0],i)
class Fig:
    def __init__(f,macro,skn,hair,brow,targets=(),lash="eyelashes02",hands=True,**st):
        clear(); f.b=human(targets=targets,**macro); skin(f.b,skn); f.rig=HumanService.add_builtin_rig(f.b,"game_engine"); bpy.context.view_layer.update(); f.first={n:(f.rig.matrix_world@p.head) for n,p in f.rig.pose.bones.items()}; f.cut=baked(f.b,"cut",1); stand(f.b,f.rig,**st); asset(f.b,"eyes","high-poly","Eyes"); asset(f.b,"eyebrows",brow,"Eyebrows"); asset(f.b,"eyelashes",lash,"Eyelashes"); f.hair=asset(f.b,"hair",hair,"Hair") if hair else None
        f.body=baked(f.b,"col",1); f.body.hide_render=f.cut.hide_render=True; f.cut.shape_key_add(name="Basis"); k=f.cut.shape_key_add(name="stand",from_mix=False); assert len(f.cut.data.vertices)==len(f.body.data.vertices)
        for i,v in enumerate(f.body.data.vertices): k.data[i].co=v.co
        bare(f.b,f.rig,True,hands)
    def tame(f):
        """Hair is not chrome."""
        for m in f.b.data.materials:
            for n in m.node_tree.nodes:
                if n.type=="GROUP":
                    for k,v in (("Roughness",.56),("Clearcoat",.03),("SSS strength",.1),("Pore strength",.3)):
                        if k in n.inputs: n.inputs[k].default_value=v
        for o in bpy.data.objects:
            if o.type=="MESH" and any(k in o.name for k in ("short","ponytail","eyebrow","bob","afro","braid")):
                for m in o.data.materials:
                    for n in m.node_tree.nodes:
                        if n.type=="BSDF_PRINCIPLED": n.inputs["Roughness"].default_value=.62; n.inputs["Specular IOR Level"].default_value=.18; GREY and grey(m,n)
    def j(f,n,tail=False): p=f.rig.pose.bones[n]; return f.rig.matrix_world@(p.tail if tail else p.head)
    def neckplane(f,up=.0): c=f.j("neck_01").lerp(f.j("head"),.25+up); return (c+Vector((0,-.01,0)),(0,-.38,1),.095)
    def ankles(f,z=.2,r=.085):
        L=[]
        for s in "lr": a,k=f.j("foot_"+s),f.j("calf_"+s); p=k.lerp(a,(k.z-z)/(k.z-a.z)); L.append((p,(0,0,-1),r))
        return L
    def wrists(f,back=.012,first=False):
        j=f.first.get if first else f.j
        return [(j("hand_"+s)-(j("hand_"+s)-j("lowerarm_"+s)).normalized()*back,(j("hand_"+s)-j("lowerarm_"+s)),.06) for s in "lr"]
def pins(g,w=.03,hold=1):
    R=[(Vector(r[:3]),Vector(r[3:6]),r[6]) for r in g["rims"] if not (r[5]<-.9 and r[6]>.12)]
    return lambda c: hold*max(0,1-min([abs((c-p).dot(n)) if (c-p).length<max(r*2,.15) else 9 for p,n,r in R])/w)
def collar(f,on,mat,h=.045,flare=.01,gap=.007,c=None): 
    c=f.neckplane()[0]; ax=Vector((0,-.38,1)).normalized(); return around(On(f.body),c-ax*.022,ax,[(-.018,.005),(-.006,.008),(0,gap+.012),(h*.35,gap+.006),(h,gap+flare)],mat,.005,ease=8,name="collar",inside=False)
def studio2(): 
    studio(56); fl=bpy.data.meshes.new("fl"); P=[(-9,0),(2.2,0)]+[(2.2+2*math.sin(a),2-2*math.cos(a)) for a in [i/16*math.pi/2 for i in range(1,17)]]+[(4.2,9)]; V=[(x,y,z) for y,z in P for x in (-12,12)]; fl.from_pydata(V,[],[(2*i,2*i+1,2*i+3,2*i+2) for i in range(len(P)-1)]); o=bpy.data.objects.new("fl",fl); bpy.context.scene.collection.objects.link(o); fl.materials.append(plain("floor","4a4f54",.9)); [setattr(p,"use_smooth",True) for p in fl.polygons]
    light((-1.6,-3,2.7),(0,0,1.2),150,1.1,(1,.96,.9)); light((3,-1.8,1.6),(0,0,1.1),45,2,(.85,.93,1)); light((1.6,2.6,2.7),(0,0,1.35),170,1); light((-2.2,2,2),(0,0,1.2),70,1,(.8,.9,1))
def work(f,m,slack=.13,z=None,tuck=True,fat=0,name="coverall"):
    """A pair of overalls, tucked into the boots."""
    z=z or f.j("pelvis").z+.1
    def off(c,n): t=max(0,min(1,(.32-c.z)/.1)); return (.014+fat+.008*(c.z<z-.1))*(1-t)+.004*t
    g=garment(f.cut,name,[(HANDS,.5),(FEET,.5),(["head"],.4)],off,smooth=10,res=.0098,planes2=[f.neckplane(),*f.wrists(first=True),*f.ankles()]); g["z"]=z
    drape(g,f.cut,pins(g),waist=(z,.1,.3),grow=slack,stiff=8,bend=.08); [cinch(g,p,UP,.04,.07,.17,.022) for p,_,_ in f.ankles(.212)]; cutout(g,lambda c:c.z<.212); finish(g,m); return g
def zipper(on,f,z0,z1,met,dark,x=0): 
    strap(on,[(x,-.5,z1),(x,-.5,(z0+z1)/2),(x,-.5,z0)],.012,met,.0015,.0022,ray=(0,1,0)); [strap(on,[(x+q*.012,-.5,z1),(x+q*.012,-.5,(z0+z1)/2),(x+q*.012,-.5,z0)],.011,dark,.0018,.001,ray=(0,1,0)) for q in (-1,1)]
def belted(on,z,lea,met,w=.044,o=.004): around(on,(0,0,z-w/2),UP,[(0,o),(w/2,o+.001),(w,o)],lea,.004,name="belt",ease=10); p,_=on.ray((0,-1,z),(0,1,0)); box(p+Vector((0,-.012,0)),(w*1.15,.009,w*1.12),met,.004); box(p+Vector((0,-.0155,0)),(w*.7,.006,w*.6),lea,.002)
def pouch(on,z,x,mat,w=.075,h=.1,d=.036):
    p,_=on.ray((0,0,z),(math.copysign(1,x),-.12,0)); n=Vector((math.copysign(1,x),-.12,0)).normalized(); r=math.degrees(math.atan2(n.x,-n.y)); q=p+n*(d/2+.004)-Vector((0,0,h*.3)); box(q,(w,d,h),mat,.01,(0,0,r)); box(q+n*.003+Vector((0,0,h*.3)),(w+.005,d+.004,h*.42),mat,.008,(0,0,r))
def boots(f,mat,sole,top=.25,off=.012,trim=None):
    for s,q in Q:
        o=boot(f.body,f.rig,s,mat,sole,top=top,off=off); on=On(o); a=f.j("foot_"+s); k=f.j("calf_"+s); p=k.lerp(a,(k.z-top+.04)/(k.z-a.z))
        if trim: around(on,p,UP,[(-.012,.002),(.03,.007),(.036,.002)],trim,.005,maxr=.15,ease=10); [strap(on,[a+Vector((dx,-.3,zz)) for dx in (-.04,-.013,.013,.04)],.01,trim,.0025,.0015,ray=(0,1,0),step=.004) for zz in (.1,.125,.15,.175)]
def mats():
    return dict(dark=cloth("dark","2b3036",rough=.8),lea=cloth("lea","4a3524",.36,.5,.6,"leather"),blk=cloth("blk","1b1b1c",.36,.5,.55,"leather"),met=plain("steelm","9a9a96",.35,1),rub=cloth("rub","1c1d1e",.35,.6,.75,"rubber",.2),band=cloth("band","c4511f",.1))
def crew():
    f=Fig(dict(gender=1,age=.58,muscle=.6,weight=.5,race=dict(caucasian=.75,asian=.25)),"middleage_caucasian_male","short02","eyebrow001",turn=-8,down=30); M=mats(); m=cloth("steel","5d6a75"); g=work(f,m); z=g["z"]; on=On(g); belted(on,z,M["lea"],M["met"]); pouch(on,z,.17,M["lea"]); pouch(on,z,-.17,M["lea"],.06,.12)
    collar(f,on,m); nz=f.neckplane()[0].z; zipper(on,f,z+.035,nz-.045,M["met"],M["dark"])
    for s,q in Q:
        patch(on,(q*.088,-.4,1.245),(0,1,0),.092,.1,m,.003,bulge=.005); patch(on,(q*.088,-.4,1.29),(0,1,0),.098,.034,m,.003,lift=.007,bulge=.004)
        k=f.j("calf_"+s); h=f.j("thigh_"+s); mid=h.lerp(k,.52); patch(on,mid+Vector((q*.4,0,0)),(-q,0,0),.12,.15,m,.003,bulge=.012); patch(on,mid+Vector((q*.4,0,.07)),(-q,0,0),.127,.04,m,.003,lift=.013,bulge=.004)
        patch(on,k+Vector((0,-.4,.0)),(0,1,0),.115,.17,M["dark"],.003,r=.03,follow=1,bulge=.002); e,a=f.j("upperarm_"+s),f.j("lowerarm_"+s); around(on,e.lerp(a,.5),a-e,[(-.02,.002),(.0,.0025),(.02,.002)],M["band"],.002,maxr=.12,ease=3); w=f.wrists(.03)["lr".index(s)]; around(on,w[0],w[1],[(-.018,.002),(.016,.002)],M["dark"],.003,maxr=.09,ease=6)
    strap(on,[(x,-.5,1.335) for x in (-.15,-.1,-.02,0,.02,.1,.15)],.022,M["band"],.0015,.0012,ray=(0,1,0)); boots(f,M["lea"],M["rub"],trim=M["blk"]); return f
def docker():
    f=Fig(dict(gender=0,age=.55,muscle=.65,weight=.5,race=dict(african=.8,caucasian=.2)),"young_african_female","short04","eyebrow002",turn=10,down=30,targets=(("eyebrows-angle-up",.5),)); M=mats(); m=cloth("ochre","6e5433"); g=work(f,m,fat=.002); z=g["z"]; on=On(g); collar(f,on,m,h=.035)
    hv=cloth("hiviz","c8501a",.08,.5,.75); ref=plain("reflect","c9cbc8",.25,.55); n0=f.neckplane()[0]
    v=garment(f.cut,"vest",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.75),(["upperarm_l","upperarm_r"],.62)],lambda c,n:.03,smooth=12,res=.0105,planes2=[((n0+Vector((0,-.01,-.004))),(0,-.45,1),.085),((0,0,z-.09),(0,0,-1),.26)]); drape(v,f.cut,pins(v,.02),grow=.05,stiff=16,bend=1.2,gap=.017,frames=30); vcut(v,1.2,.012,.33); tuck(g,v); on=On(g); finish(v,hv,.004); vo=On(v)
    for zz in (z+.0,z+.13): around(vo,(0,0,zz-.024),UP,[(0,.001),(.048,.001)],ref,.0012,ease=2,n=140) if False else [strap(vo,[(q*x,y,zz) for x,y in ((.02,-.5),(.08,-.5),(.13,-.4))],.045,ref,.0015,.006,ray=(0,1,0)) for q in (-1,1)]; strap(vo,[(x,.5,zz) for x in (-.13,-.06,0,.06,.13)],.045,ref,.001,.002,ray=(0,-1,0))
    for q in (-1,1): strap(vo,[(q*.1,-.5,zz) for zz in (z+.17,z+.24,z+.31,z+.37)],.04,ref,.001,.002,ray=(0,1,0)); strap(vo,[(q*.1,.5,zz) for zz in (z+.17,z+.24,z+.31,z+.38)],.04,ref,.001,.002,ray=(0,-1,0))
    patch(vo,(-.1,-.5,1.22),(0,1,0),.07,.08,hv,.003,lift=.004,bulge=.004); box(vo.ray((-.1,-1,1.27),(0,1,0))[0]+Vector((0,-.02,0)),(.045,.026,.09),M["blk"],.006); tube([vo.ray((-.112,-1,1.3),(0,1,0))[0]+Vector((0,-.02,d)) for d in (.0,.04,.08,.12)],.003,M["blk"])
    for s,q in Q: glove(f.body,f.rig,s,M["lea"],.0035,3,.05)
    # the helmet
    c=f.j("head")+Vector((0,.0,.088)); hat=plain("hat","d8a21c",.35); nt=lambda x:x; pr=[(math.sin(a)*.122,math.cos(a)) for a in [i/14*math.pi/2 for i in range(15)]]; o=lathe([(-.012,.111),(-.008,.114)]+[(h,r*.112) for h,r in pr],(0,0,0),UP,hat,96,"hat"); o.scale=(.92,1.12,1); o.location=c+Vector((0,.012,.0)); o.rotation_euler=(math.radians(-4),0,math.radians(10))
    bm=bmesh.new(); R=[]; 
    for t in (0,.35,.7,1): R.append([bm.verts.new((math.sin(a)*(.103+.006*t),-math.cos(a)*(.127+.045*t*max(0,math.cos(a))**1.2+.006*t),-.008-.012*t*max(0,math.cos(a))-.003*t)) for a in [i/96*math.tau for i in range(96)]])
    for a,b in zip(R,R[1:]): [bm.faces.new((a[i],a[(i+1)%96],b[(i+1)%96],b[i])) for i in range(96)]
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); b=new("brim",bm,hat,.0035); b.location=o.location; b.rotation_euler=o.rotation_euler
    for x,h,w in ((0,.006,.026),(-.032,.004,.012),(.032,.004,.012)): r=tube([(x,-.127*math.cos(a)*(1-abs(x)*2),.122*math.sin(a)+h-.004-abs(x)*.13) for a in [.55+i/16*(math.pi-1.1) for i in range(17)]],w/2,hat,"ridge"); r.location=o.location; r.rotation_euler=o.rotation_euler
    hz=f.j("head"); boots(f,M["blk"],M["rub"],trim=M["dark"]); return f
def medic():
    f=Fig(dict(height=.66,gender=0,age=.62,muscle=.45,weight=.5,race=dict(asian=.9,caucasian=.1),),"middleage_asian_female","ponytail01","eyebrow001",turn=-6,down=30,targets=(("eyebrows-angle-up",.7),)); M=mats(); m=cloth("scrub","3f7f7c"); g=work(f,m,slack=.1); z=g["z"]; coat=cloth("coat","cfd2cc",.08,.45,.85,dirt=.18); n0=f.neckplane()[0]
    v=garment(f.cut,"coat",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.75)],lambda c,n:.024,smooth=10,res=.0105,planes2=[(n0+Vector((0,-.01,-.012)),(0,-.45,1),.12),*f.wrists(.02,True)],skirt=[(z+.05,.13,.1,.0),(z-.02,.17,.135,.0),(z-.15,.215,.175,.0),(z-.45,.25,.21,.0)],slit=(z+.35,.006)); drape(v,f.cut,pins(v,.02),grow=.05,stiff=12,bend=.5,gap=.012,frames=38); vcut(v,z+.12,.008,.2,False); tuck(g,v); finish(v,coat,.003); on=On(v)
    for s,q in Q:
        strap(on,[(q*(.012+.01),-.5,z+.12),(q*.045,-.5,z+.22),(q*.075,-.5,z+.31),(q*.085,-.4,n0.z-.06)],.05,coat,.004,.002,ray=(0,1,0)); patch(on,(q*.13,-.5,z-.08),(0,1,0),.13,.14,coat,.003,bulge=.006); w=f.wrists(.045)["lr".index(s)]; around(on,w[0],w[1],[(-.02,.003),(.022,.004)],coat,.003,maxr=.1,ease=6)
    patch(on,(.1,-.5,z+.23),(0,1,0),.075,.085,coat,.003,bulge=.004); p,_=on.ray((.085,-1,z+.27),(0,1,0)); box(p+Vector((0,-.007,-.01)),(.007,.007,.08),M["met"],.002); red=plain("redc","b3261c",.6); patch(on,(-.1,-.5,z+.25),(0,1,0),.045,.013,red,.001,r=.001,lift=.002); patch(on,(-.1,-.5,z+.25),(0,1,0),.013,.045,red,.001,r=.001,lift=.0025); collar(f,On(g),m,h=.02,flare=.004); box(on.ray((-.1,-1,z+.17),(0,1,0))[0]+Vector((0,-.006,0)),(.055,.004,.082),plain("card","d9dcd8",.3),.003); box(on.ray((-.1,-1,z+.185),(0,1,0))[0]+Vector((0,-.009,0)),(.026,.002,.03),plain("photo","5a6a72",.4),.001)
    c=n0+Vector((0,.0,-.0)); ox=On(g,v); tube([c+Vector((x*.062,y,h)) for x,y,h in ((1.7,-.13,-.24),(1.6,-.11,-.12),(1.35,-.065,-.01),(1.1,.03,.045),(0,.085,.055),(-1.1,.03,.045),(-1.35,-.065,-.01),(-1.6,-.11,-.12),(-1.45,-.14,-.22))],.0048,M["blk"],"scope"); boots(f,plain("clog","d5d7d3",.45),M["rub"],top=.24,off=.008,trim=None); return f
def broker():
    global GREY; GREY=True
    f=Fig(dict(gender=1,age=.82,muscle=.45,weight=.62,race=dict(african=.35,caucasian=.65)),"old_caucasian_male","short04","eyebrow004",turn=7,down=31); M=mats(); m=cloth("trouser","23262c",.06,.4,.8,dirt=.1); g=work(f,m,slack=.08); z=g["z"]; coat=cloth("coat","2c2029",.07,.45,.75,dirt=.1); n0=f.neckplane()[0]; gold=plain("brass","b98a3e",.3,1); lin=cloth("lining","7a3a26",.06,.4,.6,dirt=.05)
    v=garment(f.cut,"coat",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.75)],lambda c,n:.026,smooth=14,res=.0108,planes2=[(n0+Vector((0,-.01,.0)),(0,-.4,1),.115),*f.wrists(.006,True)],skirt=[(z+.05,.13,.1,-.01),(z-.02,.18,.145,-.01),(z-.2,.22,.185,-.01),(z-.55,.255,.225,-.01)]); drape(v,f.cut,pins(v,.02),waist=(z+.04,.04,.24),grow=.045,stiff=16,bend=1.2,gap=.012,frames=38); tuck(g,v); finish(v,coat,.004); on=On(v); collar(f,on,coat,h=.055,flare=.012,gap=.012); collar(f,on,lin,h=.05,flare=.006,gap=.005)
    strap(on,[(-.055,-.5,n0.z-.045),(-.06,-.5,1.2),(-.05,-.5,z),(-.05,-.6,z-.25),(-.05,-.6,z-.5)],.018,lin,.002,.0015,ray=(0,1,0)); [lathe([(0,0),(0,.011),(.003,.012),(.006,.009),(.007,0)],on.ray((-.025,-1,zz),(0,1,0))[0]+Vector((0,-.001,0)),(0,-1,0),gold,32) for zz in (1.38,1.29,1.2,1.11)]; strap(on,[(.1-.03,-.5,1.3),(.1,-.5,1.302),(.13,-.5,1.3)],.012,lin,.002,.0015,ray=(0,1,0))
    for s,q in Q: patch(on,(q*.13,-.5,z-.1),(0,1,0),.12,.05,coat,.003,bulge=.003); w=f.wrists(.03)["lr".index(s)]; around(on,w[0],w[1],[(-.03,.004),(.022,.005)],coat,.003,maxr=.1,ease=8); around(on,w[0],w[1],[(-.036,.004),(-.03,.005)],lin,.002,maxr=.1,ease=8); e,a=f.j("clavicle_"+s),f.j("upperarm_"+s); strap(on,[(q*.09,-.03,1.6),(q*.13,-.025,1.6),(q*.17,-.02,1.55)],.05,coat,.004,.002)
    boots(f,plain("shoe","15110f",.22),M["rub"],top=.24,off=.007); return f
def guard():
    f=Fig(dict(gender=1,age=.6,muscle=.8,weight=.55,race=dict(african=1)),"middleage_african_male",None,"eyebrow007",turn=-9,down=28); M=mats(); m=cloth("navy","232c3b"); g=work(f,m,slack=.12,fat=.002); z=g["z"]; on=On(g); belted(on,z,M["blk"],M["met"],.05); collar(f,on,m,h=.04); pl=cloth("plate","3a4148",.8,.4,.5,"paint",.35); wb=cloth("web","15171a",.06,.5,.8)
    F=patch(on,(0,-.5,1.2),(0,1,0),.31,.36,wb,.012,r=.05,follow=.85,lift=.004,bulge=.006,n=26); patch(on,(0,-.5,1.25),(0,1,0),.255,.235,pl,.012,r=.045,follow=.5,lift=.018,bulge=.012,n=24); patch(on,(0,.5,1.2),(0,-1,0),.31,.38,wb,.012,r=.05,follow=.85,lift=.004,n=26); patch(on,(0,.5,1.24),(0,-1,0),.25,.26,pl,.012,r=.045,follow=.5,lift=.018,n=20)
    for q in (-1,1):
        strap(on,[(q*.105,-.2,1.36),(q*.11,-.1,1.5),(q*.11,0,1.56),(q*.11,.1,1.5),(q*.105,.22,1.35)],.05,wb,.007,.004,smooth=30); pass
    for zz in (1.09,1.17): around(on,(0,0,zz),UP,[(-.017,.003),(.017,.003)],wb,.004,ease=8)
    for x in (-.095,-.032,.032): p,_=on.ray((x,-1,1.085),(0,1,0)); box(p+Vector((0,-.036,0)),(.055,.03,.095),wb,.008); box(p+Vector((0,-.038,.034)),(.058,.033,.036),wb,.007)
    p,_=on.ray((.098,-1,1.3),(0,1,0)); box(p+Vector((0,-.052,-.0)),(.05,.028,.085),M["blk"],.006); tube([p+Vector((.014,-.052,h)) for h in (.04,.08,.14)],.0035,M["blk"]); box((-.055,on.ray((-.055,-1,1.315),(0,1,0))[0].y-.047,1.31),(.085,.003,.024),plain("badge","c7c9c4",.4),.002)
    for s,q in Q:
        k=f.j("calf_"+s); patch(on,k+Vector((0,-.4,.0)),(0,1,0),.12,.16,pl,.01,r=.045,follow=.55,lift=.006,bulge=.012); [strap(on,[k+Vector((q2*.02,y,zz)) for q2,y in ((-3.4,-.03),(-4.5,.03),(0,.1),(4.5,.03),(3.4,-.03))],.018,wb,.003,.002) for zz in (-.045,.05)]; sh,el=f.j("upperarm_"+s),f.j("lowerarm_"+s); patch(on,sh.lerp(el,.3)+Vector((q*.4,0,0)),(-q,0,0),.12,.15,pl,.008,r=.04,follow=.8,lift=.006,bulge=.006); glove(f.body,f.rig,s,M["blk"],.003,2,.05)
        w=f.wrists(.03)["lr".index(s)]
    h=f.j("thigh_r"); p,_=on.ray((-1,0,h.z-.1),(1,0,0)); box(p+Vector((-.022,-.01,0)),(.036,.07,.19),M["blk"],.01); box(p+Vector((-.026,.0,.125)),(.028,.05,.075),M["blk"],.008,(-14,0,0)); around(on,h+Vector((0,0,-.13)),UP,[(-.018,.002),(.018,.002)],wb,.003,maxr=.16,ease=6); strap(on,[(-.17,-.01,z),(-.2,-.01,z-.08)],.04,wb,.004,.002)
    boots(f,M["blk"],M["rub"],trim=M["dark"]); return f
def suit():
    f=Fig(dict(gender=1,age=.55,muscle=.6,weight=.5,race=dict(caucasian=.4,african=.6)),"middleage_african_male","short04","eyebrow004",hands=False,down=25,roll=36); z=f.j("pelvis").z+.1
    white=cloth("white","c9c5b8",.09,.7,.8,dirt=.4); grey=cloth("grey","6b6f70",.09,.7,.8); rub=cloth("rub","202224",.35,.6,.7,"rubber",.25); shell=cloth("shell","bdb9ad",1.1,.25,.42,"paint",.45); steel=plain("steelm","a5a5a0",.32,1); dark=plain("dk","17191b",.5); band=cloth("band","c4511f",.1); red=plain("red","a02a18",.4)
    def off(c,n): t=max(0,min(1,(.36-c.z)/.12)); return (.03+.012*max(0,1-abs(c.z-1.15)/.3))*(1-t)+.012*t
    g=garment(f.cut,"suitcloth",[(HANDS,.5),(FEET,.5),(["head"],.4)],off,smooth=22,res=.0115,planes2=[(f.neckplane()[0]-Vector((0,0,.0)),(0,-.2,1),.13),*[(c,n,.075) for c,n,_ in f.wrists(.035,True)],*f.ankles(.2,.1)])
    drape(g,f.cut,pins(g,.03),waist=(z,.06,.3),grow=.085,stiff=22,bend=2.2,pres=.6); J=[]
    for s,q in Q:
        sh,el,wr=f.j("upperarm_"+s),f.j("lowerarm_"+s),f.j("hand_"+s); hip,kn,an=f.j("thigh_"+s),f.j("calf_"+s),f.j("foot_"+s)
        for a,b,c,r,l in ((sh,el,wr,.066,.07),(hip,kn,an,.094,.09)): u=(b-a).normalized(); v=(c-b).normalized(); cinch(g,b-u*l,u,r*.98,.06,r*1.9); cinch(g,b+v*l,v,r*.9,.06,r*1.9); J.append((a,b,c,u,v,r,l))
        cinch(g,wr-(wr-el).normalized()*.045,wr-el,.05,.05,.1,.02)
    def hid(p):
        for a,b,c,u,v,r,l in J:
            d=p-b
            if d.dot(u)>-l and d.dot(v)<l and d.length<l*1.75: return True
        return False
    cutout(g,hid); finish(g,white,.004); on=On(g); seam=cloth("seam","8f8c82",.09)
    for s,q in Q:
        sh,el,wr=f.j("upperarm_"+s),f.j("lowerarm_"+s),f.j("hand_"+s); hip,kn,an=f.j("thigh_"+s),f.j("calf_"+s),f.j("foot_"+s)
        # bellows at the elbows and knees, between hard rings
        for a,b,c,r,l in ((sh,el,wr,.066,.07),(hip,kn,an,.094,.09)):
            u=(b-a).normalized(); v=(c-b).normalized(); bel=tube([b-u*l,b-u*l*.4,b+v*l*.4,b+v*l],lambda t,r=r:r*(1-.06*t),rub,ribs=9,amp=.012)
            for p,ax,e in ((b-u*l,u,1),(b+v*l,v,.94)): lathe([(-.012,r*e-.012),(-.012,r*e+.007),(-.006,r*e+.011),(.006,r*e+.011),(.012,r*e+.007),(.012,r*e-.012)],p,ax,steel)
        u=(el-sh).normalized(); around(on,sh+u*.055,u,[(-.012,.002),(-.008,.009),(.008,.009),(.012,.002)],shell,.004,maxr=.17,ease=12); around(on,sh+u*.118,u,[(-.02,.002),(.02,.002)],band,.0025,maxr=.15,ease=4)
        w=(wr-el).normalized(); c=wr-w*.045; lathe([(-.03,.044),(-.03,.054),(-.012,.056),(-.01,.06),(.004,.06),(.006,.055),(.022,.055),(.022,.042)],c,w,steel); glove(f.body,f.rig,s,rub,.0065,3,.045)
        # cuff display, thigh pocket, seams, knee pad, boots
        fm=el.lerp(wr,.56); patch(on,fm+Vector((q*.12,-.3,.03)),(-q*.32,1,-.05),.075,.1,shell,.014,r=.01,follow=.1,lift=.004); patch(on,fm+Vector((q*.12,-.3,.033)),(-q*.32,1,-.05),.052,.06,plain("scr"+s,"0d1a20",.12),.002,r=.004,follow=.1,lift=.021)
        mid=hip.lerp(kn,.46); patch(on,mid+Vector((q*.4,0,0)),(-q,0,0),.14,.17,grey,.006,bulge=.018); patch(on,mid+Vector((q*.4,0,.08)),(-q,0,0),.147,.05,grey,.005,lift=.017,bulge=.005)
        patch(On(bel),kn+Vector((0,-.4,.0)),(0,1,0),.12,.13,shell,.012,r=.045,follow=.6,lift=.006,bulge=.012); bo=boot(f.body,f.rig,s,grey,rub,top=.29,off=.026); bn=On(bo); pp=kn.lerp(an,(kn.z-.25)/(kn.z-an.z)); around(bn,pp,UP,[(-.014,.002),(.0,.006),(.014,.002)],steel,.004,maxr=.17,ease=12); [around(bn,Vector((an.x,an.y+(.0 if zz>.12 else -.0),zz)),UP,[(-.014,.002),(.014,.002)],rub,.003,maxr=.2,ease=6) for zz in (.185,)]; strap(bn,[an+Vector((x,-.4,.13)) for x in (-.05,-.02,.02,.05)],.026,rub,.004,.002,ray=(0,1,0))
        strap(on,[hip+Vector((-q*.01,-.4,-.08)),hip.lerp(kn,.45)+Vector((0,-.4,0)),kn+Vector((0,-.4,.12))],.007,seam,.0015,ray=(0,1,0)); strap(on,[kn+Vector((0,-.4,-.12)),kn+Vector((0,-.4,-.2)),kn+Vector((0,-.4,-.26))],.007,seam,.0015,ray=(0,1,0)); around(on,hip.lerp(kn,.2),kn-hip,[(-.004,.003),(.004,.003)],seam,.002,maxr=.17,ease=1); 
        lathe([(-.012,.0),(-.012,.02),(.0,.02),(.004,.016),(.004,0)],(q*.115,-.205,1.31),(0,-1,0),steel,32)
        tube([(q*.115,-.21,1.3),(q*.15,-.235,1.2),(q*.19,-.19,1.12),(q*.235,-.03,1.13),(q*.19,.15,1.2)],.0115,rub,ribs=70,amp=.004)
    # hard upper body: a yoke round the shoulders and chest, the neck ring
    nc=f.neckplane()[0]; nax=Vector((0,-.12,1)).normalized(); R0=.118; lathe([(-.03,R0+.028),(-.02,R0+.034),(-.006,R0+.022),(.0,R0+.02),(.018,R0+.02),(.022,R0+.012),(.022,R0-.004),(-.03,R0-.004)],nc,nax,steel,96)
    patch(on,(0,-.5,1.24),(0,1,0),.33,.25,shell,.012,r=.05,follow=.5,lift=.012,bulge=.018,n=26); patch(on,(0,.5,1.24),(0,-1,0),.36,.42,shell,.012,r=.05,follow=.3,lift=.004,n=20)
    for s,q in Q: strap(on,[(q*.115,-.24,1.33),(q*.13,-.16,1.48),(q*.135,0,1.56),(q*.13,.16,1.5),(q*.12,.26,1.4)],.045,grey,.005,.004,smooth=40); strap(on,[(q*.13,-.2,1.15),(q*.15,-.2,1.07),(q*.17,-.12,z+.03)],.03,grey,.004,.004)
    p,_=on.ray((0,-1,1.17),(0,1,0)); y=p.y-.05; box((0,y-.012,1.17),(.21,.075,.115),shell,.014); box((-.042,y-.05,1.185),(.085,.006,.05),dark,.003); box((-.042,y-.0535,1.185),(.074,.002,.04),plain("scr","0e2a33",.1),.0009)
    for i in range(3): box((.03+i*.024,y-.052,1.2),(.016,.008,.014),(red,dark,dark)[i],.003)
    for i in range(2): lathe([(0,.013),(.012,.012),(.014,.009),(.014,0)],(.042+i*.036,y-.049,1.16),(0,-1,0),dark,24); box((.042+i*.036,y-.0635,1.166),(.002,.002,.01),shell,.0005)
    around(on,(0,0,z-.02),UP,[(0,.004),(.022,.006),(.044,.004)],grey,.005,name="belt",ease=10); p,_=on.ray((0,-1,z),(0,1,0)); box(p+Vector((0,-.016,0)),(.06,.012,.055),steel,.004)
    # the pack
    p,_=on.ray((0,1,1.25),(0,-1,0)); y=p.y+.105; box((0,y,1.245),(.36,.19,.5),shell,.045,seg=6); box((0,y+.06,1.14),(.27,.11,.2),grey if False else plain("slate","3d444a",.55),.02); [box((0,y+.117,1.075+i*.026),(.22,.006,.01),dark,.002) for i in range(6)]; box((0,y+.094,1.36),(.27,.012,.05),band,.004)
    for s,q in Q: lathe([(0,0),(0,.05),(.02,.057),(.38,.057),(.41,.045),(.425,.02),(.44,.02),(.445,0)],(q*.175,y+.03,1.03),UP,plain("tank","59636b",.4),48); [lathe([(-.006,.0575),(-.006,.0605),(.006,.0605),(.006,.0575)],(q*.175,y+.03,zz),UP,steel,48) for zz in (1.1,1.33)]
    tube([(-.05,y,1.49),(-.045,y,1.525),(.045,y,1.525),(.05,y,1.49)],.008,steel); tube([(.09,y-.02,1.485),(.1,y-.05,1.54),(.09,y-.12,1.55),(.075,nc.y+.13,1.55)],.013,rub,ribs=26,amp=.004)
    helmet(f,nc,nax,shell,steel,rub,dark,band); return f
def helmet(f,nc,nax,shell,steel,rub,dark,band):
    """A pressed shell round a wide curved visor; the face shows through it."""
    c=f.j("head")+Vector((0,-.02,.075)); rx,ry,rz=.142,.168,.168; N,M=120,90; nb=nc.z+.004
    def pt(th,ph,k=1): 
        x,y,z=math.sin(th)*math.cos(ph),-math.cos(th)*math.cos(ph),math.sin(ph); s=1.0
        # a little squarer than a ball
        l=(abs(x)**2.4+abs(y)**2.4+abs(z)**2.4)**(1/2.4); P=c+Vector((x*rx,y*ry,z*rz))*(1/l)*.98*k
        if ph<-.35: t=min(1,(-.35-ph)/.75); e=nc+nax*.01; R=.127*k; tgt=Vector((e.x+math.sin(th)*R,e.y-math.cos(th)*R,nb+.0)); w=t*t*(3-2*t); P=P.lerp(tgt,w)
        return P
    def inside(th,ph): a=abs(th)/1.12; b=(ph-.03)/(.56 if ph>.03 else .52); return (a**3.2+abs(b)**3.2)**(1/3.2)
    phs=lambda j,m,lo=-1.1,hi=math.pi/2: lo+(hi-lo)*j/m
    # visor lip laid out as rays from the middle of the opening, so its edge is a clean curve
    def lip(k,t): 
        a=k/160*math.tau; ca,sa=math.cos(a),math.sin(a); r=1/((abs(ca)/1.12)**3.2+(abs(sa)/(.56 if sa>0 else .52))**3.2)**(1/3.2); return r*ca*t,.03+r*sa*t
    bm=bmesh.new(); rows=[]
    ts=[1.0,1.015,1.04]
    for t in ts: rows.append([bm.verts.new(pt(*lip(k,t),1.0+(.0 if t>1 else -.03))) for k in range(160)])
    # from the opening's rim out to the back of the head: blend ray ends towards the back pole
    S=46
    for i in range(1,S+1):
        w=i/S; row=[]
        for k in range(160):
            th,ph=lip(k,1.04); a=k/160*math.tau; 
            v=pt(th,ph)-c; d0=Vector((math.sin(th)*math.cos(ph),-math.cos(th)*math.cos(ph),math.sin(ph))); f0=Vector((0,-1,0)); ang=d0.angle(f0); ax=f0.cross(d0).normalized(); from_=ang+(math.pi-.0005-ang)*w; d=(f0*math.cos(from_)+ax.cross(f0)*math.sin(from_)); 
            ph2=math.asin(max(-1,min(1,d.z))); th2=math.atan2(d.x,-d.y); row.append(bm.verts.new(pt(th2,max(ph2,-1.1))))
        rows.append(row)
    for a,b in zip(rows,rows[1:]): [bm.faces.new((a[k],a[(k+1)%160],b[(k+1)%160],b[k])) for k in range(160)]
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0004); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); o=new("shell",bm,shell,.004,0,0,offset=-1); 
    bm=bmesh.new(); rr=[[bm.verts.new(pt(*lip(k,t),e)) for k in range(160)] for t,e in ((.985,.975),(.985,1.012),(1.0,1.024),(1.035,1.024),(1.05,1.012),(1.05,.985))]
    for a,b in zip(rr,rr[1:]): [bm.faces.new((a[k],a[(k+1)%160],b[(k+1)%160],b[k])) for k in range(160)]
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); new("gasket",bm,rub)
    glass=bpy.data.materials.new("visor"); glass.use_nodes=True; n=glass.node_tree.nodes; l=glass.node_tree.links; tr=n.new("ShaderNodeBsdfTransparent"); tr.inputs[0].default_value=(.62,.5,.32,1); gl=n.new("ShaderNodeBsdfGlossy"); gl.inputs["Color"].default_value=(1,.86,.6,1); gl.inputs["Roughness"].default_value=.03; mx=n.new("ShaderNodeMixShader"); lw=n.new("ShaderNodeLayerWeight"); lw.inputs[0].default_value=.35; l.new(lw.outputs["Fresnel"],mx.inputs[0]); l.new(tr.outputs[0],mx.inputs[1]); l.new(gl.outputs[0],mx.inputs[2]); l.new(mx.outputs[0],n["Material Output"].inputs[0])
    bm=bmesh.new(); rr=[[bm.verts.new(pt(*lip(k,t),.985)) for k in range(160)] for t in [i/16 for i in range(1,17)]]; mid=bm.verts.new(pt(0,.03,.985))
    for a,b in zip(rr,rr[1:]): [bm.faces.new((a[k],a[(k+1)%160],b[(k+1)%160],b[k])) for k in range(160)]
    [bm.faces.new((mid,rr[0][k],rr[0][(k+1)%160])) for k in range(160)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces); new("visor",bm,glass)
    on=On(o); strap(on,[c+Vector((0,-.12,.2)),c+Vector((0,-.02,.25)),c+Vector((0,.12,.2)),c+Vector((0,.25,.05)),c+Vector((0,.24,-.05))],.045,band,.0015,.0008)
    glow=bpy.data.materials.new("glow"); glow.use_nodes=True; glow.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value=(1,.93,.8,1); glow.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value=2.5
    for q in (-1,1):
        x=c.x+q*(rx+.012); box((x,c.y-.01,c.z+.075),(.034,.095,.046),dark,.01); lathe([(0,.0),(0,.0185),(.01,.0185),(.012,.0165),(.004,.0145)],(x,c.y-.058,c.z+.075),(0,-1,0),steel,32); lathe([(0,.0145),(.001,0)],(x,c.y-.0635,c.z+.075),(0,-1,0),glow,32); lathe([(-.01,.036),(.006,.036),(.011,.03),(.011,.022),(.016,.02),(.016,0)],(c.x+q*(rx-.002),c.y+.03,c.z-.03),(q,0,0),steel,48)
CAST={"crew":crew,"suit":suit,"docker":docker,"medic":medic,"broker":broker,"guard":guard}
if __name__=="__main__":
    for n in sys.argv[sys.argv.index("--")+1:]:
        f=CAST[n](); studio2(); dg=bpy.context.evaluated_depsgraph_get(); f.tame(); print("TRIS",n,sum(sum(len(p.vertices)-2 for p in o.evaluated_get(dg).data.polygons) for o in bpy.data.objects if o.type=="MESH" and not o.hide_render)); bpy.ops.wm.save_as_mainfile(filepath=W+n+".blend")
        hz=f.j("head").z+.06; shot(W+n+"_full.png",(0,0,.93),(1.5,-5,1.25),92,900,1200); shot(W+n+"_face.png",(0,-.03,hz-.03),(.42,-1.5,hz+.03),85,900,900)
        if n=="suit": bpy.data.objects["fl"].rotation_euler.z=math.pi; shot(W+n+"_back.png",(0,0,.95),(-1.9,3.0,1.35),62,900,1200)
