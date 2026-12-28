"""Teaches finished hands to close on things: works out the ways to hold and writes them into the model as shapes (morph targets), with where the held thing goes. usage: blender -b -P fingers.py -- BLEND GLB MESH PREFIX KEYS [PICTURE]
Each finger is bent joint by joint until it touches the thing; the thumb is laid against it from the other side. The model's vertices follow the finger bones of the figure it was made from, so nothing is baked again. Running it twice does no harm."""
import bpy,sys,os,json,struct,math,random
import numpy as np
from mathutils import Vector,Matrix,Quaternion
from mathutils.bvhtree import BVHTree
BLEND,GLB,MESH,WHO,KEYS=sys.argv[sys.argv.index("--")+1:][:5]; KEYS=KEYS.split(","); random.seed(4); say=lambda *a:print("FINGER",*a,flush=True); OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),"../../client/models/people/hands.json")
bpy.ops.wm.open_mainfile(filepath=BLEND); dg=bpy.context.evaluated_depsgraph_get(); rig=next(o for o in bpy.data.objects if o.type=="ARMATURE" and "Human" in o.name); k=rig.pose.bones; H=lambda n:rig.matrix_world@k[n].head; T=lambda n:rig.matrix_world@k[n].tail
col=bpy.data.objects["col"]; FIN=("index","middle","ring","pinky"); GLOVE=.0045 if WHO=="suit" else 0
# ---- the model file
d=open(GLB,"rb").read(); n=struct.unpack("<I",d[12:16])[0]; g=json.loads(d[20:20+n]); blob=bytearray(d[20+n+8:]); blob=blob[:g["buffers"][0]["byteLength"]]
def read(i): a=g["accessors"][i]; v=g["bufferViews"][a["bufferView"]]; o=v.get("byteOffset",0)+a.get("byteOffset",0); return np.frombuffer(bytes(blob[o:o+a["count"]*12]),np.float32).reshape(-1,3).copy()
nd=next(x for x in g["nodes"] if x["name"]==MESH and "mesh" in x); mesh=g["meshes"][nd["mesh"]]; prim=mesh["primitives"]; assert len(prim)==1; prim=prim[0]; PV=read(prim["attributes"]["POSITION"]); NV=read(prim["attributes"]["NORMAL"])
par={c:i for i,x in enumerate(g["nodes"]) for c in x.get("children",[])}
def at(i): t=np.array(g["nodes"][i].get("translation",[0,0,0]),float); return t+(at(par[i]) if i in par else 0)
JG={x["name"]:at(i) for i,x in enumerate(g["nodes"]) if "name" in x}
# game axes to the saved figure's: found from the joints both have
A_=[(f"{a}_{s}",f"{b}_{s}") for s in "lr" for a,b in (("fore","lowerarm"),("hand","hand"),("shin","calf"))]; gz=lambda p:np.array((-p[0],p[2],p[1])); hw=[(gz(JG[a]),np.array(H(b))) for a,b in A_]; K=np.linalg.norm(hw[0][1]-hw[2][1])/np.linalg.norm(hw[0][0]-hw[2][0]); OFF=np.mean([b-a*K for a,b in hw],0); err=max(np.linalg.norm(a*K+OFF-b) for a,b in hw); say("scale",round(K,4),"off",OFF.round(4),"joints agree to",round(err*1000,2),"mm"); assert err<.004
def back(p): q=(np.array(p)-OFF)/K; return np.array((-q[0],q[2],-q[1]))*np.array((1,1,-1))   # figure to game
def back_dir(v): return np.array((-v[0],v[2],v[1]))
X=np.stack([-PV[:,0],PV[:,2],PV[:,1]],1)*K+OFF
# ---- who follows which finger bone
names=[f"{f}_0{j}_{s}" for f in ("thumb",)+FIN for j in (1,2,3) for s in "lr"]; ix={col.vertex_groups[q].index:i for i,q in enumerate(names)}; CW=np.zeros((len(col.data.vertices),len(names)))
for v in col.data.vertices:
    for e in v.groups:
        if e.group in ix: CW[v.index,ix[e.group]]+=e.weight
CV=[col.matrix_world@v.co for v in col.data.vertices]; near=[i for i,c in enumerate(CV) if min((c-H("middle_01_"+s)).length for s in "lr")<.22]; S_=set(near); tri=[t.vertices[:] for t in (col.data.calc_loop_triangles() or col.data.loop_triangles) if all(i in S_ for i in t.vertices)]; tree=BVHTree.FromPolygons(CV,tri); W=np.zeros((len(X),len(names)))
for i,p in enumerate(X):
    h=tree.find_nearest(Vector(p),.03)
    if h[2] is None: continue
    a,b,c=tri[h[2]]; q=h[0]; A,B,C=CV[a],CV[b],CV[c]; m=(B-A).cross(C-A); q2=max(m.dot(m),1e-14); u=max(0,(C-B).cross(q-B).dot(m)/q2); v=max(0,(A-C).cross(q-C).dot(m)/q2); w=max(0,1-u-v); W[i]=u*CW[a]+v*CW[b]+w*CW[c]
say("vertices on the fingers",int((W.sum(1)>.05).sum()),"of",len(X))
# ---- one hand, and the ways it holds
class Hand:
    def __init__(h,s):
        h.s=s; h.J={f:[H(f"{f}_0{j}_{s}") for j in (1,2,3)]+[T(f"{f}_03_{s}")] for f in FIN+("thumb",)}; h.wr=H("hand_"+s); h.ax=(h.J["index"][0]-h.J["pinky"][0]).normalized(); h.mid=(h.J["middle"][0]+h.J["ring"][0])/2; h.out=(h.mid-h.wr).normalized(); h.pn=h.ax.cross(h.out).normalized(); h.ax=h.out.cross(h.pn).normalized()*(1 if h.out.cross(h.pn).dot(h.ax)>0 else -1)
        tips=sum((h.J[f][3] for f in FIN),Vector())/4
        if (tips-h.mid).dot(h.pn)<0: h.pn=-h.pn   # out of the palm
        h.sg=1 if (Quaternion(h.ax,.2)@h.out).dot(h.pn)>0 else -1; h.D={}
    def chain(h,f,R):
        """Where a finger's bones go when its joints turn by R, one after the other."""
        M=Matrix(); L=[]
        for p,q in zip(h.J[f],R): M=M@Matrix.Translation(p)@q.to_matrix().to_4x4()@Matrix.Translation(-p); L.append(M.copy())
        return L
    def pts(h,f,L): return [h.J[f][0]]+[L[j]@h.J[f][j+1] for j in range(3)]
    def spread(h,f,k_=.8):
        """Fingers laid side by side."""
        v=(h.J[f][1]-h.J[f][0]).normalized(); v=(v-h.pn*v.dot(h.pn)).normalized(); return Quaternion(h.pn,math.atan2(v.cross(h.out).dot(h.pn),v.dot(h.out))*k_)
    def curl(h,f,ang): q=[Quaternion(h.ax,h.sg*a) for a in ang]; q[0]=q[0]@h.spread(f); return h.chain(f,q)
    def thumb(h,cost):
        b=h.J["thumb"]; t=(b[3]-b[0]).normalized(); a1=h.pn; a2=t.cross(h.pn).normalized(); a3=t; best=None
        def run(x): return h.chain("thumb",[Quaternion(a1,x[0])@Quaternion(a2,x[1])@Quaternion(a3,x[2]),Quaternion(a2,x[3])@Quaternion(a1,x[4]),Quaternion(a2,x[5])@Quaternion(a1,x[6])])
        lim=(.9,.9,.6,.6,.7,.8,.8); f=lambda x:cost(h.pts("thumb",run(x)))+.00006*sum(q*q for q in x); x=[0]*7; c=f(x); st=.5
        for i in range(9000):
            y=[max(-l,min(l,q+random.gauss(0,st)*(random.random()<.4))) for q,l in zip(x,lim)]; e=f(y)
            if e<c: x,c=y,e
            if i%900==899: st*=.68
        return run(x),x,c
    def round_(h,r,fl,lift):
        """Closed round something of radius r, lying across the palm."""
        fl+=GLOVE; C=h.mid-h.out*lift+h.pn*(r+fl+.004); off=lambda p:(lambda q:(q-h.ax*q.dot(h.ax)).length)(p-C); D={}; an={}
        for f in FIN:
            A=[0,0,0]
            for j in range(3):
                b=None
                for i in range(-20,105):
                    A[j]=math.radians(i); P_=h.pts(f,h.curl(f,A)); m=P_[j].lerp(P_[j+1],.6); e=abs(off(m)-(r+fl*(.95 if j==2 else 1)))+abs(off(P_[j+1])-(r+fl))*.7+.00002*abs(i)
                    if b is None or e<b[0]: b=(e,A[j])
                A[j]=b[1]
            D[f]=h.curl(f,A); an[f]=[round(math.degrees(q)) for q in A]
        tipi=h.pts("index",D["index"]); lie=r+fl*1.05
        side=(-h.out*.55+h.pn).normalized() if r>.025 else (h.pn+h.out*.25).normalized()   # where on the thing the thumb's tip lies
        goal=C+h.ax*((h.J["index"][0]-C).dot(h.ax)+(.0 if r>.025 else -.004))+side*(lie if r>.025 else lie+.012)
        def cost(P_): return (P_[3]-goal).length_squared*1.2+max(0,lie-off(P_[2]))**2*6+max(0,lie-off(P_[3]))**2*6+max(0,lie-off(P_[2].lerp(P_[3],.5)))**2*6
        D["thumb"],x,c=h.thumb(cost); say(h.s,"round",r,an,"thumb off by",round((h.pts("thumb",D["thumb"])[3]-goal).length*1000,1),"mm"); return D,C,h.ax,h.pn
    def plate(h,gap):
        """Fingers straight under a flat thing, the thumb on top of it."""
        D={}
        for f in FIN:
            v0=[(h.J[f][j+1]-h.J[f][j]).normalized() for j in range(3)]; bend=[]; was=0
            for j,v in enumerate(v0): a=math.atan2(v.dot(h.pn),v.dot(h.out)); bend.append((.04+.05*j)-(a)-0); 
            D[f]=h.curl(f,[bend[0],bend[1]-bend[0],bend[2]-bend[1]])
        i=h.pts("index",D["index"]); m=h.pts("middle",D["middle"]); fl=.0085+GLOVE; C=(i[1]+m[2])/2+h.pn*(fl+gap/2); goal=i[2].lerp(i[1],.55)+h.pn*(2*fl+gap)
        def cost(P_): return (P_[3]-goal).length_squared+max(0,(fl+gap)-(P_[2]-i[1]).dot(h.pn))**2*3
        D["thumb"],x,c=h.thumb(cost); say(h.s,"plate thumb off by",round((h.pts("thumb",D["thumb"])[3]-goal).length*1000,1),"mm"); return D,C,h.ax,h.pn
WAYS=dict(grip=lambda h:h.round_(.013,.0085,.012),cup=lambda h:h.round_(.039,.0085,.02),pinch=lambda h:h.plate(.014))
# ---- into the file
for a in mesh.get("extras",{}).pop("made",[]): pass
prim.pop("targets",None); mesh.pop("weights",None)
def add(a,box=False):
    while len(blob)%4: blob.append(0)
    g["bufferViews"].append(dict(buffer=0,byteOffset=len(blob),byteLength=a.nbytes)); blob.extend(a.tobytes()); q=dict(bufferView=len(g["bufferViews"])-1,componentType=5126,count=len(a),type="VEC3")
    if box: q["min"]=a.min(0).tolist(); q["max"]=a.max(0).tolist()
    g["accessors"].append(q); return len(g["accessors"])-1
if g.get("extras",{}).get("whole"):   # what an earlier run added goes first
    w=g["extras"]["whole"]; del blob[w[0]:]; del g["bufferViews"][w[1]:]; del g["accessors"][w[2]:]
g.setdefault("extras",{})["whole"]=[len(blob),len(g["bufferViews"]),len(g["accessors"])]
N=np.stack([-NV[:,0],NV[:,2],NV[:,1]],1); targets=[]; tn=[]; J_=json.load(open(OUT)) if os.path.exists(OUT) else {}; J_[WHO]={}; shown={}
for key in KEYS:
    for s in "lr":
        h=Hand(s); D,C,ax,pn=WAYS[key](h); P2=X*(1-W.sum(1,keepdims=True).clip(0,1)); tot=W.sum(1).clip(1,None); N2=N*(1-W.sum(1,keepdims=True).clip(0,1))
        for i,q in enumerate(names):
            w=(W[:,i]/tot)[:,None]
            if q[-1]!=s: P2+=w*X; N2+=w*N; continue
            f,j=q.split("_")[0],int(q[-3])-1; M=np.array(D[f][j]); P2+=w*(X@M[:3,:3].T+M[:3,3]); N2+=w*(N@M[:3,:3].T)
        N2/=np.maximum(np.linalg.norm(N2,axis=1,keepdims=True),1e-6); dp=(P2-X)/K; dn=N2-N; still=np.abs(dp).max(1)<1e-6; dp[still]=0; dn[still]=0; t=lambda v:np.stack([-v[:,0],v[:,2],v[:,1]],1).astype(np.float32); targets.append(dict(POSITION=add(t(dp),True),NORMAL=add(t(dn)))); tn.append(f"{key}_{s}")
        wr=JG["hand_"+s]; c=(np.array(C)-OFF)/K; c=np.array((-c[0],c[2],c[1])); J_[WHO][f"{key}_{s}"]=dict(at=(c-wr).round(4).tolist(),up=back_dir(ax).round(4).tolist(),palm=back_dir(pn).round(4).tolist()); shown[f"{key}_{s}"]=(P2,C,ax,pn)
prim["targets"]=targets; mesh.setdefault("extras",{})["targetNames"]=tn; mesh["weights"]=[0]*len(tn)
while len(blob)%4: blob.append(0)
g["buffers"][0]["byteLength"]=len(blob); js=json.dumps(g,separators=(",",":")).encode(); js+=b" "*(-len(js)%4); open(GLB,"wb").write(struct.pack("<4sII",b"glTF",2,12+8+len(js)+8+len(blob))+struct.pack("<I4s",len(js),b"JSON")+js+struct.pack("<I4s",len(blob),b"BIN\0")+bytes(blob)); json.dump(J_,open(OUT,"w"),indent=1); say("wrote",tn,os.path.getsize(GLB)//1024,"KB")
# ---- a picture to look at
pic=sys.argv[sys.argv.index("--")+6:]
if pic:
    far_=Hand('r').out
    ia=g["accessors"][prim["indices"]]; v=g["bufferViews"][ia["bufferView"]]; F=np.frombuffer(bytes(blob[v.get("byteOffset",0):]),{5123:np.uint16,5125:np.uint32}[ia["componentType"]],ia["count"]).reshape(-1,3); sc=bpy.context.scene
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    def mat(c): m=bpy.data.materials.new("m"); m.diffuse_color=(*c,1); return m
    skin_,thing=mat((.72,.5,.38)),mat((.15,.3,.45)); row=0
    for key in KEYS:
        P2,C,ax,pn=shown[key+"_r"]; me=bpy.data.meshes.new("h"); use=[f for f in F if all(np.linalg.norm(P2[i]-np.array(C))<.2 for i in f)]; ids=sorted({int(i) for f in use for i in f}); at_={v:i for i,v in enumerate(ids)}; o_=ax.cross(pn).normalized()
        for view in (0,1,2):
            # laid out: across, up
            B=[(ax,pn,o_),(o_,pn,-ax),(ax,-pn,-o_)][view]; f_=lambda p:Vector(((p-C).dot(B[2])+view*.27,0,0))+Vector((0,-(p-C).dot(B[1]),(p-C).dot(B[0])-row*.27))
            me=bpy.data.meshes.new("h"); me.from_pydata([f_(Vector(P2[i])) for i in ids],[],[[at_[int(i)] for i in f] for f in use]); [setattr(p,"use_smooth",True) for p in me.polygons]; me.materials.append(skin_); sc.collection.objects.link(bpy.data.objects.new("h",me)); import bmesh; bm=bmesh.new()
            if key=="pinch": bmesh.ops.create_cube(bm,size=1); [setattr(v,"co",C+ax*v.co.x*.15+pn*v.co.y*.014+far_*(v.co.z*.12+.05)) for v in bm.verts]
            else:
                r=.013 if key=="grip" else .039; bmesh.ops.create_cone(bm,segments=32,radius1=r,radius2=r,depth=.2 if key=="grip" else .1,cap_ends=True); q=ax.to_track_quat("Z","Y"); [setattr(v,"co",C+q@v.co) for v in bm.verts]
            [setattr(v,"co",f_(v.co)) for v in bm.verts]; me=bpy.data.meshes.new("t"); bm.to_mesh(me); me.materials.append(thing); sc.collection.objects.link(bpy.data.objects.new("t",me))
        row+=1
    c=bpy.data.cameras.new("c"); c.type="ORTHO"; c.ortho_scale=.85; o=bpy.data.objects.new("c",c); o.location=(.27,-3,-.27*(row-1)/2); o.rotation_euler=(math.pi/2,0,0); sc.collection.objects.link(o); sc.camera=o; sc.render.engine="BLENDER_WORKBENCH"; sc.display.shading.light="STUDIO"; sc.display.shading.color_type="MATERIAL"; sc.display.shading.show_cavity=True; sc.render.resolution_x=1200; sc.render.resolution_y=max(500,400*row); sc.render.filepath=pic[0]; bpy.ops.render.render(write_still=True)
