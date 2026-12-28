# The toadstool. forge.py runs this last, so no earlier mesh changes. It replaces the Spore and Cap.
# It shares the family face: button eyes, rosy cheeks and a smile. Everything else must not read as
# an acorn: no arms or legs, one chubby stalk and a cap wider than its body. The lime glow of its
# spots and gills also tells it apart from the harmless red mushrooms of the clearing.
R.seed(40917)
lime=0x1cdf56a;stalk=0xe9dcf2;blush=0xf58aa6;berry=0xb8327c;ink2=0x1b1426
prof=[(-.02,.36),(.05,.475),(.20,.535),(.42,.525),(.64,.46),(.86,.36),(1.12,.29)]
skin=lambda x,y:surface(prof,y,x)
def body():
    # The origin is on the ground, so squash and stretch keep it planted.
    rings(0,0,0,prof,stalk,16,1,.008)
    for i in range(8):
        a=tau*i/8+.39;bulb((.43*sin(a),.055,.43*cos(a)),(.135,.085,.135),0xcdb9e2,9)
    # A frilled collar where the veil came away.
    for i in range(10):
        a=tau*i/10;bulb((.345*sin(a),.965,.345*cos(a)),(.125,.075,.125),0xfff3f8,8)
body()
features(skin,1.42,.53,.165);finish('Spore')
# Holding its breath: eyes scrunched shut, cheeks round and a tiny pursed mouth.
body()
for s in (-1,1):
    pts=[(s*.335,.70),(s*.185,.625),(s*.335,.55)]
    sweep([(x,y,skin(x,y)+.022) for x,y in pts],[.026,.030,.026],ink2,6)
    x,y=s*.345,.42;bulb((x,y,skin(x,y)-.01),(.150,.130,.105),blush,11)
bulb((0,.425,skin(0,.425)+.012),(.050,.045,.035),ink2,9)
finish('SporeHeld')
# Cap. The origin is the top of the stalk. A plump dome with a soft, rolled rim.
rings(0,0,0,[(-.13,.80),(-.10,.92),(-.01,.985),(.12,.965),(.28,.86),(.43,.68),(.54,.45),(.60,.20),(.61,.05)],berry,20,1,.006)
rings(0,0,0,[(-.135,.80),(-.06,.24)],0xf3cfe0,20)
for i in range(16):
    a=tau*i/16;d=V((sin(a),0,cos(a)))
    rod(d*.30+V((0,-.085,0)),d*.78+V((0,-.140,0)),.022,lime,n=5)
def spot(a,y,r,k):
    # A round button, laid flat against the dome.
    out=V((sin(a)*(1-y*.9),.30+y*1.1,cos(a)*(1-y*.9))).normalized();m=V((r*sin(a),y,r*cos(a)))
    sweep([m-out*.05,m+out*.018,m+out*.045],[k,k*.95,k*.55],lime,12)
for y,r,n,k,o in ((.10,.965,7,.115,0),(.32,.81,5,.165,.45)):
    for j in range(n):spot(tau*j/n+o,y,r,k*(1 if j%2 else .80))
# A baby rides on top, as the acorn wears its leaf.
sweep([(0,.57,0),(.03,.68,0),(.015,.80,.01)],[.085,.070,.062],stalk,9)
rings(.015,.78,.01,[(-.03,.15),(.01,.20),(.08,.18),(.15,.11),(.175,.03)],berry,12)
for j in range(4):
    a=tau*j/4+.5;bulb((.015+.145*sin(a),.875,.01+.145*cos(a)),(.036,.030,.036),lime,7)
finish('Cap')
bulb((0,0,0),1,lime,8);finish('Puff')
