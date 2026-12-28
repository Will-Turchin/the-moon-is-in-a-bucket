# Upgrade parts. forge.py runs this after wilds.py, so the meshes before it never change.
# Each part is modelled in the space of the item it bolts onto. Upgrades.cs fits and animates them.
steel=0x7f92b8;gold=0xffc14f;navy=0x3a3160;silver=0xc9d6ff
mint=0x17dffd2;pale=0x1c2cef2;hot=0x1ffa23c;ruby=0x1ff4a62;sky2=0x15fd4ff
def path2(s,pts):return [(x*s,y,z) for x,y,z in pts]
def gem(x,y,z,r,h,c,n=6):rings(x,y,z,[(-h*.5,r*.08),(-h*.12,r),(h*.12,r*.94),(h*.5,r*.08)],c,n)
def disc(x,y,z,r,t,c,n=12):rod((x,y,z-t*.5),(x,y,z+t*.5),r,c,n=n)
def runestar(y,z,x,r,c,num=4):
    # A flat four-pointed star that reads from both sides.
    pts=[(x+sin(i*pi/num)*r*(.34 if i%2 else 1),y+cos(i*pi/num)*r*(.34 if i%2 else 1),z) for i in range(2*num)]
    part(pts+[(x,y,z+.035),(x,y,z-.035)],[(i,(i+1)%len(pts),j) for i in range(len(pts)) for j in (len(pts),len(pts)+1)],c)

# Cog. Radius one, turns about its own Z.
disc(0,0,0,.84,.22,gold,20);disc(0,0,0,.60,.27,navy,16);disc(0,0,0,.24,.36,gold,10)
for i in range(12):
    a=tau*i/12;d=V((cos(a),sin(a),0));plank(d*.76,d*1.04,.21,.19,gold,.2,0 if abs(sin(a))<.93 else pi/2)
for i in range(5):
    a=tau*i/5+.3;bulb((.43*cos(a),.43*sin(a),-.13),.075,gold,6);bulb((.43*cos(a),.43*sin(a),.13),.075,gold,6)
finish('Cog')

# Wand. Deep Ward sets a turning ring of ward crystals about the gem.
band((0,0,0),.135,.0085,gold,18)
for i in range(3):
    a=tau*i/3;gem(.135*cos(a),0,.135*sin(a),.026,.105,mint)
    b=a+pi/3;bulb((.135*cos(b),0,.135*sin(b)),.015,gold,6)
finish('StaffWard')
# Warden's Vessel raises silver horns that carry a small moon.
for s in (-1,1):
    sweep(path2(s,[(.018,.235,.022),(.115,.295,.026),(.168,.42,.028),(.150,.56,.030),(.085,.655,.032)]),[.030,.034,.029,.020,.003],silver,7)
    for x,y in ((.128,.32),(.166,.44)):bulb((x*s,y,-.004),.017,mint,6)
bulb((0,.655,.030),.046,moon,10)
for y in (.055,.145,.275):post(0,y,.012,.026,.052,silver,n=9)
gem(0,.262,-.046,.026,.062,mint)
finish('StaffVessel')

# Pick. Tempered Pick: broad blued blades with a hot edge.
for s in (-1,1):
    sweep(path2(s,[(0,.315,.022),(.125,.337,.019),(.262,.291,.014),(.392,.158,.012)]),[.068,.062,.046,.004],steel,7)
    sweep(path2(s,[(.255,.300,.014),(.335,.236,.013),(.408,.140,.012)]),[.050,.034,.003],hot,7)
    rod((.135*s,.337,.019),(.170*s,.329,.018),.068,gold,n=8)
plank((-.062,.322,.020),(.062,.322,.020),.150,.150,navy)
star(0,.322,-.062,.052,gold)
finish('PickTempered')
# Moonsteel Pick: a pale crescent rides over the head.
n=14;front=[];edge=[]
for i in range(n+1):
    a=pi*(.02+.96*i/n);w=sin(pi*i/n)
    front.append(((cos(a)*.335,.270+sin(a)*.270),(cos(a)*(.333-.085*w),.268+sin(a)*(.268-.085*w))))
for i in range(n):
    (a,b),(c,d)=front[i],front[i+1]
    if i in (0,n-1):continue
    part([(x,y,z) for z in (-.012,.046) for x,y in (a,c,d,b)],[(0,1,2,3),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],silver)
sweep([(cos(a)*.338,.270+sin(a)*.275,.017) for a in [pi*(.05+.9*i/16) for i in range(17)]],[.004]+[.014]*15+[.004],pale,6)
bulb((0,.322,-.075),(.040,.040,.020),pale,10)
for x,y in ((-.20,.47),(.20,.47)):gem(x,y+.045,.017,.020,.085,pale)
finish('PickMoon')
# Deep Bore: an ember drill on top, turning about Y with every blow.
rings(0,0,0,[(-.035,.066),(.02,.072),(.05,.060)],navy,10);post(0,.018,0,.018,.078,gold,n=10)
rings(0,.045,0,[(0,.058),(.12,.038),(.25,.004)],0x9b3048,8)
sweep([(cos(t*tau*2.6)*(.066*(1-t)+.003),.055+.225*t,sin(t*tau*2.6)*(.066*(1-t)+.003)) for t in [i/26 for i in range(27)]],[.015-.011*i/26 for i in range(27)],hot,5)
finish('PickBore')
# Vein Sense: a brass eyeglass that holds a sample of the seam.
rod((0,.150,.008),(-.082,.172,-.012),.011,gold);band((-.128,.186,-.014),.056,.0115,gold,14,'xy')
for i in range(3):
    a=2.2+i*.95;bulb((-.128+.068*cos(a),.186+.068*sin(a),-.014),.013,sky2,6)
finish('PickSense')

# Deep Satchel: patched leather, big buckle and a full flap.
rings(0,-.20,0,[(0,.145),(.05,.195),(.20,.205),(.32,.165)],0x9a5638,9,.66,.03)
plank((-.185,.125,-.125),(.185,.125,-.125),.075,.05,0x6d3a55)
plank((0,.13,-.135),(0,-.075,-.158),.27,.035,0x7f4462,.3);star(0,-.045,-.185,.060,gold)
for s in (-1,1):
    rod((.17*s,-.08,-.10),(.17*s,.12,-.09),.022,gold)
    sweep([(.17*s,.12,0),(.13*s,.30,.02),(0,.37,.03)],[.026,.022,.022],0x5b3148,6)
for x,y,z,c in ((-.10,.175,.03,purple),(.02,.195,.05,amber),(.11,.17,.02,ice)):gem(x,y,z,.055,.17,c)
finish('Satchel')

# Sling. Broad Arc: a toothed traversing ring at the foot, and long outer horns.
def hoop(r0,r1,y0,y1,c,n=28):
    for i in range(n):
        a,b=tau*i/n,tau*(i+1)/n;q=[(r*cos(t),y,r*sin(t)) for y in (y0,y1) for r,t in ((r0,a),(r1,a),(r1,b),(r0,b))]
        part(q,[(0,1,2,3),(4,5,6,7),(1,2,6,5),(0,3,7,4)] if n>2 else [],c,.03)
hoop(1.06,1.24,.02,.13,gold)
for i in range(28):
    a=tau*i/28;d=V((cos(a),0,sin(a)));plank(d*1.20+V((0,.07,0)),d*1.35+V((0,.07,0)),.13,.10,gold)
for k in (-57,0,57):
    a=k*pi/180;d=V((sin(a),0,cos(a)))
    plank(d*.70+V((0,.12,0)),d*1.45+V((0,.12,0)),.12,.12,navy);gem(1.47*sin(a),.26,1.47*cos(a),.085,.36,mint)
finish('ArcRing')
for s in (-1,1):
    sweep(path2(s,[(.56,-.02,.12),(1.02,.10,.20),(1.36,.42,.28),(1.47,.88,.30),(1.38,1.18,.28)]),[.10,.125,.115,.080,.010],0xc98a4e,8,.03)
    for x,y,z,r in ((1.06,.125,.21,.150),(1.375,.45,.283,.140)):bulb((x*s,y,z),(r,r*.72,r),gold,9)
    gem(1.50*s,.84,.19,.075,.27,mint)
finish('BowWide')
# Quick Release: loaded coil springs either side of the cradle. Cogs are drawn live.
for s in (-1,1):
    sweep([(s*(.30+.62*t),-.20+.115*cos(t*tau*6),-.27+.115*sin(t*tau*6)) for t in [i/48 for i in range(49)]],[.030]*49,gold,5)
    rod((s*.24,-.20,-.27),(s*.99,-.20,-.27),.045,steel)
    for x in (.25,.97):rod((s*(x-.03),-.20,-.27),(s*(x+.03),-.20,-.27),.165,navy,n=10)
finish('BowQuick')
# Slingwright's Bench: plated limbs, violet studs and a sighting ring.
for s in (-1,1):
    sweep(path2(s,[(.30,.030,.020),(.56,.075,.045),(.86,.200,.130),(1.05,.420,.225)]),[.262,.252,.226,.190],steel,8,.0,.2)
    for x,y,z,r in ((.315,.032,.022,.285),(.87,.205,.132,.250)):
        rod((s*(x-.035),y-.012,z-.01),(s*(x+.035),y+.014,z+.012),r,gold,n=10)
    for x,y,z in ((.46,.055,-.205),(.63,.105,-.180),(.77,.165,-.140)):gem(x*s,y,z,.050,.13,purple)
    rod((s*1.15,.80,.32),(s*1.21,1.02,.33),.135,gold,.015,8)
rod((0,.10,.16),(0,.46,.18),.030,gold);band((0,.60,.18),.135,.022,gold,16,'xy')
for a in (0,pi/2,pi,pi*1.5):rod((.135*cos(a),.60+.135*sin(a),.18),(.075*cos(a),.60+.075*sin(a),.18),.013,gold)
finish('BowBench')
# Winch Alarm bell. Hangs from its origin.
band((0,-.03,0),.035,.012,gold,8,'xy')
rings(0,-.34,0,[(0,.175),(.035,.165),(.12,.118),(.22,.098),(.275,.040)],gold,12);post(0,-.335,0,.030,.186,navy,n=12)
bulb((0,-.355,0),.048,hot,7)
finish('Bell')

# Gates. Reinforced Wicker: riveted straps, a cross brace and a spiked rail.
for z in (-.275,.255):
    for y in (.27,1.23):
        board(0,y,z,3.06,.155,.060,steel)
        for i in range(9):bulb(((i-4)*.355,y,z+(.038 if z>0 else -.038)),.040,gold,6)
    for s in (-1,1):plank((s*1.40,.27,z*.94),(s*.42,1.23,z*.94),.125,.050,navy)
for s in (-1,1):board(s*1.47,.76,-.01,.13,1.22,.62,steel)
for i in range(8):rod(((i-3.5)*.39,1.25,.02),((i-3.5)*.39,1.80+.10*(i%2),.10),.066,steel,.004,6)
finish('GateIron')
# Rooted Posts: living roots grip each post and run into the soil.
for s in (-1,1):
    for k in range(3):
        a0=tau*k/3+.4
        sweep([(s*1.6+(.17+.42*(1-t)**3)*cos(a0+t*4.4*s),-.10+1.42*t,(.17+.42*(1-t)**3)*sin(a0+t*4.4*s)) for t in [i/9 for i in range(10)]],[.125-.0085*i for i in range(10)],pick([0x7a4a30,0x65402f,0x8a5836]),6,.08)
    for k in range(5):
        a=tau*k/5+.2;sweep([(s*1.6+.18*cos(a),.26,.18*sin(a)),(s*1.6+.55*cos(a),.12,.55*sin(a)),(s*1.6+1.02*cos(a+.25),-.12,1.02*sin(a+.25))],[.125,.105,.030],bark,6,.10)
    for k in range(7):
        a=2.4*k;y=.25+.15*k;p=V((s*1.6+.20*cos(a),y,.20*sin(a)));leafblade(p,p+V((.25*cos(a),.12,.25*sin(a))),.075,pick([leaf,moss,0xabd04c]))
finish('GateRoots')
# Warded Wicker: rune plates that flare while a ward is up.
for z in (-.315,.300):
    for x in (-.93,.93):
        disc(x,.75,z*.94,.275,.050,navy,12);band((x,.75,z),.245,.019,mint,16,'xy');runestar(.75,z*1.06,x,.205,mint)
    for x in (-.45,.45):runestar(.46,z*1.0,x,.105,mint)
finish('GateRunes')
# Deep Store: an ironbound coffer of Witchstone beside the post.
board(2.12,.25,-.10,.78,.44,.54,0x86482f)
for x in (1.80,2.44):board(x,.26,-.10,.09,.50,.60,navy)
for z in (-.375,.175):board(2.12,.25,z,.80,.085,.035,gold)
plank((1.75,.60,.24),(2.49,.60,.24),.09,.46,0x9b5a3c);disc(2.12,.30,-.395,.095,.05,gold,8)
for x,y,z,r,h in ((1.96,.55,-.16,.115,.40),(2.16,.60,-.06,.13,.50),(2.32,.53,-.18,.10,.34),(2.08,.51,-.27,.085,.26)):gem(x,y,z,r,h,purple)
finish('GateStore')

# Lift. Quick Bank: a glowing deposit line and a brass hopper in every corner.
for s in (-1,1):
    for a,b in (((-1.40,.028,s*1.52),(1.40,.028,s*1.52)),((s*1.52,.028,-1.40),(s*1.52,.028,1.40))):
        plank(a,b,.13,.045,gold);plank(V(a)+V((0,.014,0)),V(b)+V((0,.014,0)),.045,.045,purple)
    for t in (-1,1):
        x,z=1.42*s,1.42*t
        rings(x,.0,z,[(0,.16),(.10,.15),(.26,.25),(.31,.25)],gold,8);post(x,.285,z,.035,.205,purple,n=8)
        rings(x,.13,z,[(0,.175),(.045,.195)],navy,8)
finish('DeckBank')
# Homing Lift: a compass rose in the planks and twin guide lights.
hoop(.66,.74,.006,.040,gold,20)
for k in range(8):
    a=tau*k/8;r=.62 if k%2==0 else .36;w=.085
    part([(0,.050,0),(r*.3*cos(a+.38),.024,r*.3*sin(a+.38)),(r*cos(a),.024,r*sin(a)),(r*.3*cos(a-.38),.024,r*.3*sin(a-.38)),(0,.004,0)],[(0,1,2),(0,2,3),(4,2,1),(4,3,2),(0,3,4),(0,4,1)],sky2 if k%2==0 else gold)
for s in (-1,1):
    post(s*1.8,1.06,-1.8,.10,.17,gold,n=8);gem(s*1.8,1.46,-1.8,.15,.62,sky2)
    for t in (-1,1):leafblade((s*1.8+t*.10,1.20,-1.8),(s*1.8+t*.46,1.72,-1.86),.085,silver)
finish('DeckHoming')
# Counterweight: stacked iron on a gold yoke, hung from its origin.
band((0,-.05,0),.07,.022,gold,10,'xy');post(0,-.22,0,.14,.07,gold,n=8)
for i in range(4):
    y=-.44-i*.235;rings(0,y,0,[(0,.27),(.03,.31),(.18,.31),(.21,.27)],(navy,steel)[i%2],10)
post(0,-1.20,0,.06,.23,gold,n=10);star(0,-.72,-.315,.13,gold);star(0,-.72,.300,.13,gold)
finish('Weight')

# Turnip. Deep Ward: a girdle of ward crystals. Warden's Vessel: a gilded cage.
band((0,.10,0),.665,.040,gold,18)
for i in range(8):
    a=tau*i/8;gem(.70*cos(a),.10,.70*sin(a),.085,.36,mint)
finish('TurnipWard')
for i in range(6):
    a=tau*i/6+.26;sweep([(r*cos(a),y,r*sin(a)) for r,y in ((.14,-.80),(.48,-.55),(.74,-.10),(.72,.32),(.46,.66),(.30,.78))],[.036,.042,.045,.042,.036,.034],silver,6)
band((0,.76,0),.33,.040,gold,14);band((0,-.55,0),.50,.034,gold,14);gem(0,-.93,0,.12,.36,mint)
for i in range(6):
    a=tau*i/6+.26;bulb((.33*cos(a),.80,.33*sin(a)),.055,mint,6)
finish('TurnipVessel')
