"""Fits every hair to every head: hair was made on the first head and is only stretched to the others, so skulls and temples came through it. usage: blender -b -P fithair.py -- PIECES_DIR
Goggles are fitted over all that.
Writes a shape (morph target) "on1", "on2", ... into each hairN.glb: how far each corner moves to lie at least as far off that head as it does off the first one, whatever the age and the weight. Running it twice does no harm."""
import json,struct,sys,os
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P=sys.argv[sys.argv.index("--")+1].rstrip("/")+"/"; CT={5121:np.uint8,5123:np.uint16,5125:np.uint32,5126:np.float32}; NC=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4); MOST=.02; CLEAR=.004
Z=np.array([[1,0,0],[0,0,-1],[0,1,0.]])   # game axes to Blender's
def opened(f): d=open(P+f,"rb").read(); n=struct.unpack("<I",d[12:16])[0]; return json.loads(d[20:20+n]),bytearray(d[28+n:])
def reader(g,b):
    def raw(h,t,n,k): v=g["bufferViews"][h["bufferView"]]; o=v.get("byteOffset",0)+h.get("byteOffset",0); return np.frombuffer(bytes(b[o:o+t.itemsize*n*k]),t).reshape(n,k).copy()
    def rd(i):
        a=g["accessors"][i]; t=np.dtype(CT[a["componentType"]]); k=NC[a["type"]]; x=raw(a,t,a["count"],k) if "bufferView" in a else np.zeros((a["count"],k),t)
        if "sparse" in a: s=a["sparse"]; x[raw(s["indices"],np.dtype(CT[s["indices"]["componentType"]]),s["count"],1)[:,0]]=raw(s["values"],t,s["count"],k)
        return x.astype(float)
    return rd
def mesh(g,n): return g["meshes"][next(x for x in g["nodes"] if x["name"]==n and "mesh" in x)["mesh"]]
def nearest(p,t):
    """For each point how far outside of a head it is, and which way is out. What hangs past the head's open end, below the neck, counts as far off."""
    s=np.full(len(p),1.); no=np.zeros_like(p)
    for i,x in enumerate(p):
        q,n,_,d=t.find_nearest(Vector(x),.05)
        if q is None: continue
        a=(Vector(x)-q).dot(n)
        if d<1e-6 or abs(a)>.8*d: s[i]=a; no[i]=n
    return s,no
fits=[np.array(h["fit"]) for h in json.load(open(P+"heads.json"))["heads"]]; heads=[]; EYE_=[]
for h in range(len(fits)):
    g,b=opened(f"head{h}.glb"); rd=reader(g,b); m=mesh(g,"skin"); EYE_.append(rd(mesh(g,"eyes")["primitives"][0]["attributes"]["POSITION"]).mean(0)); p=m["primitives"][0]; X=rd(p["attributes"]["POSITION"]); F=rd(p["indices"]).reshape(-1,3).astype(int); forms=[X]+[X+rd(t["POSITION"]) for t in p.get("targets",[])]; heads.append([BVHTree.FromPolygons(x.tolist(),F.tolist()) for x in forms])
def start(f,n):
    """A model without the shapes this script gave it before."""
    g,b=opened(f); m=mesh(g,n); p=m["primitives"][0]; p.pop("targets",None); m.pop("weights",None); w=m.get("extras",{}).get("fitted")
    if w: del g["accessors"][w[0]:]; del g["bufferViews"][w[1]:]; del b[w[2]:]
    while len(b)%4: b.append(0)
    rd=reader(g,b); X=rd(p["attributes"]["POSITION"]); F=rd(p["indices"]).reshape(-1,3).astype(int); return g,b,m,X,F,[len(g["accessors"]),len(g["bufferViews"]),len(b)]
def finish(f,g,b,m,mark,shapes):
    T=[]
    for v in shapes.values(): v=v.astype(np.float32); o=len(b); b+=v.tobytes(); g["bufferViews"].append(dict(buffer=0,byteOffset=o,byteLength=v.nbytes)); g["accessors"].append(dict(bufferView=len(g["bufferViews"])-1,componentType=5126,count=len(v),type="VEC3",min=v.min(0).tolist(),max=v.max(0).tolist())); T.append(dict(POSITION=len(g["accessors"])-1))
    m["primitives"][0]["targets"]=T; m["weights"]=[0]*len(T); m["extras"]={**m.get("extras",{}),"targetNames":list(shapes),"fitted":mark}; g["buffers"][0]["byteLength"]=len(b); j=json.dumps(g,separators=(",",":")).encode(); j+=b" "*(-len(j)%4); open(P+f,"wb").write(struct.pack("<4sII",b"glTF",2,28+len(j)+len(b))+struct.pack("<I4s",len(j),b"JSON")+j+struct.pack("<I4s",len(b),b"BIN\0")+bytes(b))
to=lambda x,h:(x@Z.T@fits[h][:,:3].T+fits[h][:,3])@Z   # from the first head to another
back=lambda d,h:(d@Z.T@np.linalg.inv(fits[h][:,:3]).T)@Z
lies={}
for hi in range(6):
    f=f"hair{hi}.glb"; g,b,m,X,F,mark=start(f,"hair")
    _,one,inv=np.unique((X/2e-5).round().astype(int),axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); G=inv[F]; E=np.unique(np.sort(np.concatenate([G[:,[0,1]],G[:,[1,2]],G[:,[2,0]]]),1),axis=0); E=E[E[:,0]!=E[:,1]]; U=X[one]; deg=np.maximum(np.bincount(E.ravel(),minlength=len(U)),1)
    s0,_=nearest(to(U,0),heads[0][0]); want=np.minimum(s0,CLEAR); shapes={}
    for h in range(len(fits)):
        base=to(U,h); now=base.copy()
        for _ in range(3):   # against each form of the head in turn, and round again
            for T in heads[h]:
                s,no=nearest(now,T); lack=np.where((s<want)&(s>-MOST),want-s,0); now+=no*lack[:,None]; D=now-base; L=np.linalg.norm(D,axis=1); now=base+D*np.minimum(1,MOST/np.maximum(L,1e-9))[:,None]
        D=now-base; L=np.linalg.norm(D,axis=1)
        if hi!=1:   # the hairline lies on the skin: a free edge near the face or the nape is drawn down to it, and the hair next to it follows
            s,no=nearest(now,heads[h][0]); eg,cn=np.unique(np.sort(np.concatenate([G[:,[0,1]],G[:,[1,2]],G[:,[2,0]]]),1),axis=0,return_counts=True); free=np.zeros(len(U),bool); free[eg[(cn==1)].ravel()]=True; free&=(s<.012)&((no[:,2]<-.25)|(now[:,1]<EYE_[h][1]+.03)); d=np.where(free,np.maximum(s-.0012,0),0)*(.45 if hi==0 else 1.)
            for k in range(5): q=np.zeros(len(U)); np.maximum.at(q,E[:,0],d[E[:,1]]); np.maximum.at(q,E[:,1],d[E[:,0]]); d=np.where(free,d,np.maximum(d,np.minimum(q*.72,np.where(s<.026,np.maximum(s-.0012,0),0))))
            pull=-no*d[:,None]
        else: pull=np.zeros_like(now)
        for _ in range(6):   # the hair about a pushed place gives way with it
            A=np.zeros_like(D); np.add.at(A,E[:,0],D[E[:,1]]); np.add.at(A,E[:,1],D[E[:,0]]); A/=deg[:,None]; more=np.linalg.norm(A,axis=1)>np.linalg.norm(D,axis=1); D=np.where(more[:,None],A,D)
        D=D+pull
        lies[hi,h]=BVHTree.FromPolygons((base+D).tolist(),G.tolist()); shapes[f"on{h}"]=back(D,h)[inv]; print("FIT",f,"head",h,"moved",int((L>.0005).sum()),"of",len(U),"at most",round(L.max()*1000,1),"mm",flush=True)
    if hi==4:   # tight curls are shaded as one round shape: each tuft by itself is lit from its own side, and looks like a gash
        i=g["accessors"][m["primitives"][0]["attributes"]["NORMAL"]]; v=g["bufferViews"][i["bufferView"]]; n=X-(EYE_[0]+[0,.02,.09]); n/=np.linalg.norm(n,axis=1,keepdims=True); o=v.get("byteOffset",0)+i.get("byteOffset",0); assert v.get("byteStride",12)==12; b[o:o+12*len(n)]=n.astype(np.float32).tobytes()
    finish(f,g,b,m,mark,shapes)
# ---- goggles pushed up on the head: a taut band from the brow down round the back, over whatever hair there is ("hair0" to "hair5", "hair6" for none), and what each head adds to that ("on0", ...)
def lie(f,sink=.014):
    g,b,m,X,F,mark=start(f,"outfit"); p_=np.arange(len(X)); _,same=np.unique((X/2e-5).round().astype(int),axis=0,return_inverse=True); same=same.ravel()
    G=same[F]; lump=np.arange(same.max()+1)
    while True:
        n=lump.copy(); q=n[G].min(1); [np.minimum.at(n,G[:,k],q) for k in range(3)]
        if (n==lump).all(): break
        lump=n
    lump=lump[same]; big=np.bincount(lump).argmax(); band=lump==big; mid=np.array([0,0,(X[band,2].min()+X[band,2].max())/2]); hy=(X[band,1].min()+X[band,1].max())/2; ang=lambda x:np.arctan2(x[:,0],-(x[:,2]-mid[2])); N=72; TH=np.arange(N)*2*np.pi/N-np.pi
    def ring(hair,h):
        """Where the band lies, by angle from the brow: points in the first head's place."""
        L=[]
        for t in TH:
            o=np.array([0,hy-sink-.045*(1-np.cos(t))/2,mid[2]]); d=np.array([np.sin(t),0,-np.cos(t)]); a,c=to(np.stack([o,o+d]),h); w=c-a; w/=np.linalg.norm(w); far=0
            for tree in heads[h][:1]+([lies[hair,h]] if hair<6 else []):
                r=tree.ray_cast(Vector(a+w*.25),Vector(-w),.25)
                if r[0] is not None: far=max(far,(np.array(r[0])-a)@w)
            L.append((a+w*(far+.0015)-a)@w/np.linalg.norm(c-a))
        L=np.array(L); q=np.stack([np.sin(TH)*L,-np.cos(TH)*L],1); out=L.copy()   # taut: no hollows
        for i in range(N):
            for a in range(1,N//2-6):
                for c in (N//2-7,a):
                    u,v=q[(i-a)%N],q[(i+c)%N]; dd=np.array([np.sin(TH[i]),-np.cos(TH[i])]); M=np.stack([dd,u-v],1)
                    if abs(np.linalg.det(M))>1e-9: z=np.linalg.solve(M,u); out[i]=max(out[i],z[0]) if 0<=z[1]<=1 else out[i]
        return out
    was=np.zeros(N); th=ang(X); rad=np.hypot(X[:,0],X[:,2]-mid[2]); bandin=np.array([np.min(rad[band][np.abs((th[band]-t+np.pi)%(2*np.pi)-np.pi)<.12]) for t in TH])
    def moved(L):
        at=lambda t,y:np.interp(t,TH,y,period=2*np.pi); t=th.copy()
        for k in np.unique(lump[~band]): t[lump==k]=ang(X[lump==k].mean(0)[None])[0]   # the glasses go whole
        dr=at(t,L-bandin); dy=-sink-.045*(1-np.cos(t))/2; return np.stack([np.sin(t)*dr,dy,-np.cos(t)*dr],1)
    R={(i,h):ring(i,h) for i in range(7) for h in range(len(fits))}; shapes={f"hair{i}":moved(R[i,0]) for i in range(7)}
    for h in range(len(fits)): e=np.stack([R[i,h]-R[i,0] for i in range(7)]); k=e.max(0); shapes[f"on{h}"]=moved(k+bandin)*[1,0,1]; print("FIT band on head",h,"stands off by at most",round((k-e).max()*1000,1),"mm, on average",round((k-e).mean()*1000,1),flush=True)
    finish(f,g,b,m,mark,shapes)
lie("wr_hat1.glb")
lie("wr_hat2.glb",.03)
# ---- the respirator stands clear of every face, whatever its age and weight: moved forward and widened by as much as the worst place needs
f="wr_face1.glb"; g,b,m,X,F,mark=start(f,"outfit"); shapes={}
for h in range(len(fits)):
    p=to(X,h); z0,z1=EYE_[h][2]+.075,EYE_[h][2]+.02; r=np.clip((z0-p[:,2])/(z0-z1),0,1); on_=r>.5; fw=wd=0.
    for _ in range(6):
        q=p.copy(); q[:,2]-=fw*r; q[:,0]+=np.sign(q[:,0])*wd*r; a=b_=0.
        for T in heads[h]:
            s,no=nearest(q[on_],T); lack=np.where((s<.0025)&(s>-.02),.0025-s,0); fr=-no[:,2]>.6; sd=np.abs(no[:,0])>.6; a=max(a,(lack*fr).max()); b_=max(b_,(lack*sd).max())
        if a+b_<.0003: break
        fw=min(fw+a,.014); wd=min(wd+b_,.01)
    q=p.copy(); q[:,2]-=fw*r; q[:,0]+=np.sign(q[:,0])*wd*r; shapes[f"on{h}"]=back(q-p,h); print("FIT mask on head",h,"forward",round(fw*1000,1),"wider",round(wd*1000,1),flush=True)
finish(f,g,b,m,mark,shapes)
