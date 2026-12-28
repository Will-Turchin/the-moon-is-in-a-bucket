# The witches' house. forge.py runs this last, so no earlier mesh changes. It replaces the Lodge.
# Every mesh here shares the house's own space: metres from its middle, x toward the bucket, z toward
# the front door, y from the ground. House.cs holds the matching collision and the places to look at.
# Moving parts are modelled about their hinge or axle, and Cottage.cs puts them in place.
R.seed(73311)
FL=.5;LF=3.5
plaster=0xb99b86;floorb=0x94603f;brick=0x7d6872;soot=0x2b2230;cloth0=0x2f8792;cloth1=0x8a9444;cloth2=0xa8573c
page=0xf3dfb4;glass=0x1ffb648;blue=0x2f4668
pane=0x1ffb648
def block(x0,y0,z0,x1,y1,z1,c,j=.05):
    part([(x,y,z) for x in (x0,x1) for y in (y0,y1) for z in (z0,z1)],
        [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],c,j)
def sheet(axis,at,thick,u0,u1,v0,v1,holes,c):
    # A wall with rectangular openings, cut into blocks around them.
    us=sorted({u0,u1,*[q for h in holes for q in h[:2] if u0<q<u1]});vs=sorted({v0,v1,*[q for h in holes for q in h[2:] if v0<q<v1]})
    for a,b in zip(us,us[1:]):
        for d,e in zip(vs,vs[1:]):
            m,n=(a+b)/2,(d+e)/2
            if any(h[0]<m<h[1] and h[2]<n<h[3] for h in holes):continue
            if axis=='z':block(a,d,at,b,e,at+thick,c,.025)
            else:block(at,d,a,at+thick,e,b,c,.025)
def roundel(x,y,z0,z1,r,half,c,n=24):
    # Fills a square opening down to a round one.
    pts=[];polys=[]
    for i in range(n):
        a=tau*(i+.5)/n;s=half/max(abs(cos(a)),abs(sin(a)))
        for q in (r,s):
            for z in (z0,z1):pts.append((x+q*cos(a),y+q*sin(a),z))
    for i in range(n):
        a=4*i;b=4*((i+1)%n)
        polys+=[(a,b,b+2,a+2),(a+1,a+3,b+3,b+1),(a,a+1,b+1,b),(a+2,b+2,b+3,a+3)]
    part(pts,polys,c,.03)
def disc(x,y,z,r,c,n=20,face=1):
    # One-sided glass: amber from the lane, clear from indoors.
    pts=[(x+r*cos(tau*i/n),y+r*sin(tau*i/n),z) for i in range(n)];part(pts,[tuple(range(n))],c,0)
def books(x0,x1,y,z,facing=1,depth=.2):
    x=x0
    while x<x1-.05:
        w=U(.032,.075);h=U(.2,.31);lean=U(-.03,.03) if U(0,1)>.82 else 0
        if U(0,1)<.1:x+=U(.05,.12);continue
        c=pick([0x9e4753,0x3d6f73,0x7c6a35,0x5b4778,0x8b5a37,0x46603f,0xb0803f,0x35455f])
        plank((x+w/2,y,z),(x+w/2+lean,y+h,z),w*.94,depth*U(.8,1),c,.06)
        for k in (.18,.8):block(x+w*.06,y+h*k,z+facing*depth*.42-.012,x+w*.94,y+h*k+.013,z+facing*depth*.42+.024,brass)
        x+=w+.003
def jar(x,y,z,r,c,cork=wood):
    rings(x,y,z,[(0,r*.8),(r*.25,r),(r*1.35,r),(r*1.75,r*.55),(r*2.05,r*.5)],c,9)
    post(x,y+r*2.03,z,r*.34,r*.46,cork,n=8)
def candle(x,y,z,h=.16,plate=True):
    if plate:
        rings(x,y,z,[(0,.045),(.012,.085),(.028,.09)],brass,10)
    post(x,y+.015,z,h,.028,cream,.025,8);rod((x,y+h,z),(x,y+h+.035,z),.005,ink,n=5)
def barrel(x,y,z,r,h):
    rings(x,y,z,[(0,r*.82),(h*.3,r*.98),(h*.7,r*.98),(h,r*.82)],wood,14,1,.01)
    for q in (.14,.84):rings(x,y,z,[(h*q-.03,r*.93),(h*q+.03,r*.95)],iron,14)
def frame(axis,at,u,v,w,h,c,t=.09,d=.12):
    for s in (-1,1):
        if axis=='x':
            block(at-d,v-h/2-t,u+s*(w/2+t/2)-t/2,at+d,v+h/2+t,u+s*(w/2+t/2)+t/2,c);block(at-d,v+s*(h/2+t/2)-t/2,u-w/2,at+d,v+s*(h/2+t/2)+t/2,u+w/2,c)
        else:
            block(u+s*(w/2+t/2)-t/2,v-h/2-t,at-d,u+s*(w/2+t/2)+t/2,v+h/2+t,at+d,c);block(u-w/2,v+s*(h/2+t/2)-t/2,at-d,u+w/2,v+s*(h/2+t/2)+t/2,at+d,c)

# ---- The shell -------------------------------------------------------------------------------
RX,RY,WZ,WY=2.97,2.36,1.89,2.2       # Round windows front and back, square ones on the sides.
sky0,sky1,skz0,skz1=1.95,2.85,-2.92,-1.58
roof=lambda x:7.2-.584*abs(x)
def boards(axis,s):
    for j in range(18):
        u=(j-8.5)*.54;spans=[(-.255,4.295)]
        if axis=='z':
            if abs(abs(u)-RX)<.6:spans=[(-.255,RY-.81),(RY+.81,4.295)]
            elif s>0 and abs(u)<1:spans=[(3.02,4.295)]
        elif abs(abs(u)-WZ)<.6:spans=[(-.255,WY-.785),(WY+.785,4.295)]
        for a,b in spans:
            if axis=='z':board(u,(a+b)/2,4.75*s,.539,b-a,.32,shade(wood,U(.71,1)))
            else:board(s*4.74,(a+b)/2,u,.31,b-a,.539,shade(wood,U(.72,1)))
for s in (-1,1):
    boards('z',s);boards('x',s)
    for j in range(4):
        x=(j-1.5)*3.08
        post(x,0,4.98*s,4.65,.22,bark)
        # Side posts stand clear of the windows.
        post(s*4.98,0,x if abs(x)>3 else x*.42,4.65,.22,bark)
    for j in range(23):
        z=(j-11)*.5;c=pick([0x435237,0x5d683e,0x546133])
        end=3.81+U(-.14,.14)
        def course(x0,x1):
            slope=(end-7.242)/(5.74+.068)
            plank((s*x0,7.242+slope*(x0+.068),z),(s*x1,7.242+slope*(x1+.068),z),.372,.487,c)
        if s>0 and skz0-.2<z<skz1+.2:course(-.068,sky0-.05);course(sky1+.05,5.74)
        else:course(-.068,5.74)
        rod((s*5.65,3.9,z),(s*5.71,U(2.97,3.81),z),.19,moss,.013,6)
    for j in range(5):
        half=4.9-j*.94;y=4.37+.56*j
        spans=[(-half,half)]
        if s<0 and j in (1,2):spans=[(-half,-.58),(.58,half)]
        for a,b in spans:plank((a,y,s*4.73),(b,y,s*4.73),.58,.34,wood)
    for k in (-1,1):
        plank((0,7.3,k*5.57),(s*5.94,3.85,k*5.57),.39,.38,bark)
        x=s*RX;z=4.92*k
        roundel(x,RY,z-.05*k,z+.10*k,.75,.86,bark)
        band((x,RY,z+.10*k),.80,.07,iron,20,'xy')
        disc(x,RY,z-.02*k,.77,pane)
        board(x,RY,z+.06*k,.09,1.52,.08,bark);board(x,RY,z+.06*k,1.52,.09,.08,bark)
    for z in (-WZ,WZ):
        frame('x',s*4.92,z,WY,1.45,1.5,bark,.11,.10)
        part([(s*4.90,WY-.75,z-.73),(s*4.90,WY+.75,z-.73),(s*4.90,WY+.75,z+.73),(s*4.90,WY-.75,z+.73)],[(0,1,2,3)],pane,0)
        board(s*4.97,WY,z,.08,1.5,.09,bark);board(s*4.97,WY,z,.08,.09,1.45,bark)
        # Window boxes.
        block(s*5.0-.02,1.18,z-.72,s*5.0+s*.34,1.42,z+.72,wood)
        for q in range(5):sprig(s*5.18,1.38,z-.56+.28*q,U(.16,.26))
    for j in range(9):
        z=(j-4)*1.14
        plank((s*4.68,3.57,z),(s*5.66,4,z),.154,.185,bark);sprig(5.36*s,4.18,z,.54)
    if s<0:board(0,.19,4.94*s,10.04,.21,.26,bark)
    else:
        for q in (-1,1):block(q*1.12 if q>0 else -5.02,.085,4.81,5.02 if q>0 else -1.12,.295,5.07,bark)
    board(0,3.62,4.94*s,10.04,.21,.26,bark)
    plank((s*1.22,3.12,5.02),(s*1.22,.01,5.02),.24,.30,bark)
plank((-1.34,3.1,5.02),(1.34,3.1,5.02),.24,.32,bark)
# A round gable window over the beds, and a star over the front door.
roundel(0,5.21,-4.98,-4.52,.5,.585,bark,20);disc(0,5.21,-4.9,.5,pane)
board(0,5.21,-4.93,.06,1,.06,bark);board(0,5.21,-4.93,1,.06,.06,bark)
star(0,5.2,4.98,.52,brass,8)
for i in range(4):board(0,.41-i*.13,5.39+i*.43,2.68,.24,.48,wood)
lamp(1.62,2.68,5.5,1.39);plank((1.62,3.54,4.68),(1.62,3.54,5.65),.18,.19,bark)
# Skylight frame, laid along the slope.
for x in (sky0-.05,sky1+.05):plank((x,roof(x)-.02,skz0-.1),(x,roof(x)-.02,skz1+.1),.16,.74,bark)
for z in (skz0,skz1):plank((sky0,roof(sky0)-.02,z),(sky1,roof(sky1)-.02,z),.74,.14,bark)
# Chimney stack, in rough courses.
for k in range(9):
    y=4.5+k*.42
    for a in range(2):
        for b in range(3):
            x=-4.38+a*.44+(.03 if k%2 else -.03);z=-.40+b*.40
            block(x-.225,y,z-.205,x+.225,y+.425,z+.205,shade(slate,U(.8,1.14)))
block(-4.72,8.22,-.72,-3.62,8.4,.72,dark)
for z in (-.3,.3):post(-4.17,8.38,z,.36,.17,0x8a5144,.14,9)
finish('Lodge')

# ---- Rooms: floors, plaster, timber, loft and stairs ------------------------------------------
wins=[(s*RX-.80,s*RX+.80,RY-.80,RY+.80) for s in (-1,1)];side=[(s*WZ-.725,s*WZ+.725,WY-.75,WY+.75) for s in (-1,1)]
for s in (-1,1):
    sheet('z',4.46 if s>0 else -4.60,.14,-4.6,4.6,FL-.1,4.3,wins+([(-1.08,1.08,0,3.0)] if s>0 else []),plaster)
    sheet('x',4.46 if s>0 else -4.60,.14,-4.46,4.46,FL-.1,4.3,side,plaster)
    for x in (-RX,RX):
        roundel(x,RY,s*4.44,s*4.90,.75,.81,shade(oak,.9))
        board(x,RY,s*4.6,.06,1.5,.05,bark);board(x,RY,s*4.6,1.5,.06,.05,bark)
    for z in (-WZ,WZ):
        # Reveals join the two skins of wall.
        for k in (-1,1):
            block(min(s*4.42,s*4.9),WY-.75,z+k*.755-.03,max(s*4.42,s*4.9),WY+.75,z+k*.755+.03,oak);block(min(s*4.36,s*4.9),WY+k*.78-.03,z-.79,max(s*4.36,s*4.9),WY+k*.78+.03,z+.79,oak)
        board(s*4.6,WY,z,.05,1.5,.06,bark);board(s*4.6,WY,z,.05,.06,1.45,bark)
    # Posts, a rail at sill height and a wainscot of short boards.
    for x in (-4.42,-1.55,1.55,4.42):block(x-.11,FL,s*4.42-.07,x+.11,4.25,s*4.42+.07,bark)
    for z in (-4.42,-.95 if s>0 else -1.3,.95 if s>0 else 1.3,4.42):block(s*4.42-.07,FL,z-.11,s*4.42+.07,4.25,z+.11,bark)
    for x0,x1 in ([(-4.4,-1.1),(1.1,4.4)] if s>0 else [(-4.4,4.4)]):
        block(x0,1.32,s*4.44-.05,x1,1.41,s*4.44+.05,oak)
        n=round((x1-x0)/.3)
        for i in range(n):
            a=x0+(x1-x0)*i/n;block(a+.006,FL,s*4.445-.025,a+(x1-x0)/n-.006,1.32,s*4.445+.025,shade(wood,U(.8,1.05)))
    n=29
    for i in range(n):
        a=-4.4+8.8*i/n;block(s*4.445-.025,FL,a+.006,s*4.445+.025,1.32,a+8.8/n-.006,shade(wood,U(.8,1.05)))
    block(s*4.44-.05,1.32,-4.4,s*4.44+.05,1.41,4.4,oak)
    # Lining boards under the roof, with rafters.
    for i in range(9):
        a,b=i*.555,(i+1)*.555+.02;y0,y1=roof(a)-.36,roof(b)-.36
        spans=[(-4.6,4.6)]
        if s>0 and b>sky0+.02 and a<sky1-.02:spans=[(-4.6,skz0),(skz1,4.6)]
        for z0,z1 in spans:
            part([(s*x,y+dy,z) for x,y in ((a,y0),(b,y1)) for dy in (0,.05) for z in (z0,z1)],
                [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],shade(0x7d5546,U(.8,1.06)),.02)
    for z in (-4.45,-3.2,-1.3,0,1.5,3,4.45):
        plank((0,roof(0)-.42,z),(s*4.6,roof(4.6)-.42,z),.15,.17,bark)
plank((0,6.86,-4.6),(0,6.86,4.6),.24,.24,bark)
for z in (0,3):plank((-3.1,5.2,z),(3.1,5.2,z),.2,.2,bark)
# Floors.
for i in range(23):
    z=-4.6+i*.4;cut=U(-2.5,2.5)
    for a,b in ((-4.6,cut),(cut,4.6)):block(a+.004,FL-.12,z+.004,b-.004,FL,z+.396,shade(floorb,U(.78,1.06)))
block(-1.08,FL-.12,4.6,1.08,FL,5.16,shade(oak,.9))
for i in range(10):
    z=-4.5+i*.41;block(-4.5,LF-.08,z+.004,4.5,LF,z+.406,shade(floorb,U(.82,1.1)))
for x in (-4,-2.8,-1.6,-.4,.8,2,3.2,4.2):block(x-.07,LF-.26,-4.5,x+.07,LF-.08,-.42,bark)
block(-4.5,LF-.34,-.52,4.5,LF+.02,-.36,oak)
for x in (-2.6,1.32):block(x-.1,FL,-.55,x+.1,LF-.3,-.35,bark)
# Loft rail, with a gap for the stairs.
for a,b in ((-3.4,1.42),(2.98,3.4)):
    block(a,LF+.86,-.47,b,LF+.95,-.39,oak)
    n=max(2,round((b-a)/.26))
    for i in range(n+1):
        x=a+.03+(b-a-.06)*i/n;block(x-.025,LF,-.455,x+.025,LF+.87,-.405,wood)
for s in (-1,1):
    # Knee walls close the low eaves.
    block(s*3.02-.04,LF,-4.5,s*3.02+.04,roof(3.02)-.2,-.5,shade(wood,.9))
# Stairs.
for i in range(13):
    t=(i+1)/13;y=FL+(LF-FL)*t;z=2.9-3.3*(i+.5)/13
    block(1.55,y-.07,z-.15,2.85,y,z+.15,shade(oak,U(.86,1.05)))
for x in (1.5,2.9):
    plank((x,FL-.03,3.02),(x,LF-.12,-.42),.26,.09,wood)
    for i in range(8):
        t=(i+.5)/8;y=FL+3*t;z=2.9-3.3*t;block(x-.025,y,z-.025,x+.025,y+.9,z+.025,wood)
    plank((x,FL+.92,2.98),(x,LF+.92,-.42),.09,.1,oak)
    block(x-.07,FL,2.92,x+.07,FL+1.16,3.06,bark);bulb((x,FL+1.23,2.99),.09,brass,8)
# The hidden room: a partition behind the bookcases, open where the middle case swings.
block(1.12,FL,-4.5,1.22,LF-.26,-3.4,shade(plaster,.86));block(1.12,FL,-3.46,2.3,LF-.26,-3.4,shade(plaster,.86))
block(3.4,FL,-3.46,4.5,LF-.26,-3.4,shade(plaster,.86));block(2.3,2.86,-3.46,3.4,LF-.26,-3.4,shade(plaster,.86))
finish('Rooms')

# ---- Furniture that stays put ------------------------------------------------------------------
# Hearth.
for s in (-1,1):
    for k in range(5):
        for a in range(2):
            block(-4.5+a*.4,FL+k*.3,s*.92-.26,-4.1+a*.4+.02,FL+k*.3+.295,s*.92+.26,shade(slate,U(.8,1.16)))
block(-4.5,FL,-.68,-4.32,2.0,.68,soot);block(-4.5,FL,-.68,-3.55,FL+.07,.68,0x4a3d48)
block(-4.5,2.0,-1.22,-3.6,2.13,1.22,bark);block(-4.5,1.86,-1.12,-3.7,2.0,1.12,shade(slate,.9))
for k in range(7):
    y=2.13+k*.38;w=1.05-.07*k
    for b in range(4):block(-4.5,y,-w+b*w/2,-3.88+.02*(k%2),y+.375,-w+(b+1)*w/2,shade(slate,U(.78,1.12)))
# Three logs on a bed of coals. lighting.py knows where the logs lie, so flames pass behind them.
char=0xf3b2722
for a,b,r in (((-4.08,.70,-.46),(-4.02,.71,.46),.085),((-3.84,.70,-.43),(-3.88,.70,.45),.075),((-4.00,.86,-.36),(-3.91,.84,.40),.070)):
    path=[V(a).lerp(V(b),k/6) for k in range(7)]
    sweep(path,[r*U(.90,1.06) for _ in path],char,9,.05)
for i in range(74):
    r=U(.026,.058);bulb((-3.94+U(-.25,.27),FL+.075+U(0,.05),U(-.46,.46)),(r,r*.72,r),pick([char,0xf4a2f28,0xf2c2026]),6)
for i in range(12):
    r=U(.02,.05);bulb((-3.93+U(-.27,.27),FL+.075,U(-.56,.56)),(r,r*.4,r),pick([0x6b6068,0x574d58]),6)
for z in (-.42,.42):plank((-4.2,FL+.1,z),(-3.68,FL+.1,z),.04,.05,iron)
for z in (-.42,.42):post(-3.68,FL+.07,z,.3,.025,iron);
star(-4.0,1.70,1.19,.001+.12,brass,6)
rod((-3.6,FL,1.42),(-4.1,1.6,1.32),.018,iron);rod((-3.75,FL,1.5),(-4.2,1.55,1.36),.022,wood)
# On the mantel: portrait, candlestick, a tin moon, a toadstool in a pot.
block(-3.87,2.13,.08,-3.81,2.79,.62,brass);block(-3.83,2.18,.13,-3.80,2.74,.57,blue)
bulb((-3.795,2.50,.35),(.014,.10,.085),0x9c8aa8,10);rod((-3.795,2.57,.35),(-3.79,2.70,.38),.10,ink,.01,7);bulb((-3.795,2.30,.35),(.014,.11,.15),cloth2,9)
for q in (-.032,.032):bulb((-3.78,2.51,.35+q),(.008,.014,.012),amber,5)
bulb((-3.785,2.26,.22),(.014,.055,.06),oak,8);bulb((-3.78,2.30,.22),(.012,.028,.035),0x1fff1b7,8)
post(-3.75,2.13,-.95,.1,.08,0x8a5144,.10,9);fungus(-3.75,2.22,-.95,.1,0xcc4631)
candle(-3.75,2.13,-.55,.2)
for i in range(9):
    a=i*.35-1.4;bulb((-3.80,2.33+.14*sin(a),-.16+.14*cos(a)),.028,0xd9c89a,6)
# Rugs.
def rug(x,z,r,cs):
    for i,c in enumerate(cs):
        # part() nudges wide pieces up or down. Undo that here, or the rings sink into each other.
        wide=2*r*(1-i*.17);nudge=min(.009,wide*.004)*sin(2.09+len(verts)*18.113) if wide>1.5 else 0
        rings(x,FL+.006+i*.006-nudge,z,[(0,r*(1-i*.17)),(.010,r*(1-i*.17)-.02)],c,28,1,.01)
rug(-.95,.35,1.55,[0x6b3950,0xcf9a55,0x2f6a72,0xd8b884,0x6b3950])
rings(-3.1,FL+.004,-.02,[(0,.62),(.014,.6)],0x9c5a3c,20,1.6)
rug(3.45,-1.9,.82,[0x46603f,0xb98f4a,0x46603f])
for i in range(9):block(-.8+i*.178,FL,3.78,-.8+i*.178+.17,FL+.022,4.42,shade(rope,U(.75,1)))
# Round table with supper abandoned.
rings(-.95,1.24,.35,[(-.06,.78),(-.02,.82),(0,.80)],oak,20)
post(-.95,FL+.1,.35,.68,.09,wood,.13,9)
for i in range(3):
    a=i*tau/3+.5;plank((-.95,FL+.22,.35),(-.95+.55*cos(a),FL+.03,.35+.55*sin(a)),.09,.1,bark)
for x,z in ((-.95,1.0),(-.5,-.05),(-1.45,.1)):
    rings(x,1.24,z,[(0,.09),(.025,.15),(.03,.13)],0x7f93a8,14)
rings(-.95,1.265,1.0,[(0,.06),(.05,.10),(.055,.02)],0xc06a3a,12);rings(-1.45,1.265,.1,[(0,.06),(.05,.10),(.055,.02)],0xc06a3a,12)
for x,z in ((-1.35,.72),(-.28,.28)):
    rings(x,1.24,z,[(0,.045),(.03,.055),(.11,.06),(.112,.045)],0xb8674a,9);band((x+.075,1.30,z),.03,.01,0xb8674a,7,'xy')
rings(-1.0,1.24,-.12,[(0,.1),(.05,.15),(.09,.1)],0xc58b4e,11,.7)
for x in (-1.05,-.95,-.85):candle(x,1.24 if x!=-.95 else 1.24,.35,.2 if x!=-.95 else .3)
# Stools.
for z in (1.5,-.8):
    rings(-.95,FL+.56,z,[(-.05,.22),(0,.24),(.02,.22)],oak,12)
    for i in range(3):
        a=i*tau/3+.4;rod((-.95+.12*cos(a),FL+.53,z+.12*sin(a)),(-.95+.22*cos(a),FL,z+.22*sin(a)),.035,wood)
def armchair(x,z,yaw,c):
    def at(a,b,d):return (x+a*cos(yaw)+d*sin(yaw),b,z-a*sin(yaw)+d*cos(yaw))
    def pad(a0,b0,d0,a1,b1,d1,k):
        part([at(a,b,d) for a in (a0,a1) for b in (b0,b1) for d in (d0,d1)],[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],k)
    pad(-.42,FL+.14,-.4,.42,FL+.36,.42,shade(c,.8));pad(-.29,FL+.36,-.26,.29,FL+.50,.44,shade(c,1.12))
    pad(-.42,FL+.3,-.46,.42,FL+1.24,-.24,c);pad(-.34,FL+.52,-.25,.34,FL+1.14,-.17,shade(c,1.1))
    for s in (-1,1):
        pad(s*.43-.09,FL+.14,-.4,s*.43+.09,FL+.68,.42,shade(c,.92));rod(at(s*.43,FL+.7,-.4),at(s*.43,FL+.7,.43),.105,shade(c,1.05),n=9)
        rod(at(s*.36,FL+.15,.34),at(s*.38,FL,.38),.05,bark);rod(at(s*.36,FL+.15,-.36),at(s*.38,FL,-.4),.05,bark)
    pad(-.15,FL+.505,-.12,.17,FL+.62,-.02,rag)
armchair(-2.75,1.95,pi*1.18,cloth1);armchair(3.6,-1.85,-pi*.62,cloth0)
# Brewing corner. The pot stands on a ring of stones over its own coals.
for i in range(9):
    a=tau*i/9;stone(-3.3+.5*cos(a),FL+.05,3.3+.5*sin(a),.15)
for i in range(9):bulb((-3.3+U(-.28,.28),FL+.08,3.3+U(-.28,.28)),U(.05,.1),0xf3b2722,6)
rings(-3.3,FL+.24,3.3,[(0,.2),(.1,.38),(.3,.49),(.52,.46),(.62,.38),(.66,.45),(.70,.45),(.70,.38),(.58,.35),(.56,.02)],0x3a3140,18)
for s in (-1,1):band((-3.3,FL+.72,3.3+s*.50),.07,.018,brass,9,'xy')
for i in range(3):
    a=tau*i/3+.4;rod((-3.3+.36*cos(a),FL+.4,3.3+.36*sin(a)),(-3.3+.48*cos(a),FL+.02,3.3+.48*sin(a)),.045,0x3a3140)
for y in (1.66,2.28):
    block(-4.44,y-.05,3.02,-4.12,y,4.4,oak)
    for z in (3.12,4.3):plank((-4.44,y-.3,z),(-4.18,y-.05,z),.05,.05,bark)
for i,(z,r,c) in enumerate([(3.12,.075,0x1c06ce8),(3.32,.10,0x4f7a5a),(4.02,.085,0x18fe6c8),(4.22,.07,0xb0803f)]):jar(-4.28,1.66,z,r,c)
for i in range(6):jar(-4.28,2.28,3.12+i*.22,U(.06,.095),pick([0x1ffa04a,0x3d6f73,0x5b4778,0x1e07adf,0x9cc9b7,0x8a5144]))
# Coal scuttle of witchstone and a mop, ready.
barrel(-4.05,FL,2.62,.22,.42)
for i in range(6):
    x,z=-4.05+U(-.12,.12),2.62+U(-.12,.12);rings(x,FL+.36,z,[(0,.03),(.06,.06),(.17,.005)],purple,5)
rod((-2.3,FL,4.3),(-2.15,2.0,4.4),.022,oak);rings(-2.3,FL,4.3,[(0,.13),(.09,.10),(.2,.03)],0xd8cdbb,9,1,.12)
# Hat pegs. Two hats are out in the night on their witches; the third peg has been bare a while.
block(-1.42+.0,2.42,4.40,-1.08,2.42+.01,4.41,bark)
block(-2.42,2.58,4.36,-1.16,2.70,4.44,oak)
for x in (-2.2,-1.8,-1.4):rod((x,2.63,4.38),(x,2.69,4.22),.022,brass)
rings(-2.2,2.30,4.27,[(-.55,.20),(-.1,.13),(.32,.04)],cloth0,9,.5,.05)
for x in (-2.2,-1.78):
    for s in (-.06,.06):sweep([(x+s,FL+.3,4.27),(x+s,FL+.08,4.27),(x+s,FL+.06,4.12)],[.055,.055,.045],dark,8)
# Workbench under the east window, with the scene of the crime worked out in models.
block(3.72,1.32,.78,4.46,1.40,3.02,oak)
for z in (.9,2.9):
    for x in (3.82,4.36):block(x-.05,FL,z-.05,x+.05,1.32,z+.05,wood)
block(3.8,.86,.88,4.42,.91,2.92,wood)
for i in range(3):barrel(4.1,.91,1.2+i*.62,.17,.3)
rings(4.0,1.40,1.85,[(0,.10),(.13,.13),(.13,.105),(.05,.08)],oak,12);bulb((4.0,1.52,1.85),.075,0x1fff1b7,10)
for z in (1.62,2.08):rod((4.0,1.40,z),(4.0,1.52,z),.03,cloth0 if z<1.8 else cloth1,.012,7);rod((4.0,1.51,z),(4.0,1.58,z),.045,ink,.004,7)
sweep([(4.0,1.5,1.66),(4.0,1.60,1.75),(4.0,1.57,1.80)],[.006]*3,rope,5);sweep([(4.0,1.5,2.04),(4.0,1.60,1.95),(4.0,1.57,1.90)],[.006]*3,rope,5)
for i in range(4):sweep([(4.15+.10*cos(a),1.42+i*.028,2.62+.10*sin(a)) for a in [tau*k/12 for k in range(13)]],[.017]*13,rope,6)
rod((3.85,1.42,2.35),(4.1,1.42,2.28),.018,wood);block(4.08,1.40,2.21,4.16,1.46,2.36,iron)
candle(4.3,1.40,1.0,.22)
# Sideboard with the music box stand and mementos.
block(2.32,FL+.06,4.02,4.40,FL+.86,4.44,shade(wood,.95));block(2.26,FL+.86,3.97,4.42,FL+.93,4.46,oak)
for i in range(4):
    x=2.42+i*.49;block(x,FL+.16,3.99,x+.44,FL+.78,4.03,oak);bulb((x+.38,FL+.5,3.98),.022,brass,6)
rings(3.0,FL+.93,4.2,[(0,.19),(.05,.20),(.13,.20),(.15,.18)],0x5b2f4a,16);band((3.0,FL+1.0,4.2),.203,.012,brass,18)
jar(3.75,FL+.93,4.22,.09,0x1ffdc87);rings(4.1,FL+.93,4.2,[(0,.07),(.1,.09),(.18,.05)],0x3d6f73,10)
for i in range(6):leafblade((4.1,FL+1.1,4.2),(4.1+.18*cos(i*2.4),FL+1.42+U(0,.2),4.2+.16*sin(i*2.4)),.05,pick([leaf,moss]))
candle(2.5,FL+.93,4.2,.18)
# Kitchen.
block(-4.44,FL+.06,-4.44,-1.24,FL+.84,-3.88,shade(wood,.92));block(-4.46,FL+.84,-4.46,-1.18,FL+.91,-3.80,oak)
for i in range(6):
    x=-4.34+i*.52;block(x,FL+.14,-3.89,x+.46,FL+.76,-3.85,shade(oak,.92));bulb((x+.40,FL+.45,-3.83),.022,brass,6)
rings(-3.0,FL+.915,-4.12,[(0,.30),(.05,.32),(.052,.27),(.012,.2)],0x9fb0bd,18,.7)
sweep([(-3.0,FL+.92,-4.4),(-3.0,FL+1.22,-4.4),(-3.0,FL+1.28,-4.28),(-3.0,FL+1.2,-4.2)],[.025]*4,brass,7)
rings(-3.95,FL+.91,-4.12,[(0,.13),(.12,.17),(.2,.13),(.23,.03)],iron,12);sweep([(-4.08,FL+1.03,-4.12),(-3.95,FL+1.32,-4.12),(-3.82,FL+1.03,-4.12)],[.014]*3,brass,6)
block(-2.36,FL+.91,-4.2,-1.96,FL+.94,-3.9,shade(oak,1.1))
for x,z in ((-2.24,-4.05),(-2.1,-4.1)):rings(x,FL+.94,z,[(0,.05),(.05,.07),(.10,.02)],pick([0xd98946,0xb9c26a]),8)
for i in range(3):jar(-1.42+.0*i,FL+.91,-4.3+.18*i,.07,pick([0x8a5144,0x7f93a8,0xb0803f]))
for i in range(7):
    x=-4.1+i*.30
    if abs(x+RX)<.9:continue
    jar(x,1.0,-4.2,.05,oak)
rod((-4.4,3.02,-3.55),(-1.2,3.02,-3.55),.025,iron)
for i in range(8):
    x=-4.15+i*.39
    if i%3==1:
        rings(x,2.58,-3.55,[(0,.14),(.03,.15),(.09,.15)],iron,12);rod((x,2.66,-3.55),(x,3.0,-3.55),.012,iron)
    else:
        for k in range(6):leafblade((x,2.96,-3.55),(x+U(-.12,.12),2.62+U(-.1,.08),-3.55+U(-.1,.1)),.04,pick([leaf,moss,0x8a6fa8,0xb98f4a]))
# Crooked grandfather clock. Face, hands and pendulum are separate.
block(.2,FL,-4.44,.8,FL+.42,-4.02,dark)
for s in (-1,1):block(.5+s*.22-.04,FL+.42,-4.44,.5+s*.22+.04,FL+1.5,-4.06,dark)
block(.28,FL+.42,-4.45,.72,FL+1.5,-4.40,0x3a2333)
block(.18,FL+1.5,-4.44,.82,FL+2.12,-4.04,dark)
plank((.14,FL+2.16,-4.24),(.52,FL+2.42,-4.24),.44,.08,bark,.1,pi/2);plank((.86,FL+2.16,-4.24),(.48,FL+2.42,-4.24),.44,.08,bark,.1,pi/2)
rings_=[(.5+.24*cos(tau*i/20),FL+1.82+.24*sin(tau*i/20)) for i in range(20)]
part([(x,y,-4.02) for x,y in rings_]+[(x,y,-4.05) for x,y in rings_],[tuple(range(20)),tuple(range(39,19,-1))]+[(i,(i+1)%20,(i+1)%20+20,i+20) for i in range(20)],0x1ffe2a8,0)
band((.5,FL+1.82,-4.02),.25,.022,brass,20,'xy')
for i in range(12):
    a=tau*i/12;block(.5+.2*sin(a)-.008,FL+1.82+.2*cos(a)-.014,-4.02,.5+.2*sin(a)+.008,FL+1.82+.2*cos(a)+.014,-4.008,ink)
# Fixed bookcases either side of the crooked one.
def bookcase(x0,x1,z=-3.4):
    block(x0,FL,z,x1,2.86,z+.03,bark)
    for x in (x0,x1-.045):block(x,FL,z,x+.045,2.86,z+.34,wood)
    for i in range(6):
        y=FL+.06+i*.455;block(x0,y-.04 if i else FL,z,x1,y,z+.34,oak)
        if i<5:books(x0+.06,x1-.06,y,z+.17)
bookcase(1.22,2.28);bookcase(3.42,4.44)
# Orrery stand, telescope tripod.
post(4.1,FL,-.35,.86,.045,wood,.035,9);rings(4.1,FL,-.35,[(0,.26),(.04,.24),(.09,.06)],bark,12);rings(4.1,FL+.84,-.35,[(0,.05),(.03,.24),(.06,.25)],oak,16)
for i in range(3):
    a=tau*i/3+.3;rod((1.75,LF+1.05,-2.25),(1.75+.32*cos(a),LF,-2.25+.32*sin(a)),.03,wood)
rings(1.75,LF+1.0,-2.25,[(0,.05),(.05,.08),(.14,.07)],brass,10)
# Under the stairs: cider, an old broom, a sack of acorns nobody mentions.
barrel(2.2,FL,1.55,.32,.72);barrel(2.45,FL,.95,.26,.6)
rings(1.95,FL,1.0,[(0,.2),(.2,.25),(.4,.17),(.46,.2)],0xa88a62,10,1,.05)
for i in range(6):bulb((1.95+U(-.1,.1),FL+.44,1.0+U(-.1,.1)),(.04,.05,.04),0x8b5a37,7)
# Lanterns: over the door, the kitchen, the reading chair and the beds.
for x,y,z,top in ((0,4.35,3,5.15),(-2.8,2.72,-2.5,3.3),(2.7,2.72,-1.75,3.3),(-.7,5.55,-1.3,6.5)):
    lamp(x,y,z,.8);rod((x,y+.44,z),(x,top,z),.012,iron,n=5)
# Loft: three beds. The third is still made.
def bed(x,c,made):
    for z in (-4.42,-2.46):
        for s in (-1,1):block(x+s*.40-.04,LF,z-.04,x+s*.40+.04,LF+(1.0 if z<-4 else .62),z+.04,bark)
        block(x-.4,LF+.3,z-.025,x+.4,LF+(.92 if z<-4 else .54),z+.025,wood)
    block(x-.40,LF+.2,-4.4,x+.40,LF+.34,-2.48,wood);block(x-.38,LF+.34,-4.38,x+.38,LF+.50,-2.5,cream&0xffffff)
    bulb((x,LF+.55,-4.1),(.29,.09,.18),0xe9dcc8,10)
    if made:
        block(x-.41,LF+.40,-3.8,x+.41,LF+.565,-2.49,c)
        for i in range(4):
            for k in range(3):block(x-.39+i*.2,LF+.566,-3.7+k*.4,x-.39+i*.2+.17,LF+.575,-3.7+k*.4+.34,pick([cloth2,rope,0x8b5a37,moss]))
    else:
        # Kicked off in a hurry.
        block(x-.41,LF+.40,-3.45,x+.41,LF+.555,-2.49,c)
        nx,nz,k=9,12,U(0,6)
        pts=[(x+(i/(nx-1)-.5)*.86,LF+(.60+.035*sin(k+i*.9+j*.7)+.03*sin(k*2+j*1.5-i*.5))*(1 if 0<i<nx-1 else .84),-3.72+j*.112+.05*sin(k+i*.8)) for j in range(nz) for i in range(nx)]
        part(pts,[(j*nx+i,(j+1)*nx+i,(j+1)*nx+i+1,j*nx+i+1) for j in range(nz-1) for i in range(nx-1)],c,.10)
bed(-2.35,cloth0,False);bed(-1.1,cloth1,False);bed(.15,cloth2,True)
rug(-.6,-1.6,.85,[0x5b4778,0xcf9a55,0x5b4778])
# A trunk, its lid elsewhere, and what was left on the closet table.
def tray(x,z,w,d,y,h,c):
    block(x-w,y,z-d,x+w,y+.05,z+d,c)
    for s in (-1,1):block(x+s*w-.03,y,z-d,x+s*w+.03,y+h,z+d,c);block(x-w,y,z+s*d-.03,x+w,y+h,z+s*d+.03,c)
tray(2.0,-4.05,.44,.30,LF,.42,wood)
for s in (-1,1):
    block(2+s*.3-.03,LF,-3.735,2+s*.3+.03,LF+.42,-3.71,iron)
block(1.62,LF+.05,-4.3,2.38,LF+.38,-3.8,rag);block(1.7,LF+.38,-4.28,2.3,LF+.43,-3.84,shade(cream&0xffffff,.8))
block(3.94,FL+.80,-4.44,4.44,FL+.86,-3.44,oak)
for z in (-4.36,-3.54):block(3.98,FL,z-.04,4.06,FL+.8,z+.04,wood)
rings(4.2,FL+.86,-4.22,[(0,.10),(.04,.14),(.24,.14),(.3,.09),(.34,.09)],0x1cfe6ff,12);post(4.2,FL+1.2,-4.22,.06,.085,wood)
rod((1.62,2.55,-4.42),(1.62,2.6,-4.26),.022,brass)
rings(1.62,2.32,-4.22,[(0,.30),(.02,.32),(.07,.17),(.30,.10),(.52,.03,.07),(.60,.004,.13)],0x8a4a34,13,.72,.04)
bulb((1.72,2.45,-4.02),(.045,.055,.045),0xb77946,8);rings(1.72,2.48,-4.02,[(0,.055),(.03,.045),(.05,.01)],wood,8)
for i in range(4):block(1.95+i*.02,FL+i*.09,-4.4,2.6-i*.03,FL+i*.09+.085,-4.0,pick([0x9e4753,0x3d6f73,0x7c6a35,0x5b4778]))
finish('Parlour')

# ---- Moving parts --------------------------------------------------------------------------------
for s,name in ((-1,'DoorL'),(1,'DoorR')):
    # Hinge at the origin. The leaf runs toward the other.
    for j in range(4):
        x=-s*(.13+j*.262);top=2.50
        board(x,top/2+.02,0,.255,top,.12,dark if j%2 else bark)
    for y in (.45,1.9):plank((-s*.02,y,.075),(-s*.8,y,.075),.09,.03,iron);plank((-s*.02,y,-.075),(-s*.8,y,-.075),.09,.03,iron)
    for k in (-1,1):band((-s*.92,1.22,.1*k),.075,.022,brass,10,'xy')
    finish(name)
# Hinged at its front left edge, so it swings clear of its neighbour.
block(0,FL,-.37,1.1,2.84,-.34,bark)
for x in (0,1.055):block(x,FL,-.34,x+.045,2.84,0,wood)
for i in range(6):
    y=FL+.06+i*.455;block(0,y-.04 if i else FL,-.34,1.1,y if i<5 else 2.84,0,oak)
    if i==3:books(.06,.26,y,-.17);books(.40,1.04,y,-.17)
    elif i<5:books(.06,1.04,y,-.17)
finish('Bookcase')
plank((0,0,0),(.045,.34,.10),.075,.21,0x1d978ff&0xffffff,.06);star(.03,.2,.17,.035,brass,5);finish('Crookbook')
block(-.47,0,0,.47,.05,.63,oak)
for s in (-1,1):block(s*.3-.03,.045,0,s*.3+.03,.075,.66,iron)
block(-.05,-.08,.62,.05,.05,.66,brass);finish('Lid')
rod((0,-.03,0),(0,.13,0),.012,ink,.004,5);bulb((0,0,0),.016,brass,6);finish('HandH')
rod((0,-.04,0),(0,.19,0),.008,ink,.003,5);finish('HandM')
rod((0,0,0),(0,-.78,0),.010,brass,n=5);rings(0,-.86,0,[(-.09,.01),(-.05,.07),(.05,.07),(.09,.01)],0x1fff1b7,10,.35);finish('Pendulum')
rod((0,-.62,0),(0,.36,0),.02,oak,.024,8);bulb((0,-.62,0),(.09,.04,.07),oak,8);finish('Ladle')
# Thimble, curled in a basket. The head and tail move.
for i in range(3):sweep([((.30+.02*i)*cos(a),.05+i*.055,(.30+.02*i)*sin(a)) for a in [tau*k/14 for k in range(15)]],[.038]*15,pick([rope,0xa67844]),6)
rings(0,.02,0,[(0,.27),(.06,.26),(.09,.02)],cloth0,12);finish('Basket')
fur=0x3f3650;fur2=0x54496a
bulb((0,.13,0),(.21,.13,.19),fur,12);bulb((-.08,.10,-.05),(.17,.12,.16),fur,10);bulb((.12,.055,.13),(.055,.035,.09),fur2,7);bulb((.02,.055,.17),(.055,.035,.08),fur2,7);finish('CatBody')
bulb((0,.02,.02),(.105,.09,.10),fur,11);bulb((0,-.012,.105),(.05,.035,.03),fur2,8);bulb((0,.0,.134),(.014,.01,.008),0xd98a92,5)
for s in (-1,1):
    rod((s*.058,.075,.01),(s*.078,.165,.0),.042,fur,.004,5);rod((s*.060,.08,.022),(s*.076,.145,.012),.024,0xb06f86,.003,5)
    for k in (-1,0,1):rod((s*.04,-.012+k*.006,.12),(s*.15,-.01+k*.026,.115),.0028,cream,.001,4)
finish('CatHead')
for s in (-1,1):bulb((s*.043,.028,.107),(.022,.025,.012),0x1ffd35a,7);bulb((s*.043,.028,.118),(.006,.020,.006),ink,5)
finish('CatEyes')
for s in (-1,1):sweep([(s*.064,.032,.104),(s*.043,.020,.116),(s*.022,.032,.112)],[.004,.006,.004],ink,5)
finish('CatNap')
sweep([(0,0,0),(-.09,.0,.08),(-.10,.01,.2),(.0,.02,.27)],[.045,.045,.04,.025],fur,8);finish('CatTail')
# Music box: two dancers round a moon.
rings(0,0,0,[(0,.15),(.02,.16),(.03,.14)],brass,14)
for s,c in ((-1,cloth0),(1,cloth1)):
    rings(s*.09,.03,0,[(0,.055),(.08,.03),(.11,.035)],c,8);bulb((s*.09,.16,0),.03,0x776589,7);rings(s*.09,.175,0,[(0,.05),(.01,.05),(.03,.025),(.09,.004,.015)],ink,8)
post(0,.03,0,.17,.006,brass,n=5);bulb((0,.24,0),.05,0x1fff1b7,10);finish('Dancers')
# Orrery. The arm carries the moon round a small green forest.
rings(0,0,0,[(0,.05),(.05,.07),(.10,.03),(.20,.02)],brass,9);bulb((0,.30,0),.11,0x46603f,12)
for i in range(9):
    d=V((cos(i*2.4)*.8,U(.1,1),sin(i*2.4)*.8)).normalized();a=V((0,.30,0))+d*.10;rod(a,a+d*.07,.025,leaf,.003,5)
finish('Globe')
sweep([(0,.12,0),(.18,.12,0),(.30,.17,0),(.33,.30,0)],[.010]*4,brass,6);bulb((-.10,.12,0),.022,brass,7);rod((0,.12,0),(-.10,.12,0),.009,brass);bulb((.33,.35,0),.055,0x1fff1b7,12);finish('MoonArm')
rod((0,0,-.36),(0,0,.12),.055,iron,n=12);rod((0,0,.08),(0,0,.56),.075,brass,n=12);rod((0,0,.54),(0,0,.62),.092,iron,n=12);rod((0,0,-.42),(0,0,-.35),.04,brass,n=10)
rod((0,0,.60),(0,0,.625),.078,0x1a8d8ff,n=12);finish('Telescope')
# Small things the view scatters: flames, a page, a hanging star, the pot's contents.
# The hearth's fire and a small flame are volumes: lighting.py draws what burns inside each box.
block(-4.31,.57,-.63,-3.62,1.86,.63,0xdffffff,0);finish('Blaze')
block(-1,-1,-1,1,1,1,0xeffffff,0);finish('Flame')
part([(-.11,0,-.15),(.11,.004,-.15),(.115,.0,.13),(.07,.022,.16),(-.11,.004,.15),(-.11,-.008,-.15),(.11,-.004,-.15),(.115,-.008,.13),(.07,.014,.16),(-.11,-.004,.15)],
    [(0,1,2,3,4),(9,8,7,6,5)]+[(i,(i+1)%5,(i+1)%5+5,i+5) for i in range(5)],page)
for i in range(7):block(-.08,.004,.10-i*.034,-.08+U(.09,.16),.0085,.106-i*.034,0x6b4a3f)
finish('Leaflet')
part([(0,.5,0),(.12,.16,0),(.47,.15,0),(.19,-.06,0),(.29,-.40,0),(0,-.19,0),(-.29,-.40,0),(-.19,-.06,0),(-.47,.15,0),(-.12,.16,0),(0,0,.13),(0,0,-.13)],
    [(i,(i+1)%10,k) for i in range(10) for k in (10,11)],0xb99a5c);finish('Tinstar')
part([(0,.5,0),(.12,.16,0),(.47,.15,0),(.19,-.06,0),(.29,-.40,0),(0,-.19,0),(-.29,-.40,0),(-.19,-.06,0),(-.47,.15,0),(-.12,.16,0),(0,0,.13),(0,0,-.13)],
    [(i,(i+1)%10,k) for i in range(10) for k in (10,11)],0x1ffe6a0);finish('Litstar')
for i,c in enumerate([0x1a86be0,0x155d98a,0x1ff8a4a,0x14fb8e8,0x1f06aa8]):
    rings(0,0,0,[(-.03,.33),(0,.36),(.012,.10),(.016,.02)],c,18,1,.02);finish('Brew'+str(i))
