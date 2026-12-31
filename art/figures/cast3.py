"""The third round: working gear. usage: blender -b -P cast3.py -- name... [quick]"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from cast2 import *
import cast2
def M3():
    m=mats(); m.update(blk=cloth("blk3","232324",.36,.6,.75,"leather",.55),lea=cloth("lea3","4a3626",.36,.6,.75,"leather",.55),web=cloth("web","2a2b28",.05,.7,.85,dirt=.3),olive=cloth("oliveweb","4a4a3a",.05,.7,.85,dirt=.4),cer=cloth("cer","a8a498",.9,.35,.55,"paint",.6),gun=cloth("gun","3a3d3e",.8,.4,.5,"paint",.5),dk=plain("dk","17181a",.55),alu=plain("alu","8b8c88",.38,1),blu=plain("blued","3a3c40",.42,1),rub=cloth("rub","1e1f20",.35,.6,.8,"rubber",.3),org=cloth("orgp","9c4a22",.9,.35,.6,"paint",.6),orgc=cloth("orgc","9a4a26",.08,.6,.85,dirt=.5),led=glowm("led","7fd08a",2.5),amb=glowm("ambled","ff9a3c",2.5),lampg=glowm("lampg","fff0d8",3),glassy=plain("scrblk","0a1210",.12),ink=glowm("ink","d8a24a",1.2),white=plain("label","b9b6aa",.7),red=plain("redp","8e2a1e",.6)); return m
def seam(on,pts,mat,ray=None,w=.011): strap(on,pts,w,mat,.0016,.0008,ray=ray,step=.007); 
def seams(f,on,mat,z,top=True):
    """Felled seams where a tailor would put them: down the legs, round the thighs, the yoke, the sleeves."""
    zz,n0,S,y=trunk(f)
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); X=Vector((-q,0,0)); seam(on,[Vector((q*.4,hp.y,z-.02)),Vector((q*.4,hp.y,hp.z-.1)),Vector((q*.4,kn.y,kn.z)),Vector((q*.4,an.y,an.z+.16))],mat,X); seam(on,[hp+Vector((q*.0,-.4,-.05)),hp.lerp(kn,.5)+Vector((0,-.4,0)),kn+Vector((0,-.4,.12))],mat,(0,1,0),.008)
        for t in (.62,.86): around(on,hp.lerp(kn,t),kn-hp,[(-.005,.0012),(.005,.0012)],mat,.0016,maxr=.17,ease=2)
        if top: u=(el-sh).normalized(); around(on,sh+u*.045,(u+Vector((q*.55,0,0))).normalized(),[(-.005,.0012),(.005,.0012)],mat,.0016,maxr=.19,ease=3); o=Vector((q*.5,-.2,.35)); seam(on,[sh.lerp(el,.35)+o*.3,el+o*.3,el.lerp(wr,.7)+o*.3],mat,-o)
    if top: [seam(on,[(q*.02,g*.5,n0.z-.07),(q*.09,g*.5,S.z-.045),(q*.17,g*.5,S.z-.06)],mat,(0,-g,0)) for q in (-1,1) for g in (-1,1)]
def quilt(on,c0,c1,way,half,mat,n=7,amp=.0045,lift=.002,**k):
    """Padding stitched in channels across a limb or the trunk."""
    o=gp(on,c0,c1,way,half,mat,lift=lift,thick=.003,corner=k.pop("corner",.012),bevel=.001,name="quilt",nv=n*9,**k); me=o.data; L=len(me.vertices)//(n*9+1); ax=(Vector(c1)-Vector(c0)).normalized(); me.update()
    for i,v in enumerate(me.vertices):
        t=(i//L)/(n*9); e=min(1,min(i%L,L-1-i%L)/3); r=v.co-Vector(c0); r=r-ax*r.dot(ax); v.co+=r.normalized()*amp*abs(math.sin(t*n*math.pi))**.55*e
    me.update(); return o
def buckle(on,p,ray,mat,w=.034,h=.026,rz=0): q,n=on.ray(p,ray); q and box(q-Vector(ray).normalized()*.007,(w,.007,h),mat,.002,(0,0,rz)); q and box(q-Vector(ray).normalized()*.0105,(w*.55,.004,h*.5),M_["dk"],.001)
def harness(f,on,z,web,met,x=.1,legs=True,w=.04,belt=(0,.55,.003)):
    """A recovery harness: shoulder and leg loops in webbing, with real buckles and a ring to clip a line to. belt: how far up it sits, half its width for the webbing's, and how far off the cloth."""
    zz,n0,S,y=trunk(f); bz=z+belt[0]; B=[]
    for s,q in Q:
        B.append(taut(on,overway((y,S.z-.06),(q*x,bz,q*x*1.05),(q*x*.4,bz)),w,web))
        if legs: hp=limbs(f,s)[3]; kn=limbs(f,s)[4]; around(on,hp.lerp(kn,.36),(kn-hp).normalized(),[(-w*.45,.002),(w*.45,.002)],web,.003,maxr=.18,ease=5); strap(on,[Vector((q*.4,hp.y-.03,z)),Vector((q*.4,hp.y-.03,hp.lerp(kn,.36).z))],w*.8,web,.003,.002,ray=(-q,0,0)); buckle(on,hp.lerp(kn,.36)+Vector((q*.02,-.5,0)),(0,1,0),met,.03,.022)
    B.append(around(on.also(*B),(0,0,bz),UP,[(-w*belt[1],belt[2]),(w*belt[1],belt[2])],web,.004,ease=7,name="belt")); all_=on.also(*B); n=int(2*x/.008); h=S.z-.12; bar_=taut(all_,[(Vector((-x-.012+(2*x+.024)*i/n,y,h)),Vector((0,-1,0)),UP) for i in range(n+1)],w*.6,web,lift=.0005); [buckle(all_,(q*x*1.02,-1,S.z-.16),(0,1,0),met) for q in (-1,1)]; [buckle(all_,(q*x,-1,z+.1),(0,1,0),met,.03,.018) for q in (-1,1)]; buckle(all_,(0,-1,bz),(0,1,0),met,.05+.3*belt[0],.04+.3*belt[0]); p,_=all_.also(bar_).ray((0,-1,h),(0,1,0)); ringD(p+Vector((0,-.007,-.012)),met)
def ringD(p,met,r=.017): tube([p+Vector((math.sin(a)*r,-.003*math.cos(a),math.cos(a)*r)) for a in [i/14*math.tau for i in range(15)]],.0028,met)
def port(p,n,met,dark,r=.017,led=None):
    """A hose fitting: a locking ring and a cap."""
    lathe([(-.008,r*1.25),(.0,r*1.25),(.003,r*1.12),(.01,r*1.12),(.012,r),(.02,r),(.021,r*.75),(.014,r*.7),(.014,0)],p,n,met,32,"port"); [box(Vector(p)+Vector(n).normalized()*.007+Vector((math.cos(a)*r*1.18,0,math.sin(a)*r*1.18)),(.005,.007,.005),dark,.001) for a in (.5,2.6,4.7)]
def hose(pts,r,mat,met,ribs=0):
    P=[Vector(p) for p in pts]; tube(P,r,mat,ribs=ribs or int(sum((b-a).length for a,b in zip(P,P[1:]))/.0062),amp=r*.26); [lathe([(-.012,r*.9),(-.012,r*1.25),(.012,r*1.25),(.012,r*.9)],a,b-a,met,24,"ferrule") for a,b in ((P[0],P[1]),(P[-1],P[-2]))]
def flap(on,c,d,w,h,mat,web=None,bulge=.012,met=None):
    """A bellows pocket: bag, flap, and a strap to hold it shut."""
    c,d=Vector(c),Vector(d); patch(on,c,d,w,h,mat,.004,r=.008,bulge=bulge,n=16); patch(on,c+Vector((0,0,h*.34)),d,w*1.05,h*.36,mat,.003,r=.006,lift=bulge+.004,bulge=.003)
    if web: patch(on,c+Vector((0,0,h*.2)),d,w*.2,h*.5,web,.002,r=.002,lift=bulge+.011)
def wrist(f,on,s,q,case,band_):
    """A scuffed instrument in a case, strapped on: a dark screen with a few lines of figures."""
    sh,el,wr,*_=limbs(f,s); u=(wr-el).normalized(); a=el.lerp(wr,.66); d=Vector((q*.75,-.66,0)); d=(d-u*d.dot(u)).normalized(); p,_=on.ray(a+d*.2,-d); x=d.cross(u)
    [around(on,a+u*k,u,[(-.009,.0015),(.009,.0015)],band_,.0025,maxr=.1,ease=5) for k in (-.028,.028)]; bar(p+d*.009-u*.042,p+d*.009+u*.042,.058,.017,case,.005,side=x); bar(p+d*.018-u*.034,p+d*.018+u*.022,.044,.002,M_["glassy"],.0008,side=x); [bar(p+d*.0194-u*(.026-.011*i)-x*.016,p+d*.0194-u*(.0245-.011*i)-x*.016,.0,.0,M_["ink"]) if 0 else bar(p+d*.0193-u*(.027-.011*i)+x*(.004*(i%2)),p+d*.0193-u*(.0255-.011*i)+x*(.004*(i%2)),.03-.008*(i%2),.0006,M_["ink"],.0002,side=x) for i in range(4)]; [bar(p+d*.0185+u*.03+x*k,p+d*.0185+u*.036+x*k,.008,.004,M_["dk"] if k else M_["red"],.001,side=x) for k in (-.014,0,.014)]
def mag(f,mat,strapm,met,top=.27,off=.012):
    """Mag boots: a lugged plate sole under a strapped work boot."""
    old=set(bpy.data.objects); boots(f,mat,M_["rub"],top=top,off=off); bs=[o for o in bpy.data.objects if o not in old and o.name.startswith("boot")]; on=On(*bs)
    for s,q in Q:
        an=f.j("foot_"+s); kn=f.j("calf_"+s); p=kn.lerp(an,(kn.z-.225)/(kn.z-an.z)); around(on,p,UP,[(-.014,.002),(.014,.002)],strapm,.0035,maxr=.17,ease=7); around(on,Vector((an.x,an.y,.165)),UP,[(-.012,.002),(.012,.002)],strapm,.0035,maxr=.17,ease=7); strap(on,[an+Vector((x,-.4,.13)) for x in (-.055,-.02,.02,.055)],.024,strapm,.0035,.002,ray=(0,1,0)); buckle(on,(p.x+q*.02,-1,p.z),(0,1,0),met,.026,.02)
        b=[o for o in bs if (sum((v.co.x for v in o.data.vertices))>0)==(q>0)][0]; V=[v.co for v in b.data.vertices if v.co.z<.06]; c=sum(V,Vector())/len(V); y0,y1=min(v.y for v in V),max(v.y for v in V); 
        for yy in (y0+.075,y1-.05): box((c.x,yy,.0195),(.112,.07,.026),M_["blu"],.004); [box((c.x+k*.057,yy,.022),(.008,.03,.016),met,.002) for k in (-1,1)]
def softcollar(f,on,mat,h=.04): return collar(f,on,mat,h=h,flare=.008,gap=.009)
def scarf(f,mat,z=0,fat=1.):
    n0=f.neckplane()[0]; o=around(On(f.body),n0+Vector((0,.0,-.028+z)),(0,-.32,1),[(-.03,.022*fat),(-.018,.046*fat),(.0,.052*fat),(.014,.042*fat),(.022,.03*fat),(.03,.038*fat),(.044,.034*fat),(.052,.018*fat),(.049,.006*fat),(.03,.003),(.01,.002)],mat,.004,ease=14,name="scarf",n=110)
    for v in o.data.vertices: a=math.atan2(v.co.x,-v.co.y); v.co.z+=.007*math.sin(a*2+.6)+.003*math.sin(a*5); r=1+.03*math.sin(a*9+v.co.z*90); v.co.x*=r; v.co.y*=r
def label(on,x,z,w=.075,h=.018,back=False,mat=None): tag(on,x,z,mat or M_["white"],w,h,back)
def cover(f,m,**k):
    g=work(f,m,slack=k.pop("slack",.15),fat=k.pop("fat",.003),**k); return g
def crew3():
    """Aboard: a faded ship's coverall with a patched knee, a recovery harness, mag boots."""
    global M_; f=Fig(dict(gender=1,age=.6,muscle=.55,weight=.48,race=dict(caucasian=.75,asian=.25)),"middleage_caucasian_male","short02","eyebrow001",turn=-8,down=31); M_=M=M3(); m=cloth("faded","59605f",.09,.7,.9,dirt=.55); sm_=cloth("fseam","444a4a",.05,.7,.9,dirt=.4); g=cover(f,m); z=g["z"]; on=On(g); zz,n0,S,y=trunk(f); seams(f,on,sm_,z); softcollar(f,on,m)
    zipper(on,f,z+.03,n0.z-.045,M["blu"],sm_); pd=cloth("canvas","3b3d39",.07,.8,.9,dirt=.5)
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); quilt(on,hp.lerp(kn,.84),kn.lerp(an,.2),(0,-1,0),62,pd,6); quilt(on,sh.lerp(el,.86),el.lerp(wr,.22),(q*.5,.85,0),60,pd,4,maxr=.12); u=(el-sh).normalized(); around(on,sh.lerp(el,.52),u,[(-.02,.0015),(.02,.0015)],M["orgc"],.002,maxr=.12,ease=3)
        flap(on,hp.lerp(kn,.52)+Vector((q*.4,-.02,0)),(-q,0,0),.125,.16,m,sm_); w=f.wrists(.032)["lr".index(s)]; around(on,w[0],w[1],[(-.018,.002),(.016,.003)],sm_,.003,maxr=.09,ease=6); patch(on,(q*.06,-.5,S.z-.17),(0,1,0),.085,.09,m,.003,bulge=.006) if s=="r" else None
    harness(f,on,z,M["web"],M["alu"]); label(on,-.06,S.z-.075,.07,.016); patch(on,limbs(f,"l")[0].lerp(limbs(f,"l")[1],.3)+Vector((.4,-.02,0)),(-1,0,0),.05,.06,M["orgc"],.002,r=.02,lift=.003); pouch(on,z-.02,-.17,M["web"],.07,.12,.04); pouch(on,z-.02,.17,M["web"],.05,.09,.03); p,nn=on.ray((.135,-1,z+.07),(-.25,1,0)); port(p+Vector((0,-.004,0)),(.25,-1,0),M["alu"],M["dk"]); wrist(f,on,"l",1,M["gun"],M["web"]); mag(f,M["blk"],M["web"],M["alu"]); return f
def suit3():
    """The pressure suit: layered fabric on a load harness, quilted at the joints, plumbing you can trace, a working helmet."""
    global M_; f=Fig(dict(gender=1,age=.55,muscle=.6,weight=.5,race=dict(caucasian=.4,african=.6)),"middleage_african_male","short04","eyebrow004",hands=False,down=28,roll=34); cast2.M_=M_=M=M3(); z=f.j("pelvis").z+.1; W=cloth("beta","a9a496",.09,.8,.9,dirt=.6); G=cloth("ggrey","4d504e",.06,.8,.85,dirt=.5); sm_=cloth("sseam","807c70",.05,.7,.9,dirt=.5)
    def off(c,n): t=max(0,min(1,(.36-c.z)/.12)); return (.024+.008*max(0,1-abs(c.z-1.2)/.25))*(1-t)+.012*t
    g=garment(f.cut,"coverall",[(HANDS,.5),(FEET,.5),(["head"],.4)],off,smooth=20,res=.0105,planes2=[(f.neckplane()[0],(0,-.25,1),.12),*[(c,n,.07) for c,n,_ in f.wrists(.03,True)],*f.ankles(.2,.1)]); drape(g,f.cut,pins(g,.03),waist=(z,.07,.3),grow=.09,stiff=18,bend=1.6,pres=.35); [cinch(g,p,UP,.055,.07,.19,.022) for p,_,_ in f.ankles(.212)]
    for s,q in Q: sh,el,wr,*_=limbs(f,s); cinch(g,wr-(wr-el).normalized()*.035,wr-el,.046,.05,.1,.02)
    cutout(g,lambda c:c.z<.245); finish(g,W,.004); on=On(g); zz,n0,S,y=trunk(f); seams(f,on,sm_,z,False)
    for b_ in (0,1): quilt(on,(0,y,S.z-.075),(0,y,S.z+.05),(0,1 if b_ else -1,0),62,W,4,.006,lift=.004,nu=60,corner=.03); quilt(on,(0,y,z+.035),(0,y,z+.16),(0,1 if b_ else -1,0),80,G,4,.006,lift=.004,nu=70)
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); u=(el-sh).normalized(); v=(wr-el).normalized(); quilt(on,sh.lerp(el,.74),el+v*.004,(q*.3,.95,0),88,G,4,.006,maxr=.13,lift=.003); quilt(on,el,el.lerp(wr,.34),(q*.3,.95,0),88,G,4,.006,maxr=.13,lift=.003); [quilt(on,a,b,(0,-1,0),92,G,5,.007,maxr=.19,lift=.003) for a,b in ((hp.lerp(kn,.8),kn),(kn,kn.lerp(an,.26)))]
        # a leather wear patch on each knee, bearing rings at shoulder and wrist
        patch(on,kn+Vector((0,-.4,-.005)),(0,1,0),.115,.13,M["rub"],.005,r=.03,follow=.95,lift=.016,bulge=.004); around(on,sh+u*.06,(u+Vector((q*.35,0,0))).normalized(),[(-.014,.002),(-.011,.006),(.011,.006),(.014,.002)],G,.003,maxr=.2,ease=14); around(on,sh.lerp(el,.52),u,[(-.022,.002),(.022,.002)],M["orgc"],.0025,maxr=.15,ease=4)
        w=wr-v*.03; lathe([(-.024,.04),(-.024,.05),(-.01,.053),(-.008,.057),(.004,.057),(.006,.052),(.018,.052),(.018,.04)],w,v,M["alu"]); glove(f.body,f.rig,s,M["rub"],.0065,3,.045); k_=wr+v*.055; around(On(*[o for o in bpy.data.objects if o.name.startswith("glove")]),wr+v*.03,v,[(-.008,.002),(.008,.002)],M["web"],.003,maxr=.07,ease=6)
        flap(on,hp.lerp(kn,.48)+Vector((q*.4,-.02,0)),(-q,0,0),.14,.17,W,G,.02); p,nn=on.ray(hp.lerp(kn,.3)+Vector((q*.03,-.5,0)),(0,1,0))
        for t in (.3,.72): around(on,hp.lerp(kn,t),kn-hp,[(-.013,.002),(.013,.002)],M["web"],.003,maxr=.19,ease=5)
    harness(f,on.also(*[o for o in bpy.data.objects if o.name.startswith("quilt")]),z,M["web"],M["alu"],x=.115,w=.046)
    # the chest unit: a cast case of valves and gauges, nothing on it that has no use
    p,_=on.ray((0,-1,S.z-.21),(0,1,0)); c=Vector((0,p.y-.03,S.z-.205)); box(c,(.27,.056,.1),M["gun"],.016); box(c+Vector((0,-.005,-.062)),(.2,.05,.036),M["dk"],.008); f0=c.y-.028
    box((-.045,f0-.002,c.z+.006),(.12,.007,.058),M["dk"],.004); box((-.045,f0-.006,c.z+.006),(.108,.002,.046),M["glassy"],.0006); [box((-.07+.004*(i%2)+.0*i,f0-.0073,c.z+.021-.0095*i),(.044-.012*(i%2),.0006,.0022),M["ink"],.0002) for i in range(4)]; [box((-.018+.007*i,f0-.0073,c.z-.008+(.004+.003*(i%3))/2),(.0035,.0006,.004+.003*(i%3)),M["ink"],.0002) for i in range(4)]
    lathe([(0,.021),(.004,.022),(.014,.02),(.016,.016),(.016,0)],(.062,f0,c.z+.006),(0,-1,0),M["blu"],10); box((.062,f0-.017,c.z+.014),(.004,.002,.014),M["white"],.0004); box((.107,f0-.004,c.z+.006),(.018,.012,.05),M["org"],.003); box((.0,f0-.001,c.z-.036),(.06,.002,.01),M["white"],.0005); box((.03,f0-.002,c.z+.03),(.005,.004,.005),M["led"],.001)
    b=on.ray((0,1,S.z-.12),(0,-1,0))[0].y+.012
    for s,q in Q:
        a=Vector((q*.085,c.y-.0,c.z-.09)); port(a,(0,0,-1),M["alu"],M["dk"],.014); hose([a+Vector((0,0,-.02)),a+Vector((q*.02,-.015,-.075)),(q*.17,-.13,z+.03),(q*.215,-.0,z+.05),(q*.17,b+.02,z+.13)],.0115,M["rub"],M["alu"]); 
    hose([(.1,c.y,c.z+.066),(.12,c.y-.012,c.z+.11),(.135,-.09,S.z+.045),(.115,.02,S.z+.105),(.1,b+.05,S.z+.07)],.009,M["rub"],M["alu"])
    # the pack: a frame, two bottles in clamps, a scrubber, a radiator
    B=b+.02; box((0,B+.012,S.z-.13),(.32,.03,.46),M["gun"],.008); box((0,B+.085,S.z-.03),(.2,.12,.22),W,.02); box((0,B+.085,S.z-.03),(.206,.045,.226),M["web"],.006); box((0,B+.08,S.z-.26),(.2,.11,.2),M["cer"],.012); [box((0,B+.138,S.z-.335+.02*i),(.16,.012,.006),M["blu"],.001) for i in range(8)]; box((.0,B+.147,S.z-.03),(.1,.003,.05),M["white"],.001); box((0,B+.149,S.z-.012),(.1,.002,.008),M["orgc"],.0004)
    for s,q in Q:
        lathe([(0,0),(.004,.035),(.02,.05),(.34,.05),(.36,.04),(.37,.018),(.392,.018),(.394,0)],(q*.15,B+.075,S.z-.35),UP,M["org"] if q>0 else M["cer"],48); [lathe([(-.01,.0505),(-.01,.054),(.01,.054),(.01,.0505)],(q*.15,B+.075,h),UP,M["blu"],48) for h in (S.z-.28,S.z-.08)]; box((q*.15,B+.075,S.z+.045),(.034,.04,.022),M["alu"],.004); lathe([(0,.013),(.012,.013),(.014,.01),(.014,0)],(q*.17,B+.075,S.z+.045),(q,0,0),M["red"],20); hose([(q*.15,B+.045,S.z+.05),(q*.12,B+.05,S.z+.105),(q*.07,B+.03,S.z+.1),(q*.05,B+.05,S.z+.07)],.007,M["rub"],M["alu"])
    tube([(-.06,B+.02,S.z+.1),(-.05,B+.035,S.z+.135),(.05,B+.035,S.z+.135),(.06,B+.02,S.z+.1)],.007,M["alu"])
    ring=n0-Vector((0,-.004,.004)); rx=Vector((0,-.2,1)).normalized(); lathe([(-.04,.108),(-.04,.128),(-.028,.13),(-.024,.122),(-.004,.122),(-.002,.128),(.01,.128),(.012,.118),(.024,.118),(.024,.1)],ring,rx,M["alu"],96); [lathe([(0,.006),(.01,.006),(.01,0)],ring+Vector((math.sin(a)*.125,-math.cos(a)*.125,-.014-.2*.0)),(math.sin(a),-math.cos(a),0),M["dk"],12) for a in [i/10*math.tau for i in range(10)]]
    vis=plain("visor3","2a1c08",.05); vis["cbi"]="glass:2a1c08:.42:0"; n=vis.node_tree.nodes; l=vis.node_tree.links; tr=n.new("ShaderNodeBsdfTransparent"); tr.inputs[0].default_value=(.75,.68,.54,1); gl=n.new("ShaderNodeBsdfGlossy"); gl.inputs["Color"].default_value=(1,.88,.68,1); gl.inputs["Roughness"].default_value=.045; mx=n.new("ShaderNodeMixShader"); lw=n.new("ShaderNodeLayerWeight"); lw.inputs[0].default_value=.2; l.new(lw.outputs["Fresnel"],mx.inputs[0]); l.new(tr.outputs[0],mx.inputs[1]); l.new(gl.outputs[0],mx.inputs[2]); l.new(mx.outputs[0],n["Material Output"].inputs[0])
    helmwork(f,M,vis); mag(f,G,M["web"],M["alu"],top=.29,off=.022); return f
def helmwork(f,M,vis):
    """A dome with one deep visor in a bolted frame, a sunshade above it, lamps in brackets and the comms box by the ear."""
    X=(.128,.152,.16); up=.004; e,fw,rt=headframe(f); W=M["cer"]; D=M["dk"]; op=lambda th,ph:(abs(th)/1.12)**3.4+(abs(ph-.02)/.5)**3.4
    P=skullcap(f,1.0,lambda th,ph:op(th,ph)>1,W,.006,D,"dome",X,up); skullcap(f,1.018,lambda th,ph:1<=op(th,ph)<1.75,M["gun"],.008,D,"frame",X,up); skullcap(f,.985,lambda th,ph:op(th,ph)<1.25,vis,.002,None,"visor",X,up); skullcap(f,1.045,lambda th,ph:abs(th)<1.15 and .6<ph<.92,W,.004,D,"shade",X,up); skullcap(f,1.012,lambda th,ph:abs(math.sin(th))*math.cos(ph)<.11 and ph>.95,M["orgc"],.002,None,"stripe",X,up)
    for i in range(16):
        a=i/16*math.tau; ca,sa=math.cos(a),math.sin(a); r=1.085/((abs(ca)/1.12)**3.4+(abs(sa)/.5)**3.4)**(1/3.4); p=P(r*ca,.02+r*sa); c=e-fw*.082+Vector((0,0,up)); lathe([(0,.0042),(.0025,.0042),(.0032,.003),(.0032,0)],c+(p-c)*1.07,p-c,M["alu"],12,"bolt")
    for q in (-1,1):
        p=P(q*1.36,.52); box(p+rt*q*.012,(.022,.05,.04),D,.004); d=p+rt*q*.02+fw*.012; lathe([(-.045,.012),(-.04,.018),(.018,.02),(.02,.0215),(.026,.0215),(.026,.018),(.014,.016)],d,fw,M["gun"],32,"lamp"); lathe([(.015,.0162),(.016,0)],d,fw,M["lampg"],32); p=P(q*1.72,-.12); lathe([(-.006,.034),(.006,.034),(.009,.03),(.009,.016),(.015,.014),(.015,0)],p,rt*q,M["gun"],40,"hinge")
    p=P(-1.95,.18); box(p-rt*.012,(.024,.06,.045),M["gun"],.004); tube([p-rt*.016+Vector((0,0,.02)),p-rt*.018+Vector((0,.006,.13))],.0022,D)
    hose([P(2.5,-.62)*1,P(2.5,-.62)-fw*.03+Vector((0,0,-.05)),(.075,.16,f.neckplane()[0].z-.07)],.009,M["rub"],M["alu"])
def docker3():
    """Dock hand: a canvas worksuit in a hydraulic lifting frame, bare metal where the paint has gone; a scuffed hard hat with a lamp and ear defenders."""
    global M_; f=Fig(dict(gender=0,age=.55,muscle=.65,weight=.52,race=dict(african=.8,caucasian=.2)),"young_african_female","short04","eyebrow002",turn=10,down=32,targets=(("eyebrows-angle-up",.6),),hands=False,height=.6) if 0 else Fig(dict(gender=0,age=.55,muscle=.65,weight=.52,height=.6,race=dict(african=.8,caucasian=.2)),"young_african_female","short04","eyebrow002",turn=10,down=32,targets=(("eyebrows-angle-up",.6),),hands=False); cast2.M_=M_=M=M3(); m=cloth("duck","5a4c37",.1,.8,.95,dirt=.6); sm_=cloth("dseam","42382a",.05,.7,.9,dirt=.5); g=cover(f,m,fat=.004); z=g["z"]; on=On(g); zz,n0,S,y=trunk(f); seams(f,on,sm_,z); softcollar(f,on,m,.035); scarf(f,cloth("rag","4e5350",.06,.8,.95,dirt=.6),-.01,.8); Y=cloth("worny","94742c",.55,.45,.6,"paint",.75)
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); quilt(on,hp.lerp(kn,.8),kn.lerp(an,.22),(0,-1,0),64,M["web"],6); glove(f.body,f.rig,s,M["lea"],.006,3,.055); u=(el-sh).normalized(); around(on,sh.lerp(el,.55),u,[(-.016,.0015),(.016,.0015)],plain("retro"+s,"a7aaa4",.35,.4),.002,maxr=.13,ease=4); around(on,kn.lerp(an,.42),an-kn,[(-.016,.0015),(.016,.0015)],plain("retrol"+s,"a7aaa4",.35,.4),.002,maxr=.13,ease=4); flap(on,(q*.075,-.5,S.z-.17),(0,1,0),.1,.1,m,sm_,.012)
    harness(f,on,z,M["web"],M["blu"],x=.125); frame3(f,on,M["gun"],Y,M); wrist(f,on,"r",-1,M["gun"],M["web"]); label(on,.0,S.z-.09,.05,.014); mag(f,M["lea"],M["web"],M["blu"])
    P=skullcap(f,1.06,lambda th,ph:ph>.16-.3*sm((abs(th)-1.2)/.6),Y,.005,M["dk"],"hat",up=.017); skullcap(f,1.1,lambda th,ph:abs(math.sin(th))*math.cos(ph)<.17 and ph>.42,Y,.005,None,"ridge",up=.017); e,fw,rt=headframe(f)
    skullcap(f,1.17,lambda th,ph:abs(th)<.95 and .16<ph<.28,Y,.004,M["dk"],"peak",up=.017); p=P(0,.5); box(p+fw*.008,(.05,.02,.036),M["dk"],.004); lathe([(0,.016),(.016,.018),(.018,.016),(.008,.014)],p+fw*.014,fw,M["gun"],32); lathe([(.009,.0145),(.01,0)],p+fw*.014,fw,M["lampg"],32)
    for q in (-1,1): p=e-fw*.095+rt*q*.087-Vector((0,0,.006)); box(p,(.03,.062,.078),M["dk"],.013); box(p+rt*q*.017,(.012,.048,.06),Y,.008); bar(p+Vector((0,0,.03)),P(q*1.62,.02),.01,.005,M["blu"],.002,side=fw)
    return f
def frame3(f,on,mat,paint,M):
    """The lifting frame: box-section legs with rams beside them, geared hips and knees, a spine with the pump and its battery, and hooks on short arms over the shoulders."""
    zz,n0,S,y=trunk(f); z=zz; around(on,(0,.0,z-.075),UP,[(-.03,.004),(-.026,.016),(.026,.016),(.03,.004)],M["web"],.004,ease=20)
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); X=Vector((q,0,0)); out=lambda c,d:on.ray(c,X)[0]+X*d; Y=Vector((0,1,0)); a=out(Vector((hp.x,hp.y+.02,hp.z-.02)),.03); k=out(kn+Vector((0,.01,0)),.026); b=Vector((an.x+q*.078,an.y+.01,.085))
        for p,r in ((a,.05),(k,.043),(b,.032)): lathe([(-.018,r),(-.016,r),(.012,r),(.016,r*.9),(.016,r*.55),(.024,r*.5),(.024,0)],p,X,M["blu"],40,"joint"); [lathe([(.016,.0045),(.0195,.0045),(.0195,0)],p+Vector((0,math.cos(t)*r*.72,math.sin(t)*r*.72)),X,M["alu"],8,"bolt") for t in [i/6*math.tau for i in range(6)]]
        for p0,p1,w in ((a,k,.05),(k,b,.044)):
            u=(p1-p0).normalized(); L=(p1-p0).length; bar(p0+u*.04,p1-u*.034,.022,w,paint,.004,side=X); bar(p0+u*(L*.3)+X*.0125,p0+u*(L*.62)+X*.0125,.003,w*.5,M["dk"],.001,side=X); r0=p0+u*.03+Y*(w*.5+.022); r1=p1-u*.02+Y*(w*.5+.016); m_=r0.lerp(r1,.55); tube([r0,m_],.0125,mat,res=20); tube([m_,r1],.0065,M["alu"],res=16); lathe([(-.008,.013),(-.008,.0155),(.008,.0155),(.008,.013)],m_,u,M["blu"],24); hose([r0+Y*.012,r0+Y*.04+u*.05,r0+Y*.03+u*.12],.004,M["rub"],M["blu"])
        for A,B,t in ((hp,kn,.52),(kn,an,.36)): c=A.lerp(B,t); around(on,c,B-A,[(-.024,.002),(.024,.002)],M["web"],.004,maxr=.18,ease=7); o=on.ray(c,X)[0]; box(o+X*.014,(.022,.05,.05),mat,.005); buckle(on,c+Vector((0,-.5,0)),(0,1,0),M["alu"],.034,.03)
        box((an.x+q*.012,an.y-.02,.016),(.15,.1,.018),mat,.004); bar(b,Vector((b.x,b.y,.022)),.02,.05,mat,.004,side=X); h=on.ray((q*.6,.03,z-.075),-X)[0]; bar(h+X*.012+Y*.01,a+Vector((0,0,.035)),.024,.05,paint,.005,side=X)
        r=on.ray((q*.1,1,S.z-.04),(0,-1,0))[0]; t=on.ray((q*.1,.02,2),(0,0,-1))[0]; A=[r+Vector((0,.05,-.02)),t+Vector((0,.085,.05)),t+Vector((0,-.05,.055)),t+Vector((0,-.13,.0))]; [bar(p,p2,.034,.026,paint,.005,side=(1,0,0)) for p,p2 in zip(A,A[1:])]; [lathe([(-.02,.017),(.02,.017),(.02,0)],p-Vector((0,0,0)),(1,0,0),M["blu"],24) for p in A[1:3]]; e_=A[-1]; tube([e_,e_+Vector((0,-.005,-.07))],.005,M["blu"]); tube([e_+Vector((0,-.005+.022*math.sin(a_),-.09-.022*math.cos(a_)+.0)) for a_ in [-2.9+i*.45 for i in range(10)]],.0055,M["alu"])
    b=on.ray((0,1,z+.15),(0,-1,0))[0].y+.012; [box((0,b+.022,z+.0+i*.062),(.07,.036,.05),mat if i%2 else M["blu"],.006) for i in range(6)]; box((0,b+.09,S.z-.13),(.25,.11,.2),paint,.012); box((0,b+.15,S.z-.12),(.16,.014,.11),mat,.004); [box((0,b+.158,S.z-.155+.018*i),(.13,.004,.006),M["dk"],.001) for i in range(5)]; box((.085,b+.148,S.z-.055),(.04,.003,.016),M["white"],.0005); box((-.09,b+.148,S.z-.055),(.007,.004,.007),M["led"],.001); lathe([(0,0),(.004,.034),(.2,.034),(.21,.02),(.212,0)],(-.1,b+.075,S.z-.24),(1,0,0),M["blu"],40)
    [hose([(q*.1,b+.08,S.z-.22),(q*.17,b+.06,z+.08),(q*.2,b-.02,z-.03),(q*.2,.05,z-.1)],.008,M["rub"],M["blu"]) for q in (-1,1)]
def medic3():
    """Medic: a washed-out smock over a work base layer, sleeves pushed up under gauntlet gloves, a loupe set, a trauma bag."""
    global M_; f=Fig(dict(height=.62,gender=0,age=.6,muscle=.45,weight=.48,race=dict(asian=.9,caucasian=.1)),"middleage_asian_female","ponytail01","eyebrow001",turn=-6,down=30,targets=(("eyebrows-angle-up",.8),),hands=False); M_=M=M3(); b_=cloth("baseg","3f4a49",.07,.8,.9,dirt=.45); g=cover(f,b_,slack=.12); z=g["z"]; zz,n0,S,y=trunk(f); sm_=cloth("mseam","8a8d86",.05,.7,.9,dirt=.4); W=cloth("smock","a3a69f",.08,.7,.92,dirt=.5); on=On(g); seams(f,on,cloth("bseam","2f3837",.05,.7,.9),z,False)
    for s,q in Q: sh,el,wr,hp,kn,an=limbs(f,s); quilt(on,hp.lerp(kn,.84),kn.lerp(an,.2),(0,-1,0),60,M["web"],6)
    v=garment(f.cut,"coat",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.75),(["lowerarm_l","lowerarm_r"],.6)],lambda c,n:.02,smooth=10,res=.0105,planes2=[(n0+Vector((0,-.01,-.012)),(0,-.4,1),.1)],skirt=[(z+.05,.135,.105,.0),(z-.02,.175,.14,.0),(z-.12,.205,.165,.0),(z-.27,.215,.175,.0)]); drape(v,f.cut,pins(v,.02),waist=(z+.03,.07,.24),grow=.1,stiff=11,bend=.35,gap=.012,frames=36); tuck(g,v); cutout(g,lambda c:z+.06<c.z<S.z-.08 and abs(c.x)<.15); finish(v,W,.0035); on=On(v); on2=On(v,g)
    softcollar(f,on2,W,.04); seam(on,[(.045,-.5,n0.z-.05),(.05,-.5,S.z-.1),(.05,-.5,z),(.05,-.6,z-.24)],sm_,(0,1,0),.02); [lathe([(0,.006),(.003,.006),(.004,.004),(.004,0)],on.ray((.05,-1,h),(0,1,0))[0]+Vector((0,-.003,0)),(0,-1,0),M["blu"],16) for h in (S.z-.03,S.z-.11,S.z-.19,z+.07)]
    red=M["white"]; grn=cloth("aid","2f6a48",.05,.5,.85,dirt=.35); patch(on,(-.085,-.5,S.z-.1),(0,1,0),.062,.062,grn,.002,r=.004,lift=.002); [patch(on,(-.085,-.5,S.z-.1),(0,1,0),a,b,red,.001,r=.001,lift=.0045) for a,b in ((.044,.014),(.014,.044))]; sh,el,wr,*_=limbs(f,"l"); arm=sh.lerp(el,.45); around(on,arm,el-sh,[(-.03,.002),(.03,.002)],grn,.002,maxr=.13,ease=4); [patch(on,arm+Vector((.4,-.1,0)),(-1,.25,0),a,b,red,.001,r=.001,lift=.006) for a,b in ((.036,.012),(.012,.036))]
    around(on,(0,0,z+.0),UP,[(-.02,.002),(.02,.002)],M["web"],.004,ease=8); buckle(on,(0,-1,z),(0,1,0),M["alu"],.046,.036); flap(on,(.12,-.5,z-.13),(0,1,0),.12,.12,W,None,.012); flap(on,(-.12,-.5,z-.13),(0,1,0),.12,.12,W,None,.012); pouch(on,z-.02,-.17,cloth("bagr","2f5a40",.06,.7,.85,dirt=.5),.09,.13,.05)
    strap(on,[(.13,.02,S.z+.1),(.09,-.12,S.z-.03),(-.0,-.2,S.z-.17),(-.12,-.18,z+.06),(-.19,-.03,z-.06)],.04,M["olive"],.003,.003); strap(on,[(.13,.02,S.z+.1),(.08,.14,S.z-.03),(-.02,.2,S.z-.18),(-.13,.15,z+.04),(-.19,-.03,z-.06)],.04,M["olive"],.003,.003); p=on.ray((-1,.0,z-.12),(1,0,0))[0]; Bg=cloth("bag","4a4a3a",.07,.8,.9,dirt=.5); box(p+Vector((-.055,.02,-.03)),(.1,.25,.19),Bg,.025); box(p+Vector((-.062,.02,.035)),(.1,.258,.07),Bg,.02); box(p+Vector((-.108,.02,-.04)),(.004,.06,.06),grn,.001); [box(p+Vector((-.111,.02,-.04)),(.002,a,b),red,.0005) for a,b in ((.044,.014),(.014,.044))]
    for s,q in Q: glove(f.body,f.rig,s,plain("nitr"+s,"3c5560",.38),.0022,1,.1)
    wrist(f,On(g,*[o for o in bpy.data.objects if o.name.startswith("glove")]),"l",1,M["cer"],M["web"]); e,fw,rt=headframe(f); H=skullcap(f,1.0,lambda th,ph:0.62<ph<.74,M["web"],.003,None,"headband",(.086,.108,.115),.02); p=H(0,.68)
    box(p+fw*.004,(.05,.012,.03),M["gun"],.004); [ (tube([p+rt*q*.018+fw*.008,p+rt*q*.03+fw*.03+Vector((0,0,.006))],.003,M["blu"]),lathe([(0,.012),(.022,.014),(.026,.014),(.026,.011),(.02,.01),(.02,0)],p+rt*q*.03+fw*.026+Vector((0,0,.012)),(fw+Vector((0,0,.55))).normalized(),M["gun"],28,"loupe")) for q in (-1,1)]; mag(f,M["gun"],M["web"],M["alu"]); return f
def broker3():
    """The broker: the long coat that was liked, in heavy cloth that has seen weather, over a buttoned waistcoat, with a slate on a lanyard."""
    global M_; C.GREY=True; f=Fig(dict(gender=1,age=.82,muscle=.45,weight=.62,race=dict(african=.35,caucasian=.65)),"old_caucasian_male","short04","eyebrow004",turn=7,down=31); M_=M=M3(); g=cover(f,cloth("trouser","25262a",.07,.6,.85,dirt=.3),slack=.1); z=g["z"]; coat=cloth("coat","2f2428",.08,.7,.9,dirt=.45); zz,n0,S,y=trunk(f); lin=cloth("lining","6a3a28",.06,.5,.75,dirt=.35); sm_=cloth("cseam","231b1f",.05,.6,.9)
    v=garment(f.cut,"coat",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.75)],lambda c,n:.028,smooth=12,res=.0108,planes2=[(n0+Vector((0,-.01,.0)),(0,-.4,1),.115),*f.wrists(.006,True)],skirt=[(z+.05,.14,.11,-.01),(z-.02,.185,.15,-.01),(z-.2,.225,.19,-.01),(z-.58,.26,.23,-.01)]); drape(v,f.cut,pins(v,.02),waist=(z+.04,.05,.24),grow=.075,stiff=13,bend=.8,gap=.012,frames=38); under(g,z+.04,f); finish(v,coat,.005); on=On(v); collar(f,on,coat,h=.058,flare=.014,gap=.013); collar(f,on,lin,h=.05,flare=.005,gap=.004)
    seam(on,[(-.05,-.5,n0.z-.045),(-.055,-.5,1.2),(-.05,-.5,z),(-.05,-.6,z-.25),(-.05,-.6,z-.54)],sm_,(0,1,0),.03); [lathe([(0,.012),(.003,.013),(.005,.012),(.004,.008),(.004,0)],on.ray((-.03,-1,h),(0,1,0))[0]+Vector((0,-.003,0)),(0,-1,0),M["blu"],28) for h in (S.z-.02,S.z-.1,S.z-.18,S.z-.26,z-.02)]
    for s,q in Q: sh,el,wr,*_=limbs(f,s); u=(el-sh).normalized(); around(on,sh+u*.045,(u+Vector((q*.55,0,0))).normalized(),[(-.005,.0012),(.005,.0012)],sm_,.0016,maxr=.2,ease=3); w=f.wrists(.03)["lr".index(s)]; around(on,w[0],w[1],[(-.045,.003),(.022,.005)],coat,.003,maxr=.1,ease=8); flap(on,(q*.13,-.5,z-.13),(0,1,0),.14,.13,coat,None,.008); quilt(on,sh.lerp(el,.86),el.lerp(wr,.22),(q*.5,.85,0),55,cloth("elb","1f181b",.06,.7,.9),4,maxr=.12)
    ln=[(-.075,-.5,n0.z-.03),(-.05,-.5,S.z-.08),(-.0,-.5,S.z-.2)]; [strap(on,[(q*a+(.03),b,c) for a,b,c in ((.075,-.5,n0.z-.03),(.05,-.5,S.z-.08),(.006,-.5,S.z-.2))],.009,M["olive"],.0018,.003,ray=(0,1,0)) for q in (-1,1)]; p,_=on.ray((.03,-1,S.z-.25),(0,1,0)); box(p+Vector((0,-.012,0)),(.075,.012,.11),M["gun"],.005); box(p+Vector((0,-.019,.008)),(.064,.002,.08),M["glassy"],.0006); [box(p+Vector((-.004*(i%2),-.0203,.036-.013*i)),(.046-.012*(i%2),.0006,.003),M["ink"],.0002) for i in range(5)]
    e,fw,rt=headframe(f); earpiece(f,M["dk"],M["dk"]); boots(f,M["blk"],M["rub"],top=.27,off=.009,trim=M["dk"]); return f
def guard3():
    """Station security: a plate carrier with worn covers over a canvas uniform, a helmet with its shield down, a half mask on the chest."""
    global M_; f=Fig(dict(gender=1,age=.6,muscle=.72,weight=.52,race=dict(african=1)),"middleage_african_male",None,"eyebrow007",turn=-9,down=30,hands=False); M_=M=M3(); m=cloth("uni","333a40",.09,.8,.92,dirt=.5); sm_=cloth("useam","262b30",.05,.7,.9); g=cover(f,m,slack=.14); z=g["z"]; on=On(g); zz,n0,S,y=trunk(f); seams(f,on,sm_,z); softcollar(f,on,m,.045); cv=cloth("cordura","23272a",.05,.9,.9,dirt=.5); hd=cloth("hard","2f353a",.7,.4,.55,"paint",.65)
    for back in (False,True): chest(f,on,cv,back,rim=cv,lift=.006,thick=.024,bot=.1,top=.085,half=((0,56),(.5,58),(1,34)),corner=.03,bevel=.007)
    oo=On(*[o for o in bpy.data.objects if o.name.startswith("shell")]); [gp(on,(0,y,z+b),(0,y,z+b+.05),(q,0,0),46,cv,lift=.004,thick=.012,corner=.008,bevel=.003) for b in (.1,.165) for q in (-1,1)]
    for q in (-1,1): strap(on,[(q*.095,-.2,S.z-.07),(q*.1,-.11,S.z+.03),(q*.1,0,S.z+.085),(q*.095,.12,S.z+.04),(q*.09,.2,S.z-.03)],.055,cv,.012,.004,smooth=30); buckle(oo,(q*.085,-1,S.z-.085),(0,1,0),M["blu"],.04,.03)
    for i in range(4): strap(oo,[(x,-.6,S.z-.13-.032*i) for x in (-.12,-.06,0,.06,.12)],.017,M["web"],.002,.001,ray=(0,1,0))
    for x in (-.09,-.03,.03): p,_=oo.ray((x,-1,z+.15),(0,1,0)); box(p+Vector((0,-.019,0)),(.052,.034,.1),cv,.009); box(p+Vector((0,-.021,.034)),(.055,.037,.04),cv,.008); box(p+Vector((0,-.041,.02)),(.014,.002,.03),M["web"],.0006)
    p,_=oo.ray((.095,-1,S.z-.16),(0,1,0)); box(p+Vector((0,-.018,0)),(.05,.032,.095),M["dk"],.005); tube([p+Vector((.014,-.018,.045)),p+Vector((.016,-.016,.16))],.0032,M["dk"]); hose([p+Vector((-.01,-.018,.05)),(.09,-.17,S.z-.01),(.1,-.06,S.z+.075),(.08,.05,n0.z+.0)],.0035,M["rub"],M["dk"]); label(oo,-.06,S.z-.09,.085,.024); p,_=oo.ray((-.06,-1,S.z-.09),(0,1,0)); [box(p+Vector((-.027+.0115*i,-.0052,0)),(.006,.001,.012),M["dk"],.0003) for i in range(6)]
    for s,q in Q:
        sh,el,wr,hp,kn,an=limbs(f,s); pad(f,on,kn,an,-.15,.14,(0,-1,0),56,hd,rim=M["dk"],lift=.007,thick=.008,step=.004,corner=.03); [around(on,c,an-kn,[(-.011,.002),(.011,.002)],M["web"],.0025,maxr=.15,ease=6) for c in (kn.lerp(hp,.09),kn.lerp(an,.09))]; pad(f,on,el,wr,.16,.72,(q*.55,.8,0),52,hd,rim=M["dk"],lift=.005,step=.003,maxr=.1); [around(on,el.lerp(wr,t),wr-el,[(-.008,.0015),(.008,.0015)],M["web"],.0025,maxr=.1,ease=5) for t in (.3,.6)]; glove(f.body,f.rig,s,M["blk"],.0045,2,.055); flap(on,hp.lerp(kn,.5)+Vector((q*.4,-.02,0)),(-q,0,0),.13,.16,m,sm_) if s=="l" else None; patch(on,sh.lerp(el,.42)+Vector((q*.4,-.02,0)),(-q,0,0),.06,.07,M["white"] if 0 else cloth("blu"+s,"2c4a66",.05,.6,.9),.002,r=.006,lift=.003)
    around(on,(0,0,z),UP,[(-.025,.004),(.025,.004)],M["web"],.005,ease=8); buckle(on,(0,-1,z),(0,1,0),M["blu"],.055,.045); pouch(on,z-.02,.17,cv,.08,.12,.045); hp,kn=limbs(f,"r")[3:5]; h=hp.lerp(kn,.3); p=on.ray(h,(-1,0,0))[0]; box(p+Vector((-.02,-.01,0)),(.036,.075,.19),M["dk"],.009); box(p+Vector((-.026,.012,.12)),(.026,.045,.08),M["dk"],.007,(-14,0,0)); [around(on,h+Vector((0,0,k)),UP,[(-.012,.002),(.012,.002)],M["web"],.003,maxr=.18,ease=6) for k in (-.05,.05)]
    lo=lambda th:.33-.95*sm((abs(th)-.95)/.45); P=skullcap(f,1.05,lambda th,ph:ph>lo(th) and ph>-.62,hd,.007,M["dk"],"hat",up=.022); skullcap(f,1.1,lambda th,ph:abs(math.sin(th))*math.cos(ph)<.16 and ph>.6,hd,.006,M["dk"],"rail",up=.022); skullcap(f,1.13,lambda th,ph:abs(th)<1.2 and .33<ph<.5,M["dk"],.006,None,"hinge",up=.022); sg=tint("shield3","8a93a0",.2); skullcap(f,1.17,lambda th,ph:abs(th)<1.15 and -.85<ph<.36,sg,.003,None,"shield",up=.022)
    for q in (-1,1): e,fw,rt=headframe(f); lathe([(-.008,.024),(.006,.024),(.008,.02),(.008,0)],P(q*1.3,.36)+rt*q*.008,rt*q,M["blu"],28); box(P(q*1.7,-.25)+rt*q*.006,(.02,.05,.06),M["dk"],.008)
    p=P(-1.25,.72); box(p-rt*.008,(.022,.055,.03),M["dk"],.004); lathe([(0,.011),(.004,.011),(.005,0)],p-rt*.008+fw*.027,fw,M["lampg"],20); mag(f,M["blk"],M["web"],M["blu"]); return f
def sling(f,names,a,b,w,mat,lift=.003,thick=.0035):
    """A strap across the body under tension: the convex outline of the trunk where a slanting plane through a (on the shoulder) and b (at the hip) cuts it. Taut, so it bridges hollows, and cannot pass through anything."""
    import mathutils; a,b=Vector(a),Vector(b); e1=(a-b).normalized(); e2=Vector((0,1,0)); nn=e1.cross(e2).normalized(); dg=bpy.context.evaluated_depsgraph_get(); z=f.j("pelvis").z+.1; L=[limbs(f,s) for s in "lr"]; out=abs(L[0][0].x)-.028; P=[]
    for o in bpy.data.objects:
        if o.type!="MESH" or o.name.split(".")[0] not in names: continue
        me=o.evaluated_get(dg).to_mesh(); V=[o.matrix_world@v.co for v in me.vertices]
        for e in me.edges:
            p,q=V[e.vertices[0]],V[e.vertices[1]]; hp,hq=(p-b).dot(nn),(q-b).dot(nn)
            for r in (p,q,*( [p.lerp(q,hp/(hp-hq))] if hp*hq<0 else [])):
                if abs((r-b).dot(nn))>w*.55 or abs(r.x)>out and r.z>z+.04 or min(min(sd(r,sh,el),sd(r,el,wr)) for sh,el,wr,*_ in L)<(.04 if r.z>L[0][0].z-.03 else .078): continue
                P.append(Vector(((r-b).dot(e1),(r-b).dot(e2))))
    P=[P[k] for k in mathutils.geometry.convex_hull_2d(P)]; n=260; T=[0]
    for k in range(len(P)): T.append(T[-1]+(P[(k+1)%len(P)]-P[k]).length)
    def at(t):
        t%=T[-1]
        for k in range(len(P)):
            if t<=T[k+1]: return P[k].lerp(P[(k+1)%len(P)],(t-T[k])/max(1e-9,T[k+1]-T[k]))
    H=[at(i/n*T[-1]) for i in range(n)]; c=sum(H,Vector((0,0)))/n
    for _ in range(5): H=[(H[i-1]+2*H[i]+H[(i+1)%n])/4 for i in range(n)]
    N=[]
    for i in range(n): t=(H[(i+1)%n]-H[i-1]).normalized(); m=Vector((t.y,-t.x)); N.append(m if m.dot(H[i]-c)>0 else -m)
    bm=bmesh.new(); R=[[bm.verts.new(b+e1*(H[i].x+N[i].x*(lift+.0025))+e2*(H[i].y+N[i].y*(lift+.0025))+nn*k*w) for k in (-.5,0,.5)] for i in range(n)]
    for i in range(n): [bm.faces.new((R[i][k],R[(i+1)%n][k],R[(i+1)%n][k+1],R[i][k+1])) for k in (0,1)]
    bm.normal_update()
    if sum(x.normal.dot(e1*N[k//2].x+e2*N[k//2].y) for k,x in enumerate(bm.faces))<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    return new("strap",bm,mat,thick,.001)
def civ3(sex,age,skn,hair,brow,race,top,cols,kit=(),muscle=.5,weight=.5,height=.5,turn=0,targets=()):
    """Somebody in a city: the same parts, mixed. cols: outer, trousers, second, webbing."""
    global M_; f=Fig(dict(gender=sex,age=age,muscle=muscle,weight=weight,height=height,race=race),skn,hair,brow,turn=turn,down=31,targets=targets,hands="gloves" not in kit); M_=M=M3(); c1,c2,c3,wb=[cloth("v"+str(i),c_,.08,.7,.92,dirt=.5) for i,c_ in enumerate(cols)]; dk=lambda c_:"".join("%02x"%int(int(c_[i:i+2],16)*.72) for i in (0,2,4)); s1,s2=cloth("vs1",dk(cols[0]),.05,.7,.92,dirt=.4),cloth("vs2",dk(cols[1]),.05,.7,.92,dirt=.4)
    g=cover(f,c1 if top=="coverall" else c2,slack=.13,fat=.002); z=g["z"]; zz,n0,S,y=trunk(f); og=On(g); seams(f,og,s1 if top=="coverall" else s2,z,top=="coverall")
    if top in("jacket","cloak","vest"): v=garment(f.cut,"jacket",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.6)],lambda c,n:.024,smooth=12,res=.0098,planes2=[((n0+Vector((0,-.01,-.012))),(0,-.4,1),.1),((0,0,z-.06),(0,-.1,-1),.27),*f.wrists(.02,True)]); drape(v,f.cut,pins(v,.02),grow=.1,stiff=12,bend=.6,gap=.011,frames=30)
    elif top!="coverall": n=dict(coat=.52,smock=.3,robe=.76)[top]; v=garment(f.cut,"coat",[(HANDS,.5),(FEET,.5),(["head"],.4),(["thigh_l","thigh_r"],.75)],lambda c,n:.024,smooth=12,res=.0108,planes2=[(n0+Vector((0,-.01,-.01)),(0,-.4,1),.11),*f.wrists(.02,True)],skirt=[(z+.05,.14+weight*.02,.11+weight*.03,0),(z-.02,.185,.15,0),(z-.2,.215,.18,0),(z-n,.22+n*.07,.19+n*.07,0)]); drape(v,f.cut,pins(v,.02),waist=(z+.03,.05,.24),grow=.08,stiff=12,bend=.6,gap=.012,frames=34)
    else: v=g
    if v!=g: under(g,z+.05,f); tuck(g,v,.07,.01); tuck(g,v,.07,.01); finish(v,c1,.004)
    on=On(v); G_=On(v,g)
    if v!=g:
        for s,q in Q: sh,el,wr,*_=limbs(f,s); u=(el-sh).normalized(); around(on,sh+u*.045,(u+Vector((q*.55,0,0))).normalized(),[(-.005,.0012),(.005,.0012)],s1,.0016,maxr=.2,ease=3); w=f.wrists(.036)["lr".index(s)]; around(on,w[0],w[1],[(-.02,.002),(.016,.003)],s1,.003,maxr=.1,ease=7); [seam(on,[(q*.02,h*.5,n0.z-.07),(q*.09,h*.5,S.z-.045),(q*.17,h*.5,S.z-.06)],s1,(0,-h,0)) for h in (-1,1)]
        softcollar(f,on,c1,.048)
    else: softcollar(f,on,c1)
    if top=="jacket":
        # the padding is a body warmer: it ends under the arms and narrows between them, so no channel runs out over a sleeve
        top_=S.z-.115; n_=5; y=(on.ray((0,-1,z+.12),(0,1,0))[0].y+on.ray((0,1,z+.12),(0,-1,0))[0].y)/2; w_=(74,74,72,64,54)
        for b in range(n_): h=z-.03+b*(top_-z+.03)/n_; [quilt(on,(0,y,h),(0,y,h+(top_-z+.03)/n_),(0,k,0),w_[b],c3,1,.011,lift=.002,nu=60,corner=.006) for k in (-1,1)]
        strap(On(v,*[o for o in bpy.data.objects if o.name.startswith("quilt")]),[(0,-.6,n0.z-.05),(0,-.6,S.z-.1),(0,-.6,z-.03)],.022,s1,.004,.003,ray=(0,1,0)); around(on,(0,0,z-.05),UP,[(-.018,.002),(.018,.003)],s1,.004,ease=10)
    if top in("coat","smock"): x_=-.03; seam(on,[(x_,-.5,n0.z-.05),(x_,-.5,S.z-.1),(x_,-.5,z),(x_,-.6,z-dict(coat=.5,smock=.27)[top])],s1,(0,1,0),.026); [flap(on,(q*.125,-.5,z-.11),(0,1,0),.12,.12,c1,s1,.01) for q in (-1,1)]; "belt" in kit and (around(on,(0,0,z+.02),UP,[(-.022,.002),(.022,.002)],wb,.004,ease=8),buckle(on,(0,-1,z+.02),(0,1,0),M["blu"],.05,.038))
    if top=="robe": around(on,(0,0,z+.02),UP,[(-.03,.003),(-.01,.008),(.012,.006),(.03,.003)],c3,.004,ease=14); seam(on,[(-.052,-.5,n0.z-.008),(-.045,-.5,n0.z-.05),(.0,-.5,S.z-.14),(.08,-.5,z+.06)],c3,(0,1,0),.045)
    if top=="vest": 
        for b_ in (False,True): chest(f,on,c3,b_,rim=s1,lift=.006,thick=.014,bot=.0,top=.09,half=((0,76),(.5,70),(1,34)),corner=.02,bevel=.005)
        oo=On(*[o for o in bpy.data.objects if o.name.startswith("shell")]); [flap(oo,(q*.085,-.6,z+.07),(0,1,0),.1,.1,c3,wb,.014) for q in (-1,1)]; [flap(oo,(q*.08,-.6,S.z-.13),(0,1,0),.075,.075,c3,wb,.01) for q in (-1,1)]; strap(oo,[(0,-.6,S.z-.1),(0,-.6,z+.1),(0,-.6,z+.02)],.016,s1,.002,.001,ray=(0,1,0)); [strap(on,[(q*.095,-.2,S.z-.07),(q*.1,-.11,S.z+.03),(q*.1,0,S.z+.085),(q*.095,.12,S.z+.04),(q*.09,.2,S.z-.03)],.05,c3,.01,.004,smooth=30) for q in (-1,1)]
    top=="coverall" and zipper(on,f,z+.03,n0.z-.045,M["blu"],s1)
    if top=="cloak": cl=cloak([v,g,f.body],f,z-.1,c3,z0=n0.z-.012,slant=.13,fold=.011,folds=11); around(On(cl),(0,y,z-.02),UP,[(-.0,-.2),(.001,-.2)],c3) if 0 else None; scarf(f,c3,.0,1.25)
    "scarf" in kit and scarf(f,c3,.004,1.); "harness" in kit and harness(f,on,z,wb,M["blu"],legs=False)
    OA=On(*[o for o in bpy.data.objects if o.type=="MESH" and o.name.split(".")[0] in("coverall","jacket","coat","cloak","shell","quilt")])
    if "bag" in kit:
        A=[(.12,.02,S.z+.1),(.08,-.12,S.z-.03),(-.0,-.2,S.z-.17),(-.12,-.18,z+.06),(-.19,-.03,z-.04)]; sling(f,('coverall','jacket','coat','cloak','shell','quilt'),(.105,y,S.z+.06),(-.185,y,z-.05),.038,wb); p=OA.ray((-1,.0,z-.1),(1,0,0))[0]; bm_=cloth("vb",cols[3],.07,.8,.92,dirt=.6); box(p+Vector((-.05,.02,-.05)),(.09,.26,.2),bm_,.028); box(p+Vector((-.058,.02,.02)),(.09,.268,.08),bm_,.022); [box(p+Vector((-.104,.02+k,-.02)),(.004,.022,.1),s1,.001) for k in (-.07,.07)]
    if "pack" in kit:
        b=OA.ray((0,1,S.z-.12),(0,-1,0))[0].y; bm_=cloth("vb2",cols[3],.07,.8,.92,dirt=.6); box((0,b+.075,S.z-.15),(.28,.15,.38),bm_,.045,seg=5); box((0,b+.16,S.z-.2),(.2,.05,.2),bm_,.022); lathe([(0,0),(.003,.05),(.32,.05),(.323,0)],(-.16,b+.08,S.z+.09),(1,0,0),c3,28,"roll"); [box((q*.09,b+.09,S.z+.02),(.022,.19,.2),s1,.004) for q in (-1,1)]; [lathe([(0,.034),(.19,.034),(.2,.02),(.22,.02),(.22,0)],(q*.17,b+.07,S.z-.3),UP,M["cer"],24) for q in (1,)]
        [strap(OA,[(q*.115,-.3,z+.14),(q*.115,-.3,S.z-.08),(q*.115,-.12,S.z+.03),(q*.115,.02,S.z+.075),(q*.11,.14,S.z+.0)],.042,wb,.005,.003,smooth=14) for q in (-1,1)]
    for s,q in Q: 
        sh,el,wr,hp,kn,an=limbs(f,s); "gloves" in kit and glove(f.body,f.rig,s,M["lea"],.0045,3,.055); "knees" in kit and quilt(og,hp.lerp(kn,.84),kn.lerp(an,.2),(0,-1,0),62,M["web"],6)
    "wrist" in kit and wrist(f,on,"l",1,M["gun"],M["web"]); "mask" in kit and respirator(f,M["rub"],M["dk"],None); "ear" in kit and earpiece(f,M["dk"],M["dk"])
    if "beanie" in kit: skullcap(f,1.0,lambda th,ph:ph>.3-.5*sm((abs(th)-.9)/.8),c3,.004,None,"beanie",up=.022); skullcap(f,1.04,lambda th,ph:.3-.5*sm((abs(th)-.9)/.8)<ph<.62-.5*sm((abs(th)-.9)/.8),c3,.004,None,"cuff",up=.022)
    if "goggles" in kit:
        P=skullcap(f,1.06,lambda th,ph:.56<ph<.7,wb,.003,None,"gband",up=.022); e,fw,rt=headframe(f); [lathe([(-.012,.026),(.008,.027),(.011,.025),(.011,.021),(.006,.02),(.005,0)],P(q*.27,.6)*1.0+fw*.01,(fw+rt*q*.25+Vector((0,0,.4))).normalized(),M["dk"],32,"goggle") for q in (-1,1)]; [lathe([(.0065,.0205),(.007,0)],P(q*.27,.6)+fw*.01,(fw+rt*q*.25+Vector((0,0,.4))).normalized(),tint("gl"+str(q),"6a4a1c",.8),28) for q in (-1,1)]
    if "hood" in kit: skullcap(f,1.0,lambda th,ph:ph>(.74 if abs(th)<.6 else .74-2.0*sm((abs(th)-.6)/.45)) and ph>-1.05,c1,.006,s1,"hood",(.108,.135,.132),.016); scarf(f,c1,-.004,1.2)
    boots(f,M["lea"] if "tan" in kit else M["blk"],M["rub"],top=.27,off=.01,trim=None); bn=On(*[o for o in bpy.data.objects if o.name.startswith("boot")]); [around(bn,Vector((limbs(f,s)[5].x,limbs(f,s)[5].y,.17)),UP,[(-.01,.002),(.01,.002)],M["web"],.003,maxr=.17,ease=7) for s in "lr"]; return f
CIV3=dict(
 p1=lambda:civ3(0,.45,"young_asian_female","bob02","eyebrow003",A_,"jacket",("4a3a34","2e3033","7a3b2a","2c2c2a"),("scarf" if 0 else "wrist","bag"),height=.66),
 p2=lambda:civ3(1,.7,"middleage_african_male",None,"eyebrow007",F_,"robe",("6a5a40","2a2623","3d3428","3a2b1d"),("scarf",),weight=.6,height=.49),
 p3=lambda:civ3(1,.4,"young_asian_male","short01","eyebrow005",A_,"cloak",("3a3f38","33342f","50573f","2a2b26"),("mask","gloves","knees")),
 p4=lambda:civ3(0,.75,"old_caucasian_female","ponytail01","eyebrow009",C_,"coat",("3a4856","26282b","6e665a","2a2723"),("scarf","bag"),weight=.6,height=.6),
 p5=lambda:civ3(0,.5,"young_african_female","afro01","eyebrow002",F_,"smock",("7c7566","2b2c33","553a52","33302a"),("belt","ear","scarf"),height=.6),
 p6=lambda:civ3(1,.5,"young_caucasian_male2","short01","eyebrow006",C_,"vest",("46494a","35352f","6b5a35","242523"),("knees","gloves","goggles","tan"),muscle=.7),
 p7=lambda:civ3(1,.75,"old_asian_male",None,"eyebrow010",A_,"coat",("4c4538","2a2b2b","6d3a2c","2e2a24"),("scarf",),weight=.6,height=.6),
 p8=lambda:civ3(0,.5,"young_caucasian_female","short02","eyebrow001",C_,"smock",("35383c","3a3640","2f5a56","232427"),("hood","mask","pack","knees"),height=.6),
 p9=lambda:civ3(1,.6,"middleage_caucasian_male","short04","eyebrow004",dict(caucasian=.7,african=.3),"coverall",("5b5648","2a2b2b","7a4a26","2b2b28"),("harness","goggles","wrist","gloves","tan"),muscle=.6,weight=.65),
 p10=lambda:civ3(0,.65,"middleage_african_female","short04","eyebrow008",F_,"cloak",("5a2f33","2a2427","6e5a3a","241a1d"),("ear","wrist"),weight=.6,height=.6))
CAST3={"suit3":suit3,"crew3":crew3,"docker3":docker3,"medic3":medic3,"broker3":broker3,"guard3":guard3,**CIV3}
if __name__=="__main__": run(CAST3,[a for a in sys.argv[sys.argv.index("--")+1:] if a!="quick"])
