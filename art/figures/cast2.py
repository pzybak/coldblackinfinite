"""The second round. usage: blender -b -P cast2.py -- name... [quick]"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit2 import *
def M2():
    m=mats(); m.update(under=cloth("under","22262b",.05,.6,.7),ceram=cloth("ceram","c3bfb2",1.1,.2,.4,"paint",.4),gun=cloth("gun","33393f",.9,.3,.42,"paint",.35),dk=plain("dk","15171a",.45),org=cloth("org","c4511f",1.,.2,.45,"paint",.35),amber=glowm("amber","ff9a3c"),cyan=glowm("cyan","58d6e8",3),scr=glowm("scr","2f8fa0",1.2)); return m
def gauntlet(f,on,s,q,mat,rim,scr,t0=.3,t1=.84,half=62):
    sh,el,wr,*_=limbs(f,s); pad(f,on,el,wr,t0,t1,(q*.8,-.6,0),half,mat,rim=rim,lift=.004,thick=.007,step=.003,margin=.012,maxr=.1); a=el.lerp(wr,(t0+t1)/2); d=Vector((q*.8,-.6,0)); u=(wr-el).normalized(); d=(d-u*d.dot(u)).normalized(); p,_=on.ray(a+d*.2,-d)
    if p and scr: o=bar(p+d*.018-u*.035,p+d*.018+u*.035,.042,.008,scr[0],.003,side=d.cross(u)); bar(p+d*.0215-u*.03,p+d*.0215+u*.03,.034,.002,scr[1],.0008,side=d.cross(u))
def jacketof(f,g,mat,z,off=.02,hem=-.01,cuff=.03,res=.0098,grow=.05,neck=.1,**k):
    n0=f.neckplane()[0]; v=garment(f.cut,"jacket",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.6)],lambda c,n:off,smooth=12,res=res,planes2=[((n0+Vector((0,-.01,-.012))),(0,-.4,1),neck),((0,0,z+hem),(0,-.12,-1),.26),*f.wrists(cuff,True)]); drape(v,f.cut,pins(v,.02),grow=grow,stiff=16,bend=1.2,gap=.011,frames=30); under(g,z+.04,f); finish(v,mat,.004); return v
def crew2():
    """The player aboard: a short panelled flight jacket over a fitted undersuit."""
    f=Fig(dict(gender=1,age=.58,muscle=.6,weight=.45,race=dict(caucasian=.75,asian=.25)),"middleage_caucasian_male","short02","eyebrow001",turn=-8,down=30); M=M2(); D=M["dk"]; g=slim(f,cloth("slate","454e57",.08)); z=g["z"]
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); panel(g,[((q*(abs(hp.x)+.035),0,0),(-q,0,0)),((0,0,z-.02),(0,0,1))],M["under"]); panel(g,[((0,0,kn.z+.11),(0,0,1)),((0,0,kn.z-.1),(0,0,-1))],M["under"])
    v=jacketof(f,g,cloth("jacket","5b6873",.09,.6,.7),z); zz,n0,S,y=trunk(f)
    for s,q in Q:
        sh,el,wr,*_=limbs(f,s); u=(el-sh).normalized(); panel(v,[(sh+u*.16,u),((q*.06,0,sh.z-.0),(-q*.55,0,-1)),((0,0,0),(-q,0,0))],M["band"]); panel(v,[(el-u*.045,-u),((q*.2,0,0),(-q,0,0))],M["under"]); panel(v,[((q*.125,0,0),(-q,0,0)),((0,0,sh.z-.16),(q*.25,0,1)),((q*.2,0,0),(q,0,0))],M["under"])
    on=On(v); hardcollar(f,on,v.data.materials[0],h=.05,gap=.012,rim=D); L=[(.05,-.5,n0.z-.05),(.055,-.5,S.z-.08),(.02,-.5,z+.16),(-.02,-.5,z+.08),(-.02,-.5,z+.01)]; strap(on,L,.026,D,.004,.002,ray=(0,1,0)); strap(on,L,.005,M["amber"],.001,.0062,ray=(0,1,0))
    around(on,(0,0,z+.008),UP,[(-.02,.003),(-.016,.008),(.018,.008),(.022,.003)],D,.003,ease=14); p,_=on.ray((-.02,-1,z+.008),(0,1,0)); box(p+Vector((0,-.013,0)),(.06,.012,.05),M["gun"],.005); box(p+Vector((0,-.02,0)),(.03,.003,.006),M["amber"],.001)
    for s,q in Q: gauntlet(f,on,s,q,M["gun"],D,(D,M["scr"]) if s=="l" else None); w=f.wrists(.036)["lr".index(s)]; around(on,w[0],w[1],[(-.012,.002),(.014,.003)],D,.003,maxr=.09,ease=6)
    og=On(g)
    for s,q in Q: sh,el,wr,hp,kn,an=limbs(f,s); pad(f,og,hp,kn,.36,.68,(q,-.25,0),42,M["gun"],rim=D,lift=.004,step=.004); pad(f,og,kn,an,-.17,.14,(0,-1,0),58,M["gun"],rim=D,lift=.006,step=.004,corner=.03)
    tag(on,-.09,S.z-.1,M["ceram"]); chest(f,on,M["gun"],True,bot=.1,top=.13,half=((0,22),(.5,30),(1,30)),rim=D,lift=.006,step=.006,thick=.01); oo=shells(); [strap(oo,[(x,.5,z+.17),(x,.5,z+.22),(x,.5,z+.27)],.006,M["amber"],.002,.001,ray=(0,-1,0)) for x in (-.03,.03)]
    boots(f,M["blk"],M["rub"],top=.27,off=.009); toecap(f,M["gun"]); greave(f,M["gun"],D); return f
def helm(f,on,shell,dark,vis,lit,rub,X=(.098,.128,.135),up=.022,clear=False,crest=None,lo=-.18,hi=.36):
    """A closed helmet: skull shell, brow, a wide bent visor, jaw."""
    e,fw,rt=headframe(f); c=e-fw*.085+Vector((0,0,up)); N,Mm=128,96
    def P(th,ph,k=1.):
        x,y,z=math.sin(th)*math.cos(ph),math.cos(th)*math.cos(ph),math.sin(ph); l=(abs(x)**2.5+abs(y)**2.5+abs(z)**2.5)**(1/2.5); x,y,z=x/l*X[0],y/l*X[1],z/l*X[2]
        if z<-.03: t=min(1,(-z-.03)/.09); x*=1-.2*t*max(0,math.cos(th)); y*=1-.13*t*max(0,-math.cos(th)); y+=.012*t*max(0,math.cos(th))**4
        return c+rt*x*k+fw*y*k+Vector((0,0,z*k))
    edge=lambda th:(lo-.10*max(0,1-abs(th)/.5),hi) 
    def surf(test,k,mat,th_=.004,name="helm",rim=None):
        bm=bmesh.new(); g={}
        for i in range(N):
            for j in range(Mm+1): g[i,j]=bm.verts.new(P(-math.pi+i/N*math.tau,-1.02+(math.pi/2+1.02-.001)*j/Mm,k))
        for i in range(N):
            for j in range(Mm):
                th=-math.pi+(i+.5)/N*math.tau; ph=-1.02+(math.pi/2+1.02)*(j+.5)/Mm
                if test(th,ph): bm.faces.new((g[i,j],g[(i+1)%N,j],g[(i+1)%N,j+1],g[i,j+1]))
        bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context="VERTS"); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0004); [bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if v.is_boundary],factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True) for _ in range(6)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces); o=new(name,bm,mat,th_); 
        if rim: o.data.materials.append(rim); o.modifiers["t"].material_offset_rim=1
        b=o.modifiers.new("b","BEVEL"); b.width=.0015; b.segments=2; b.limit_method="ANGLE"; b.angle_limit=.8; return o
    V=lambda th,ph:abs(th)<1.45 and edge(th)[0]-.22*max(0,abs(th)-.9)*-1<ph<hi-.12*max(0,abs(th)-.8)
    surf(lambda th,ph:not(clear and V(th,ph)),1.0,dark,.003); surf(lambda th,ph:V(th,ph),1.018,vis,.003,"visor"); surf(lambda th,ph:ph>hi+.05 and abs(th)>.0 and not V(th,ph),1.03,shell,.007,rim=dark) ; surf(lambda th,ph:abs(th)>1.62 and -.55<ph<=hi+.0,1.03,shell,.007,rim=dark); surf(lambda th,ph:abs(th)<1.35 and ph<lo-.16-.0*abs(th),1.03,shell,.007,rim=dark); surf(lambda th,ph:(abs(math.sin(th))<.2 and abs(th)>-1) and ph>hi+.12,1.095,crest or shell,.006,"crest",rim=dark)
    for q in (-1,1): disc(P(q*math.pi/2,-.02,1.05),rt*q,.026,.018,dark,lit); bar(P(q*.62,-.62,1.075),P(q*1.05,-.5,1.075),.006,.01,rub,.002)
def guard2():
    """Station security: a closed helmet and segmented armour over a dark undersuit."""
    f=Fig(dict(gender=1,age=.6,muscle=.72,weight=.5,race=dict(african=1)),"middleage_african_male",None,"eyebrow007",turn=-9,down=30,hands=False); M=M2(); g=slim(f,cloth("navy","1b2230",.06),fat=-.004); z=g["z"]; on=On(g); A=cloth("armour","2c3a50",1.,.25,.4,"paint",.35); D=M["dk"]; zz,n0,S,y=trunk(f)
    chest(f,on,A,rim=D,lift=.012,thick=.009,bot=.15,step=.005,margin=.03,corner=.03); chest(f,on,A,True,rim=D,lift=.012,thick=.009,bot=.12,step=.005,margin=.03,corner=.03)
    for i,b in enumerate((.1,.055,.01)): gp(on,(0,y,z+b),(0,y,z+b+.042),(0,-1,0),62-3*i,M["gun"],rim=D,lift=.007+.0015*(2-i),thick=.006,nu=60,corner=.012)
    oo=shells(); strap(oo,[(x,-.5,S.z-.115-.02*(1-abs(x)/.1)) for x in (-.1,-.05,0,.05,.1)],.007,M["cyan"],.0015,.0005,ray=(0,1,0)); tag(oo,-.08,S.z-.07,M["ceram"],.06,.018)
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); pad(f,on,sh,el,.38,.72,(q,-.1,.2),75,M["gun"],rim=D,lift=.007,maxr=.12); shoulder(f,on,s,q,A,58,72,rim=D,lift=.014,thick=.009,step=.005)
        pad(f,on,el,wr,.12,.84,(q*.8,-.6,0),80,A,rim=D,lift=.007,step=.004,maxr=.1); pad(f,on,hp,kn,.22,.7,(q*.6,-.8,0),68,A,rim=D,lift=.007,step=.005,corner=.03); pad(f,on,kn,an,-.17,.13,(0,-1,0),66,M["gun"],rim=D,lift=.013,thick=.009,step=.005,corner=.035); glove(f.body,f.rig,s,M["blk"],.003,2,.05)
    belted(on,z-.045,D,M["met"],.045,.008); [pouch(on,z-.05,x,D,.07,.09,.034) for x in (.17,-.17)]; hardcollar(f,on,M["gun"],h=.055,gap=.016,rim=D,back=.01); boots(f,M["blk"],M["rub"],top=.27,off=.009); toecap(f,M["gun"]); greave(f,A,D,78,.004,(.2,.86),.009)
    helm(f,on,A,D,plain("visorblk","0a0d10",.05,.6),M["cyan"],M["rub"]); skinoff(f); return f
def exo(f,on,mat,D,joint,lit,arms=True):
    """A lifting frame: struts down the outside of the legs, a hip ring, a spine and two shoulder arms."""
    z,n0,S,y=trunk(f); H={}
    around(on,(0,0,z-.05),UP,[(-.024,.004),(-.02,.013),(.02,.013),(.024,.004)],mat,.004,ease=20)
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); X=Vector((q,0,0)); out=lambda c,d=.02:on.ray(c,X)[0]+X*d; a=out(Vector((hp.x,hp.y+.01,hp.z-.0)),.022); k=out(kn,.022); b=Vector((an.x+q*.066,an.y,.1)); u=(k-a).normalized(); w=(b-k).normalized()
        disc(a,X,.042,.034,D,joint); disc(k,X,.036,.03,D,joint); bar(a+u*.045,k-u*.035,.026,.046,mat,.007,side=X); bar(k+w*.033,b,.024,.042,mat,.007,side=X); Y=Vector((0,.032,0)); tube([a+u*.06+Y,a+u*.2+Y],.009,joint); tube([a+u*.19+Y,k-u*.03+Y*.8],.0055,M_["met"]); bar(a+u*.1+X*.0135,a+u*.18+X*.0135,.003,.008,lit,.001,side=X)
        pad(f,on,hp,kn,.5,.72,(q*.9,-.45,0),70,D,lift=.004,thick=.006,corner=.012); pad(f,on,kn,an,.28,.46,(q*.9,-.45,0),75,D,lift=.004,thick=.006,corner=.012); disc(b,X,.026,.026,D,joint); box((an.x+q*.0,an.y-.01,.018),(.13,.12,.022),mat,.006); bar(b,(b.x,b.y,.02),.018,.04,mat,.004,side=X); h=on.ray((q,y+.02,z-.05),-X)[0]; bar(h+X*.012,a+Vector((0,0,.03)),.03,.026,mat,.006,side=X)
        if arms:
            p=Vector((q*.12,.0,S.z)); r=on.ray((q*.12,1,S.z-.02),(0,-1,0))[0]+Vector((0,.045,0)); t=on.ray((q*.12,.03,2),(0,0,-1))[0]+Vector((0,0,.035)); fr=on.ray((q*.115,-1,S.z-.08),(0,1,0))[0]+Vector((0,-.02,0)); tube([r-Vector((0,0,.12)),r,t+Vector((0,.05,.01)),t+Vector((0,-.05,-.005)),fr+Vector((0,-.012,.05)),fr],.014,mat,res=16); disc(fr-Vector((0,0,.01)),(0,-1,0),.026,.024,D,lit)
    b=on.ray((0,1,z+.2),(0,-1,0))[0].y
    for i in range(6): box((0,b+.03,z+.02+i*.055),(.075-.003*i,.04,.042),D if i%2 else mat,.008)
    box((0,b+.06,S.z-.06),(.3,.09,.16),mat,.022,seg=5); box((0,b+.107,S.z-.06),(.2,.012,.09),D,.006); [box((x,b+.115,S.z-.06),(.012,.004,.06),lit,.001) for x in (-.05,0,.05)]; [tube([(q*.1,b+.06,S.z-.13),(q*.16,b+.05,z+.1),(q*.17,b-.02,z-.04)],.008,M_["rub"],ribs=40,amp=.002) for q in (-1,1)]
def docker2():
    """Dock hand: a heavy worksuit in a powered lifting frame, a hard half-helmet with a clear face shield."""
    global M_; f=Fig(dict(gender=0,age=.55,muscle=.65,weight=.5,race=dict(african=.8,caucasian=.2)),"young_african_female","short04","eyebrow002",turn=10,down=32,targets=(("eyebrows-angle-up",.6),),hands=False); M=M_=M2(); D=M["dk"]; g=work(f,cloth("ochre","6b5638",.09),slack=.08); z=g["z"]; zz,n0,S,y=trunk(f)
    for s,q in Q: sh,el,wr,hp,kn,an=limbs(f,s); u=(el-sh).normalized(); panel(g,[((0,0,kn.z+.12),(0,0,1))],M["under"]); panel(g,[(el-u*.06,-u),((q*.2,0,0),(-q,0,0))],M["under"])
    panel(g,[((0,0,S.z-.1),(0,0,-1)),((.17,0,0),(1,0,0)),((-.17,0,0),(-1,0,0))],M["under"]); on=On(g); hardcollar(f,on,M["under"],h=.045,gap=.014,rim=D)
    Y=cloth("safety","d09a22",1.,.2,.45,"paint",.45); chest(f,on,Y,rim=D,lift=.01,thick=.009,bot=.17,top=.11,half=((0,34),(.5,44),(1,34)),step=.006,margin=.022,corner=.03); oo=shells(); tag(oo,-.05,S.z-.12,M["ceram"],.05,.018); [strap(oo,[(x0,-.5,z+.2),(x0+.03,-.5,z+.235)],.012,D,.001,.0008,ray=(0,1,0)) for x0 in (-.07,-.045,-.02,.005,.03)]
    for s,q in Q: sh,el,wr,hp,kn,an=limbs(f,s); shoulder(f,on,s,q,Y,44,58,rim=D,lift=.008,step=.004); glove(f.body,f.rig,s,M["rub"],.0045,3,.05); gauntlet(f,on,s,q,M["gun"],D,(D,M["scr"]) if s=="r" else None); pad(f,on,kn,an,-.17,.14,(0,-1,0),60,M["gun"],rim=D,lift=.006,step=.005,corner=.03)
    boots(f,M["blk"],M["rub"],top=.27,off=.012,trim=D); toecap(f,Y); exo(f,on,Y,D,M["gun"],M["amber"])
    halfhelm(f,Y,D,M["amber"],tint("shield","ffd9a0",.16)); return f
def skullcap(f,k,test,mat,th_=.006,rim=None,name="cap",X=(.092,.118,.12),up=.03):
    e,fw,rt=headframe(f); c=e-fw*.082+Vector((0,0,up)); N,Mm=120,80; bm=bmesh.new(); g={}
    def P(th,ph):
        x,y,z=math.sin(th)*math.cos(ph),math.cos(th)*math.cos(ph),math.sin(ph); l=(abs(x)**2.3+abs(y)**2.3+abs(z)**2.3)**(1/2.3); return c+(rt*x*X[0]+fw*y*X[1]+Vector((0,0,z*X[2])))*(k/l)
    for i in range(N):
        for j in range(Mm+1): g[i,j]=bm.verts.new(P(-math.pi+i/N*math.tau,-1.1+(math.pi/2+1.099)*j/Mm))
    for i in range(N):
        for j in range(Mm):
            if test(-math.pi+(i+.5)/N*math.tau,-1.1+(math.pi/2+1.1)*(j+.5)/Mm): bm.faces.new((g[i,j],g[(i+1)%N,j],g[(i+1)%N,j+1],g[i,j+1]))
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context="VERTS"); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0004); [bmesh.ops.smooth_vert(bm,verts=[v for v in bm.verts if v.is_boundary],factor=.5,use_axis_x=True,use_axis_y=True,use_axis_z=True) for _ in range(8)]; bmesh.ops.recalc_face_normals(bm,faces=bm.faces); o=new(name,bm,mat,th_)
    if rim: o.data.materials.append(rim); o.modifiers["t"].material_offset_rim=1
    b=o.modifiers.new("b","BEVEL"); b.width=.0015; b.segments=2; b.limit_method="ANGLE"; b.angle_limit=.8; return P
def halfhelm(f,shell,D,lit,glass):
    e,fw,rt=headframe(f); lo=lambda th:.30-.62*sm((abs(th)-.75)/.5); P=skullcap(f,1.0,lambda th,ph:ph>lo(th),D,.004); skullcap(f,1.06,lambda th,ph:ph>lo(th)+.1 and abs(math.sin(th))*math.cos(ph)>.2,shell,.006,D); skullcap(f,1.09,lambda th,ph:ph>.42 and abs(math.sin(th))*math.cos(ph)<.13,shell,.007,D)
    skullcap(f,1.12,lambda th,ph:abs(th)<1.2 and -.95<ph<.34,glass,.0025,name="shield")
    for q in (-1,1): disc(P(q*1.5,.02)+rt*q*.006,rt*q,.03,.022,D,lit); bar(P(q*.75,.5)+fw*.004,P(q*.4,.5)+fw*.006,.016,.012,lit,.002)
def medic2():
    """Medic: a long asymmetric clinical tunic with a hard collar, a diagnostic gauntlet and an eyepiece."""
    f=Fig(dict(height=.62,gender=0,age=.6,muscle=.45,weight=.45,race=dict(asian=.9,caucasian=.1)),"middleage_asian_female","ponytail01","eyebrow001",turn=-6,down=30,targets=(("eyebrows-angle-up",.8),)); M=M2(); D=M["dk"]; T=cloth("teal","1f5a58",.06); g=slim(f,T); z=g["z"]; zz,n0,S,y=trunk(f)
    for s,q in Q: sh,el,wr,hp,kn,an=limbs(f,s); panel(g,[((q*(abs(hp.x)+.03),0,0),(-q,0,0)),((0,0,z-.02),(0,0,1))],M["under"])
    W=cloth("white","c4c8c3",.07,.4,.7,dirt=.15); v=garment(f.cut,"coat",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.75)],lambda c,n:.018,smooth=12,res=.0105,planes2=[(n0+Vector((0,-.01,-.012)),(0,-.4,1),.1),*f.wrists(.03,True)],skirt=[(z+.05,.13,.1,.0),(z-.02,.165,.13,.0),(z-.2,.205,.165,.0),(z-.42,.23,.19,.0)]); drape(v,f.cut,pins(v,.02),waist=(z+.03,.05,.24),grow=.045,stiff=14,bend=.9,gap=.011,frames=36); under(g,z+.04,f)
    bm=bmesh.new(); bm.from_mesh(v.data); keep=[((.0,0,z-.13),(.85,0,-1)),]; lo=Vector((-.0,0,z-.2)); n=Vector((-.62,0,-1)).normalized(); bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+[x for x in bm.faces],plane_co=lo,plane_no=n); bmesh.ops.delete(bm,geom=[x for x in bm.faces if (x.calc_center_median()-lo).dot(n)>0 and abs(x.calc_center_median().x)<.27 and x.calc_center_median().z<z-.06 and not (abs(x.calc_center_median().x)>.2 and x.calc_center_median().z>z-.16)],context="FACES"); big(bm); bm.to_mesh(v.data); bm.free(); finish(v,W,.004)
    panel(v,[((.05,0,0),(-1,0,0)),((0,0,S.z-.09),(-.45,0,1)),((.17,0,0),(1,0,0)),((0,0,0),(0,1,0))],cloth("mint","8fb0a8",.07,.4,.7,dirt=.15)); [panel(v,[((q*.24,0,0),(-q,0,0)),(limbs(f,s)[1],limbs(f,s)[0]-limbs(f,s)[1])],T) for s,q in Q]
    on=On(v); hardcollar(f,on,W,h=.06,gap=.012,rim=T,back=.03); P_=[(.05,-.5,n0.z-.05),(.05,-.5,S.z-.08),(.05,-.5,z+.1),(.05,-.5,z-.02),(.05,-.6,z-.15)]; strap(on,P_,.016,T,.003,.0015,ray=(0,1,0)); strap(on,P_[:4],.004,M["cyan"],.001,.0045,ray=(0,1,0))
    chest(f,on,M["ceram"],bot=.24,top=.1,half=((0,0.5),(.5,1),(1,1)),lift=.0) if 0 else None; red=plain("redc","c02a1c",.5); [patch(on,(-.085,-.5,S.z-.09),(0,1,0),a,b,red,.002,r=.001,lift=.003) for a,b in ((.05,.016),(.016,.05))]
    around(on,(0,0,z+.02),UP,[(-.024,.002),(-.02,.007),(.02,.007),(.024,.002)],D,.003,ease=12); [(lambda p:(box(p+Vector((0,-.014,-.0)),(.032,.022,.07),M["ceram"],.005),box(p+Vector((0,-.026,.01)),(.02,.002,.03),c_,.001)))(on.ray((x,-1,z+.0),(0,1,0))[0]) for x,c_ in ((-.105,M["cyan"]),(-.068,M["amber"]),(-.031,M["cyan"]))]
    for s,q in Q: gauntlet(f,on,s,q,M["ceram"],D,(D,M["scr"]) if s=="l" else None,half=75,t0=.22 if s=="l" else .45); shoulder(f,on,s,q,M["ceram"],36,46,rim=T,lift=.005,step=.003)
    chest(f,on,M["ceram"],True,bot=.1,top=.12,half=((0,30),(.5,42),(1,34)),rim=D,lift=.008,step=.02,margin=.02,thick=.012,corner=.03); oo=shells(); [patch(oo,(0,.8,S.z-.12),(0,-1,0),a,b,red,.002,r=.001,lift=.002) for a,b in ((.08,.026),(.026,.08))]
    visorband(f,tint("lens","58d6e8",.3),D,h=.03); earpiece(f,D,M["cyan"]); boots(f,plain("clog","b9bdb8",.4),M["rub"],top=.27,off=.008); greave(f,M["ceram"],D,60); return f
def broker2():
    """The broker as before, the buttons and shoes brought up to date."""
    C.GREY=True; f=Fig(dict(gender=1,age=.82,muscle=.45,weight=.62,race=dict(african=.35,caucasian=.65)),"old_caucasian_male","short04","eyebrow004",turn=7,down=31); M=M2(); D=M["dk"]; g=slim(f,cloth("trouser","1b1d22",.06,.4,.8,dirt=.1),slack=.07,fat=0); z=g["z"]; coat=cloth("coat","2c2029",.07,.45,.75,dirt=.1); zz,n0,S,y=trunk(f); gold=plain("brass","b98a3e",.3,1); lin=cloth("lining","7a3a26",.06,.4,.6,dirt=.05)
    v=garment(f.cut,"coat",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.75)],lambda c,n:.024,smooth=14,res=.0108,planes2=[(n0+Vector((0,-.01,.0)),(0,-.4,1),.115),*f.wrists(.006,True)],skirt=[(z+.05,.13,.1,-.01),(z-.02,.18,.145,-.01),(z-.2,.22,.185,-.01),(z-.62,.26,.23,-.01)]); drape(v,f.cut,pins(v,.02),waist=(z+.04,.05,.24),grow=.045,stiff=16,bend=1.2,gap=.012,frames=38); under(g,z+.04,f); finish(v,coat,.004)
    panel(v,[((-.055,0,0),(1,0,0)),((-.16,0,0),(-1,0,0)),((0,0,0),(0,1,0))],cloth("coat2","3a2a33",.07,.45,.5,dirt=.1)); on=On(v); hardcollar(f,on,coat,h=.075,gap=.014,open_=.42,rim=lin,back=.04,top=.02); collar(f,on,lin,h=.045,flare=.004,gap=.004); P_=[(-.055,-.5,n0.z-.045),(-.06,-.5,1.2),(-.05,-.5,z),(-.05,-.6,z-.25),(-.05,-.6,z-.57)]; strap(on,P_,.016,lin,.002,.0015,ray=(0,1,0))
    for h in (S.z-.06,S.z-.15,S.z-.24): p,_=on.ray((-.03,-1,h),(0,1,0)); box(p+Vector((0,-.004,0)),(.055,.007,.012),gold,.003)
    c3_=cloth("coat3","241a22",.07,.45,.45,dirt=.1)
    for s,q in Q: w=f.wrists(.03)["lr".index(s)]; around(on,w[0],w[1],[(-.05,.004),(.022,.005)],D,.003,maxr=.1,ease=8); around(on,w[0],w[1],[(-.056,.004),(-.05,.006)],gold,.002,maxr=.1,ease=8); shoulder(f,on,s,q,c3_,36,46,rim=gold,lift=.004,thick=.006)
    e,fw,rt=headframe(f); earpiece(f,D,M["amber"]); lathe([(-.003,.0185),(-.003,.021),(.004,.021),(.004,.0185),(-.003,.0185)],e+rt*.033+fw*.018,fw,gold,48); lathe([(.0,.0186),(.002,0)],e+rt*.033+fw*.018,fw,tint("mono","ff9a3c",.45),32); tube([e+rt*.055+fw*.02,e+rt*.078-fw*.02,e+rt*.082-fw*.08],.0022,gold); boots(f,plain("shoe","15110f",.25),M["rub"],top=.27,off=.007); greave(f,D,gold,55,0); return f
def suit2():
    """The pressure suit: a dark fitted skin that holds the body by itself, hard shells over it, a close pack, a wide clear visor."""
    f=Fig(dict(gender=1,age=.55,muscle=.6,weight=.5,race=dict(caucasian=.4,african=.6)),"middleage_african_male","short04","eyebrow004",hands=False,down=31,roll=30); M=M2(); D=M["dk"]; W=M["ceram"]; B=M["org"]; z=f.j("pelvis").z+.1; skin_=cloth("skinsuit","2b3035",.05,.8,.6)
    def off(c,n): t=max(0,min(1,(.34-c.z)/.12)); return .015*(1-t)+.006*t
    g=garment(f.cut,"coverall",[(HANDS,.5),(FEET,.5),(["head"],.4)],off,smooth=16,res=.0098,planes2=[(f.neckplane()[0],(0,-.3,1),.11),*f.wrists(.01,True),*f.ankles(.2,.09)]); drape(g,f.cut,pins(g,.03),waist=(z,.06,.3),grow=.03,stiff=20,bend=1.6); finish(g,skin_,.003); on=On(g); zz,n0,S,y=trunk(f); Gr=cloth("mid","59605f",.07,.6,.7)
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); panel(g,[((q*(abs(hp.x)+.03),0,0),(-q,0,0)),((0,0,z-.04),(0,0,1)),((0,0,kn.z+.13),(0,0,-1))],Gr)
        for a,b,c_,r in ((sh,el,wr,.06),(hp,kn,an,.09)):   # ribs where it bends
            for t in range(-3,4):
                e=(b-a).normalized() if t<0 else (c_-b).normalized(); around(on,b+e*t*.0155,e,[(-.005,.0),(-.002,.0045),(.002,.0045),(.005,.0)],M["rub"],.002,n=60,maxr=.14,ease=8,name="rib")
    chest(f,on,W,rim=D,lift=.013,thick=.01,bot=.13,top=.06,step=.006,margin=.03,corner=.035); chest(f,on,W,True,rim=D,lift=.013,thick=.01,bot=.08,top=.05,corner=.035)
    for i,b in enumerate((.075,.02)): gp(on,(0,y,z+b),(0,y,z+b+.05),(0,-1,0),70-4*i,Gr if i else M["gun"],rim=D,lift=.007+.002*(1-i),thick=.007,nu=60,corner=.014)
    around(on,(0,0,z-.045),UP,[(-.026,.003),(-.02,.011),(.02,.011),(.026,.003)],M["gun"],.004,ease=20); oo=shells(); p,_=oo.ray((0,-1,S.z-.17),(0,1,0)); box(p+Vector((0,-.008,0)),(.15,.022,.06),D,.008); box(p+Vector((-.03,-.0195,0)),(.07,.002,.036),M["scr"],.0008); [box(p+Vector((.03+.02*i,-.02,0)),(.01,.004,.03),(M["cyan"],M["cyan"],M["amber"])[i],.001) for i in range(3)]; tag(oo,.07,S.z-.09,W if 0 else D,.055,.018)
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); shoulder(f,on,s,q,W,58,70,rim=D,lift=.013,thick=.009,step=.005); pad(f,on,sh,el,.42,.7,(q,-.1,.2),78,B,rim=D,lift=.006,maxr=.12,thick=.005)
        pad(f,on,hp,kn,.2,.68,(q*.65,-.75,0),74,W,rim=D,lift=.008,step=.005,corner=.035); pad(f,on,kn,an,-.15,.12,(0,-1,0),60,M["gun"],rim=D,lift=.016,thick=.009,step=.005,corner=.035); glove(f.body,f.rig,s,M["rub"],.005,3,.05); gauntlet(f,on,s,q,W,D,(D,M["scr"]) if s=="l" else None,half=80,t0=.3,t1=.82)
        w=(wr-el).normalized(); lathe([(-.016,.036),(-.016,.045),(-.01,.048),(.008,.048),(.014,.044),(.014,.036)],wr-w*.03,w,M["met"])
        t=oo.ray((q*.105,-1,S.z-.06),(0,1,0))[0]; disc(t+Vector((0,-.006,0)),(0,-1,0),.024,.022,M["met"],D); tube([t+Vector((0,-.008,0)),t+Vector((q*.02,-.012,.05)),(q*.125,-.03,S.z+.085),(q*.11,.07,S.z+.06),(q*.1,.13,S.z-.0)],.0095,M["rub"],ribs=60,amp=.003)
    boots(f,M["gun"],M["rub"],top=.28,off=.013); toecap(f,W); greave(f,W,D,76,.004,(.2,.86),.009); ring=f.neckplane()[0]-Vector((0,-.004,.012)); rx=Vector((0,-.2,1)).normalized(); lathe([(-.03,.1),(-.03,.112),(-.022,.118),(-.006,.112),(.004,.112),(.006,.106),(.022,.106),(.026,.1),(.026,.09)],ring,rx,M["met"],96); lathe([(-.002,.1125),(.002,.1125)],ring,rx,M["cyan"],96)
    b=on.ray((0,1,S.z-.1),(0,-1,0))[0].y+.028; box((0,b+.045,S.z-.13),(.3,.13,.38),W,.04,seg=6); box((0,b+.1,S.z-.13),(.12,.05,.33),D,.012); [box((0,b+.127,S.z-.23+.05*i),(.07,.004,.012),M["cyan"] if i<4 else M["amber"],.001) for i in range(5)]
    for s,q in Q: lathe([(0,0),(.004,.03),(.02,.044),(.28,.044),(.3,.034),(.306,.018),(.325,.018),(.327,0)],(q*.1,b+.082,S.z-.3),UP,M["gun"],48); [lathe([(-.008,.0445),(-.008,.048),(.008,.048),(.008,.0445)],(q*.1,b+.082,h),UP,B,48) for h in (S.z-.24,S.z-.06)]; lathe([(0,.012),(-.02,.022),(-.03,.024),(-.03,.018),(-.01,.0)],(q*.12,b+.05,S.z-.325),UP,M["met"],32)
    vis=bpy.data.materials.new("visor"); vis["cbi"]="glass:3a2408:.4:0"; vis.use_nodes=True; n=vis.node_tree.nodes; l=vis.node_tree.links; tr=n.new("ShaderNodeBsdfTransparent"); tr.inputs[0].default_value=(.8,.72,.55,1); gl=n.new("ShaderNodeBsdfGlossy"); gl.inputs["Color"].default_value=(1,.9,.7,1); gl.inputs["Roughness"].default_value=.03; mx=n.new("ShaderNodeMixShader"); lw=n.new("ShaderNodeLayerWeight"); lw.inputs[0].default_value=.22; l.new(lw.outputs["Fresnel"],mx.inputs[0]); l.new(tr.outputs[0],mx.inputs[1]); l.new(gl.outputs[0],mx.inputs[2]); l.new(mx.outputs[0],n["Material Output"].inputs[0])
    helm(f,on,W,D,vis,M["cyan"],M["rub"],X=(.125,.15,.158),up=.008,clear=True,crest=B,lo=-.42,hi=.5); e,fw,rt=headframe(f); c=e-fw*.085+Vector((0,0,.008)); [bar(c+rt*q*.112+fw*.085+Vector((0,0,.088)),c+rt*q*.075+fw*.118+Vector((0,0,.094)),.012,.01,M["amber"] if 0 else glowm("lamp"+str(q),"fff0d8",4),.002) for q in (-1,1)]; return f
# ---- the people of a city: the same parts, mixed
def civ(sex,age,skn,hair,brow,race,top,cols,head=(),muscle=.5,weight=.5,height=.5,legs="slim",turn=0,pack=None,lit="58d6e8",targets=()):
    f=Fig(dict(gender=sex,age=age,muscle=muscle,weight=weight,height=height,race=race),skn,hair,brow,turn=turn,down=31,targets=targets); M=M2(); D=M["dk"]; L=glowm("lit",lit,3); c1,c2,c3,c4=[cloth("c"+str(i),c,.08,.5,.7,dirt=.2) for i,c in enumerate(cols)]; g=work(f,c2,slack=.04 if legs=="slim" else .14,fat=-.004 if legs=="slim" else .008); z=g["z"]; zz,n0,S,y=trunk(f)
    if legs=="slim": [panel(g,[((q*(abs(limbs(f,s)[3].x)+.03),0,0),(-q,0,0)),((0,0,z-.02),(0,0,1))],c4) for s,q in Q]
    if top in("jacket","cloak","vest"): v=jacketof(f,g,c1,z,off=.022 if top=="jacket" else .012,hem=-.03)
    else:
        n=dict(coat=.62,tunic=.3,robe=.8)[top]; v=garment(f.cut,"coat",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.75)],lambda c,n:.02,smooth=12,res=.0108,planes2=[(n0+Vector((0,-.01,-.01)),(0,-.4,1),.11),*f.wrists(.02,True)],skirt=[(z+.05,.135+weight*.02,.105+weight*.03,0),(z-.02,.175,.14,0),(z-.2,.21,.18,0),(z-n,.22+n*.07,.19+n*.07,0)]); drape(v,f.cut,pins(v,.02),waist=(z+.03,.04,.24),grow=.045,stiff=14,bend=.9,gap=.012,frames=34); under(g,z+.04,f); finish(v,c1,.004)
    on=On(v)
    if top=="jacket": [panel(v,[((q*.1,0,0),(-q,0,0)),((0,0,S.z-.12),(0,0,-1)),((q*.2,0,0),(q,0,0))],c3) for s,q in Q]; [panel(v,[(limbs(f,s)[1],limbs(f,s)[0]-limbs(f,s)[1]),((q*.2,0,0),(-q,0,0))],c4) for s,q in Q]; strap(on,[(0,-.5,n0.z-.05),(0,-.5,S.z-.1),(0,-.5,z+.0)],.02,D,.003,.0015,ray=(0,1,0)); around(on,(0,0,z-.012),UP,[(-.016,.002),(-.012,.006),(.014,.006),(.018,.002)],D,.003,ease=12); hardcollar(f,on,c1,h=.055,gap=.016,open_=.3,rim=c3,back=.02)
    if top=="tunic": panel(v,[((.04,0,0),(-1,0,0)),((0,0,0),(0,1,0)),((.19,0,0),(1,0,0))],c3); strap(on,[(.04,-.5,n0.z-.05),(.04,-.5,S.z-.1),(.04,-.5,z),(.04,-.6,z-.27)],.006,L,.0015,.0015,ray=(0,1,0)); around(on,(0,0,z+.02),UP,[(-.026,.002),(-.02,.006),(.02,.006),(.026,.002)],c4,.003,ease=12); hardcollar(f,on,c1,h=.05,gap=.012,rim=c3)
    if top in("coat","robe"): panel(v,[((-.05,0,0),(-1,0,0)),((.05,0,0),(1,0,0)),((0,0,0),(0,1,0))],c3); hardcollar(f,on,c1,h=.07,gap=.018,open_=.45,rim=c3,back=.045,top=.022); collar(f,on,c3,h=.035,flare=.004,gap=.004); [shoulder(f,on,s,q,c4,34,44,rim=D,lift=.005) for s,q in Q] if top=="coat" else around(on,(0,0,z+.02),UP,[(-.035,.002),(-.03,.008),(.03,.008),(.035,.002)],c4,.003,ease=14)
    if top=="vest": panel(v,[((0,0,S.z-.02),(0,0,-1))],c4); chest(f,on,c3,rim=D,lift=.01,bot=.06,top=.1,step=.006,thick=.012,half=((0,60),(.5,66),(1,40))); chest(f,on,c3,True,rim=D,lift=.01,bot=.06,top=.08,step=.006,thick=.012,half=((0,60),(.5,66),(1,40))); around(on,(0,0,z-.01),UP,[(-.02,.002),(-.016,.007),(.016,.007),(.02,.002)],D,.003,ease=12); hardcollar(f,on,c4,h=.045,gap=.012,rim=c3)
    if top=="cloak": cl=cloak([v,g]+[f.body],f,z-.12,c3,z0=n0.z-.012,front=.0,slant=.16,fold=.013,folds=13); o2=On(cl); cw=around(On(f.body),n0+Vector((0,.0,-.035)),(0,-.3,1),[(-.03,.05),(-.012,.062),(.012,.06),(.035,.042),(.045,.026)],c1,.005,ease=14,name="cowl"); disc(o2.ray((.075,-1,S.z-.03),(0,1,0))[0]+Vector((0,-.004,0)),(0,-1,.3),.022,.012,D,L)
    for s,q in Q:
        if "cuffs" in head and top!="cloak": gauntlet(f,on,s,q,M["gun"],D,(D,M["scr"]) if s=="l" else None)
        if "gloves" in head: glove(f.body,f.rig,s,M["blk"],.003,2,.05)
        if legs!="slim" or "knees" in head: sh,el,wr,hp,kn,an=limbs(f,s); pad(f,On(g),kn,an,-.16,.14,(0,-1,0),58,M["gun"],rim=D,lift=.006,step=.004,corner=.03)
    if "visor" in head: visorband(f,tint("lens",lit,.35),D,h=.032)
    if "mask" in head: respirator(f,M["gun"],D,L)
    if "ear" in head: earpiece(f,D,L)
    if "cap" in head: skullcap(f,1.0,lambda th,ph:ph>.34-.42*sm((abs(th)-.8)/.6),c4,.004,c3); skullcap(f,1.05,lambda th,ph:ph>.42 and abs(math.sin(th))*math.cos(ph)<.14,c3,.004)
    if "hood" in head: skullcap(f,1.12,lambda th,ph:ph>(.66 if abs(th)<.7 else .66-1.9*sm((abs(th)-.7)/.32)) and ph>-1.05,c1,.005,c3,X=(.1,.125,.125),up=.012); around(On(f.body),n0+Vector((0,.0,-.03)),(0,-.3,1),[(-.03,.04),(-.005,.055),(.02,.05),(.05,.03)],c1,.005,ease=14,name="cowl")
    if pack: b=on.ray((0,1,S.z-.12),(0,-1,0))[0].y; box((0,b+.06,S.z-.13),(.24,.12,.32),c4,.035,seg=5); box((0,b+.122,S.z-.08),(.14,.01,.12),M["gun"],.004); box((0,b+.129,S.z-.04),(.08,.003,.008),L,.001); [strap(on,[(q*.1,-.3,z+.12),(q*.1,-.3,S.z-.08),(q*.1,-.1,S.z+.04),(q*.1,.05,S.z+.06),(q*.1,.2,S.z-.02)],.028,D,.004,.002) for q in (-1,1)]
    boots(f,M["blk"],M["rub"],top=.27,off=.009); toecap(f,M["gun"]) if "knees" in head else None; greave(f,M["gun"],D,52) if "knees" in head else None; return f
A_,C_,F_=dict(asian=1),dict(caucasian=1),dict(african=1)
CIV=dict(
 c1=lambda:civ(0,.45,"young_asian_female","bob02","eyebrow003",A_,"jacket",("8a3a2a","23262b","b9b3a5","2e3238"),("visor","cuffs"),height=.66,lit="ff9a3c"),
 c2=lambda:civ(1,.7,"middleage_african_male",None,"eyebrow007",F_,"robe",("6f5a34","2a2623","a99c7d","3a2b1d"),(),weight=.6,height=.49),
 c3=lambda:civ(1,.4,"young_asian_male","short01","eyebrow005",A_,"cloak",("3d4a3c","2b2e2a","5e6b52","20231f"),("mask","gloves","knees"),legs="wide",lit="7fe08a"),
 c4=lambda:civ(0,.75,"old_caucasian_female","ponytail01","eyebrow009",C_,"coat",("2f4a63","1d2126","b7c4c9","22303d"),("ear",),weight=.6,height=.6),
 c5=lambda:civ(0,.5,"young_african_female","braid01","eyebrow002",F_,"tunic",("b9b3a5","26213a","523a68","33284a"),("ear",),height=.6,lit="d38bff"),
 c6=lambda:civ(1,.5,"young_caucasian_male2","short01","eyebrow006",C_,"vest",("4b4f55","2f3337","9c752a","25282c"),("knees","gloves","cap"),muscle=.7,legs="wide",pack=1,lit="ff9a3c"),
 c7=lambda:civ(1,.85,"old_asian_male",None,"eyebrow010",A_,"tunic",("37474a","1f2426","8c3b2c","2a3335"),(),weight=.5,height=.5),
 c8=lambda:civ(0,.4,"young_caucasian_female","short02","eyebrow001",C_,"jacket",("2b2d33","4a3f52","2f8079","1c1e22"),("hood","mask","knees"),pack=1,height=.62),
 c9=lambda:civ(1,.6,"middleage_caucasian_male","short04","eyebrow004",dict(caucasian=.7,african=.3),"coat",("5a4a3a","24262a","c0662a","33291f"),("visor","gloves"),muscle=.6,weight=.65,lit="ff9a3c"),
 c10=lambda:civ(0,.65,"middleage_african_female","afro01","eyebrow008",F_,"cloak",("7c2f3c","2a2024","b98a3e","241a1d"),("ear",),weight=.6,height=.6,lit="ffcf6a"))
CAST2={"crew2":crew2,"guard2":guard2,"docker2":docker2,"medic2":medic2,"broker2":broker2,"suit2":suit2,**CIV}
if __name__=="__main__": run(CAST2,[a for a in sys.argv[sys.argv.index("--")+1:] if a!="quick"])
