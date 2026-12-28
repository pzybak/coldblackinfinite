"""Round two: hard shells shaped on the body, two-tone panels, exo-frames, lit strips, cloaks, visors."""
import cast as C
from cast import *
def glowm(name,col,e=4.):
    m=plain(name,col,.4); m["cbi"]=f"glow:{col}:{e}:0"; b=m.node_tree.nodes["Principled BSDF"]; b.inputs["Emission Color"].default_value=b.inputs["Base Color"].default_value; b.inputs["Emission Strength"].default_value=e; return m
def tint(name,col,a=.35,rough=.06):
    m=plain(name,col,rough,.0); m["cbi"]=f"glass:{col}:{a}:0"; b=m.node_tree.nodes["Principled BSDF"]; b.inputs["Alpha"].default_value=a; b.inputs["Coat Weight"].default_value=1; return m
def hull(f,off=.012):
    out=(weights(f.cut,HANDS)>.5)|(weights(f.cut,FEET)>.5)|(weights(f.cut,["head"])>.4); bm=bmesh.new(); bm.from_mesh(f.body.data); bm.transform(f.body.matrix_world); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if out[v.index]],context="VERTS"); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); big(bm); bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0); bm.normal_update()
    for v,n in [(v,v.normal.copy()) for v in bm.verts]: v.co+=n*off
    o=new("hull",bm,plain("h","888888")); r=o.modifiers.new("r","REMESH"); r.mode="VOXEL"; r.voxel_size=.0085; s=o.modifiers.new("s","SMOOTH"); s.iterations=14; s.factor=.5; o.data=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.hide_render=True; return o
def big(bm):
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
    b=set(best); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v not in b],context="VERTS")
def sd(p,a,b): t=max(0,min(1,(p-a).dot(b-a)/(b-a).length_squared)); return (p-a.lerp(b,t)).length
def cutp(bm,planes,clear=True):
    for c,n in planes: bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=Vector(c),plane_no=Vector(n).normalized(),clear_outer=clear)
def plate(f,on,planes,mat,lift=.005,thick=.007,seg=None,rim=None,round_=5,ease=6,name="shell",bevel=.0022):
    """A hard shell: the part of the body's smooth hull inside the planes (point, way out), standing clear of the clothes."""
    if not hasattr(f,"hull"): f.hull=hull(f)
    bm=bmesh.new(); bm.from_mesh(f.hull.data)
    if seg: a,b,r=seg; bmesh.ops.delete(bm,geom=[v for v in bm.verts if sd(v.co,a,b)>r],context="VERTS")
    cutp(bm,planes)
    if not bm.verts: print("EMPTY",name); bm.free(); return None
    big(bm); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0025)
    for _ in range(round_): bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if v.is_boundary],factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    bm.normal_update(); D={}
    for v in bm.verts: 
        h=on.t.ray_cast(v.co-v.normal*.03,v.normal,.075); D[v]=max(0,(h[0]-v.co).dot(v.normal)) if h[0] else 0
    for k in range(ease):
        D={v:max(D[v] if k<ease//2 else 0,(D[v]+sum(D[e.other_vert(v)] for e in v.link_edges))/(1+len(v.link_edges))) for v in D}
    for v,n in [(v,v.normal.copy()) for v in bm.verts]: v.co+=n*(D[v]+lift)
    for _ in range(4): bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if not v.is_boundary],factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    o=new(name,bm,mat,thick)
    if rim: o.data.materials.append(rim); o.modifiers["t"].material_offset_rim=1
    b=o.modifiers.new("b","BEVEL"); b.width=bevel; b.segments=2; b.limit_method="ANGLE"; b.angle_limit=.9; return o
def panel(g,planes,mat,seg=None,groove=.0022):
    """Another cloth let in to a garment, inside the planes; a seam all round."""
    me=g.data; me.materials.append(mat); k=len(me.materials)-1; bm=bmesh.new(); bm.from_mesh(me); P=[(Vector(c),Vector(n).normalized()) for c,n in planes]; ok=lambda c,e=0:(not seg or sd(c,seg[0],seg[1])<seg[2]) and all((c-p).dot(n)<e for p,n in P)
    for p,n in P: fs=[f_ for f_ in bm.faces if ok(f_.calc_center_median(),.03)]; bmesh.ops.bisect_plane(bm,geom=list({*fs,*(e for x in fs for e in x.edges),*(v for x in fs for v in x.verts)}),plane_co=p,plane_no=n,dist=.0008)
    for x in bm.faces:
        if ok(x.calc_center_median()): x.material_index=k; x.smooth=True
    bm.normal_update()
    for v,n in [(v,v.normal.copy()) for v in bm.verts if len({x.material_index for x in v.link_faces})>1]: v.co-=n*groove
    bm.to_mesh(me); bm.free()
def bar(a,b,w,d,mat,r=.004,side=None,name="bar"):
    """A rigid strut from a to b."""
    a,b=Vector(a),Vector(b); z=(b-a).normalized(); x=(Vector(side) if side else Vector((1,0,0))); x=(x-z*x.dot(z)).normalized(); y=z.cross(x); from mathutils import Matrix
    o=box((a+b)/2,(w,d,(b-a).length),mat,r,name=name); o.rotation_euler=Matrix((x,y,z)).transposed().to_euler(); return o
def disc(c,ax,r,h,mat,inner=None,n=48):
    ax=Vector(ax).normalized(); lathe([(-h*.5,r*.9),(-h*.4,r),(h*.3,r),(h*.5,r*.86),(h*.5,r*.6),(h*.42,r*.56),(h*.42,0)],c,ax,mat,n,"disc")
    if inner: lathe([(h*.42,r*.42),(h*.62,r*.38),(h*.62,0)],c,ax,inner,n,"hub")
def hardcollar(f,on,mat,h=.06,gap=.018,open_=.0,thick=.006,rim=None,back=.02,tilt=-.38,top=.012):
    """A stiff collar, higher behind; open_ is the half angle left open at the throat."""
    c=f.neckplane()[0]+Vector((0,.004,-.022)); ax=Vector((0,tilt,1)).normalized(); x=Vector((1,0,0)); y=ax.cross(x); o=On(f.body); bm=bmesh.new(); N=80; R=[]; a0=open_; A=[a0+(math.tau-2*a0)*i/N for i in range(N+(1 if open_ else 0))]
    base=[]
    for a in A:
        d=y*-math.cos(a)+x*math.sin(a); p,_=o.ray(c+d*.2,-d); base.append((p-c).dot(d) if p and 0<(p-c).dot(d)<.12 else .06)
    for _ in range(6): base=[(base[i-1 if i or not open_ else 0]+2*base[i]+base[(i+1)%len(A) if not open_ else min(i+1,len(A)-1)])/4 for i in range(len(A))]
    for t in (0,.25,.5,.75,1): R.append([bm.verts.new(c+(y*-math.cos(a)+x*math.sin(a))*(b+gap+top*t)+ax*((h+back*(1-math.cos(a))*.5)*t)) for a,b in zip(A,base)])
    n=len(A)
    for p,q in zip(R,R[1:]): [bm.faces.new((p[i],p[(i+1)%n],q[(i+1)%n],q[i])) for i in range(n if not open_ else n-1)]
    bm.normal_update()
    if sum(z.normal.dot(z.calc_center_median()-c) for z in bm.faces)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    k=new("collar",bm,mat,thick,.0018)
    if rim: k.data.materials.append(rim); k.modifiers["t"].material_offset_rim=1
    return k
def cloak(obs,f,z1,mat,z0=None,fold=.012,folds=17,front=0.,slant=0.,name="cloak",flare=.10,gap=.012,phase=0):
    """A cloak that hangs from the shoulders: it falls no nearer the body than anything above it. front: half angle left open."""
    on=On(*obs); nz=f.neckplane()[0]; z0=z0 or nz.z+.0; c=Vector((0,nz.y,0)); N=220; M=60; bm=bmesh.new(); prev=None; R=[]
    A=[front+(math.tau-2*front)*i/N for i in range(N+(1 if front else 0))]; n=len(A)
    for j in range(M+1):
        t=j/M; zt=z0+(z1-z0)*t; rad=[]
        for a in A:
            d=Vector((math.sin(a),-math.cos(a),0)); z=zt+slant*t*math.sin(a); p,_=on.ray(Vector((c.x,c.y,z))+d*.7,-d); r=(p-Vector((c.x,c.y,z))).dot(d) if p else .06; rad.append(max(r,.05)+gap)
        for _ in range(26): rad=[max(rad[i],(rad[i-1]+2*rad[i]+rad[(i+1)%n])/4) for i in range(n)]
        if prev: rad=[max(r,p+(z0-z1)/M*flare*(.2+t)) for r,p in zip(rad,prev)]
        prev=rad; R.append([bm.verts.new((c.x+math.sin(a)*(r+w),c.y-math.cos(a)*(r+w),zt+slant*t*math.sin(a))) for a,r in zip(A,rad) for w in (fold*t**1.2*(math.sin(a*folds+phase+1.3*math.sin(a*3+phase))+.35*math.sin(a*folds*2.3)),)])
    for p,q in zip(R,R[1:]): [bm.faces.new((p[i],p[(i+1)%n],q[(i+1)%n],q[i])) for i in range(n if not front else n-1)]
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); return new(name,bm,mat,.004,0,0)
def headframe(f):
    """Between the eyes, the way the face looks, and its left."""
    if not hasattr(f,"_hf"):
        o=[o for o in bpy.data.objects if o.type=="MESH" and "high-poly" in o.name][0]; e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); P=[o.matrix_world@v.co for v in e.data.vertices]; m=sorted(p.x for p in P); mid=(m[0]+m[-1])/2; a=[p for p in P if p.x>mid]; b=[p for p in P if p.x<=mid]; a=sum(a,Vector())/len(a); b=sum(b,Vector())/len(b); rt=a-b; rt.z=0; rt.normalize(); f._hf=((a+b)/2,Vector((rt.y,-rt.x,0)),rt)
    return f._hf
def visorband(f,mat,frame,h=.034,span=1.25,rx=.083,out=.02,drop=0,bow=.0):
    """A one-piece eyepiece wrapped round the face."""
    e,fw,rt=headframe(f); e=e+Vector((0,0,drop)); c=e-fw*.075; bm=bmesh.new(); N=40; R=[]
    for t in (-1,-.6,0,.6,1): R.append([bm.verts.new(c+rt*math.sin(a)*rx+fw*math.cos(a)*(.075+out)+Vector((0,0,(t*h/2)*(1-.35*abs(a/span)**3)+bow*math.cos(a)))) for a in [(-1+2*i/N)*span for i in range(N+1)]])
    for p,q in zip(R,R[1:]): [bm.faces.new((p[i],p[i+1],q[i+1],q[i])) for i in range(N)]
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); new("lens",bm,mat,.002)
    for t in (1,): tube([c+rt*math.sin(a)*rx*1.01+fw*math.cos(a)*(.075+out+.001)+Vector((0,0,(t*h/2)*(1-.35*abs(a/span)**3)+bow*math.cos(a))) for a in [(-1+2*i/16)*span for i in range(17)]],.0025,frame)
    for q in (-1,1): p=c+rt*q*math.sin(span)*rx+fw*math.cos(span)*(.075+out); bar(p,p-fw*.075+rt*q*.002,.005,.014,frame,.002,side=rt); disc(p-fw*.085+rt*q*.004,rt*q,.017,.012,frame)
def respirator(f,mat,dark,lit=None):
    e,fw,rt=headframe(f); m=e-Vector((0,0,.072))+fw*.012; o=On(f.body); bm=bmesh.new(); R=[]; N=30
    for t in (0,.25,.5,.75,1):
        row=[]
        for i in range(N+1):
            a=(-1+2*i/N)*1.15; z=(t-.5)*.075*(1-.3*abs(a)**2)-.004; row.append(bm.verts.new(m-fw*.055+rt*math.sin(a)*.064+fw*math.cos(a)*(.072+.012*math.sin(math.pi*t))+Vector((0,0,z))))
        R.append(row)
    for p,q in zip(R,R[1:]): [bm.faces.new((p[i],p[i+1],q[i+1],q[i])) for i in range(N)]
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); new("mask",bm,mat,.006,.002)
    for q in (-1,1): d=(fw*.6+rt*q*.8).normalized(); disc(m-fw*.055+rt*q*math.sin(.85)*.07+fw*math.cos(.85)*.092-Vector((0,0,.012)),d,.022,.02,dark,lit)
def earpiece(f,mat,lit):
    e,fw,rt=headframe(f); p=e-fw*.095+rt*.079-Vector((0,0,.004)); disc(p,rt,.017,.014,mat,lit); tube([p+rt*.004,p+fw*.05+rt*.006-Vector((0,0,.03)),p+fw*.085-rt*.008-Vector((0,0,.05))],.0022,mat)
def slim(f,m,slack=.05,fat=-.005,res=.0098): return work(f,m,slack=slack,fat=fat)
def tall(f,mat,sole,on_=None,off=.008,shin=None,rim=None,trim=None):
    """Fitted boots, a shell up the shin."""
    boots(f,mat,sole,top=.27,off=off,trim=trim)
def limbs(f,s): return f.j("upperarm_"+s),f.j("lowerarm_"+s),f.j("hand_"+s),f.j("thigh_"+s),f.j("calf_"+s),f.j("foot_"+s)
def pad(f,on,a,b,t0,t1,way,half,mat,r=.12,**k):
    """A shell along a limb from a to b, over t0..t1 of it, on the side facing way; half: how wide, as the offset of its cut from the bone."""
    a,b=Vector(a),Vector(b); u=(b-a).normalized(); w=Vector(way); w=(w-u*w.dot(u)).normalized(); v=u.cross(w); return plate(f,on,[(a.lerp(b,t0),-u),(a.lerp(b,t1),u),(a+v*half,v+w*-.15),(a-v*half,-v+w*-.15),(a,-w)],mat,seg=(a.lerp(b,t0),a.lerp(b,t1),r),**k)
def chest(f,on,mat,back=False,top=.05,bot=.03,wide=.155,slope=.5,**k):
    """The breast (or back) of a cuirass."""
    z=f.j("pelvis").z+.1; n=f.neckplane()[0]; S=f.j("upperarm_l"); g=1 if back else -1; return plate(f,on,[((0,0,n.z-top),(0,g*-.15,1)),((0,0,z+bot),(0,0,-1)),((wide,0,S.z-.1),(1,0,.18)),((-wide,0,S.z-.1),(-1,0,.18)),((S.x-.035,0,S.z),(1,0,slope)),((-S.x+.035,0,S.z),(-1,0,slope)),((0,.012*g+.0,0),(0,-g,0))],mat,**k)
def run(CAST,names,samples=40):
    for n in names:
        f=CAST[n](); studio2(); bpy.context.scene.cycles.samples=samples; f.tame(); dg=bpy.context.evaluated_depsgraph_get(); print("TRIS",n,sum(sum(len(p.vertices)-2 for p in o.evaluated_get(dg).data.polygons) for o in bpy.data.objects if o.type=="MESH" and not o.hide_render)); bpy.ops.wm.save_as_mainfile(filepath=W+n+".blend")
        hz=f.j("head").z+.06; shot(W+n+"_full.png",(0,0,.93),(1.5,-5,1.25),92,900,1200)
        if "quick" not in sys.argv: shot(W+n+"_face.png",(0,-.03,hz-.03),(.42,-1.5,hz+.03),85,900,900); bpy.data.objects["fl"].rotation_euler.z=math.pi; shot(W+n+"_back.png",(0,0,.95),(-1.9,3.6,1.35),74,900,1200)
def sm(x): x=max(0,min(1,x)); return x*x*(3-2*x)
def gp(on,c0,c1,way,half,mat,lift=.006,thick=.007,rim=None,corner=.018,step=0,margin=.018,nu=44,nv=0,maxr=.3,dome=0,name="shell",bevel=.0022,relax=5,trim=None):
    """A clean hard plate round an axis from c0 to c1, facing way. half: degrees each side, or rows of (t, degrees towards -, degrees towards +). step: a raised middle, margin in from the edge."""
    c0,c1=Vector(c0),Vector(c1); L=(c1-c0).length; u=(c1-c0)/L; w=Vector(way); w=(w-u*w.dot(u)).normalized(); v=u.cross(w); nv=nv or max(10,int(L/.0065)); H=half if isinstance(half,(list,tuple)) else [(0,half,half),(1,half,half)]
    def hv(t,k):
        for a,b in zip(H,H[1:]):
            if t<=b[0]: s=(t-a[0])/(b[0]-a[0]); s=s*s*(3-2*s) if len(H)>2 else s; return math.radians(a[k]+(b[k]-a[k])*s)
        return math.radians(H[-1][k])
    A=[]; R=[]
    for j in range(nv+1):
        t=j/nv; row=[]; ra=[]
        for i in range(nu+1): s=-1+2*i/nu; a=s*(hv(t,1) if s<0 else hv(t,2)); d=w*math.cos(a)+v*math.sin(a); c=c0.lerp(c1,t); p,_=on.ray(c,d); r=(p-c).dot(d) if p else None; row.append(a); ra.append(r if r and .01<r<maxr else None)
        A.append(row); R.append(ra)
    al=sorted(r for x in R for r in x if r); med=al[len(al)//2]
    for x in R:
        good=[r for r in x if r]; m=sorted(good)[len(good)//2] if good else med
        for i in range(nu+1): x[i]=x[i] if x[i] and x[i]<m*1.5 else m
    for k in range(relax+16):
        Q_=[[(R[max(j-1,0)][i]+R[min(j+1,nv)][i]+R[j][max(i-1,0)]+R[j][min(i+1,nu)]+2*R[j][i])/6 for i in range(nu+1)] for j in range(nv+1)]; R=[[max(a,b) if k<relax else b for a,b in zip(x,y)] for x,y in zip(R,Q_)]
    bm=bmesh.new(); G=[]
    for j in range(nv+1):
        t=j/nv; e=min(t,1-t)*L; k=corner-math.sqrt(max(0,corner**2-(corner-e)**2)) if e<corner else 0; row=[]
        for i in range(nu+1):
            a,r=A[j][i],R[j][i]; W=max(abs(A[j][0] if a<0 else A[j][-1]),1e-3)*r; a2=a*(1-k/W); de=min(e,W-abs(a)*r); r2=r+lift+(step*sm((de-margin)/.006) if step else 0)
            if dome: q=max(0,1-t/dome); r2*=math.sqrt(max(.0,1-q*q*.8))
            row.append(bm.verts.new(c0.lerp(c1,t)+(w*math.cos(a2)+v*math.sin(a2))*r2))
        G.append(row)
    for p,q in zip(G,G[1:]): [bm.faces.new((p[i],p[i+1],q[i+1],q[i])) for i in range(nu)]
    bm.normal_update(); m_=c0.lerp(c1,.5)
    if sum(z.normal.dot(z.calc_center_median()-m_) for z in bm.faces)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    o=new(name,bm,mat,thick)
    if rim: o.data.materials.append(rim); o.modifiers["t"].material_offset_rim=1
    b=o.modifiers.new("b","BEVEL"); b.width=bevel; b.segments=2; b.limit_method="ANGLE"; b.angle_limit=.9; o["axis"]=1; return o
def pad(f,on,a,b,t0,t1,way,half,mat,**k): a,b=Vector(a),Vector(b); return gp(on,a.lerp(b,t0),a.lerp(b,t1),way,half,mat,**k)
def trunk(f): z=f.j("pelvis").z+.1; n=f.neckplane()[0]; return z,n,f.j("upperarm_l"),f.j("spine_02").y
def chest(f,on,mat,back=False,bot=.03,top=.075,half=((0,70),(.35,78),(.62,62),(1,48)),**k):
    z,n,S,y=trunk(f); return gp(on,(0,y,z+bot),(0,y,n.z-top),(0,1 if back else -1,0),[(t,h,h) for t,h in half],mat,nu=70,**k)
def cap(on,c,way,mat,along=None,a0=62,a1=80,lift=.012,thick=.008,rim=None,step=0,margin=.02,n=72,m=26,name="shell",maxr=.2):
    """A domed plate over a joint: a0 degrees across, a1 along."""
    c=Vector(c); w=Vector(way).normalized(); v=Vector(along or (0,0,-1)); v=(v-w*v.dot(w)).normalized(); x=v.cross(w); R=[]; P=[]
    for j in range(m+1):
        r_=[];p_=[]
        for i in range(n):
            a=i/n*math.tau; ca,sa=math.cos(a),math.sin(a); lim=1/((abs(ca)/a1)**2.6+(abs(sa)/a0)**2.6)**(1/2.6); ph=math.radians(lim)*j/m; d=w*math.cos(ph)+(v*ca+x*sa)*math.sin(ph); q,_=on.ray(c,d); r=(q-c).dot(d) if q else None; r_.append(r if r and r<maxr else None); p_.append(d)
        R.append(r_); P.append(p_)
    g=sorted(r for x_ in R for r in x_ if r); md=g[len(g)//2]; R=[[min(r,md*1.35) if r else md for r in x_] for x_ in R]
    for k in range(18):
        R[0]=[sum(R[1])/n]*n; Z=[[(R[max(j-1,0)][i]+R[min(j+1,m)][i]+R[j][i-1]+R[j][(i+1)%n]+2*R[j][i])/6 for i in range(n)] for j in range(m+1)]; R=[[max(a,b) if k<5 else b for a,b in zip(p,q)] for p,q in zip(R,Z)]
    bm=bmesh.new(); G=[[bm.verts.new(c+P[j][i]*(R[j][i]+lift+(step*sm(((1-j/m)*R[j][i]*1.2-margin)/.006) if step else 0))) for i in range(n)] for j in range(1,m+1)]; t=bm.verts.new(c+w*(R[0][0]+lift+step)); [bm.faces.new((t,G[0][i],G[0][(i+1)%n])) for i in range(n)]
    for p,q in zip(G,G[1:]): [bm.faces.new((p[i],q[i],q[(i+1)%n],p[(i+1)%n])) for i in range(n)]
    bm.normal_update()
    if sum(z.normal.dot(z.calc_center_median()-c) for z in bm.faces)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    o=new(name,bm,mat,thick)
    if rim: o.data.materials.append(rim); o.modifiers["t"].material_offset_rim=1
    b=o.modifiers.new("b","BEVEL"); b.width=.002; b.segments=2; b.limit_method="ANGLE"; b.angle_limit=.9; return o
def shoulder(f,on,s,q,mat,a0=52,a1=66,up=.45,**k): sh,el,*_=limbs(f,s); u=(el-sh).normalized(); return cap(on,sh+u*.035,(q,0,up),mat,u,a0,a1,**k)
def under(g,z,f):
    """The part of the undersuit that nobody will ever see, under a closed top, goes."""
    n=f.neckplane()[0]; w=f.wrists(.05); cutout(g,lambda c:c.z>z and (c-n).length>.115 and all((c-p).dot(a)<-.02 for p,a,_ in w) or c.z>z and abs(c.x)<.3 and (c-n).length>.115 and c.z>z+.1)
def skinoff(f,face=True):
    """Nobody inside to be seen: no head is drawn under a closed helmet."""
    for o in bpy.data.objects:
        if o.type=="MESH" and (o==f.b or any(k in o.name for k in ("eyebrow","eyelash","high-poly","short","ponytail"))): o.hide_render=True
def shells(): return On(*[o for o in bpy.data.objects if o.name.startswith("shell")])
def tag(on,x,z,mat,w=.06,h=.02,back=False): p,_=on.ray((x,(-1,1)[back],z),(0,(1,-1)[back],0)); p and box(p+Vector((0,(-.002,.002)[back],0)),(w,.005,h),mat,.002)
def greave(f,mat,rim,half=70,step=.003,t=(.2,.84),lift=.007):
    ob=On(*[o for o in bpy.data.objects if o.name.startswith(("boot","coverall")) and not o.hide_render]); [pad(f,ob,limbs(f,s)[4],limbs(f,s)[5],*t,(0,-1,0),half,mat,rim=rim,lift=lift,step=step,maxr=.14,relax=16) for s in "lr"]
def toecap(f,mat):
    for o in [o for o in bpy.data.objects if o.name.startswith("boot")]:
        c=sum((v.co for v in o.data.vertices if v.co.z<.06),Vector())/max(1,sum(v.co.z<.06 for v in o.data.vertices)); y0=min(v.co.y for v in o.data.vertices); o.data.materials.append(mat); panel(o,[((0,y0+.075,0),(0,1,.35)),((0,0,.09),(0,0,1))],mat,groove=.001)
