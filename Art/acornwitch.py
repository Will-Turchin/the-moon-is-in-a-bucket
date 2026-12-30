# The Acorn Witch, Hazel. forge.py runs this last, with its own seed, so no other mesh changes.
# Nothing about her is a person: she is the forest's answer to an acorn weevil. Five stilts of
# root, a thin birch stalk that bends like a neck, a drilling snout and lamp eyes. A crooked hat
# drawn out of an acorn's cup hangs a lit nut before her as an angler fish does.
# View.cs poses the parts in AcornWitch, so the joints here must agree with the measurements there.
R.seed(77031)
# Her old cloak was cut to fit the acorn's body.
old=objects.pop('Bloom');was=old.data;bpy.data.objects.remove(old);bpy.data.meshes.remove(was)
plum=0x6d3f8c;wine=0x9c3f6e;birch=0xe6dcc4;ash=0xb9a994;fleck=0x4a3540;cup=0x8a5a34;nut=0x1ffb432
def frill(n,y,r,out,drop,w,turn=0):
    for i in range(n):
        a=tau*i/n+turn;k=U(.82,1.15)
        leafblade((r*sin(a),y,r*cos(a)),((r+out*k)*sin(a),y-drop*k,(r+out*k)*cos(a)),w,pick([plum,plum,wine,0x83509f]))
# Hub. A knotted burl where the five legs meet, .95 above the ground.
bulb((0,0,0),(.125,.120,.125),ash,11,.05)
for i in range(5):
    a=tau*(i+.5)/5;bulb((.095*sin(a),.030,.095*cos(a)),(.060,.066,.060),birch,8)
sweep([(0,-.07,0),(.012,-.19,.01),(-.004,-.30,-.01)],[.060,.034,.004],bark,6)
finish('HazelHub')
# Stalk. Four lengths of .36, each rising from its joint.
for k,r in enumerate((.074,.066,.059,.053)):
    sweep([(0,-.02,0),(.010,.12,.006),(-.008,.25,-.004),(0,.37,0)],[r,r*.80,r*.78,r*.86],birch,9,.03)
    bulb((0,0,0),(r*1.22,r*1.0,r*1.22),ash,9)
    for i in range(5):
        # The dark dashes of birch bark.
        a=U(0,tau);y=U(.06,.32);b=a+U(.5,.9);q=r*.84
        rod((q*sin(a),y,q*cos(a)),(q*sin(b),y+.006,q*cos(b)),.0075,fleck,.004,4)
    if k in (1,2):
        a=k*2.6;sweep([(0,.20,0),(.12*sin(a),.27,.12*cos(a)),(.20*sin(a),.40,.20*cos(a))],[.020,.013,.003],bark,5)
    frill((8,0,7,9)[k],.05,r*.8,(.15,0,.12,.19)[k],(.24,0,.20,.15)[k],.055,k*.5) if k!=1 else None
    finish('HazelStem'+str(k))
# Head. The origin is the top of the stalk. A small husk, all eyes and snout.
rings(0,.09,.03,[(-.13,.050),(-.07,.120),(.02,.150),(.11,.140),(.18,.095)],birch,12,1.10,.015)
sweep([(0,.06,.14),(0,.045,.30),(0,-.040,.45),(0,-.200,.545),(0,-.390,.560),(0,-.50,.52)],[.070,.046,.036,.030,.024,.006],0x6b3f35,8)
bulb((0,.062,.165),(.082,.072,.050),ash,9)
for s in (-1,1):
    bulb((s*.112,.125,.115),(.070,.076,.060),ink,11)
    bulb((s*.124,.128,.146),(.050,.055,.038),nut,10)
    bulb((s*.130,.126,.181),(.014,.034,.010),ink,6)
    # Elbowed feelers, as a weevil has, halfway along the snout.
    sweep([(s*.030,.005,.38),(s*.190,.075,.44),(s*.235,.085,.45)],[.012,.009,.010],bark,5)
    sweep([(s*.235,.085,.45),(s*.285,-.020,.56),(s*.300,-.075,.60)],[.010,.008,.007],bark,5)
    bulb((s*.303,-.095,.612),(.022,.034,.022),wine,7)
finish('HazelHead')
# Hat. It sits .215 up the head and its point curls forward to (0,.66,.33).
rings(0,0,0,[(-.060,.265),(-.030,.310),(.020,.245),(.050,.150)],cup,15,1,.02,.014)
rings(0,0,0,[(.02,.190),(.12,.160)],cup,12,1,.02)
sweep([(0,.10,0),(0,.26,-.035),(.012,.42,-.050),(0,.57,.010),(0,.655,.130),(0,.690,.250),(0,.660,.330)],[.166,.128,.094,.064,.042,.026,.012],cup,11,.02)
for j,(y,r,n,z) in enumerate([(.000,.265,16,0),(.080,.178,12,-.004),(.165,.152,11,-.018),(.250,.128,10,-.034),(.335,.108,8,-.043),(.420,.090,7,-.048)]):
    # Overlapping scales, the pattern of the cup the small ones wear.
    for i in range(n):
        a=tau*(i+.5*(j%2))/n
        leafblade(((r-.012)*sin(a),y+.050,z+(r-.012)*cos(a)),((r+.034)*sin(a),y-.052,z+(r+.034)*cos(a)),.054-.003*j,pick([0xa06c3e,cup,0x774a2c]))
leafblade((-.10,.045,.12),(-.31,.17,.17),.066,leaf);leafblade((-.11,.045,.11),(-.23,.24,.13),.056,moss)
finish('HazelHat')
# Lure. The lit nut, hanging .30 below its cord.
rod((0,.01,0),(0,-.215,0),.008,rope,n=5)
rings(0,-.30,0,[(-.105,.010),(-.070,.056),(.005,.080),(.050,.072)],nut,10)
rings(0,-.30,0,[(.030,.086),(.062,.082),(.092,.028)],cup,10)
finish('HazelLure')
# Legs. Each piece hangs from its joint: .40 to the knee, then 1.15 to a point.
sweep([(0,.02,0),(0,-.20,0),(0,-.40,0)],[.046,.032,.034],bark,7,.04)
finish('HazelThigh')
bulb((0,0,0),(.046,.050,.046),ash,8)
sweep([(0,0,0),(.006,.075,-.012),(.004,.130,-.030)],[.030,.017,.002],bark,5)
sweep([(0,.01,0),(.010,-.32,0),(-.008,-.70,0),(0,-1.02,0),(0,-1.15,0)],[.036,.026,.022,.018,.004],birch,7,.04)
for y in (-.26,-.52,-.80):rings(0,y,0,[(-.008,.030),(.008,.030)],fleck,7)
finish('HazelShin')
