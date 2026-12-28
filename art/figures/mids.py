"""Light twins of the finished pieces, for people a few metres off. usage: blender -b -P mids.py -- FILE.glb... writes mid_FILE.glb beside each.
Each mesh is thinned, and takes its normals, weights, colours and shapes from the nearest place on the full one; the sheets are the same ones."""
import bpy,sys,os,json,struct,re
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
CT={5121:np.uint8,5123:np.uint16,5125:np.uint32,5126:np.float32}; NC=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4,MAT4=16)
SIZE=[("fig_suit:outfit",6500),("fig_suit:glass",500),("wr_top",2300),("wr_legs",1000),("wr_boots",600),("wr_gear",800),("wr_neck",500),("wr_hat",700),("wr_face",350),("hands",1100),(r"head\d+:skin",1800),(r"head\d+:eyes",160),(r"head\d+:brows",0),(r"head\d+:beard",2600),("hair",1300)]
def twin(f):
    d=open(f,"rb").read(); n=struct.unpack("<I",d[12:16])[0]; g=json.loads(d[20:20+n]); blob=d[28+n:]; base=os.path.basename(f)[:-4]; out=bytearray(); acc=[]; views=[]; said=[]
    def read(i):
        a=g["accessors"][i]; t=np.dtype(CT[a["componentType"]]); k=NC[a["type"]]
        def raw(h,t,n,k): v=g["bufferViews"][h["bufferView"]]; o=v.get("byteOffset",0)+h.get("byteOffset",0); return np.frombuffer(blob[o:o+t.itemsize*n*k],t).reshape(n,k).copy()
        x=raw(a,t,a["count"],k) if "bufferView" in a else np.zeros((a["count"],k),t)
        if "sparse" in a: s=a["sparse"]; x[raw(s["indices"],np.dtype(CT[s["indices"]["componentType"]]),s["count"],1)[:,0]]=raw(s["values"],t,s["count"],k)
        return x.astype(np.float64)/np.iinfo(t).max if a.get("normalized") else x
    def add(x,kind,t=np.float32,box=False,target=None):
        while len(out)%4: out.append(0)
        x=np.asarray(x,t); v=dict(buffer=0,byteOffset=len(out),byteLength=x.nbytes); out.extend(x.tobytes()); target and v.update(target=target); views.append(v); a=dict(bufferView=len(views)-1,componentType={v_:k for k,v_ in CT.items()}[t],count=len(x) if x.ndim>1 else x.size,type=kind)
        if box: a["min"]=x.min(0).tolist(); a["max"]=x.max(0).tolist()
        acc.append(a); return len(acc)-1
    meshes=[]; swap={}
    for nd in g["nodes"]:
        if "mesh" not in nd: continue
        want=next((s for p,s in SIZE if re.match(p,f"{base}:{nd['name']}")),None)
        if want is None: nd.pop("mesh"); nd.pop("skin",None); nd["name"]+="_none"; continue
        m=g["meshes"][nd["mesh"]]; pr=m["primitives"][0]; A=pr["attributes"]; P=read(A["POSITION"]).astype(float); N=read(A["NORMAL"]).astype(float); U=read(A["TEXCOORD_0"]).astype(float) if "TEXCOORD_0" in A else None; C=read(A["COLOR_0"]).astype(float) if "COLOR_0" in A else None; F=read(pr["indices"]).reshape(-1,3).astype(int); J=read(A["JOINTS_0"]).astype(int); Wt=read(A["WEIGHTS_0"]).astype(float); W=np.zeros((len(P),J.max()+1)); np.add.at(W,(np.arange(len(P))[:,None],J),Wt); T=[{k:read(i).astype(float) for k,i in t.items()} for t in pr.get("targets",[])]
        way=(P/2e-5).round().astype(int)
        if nd["name"]=="beard": way=np.concatenate([way]+[(x*4096).round().astype(int) for x in (U,C) if x is not None],1)   # its layers lie on one another
        _,uq,inv=np.unique(way,axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); G=inv[F]; ok=(G[:,0]!=G[:,1])&(G[:,1]!=G[:,2])&(G[:,0]!=G[:,2]); G,F2=G[ok],F[ok]; me=bpy.data.meshes.new("m"); me.from_pydata(P[uq].tolist(),[],G.tolist()); assert len(me.polygons)==len(G)
        if U is not None: l=me.uv_layers.new(name="u"); l.data.foreach_set("uv",U[F2].reshape(-1,2).astype(np.float32).ravel())
        o=bpy.data.objects.new("m",me); bpy.context.scene.collection.objects.link(o)
        if want and len(G)>want: q=o.modifiers.new("d","DECIMATE"); q.ratio=want/len(G); q.use_collapse_triangulate=True; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier="d"); me=o.data
        me.calc_loop_triangles(); V=np.array([v.co for v in me.vertices]); L=np.array([t.loops[:] for t in me.loop_triangles]); LV=np.array([l.vertex_index for l in me.loops]); uv=np.array([x.uv for x in me.uv_layers[0].data]) if U is not None else np.zeros((len(LV),2)); nrm=np.array([x.vector for x in me.corner_normals])
        key=np.concatenate([LV[:,None],(uv*8192).round().astype(int)],1); _,a,b=np.unique(key,axis=0,return_index=True,return_inverse=True); b=b.ravel(); I=b[L]; X=V[LV[a]]; tree=BVHTree.FromPolygons([Vector(p) for p in P],[tuple(t) for t in F]); B=np.zeros((len(X),3)); K=np.zeros((len(X),3),int)
        fn=np.zeros((len(X),3)); c=np.cross(X[I[:,1]]-X[I[:,0]],X[I[:,2]]-X[I[:,0]]); [np.add.at(fn,I[:,k],c) for k in range(3)]
        for i,p in enumerate(X):
            best=None
            for q,no,t,ds in tree.find_nearest_range(Vector(p),.004) or [tree.find_nearest(Vector(p))]:   # of what lies about as near, what faces the same way
                s=ds-.004*Vector(fn[i]).normalized().dot(no)
                if best is None or s<best[0]: best=(s,q,t)
            _,q,t=best; x,y,z=(Vector(P[j]) for j in F[t]); k=(y-x).cross(z-x); dd=max(k.dot(k),1e-16); u=max(0,(z-y).cross(q-y).dot(k)/dd); v=max(0,(x-z).cross(q-z).dot(k)/dd); w=max(0,1-u-v); s=u+v+w; B[i]=(u/s,v/s,w/s); K[i]=F[t]
        take=lambda a:(a[K]*B[...,None]).sum(1); NN=take(N); NN/=np.maximum(np.linalg.norm(NN,axis=1,keepdims=True),1e-6); WW=take(W); top=np.argsort(-WW,1)[:,:4]; ww=np.take_along_axis(WW,top,1)
        if ww.shape[1]<4: top=np.pad(top,((0,0),(0,4-ww.shape[1]))); ww=np.pad(ww,((0,0),(0,4-ww.shape[1])))
        ww/=ww.sum(1,keepdims=True); at=dict(POSITION=add(X,"VEC3",box=True,target=34962),NORMAL=add(NN,"VEC3",target=34962),JOINTS_0=add(np.where(ww>0,top,0),"VEC4",np.uint8,target=34962),WEIGHTS_0=add(ww,"VEC4",target=34962))
        if U is not None: at["TEXCOORD_0"]=add(uv[a],"VEC2",target=34962)
        if C is not None: at["COLOR_0"]=add(take(C),"VEC%d"%C.shape[1],target=34962)
        p2=dict(attributes=at,indices=add(I.ravel()[:,None],"SCALAR",np.uint32,target=34963),material=pr.get("material",0))
        if T: p2["targets"]=[{k:add(take(v),"VEC3",box=k=="POSITION") for k,v in t.items() if k in("POSITION","NORMAL")} for t in T]
        meshes.append({**{k:v for k,v in m.items() if k!="primitives"},"primitives":[p2]}); nd["mesh"]=len(meshes)-1; said.append(f"{nd['name']} {len(F)}>{len(I)}"); bpy.data.objects.remove(o)
    for s in g["skins"]: s["inverseBindMatrices"]=add(read(s["inverseBindMatrices"]),"MAT4")
    g["meshes"]=meshes; g["accessors"]=acc; g["bufferViews"]=views; g.pop("extras",None)
    while len(out)%4: out.append(0)
    g["buffers"]=[dict(byteLength=len(out))]; js=json.dumps(g,separators=(",",":")).encode(); js+=b" "*(-len(js)%4); o=os.path.join(os.path.dirname(f),"mid_"+base+".glb"); open(o,"wb").write(struct.pack("<4sII",b"glTF",2,28+len(js)+len(out))+struct.pack("<I4s",len(js),b"JSON")+js+struct.pack("<I4s",len(out),b"BIN\0")+bytes(out)); print("MID",base,said,os.path.getsize(o)//1024,"KB",flush=True)
for f in sys.argv[sys.argv.index("--")+1:]: twin(f)
