"""The open forest, the caverns and the forest spirits. Runs inside forge.py, which supplies the tools.
A name that forge.py already carved is replaced. Tag 8 marks foliage, which bends in the wind."""
R.seed(77120)
LEAF=0x8000000
teal=[0x34635a,0x2b5552,0x417663,0x376a62,0x4d8568]
fern_green=[0x5f9a45,0x4c8743,0x78ab4a,0x3f7a4a]
grass=[0x4f7f4b,0x3d6b4f,0x6a9a4c,0x35605a]
violet=0x6d6189;violet2=0x5a5177;violet3=0x7d719a
def green(c):return LEAF|c
def tri_blade(a,b,w,c,lift=.25):
    # Three-sided blade: the cheapest leaf that reads from every side.
    a,b=V(a),V(b);d=b-a
    s=V((d.z,0,-d.x))
    s=s.normalized() if s.length>1e-4 else V((1,0,0))
    up=d.cross(s).normalized()*(w*lift)
    part([a-s*w,a+s*w,a+up,b],[(0,1,2),(0,1,3),(1,2,3),(2,0,3)],c)
def bough(p,a,l,drop,w,c):
    p=V(p);d=V((sin(a),0,cos(a)));s=V((cos(a),0,-sin(a)))
    tip=p+d*l-V((0,drop,0));m=p+d*l*.58-V((0,drop*.42,0));low=V((0,w*.62,0))
    part([p+V((0,w*.34,0)),m-s*w-low,m+V((0,w*.16,0)),m+s*w-low,tip,m-V((0,w*.80,0))],
        [(0,1,2),(0,2,3),(1,4,2),(2,4,3),(0,5,1),(0,3,5),(1,5,4),(3,4,5)],c)
def conifer(h,first,tiers,count,girth,spread,flare=True):
    bend=U(-.5,.5)
    sweep([(0,-1.2,0),(0,.5,0),(bend*.4,h*.32,.1),(bend,h*.72,0),(bend*1.1,h*.97,0)],[girth*1.55,girth,girth*.74,girth*.40,.05],pick([0x5a3a3a,0x4b3038,0x63433c]),9,.10)
    if flare:
        for i in range(6):
            a=i*tau/6+U(-.3,.3);d=V((sin(a),0,cos(a)))
            sweep([d*girth*.35+V((0,1.5,0)),d*girth*1.25+V((0,.42,0)),d*girth*U(2.1,3)+V((0,-.3,0))],[girth*.36,girth*.34,girth*.10],0x553740,6,.1)
            if i%2:bulb(d*girth*1.3+V((0,.62,0)),(girth*.36,girth*.13,girth*.34),0x6f8b45,6,.1)
    for t in range(tiers):
        k=t/(tiers-1);y=h*(first+(1-first)*k**.94)
        l=spread*((1-k)**.86)+.55
        n=max(5,round(count*(1-.42*k)))
        for i in range(n):
            a=tau*(i+.5*(t%2))/n+U(-.13,.13);long=l*(1.06 if i%2 else .80)*U(.92,1.08)
            bough((bend*k+sin(a)*girth*.2,y+U(-.13,.13),cos(a)*girth*.2),a,long,long*(.40+.12*(1-k)),long*U(.27,.34),green(shade(pick(teal),.82+.42*k)))
    tri_blade((bend*1.1,h*.95,0),(bend*1.15,h*1.06,0),.22,green(teal[4]))
conifer(18.5,.27,11,10,.62,4.5);finish('Fir0')
conifer(23,.34,12,10,.74,4.4);finish('Fir1')
conifer(14.5,.17,10,9,.46,3.7);finish('Fir2')
# An elder with long hands of needles, for framing a view.
sweep([(0,-1,0),(.1,1,0),(.55,4,.2),(.2,8,.5),(-.6,13,0),(-.3,20,0)],[2.3,1.45,1.12,1,.72,.2],0x5a3a3c,11,.13)
for i in range(8):
    a=i*tau/8+U(-.2,.2);d=V((sin(a),0,cos(a)))
    sweep([d*.7+V((0,2.6,0)),d*1.75+V((0,.8,0)),d*U(3.2,4.6)+V((0,-.35,0))],[.55,.52,.13],0x4d3239,7,.13)
    bulb(d*2+V((0,.98,0)),(.5,.17,.45),0x718f46,7,.15)
for i in range(20):
    a=i*2.4;y=8.2+i*.60;l=6.0-i*.18;d=V((sin(a),0,cos(a)));p=V((.1,y,.2));e=p+d*l*.62+V((0,-l*.05,0))
    rod(p,e,.17,0x4d3239,.06,5)
    for j in range(6):
        b=a+(j-2.5)*.33
        bough(p+(e-p)*(.45+.10*(j%3)),b,l*U(.58,.8),l*.34,l*.11,green(shade(pick([0x2f5f4c,0x28524a,0x3b6e4a]),U(.9,1.15))))
finish('FirElder')
# Distant silhouettes. Hundreds of these are merged into each hillside.
for k in range(2):
    h=(13,17)[k]
    rod((0,-1,0),(0,h*.4,0),.3,0x3a2b40,.2,4)
    for t in range(5):
        y=h*(.15+.16*t);r=(3.5-.6*t)*(.94 if k else 1.08)
        ring=[(sin(tau*i/10+t)*r*(1 if i%2 else .60),y-(r*.34 if i%2 else 0),cos(tau*i/10+t)*r*(1 if i%2 else .60)) for i in range(10)]
        part(ring+[(0,y+h*.27,0),(0,y+.2,0)],[(i,(i+1)%10,10) for i in range(10)]+[((i+1)%10,i,11) for i in range(10)],shade(teal[(t+k)%3],.8+.08*t))
    finish('Pine'+str(k))

# Forest floor
def frond(a,l,h,n,c,w=.17,base=(0,0,0)):
    d=V((sin(a),0,cos(a)));s=V((cos(a),0,-sin(a)));base=V(base)
    at=lambda u:base+d*(l*u)+V((0,h*(sin(u*2.35)*1.05),0))
    pts=[at(i/5) for i in range(6)]
    sweep(pts,[.022,.02,.017,.013,.009,.004],shade(c,.8),4)
    for i in range(1,n+1):
        u=.12+.86*i/(n+.6);p=at(u);r=w*l*(1.25*sin(min(1,u*1.15+.12)*pi)**.7+.12)
        for k in (-1,1):tri_blade(p-d*.01,p+s*(k*r)+d*(r*.55)-V((0,r*.30,0)),l*.040,c,.3)
    tri_blade(at(.93),at(1.08),l*.035,c)
for i in range(8):frond(i*tau/8+U(-.25,.25),U(.85,1.25),U(.52,.80),9,green(pick(fern_green)))
finish('Fern')
for i in range(5):frond(i*tau/5+U(-.25,.25),U(.5,.75),U(.35,.5),5,green(pick(fern_green)))
finish('Fernlet')
for i in range(11):
    a=i*2.4;r=U(.02,.20);b=a+U(-.6,.6);h=U(.18,.46)
    tri_blade((r*sin(a),-.03,r*cos(a)),(r*sin(a)+h*.52*sin(b),h,r*cos(a)+h*.52*cos(b)),U(.022,.036),green(pick(grass)))
finish('Sedge')
for i in range(9):
    a=i*2.4;h=U(.7,1.5);x,z=U(-.3,.3),U(-.3,.3)
    tri_blade((x,-.4,z),(x+.12*sin(a),h,z+.12*cos(a)),.03,green(pick(grass)))
    if i%3==0:
        rod((x+.04,-.2,z),(x+.06,h+.1,z),.012,0x5a7a45,n=4);post(x+.06,h+.05,z,.20,.036,0x7a4a35,n=5)
finish('Reeds')
def bell(x,z,h,c):
    sweep([(x,-.02,z),(x+.02,h*.7,z),(x+.10,h,z+.03),(x+.17,h*.92,z+.05)],[.012,.011,.009,.007],green(0x4c8743),4)
    rings(x+.17,h*.92-.13,z+.05,[(0,.050),(.04,.040),(.10,.014)],c,6)
for i in range(6):bell(U(-.3,.3),U(-.3,.3),U(.28,.55),0x1000000|pick([0x6f86e8,0x9a7ee6,0x5fb0ea]))
for i in range(5):tri_blade((U(-.2,.2),-.02,U(-.2,.2)),(U(-.45,.45),U(.15,.3),U(-.45,.45)),.045,green(0x4c8743))
finish('Bells')
for i in range(5):
    x,z=U(-.35,.35),U(-.35,.35);h=U(.12,.26)
    rod((x,-.02,z),(x+.03,h,z),.009,green(0x5f9a45),n=4)
    for j in range(5):
        a=tau*j/5;bulb((x+.03+.045*sin(a),h,z+.045*cos(a)),(.032,.014,.032),0xf1ead8,5)
    bulb((x+.03,h+.014,z),.022,0xf0b342,5)
for i in range(6):tri_blade((U(-.2,.2),-.02,U(-.2,.2)),(U(-.4,.4),U(.08,.2),U(-.4,.4)),.04,green(pick(grass)))
finish('Daisies')
def boulder(x,y,z,r,c,mossy=True,n=7,tall=.8):
    a0=U(0,tau);sx,sz=U(.85,1.15),U(.85,1.15)
    ring=lambda h,k,j:[(x+r*k*sx*sin(a0+tau*i/n)*U(1-j,1+j),y+r*h*U(.92,1.08),z+r*k*sz*cos(a0+tau*i/n)*U(1-j,1+j)) for i in range(n)]
    low,mid,top=ring(-.35,.92,.08),ring(tall*.45,1.0,.10),ring(tall,.62,.12)
    peak=(x+r*.08,y+r*tall*1.16,z)
    pts=low+mid+top+[peak]
    part(pts,[tuple(reversed(range(n)))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],shade(c,.80),.10)
    part(mid+top,[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],c,.14)
    m=0x6f9447 if mossy else shade(c,1.18)
    cap=[(px+(px-x)*.05,py+r*.03,pz+(pz-z)*.05) for px,py,pz in top]
    part(cap+[(peak[0],peak[1]+r*.04,peak[2])]+[(x,y+r*tall*.6,z)],[(i,(i+1)%n,n) for i in range(n)]+[((i+1)%n,i,n+1) for i in range(n)],m,.12)
    if mossy:
        for i in range(0,n,2):
            p=V(cap[i]);q=V(mid[i])
            tri_blade(p+V((0,r*.02,0)),p.lerp(q,U(.35,.75))+V((sin(a0+tau*i/n)*r*.05,0,cos(a0+tau*i/n)*r*.05)),r*.16,shade(m,.86),.5)
for k in range(3):
    boulder(0,0,0,1,(violet,violet2,violet3)[k],k!=1,(7,6,8)[k],(.8,.95,.62)[k]);finish('Boulder'+str(k))
for x,z,r,c,m in [(0,0,1.15,violet,True),(1.25,.35,.72,violet3,True),(-.95,.75,.60,violet2,False),(.35,-1.05,.55,violet3,True),(-1.0,-.55,.42,violet,False)]:boulder(x,-.05,z,r,c,m)
for i in range(7):
    a=i*.9;tri_blade((1.5*sin(a),0,1.5*cos(a)),(1.8*sin(a)+U(-.2,.2),U(.3,.55),1.8*cos(a)),.045,green(pick(grass)))
finish('Crag')
for i in range(7):boulder(U(-.6,.6),-.03,U(-.6,.6),U(.07,.27),pick([violet,violet2,0x8c829d]),i%3==0,6)
finish('Scree')
for i in range(9):boulder(U(-1.7,1.7),-.05,U(-.35,.35),U(.10,.36),pick([violet,violet2,0x665a78]),False,6)
finish('Rubble')
# A mossy log bridge of shelf mushrooms and small lives.
sweep([(-2.6,.42,0),(-1,.48,.1),(.9,.44,-.05),(2.5,.36,.12)],[.50,.47,.44,.38],0x5d3d39,10,.08)
for s in (-1,1):post(2.51*s,.38 if s>0 else .42,.1 if s>0 else 0,.01,.01,oak)
rod((-2.62,.42,0),(-2.66,.42,0),.40,0xb98a5c,n=10);rod((2.52,.36,.12),(2.56,.36,.12),.30,0xb98a5c,n=10)
sweep([(-2,.74,.02),(-.8,.83,.12),(.6,.78,0),(1.7,.68,.1)],[.27,.34,.32,.2],0x6f9447,8,.13)
for i in range(4):rings(-1.5+i*.75,.34+.1*(i%2),-.42,[(-.03,.05),(.03,.21),(.08,.10)],0xd98a4c,8,.8)
fungus(-.4,.86,.1,.16,ice);fungus(.1,.84,-.02,.10,ice)
for i in range(6):tri_blade((U(-2,2),.75,0),(U(-2,2),U(1,1.25),U(-.3,.3)),.05,green(pick(fern_green)))
finish('Log')
# Root arches frame every way out of the clearing.
N=17
spine=[]
for i in range(N):
    a=pi*(i/(N-1));spine.append(V((-5.0*cos(a)*(1+.10*sin(a)),6.5*sin(a)**.80-.7+.22*sin(3*a),.42*sin(2.2*a))))
rad=[1.62-.86*sin(pi*i/(N-1))**.7 for i in range(N)]
sweep(spine,rad,0x5b3d3f,11,.085)
for s in range(5):
    ph=s*tau/5;pts=[];rs=[]
    for i in range(N):
        p=spine[i];n=(p-V((0,1,0))).normalized();b=V((0,0,1));a=ph+i*.30
        pts.append(p+(n*cos(a)+b*sin(a))*rad[i]*.93);rs.append(rad[i]*.27)
    sweep(pts,rs,shade(pick([0x6b4742,0x50343c,0x764f45]),U(.9,1.1)),6,.10)
for i in range(1,N-1):
    p=spine[i];k=sin(pi*i/(N-1))
    q=spine[i+1] if i<N-2 else spine[i];top=V((0,rad[i]*.90,0))
    bulb(p.lerp(q,.5)+top,(.80,.25,rad[i]*.93),pick([0x6f9447,0x5f8745,0x86a84e]),9,.12)
    for j in range(5):
        x=p+V((U(-.4,.4),rad[i]*1.02,U(-.6,.6)*rad[i]))
        tri_blade(x,x+V((U(-.25,.25),U(.25,.65),U(-.25,.25))),.07,green(pick(fern_green)))
    for z in (-1,1):
        if U(0,1)<.62:
            x=p+V((U(-.3,.3),.25*rad[i],z*rad[i]*.92));l=U(.5,1.9)*k+.15
            for j in range(3):tri_blade(x+V((U(-.2,.2),.35*rad[i],-z*.12)),x+V((U(-.25,.25),-U(.1,.5),z*.10)),.15,pick([0x6f9447,0x5f8745]),.4)
            if l>.7:
                end=x+V((U(-.1,.1),-l,z*.12));rod(x,end,.022,0x4c7a42,.010,4)
                for j in range(int(l*6)):
                    c=x.lerp(end,(j+1)/(l*6+1));e=1 if j%2 else -1
                    tri_blade(c,c+V((.17*e,-.13,z*.07)),.055,green(pick(fern_green)))
# Growth rings where old limbs came away.
for x,y,z in [(-4.25,2.2,-1.05),(4.0,2.7,-1.0),(-3.6,3.4,1.0)]:
    rod((x,y,z*.72),(x,y,z*1.22),.40,0x6b4742,.33,9);rod((x,y,z*1.21),(x,y,z*1.25),.25,0x8c5d49,n=9)
for s in (-1,1):
    for j in range(4):
        a=j*1.5+U(0,.5);d=V((sin(a),0,cos(a)))
        sweep([V((5*s,.9,0))+d*.9,V((5*s,.35,0))+d*2.0,V((5*s,-.25,0))+d*U(2.7,3.6)],[.42,.33,.08],0x50343c,6,.1)
finish('Briar')
# Places to walk to
for k in range(2):
    h=(3.1,2.5)[k];w=(.62,.72)[k]
    rows=[[(x*w*f+dx,y,z*.34*f) for x,z in [(-1,-.7),(-.6,-1),(.6,-1),(1,-.7),(1,.7),(.6,1),(-.6,1),(-1,.7)]] for y,f,dx in [(-.5,1.12,0),(.4,1.03,0),(h*.62,.93,.05),(h*.92,.80,.02+.12*k),(h,.52,.10*k)]]
    loft(rows,violet,.09)
    for z in (-1,1):
        star(.02,h*.58,z*.335,.19 if z>0 else .17,0x18fe8ff,4)
        for j in range(3):rod((-.10,h*(.30+.09*j),z*.345),(.12,h*(.33+.09*j),z*.345),.018,0x18fe8ff,n=4)
    bulb((.03,h*.97,0),(w*.62,.10,.24),0x6f9447,8,.1)
    for j in range(5):tri_blade((U(-.5,.5),0,.42*pick([-1,1])),(U(-.7,.7),U(.2,.5),.6*pick([-1,1])),.05,green(pick(grass)))
    finish('Menhir'+str(k))
rings(0,0,0,[(-.2,1.35),(.16,1.28),(.22,1.1)],violet2,10,1,.05)
rings(0,.2,0,[(0,.55),(.5,.42),(.62,.62),(.78,.58)],violet,8,1,.04)
rings(0,.96,0,[(0,.44),(.02,.46)],0x18fe8ff,8)
finish('Altar')
for s in (-1,1):
    plank((s*1.5,-.4,0),(s*1.5,1.12,0),.20,.20,wood);post(s*1.5,.92,0,.09,.14,rope)
    rings(s*1.5,1.12,0,[(0,.14),(.10,.03)],0x7d5140,6)
plank((-1.75,.82,.06),(1.75,.76,.06),.17,.09,oak);plank((-1.72,.42,.06),(1.75,.48,.06),.15,.09,wood)
finish('Fence')
for x,z,r in [(0,0,.62),(.9,.5,.42),(-.7,.75,.36)]:
    n=9;pts=[(x+r*sin(tau*i/n+.35),.0,z+r*cos(tau*i/n+.35)) for i in range(n)]
    part(pts+[(px,.03,pz) for px,_,pz in pts],[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],0x4f9a64)
for j in range(6):
    a=tau*j/6
    tri_blade((.12+.02*sin(a),.03,.1),(.12+.19*sin(a),.17,.1+.19*cos(a)),.06,0x1f0c4ea,.4)
bulb((.12,.09,.1),.05,0x1ffd36b,5)
finish('Lily')
# Firewood, crates and a barrow of tailings make the yard look worked in.
for r in range(3):
    for i in range(5-r):
        x=(i-(4-r)/2)*.40;rod((x,.20+r*.34,-.75),(x,.20+r*.34,.75),.19,pick([0x6b4742,0x5b3d3f]),n=8)
        for s in (-1,1):rod((x,.20+r*.34,.75*s),(x,.20+r*.34,.765*s),.15,0xc4935f,n=8)
finish('Woodpile')

# Caverns
rockd=[0x4c4757,0x403c4d,0x575063,0x373444]
def slab(x,z,w,d,h,lean=0,twist=0,c=None,y=-.3):
    # A split slab with a broken top and flat, angular planes.
    c=c or pick(rockd);n=6;a0=twist
    base=[(w*sin(a0+tau*i/n+U(-.12,.12)),d*cos(a0+tau*i/n+U(-.12,.12))) for i in range(n)]
    rows=[]
    for f,k,o in [(0,1.12,0),(.33,1,.25),(.72,.80,.7),(1,.38,1)]:
        rows.append([(x+px*k+U(-.05,.05),y+h*f*(1 if f<1 else U(.90,1.10)),z+pz*k+lean*o) for px,pz in base])
    loft(rows,c,.13)
for k in range(2):
    # Tall crags lean away from the path. Local +Z faces the walker.
    for i in range(7):
        x=(i-3)*.70+U(-.12,.12)
        slab(x,-.75+U(-.25,.1),U(.50,.78),U(.45,.75),(U(3.0,5.2),U(4.2,6.6))[k]*(1-.05*abs(i-3)),-U(.2,.7),U(0,1))
    for i in range(5):slab((i-2)*.95+U(-.2,.2),-.18,U(.35,.6),U(.3,.45),U(.9,2.3),-U(.1,.4),U(0,1),shade(pick(rockd),1.12))
    for i in range(6):boulder(U(-2,2),-.1,U(.0,.25),U(.14,.38),pick(rockd),False,6)
    finish('Bluff'+str(k))
for i in range(7):slab((i-3)*.68+U(-.1,.1),-.35+U(-.12,.12),U(.42,.62),U(.35,.55),U(.70,1.15),-U(0,.2),U(0,1))
for i in range(8):boulder(U(-2.1,2.1),-.08,U(-.1,.22),U(.12,.36),pick(rockd),False,6)
finish('Ledge')
# Seams are still full walls, so they keep the old names and thickness.
for i in range(6):
    x=(i-2.5)*.80
    slab(x+U(-.1,.1),-.42,U(.55,.72),.52,U(3.0,3.7),-U(0,.18),U(0,1))
for i in range(4):slab((i-1.5)*1.12+U(-.2,.2),-.16,U(.42,.62),.26,U(1.5,3.2),-U(0,.1),U(0,1),shade(pick(rockd),1.10))
for i in range(6):boulder(U(-1.9,1.9),-.1,U(.05,.2),U(.12,.32),pick(rockd),False,6)
finish('Face')
for i in range(9):
    a=i*2.4;r=.55*i**.5
    slab(r*sin(a),r*cos(a),U(.9,1.3),U(.8,1.2),U(.9,1.6),0,U(0,1),y=2.2)
finish('Crown')
def spike(x,y,z,r,h,c,n=6):
    rings(x,y,z,[(0,r),(h*.3,r*.62,r*.1),(h*.68,r*.30,r*.16),(h,r*.03,r*.2)],c,n,1,.13)
for i in range(6):
    a=i*2.4;r=.5*i**.6;spike(r*sin(a),-.3,r*cos(a),U(.32,.6)*(1.3 if i==0 else 1),U(1.0,2.0)*(1.7 if i==0 else 1),pick(rockd))
for i in range(5):boulder(U(-1.5,1.5),-.1,U(-1.5,1.5),U(.2,.45),pick(rockd),False,6)
finish('Spires')
for i in range(8):
    a=i*2.4;r=.8*i**.55;h=U(1.4,3.0)*(1.6 if i==0 else 1)
    spike(r*sin(a),.8,r*cos(a),U(.4,.75)*(1.4 if i==0 else 1),-h,pick(rockd))
finish('Stalactites')
rows=[[(r*sin(tau*i/9)*U(.9,1.1)+.25*sin(y*.6),y+U(-.15,.15),r*cos(tau*i/9)*U(.9,1.1)) for i in range(9)] for y,r in [(-.6,2.0),(.6,1.45),(2.2,1.05),(4.2,.86),(6.2,1.05),(8,1.6),(9.4,2.5)]]
for a,b in zip(rows,rows[1:]):loft([a,b],pick(rockd),.12)
for i in range(6):slab(1.3*sin(i),1.3*cos(i),.5,.5,U(.9,2.4),0,U(0,1))
finish('Pillar')
def roots(x,y,z,l):
    p=V((x,y,z));pts=[p]
    for i in range(4):p=p+V((U(-.35,.35),-l/4,U(-.35,.35)));pts.append(p)
    sweep(pts,[.09,.075,.055,.035,.008],0x8a5547,5)
    b=pts[2];sweep([b,b+V((U(-.5,.5),-l*.2,U(-.5,.5))),b+V((U(-.6,.6),-l*.42,U(-.6,.6)))],[.05,.032,.006],0x7a4a42,5)
for i in range(5):roots(U(-1.2,1.2),1,U(-1.2,1.2),U(2,4))
finish('Rootfall')
# Great hexagonal crystals. Painted in violet, tinted for each gem at load.
def prism(p,d,r,l,c):
    p=V(p);d=V(d).normalized();x,z=axis(d);ring=lambda o,k:[p+d*o+(x*cos(tau*i/6)+z*sin(tau*i/6))*r*k for i in range(6)]
    pts=ring(0,.72)+ring(l*.22,1)+ring(l*.76,.86)+[p+d*l+x*r*.12]
    for i in range(6):
        j=(i+1)%6;t=(1.0,.72,.88,.62,.93,.70)[i]
        q=[pts[i],pts[j],pts[6+j],pts[6+i],pts[12+j],pts[12+i],pts[18]]
        inner=p+d*l*.45
        part([q[0],q[1],q[2],q[3],inner],[(0,1,2,3),(1,0,4),(2,1,4),(3,2,4),(0,3,4)],shade(c,t*.80),.05)
        part([q[3],q[2],q[4],q[5],inner],[(0,1,2,3),(1,0,4),(2,1,4),(3,2,4),(0,3,4)],shade(c,t),.05)
        part([q[5],q[4],q[6],inner],[(0,1,2),(1,0,3),(2,1,3),(0,2,3)],shade(c,min(1,t*1.18)),.05)
for x,z,r,l,a,b in [(0,0,.62,4.4,.08,-.10),(.75,.2,.42,3.0,.42,.10),(-.7,.25,.40,2.7,-.40,.18),(.15,-.7,.36,2.4,.10,-.50),(-.35,.75,.30,1.7,-.18,.55),(.65,.80,.24,1.3,.38,.50),(-1.05,-.35,.24,1.4,-.62,-.20)]:prism((x,-.45,z),(a,1,b),r,l,purple)
for i in range(6):boulder(1.35*sin(i*1.05),-.1,1.35*cos(i*1.05),U(.25,.5),pick(rockd),False,6)
finish('Geode')
for i in range(7):
    a=i*2.4;r=.13*i**.5;k=1-.085*i
    prism((r*sin(a)*1.5,r*cos(a),-.16),(sin(a)*.62*(i>0)+U(-.12,.12),.34+cos(a)*.45*(i>0)+U(-.12,.12),.80),.165*k+.02,(1.02*k+.10)*U(.85,1.1),purple)
finish('Amethyst')
# Timber sets with iron straps, pegs, rope and a brass lantern.
def strap(x,y,z,w,h,d,plane):
    board(x,y,z,w,h,d,0x413a50)
    for s in (-1,1):
        if plane=='v':bulb((x+s*w*.32,y,z-d*.52),.036,0x6a6580,6)
        else:bulb((x,y+s*h*.32,z-d*.52),.036,0x6a6580,6)
for s in (-1,1):
    boulder(1.86*s,-.12,0,.42,rockd[2],False,7,.55)
    plank((1.86*s,0,0),(1.80*s,3.46,0),.36,.36,0x8f4733)
    plank((1.80*s,3.26,0),(1.80*s,3.80,0),.50,.50,0xa9573a)
    for z in (-1,1):
        rings(1.80*s,3.53,z*.255,[(-.13,.13),(0,.185),(.13,.13)],0xd9935b,8,.12)
    plank((1.76*s,2.36,0),(.98*s,3.36,0),.20,.22,0xb8653f)
    strap(1.84*s,2.95,0,.43,.16,.43,'v');strap(1.85*s,.42,0,.45,.18,.45,'v')
    strap(1.30*s,3.53,0,.13,.47,.46,'h')
    for y in (1.22,1.32,1.42,1.62,1.72):post(1.845*s,y-.05,0,.095,.262,rope,n=9)
    bulb((1.42*s,2.80,-.13),.05,0xe39a5a,6)
plank((-1.62,3.53,0),(1.62,3.53,0),.40,.40,0x96492f)
rod((-1.0,3.34,0),(-1.0,3.16,0),.034,iron);band((-1.0,3.10,0),.075,.02,brass,8,'xy')
lamp(-1.0,2.62,0,1.0)
roots(.9,3.4,.12,1.1)
finish('Pitprop')
# Hoist tower: the lift comes down through open air.
for x in (-2.25,2.25):
    for z in (-2.25,2.25):
        plank((x,-.3,z),(x,9.4,z),.34,.34,0x7f4032);boulder(x,-.1,z,.38,rockd[1],False,6,.5)
        for y in (3.3,6.4):strap(x,y,z,.42,.16,.42,'v')
for y in (3.55,6.65):
    for s in (-2.25,2.25):
        plank((-2.4,y,s),(2.4,y,s),.26,.26,0x96492f);plank((s,y,-2.4),(s,y,2.4),.26,.26,0x96492f)
for s in (-2.25,2.25):
    for y in (3.6,6.7):
        plank((-2.2,y,s),(2.2,y+2.9,s),.15,.13,0xa9573a);plank((s,y+2.9,-2.2),(s,y,2.2),.15,.13,0xa9573a)
for s in (-1,1):
    rod((1.5*s,3.42,2.25),(1.5*s,3.2,2.25),.03,iron);lamp(1.5*s,2.68,2.25,.95)
finish('Tower')
for i in range(5):plank((-.72,.02,(i-2)*.8),(.72,.02,(i-2)*.8),.22,.11,shade(0x8f4733,U(.8,1.1)))
for s in (-1,1):
    plank((.44*s,.13,-2),(.44*s,.13,2),.075,.11,0x5a5670)
    for i in range(5):board(.44*s,.085,(i-2)*.8,.18,.03,.12,0x3a3448)
finish('Rail')
# Ore tub on four iron wheels.
rows=[[(sx*w,y,sz*d) for sx,sz in [(-1,-1),(1,-1),(1,1),(-1,1)]] for y,w,d in [(.42,.44,.62),(1.02,.62,.86)]]
loft(rows,0x7f4032)
for s in (-1,1):
    for j in range(3):
        y=.52+j*.19;k=(y-.42)/.6
        plank((s*(.46+.18*k),y,-(.63+.24*k)),(s*(.46+.18*k),y,.63+.24*k),.17,.06,pick([0xa9573a,0x96492f,0xb8653f]),.13,pi/2)
        plank((-(.45+.18*k),y,s*(.65+.24*k)),(.45+.18*k,y,s*(.65+.24*k)),.06,.17,pick([0xa9573a,0x96492f,0xb8653f]))
    for z in (-.40,.40):
        rod((s*.38,.27,z),(s*.52,.27,z),.27,0x4b4760,n=10);rod((s*.52,.27,z),(s*.56,.27,z),.17,0x6a6580,n=8);bulb((s*.57,.27,z),.06,brass,6)
        plank((s*.51,.44,z),(s*.69,1.05,z),.12,.06,0x4b4760,.13,pi/2)
    plank((s*.66,1.05,-.92),(s*.66,1.05,.92),.10,.10,0x5a5670);plank((-.7,1.05,s*.90),(.7,1.05,s*.90),.10,.10,0x5a5670)
board(0,.36,0,.62,.12,1.35,0x3a3448)
finish('Tub')
for i in range(4):fungus((-.3,.28,.05,-.12)[i],-i*.006,(.1,.22,-.3,.38)[i],(.30,.20,.24,.13)[i],ice)
for i in range(3):boulder(U(-.5,.5),-.08,U(-.5,.5),U(.12,.24),pick(rockd),False,6)
finish('Cavecaps')
def tallcap(x,z,h,r,c):
    sweep([(x,-.2,z),(x+.12,h*.5,z),(x,h,z)],[r*.24,r*.17,r*.13],0x5f8f9b,7)
    rings(x,h-.06,z,[(-.22*r,r*1.02),(.10*r,r*.92),(.42*r,r*.58),(.58*r,r*.2)],c,10,1,.05)
    rings(x,h-.10,z,[(-.16*r,r*.9),(-.02*r,r*.2)],0x1c9fff6,10)
tallcap(0,0,2.7,1.15,0x142c6d2);tallcap(.95,.5,1.6,.65,0x15fe0dc);tallcap(-.7,.75,1.1,.48,0x142c6d2);fungus(.3,0,-.8,.3,ice);fungus(-.7,0,-.5,.22,ice)
finish('Glowcaps')

# Forest spirits, after the concept sheet. The face now sits on the body itself.
def surface(profile,y,x):
    for (h0,r0,*_),(h1,r1,*_) in zip(profile,profile[1:]):
        if h0<=y<=h1:
            r=r0+(r1-r0)*(y-h0)/(h1-h0);return max(.02,r*r-x*x)**.5
    return .1
def features(z,k,y=0,spread=.17):
    # z(x,y) gives the depth of the skin.
    for s in (-1,1):
        x=s*spread*k;bulb((x,y+.05*k,z(x,y+.05*k)+.004*k),(.073*k,.105*k,.036*k),0x1b1426,10)
        plank((x-.012*k,y+.075*k,z(x,y+.08*k)+.036*k),(x-.012*k,y+.118*k,z(x,y+.10*k)+.036*k),.040*k,.014*k,0x1ffe45c)
        x=s*(spread+.125)*k;bulb((x,y-.075*k,z(x,y-.075*k)+.003*k),(.066*k,.056*k,.022*k),0xf0768c,8)
    m=[(-.060,-.045),(0,-.112),(.060,-.045)]
    sweep([(x*k,y+h*k,z(x*k,y+h*k)+.016*k) for x,h in m],[.017*k]*3,0x1b1426,5)
pale=0xe4cfb4
prof=[(-.42,.10),(-.35,.27),(-.18,.42),(.04,.468),(.24,.43),(.36,.31)]
rings(0,0,0,prof,pale,12)
features(lambda x,y:surface(prof,y,x),1.12,-.03);finish('Nut')
prof2=[(-.42,.13),(-.33,.29),(-.12,.41),(.12,.445),(.31,.40),(.38,.30)]
rings(0,0,0,prof2,0xe8dccb,12)
features(lambda x,y:surface(prof2,y,x),1.10,-.03);finish('Spore')
rings(0,0,0,[(-.09,.50),(-.03,.565),(.10,.54),(.25,.40),(.34,.20),(.37,.07)],0x8a4a2e,13,1,.02)
for r,(y,rad,n) in enumerate([(-.05,.555,13),(.07,.535,13),(.17,.455,11),(.26,.34,9)]):
    for i in range(n):
        a=tau*(i+.5*(r%2))/n;d=V((sin(a),0,cos(a)))
        c=d*rad+V((0,y,0));s=V((d.z,0,-d.x))
        w=rad*2.9/n
        part([c-s*w*.52+V((0,.05,0)),c+s*w*.52+V((0,.05,0)),c-V((0,.075,0))+d*.02,c+d*.045,c+V((0,.095,0))-d*.09],[(0,3,4),(3,1,4),(0,2,3),(2,1,3),(0,4,2),(1,2,4)],pick([0xa45d38,0x92502f,0xb66a40]),.08)
sweep([(0,.33,0),(-.03,.46,0),(-.02,.56,.02)],[.085,.07,.075],0x6b4030,7)
leafblade((-.02,.52,0),(-.56,.74,.05),.19,LEAF|0x7fb241);leafblade((-.02,.53,0),(.16,.70,.08),.07,LEAF|0x6a9a3c)
finish('Cupule')
rings(0,0,0,[(-.10,.60),(-.03,.72),(.10,.69),(.28,.55),(.42,.33),(.49,.10)],0xd8436f,14,1,.015)
rings(0,-.02,0,[(-.13,.38),(-.075,.68)],0xf2c48e,14)
for i in range(22):
    a=tau*i/22;rod((.36*sin(a),-.125,.36*cos(a)),(.67*sin(a),-.085,.67*cos(a)),.018,0xc98a5c,n=4)
for j in range(10):
    a=j*2.4+.3;y,r=((.05,.69),(.25,.565),(.40,.35))[j%3]
    if j==9:y,r=.47,.05
    rings(r*sin(a),y,r*cos(a),[(-.03,.085),(.035,.095),(.075,.055)],0xf3e6da,6)
finish('Cap')
# Bloom: petal cloak with stitches and a horn button, a bent hat and a budding wand.
for y,r0,r1,c in [(-.52,.60,.40,0x25636c),(-.30,.56,.36,0x2d7780),(-.12,.47,.32,0x37878c)]:
    n=9
    for i in range(n):
        a=tau*(i+.5*(r0==.56))/n;w=pi/n*1.25
        P=lambda aa,r,h:(r*sin(aa),h,r*cos(aa))
        pts=[P(a-w*.72,r1,y+.24),P(a+w*.72,r1,y+.24),P(a+w,r0*.98,y+.05),P(a,r0*1.06,y-.06),P(a-w,r0*.98,y+.05),P(a,r1*.6,y+.10)]
        part(pts,[(0,1,2,3),(0,3,4),(1,0,5),(2,1,5),(3,2,5),(4,3,5),(0,4,5)],shade(c,U(.9,1.1)))
        for j in (-.5,.5):
            b=a+w*j;rod(P(b-.05,r0*1.045,y+.018),P(b+.05,r0*1.045,y+.018),.011,0xe9ddc0,n=4)
rings(0,.02,.47,[(-.02,.03),(0,.03)],0xe0a03c,6)
rod((0,.035,.40),(0,.035,.515),.082,0xe0a03c,n=9)
for s in (-1,1):rod((-.035,.035-.035*s,.522),(.035,.035+.035*s,.522),.011,0x5a3524,n=4)
rings(0,0,0,[(.18,.80),(.225,.83),(.27,.50),(.44,.43,-.01),(.68,.33,-.06)],0x2a6e78,14,1,0,.05)
sweep([(-.06,.64,0),(-.14,.86,0),(-.33,1.03,0),(-.58,1.02,.02),(-.76,.86,.03)],[.345,.27,.185,.10,.012],0x2a6e78,10)
rings(0,0,0,[(.27,.515),(.40,.465,-.01)],0xe0a03c,14)
daisy(-.30,.40,.46,1.35)
sweep([(.52,-.52,.27),(.60,-.10,.26),(.70,.32,.27),(.74,.50,.27)],[.035,.042,.038,.03],0x7a4a35,7)
rod((.70,.32,.27),(.88,.50,.27),.026,0x7a4a35,.012,5);rod((.66,.20,.27),(.56,.40,.27),.024,0x7a4a35,.010,5)
prism((.755,.47,.27),(.10,1,0),.085,.30,0x1ffd35e)
finish('Bloom')
# The stump: split bark, a cut-wood face, a leaf sash, shelf caps and a crown of growth.
rows=[[(r*sin(tau*i/12)*(1.05 if i%2 else .95),y,r*.86*cos(tau*i/12)*(1.05 if i%2 else .95)) for i in range(12)] for y,r in [(-1.02,1.02),(-.55,.92),(.2,.86),(.95,.90),(1.25,.96)]]
for a,b in zip(rows,rows[1:]):loft([a,b],pick([0x74422f,0x683a2d,0x7f4a33]),.10)
for j in range(14):
    a=j*tau/14;x,z=sin(a),cos(a)*.88
    h=(U(1.25,1.65) if j%4 else 2.05) if abs(sin(a/2))>.35 else U(1.2,1.35)
    plank((x*.98,-1.10,z*.98),(x*.90,h,z*.90),.36,.20,pick([0x8a4f36,0x74422f,0x5f3429,0x96583b]),.2,-a)
plank((.66,1.1,-.25),(1.02,2.42,-.30),.46,.40,0x8a4f36);plank((-.70,1.1,-.2),(-.86,1.86,-.2),.40,.34,0x74422f)
rod((1.02,2.41,-.30),(1.025,2.45,-.30),.17,0xd9a574,n=8)
post(0,1.02,0,.22,.80,0x6f9447)
disc=[(sin(tau*i/12)*.80*U(.95,1.05),cos(tau*i/12)*.66*U(.94,1.06)+(.06 if i in (1,11) else -.05 if i==0 else 0)) for i in range(12)]
yy=.42
loft([[(x*k,yy+y*k,z) for x,y in disc] for z,k in [(.60,1.0),(.98,1.03),(1.045,.96)]],0xe0c39f,.04)
features(lambda x,y:1.045,1.95,yy-.02,.19)
for j,(x,y) in enumerate([(-.98,.70),(-.74,.44),(-.55,.05),(-.30,-.28),(.02,-.46),(.36,-.58),(.70,-.62)]):
    z=(max(.05,1.02-x*x)**.5)*.95
    leafblade((x-.16,y+.16,z),(x+.20+.05*(j%2),y-.44,z+.12),.24,LEAF|pick([0x7fa63c,0x8fb648,0x6a9436]))
for x,y,z,r in [(-.98,.94,.30,.40),(-.62,-.62,.82,.26),(-.80,-.34,.70,.22),(1.0,1.20,.12,.30)]:
    rings(x,y,z,[(-.10,r*.35),(-.02,r*.92),(.03,r),(.12,r*.62),(.16,r*.2)],0xd9773f,10)
    rings(x,y-.04,z,[(-.16,r*.22),(-.01,r*.88)],0xf0cf9e,10)
for j in range(12):
    a=U(0,tau);x,z=.62*sin(a),.55*cos(a)-.1
    leafblade((x,1.15,z),(x*1.6,U(1.65,2.25),z*1.5),.15,LEAF|pick([0x7fa63c,0x5f8a3c,0x8fb648]))
for x,y,z in [(-.62,1.62,.62),(.12,1.50,.80),(.62,1.42,.66)]:daisy(x,y,z,1.7)
finish('Stump')
for i in (-1,1):
    s='R' if i==1 else 'L'
    # Slim twig arm: elbow, palm, three fingers and a thumb.
    c=0x6b3d2e
    sweep([(0,.02,0),(.19*i,-.20,-.02),(.27*i,-.44,.13)],[.062,.052,.047],c,7)
    bulb((.285*i,-.50,.165),(.070,.075,.058),c,7)
    for j in (-1,0,1):
        b=V((.285*i+j*.040,-.54,.175));sweep([b,b+V((j*.028,-.075,.030)),b+V((j*.036,-.135,.062))],[.028,.024,.014],0x7a4a35,5)
    sweep([(.25*i,-.49,.19),(.20*i,-.52,.25),(.19*i,-.575,.27)],[.026,.022,.013],0x7a4a35,5)
    finish('Twig'+s)
    sweep([(0,.05,0),(.065*i,-.21,.07),(.045*i,-.43,-.02)],[.066,.058,.054],c,7)
    sweep([(.045*i,-.47,-.115),(.05*i,-.475,.02),(.055*i,-.505,.15),(.058*i,-.51,.235)],[.080,.092,.082,.045],0x5b2f58,8)
    rod((.045*i,-.42,-.02),(.045*i,-.375,-.02),.078,0x744070,n=8)
    finish('Foot'+s)
    # Block-built limbs for the stump.
    plank((0,.10,0),(.20*i,-.27,.05),.29,.29,0x74422f,.2);plank((.18*i,-.22,.03),(.30*i,-.56,.22),.27,.27,0x8a4f36,.2)
    plank((.29*i,-.52,.20),(.32*i,-.66,.28),.31,.25,0x683a2d,.2)
    for j in range(4):
        x=.32*i+(j-1.5)*.078;plank((x,-.62,.27),(x+.01*(j-1.5),-.80,.37),.070,.080,pick([0x8a4f36,0x74422f]),.2)
    plank((.17*i,-.58,.27),(.13*i,-.70,.36),.075,.085,0x8a4f36,.2)
    finish('Claw'+s)
    plank((0,.22,0),(.05*i,-.36,-.02),.50,.46,0x74422f,.2)
    rows=[[(.06*i+x*w,y,.10+z*d) for x,z in [(-.7,-1),(.7,-1),(1,-.6),(1,.7),(.6,1),(-.6,1),(-1,.7),(-1,-.6)]] for y,w,d in [(-.575,.33,.46),(-.40,.34,.46),(-.22,.27,.33)]]
    loft(rows,0x683a2d);bulb((.06*i,-.27,.22),(.24,.07,.22),0x6f9447,8,.1)
    finish('Boot'+s)
# Sling base with raked posts and a riveted footing.
rings(0,0,0,[(-.05,.95),(.10,.97),(.17,.86)],0x7a4532,14);post(0,.02,0,.11,.985,0x3f2f5c,n=14)
for i in range(14):
    a=tau*i/14;bulb((.99*sin(a),.075,.99*cos(a)),.034,brass,5)
for i in range(7):
    a=tau*i/7;d=V((sin(a),0,cos(a)))
    plank(d*.80+V((0,.12,0)),d*.52+V((0,.86,0)),.24,.17,pick([0x9b5a3c,0x8a4f36]),.13,-a)
post(0,.1,0,.85,.24,0x6b3d2e,n=9)
rings(0,.84,0,[(0,.66),(.05,.72),(.16,.72),(.24,.62)],0x9b5a3c,14);post(0,.90,0,.075,.735,0x3f2f5c,n=14)
rings(0,1.05,0,[(0,.56),(.12,.40)],0x7a4532,12)
star(0,.50,-.80,.21,brass,5)
finish('Base')
