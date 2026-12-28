"""Shared shading for Unity built-in and standalone OpenGL."""
import re
from pathlib import Path
res=Path(__file__).resolve().parents[1]/'MoonBucket/Assets/Resources'
LAMPS=16
# Face tags: 0 stone and wood, 1 lit, 2 halo, 3 shadow, 4 sky, 5 moonbeam, 6 aura, 7 beacon,
# 8 foliage, 9 water, 10 lava, 11 wet cave floor, 12 waterfall, 13 hearth fire, 14 small flame,
# 15 coals and burning logs, 16 chimney smoke, 17 clear crystal.
#
# Light adds up in linear units. Display colours are squared off with a 2.2 gamma on the way in and
# out, so a surface with no lamp near it keeps the colour it was painted.
wind='''
    vec3 sway=vec3(0.,0.,0.);
    if(tag>7.5&&tag<8.5){
        float gust=.55+.45*sin(world.x*.07+world.z*.05+moonTint.w*.5);
        float reach=.042*clamp(vertexAt.y,0.,1.)+.010*max(0.,vertexAt.y-1.);
        sway=vec3(sin(world.x*.7+world.z*.45+moonTint.w*1.7),0.,cos(world.z*.8-world.x*.3+moonTint.w*1.3))*(reach*gust);
    }
'''
pixel='''
    // Depth below ground. The caverns are twelve metres apart: shale, jade, ember.
    float mine=clamp(-eye.y*.15,0.,1.);
    float deep=clamp((1.52-eye.y)*.0833333,1.,3.);
    vec3 cave=mix(mix(vec3(.175,.130,.365),vec3(.055,.245,.255),clamp(deep-1.,0.,1.)),vec3(.360,.110,.080),clamp(deep-2.,0.,1.));
    float far=length(place-eye);
    vec3 look=(eye-place)/max(.001,far);
    float fog=1.-exp(-pow(far*mix(.0118,.0190,mine)*clarity,1.55));
    // Mist lies low between the distant trunks.
    fog=max(fog,(1.-mine)*.55*exp(-abs(place.y)*.30)*smoothstep(16.,62.,far)*clarity);
    fog=min(fog,mix(.87,.965,mine));

    if(kind>12.5&&kind<13.5)return blaze(place,facing,look);
    if(kind>13.5&&kind<14.5)return taper(place,facing,look);
    if(kind>15.5&&kind<16.5)return smoke(local.xy,mid.w,mid.xyz,fog);
    if(kind>1.5&&kind<7.5){
        if(kind>6.5){
            // Light standing in the mouth of the bucket.
            float h=local.y*.5+.5;
            float w=abs(local.x)/(.30+.62*h);
            float body=clamp(1.-w,0.,1.);
            float rays=.72+.17*sin(local.x*15./(.4+h)+moonTint.w*.7)+.11*sin(local.x*33./(.4+h)-moonTint.w*1.1);
            return vec4(moonTint.rgb,body*body*rays*pow(1.-h,1.6)*smoothstep(0.,.05,h)*moonLean.z);
        }
        if(kind>5.5){
            float a=clamp(1.-length(local.xy),0.,1.);
            return vec4(moonTint.rgb,a*a*a*(1.-fog)*moonLean.w);
        }
        if(kind>4.5){
            float x=local.x+.153*local.y;
            float cone=clamp(.67-.28*local.y-abs(x),0.,1.);
            float beams=.61+.19*sin(x*17.)+.1*sin(x*31.)+.065*cos(x*47.);
            return vec4(.58,.68,1.,cone*beams*clamp(1.-abs(local.y),0.,1.)*.36);
        }
        if(kind>3.5)return vec4(heaven(normalize(place-eye)),1.);
        float a=clamp(1.-length(local.xy),0.,1.);
        if(kind<2.5)return vec4(color.rgb,a*a*a*(1.-fog)*.56);
        return vec4(.030,.018,.060,.78*a*(1.-fog));
    }

    vec3 N=normalize(facing);
    vec3 base=color.rgb;
    // Hot air wavers in front of the fireback.
    vec3 hot=place-HOME;
    float haze=hearth.x*step(hot.x,-4.25)*step(-4.5,hot.x)*step(abs(hot.z),.70)*step(hot.y,2.);
    vec3 weave=local+vec3(0.,0.,haze*.018*sin(hot.y*13.-moonTint.w*9.));
    vec3 q=floor(weave*(length(local)<.57?59.:19.));
    float grain=hash3(q)*.155+hash3(floor(q*.333+.5))*.175+hash3(floor(q*.11+.5))*.151;

    // Lights land on the same blocky lattice as the pigment.
    vec3 at=mix(floor(place*9.+.5)/9.,place,step(length(local),.57));
    if(kind>8.5&&kind<12.5)at=vec3(floor(place.x*6.)/6.,place.y,floor(place.z*6.)/6.);
    float time=moonTint.w;
    vec3 face=N;
    if(kind>8.5&&kind<9.5){
        face=normalize(vec3(.045*sin(at.x*3.1+at.z*1.3+time*1.4)+.035*sin(at.x*7.3-time*2.1),1.,
                            .045*cos(at.z*2.7-at.x*.9+time*1.1)+.035*cos(at.z*6.1+time*1.8)));
    }
    if(kind>10.5&&kind<11.5)face=normalize(N+vec3(.05*(hash3(vec3(at.x*6.,7.,at.z*6.))-.5),0.,.05*(hash3(vec3(at.z*6.,3.,at.x*6.))-.5)));
    vec3 mirror=reflect(-look,face);
    float wet=0.;
    if(kind>8.5&&kind<9.5)wet=1.;
    if(kind>10.5&&kind<11.5)wet=smoothstep(.42,.66,soft(vec3(place.x*.21,4.,place.z*.21)));

    // Slide each block back onto its own surface, or its shadow would come from inside the wall.
    vec3 seat=at+N*dot(place-at,N);
    if(kind>16.5){
        // Slightly see-through: clearest face on, denser and brighter toward its edges.
        float front=step(0.,dot(N,look));
        float edge1=pow(1.-abs(dot(N,look)),2.);
        float cut1=.98+.30*dot(N,normalize(vec3(-.45,.75,-.48)));
        vec3 gem=(base*cut1+base*base*(.16+.75*edge1)+vec3(.045,.035,.040))*(.86+.42*grain);
        gem+=vec3(.55,.50,.60)*pow(max(0.,dot(N,normalize(look+vec3(-.45,.75,-.30)))),22.);
        return vec4(mix(gem*mix(.72,1.,front),horizon(-look),fog*.7),mix(.20,.44+.38*edge1,front));
    }
    if(kind>14.5)return vec4(mix(coals(place,N,base,grain),horizon(-look),fog*.7),1.);
    float room=indoors(at);
    vec3 fire=vec3(0.,0.,0.),shine=vec3(0.,0.,0.),gloss=vec3(0.,0.,0.);
    for(int j=0;j<LAMPCOUNT;j++){
        vec3 d=lamps[j].xyz-at;
        float reach=lamps[j].w;
        vec4 lampTint=lamps[j+LAMPCOUNT];
        if(lampTint.a>.5){
            // A flame of known strength. It fades with the square of distance and casts shadows.
            d=lamps[j].xyz-seat;
            float far2=dot(d,d),edge=max(0.,1.-far2*far2/(reach*reach*reach*reach));
            vec3 beam=d/sqrt(max(.0001,far2));
            float facingIt=max(0.,dot(N,beam));
            float body=lampTint.a<1.5?1.7:.10;
            float power=edge*edge/(far2+body);
            if(facingIt*power>.002){
                power*=shade(seat+N*.045,lamps[j].xyz,lampTint.a,.9*(1.-smoothstep(.75,1.15,far)));
                fire+=lampTint.rgb*(power*facingIt);
                // Waxed boards, brass and stone catch a low sheen.
                gloss+=lampTint.rgb*(power*pow(max(0.,dot(N,normalize(beam+look))),26.));
            }
            continue;
        }
        float away=min(1.,length(d)/max(.01,reach));
        float edge=1.-away*away;
        float fall=.070*edge*edge/(away*away+.04)*mix(1.,.08,abs(room-indoors(lamps[j].xyz)));
        vec3 toward=normalize(d+vec3(.001,.001,.001));
        fire+=lampTint.rgb*(fall*(.10+1.32*max(0.,dot(N,toward))));
        if(wet>.01){
            // Long streaks, as lanterns make on a wet floor.
            vec3 r=normalize(vec3(mirror.x,mirror.y*.62,mirror.z));
            vec3 l=normalize(vec3(toward.x,toward.y*.62,toward.z));
            float reachFar=max(0.,1.-length(d)/max(.01,reach*2.6));
            shine+=lampTint.rgb*(pow(max(0.,dot(r,l)),90.)*reachFar*.55);
        }
    }
    // The captive moon lights the clearing. The bucket hides it from the ground nearby,
    // and it throws most of its light down the lane it is listening to.
    vec3 toMoon=moon.xyz-at;
    float moonFar=length(toMoon);
    float moonFall=max(0.,1.-moonFar/max(.01,moon.w));
    float spill=mix(.40,1.22,smoothstep(-.34,.28,(at.y-1.)/max(.2,moonFar)));
    spill=mix(spill,1.,smoothstep(1.3,2.2,moon.y));
    vec2 outward=-toMoon.xz/max(.2,moonFar);
    float lobe=max(.35,1.+1.15*dot(outward,moonLean.xy));
    vec3 silver=moonTint.rgb*((1.-.9*room)*1.46*moonFall*moonFall*spill*lobe*(.34+1.12*max(0.,dot(N,toMoon/max(.01,moonFar)))));
    // A witch carries a little light underground.
    silver+=mine*vec3(.24,.23,.27)*max(0.,1.-far*.115);
    fire+=linear3(silver);
    // Many lamps together brighten a wall without bleaching it.
    fire*=mix(1.,.62,mine)/(1.+mix(.05,.30,mine)*(1.-room)*max(fire.r,max(fire.g,fire.b)));

    vec3 key=normalize(vec3(-.58,.82,.24));
    float light=max(dot(N,key),0.);
    float rim=pow(1.-max(0.,dot(N,look)),3.);
    vec3 above=vec3(.455,.445,.565)+vec3(.31,.35,.49)*light+vec3(.10,.115,.150)*N.y;
    vec3 below=vec3(.30,.29,.35)+cave*.72+vec3(.10,.11,.14)*N.y+vec3(.07,.07,.08)*dot(N,normalize(vec3(.6,.2,-.5)));
    vec3 lit=mix(above,below,mine);
    float dapple=.50+.21*sin(place.x*1.38+place.z*.49)+.22*cos(place.z*1.46-place.x*.77)+.07*sin(place.x*4.+place.y);
    lit*=mix(mix(.70,1.06,dapple),1.,mine);

    // Indoors the night is only a tint, and firelight does the rest.
    lit=mix(lit,vec3(.225,.190,.235)+vec3(.05,.045,.05)*N.y+vec3(.05,.04,.045)*dot(N,vec3(.5,.3,-.6)),room);
    if(room>.5){
        // What the hearthstone and floorboards throw back reaches the corners the flames cannot.
        vec3 h=at-HOME;
        vec3 patch1=vec3(-2.7,.7,0.)-h;
        float near2=dot(patch1,patch1);
        float corner=1.;
        corner*=1.-.42*exp(-7.*max(0.,4.40-abs(h.x)))*step(abs(N.x),.5);
        corner*=1.-.42*exp(-7.*max(0.,4.40-abs(h.z)))*step(abs(N.z),.5);
        corner*=1.-.42*exp(-7.*max(0.,h.y-(h.y>3.4&&h.z<-.4?3.5:.5)))*step(abs(N.y),.5);
        lit*=mix(1.,corner,.7);
        fire+=vec3(1.,.47,.21)*(hearth.x*hearth.w*corner*(.85*(.5+.5*dot(N,patch1/sqrt(max(.01,near2))))/(1.+.30*near2)+.012));
    }
    // Glowing colours are added as light, then return to display values.
    vec3 warm=display3(fire);
    vec3 mist=mix(horizon(-look),cave*(1.+.5*clamp(-look.y+.25,0.,1.)),mine);
    vec3 rgb;
    if(kind>11.5){
        // Falling water.
        float along=place.y*5.+time*13.;
        float lane=floor((abs(N.x)>abs(N.z)?place.z:place.x)*7.);
        float strand=hash3(vec3(lane+40.,floor(along*.6+hash3(vec3(lane+9.,2.,1.))*9.),5.));
        rgb=base*(lit*.9+warm*.8)*(.55+.75*strand)+vec3(.22,.28,.34)*step(.80,strand);
        return vec4(mix(rgb,mist,fog),1.);
    }
    if(kind>9.5&&kind<10.5){
        // Molten rock: dark plates drifting over the glow.
        vec3 flow=vec3(at.x*.42+time*.05,time*.07,at.z*.42-time*.035);
        float heat=soft(flow)*.62+soft(flow*2.7+vec3(9.,3.,5.))*.38;
        float vein=1.-smoothstep(.0,.17,abs(heat-.5));
        rgb=mix(base*.20,mix(vec3(1.,.27,.05),vec3(1.,.78,.26),vein*vein),clamp(vein*1.15+.12*sin(time*.6+at.x),0.,1.));
        return vec4(mix(rgb,mist,fog*.72),1.);
    }
    if(kind>8.5&&kind<9.5){
        float fresnel=.14+.80*pow(1.-max(0.,dot(face,look)),3.);
        vec3 up=normalize(vec3(mirror.x,max(.03,mirror.y),mirror.z));
        vec3 seen=mix(heaven(up),cave*1.35+vec3(.02,.03,.04),mine);
        rgb=mix(base*(lit*.55+warm*.55),seen,fresnel)+display3(shine)*1.25;
        float glint=hash3(vec3(at.x*6.+80.,floor(time*1.6),at.z*6.+80.));
        rgb+=vec3(.35,.42,.52)*step(.9965,glint);
        return vec4(mix(rgb,mist,fog*.8),1.);
    }
    if(kind>.5&&kind<1.5){
        // Crystal, lantern glass and glowing caps keep their cut.
        float cut=.98+.30*dot(N,normalize(vec3(-.45,.75,-.48)))+.09*sin(place.x*5.+place.y*7.);
        rgb=base*cut+base*base*(.16+.60*rim)+vec3(.045,.035,.040);
        rgb*=.86+.42*grain;
        return vec4(mix(rgb,mist,fog*.70),1.);
    }
    rgb=base*lit+mix(vec3(.11,.14,.22),cave*.35,mine)*rim*(.20+light)*(1.-.8*room);
    // Years of smoke have blacked the firebox.
    vec3 nook=abs(place-HOME-vec3(-4.08,1.2,0.));
    fire*=1.-.68*step(nook.x,.385)*step(nook.y,.661)*step(nook.z,.672);
    vec3 glowing=linear3(base)*fire+fire*.0012+(gloss*(.05+.22*grain)*room);
    if(kind>7.5&&kind<8.5){
        // Leaves let some light through and catch it on their edges.
        rgb+=base*(vec3(.05,.08,.10)*(1.-mine));
        glowing+=linear3(base)*fire*.18;
    }
    if(kind>10.5){
        rgb*=1.-.34*wet;glowing*=1.-.55*wet;
        rgb+=wet*(cave*.55*pow(1.-max(0.,dot(N,look)),3.));
        glowing+=wet*shine*2.6;
    }
    rgb+=mix(vec3(.020,.020,.036),cave*.07,mine);
    rgb=film(display3(linear3(rgb)+glowing));
    rgb*=.697+grain*1.27;
    return vec4(mix(rgb,mist,fog),1.);
'''
# The house keeps its own light. Lamps and the moon hardly cross its walls.
house='''
float indoors(vec3 p){
    vec2 d=abs(p.xz-vec2(-13.,-8.));
    return step(max(d.x,d.y),4.68)*step(.3,p.y)*step(p.y,7.2-.584*d.x);
}
'''
# Shadows. Each shadow-casting flame owns a berth in one 4096 atlas: six square views around it,
# holding distance / 32. Firelight.cs lays out the same berths.
light='''
vec3 linear3(vec3 c){return pow(max(c,vec3(0.,0.,0.)),vec3(2.2,2.2,2.2));}
vec3 display3(vec3 c){return pow(max(c,vec3(0.,0.,0.)),vec3(.4545,.4545,.4545));}
// Bright light rolls off like film, and the hottest part pales.
vec3 film(vec3 c){
    float m=max(c.r,max(c.g,c.b));
    float held=m<.66?m:.66+.40*(1.-exp(-(m-.66)/.52));
    c*=held/max(.001,m);
    return mix(c,vec3(held,held,held),.34*smoothstep(1.,2.6,m));
}
vec4 berth(float slot){
    if(slot<1.5)return vec4(0.,0.,1024.,3.);
    float s=slot-2.,row=floor(s*.5+.01);
    if(slot<5.5)return vec4(1536.*(s-2.*row),2048.+1024.*row,512.,3.);
    return vec4(3072.,1536.*(slot-6.),512.,2.);
}
float nearest1(vec3 d,vec4 b){
    vec3 a=abs(d);float side;vec2 uv;
    if(a.x>=a.y&&a.x>=a.z){side=d.x>0.?0.:1.;uv=vec2(d.z,d.y)/max(.0001,a.x);}
    else if(a.y>=a.z){side=d.y>0.?2.:3.;uv=vec2(d.x,d.z)/max(.0001,a.y);}
    else{side=d.z>0.?4.:5.;uv=vec2(d.x,d.y)/max(.0001,a.z);}
    float row=floor(side/b.w+.01);
    vec2 cell=vec2(side-row*b.w,row);
    return LOOK(texture1,(b.xy+(cell+uv*.4925+.5)*b.z)/4096.).r*32.;
}
// How much of a flame a point can see. The hearth is a broad fire, so its shadows
// are crisp at the foot of a chair and melt away across the room.
float shade(vec3 at,vec3 from,float slot,float slack){
    vec3 d=at-from;float far=length(d);
    vec4 b=berth(slot);
    vec3 a=d/max(.001,far);
    vec3 x=normalize(cross(a,abs(a.y)<.9?vec3(0.,1.,0.):vec3(1.,0.,0.))),y=cross(x,a);
    float limit=far-.035-.012*far-slack;
    float wide=.03*far;
    if(slot<1.5){
        float sum=0.,count=.0001,reach=min(.70,.115*far);
        for(int i=0;i<8;i++){
            float r=sqrt((float(i)+.5)/8.)*reach,w=float(i)*2.39996;
            float hit=nearest1(d+x*(cos(w)*r)+y*(sin(w)*r),b);
            if(hit<limit){sum+=hit;count+=1.;}
        }
        if(count<.5)return 1.;
        float block1=sum/count;
        wide=clamp(.115*(far-block1)/max(.15,block1),.015*far,.95);
    }
    float seen=0.;
    int taps=slot<1.5?16:6;
    for(int i=0;i<16;i++){
        if(i>=taps)break;
        float r=sqrt((float(i)+.5)/float(taps))*wide,w=float(i)*2.39996+.6;
        seen+=step(limit,nearest1(d+x*(cos(w)*r)+y*(sin(w)*r),b));
    }
    return seen/float(taps);
}
'''
# Fire. The hearth's flames fill a real volume of small blocks that the eye looks through.
flames='''
vec3 ember(float h){
    h=floor(clamp(h,0.,1.)*7.+.5)/7.;
    vec3 c=mix(vec3(.50,.045,.020),vec3(1.,.27,.035),smoothstep(.02,.34,h));
    c=mix(c,vec3(1.,.66,.15),smoothstep(.30,.64,h));
    return mix(c,vec3(1.,.95,.68),smoothstep(.62,1.,h));
}
float rodGap(vec3 p,vec3 a,vec3 b,float r){
    vec3 d=b-a;return length(p-a-d*clamp(dot(p-a,d)/dot(d,d),0.,1.))-r;
}
// The same three logs house.py lays on the grate.
float logs(vec3 p){
    return min(min(rodGap(p,vec3(-4.08,.70,-.46),vec3(-4.02,.71,.46),.085),
                   rodGap(p,vec3(-3.84,.70,-.43),vec3(-3.88,.70,.45),.075)),
                   rodGap(p,vec3(-4.00,.86,-.36),vec3(-3.91,.84,.40),.070));
}
float burning(vec3 p,float time){
    float power=hearth.x;
    float y=(p.y-.62)/(.30+.80*power*(1.+.20*hearth.z));
    float lift=max(0.,y);
    // The draught leans the tips, and slow eddies push the body about.
    vec3 q=p;
    q.z+=hearth.y*lift*lift*.20+.10*lift*(soft(vec3(p.z*1.7,p.y*2.1-time*1.5,time*.5))-.5);
    q.x+=.10*lift*(soft(vec3(p.z*2.+7.,p.y*2.6-time*1.7,time*.4+5.))-.5);
    // Four roots along the logs, each climbing and dying back in its own time.
    float crest=-9.;
    for(int i=0;i<4;i++){
        float k=float(i);
        float root=-.36+.24*k+.035*sin(time*(1.1+.23*k)+k*2.);
        float tall=.60+.44*soft(vec3(k*7.,time*(1.25+.2*k),2.))+(i==1||i==2?.18:-.10);
        float girth=.185*(1.-.60*clamp(lift/tall,0.,1.));
        float off=length(vec2((q.z-root)/girth,(q.x+3.96)/(girth*1.05)));
        crest=max(crest,1.22-off*.80-1.02*pow(lift/tall,1.35));
    }
    float lick=soft(vec3(q.x*8.,q.y*5.2-time*3.6,q.z*8.))*.62+soft(vec3(q.x*17.,q.y*11.-time*6.4,q.z*17.+3.))*.38;
    float h=crest+(lick-.55)*(.50+1.15*min(lift,1.2));
    return h*smoothstep(-.02,.05,p.y-.58)*smoothstep(0.,.12,power);
}
vec4 blaze(vec3 place,vec3 facing,vec3 look){
    if(dot(facing,look)<=0.||hearth.x<.01)return vec4(0.,0.,0.,0.);
    vec3 p=place-HOME,ray=-look+vec3(.00001,.00001,.00001);
    vec3 a=(vec3(-4.31,.57,-.63)-p)/ray,b=(vec3(-3.62,1.86,.63)-p)/ray;
    vec3 last=max(a,b);
    float path=min(last.x,min(last.y,last.z)),hop=max(.012,path/40.);
    float time=moonTint.w;
    vec3 sum=vec3(0.,0.,0.);float veil1=0.;
    for(int i=0;i<40;i++){
        float t=(float(i)+.5)*hop;
        if(t>path||veil1>.97)break;
        vec3 at=p+ray*t;
        if(logs(at)<0.)break;
        vec3 cell=(floor(at*36.)+.5)/36.;
        float h=burning(cell,time);
        float thick=0.;vec3 c=vec3(0.,0.,0.);
        if(h>0.){
            float hue=clamp(h*1.55-.12*(cell.y-.6),0.,1.);
            c=ember(hue);
            // Gas burns blue where it leaves the wood.
            c=mix(c,vec3(.20,.34,1.),.55*smoothstep(.20,.02,h)*smoothstep(.80,.66,cell.y));
            thick=(3.+46.*h)*hop;
        }else if(cell.y>1.05){
            float s=soft(vec3(cell.x*5.,cell.y*3.6-time*1.5,cell.z*5.))-.46;
            c=vec3(.115,.075,.085)+vec3(.20,.07,.02)*hearth.x*smoothstep(1.7,1.,cell.y);
            thick=max(0.,s)*7.*hop*smoothstep(1.05,1.45,cell.y)*hearth.x;
        }
        float cover=(1.-veil1)*(1.-exp(-thick));
        sum+=c*cover;veil1+=cover;
    }
    return vec4(sum/max(.001,veil1),veil1);
}
// A candle flame or a tongue under the pot, inside a box twice its size.
vec4 taper(vec3 place,vec3 facing,vec3 look){
    if(dot(facing,look)<=0.)return vec4(0.,0.,0.,0.);
    float size=max(.001,mid.w);
    vec3 p=(place-mid.xyz)/size,ray=-look+vec3(.00001,.00001,.00001);
    vec3 last=max((vec3(-1.,-1.,-1.)-p)/ray,(vec3(1.,1.,1.)-p)/ray);
    float path=min(last.x,min(last.y,last.z)),hop=path/18.;
    float seed=hash3(floor(mid.xyz*7.)+vec3(300.,300.,300.))*40.,time=moonTint.w;
    vec3 sum=vec3(0.,0.,0.);float veil1=0.;
    for(int i=0;i<18;i++){
        vec3 at=(floor((p+ray*((float(i)+.5)*hop))*13.)+.5)/13.;
        float y=at.y*.5+.5;
        float gust=soft(vec3(seed,time*2.3,1.))-.5,quick=soft(vec3(seed,time*7.,9.))-.5;
        float tall=.86+.26*gust+.12*quick;
        float u=y/max(.2,tall);
        at.x-=(gust*.55+quick*.22)*u*u;at.z-=(soft(vec3(seed+9.,time*2.,4.))-.5)*.5*u*u;
        float girth=.40*sqrt(clamp(u*3.2,0.,1.))*pow(clamp(1.-u,0.,1.),.72);
        float h=1.-length(at.xz)/max(.02,girth);
        if(h>0.&&u<1.){
            vec3 c=ember(.36+.75*h+.10*(1.-u));
            c=mix(c,vec3(.24,.42,1.),.85*smoothstep(.20,.05,u));
            float cover=(1.-veil1)*(1.-exp(-(3.5+9.*h)*hop*(.35+.65*smoothstep(0.,.25,u))));
            sum+=c*cover;veil1+=cover;
        }
    }
    return vec4(sum/max(.001,veil1),veil1);
}
vec3 coals(vec3 place,vec3 N,vec3 base,float grain){
    vec3 p=place-HOME;
    vec3 cell=(floor(place*46.)+.5)/46.;
    float time=moonTint.w;
    // The pot's own coals never go out.
    float heat=length(p-vec3(-4.,.7,0.))<1.2?hearth.w:.85;
    float burn=length(p-vec3(-4.,.7,0.))<1.2?hearth.x:.35;
    float breath=soft(cell*5.+vec3(0.,-time*.35,time*.22));
    float crack=1.-smoothstep(.0,.17,abs(soft(cell*9.+vec3(3.,1.,7.))-.5));
    float under=.35+.65*clamp(.5-.7*N.y,0.,1.)+.35*smoothstep(.72,.60,p.y);
    float glow1=heat*clamp(crack*(.08+1.0*breath)*(.45+.75*under)+(breath-.50)*1.5*under,0.,1.);
    float ash=smoothstep(.55,.95,N.y)*(1.-glow1)*(.35+.65*grain);
    vec3 skin=mix(base,vec3(.46,.42,.42),ash*.55)*(.16+.70*burn*vec3(1.,.62,.36));
    return mix(skin,ember(.12+.80*glow1),smoothstep(.06,.34,glow1))*(.82+.40*grain);
}
vec4 smoke(vec2 at,float size,vec3 heart,float fog){
    vec2 cell=(floor(at*9.)+.5)/9.;
    float n=soft(vec3(cell*2.1+heart.xz*.7,moonTint.w*.35+heart.y*.4));
    float a=clamp(1.15-length(cell)*1.25+(n-.5)*1.5,0.,1.);
    vec3 c=mix(vec3(.24,.23,.36),vec3(.47,.49,.68),clamp(.5+.5*cell.y+(n-.5),0.,1.));
    return vec4(c,a*.62*smoothstep(1.75,.45,size)*smoothstep(.10,.34,size)*(1.-.6*fog));
}
'''
noise='''
float hash3(vec3 p){
    p=fract(p*vec3(.1031,.103,.0973));
    p+=dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z);
}
'''
# Neighbouring cells must differ strongly, or the pigment shows a seam at the origin.
speck='''
float hash3(vec3 p){
    p=fract(p*vec3(.7531,.6189,.5437)+vec3(.71,.113,.419));
    p+=dot(p,p.yzx+19.19);
    return fract((p.x+p.y)*p.z);
}
'''
sky='''
float soft(vec3 p){
    vec3 i=floor(p),f=fract(p);
    f=f*f*(3.-2.*f);
    i+=vec3(200.,200.,200.);
    return mix(mix(mix(hash3(i),hash3(i+vec3(1.,0.,0.)),f.x),mix(hash3(i+vec3(0.,1.,0.)),hash3(i+vec3(1.,1.,0.)),f.x),f.y),
               mix(mix(hash3(i+vec3(0.,0.,1.)),hash3(i+vec3(1.,0.,1.)),f.x),mix(hash3(i+vec3(0.,1.,1.)),hash3(i+vec3(1.,1.,1.)),f.x),f.y),f.z);
}
// Everything far away fades to this, so ridges stack up into the night.
vec3 horizon(vec3 ray){
    float h=clamp(ray.y,-.2,1.);
    vec3 low=mix(vec3(.205,.250,.470),vec3(.275,.260,.500),.5+.5*sin(atan2(ray.x,ray.z)*2.+.6));
    return mix(low,vec3(.120,.125,.345),smoothstep(-.02,.42,h));
}
vec3 heaven(vec3 ray){
    float h=clamp(ray.y,0.,1.);
    vec3 night=mix(horizon(ray),vec3(.040,.038,.150),smoothstep(.10,.80,h));
    // A river of far stars, painted in the same small blocks as everything else.
    vec3 grid=floor(ray*150.)/150.;
    float along=dot(grid,normalize(vec3(.55,.42,-.72)));
    float cloud=soft(grid*5.)*.6+soft(grid*13.)*.4;
    float river=exp(-along*along*16.)*smoothstep(.30,.75,cloud)*smoothstep(.05,.40,h);
    night+=vec3(.150,.120,.270)*river;
    // Slow green curtains over the northern ridge.
    float a=atan2(grid.x,grid.z);
    float fold=.27+.07*sin(a*3.+moonTint.w*.05)+.04*sin(a*7.-moonTint.w*.08);
    float curtain=smoothstep(fold-.03,fold+.02,h)*exp(-max(0.,h-fold)*7.)*smoothstep(-.35,.75,grid.z)*(.45+.55*soft(vec3(a*9.,moonTint.w*.12,1.)));
    night+=vec3(.030,.200,.185)*curtain*1.5;
    float star=hash3(floor(ray*330.)+vec3(400.,400.,400.));
    float bright=hash3(floor(ray*210.)+vec3(700.,700.,700.));
    float blink=.75+.25*sin(moonTint.w*2.+star*900.);
    night+=vec3(.74,.77,.92)*step(.9968-.0040*river,star)*smoothstep(.02,.25,h)*blink;
    night+=vec3(.95,.90,.78)*step(.99955,bright)*smoothstep(.05,.3,h)*blink;
    return night;
}
'''
common='uniform vec3 eye; uniform float clarity; uniform vec4 lamps['+str(LAMPS*2)+']; uniform vec4 moon,moonTint,moonLean,hearth;'
pixel=pixel.replace('LAMPCOUNT',str(LAMPS))
v='''#version 330
in vec3 vertexPosition,vertexNormal;
in vec4 vertexColor;
uniform mat4 mvp,matModel;
uniform vec4 moonTint;
out vec4 color;
out vec3 place,facing,local;
out float kind;
flat out vec4 mid;
void main(){
    vec3 flip=vec3(1.,1.,-1.);
    mid=vec4((matModel*vec4(0.,0.,0.,1.)).xyz*flip,length(matModel[0].xyz));
    vec3 vertexAt=vertexPosition;
    float tag=vertexColor.a*255.;
    vec3 world=(matModel*vec4(vertexAt,1.)).xyz*flip;
'''+wind+'''
    vertexAt+=sway;
    gl_Position=mvp*vec4(vertexAt,1.);
    place=(matModel*vec4(vertexAt,1.)).xyz*flip;
    facing=(matModel*vec4(vertexNormal,0.)).xyz*flip;
    color=vertexColor;local=vertexPosition*flip;kind=tag;
}'''
f='''#version 330
#define atan2 atan
in vec4 color;
in vec3 place,facing,local;
in float kind;
flat in vec4 mid;
out vec4 finalColor;
uniform sampler2D texture1;
#define HOME vec3(-13.,0.,-8.)
#define LOOK(s,uv) textureLod(s,uv,0.)
'''+common+speck+house+sky+light+flames+'vec4 paint(){'+pixel+'}\nvoid main(){finalColor=paint();}'
(res/'Grove/fernVS.txt').write_text(v)
(res/'Grove/fernFS.txt').write_text(f)
def cg(s):
    return re.sub(r'\bfract\(','frac(',s.replace('vec','float')).replace('mix(','lerp(')
for fx in (False,True):
    name='Firefly' if fx else 'Lantern'
    code='Shader "Pond/'+name+'" { SubShader { Pass {\n'+('ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Off' if fx else '')+'''
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    struct outputData { float4 pos:SV_POSITION; float4 c:TEXCOORD0; float3 at:TEXCOORD1; float3 p:TEXCOORD2; float3 n:TEXCOORD3; float tag:TEXCOORD4; nointerpolation float4 mid:TEXCOORD5; };
    #define HOME float3(-13.,0.,-8.)
    #define LOOK(s,uv) tex2Dlod(s,float4(uv,0.,0.))
    sampler2D texture1;
    '''+cg(common+speck+house+sky+light)+cg(flames).replace('vec4 taper','float4 taper').replace('taper(float3 place,float3 facing,float3 look)','taper(float3 place,float3 facing,float3 look,float4 mid)')+'''
    outputData vert(appdata_full v){
        outputData o;
        float3 vertexAt=v.vertex.xyz;
        float tag=v.color.a*255.;
        float3 world=mul(unity_ObjectToWorld,float4(vertexAt,1.)).xyz;
    '''+cg(wind)+'''
        vertexAt+=sway;
        o.pos=UnityObjectToClipPos(vertexAt);
        o.at=mul(unity_ObjectToWorld,float4(vertexAt,1.)).xyz;
        o.n=mul((float3x3)unity_ObjectToWorld,v.normal);
        o.c=v.color;o.p=v.vertex.xyz;o.tag=tag;
        o.mid=float4(mul(unity_ObjectToWorld,float4(0.,0.,0.,1.)).xyz,length(float3(unity_ObjectToWorld[0][0],unity_ObjectToWorld[1][0],unity_ObjectToWorld[2][0])));return o;
    }
    float4 frag(outputData i):SV_Target{
        float4 color=i.c;float3 place=i.at,facing=i.n,local=i.p;float kind=i.tag;float4 mid=i.mid;
    '''+cg(pixel).replace('taper(place,facing,look)','taper(place,facing,look,mid)')+'''
    }
    ENDCG
} } }
'''
    (res/(name+'.shader')).write_text(code)


# Draws one view from a flame into its berth. The vertex stage does its own projection, so both
# backends share the layout. Glass, glows and fire let light through.
hidden='''
    if(kind>.5&&kind<7.5||kind>12.5)discard;
    if(max(abs(view.x),abs(view.y))*.985>view.z||length(view)<window1.w)discard;
'''
(res/'Grove/umbraVS.txt').write_text('''#version 330
in vec3 vertexPosition;
in vec4 vertexColor;
uniform mat4 matModel;
uniform vec3 beam,beamX,beamY,beamZ;
uniform vec4 window1;   // Berth corner, size, nearest caster
out vec3 view;
out float kind;
void main(){
    vec3 d=(matModel*vec4(vertexPosition,1.)).xyz*vec3(1.,1.,-1.)-beam;
    view=vec3(dot(d,beamX),dot(d,beamY),dot(d,beamZ));kind=vertexColor.a*255.;
    vec2 middle=(window1.xy+window1.z*.5)/2048.-1.;
    gl_Position=vec4(middle*view.z+view.xy*(.985*window1.z/4096.),view.z*1.00401-.08016,view.z);
}''')
(res/'Grove/umbraFS.txt').write_text('''#version 330
in vec3 view;
in float kind;
uniform vec4 window1;
out vec4 finalColor;
void main(){'''+hidden+'''    finalColor=vec4(length(view)/32.,0.,0.,1.);
}''')
(res/'Umbra.shader').write_text('''Shader "Pond/Umbra" { SubShader { Cull Off
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    float4 beam,beamX,beamY,beamZ,window1;
    struct outputData { float4 pos:SV_POSITION; float3 view:TEXCOORD0; float tag:TEXCOORD1; };
    float4 settle(float4 p){
        // Match OpenGL's texture layout, and whichever way this platform's depth runs.
        #if UNITY_UV_STARTS_AT_TOP
        p.y=-p.y;
        #endif
        #if defined(UNITY_REVERSED_Z)
        p.z=(p.w-p.z)*.5;
        #elif UNITY_UV_STARTS_AT_TOP
        p.z=(p.w+p.z)*.5;
        #endif
        return p;
    }
    ENDCG
    Pass {
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    outputData vert(appdata_full v){
        outputData o;
        float3 d=mul(unity_ObjectToWorld,float4(v.vertex.xyz,1.)).xyz-beam.xyz;
        o.view=float3(dot(d,beamX.xyz),dot(d,beamY.xyz),dot(d,beamZ.xyz));o.tag=v.color.a*255.;
        float2 middle=(window1.xy+window1.z*.5)/2048.-1.;
        o.pos=settle(float4(middle*o.view.z+o.view.xy*(.985*window1.z/4096.),o.view.z*1.00401-.08016,o.view.z));
        return o;
    }
    float4 frag(outputData i):SV_Target{
        float3 view=i.view;float kind=i.tag;
        '''+cg(hidden).strip()+'''
        return float4(length(view)/32.,0.,0.,1.);
    }
    ENDCG
    }
    // Clears one berth with a unit square.
    Pass { ZTest Always
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    outputData vert(appdata_full v){
        outputData o;o.view=float3(0.,0.,0.);o.tag=0.;
        o.pos=settle(float4((window1.xy+window1.z*(v.vertex.xy*.5+.5))/2048.-1.,1.,1.));
        return o;
    }
    float4 frag(outputData i):SV_Target{return float4(1.,0.,0.,1.);}
    ENDCG
    }
} }
''')

# The moon and the water it floats in. The surface traces its own reflected and refracted
# rays against the moon, staves and floor, then looks up everything outside in a live probe.
lunar='''
uniform vec3 eye,axisX,axisY,axisZ;
uniform vec4 orb;   // Centre, radius
uniform vec4 pool;  // Water level, water radius, time, stillness
uniform vec4 glow;  // Tint, brightness
uniform vec4 mood;  // Alarm, hurt, phase, probe available
'''
trace='''
vec3 moonColor(vec3 n,vec3 E){
    vec3 l=vec3(dot(n,axisX),dot(n,axisY),dot(n,axisZ));
    vec4 t=LOOK(texture0,vec2(atan(l.z,l.x)*.15915494+.5,asin(clamp(l.y,-1.,1.))*.31830989+.5));
    vec3 east=normalize(vec3(-l.z,.0001,l.x));
    vec3 north=normalize(vec3(.0001,1.,0.)-l*l.y);
    vec3 b=normalize(l-east*(t.g-.502)*2.6-north*(t.b-.502)*2.6);
    b=axisX*b.x+axisY*b.y+axisZ*b.z;
    // The phase faces every viewer alike, so the moon reads as a clock.
    vec3 V=normalize(eye-orb.xyz);
    vec3 side=normalize(cross(vec3(0.,1.,0.),V+vec3(.001,0.,.001)));
    float a=(1.-mood.z)*2.25+.42;
    vec3 sun=normalize(V*cos(a)+side*sin(a)+vec3(0.,.30,0.));
    float inc=dot(b,sun);
    float day=smoothstep(-.10,.24,inc);
    float limb=max(0.,dot(n,E));
    vec3 c=glow.rgb*(pow(t.r,1.25)*day*(.94+.60*max(0.,inc)));
    c+=mix(vec3(.23,.30,.58),glow.rgb*.45,.12+.45*mood.x)*(t.r*(1.-day)*(.55+.55*dot(b,V)));
    c*=.80+.20*limb;
    c+=glow.rgb*(pow(1.-limb,3.)*.26);
    float pulse=.5+.5*sin(pool.z*(2.+4.5*mood.x)+l.y*8.+l.x*5.);
    vec3 silver=mix(vec3(1.,.47,.16),vec3(.55,1.,.84),pool.w);
    c+=silver*(t.a*(.10+mood.x*(.45+.75*pulse)+.8*mood.y+.5*pool.w));
    return c*(1.+.55*mood.y);
}
float ball(vec3 o,vec3 d){
    vec3 q=o-orb.xyz;
    float b=dot(q,d),h=b*b-dot(q,q)+orb.w*orb.w;
    if(h<0.)return -1.;
    return -b-sqrt(h);
}
float barrel(vec3 o,vec3 d,float r){
    float a=max(.00001,dot(d.xz,d.xz)),b=dot(o.xz,d.xz),c=dot(o.xz,o.xz)-r*r;
    return (-b+sqrt(max(0.,b*b-a*c)))/a;
}
vec3 stave(vec3 p,vec3 n){
    float a=atan(p.z,p.x)*2.5464791+.5;
    float id=floor(a),f=a-id;
    float seam=smoothstep(0.,.06,f)*smoothstep(1.,.94,f);
    float shade=hash3(vec3(id+31.,7.,3.));
    float grain=hash3(floor(vec3(f*7.+id*13.+40.,p.y*31.+50.,id+20.)))*.5+hash3(floor(vec3(f*21.+id*13.+40.,p.y*9.+50.,id+20.)))*.5;
    vec3 c=mix(vec3(.36,.20,.13),vec3(.60,.36,.20),shade)*(.66+.6*grain)*mix(.30,1.,seam);
    vec3 m=orb.xyz-p;
    float lit=(.30+max(0.,dot(n,normalize(m))))*glow.w/(1.+7.*dot(m,m));
    return c*(vec3(.30,.31,.42)+glow.rgb*lit*1.25);
}
vec3 sky(vec3 P,vec3 R){
    vec3 far=mix(vec3(.27,.29,.56),vec3(.040,.038,.150),sqrt(clamp(R.y,0.,1.)));
    // Correct for parallax: neighbours in the probe stand a few metres away.
    vec3 q=normalize(P+R*4.-vec3(0.,1.05,0.));
    vec2 uv=vec2(q.x,-q.z)/(max(.05,q.y)*2.7474774);
    float edge=max(abs(uv.x),abs(uv.y));
    vec3 seen=LOOK(texture2,uv*.5+.5).rgb;
    return mix(far,seen,mood.w*(1.-smoothstep(.86,.99,edge)));
}
vec3 water(vec3 P){
    vec4 w=LOOK(texture1,P.xz/1.44+.5);
    float time=pool.z,calm=1.-.88*pool.w;
    vec2 q=P.xz;
    vec2 fine=vec2(cos(q.x*41.+q.y*17.+time*3.1)+.7*cos(q.x*67.-q.y*39.-time*4.3),
                   cos(q.y*47.-q.x*21.-time*2.7)+.7*cos(q.y*71.+q.x*33.+time*3.9))*(.011*calm);
    vec3 N=normalize(vec3(-w.g-fine.x,1.,-w.b-fine.y));
    vec3 E=normalize(eye-P);
    float face=max(.02,dot(N,E));
    // Schlick, with a slightly raised floor so the night sky reads against the glow below.
    float fresnel=.10+.90*pow(1.-face,4.);

    // Down through the surface.
    vec3 d=refract(-E,N,.7502);
    float bed=(.17-P.y)/min(-.02,d.y),wall=barrel(P,d,pool.y-.02),t=min(bed,wall);
    float hit=ball(P+d*.002,d);
    vec3 under;
    if(hit>0.&&hit<t){
        t=hit;
        vec3 n=normalize(P+d*t-orb.xyz);
        under=moonColor(n,-d);
        float curve=LOOK(texture1,(P.xz+d.xz*t)/1.44+.5).a;
        under*=.86+.14/max(.45,abs(1.+max(0.,pool.x-P.y-d.y*t)*.25*curve));
    }else{
        vec3 b=P+d*t;
        vec3 n=vec3(0.,1.,0.);
        if(wall<bed)n=normalize(vec3(-b.x,.18,-b.z));
        under=stave(b,n);
        // Ripples act as lenses. Their curvature gathers light into moving bands.
        float depth=max(0.,pool.x-b.y);
        float curve=LOOK(texture1,b.xz/1.44+.5).a
            +calm*(3.6*sin(b.x*23.+time*1.7+2.*sin(b.z*15.-time))+3.6*sin(b.z*21.-time*1.4+2.*sin(b.x*17.+b.y*9.+time)));
        float focus=1./max(.22,abs(1.+depth*.25*curve));
        under*=.62+.46*focus;
    }
    vec3 haze=exp(vec3(-2.1,-.80,-.50)*t);
    float nearest=clamp(dot(orb.xyz-P,d),0.,t);
    float gap=max(0.,length(P+d*nearest-orb.xyz)-orb.w);
    vec3 milk=glow.rgb*vec3(.62,.90,1.)*(.17*glow.w*exp(-gap*8.5));
    under=under*haze+(milk+vec3(.010,.032,.060))*(vec3(1.,1.,1.)-exp(vec3(-2.6,-2.6,-2.6)*t));

    // And off it.
    vec3 R=reflect(-E,N);
    R=normalize(vec3(R.x,max(.02,R.y),R.z));
    vec3 over;
    hit=ball(P,R);
    if(hit>0.)over=moonColor(normalize(P+R*hit-orb.xyz),-R);
    else{
        float out1=barrel(P,R,.700);
        vec3 b=P+R*out1;
        if(b.y<1.)over=stave(b,normalize(vec3(-b.x,0.,-b.z)));
        else over=sky(P,R);
    }
    vec3 c=mix(under,over,fresnel);
    vec3 key=normalize(vec3(-.58,.82,.24));
    c+=vec3(.62,.70,.95)*pow(max(0.,dot(R,key)),260.);
    // Water climbs whatever it touches.
    float touch=abs(length(P-orb.xyz)-orb.w);
    c+=glow.rgb*(.42*exp(-touch*85.));
    c+=vec3(.10,.13,.17)*exp(-max(0.,pool.y-length(P.xz))*70.);
    return c;
}
vec3 lunarPaint(vec3 P,vec3 n){
    float far=length(P-eye);
    float fog=1.-exp(-pow(far*.0150,1.55));
    vec3 c;
    if(kind>6.5)c=water(P);
    else{
        n=normalize(n);
        c=moonColor(n,normalize(eye-P));
        float above=P.y-pool.x;
        if(orb.y<pool.x+.6&&above<.22){
            float web=sin(P.x*31.+pool.z*2.1+2.*sin(P.y*27.-pool.z))*sin(P.z*29.-pool.z*1.7+2.*sin(P.y*23.+pool.z));
            c+=glow.rgb*(.14*max(0.,web)*(1.-above/.22)*(1.-.8*pool.w));
            c*=mix(.80,1.,smoothstep(.0,.028,above));
        }
        fog*=.6*(1.-.75*smoothstep(6.,20.,orb.y));
    }
    return mix(c,vec3(.27,.29,.56),fog);
}
'''
lv='''#version 330
in vec3 vertexPosition,vertexNormal;
in vec4 vertexColor;
uniform mat4 mvp,matModel;
uniform sampler2D texture1;
out vec3 place,facing;
out float kind;
void main(){
    vec3 flip=vec3(1.,1.,-1.),p=vertexPosition;
    kind=vertexColor.a*255.;
    vec3 world=(matModel*vec4(p,1.)).xyz*flip;
    if(kind>6.5){
        float h=textureLod(texture1,world.xz/1.44+.5,0.).r;
        p.y+=h;world.y+=h;
    }
    place=world;facing=(matModel*vec4(vertexNormal,0.)).xyz*flip;
    gl_Position=mvp*vec4(p,1.);
}'''
lf='''#version 330
#define LOOK(s,uv) textureLod(s,uv,0.)
in vec3 place,facing;
in float kind;
out vec4 finalColor;
uniform sampler2D texture0,texture1,texture2;
'''+lunar+noise+trace+'''
void main(){finalColor=vec4(lunarPaint(place,facing),1.);}'''
(res/'Grove/lunaVS.txt').write_text(lv)
(res/'Grove/lunaFS.txt').write_text(lf)
body=cg(trace).replace('atan(','atan2(').replace('lunarPaint(float3 P,float3 n)','lunarPaint(float3 P,float3 n,float kind)')
(res/'Lunar.shader').write_text('''Shader "Pond/Lunar" { SubShader { Pass {
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    #define LOOK(s,uv) tex2Dlod(s,float4(uv,0.,0.))
    sampler2D texture0,texture1,texture2;
    struct outputData { float4 pos:SV_POSITION; float3 place:TEXCOORD0; float3 facing:TEXCOORD1; float tag:TEXCOORD2; };
    '''+cg(lunar+noise)+body+'''
    outputData vert(appdata_full v){
        outputData o;
        o.tag=v.color.a*255.;
        float4 world=mul(unity_ObjectToWorld,float4(v.vertex.xyz,1.));
        if(o.tag>6.5)world.y+=LOOK(texture1,world.xz/1.44+.5).r;
        o.place=world.xyz;o.facing=UnityObjectToWorldNormal(v.normal);
        o.pos=mul(UNITY_MATRIX_VP,world);
        return o;
    }
    float4 frag(outputData i):SV_Target{return float4(lunarPaint(i.place,i.facing,i.tag),1.);}
    ENDCG
} } }
''')
