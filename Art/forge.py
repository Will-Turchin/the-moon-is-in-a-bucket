"""Run through Blender in background mode. One unit = one meter, game Y up, creatures face +Z."""
import bpy,bmesh,struct,random,math
from pathlib import Path
from mathutils import Vector as V
from math import sin,cos,tau,pi
R=random.Random(9421)
U=R.uniform
pick=R.choice
root=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.render.fps=30
scene.unit_settings.system='METRIC'
wood=0x905435; oak=0xb77946; dark=0x503139; bark=0x633e36
brass=0xe2a951; iron=0x413344; rope=0xd9ab70; moss=0x7c8e42;leaf=0x9ab745
ink=0x24192c; moon=0x1ffdc87; amber=0x1ffb432; purple=0x1d978ff; ice=0x181ecff
slate=0x66586a;rag=0x9e4753;cream=0xffe0a1
def shade(c,k):
    return (c&0xff000000)+sum(min(255,round(((c>>s)&255)*k))<<s for s in (0,8,16))
def rgb(c):return tuple((c>>s)&255 for s in (16,8,0,24))
objects={}
pigment=bpy.data.materials.new("Carved ? vertex pigment")
pigment.use_nodes=True
nt=pigment.node_tree
paint=nt.nodes.new("ShaderNodeVertexColor")
paint.layer_name="Pigment"
nt.links.new(paint.outputs[0],nt.nodes.get("Principled BSDF").inputs['Base Color'])
verts=[];faces=[];colors=[]
def part(pts,polys,c,j=.065):
    base=len(verts)
    # Offset the depth of sawn ends and stone flats where neighboring pieces overlap.
    # Keep the offsets substantially smaller than the width of each piece.
    extent=max((V(q)-V(pts[0])).length for q in pts)
    variation=min(.009,extent*.004) if extent>1.5 else 0
    dx,dy,dz=[variation*sin(phase+base*18.113) for phase in (0,2.09,4.18)]
    verts.extend((x+dx,z+dz,y+dy) for x,y,z in pts)
    for f in polys:
        faces.append(tuple(base+i for i in f))
        colors.append(shade(c,U(1-j,1+j)))
def finish(name):
    m=bpy.data.meshes.new(name)
    m.from_pydata(verts,[],faces)
    assert not m.validate(),name
    a=m.color_attributes.new(name='Pigment',type='BYTE_COLOR',domain='CORNER')
    for p,c in zip(m.polygons,colors):
        r,g,b,tag=rgb(c)
        for i in p.loop_indices:a.data[i].color_srgb=(r/255,g/255,b/255,1)
    tags=m.attributes.new('Light',type='INT',domain='FACE')
    for i,c in enumerate(colors):tags.data[i].value=c>>24
    bm=bmesh.new();bm.from_mesh(m)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    # Orient each disconnected shell by its own signed volume.
    todo=set(bm.faces)
    while todo:
        group=[todo.pop()]
        for f in group:
            for e in f.edges:
                for other in e.link_faces:
                    if other in todo:
                        todo.remove(other);group.append(other)
        vol=sum(f.verts[0].co.dot(f.verts[i].co.cross(f.verts[i+1].co)) for f in group for i in range(1,len(f.verts)-1))
        if vol<0:bmesh.ops.reverse_faces(bm,faces=group)
    bm.to_mesh(m);bm.free();m.update()
    m.materials.append(pigment)
    # Simple face islands for editability. In-game wood grain is object-space.
    uv=m.uv_layers.new(name="Carving")
    side=math.ceil(math.sqrt(len(m.polygons)))
    for face in m.polygons:
        basis=face.normal.to_track_quat('Z','Y').inverted()
        plane=[(basis@m.vertices[i].co).xy for i in face.vertices]
        low=V((min(v.x for v in plane),min(v.y for v in plane)))
        span=max(max(v-low) for v in plane)
        for i,v in zip(face.loop_indices,plane):
            uv.data[i].uv=((v-low)*(.86/span)+V((face.index%side+.07,face.index//side+.07)))/side
    old=objects.pop(name,None)
    if old:
        was=old.data;bpy.data.objects.remove(old);bpy.data.meshes.remove(was);m.name=name
    o=bpy.data.objects.new(name,m)
    scene.collection.objects.link(o)
    k=sum(1 for _ in scene.collection.objects)-1
    o.location=((k%8)*11,(k//8)*12,0)
    objects[name]=o
    verts.clear();faces.clear();colors.clear()
def axis(d):
    d=V(d).normalized()
    x=d.cross(V((0,0,1)) if abs(d.z)<.93 else V((0,1,0))).normalized()
    return x,x.cross(d)
def loft(rows,c,j=.06):
    n=len(rows[0]);l=len(rows)
    polys=[tuple(range(n)),tuple(range((l-1)*n,l*n))]
    for i in range(l-1):
        for k in range(n):
            a=i*n+k;b=i*n+(k+1)%n
            polys.append((a,b,b+n,a+n))
    part(sum(rows,[]),polys,c,j)
def sweep(path,rs,c,n=8,noise=0,phase=0):
    rows=[];path=list(map(V,path))
    for i,(p,r) in enumerate(zip(path,rs)):
        d=(path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
        if i==0:x,z=axis(d)
        else:x=(x-d*x.dot(d)).normalized();z=x.cross(d)
        rows.append([p+(x*cos(a)+z*sin(a))*r*U(1-noise,1+noise) for a in [tau*k/n+phase for k in range(n)]])
    loft(rows,c)
def rod(a,b,r,c,t=None,n=8):sweep([a,b],[r,r if t is None else t],c,n)
def post(x,y,z,h,r,c,t=None,n=10):rod((x,y,z),(x,y+h,z),r,c,t,n)
def plank(a,b,w,d,c,bevel=.13,roll=0):
    a,b=V(a),V(b);x,z=axis(b-a)
    x,z=x*cos(roll)+z*sin(roll),z*cos(roll)-x*sin(roll)
    f=1-bevel
    poly=[(-f,-1),(f,-1),(1,-f),(1,f),(f,1),(-f,1),(-1,f),(-1,-f)]
    loft([[p+x*i*w*.5+z*k*d*.5 for i,k in poly] for p in (a,b)],c)
def board(x,y,z,w,h,d,c):plank((x,y-h*.5,z),(x,y+h*.5,z),w,d,c)
def rings(x,y,z,profile,c,n=10,depth=1,noise=0,wave=0):
    rows=[]
    for row in profile:
        h,r,*off=row
        rows.append([(x+(off[0] if off else 0)+r*cos(a)*U(1-noise,1+noise),y+h+wave*sin(3*a+.4),z+r*sin(a)*depth*U(1-noise,1+noise)) for a in [k*tau/n for k in range(n)]])
    loft(rows,c)
def bulb(p,r,c,n=9,rough=0):
    x,y,z=p
    w,h,d=r if type(r)==tuple else (r,r,r)
    rings(x,y,z,[(h*sin(a),w*cos(a)) for a in [-1.38,-.78,-.27,.29,.82,1.38]],c,n,d/w,rough)
def band(p,r,t,c,n=12,plane='xz'):
    x,y,z=p
    pts=[(x+r*cos(a),y+(r*sin(a) if plane=='xy' else 0),z+(r*sin(a) if plane=='xz' else 0)) for a in [i*tau/n for i in range(n+1)]]
    for a,b in zip(pts,pts[1:]):rod(a,b,t,c,n=5)
def star(x,y,z,r,c,num=5):
    pts=[(x+sin(i*pi/num)*r*(.43 if i%2 else 1),y+cos(i*pi/num)*r*(.43 if i%2 else 1),z) for i in range(2*num)]
    part(pts+[(x,y,z+r*.19),(x,y,z-.01)],[(i,(i+1)%len(pts),j) for i in range(len(pts)) for j in (len(pts),len(pts)+1)],c)
def leafblade(a,b,w,c):
    a,b=V(a),V(b);x,z=axis(b-a)
    m=a.lerp(b,.48)
    part([a,m-x*w,m+z*w*.42,m+x*w,b,m-z*w*.27],[(i,k,j) for i in (0,4) for k,j in [(1,2),(2,3),(3,5),(5,1)]],c)
def fungus(x,y,z,r,c):
    post(x,y,z,r*1.33,r*.28,ice if c==ice else cream,r*.17,7)
    rings(x,y+r,z,[(-.03*r,.75*r),(.15*r,r),(.58*r,.67*r),(.77*r,.25*r)],c,9,1,.06)
    if c!=ice:
        for i in range(5):bulb((x+.68*r*sin(1.26*i),y+r*.0+r*1.5,z+.68*r*cos(1.26*i)),(.15*r,.11*r,.15*r),cream,5)
def lamp(x,y,z,r=1):
    post(x,y-.21*r,z,.43*r,.175*r,moon,n=6)
    for i in range(6):
        a=tau*i/6
        post(x+.19*r*cos(a),y-.22*r,z+.19*r*sin(a),.46*r,.022*r,iron,n=5)
    for s in (-1,1):
        post(x,y+s*.22*r-.04*r,z,.08*r,.256*r,brass,n=6)
    post(x,y+.26*r,z,.17*r,.31*r,iron,.065*r,6)
    band((x,y+.51*r,z),.085*r,.02*r,brass,8,'xy')
def sprig(x,y,z,r):
    for i in range(8):
        a=2.4*i;h=U(.33,1)*r
        leafblade((x,y,z),(x+r*cos(a)*.67,y+h,z+r*sin(a)*.67),r*.155,pick([leaf,moss,0x4f813e,0xabb946]))
def stone(x,y,z,r,c=slate):
    rings(x,y,z,[(-r*.34,r*.84),(r*.17,r),(r*.69,.63*r,r*.11),(r*.86,r*.31)],c,7,U(.67,1.12),.25)
# Moon reliquary. Staves, forged hoops, rivets and a little sun seal.
rings(0,0,0,[(0,.83),(.12,.79),(.24,.69)],bark,14,1,.07)
for i in range(16):
    a=tau*i/16
    def stave(y,r,t):return (r*cos(a+t),y,r*sin(a+t))
    loft([[stave(y,r+d,t) for d,t in [(-.08,-.187),(0,-.187),(0,.187),(-.08,.187)]] for y,r in [(.17,.55),(.9+U(-.025,.025),.73)]],pick([wood,oak,0x9e6339]))
    for y,r in [(.29,.607),(.78,.734)]:bulb(stave(y,r+.015,0),.026,brass,5)
for r,y in [(.614,.29),(.74,.78)]:
    post(0,y-.054,0,.108,r,iron,r+.015,16)
    post(0,y+.042,0,.018,r+.02,brass,n=16)
for i in [-1,1]:
    bulb((0,.55,.665*i),(.21,.219,.046),dark)
    star(0,.56,.72*i,.173,brass,8)
finish('Pail')
bulb((0,0,0),.625,0x1fff1b7,20)
for i in range(17):
    p=V((U(-1,1),U(-1,1),U(-1,1))).normalized()*.55
    bulb(p,U(.062,.127),0x1ffce78,7)
finish('Luna')
for c,name in [(moon,'Glimmer'),(purple,'Spark'),(ice,'Wisp'),(amber,'Ember')]:
    rings(0,0,0,[(-1,.03),(0,.53),(1,.03)],c,5);finish(name)
    rod((0,0,0),(0,0,1),1,c,.46,5);finish(name+'Ray')
for i in range(4):
    fungus(U(-.34,.34),-i*.007,U(-.36,.36),U(.115,.32),ice)
sprig(0,0,0,.31)
finish('Waxcaps')
for i in range(3):fungus(U(-.3,.3),0,U(-.3,.3),U(.14,.34),0xcc4631)
finish('Toadstools')
for i in range(5):sprig(U(-.51,.51),-.055,U(-.51,.51),U(.12,.39))
finish('Sedge')
for i in range(7):stone(U(-.6,.6),-.04,U(-.6,.6),U(.07,.32),pick([slate,0x938478,0x675451]))
finish('Scree')
for i in range(6):stone(U(-1,1),-.15,U(-1,1),U(.45,1.4),pick([slate,0x535266,0x514655]))
for i in range(6):sprig(U(-1,1),.21,U(-1,1),U(.3,.8))
finish('Crag')
# Bent limbs and conifer silhouettes
for k in range(3):
    h=U(15,21)
    spine=[(0,-1,0),(0,1,0),(.27,3,0),(-.32,6,.5),(-.4,h*.7,0),(.72,h,0)]
    sweep(spine,[1.85,1.18,.91,.8,.51,.12],pick([bark,0x493038,0x523639]),10,.16)
    for i in range(7):
        d=V((cos(i*.9),0,sin(i*.9)))
        sweep([d*.51+V((0,2.6,0)),d*1.32+V((0,.51,0)),d*U(3,5)+V((0,-.35,0))],[.54,.61,.19],bark,7,.14)
    for i in range(36 if k<2 else 15):
        a=i*2.4+.42*k
        y=h*(.31+.68*i/(36 if k<2 else 15));p=V((.6*(y/h),y,0))
        d=V((cos(a),0,sin(a)));l=U(4,7.8)*(1.16-y/h)
        end=p+d*l+V((0,U(-1.6,.6),0))
        rod(p,end,.17,bark,.036,5)
        for j in range(6 if k<2 else 3):
            b=p.lerp(end,.32+j*.107)
            q=b+d*U(.5,1.38)+V((U(-.76,.76),-U(.49,1.83),U(-.8,.8)))
            leafblade(b,q,U(.49,.87),pick([0x253e45,0x344f49,0x294143,0x364b38]))
    finish('Fir'+str(k))
spine=[(-5,-.8,0),(-4,1,.1),(-3.4,3.9,.5),(-1.6,5,.21),(1.6,5.55,0),(3.3,4.2,.35),(4,2.4,0),(5,-.58,0)]
sweep(spine,[1.3,1.16,.9,.64,.78,.9,1.04,1.4],bark,10,.15)
sweep([(x,y+.57,z) for x,y,z in spine],[.52,.64,.51,.29,.4,.56,.71,.55],moss,8,.13)
for i in range(29):
    x=U(-3.18,3.18);y=6.16-.15*x*x
    sprig(x,y,.1,U(.21,.65))
    rod((x,y-.26,.085),(x+.05,y-U(.52,1.53),.71),.13,moss,.018,5)
sweep([(-3,4,0),(-2.7,6,0),(-3.5,7.3,0),(-4.5,7,0),(-4.5,6.2,0),(-4,6.5,0)],[.51,.37,.29,.23,.14,.03],bark,7)
finish('Briar')
sweep([(0,0,-.08),(.055,0,.5),(0,0,1.08)],[.63,.66,.64],bark,9,.084)
sweep([(0,.41,-.064),(.03,.41,.5),(0,.41,1.066)],[.27,.26,.27],moss,7)
finish('Root')

# Hall, lantern crooks and woven defences
for s in (-1,1):
    for j in range(18):
        x=(j-8.5)*.54
        board(x,2.02,4.75*s,.539,4.55,.32,shade(wood,U(.71,1)))
        board(s*4.74,2.02,x,.31,4.55,.539,shade(wood,U(.72,1)))
    for j in range(4):
        x=(j-1.5)*3.08
        post(x,0,4.98*s,4.65,.22,bark)
        post(s*4.98,0,x,4.65,.22,bark)
    for j in range(23):
        z=(j-11)*.5
        plank((-.068*s,7.2+.042*s,z),(s*5.74,3.81+U(-.14,.14),z),.372,.487,pick([0x435237,0x5d683e,0x546133]))
        rod((s*5.65,3.9,z),(s*5.71,U(2.97,3.81),z),.19,moss,.013,6)
    for j in range(5):
        plank((-4.9+j*.94,4.37+.56*j,s*4.73),(4.91-j*.94,4.37+.56*j,s*4.73),.58,.34,wood)
    for k in (-1,1):
        plank((0,7.3,k*5.57),(s*5.94,3.85,k*5.57),.39,.38,bark)
        for x in (s*3,):
            z=k*4.886
            rod((x,2.36,z),(x,2.36,z+.13*k),.91,iron,n=12)
            rod((x,2.36,z+.119*k),(x,2.36,z+.159*k),.76,amber,n=12)
            board(x,2.36,z+.2*k,.12,1.6,.1,bark);board(x,2.36,z+.2*k,1.65,.12,.1,bark)
    for z in (-2,2):
        board(5*s,2.2,z,.16,1.57,1.45,amber);board(5.1*s,2.2,z,.13,.13,1.56,bark);board(5.1*s,2.2,z,.13,1.67,.15,bark)
for j in range(9):
    x=(j-4)*.23;h=2.99-.65*x*x
    board(x,h/2,5,.218,h,.27,dark if j%2 else bark)
band((.47,1.43,5.19),.17,.043,brass,10,'xy')
for i in range(4):board(0,.41-i*.13,5.39+i*.43,2.68,.24,.48,wood)
post(-2,5,1,3.35,.51,slate,n=6);post(-2,8.22,1,.26,.67,dark,n=6)
lamp(1.55,2.68,5.5,1.39)
plank((1.55,3.54,4.68),(1.55,3.54,5.65),.18,.19,bark)
for s in [-1,1]:
    for j in range(9):
        z=(j-4)*1.14
        plank((s*4.4,3.45,z),(s*5.66,4,z),.154,.185,bark)
        sprig(5.36*s,4.18,z,.54)
    for y in [.19,3.58]:board(0,y,4.94*s,10.04,.21,.26,bark)
    plank((s*1.2,3.09,5.04),(s*1.2,.01,5.04),.23,.23,bark)
finish('Lodge')
plank((0,-.2,0),(-.08,3.48,0),.22,.24,wood)
plank((-.33,3.04,0),(1.15,3.38,0),.19,.22,oak)
plank((0,2.43,0),(.66,3.26,0),.12,.17,bark)
for y in (2.91,3,3.09):post(-.06,y,0,.078,.18,rope)
rod((.9,3.35,0),(.9,2.89,0),.026,iron)
lamp(.9,2.32,0,1.11)
finish('Crook')
for s in [-1,1]:
    x=1.6*s
    post(x,0,0,1.49,.115,wood,.09)
    for y in (.19,1.17,1.28):post(x,y,0,.085,.137,rope)
    rings(x,1.44,0,[(-.12,.07),(.07,.17),(.27,.023)],amber,6)
finish('Posts')
for i in range(9):
    x=(i-4)*.365
    rod((x,0,0),(x+U(-.12,.12),U(1.21,1.56),0),.09,pick([dark,bark,wood]),.074)
for j in range(7):
    y=.11+j*.154
    sweep([((i-5)*.326,y+U(-.056,.056),.132*(-1)**(i+j)) for i in range(11)],[.078]*11,pick([oak,wood,0xaa714d]),6)
for i in range(7):
    x=(i-3)*.117
    plank((x,1.28,-.22),(x,.32+abs(x)+U(-.05,.05),-.24),.116,.04,rag)
star(0,.909,-.28,.281,cream)
finish('Wattle')
# Winch, lift and siege engine
for x in (-.55,.55):
    plank((x,.01,-.51),(x,1.46,0),.24,.25,wood)
    plank((x,.01,.51),(x,1.46,0),.24,.25,bark)
    rod((x-.068,1.22,0),(x+.068,1.22,0),.3,iron,n=8)
finish('Frame')
for i in range(14):
    x=(i-6.5)*.061
    rod((x-.03,0,0),(x+.035,0,0),U(.332,.37),rope,n=13)
for s in (-1,1):
    rod((s*.413,0,0),(s*.51,0,0),.62,wood,n=10)
    for j in range(6):
        a=tau*j/6
        rod((s*.51,0,0),(s*.51,.51*cos(a),.51*sin(a)),.064,bark)
rod((-.76,0,0),(.8,0,0),.113,brass)
rod((.76,0,0),(.76,.48,0),.081,oak)
rod((.76,.48,0),(1.19,.48,0),.069,bark)
finish('Spool')
for i in range(12):
    z=(i-5.5)*.33
    board(0,-.113,z,3.96,.22,.322,pick([wood,bark,oak]))
    for x in [-1.72,1.72]:post(x,-.012,z,.021,.042,iron,n=6)
for x in (-1.8,1.8):
    for z in (-1.8,1.8):
        post(x,0,z,1.08,.114,bark)
        for y in (.76,.85,.94):post(x,y,z,.074,.15,rope)
    plank((x,.79,-1.8),(x,.79,-.48),.16,.16,oak)
    plank((x,.79,.56),(x,.79,1.8),.16,.16,oak)
plank((-1.8,.88,-1.8),(1.8,.88,-1.8),.155,.155,oak)
finish('Deck')
for x in (-1.94,1.94):
    post(x,-8,-1.93,12.48,.18,wood)
    plank((x,3.3,-1.9),(x*.61,4.21,-1.9),.17,.17,bark)
    plank((x,4.14,-2.19),(x,4.14,2.19),.27,.28,oak)
    lamp(x*.78,3.13,-1.89)
    rod((x*.78,3.65,-1.89),(x*.78,4.1,-1.89),.032,iron)
for z in (-1.87,1.87):board(0,4.24,z,4.49,.29,.33,wood)
for i in range(9):board(0,4.337,(i-4)*.48,4.58,.16,.46,bark)
finish('Derrick')
rod((0,0,0),(0,0,1),1,rope,n=6);finish('Cord')
rings(0,0,0,[(0,.84),(.19,.89),(.31,.73),(.87,.5),(1.06,.69),(1.14,.63)],wood,12)
for y,r in [(.21,.85),(.78,.59),(1.07,.72)]:post(0,y,0,.086,r,iron,n=12)
for i in range(8):
    x=cos(i*pi/4);z=sin(i*pi/4)
    rod((.88*x,0,.88*z),(.51*x,.91,.51*z),.096,bark)
star(0,.53,-.686,.28,brass,7)
finish('Base')
for s in (-1,1):
    sweep([(0,0,0),(.51*s,.06,.04),(.89*s,.21,.14),(1.16*s,.59,.31),(1.18*s,.78,.32)],[.23,.22,.19,.15,.125],wood,8,.04)
    for j in range(3):post(s*1.16,.53+.07*j,.31,.061,.185,rope)
    star(s*.66,.133,-.13,.143,brass)
    rod((0,-.17,0),(s*1.22,-.17,0),.091,bark)
    rod((s*.84,-.17,0),(s*1.08,-.17,0),.108,brass)
board(0,-.031,-.049,.36,.51,.57,iron)
bulb((0,0,-.366),(.117,.149,.065),purple,7)
finish('Bow')
# Underground vault and ore
for j in range(3):
    for i in range(4):
        x=(i-1.5)*1.05
        rings(x,1.32*j+.067*i,-.45,[(-.31,.74),(.32,.92),(1.09,.81),(1.61,.65)],pick([0x59465c,0x645568,0x504152]),7,.77,.19)
for i in range(11):stone(U(-2,2),0,.22,U(.18,.51))
finish('Face')
for j in range(3):
    for i in range(3):
        stone((i-1)*1.34,3.89+.067*i+.028*j,(j-1)*1.34,1.31,bark)
        rod(((i-1)*1.34,3.84,(j-1)*1.34),((i-1)*1.34,3.31+U(-.33,.38),(j-1)*1.34),.29,slate,.04,6)
finish('Vault')
for c,name in [(purple,'Amethyst'),(ice,'Azurite')]:
    for j in range(8):
        x=U(-.47,.47);y=U(-.23,.24)
        q=V((x,y,-.17));d=V((x,U(.26,.76),U(.42,.77)))
        sweep([q,q+d*.77,q+d],[.135,.143,.01],pick([c,shade(c,.72),shade(c,.88)]),5)
    finish(name)
board(0,3.33,0,4.35,.32,.36,wood)
for i in [-1,1]:
    plank((1.89*i,-.2,0),(1.73*i,3.63,0),.31,.31,wood)
    plank((1.78*i,2.3,0),(.85*i,3.41,0),.16,.24,oak)
    for y in [2.86,2.97,3.08]:post(i*1.75,y,0,.087,.227,rope)
lamp(-1.27,2.39,.24,.94);rod((-1.27,2.87,.24),(-1.27,3.34,.24),.024,iron)
finish('Pitprop')
rings(0,0,0,[(-.66,.041),(-.52,.28),(-.12,.57),(.21,.59),(.47,.43),(.55,.15)],0xcd63bd,13,1,.065)
for i in range(6):
    a=i*2.4
    sweep([(0,.49,0),(.14*cos(a),.88,.14*sin(a)),(.43*cos(a),1.11,.43*sin(a)),(.59*cos(a),.93,.59*sin(a))],[.08,.105,.16,.023],moss,6)
finish('Turnip')

forest_start=R.getstate()
# Articulated characters. Pivot at hip, shoulder or neck.
def smile(k,z,y=0):
    # Honey-coloured muzzle, shiny dark eyes and petal cheeks.
    bulb((0,y,z-.09*k),(.39*k,.289*k,.15*k),0xffdfaa,14)
    for side in (-1,1):
        x=.159*side*k
        bulb((x,y+.038*k,z+.043*k),(.071*k,.098*k,.045*k),ink)
        bulb((x-.018*k,y+.079*k,z+.083*k),.023*k,moon,6)
        bulb((side*.266*k,y-.064*k,z+.011*k),(.068*k,.039*k,.024*k),0xff7e79)
    sweep([(x*k,y+h*k,z+.062*k) for x,h in [(-.067,-.058),(0,-.098),(.067,-.058)]],[.016*k]*3,ink,6)
def daisy(x,y,z,k):
    for j in range(5):
        a=tau*j/5
        bulb((x+.09*k*sin(a),y+.09*k*cos(a),z),.071*k,0xfff6dc,6)
    bulb((x,y,z+.044*k),.066*k,amber,7)
rings(0,0,0,[(-.41,.11),(-.31,.32),(-.09,.449),(.24,.434),(.36,.31)],0xe5b375,11)
smile(1,.446,-.021)
finish('Nut')
rings(0,0,0,[(-.38,.21),(-.21,.35),(.2,.409),(.31,.29)],cream,11)
smile(.94,.4,-.03)
finish('Spore')
rings(0,0,0,[(-.061,.52),(.081,.559),(.31,.32),(.36,.08)],0x93452c,13,1,.055)
for i in range(14):
    x=sin(i*tau/14);z=cos(i*tau/14)
    rod((x*.51,.019,z*.51),(x*.265,.315,z*.265),.07,wood,.044,6)
rod((0,.3,0),(-.094,.61,0),.063,bark)
leafblade((-.05,.42,0),(.37,.66,0),.127,leaf)
daisy(-.27,.205,.413,.86)
finish('Cupule')
rings(0,0,0,[(-.07,.53),(.02,.695),(.28,.52),(.47,.22)],0xff5e67,12,1,.046)
for j in range(9):
    a=j*2.4;r=.53 if j%2 else .33
    bulb((r*sin(a),.29 if j%2 else .426,r*cos(a)),(.092,.054,.096),cream,6)
finish('Cap')
rings(0,0,0,[(-1,.89),(-.48,.71),(.85,.78),(1.22,.94)],wood,12,1,.105)
for j in range(13):
    a=j*tau/13;x=sin(a);z=cos(a)
    h=U(1.16,1.71)
    sweep([(x*.94,-1.04,z*.94),(x*.72,-.21,z*.72),(x*.857,.93,z*.857),(x*1.04,h,z*1.04)],[.17,.14,.18,.08],pick([wood,bark,oak]),6)
    sprig(x*.79,h-.21,z*.79,.38)
post(0,1.13,0,.17,.87,moss)
smile(2.42,1.04,.12)
for x,y in [(-.52,1.41),(.35,1.31),(.72,1.56)]:daisy(x,y,.87,1.26)
fungus(-.91,.32,.04,.293,rag);fungus(-.99,.06,.26,.17,rag)
finish('Stump')
# Bellflower mantle, curled cap and a budding wand.
rings(0,0,0,[(-.49,.63),(-.36,.55),(-.16,.36)],0x409e87,14,1,0,.042)
rings(0,0,0,[(.17,.7),(.26,.74),(.35,.47),(.66,.35,-.08),(.88,.19,-.22),(1,.039,-.49)],0x31726b,14,1,0,.045)
rings(0,0,0,[(.32,.51),(.46,.45,-.03)],0xf6b04a,14)
daisy(-.26,.42,.45,1.23)
rod((.55,-.48,.25),(.75,.57,.27),.043,oak)
bulb((.75,.62,.27),.143,amber)
leafblade((.74,.48,.27),(1.05,.71,.27),.107,leaf)
finish('Bloom')
# A bluebird with a peach bib, forked tail and hinged flight feathers.
bulb((0,0,-.08),(.405,.39,.55),0x499cde,12)
bulb((0,.16,.19),(.43,.41,.39),0x61cffa,12)
bulb((0,-.128,.283),(.36,.30,.24),0xffad61,12)
smile(1,.566,.144)
rod((0,.13,.578),(0,.068,.815),.11,0xffa42d,.013,6)
for side in (-1,1):
    rod((.08*side,-.04,-.41),(.26*side,.06,-1.04),.142,0x386abe,.058)
    sweep([(.042*side,.49,.16),(.082*side,.63,.01),(.117*side,.64,-.142)],[.073,.068,.009],0x77e6ff)
finish('Finch')
for side in (-1,1):
    bulb((side*.247,0,-.09),(.38,.105,.307),0x73dfff)
    for j in range(5):
        sweep([(.22*side,0,.09-j*.082),(.58*side,.04,.085-j*.126),((.99-j*.086)*side,.14,-.108-j*.164)],[.119,.103,.022],0x377bbd if j%2 else 0x65cafa)
    finish('WingL' if side<0 else 'WingR')

# Resume the original random stream for shared feet, witches and tools.
# The former forest models consumed 10,015 32-bit draws after Turnip.
R.setstate(forest_start)
for _ in range(10015):R.getrandbits(32)
for i in [-1,1]:
    s='R' if i==1 else 'L'
    for big in (0,1):
        r=.19 if big else .068
        sweep([(0,0,0),(.201*i,-.29,.09),(.37*i,-.48,.27)],[r,r*.77,r*.66],bark,7)
        for j in (-1,0,1):
            sweep([(.344*i,-.44,.25),((.43+j*.12)*i,-.56,.31),((.39+j*.124)*i,-.69,.38)],[r*.64,r*.49,.012],wood,6)
        finish(('Claw' if big else 'Twig')+s)
        sweep([(0,0,0),(.116*i,-.24,.078),(.163*i,-.47,-.034)],[r*1.24,r,r*.79],bark,7)
        bulb((.168*i,-.49,.055),(.26 if big else .112,.097,.269 if big else .168),dark,7)
        finish(('Boot' if big else 'Foot')+s)
skin=0x776589
for i,c in enumerate([0x287a85,0x7e883f]):
    rings(0,0,0,[(-.47,.42),(-.23,.315),(.03,.226),(.36,.357),(.414,.24)],c,11,.82,.054,.044)
    post(0,-.021,0,.084,.28,bark);board(0,.021,.28,.117,.087,.066,brass)
    rings(0,0,0,[(.156,.449),(.36,.33),(.444,.25)],shade(c,.68),13,.88,.077,.046)
    for j in range(12):
        a=tau*j/12
        rod((.33*sin(a),-.29,.27*cos(a)),(.43*sin(a),U(-.61,-.45),.35*cos(a)),.091,shade(c,.85),.021,5)
    board(.14,-.282,-.298,.171,.183,.043,bark)
    finish('Coat'+str(i))
    bulb((0,0,0),(.399,.35,.344),skin,12)
    for j in [-1,1]:
        rod((.272*j,0,0),(.784*j,.211,-.046),.162,skin,.007,6)
        rod((.369*j,.022,.106),(.699*j,.172,.002),.074,0x543953,.008,5)
        bulb((.15*j,.033,.304),(.113,.137,.063),ink)
        bulb((.15*j,.037,.331),(.091,.116,.061),amber)
        bulb((.154*j,.042,.39),(.017,.082,.009),ink,6)
        rod((0,-.151,.311),(.133*j,-.112,.321),.012,ink)
    for j in range(16):
        a=.89+j*.3
        rod((.314*sin(a),.224,.288*cos(a)),(.451*sin(a+.18),U(-.334,-.12),.38*cos(a+.18)),.115,ink,.007,6)
    rings(0,.24,0,[(-.05,.663),(.016,.706),(.12,.387),(.35,.304,-.078),(.572,.211,-.177),(.682,.139,-.37),(.521,.036,-.603)],c,14,.92,.051,.054)
    rings(0,.24,0,[(.098,.43),(.217,.39,-.039)],bark,14,.93,.01,.048)
    star(0,.411,.362,.106,brass)
    finish('Witch'+str(i))
    sweep([(0,0,0),(.043,-.295,0),(.02,-.48,.16)],[.121,.11,.139],c,9)
    bulb((.03,-.54,.239),(.091,.122,.103),skin)
    finish('Sleeve'+str(i))
    # Embroidered first-person glove and fingers. Grip at origin.
    sweep([(.081,-.284,-.37),(.046,-.19,-.19),(0,-.061,-.046)],[.139,.114,.084],c,10)
    rod((.034,-.151,-.132),(.016,-.099,-.081),.113,shade(c,.66),.105,10)
    for k in range(9):
        x=-.048+k*.01
        rod((x,-.106,-.217),(x-.014,-.093,-.202),.005,rope,n=5)
    bulb((0,0,-.019),(.082,.079,.069),shade(c,.83))
    for j in range(4):
        sweep([(.039,-.046+.029*j,.007),(.002,-.051+.029*j,.065),(-.047,-.048+.029*j,.033)],[.021,.019,.015],c,7)
    rod((-.048,.013,-.051),(-.053,.048,.026),.029,shade(c,1.14))
    for j in range(5):
        a=-.022+.024*j
        rod((a,-.071,-.189),(a+.012,-.128,-.217),.005,rope,n=5)
    for k in (-1,1):
        rod((k*.024,-.025,-.09),(k*.023,.036,-.076),.004,brass,n=5)
    finish('Grip'+str(i))
for name in ('Pick','Staff'):
    sweep([(0,-.177,0),(0,.12,.009),(.012,.335,.024)],[.031,.03,.038],wood,9,.042)
    for i in range(6):post(0,.086+.015*i,.008,.013,.034,rope)
    if name=='Pick':
        for s in [-1,1]:
            sweep([(0,.31,.022),(.115*s,.316,.019),(.228*s,.272,.015),(.31*s,.196,.014)],[.055,.048,.033,.004],0x95849a,7)
            rod((.209*s,.28,.013),(.312*s,.192,.014),.022,purple,.003,6)
        for j in range(5):
            rod((-.049,.245+j*.022,-.042),(.052,.286+j*.022,-.045),.012,rope)
            rod((-.047,.28+j*.022,-.047),(.051,.237+j*.022,-.044),.009,rope)
        for j in range(3):post(.008,.209+j*.018,.022,.016,.044,bark)
    else:
        for s in [-1,1]:
            sweep([(0,.256,.022),(.079*s,.34,.026),(.097*s,.451,.026),(.048*s,.525,.031)],[.042,.031,.021,.003],oak,7)
        rings(0,.413,.027,[(-.096,.004),(-.009,.056),(.088,.005)],purple,6)
        for y in [.19,.22,.251]:post(.007,y,.019,.019,.041,brass)
        star(.012,.31,-.018,.043,brass)
    finish(name)
# Sagging festival lines, a rope bridge rail and ironbound trunks.
for j in range(12):
    a=j/12;b=(j+1)/12
    point=lambda f:(f,-.112*sin(pi*f),0)
    rod(point(a),point(b),.005,bark,n=5)
    if j not in [0,11]:
        x,y,z=point(a+.041)
        cloth=pick([0xb34139,0x894057,0xd89146])
        part([point(a),point(b),(x,y-.102,.012),(x,y-.051,-.014)],[(0,1,2),(0,1,3),(0,2,3),(1,2,3)],cloth)
finish('Pennants')
for i in range(7):
    x=(i-3)*.148
    board(x,.392,0,.147,.78,.717,shade(wood,U(.84,1)))
for z in [-.377,.377]:
    for y in [.087,.68]:
        board(0,y,z,1.18,.145,.093,oak)
        for x in [-.464,.464]:bulb((x,y,z*1.13),.037,iron,5)
    plank((-.468,.079,z*1.08),(.467,.7,z*1.08),.139,.073,bark)
for i in range(7):stone(U(-.39,.39),.78,U(-.25,.25),U(.14,.253),slate)
finish('Orebin')
exec(compile((Path(__file__).parent/'wilds.py').read_text(),'wilds.py','exec'))
exec(compile((Path(__file__).parent/'charms.py').read_text(),'charms.py','exec'))
exec(compile((Path(__file__).parent/'toadstool.py').read_text(),'toadstool.py','exec'))
exec(compile((Path(__file__).parent/'house.py').read_text(),'house.py','exec'))
exec(compile((Path(__file__).parent/'acornwitch.py').read_text(),'acornwitch.py','exec'))
# Export evaluated Blender triangle corners. Winding converts via (X,Z,Y) to Unity.
out=root/'MoonBucket/Assets/Resources/Grove/folio.bytes'
with out.open('wb') as f:
    for name,o in objects.items():
        m=o.data
        m.calc_loop_triangles()
        a=m.color_attributes['Pigment']
        tag=m.attributes['Light']
        f.write(bytes([len(name)])+name.encode()+struct.pack('<i',3*len(m.loop_triangles)))
        for t in m.loop_triangles:
            assert t.area>1e-11,(name,t.index,t.area)
            nx,nz,ny=t.normal
            for i in t.loops:
                x,z,y=m.vertices[m.loops[i].vertex_index].co
                color=[round(q*255) for q in a.data[i].color_srgb[:3]]
                f.write(struct.pack('<6f4B',x,y,z,nx,ny,nz,*color,tag.data[t.polygon_index].value))
        print(name,len(m.loop_triangles))
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.shading.color_type='VERTEX'
        area.spaces.active.region_3d.view_distance=66
        area.spaces.active.region_3d.view_location=(36,41,2)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/Underbough.blend'),compress=True)


