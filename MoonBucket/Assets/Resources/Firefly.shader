Shader "Pond/Firefly" { SubShader { Pass {
ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Off
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    struct outputData { float4 pos:SV_POSITION; float4 c:TEXCOORD0; float3 at:TEXCOORD1; float3 p:TEXCOORD2; float3 n:TEXCOORD3; float tag:TEXCOORD4; nointerpolation float4 mid:TEXCOORD5; };
    #define HOME float3(-13.,0.,-8.)
    #define LOOK(s,uv) tex2Dlod(s,float4(uv,0.,0.))
    sampler2D texture1;
    uniform float3 eye; uniform float clarity; uniform float4 lamps[32]; uniform float4 moon,moonTint,moonLean,hearth;
float hash3(float3 p){
    p=frac(p*float3(.7531,.6189,.5437)+float3(.71,.113,.419));
    p+=dot(p,p.yzx+19.19);
    return frac((p.x+p.y)*p.z);
}

float indoors(float3 p){
    float2 d=abs(p.xz-float2(-13.,-8.));
    return step(max(d.x,d.y),4.68)*step(.3,p.y)*step(p.y,7.2-.584*d.x);
}

float soft(float3 p){
    float3 i=floor(p),f=frac(p);
    f=f*f*(3.-2.*f);
    i+=float3(200.,200.,200.);
    return lerp(lerp(lerp(hash3(i),hash3(i+float3(1.,0.,0.)),f.x),lerp(hash3(i+float3(0.,1.,0.)),hash3(i+float3(1.,1.,0.)),f.x),f.y),
               lerp(lerp(hash3(i+float3(0.,0.,1.)),hash3(i+float3(1.,0.,1.)),f.x),lerp(hash3(i+float3(0.,1.,1.)),hash3(i+float3(1.,1.,1.)),f.x),f.y),f.z);
}
// Everything far away fades to this, so ridges stack up into the night.
float3 horizon(float3 ray){
    float h=clamp(ray.y,-.2,1.);
    float3 low=lerp(float3(.205,.250,.470),float3(.275,.260,.500),.5+.5*sin(atan2(ray.x,ray.z)*2.+.6));
    return lerp(low,float3(.120,.125,.345),smoothstep(-.02,.42,h));
}
float3 heaven(float3 ray){
    float h=clamp(ray.y,0.,1.);
    float3 night=lerp(horizon(ray),float3(.040,.038,.150),smoothstep(.10,.80,h));
    // A river of far stars, painted in the same small blocks as everything else.
    float3 grid=floor(ray*150.)/150.;
    float along=dot(grid,normalize(float3(.55,.42,-.72)));
    float cloud=soft(grid*5.)*.6+soft(grid*13.)*.4;
    float river=exp(-along*along*16.)*smoothstep(.30,.75,cloud)*smoothstep(.05,.40,h);
    night+=float3(.150,.120,.270)*river;
    // Slow green curtains over the northern ridge.
    float a=atan2(grid.x,grid.z);
    float fold=.27+.07*sin(a*3.+moonTint.w*.05)+.04*sin(a*7.-moonTint.w*.08);
    float curtain=smoothstep(fold-.03,fold+.02,h)*exp(-max(0.,h-fold)*7.)*smoothstep(-.35,.75,grid.z)*(.45+.55*soft(float3(a*9.,moonTint.w*.12,1.)));
    night+=float3(.030,.200,.185)*curtain*1.5;
    float star=hash3(floor(ray*330.)+float3(400.,400.,400.));
    float bright=hash3(floor(ray*210.)+float3(700.,700.,700.));
    float blink=.75+.25*sin(moonTint.w*2.+star*900.);
    night+=float3(.74,.77,.92)*step(.9968-.0040*river,star)*smoothstep(.02,.25,h)*blink;
    night+=float3(.95,.90,.78)*step(.99955,bright)*smoothstep(.05,.3,h)*blink;
    return night;
}

float3 linear3(float3 c){return pow(max(c,float3(0.,0.,0.)),float3(2.2,2.2,2.2));}
float3 display3(float3 c){return pow(max(c,float3(0.,0.,0.)),float3(.4545,.4545,.4545));}
// Bright light rolls off like film, and the hottest part pales.
float3 film(float3 c){
    float m=max(c.r,max(c.g,c.b));
    float held=m<.66?m:.66+.40*(1.-exp(-(m-.66)/.52));
    c*=held/max(.001,m);
    return lerp(c,float3(held,held,held),.34*smoothstep(1.,2.6,m));
}
float4 berth(float slot){
    if(slot<1.5)return float4(0.,0.,1024.,3.);
    float s=slot-2.,row=floor(s*.5+.01);
    if(slot<5.5)return float4(1536.*(s-2.*row),2048.+1024.*row,512.,3.);
    return float4(3072.,1536.*(slot-6.),512.,2.);
}
float nearest1(float3 d,float4 b){
    float3 a=abs(d);float side;float2 uv;
    if(a.x>=a.y&&a.x>=a.z){side=d.x>0.?0.:1.;uv=float2(d.z,d.y)/max(.0001,a.x);}
    else if(a.y>=a.z){side=d.y>0.?2.:3.;uv=float2(d.x,d.z)/max(.0001,a.y);}
    else{side=d.z>0.?4.:5.;uv=float2(d.x,d.y)/max(.0001,a.z);}
    float row=floor(side/b.w+.01);
    float2 cell=float2(side-row*b.w,row);
    return LOOK(texture1,(b.xy+(cell+uv*.4925+.5)*b.z)/4096.).r*32.;
}
// How much of a flame a point can see. The hearth is a broad fire, so its shadows
// are crisp at the foot of a chair and melt away across the room.
float shade(float3 at,float3 from,float slot,float slack){
    float3 d=at-from;float far=length(d);
    float4 b=berth(slot);
    float3 a=d/max(.001,far);
    float3 x=normalize(cross(a,abs(a.y)<.9?float3(0.,1.,0.):float3(1.,0.,0.))),y=cross(x,a);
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

float3 ember(float h){
    h=floor(clamp(h,0.,1.)*7.+.5)/7.;
    float3 c=lerp(float3(.50,.045,.020),float3(1.,.27,.035),smoothstep(.02,.34,h));
    c=lerp(c,float3(1.,.66,.15),smoothstep(.30,.64,h));
    return lerp(c,float3(1.,.95,.68),smoothstep(.62,1.,h));
}
float rodGap(float3 p,float3 a,float3 b,float r){
    float3 d=b-a;return length(p-a-d*clamp(dot(p-a,d)/dot(d,d),0.,1.))-r;
}
// The same three logs house.py lays on the grate.
float logs(float3 p){
    return min(min(rodGap(p,float3(-4.08,.70,-.46),float3(-4.02,.71,.46),.085),
                   rodGap(p,float3(-3.84,.70,-.43),float3(-3.88,.70,.45),.075)),
                   rodGap(p,float3(-4.00,.86,-.36),float3(-3.91,.84,.40),.070));
}
float burning(float3 p,float time){
    float power=hearth.x;
    float y=(p.y-.62)/(.30+.80*power*(1.+.20*hearth.z));
    float lift=max(0.,y);
    // The draught leans the tips, and slow eddies push the body about.
    float3 q=p;
    q.z+=hearth.y*lift*lift*.20+.10*lift*(soft(float3(p.z*1.7,p.y*2.1-time*1.5,time*.5))-.5);
    q.x+=.10*lift*(soft(float3(p.z*2.+7.,p.y*2.6-time*1.7,time*.4+5.))-.5);
    // Four roots along the logs, each climbing and dying back in its own time.
    float crest=-9.;
    for(int i=0;i<4;i++){
        float k=float(i);
        float root=-.36+.24*k+.035*sin(time*(1.1+.23*k)+k*2.);
        float tall=.60+.44*soft(float3(k*7.,time*(1.25+.2*k),2.))+(i==1||i==2?.18:-.10);
        float girth=.185*(1.-.60*clamp(lift/tall,0.,1.));
        float off=length(float2((q.z-root)/girth,(q.x+3.96)/(girth*1.05)));
        crest=max(crest,1.22-off*.80-1.02*pow(lift/tall,1.35));
    }
    float lick=soft(float3(q.x*8.,q.y*5.2-time*3.6,q.z*8.))*.62+soft(float3(q.x*17.,q.y*11.-time*6.4,q.z*17.+3.))*.38;
    float h=crest+(lick-.55)*(.50+1.15*min(lift,1.2));
    return h*smoothstep(-.02,.05,p.y-.58)*smoothstep(0.,.12,power);
}
float4 blaze(float3 place,float3 facing,float3 look){
    if(dot(facing,look)<=0.||hearth.x<.01)return float4(0.,0.,0.,0.);
    float3 p=place-HOME,ray=-look+float3(.00001,.00001,.00001);
    float3 a=(float3(-4.31,.57,-.63)-p)/ray,b=(float3(-3.62,1.86,.63)-p)/ray;
    float3 last=max(a,b);
    float path=min(last.x,min(last.y,last.z)),hop=max(.012,path/40.);
    float time=moonTint.w;
    float3 sum=float3(0.,0.,0.);float veil1=0.;
    for(int i=0;i<40;i++){
        float t=(float(i)+.5)*hop;
        if(t>path||veil1>.97)break;
        float3 at=p+ray*t;
        if(logs(at)<0.)break;
        float3 cell=(floor(at*36.)+.5)/36.;
        float h=burning(cell,time);
        float thick=0.;float3 c=float3(0.,0.,0.);
        if(h>0.){
            float hue=clamp(h*1.55-.12*(cell.y-.6),0.,1.);
            c=ember(hue);
            // Gas burns blue where it leaves the wood.
            c=lerp(c,float3(.20,.34,1.),.55*smoothstep(.20,.02,h)*smoothstep(.80,.66,cell.y));
            thick=(3.+46.*h)*hop;
        }else if(cell.y>1.05){
            float s=soft(float3(cell.x*5.,cell.y*3.6-time*1.5,cell.z*5.))-.46;
            c=float3(.115,.075,.085)+float3(.20,.07,.02)*hearth.x*smoothstep(1.7,1.,cell.y);
            thick=max(0.,s)*7.*hop*smoothstep(1.05,1.45,cell.y)*hearth.x;
        }
        float cover=(1.-veil1)*(1.-exp(-thick));
        sum+=c*cover;veil1+=cover;
    }
    return float4(sum/max(.001,veil1),veil1);
}
// A candle flame or a tongue under the pot, inside a box twice its size.
float4 taper(float3 place,float3 facing,float3 look,float4 mid){
    if(dot(facing,look)<=0.)return float4(0.,0.,0.,0.);
    float size=max(.001,mid.w);
    float3 p=(place-mid.xyz)/size,ray=-look+float3(.00001,.00001,.00001);
    float3 last=max((float3(-1.,-1.,-1.)-p)/ray,(float3(1.,1.,1.)-p)/ray);
    float path=min(last.x,min(last.y,last.z)),hop=path/18.;
    float seed=hash3(floor(mid.xyz*7.)+float3(300.,300.,300.))*40.,time=moonTint.w;
    float3 sum=float3(0.,0.,0.);float veil1=0.;
    for(int i=0;i<18;i++){
        float3 at=(floor((p+ray*((float(i)+.5)*hop))*13.)+.5)/13.;
        float y=at.y*.5+.5;
        float gust=soft(float3(seed,time*2.3,1.))-.5,quick=soft(float3(seed,time*7.,9.))-.5;
        float tall=.86+.26*gust+.12*quick;
        float u=y/max(.2,tall);
        at.x-=(gust*.55+quick*.22)*u*u;at.z-=(soft(float3(seed+9.,time*2.,4.))-.5)*.5*u*u;
        float girth=.40*sqrt(clamp(u*3.2,0.,1.))*pow(clamp(1.-u,0.,1.),.72);
        float h=1.-length(at.xz)/max(.02,girth);
        if(h>0.&&u<1.){
            float3 c=ember(.36+.75*h+.10*(1.-u));
            c=lerp(c,float3(.24,.42,1.),.85*smoothstep(.20,.05,u));
            float cover=(1.-veil1)*(1.-exp(-(3.5+9.*h)*hop*(.35+.65*smoothstep(0.,.25,u))));
            sum+=c*cover;veil1+=cover;
        }
    }
    return float4(sum/max(.001,veil1),veil1);
}
float3 coals(float3 place,float3 N,float3 base,float grain){
    float3 p=place-HOME;
    float3 cell=(floor(place*46.)+.5)/46.;
    float time=moonTint.w;
    // The pot's own coals never go out.
    float heat=length(p-float3(-4.,.7,0.))<1.2?hearth.w:.85;
    float burn=length(p-float3(-4.,.7,0.))<1.2?hearth.x:.35;
    float breath=soft(cell*5.+float3(0.,-time*.35,time*.22));
    float crack=1.-smoothstep(.0,.17,abs(soft(cell*9.+float3(3.,1.,7.))-.5));
    float under=.35+.65*clamp(.5-.7*N.y,0.,1.)+.35*smoothstep(.72,.60,p.y);
    float glow1=heat*clamp(crack*(.08+1.0*breath)*(.45+.75*under)+(breath-.50)*1.5*under,0.,1.);
    float ash=smoothstep(.55,.95,N.y)*(1.-glow1)*(.35+.65*grain);
    float3 skin=lerp(base,float3(.46,.42,.42),ash*.55)*(.16+.70*burn*float3(1.,.62,.36));
    return lerp(skin,ember(.12+.80*glow1),smoothstep(.06,.34,glow1))*(.82+.40*grain);
}
float4 smoke(float2 at,float size,float3 heart,float fog){
    float2 cell=(floor(at*9.)+.5)/9.;
    float n=soft(float3(cell*2.1+heart.xz*.7,moonTint.w*.35+heart.y*.4));
    float a=clamp(1.15-length(cell)*1.25+(n-.5)*1.5,0.,1.);
    float3 c=lerp(float3(.24,.23,.36),float3(.47,.49,.68),clamp(.5+.5*cell.y+(n-.5),0.,1.));
    return float4(c,a*.62*smoothstep(1.75,.45,size)*smoothstep(.10,.34,size)*(1.-.6*fog));
}

    outputData vert(appdata_full v){
        outputData o;
        float3 vertexAt=v.vertex.xyz;
        float tag=v.color.a*255.;
        float3 world=mul(unity_ObjectToWorld,float4(vertexAt,1.)).xyz;

    float3 sway=float3(0.,0.,0.);
    if(tag>7.5&&tag<8.5){
        float gust=.55+.45*sin(world.x*.07+world.z*.05+moonTint.w*.5);
        float reach=.042*clamp(vertexAt.y,0.,1.)+.010*max(0.,vertexAt.y-1.);
        sway=float3(sin(world.x*.7+world.z*.45+moonTint.w*1.7),0.,cos(world.z*.8-world.x*.3+moonTint.w*1.3))*(reach*gust);
    }

        vertexAt+=sway;
        o.pos=UnityObjectToClipPos(vertexAt);
        o.at=mul(unity_ObjectToWorld,float4(vertexAt,1.)).xyz;
        o.n=mul((float3x3)unity_ObjectToWorld,v.normal);
        o.c=v.color;o.p=v.vertex.xyz;o.tag=tag;
        o.mid=float4(mul(unity_ObjectToWorld,float4(0.,0.,0.,1.)).xyz,length(float3(unity_ObjectToWorld[0][0],unity_ObjectToWorld[1][0],unity_ObjectToWorld[2][0])));return o;
    }
    float4 frag(outputData i):SV_Target{
        float4 color=i.c;float3 place=i.at,facing=i.n,local=i.p;float kind=i.tag;float4 mid=i.mid;

    // Depth below ground. The caverns are twelve metres apart: shale, jade, ember.
    float mine=clamp(-eye.y*.15,0.,1.);
    float deep=clamp((1.52-eye.y)*.0833333,1.,3.);
    float3 cave=lerp(lerp(float3(.175,.130,.365),float3(.055,.245,.255),clamp(deep-1.,0.,1.)),float3(.360,.110,.080),clamp(deep-2.,0.,1.));
    float far=length(place-eye);
    float3 look=(eye-place)/max(.001,far);
    float fog=1.-exp(-pow(far*lerp(.0118,.0190,mine)*clarity,1.55));
    // Mist lies low between the distant trunks.
    fog=max(fog,(1.-mine)*.55*exp(-abs(place.y)*.30)*smoothstep(16.,62.,far)*clarity);
    fog=min(fog,lerp(.87,.965,mine));

    if(kind>12.5&&kind<13.5)return blaze(place,facing,look);
    if(kind>13.5&&kind<14.5)return taper(place,facing,look,mid);
    if(kind>15.5&&kind<16.5)return smoke(local.xy,mid.w,mid.xyz,fog);
    if(kind>1.5&&kind<7.5){
        if(kind>6.5){
            // Light standing in the mouth of the bucket.
            float h=local.y*.5+.5;
            float w=abs(local.x)/(.30+.62*h);
            float body=clamp(1.-w,0.,1.);
            float rays=.72+.17*sin(local.x*15./(.4+h)+moonTint.w*.7)+.11*sin(local.x*33./(.4+h)-moonTint.w*1.1);
            return float4(moonTint.rgb,body*body*rays*pow(1.-h,1.6)*smoothstep(0.,.05,h)*moonLean.z);
        }
        if(kind>5.5){
            float a=clamp(1.-length(local.xy),0.,1.);
            return float4(moonTint.rgb,a*a*a*(1.-fog)*moonLean.w);
        }
        if(kind>4.5){
            float x=local.x+.153*local.y;
            float cone=clamp(.67-.28*local.y-abs(x),0.,1.);
            float beams=.61+.19*sin(x*17.)+.1*sin(x*31.)+.065*cos(x*47.);
            return float4(.58,.68,1.,cone*beams*clamp(1.-abs(local.y),0.,1.)*.36);
        }
        if(kind>3.5)return float4(heaven(normalize(place-eye)),1.);
        float a=clamp(1.-length(local.xy),0.,1.);
        if(kind<2.5)return float4(color.rgb,a*a*a*(1.-fog)*.56);
        return float4(.030,.018,.060,.78*a*(1.-fog));
    }

    float3 N=normalize(facing);
    float3 base=color.rgb;
    // Hot air wavers in front of the fireback.
    float3 hot=place-HOME;
    float haze=hearth.x*step(hot.x,-4.25)*step(-4.5,hot.x)*step(abs(hot.z),.70)*step(hot.y,2.);
    float3 weave=local+float3(0.,0.,haze*.018*sin(hot.y*13.-moonTint.w*9.));
    float3 q=floor(weave*(length(local)<.57?59.:19.));
    float grain=hash3(q)*.155+hash3(floor(q*.333+.5))*.175+hash3(floor(q*.11+.5))*.151;

    // Lights land on the same blocky lattice as the pigment.
    float3 at=lerp(floor(place*9.+.5)/9.,place,step(length(local),.57));
    if(kind>8.5&&kind<12.5)at=float3(floor(place.x*6.)/6.,place.y,floor(place.z*6.)/6.);
    float time=moonTint.w;
    float3 face=N;
    if(kind>8.5&&kind<9.5){
        face=normalize(float3(.045*sin(at.x*3.1+at.z*1.3+time*1.4)+.035*sin(at.x*7.3-time*2.1),1.,
                            .045*cos(at.z*2.7-at.x*.9+time*1.1)+.035*cos(at.z*6.1+time*1.8)));
    }
    if(kind>10.5&&kind<11.5)face=normalize(N+float3(.05*(hash3(float3(at.x*6.,7.,at.z*6.))-.5),0.,.05*(hash3(float3(at.z*6.,3.,at.x*6.))-.5)));
    float3 mirror=reflect(-look,face);
    float wet=0.;
    if(kind>8.5&&kind<9.5)wet=1.;
    if(kind>10.5&&kind<11.5)wet=smoothstep(.42,.66,soft(float3(place.x*.21,4.,place.z*.21)));

    // Slide each block back onto its own surface, or its shadow would come from inside the wall.
    float3 seat=at+N*dot(place-at,N);
    if(kind>16.5){
        // Slightly see-through: clearest face on, denser and brighter toward its edges.
        float front=step(0.,dot(N,look));
        float edge1=pow(1.-abs(dot(N,look)),2.);
        float cut1=.98+.30*dot(N,normalize(float3(-.45,.75,-.48)));
        float3 gem=(base*cut1+base*base*(.16+.75*edge1)+float3(.045,.035,.040))*(.86+.42*grain);
        gem+=float3(.55,.50,.60)*pow(max(0.,dot(N,normalize(look+float3(-.45,.75,-.30)))),22.);
        return float4(lerp(gem*lerp(.72,1.,front),horizon(-look),fog*.7),lerp(.20,.44+.38*edge1,front));
    }
    if(kind>14.5)return float4(lerp(coals(place,N,base,grain),horizon(-look),fog*.7),1.);
    float room=indoors(at);
    float3 fire=float3(0.,0.,0.),shine=float3(0.,0.,0.),gloss=float3(0.,0.,0.);
    for(int j=0;j<16;j++){
        float3 d=lamps[j].xyz-at;
        float reach=lamps[j].w;
        float4 lampTint=lamps[j+16];
        if(lampTint.a>.5){
            // A flame of known strength. It fades with the square of distance and casts shadows.
            d=lamps[j].xyz-seat;
            float far2=dot(d,d),edge=max(0.,1.-far2*far2/(reach*reach*reach*reach));
            float3 beam=d/sqrt(max(.0001,far2));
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
        float fall=.070*edge*edge/(away*away+.04)*lerp(1.,.08,abs(room-indoors(lamps[j].xyz)));
        float3 toward=normalize(d+float3(.001,.001,.001));
        fire+=lampTint.rgb*(fall*(.10+1.32*max(0.,dot(N,toward))));
        if(wet>.01){
            // Long streaks, as lanterns make on a wet floor.
            float3 r=normalize(float3(mirror.x,mirror.y*.62,mirror.z));
            float3 l=normalize(float3(toward.x,toward.y*.62,toward.z));
            float reachFar=max(0.,1.-length(d)/max(.01,reach*2.6));
            shine+=lampTint.rgb*(pow(max(0.,dot(r,l)),90.)*reachFar*.55);
        }
    }
    // The captive moon lights the clearing. The bucket hides it from the ground nearby,
    // and it throws most of its light down the lane it is listening to.
    float3 toMoon=moon.xyz-at;
    float moonFar=length(toMoon);
    float moonFall=max(0.,1.-moonFar/max(.01,moon.w));
    float spill=lerp(.40,1.22,smoothstep(-.34,.28,(at.y-1.)/max(.2,moonFar)));
    spill=lerp(spill,1.,smoothstep(1.3,2.2,moon.y));
    float2 outward=-toMoon.xz/max(.2,moonFar);
    float lobe=max(.35,1.+1.15*dot(outward,moonLean.xy));
    float3 silver=moonTint.rgb*((1.-.9*room)*1.46*moonFall*moonFall*spill*lobe*(.34+1.12*max(0.,dot(N,toMoon/max(.01,moonFar)))));
    // A witch carries a little light underground.
    silver+=mine*float3(.24,.23,.27)*max(0.,1.-far*.115);
    fire+=linear3(silver);
    // Many lamps together brighten a wall without bleaching it.
    fire*=lerp(1.,.62,mine)/(1.+lerp(.05,.30,mine)*(1.-room)*max(fire.r,max(fire.g,fire.b)));

    float3 key=normalize(float3(-.58,.82,.24));
    float light=max(dot(N,key),0.);
    float rim=pow(1.-max(0.,dot(N,look)),3.);
    float3 above=float3(.455,.445,.565)+float3(.31,.35,.49)*light+float3(.10,.115,.150)*N.y;
    float3 below=float3(.30,.29,.35)+cave*.72+float3(.10,.11,.14)*N.y+float3(.07,.07,.08)*dot(N,normalize(float3(.6,.2,-.5)));
    float3 lit=lerp(above,below,mine);
    float dapple=.50+.21*sin(place.x*1.38+place.z*.49)+.22*cos(place.z*1.46-place.x*.77)+.07*sin(place.x*4.+place.y);
    lit*=lerp(lerp(.70,1.06,dapple),1.,mine);

    // Indoors the night is only a tint, and firelight does the rest.
    lit=lerp(lit,float3(.225,.190,.235)+float3(.05,.045,.05)*N.y+float3(.05,.04,.045)*dot(N,float3(.5,.3,-.6)),room);
    if(room>.5){
        // What the hearthstone and floorboards throw back reaches the corners the flames cannot.
        float3 h=at-HOME;
        float3 patch1=float3(-2.7,.7,0.)-h;
        float near2=dot(patch1,patch1);
        float corner=1.;
        corner*=1.-.42*exp(-7.*max(0.,4.40-abs(h.x)))*step(abs(N.x),.5);
        corner*=1.-.42*exp(-7.*max(0.,4.40-abs(h.z)))*step(abs(N.z),.5);
        corner*=1.-.42*exp(-7.*max(0.,h.y-(h.y>3.4&&h.z<-.4?3.5:.5)))*step(abs(N.y),.5);
        lit*=lerp(1.,corner,.7);
        fire+=float3(1.,.47,.21)*(hearth.x*hearth.w*corner*(.85*(.5+.5*dot(N,patch1/sqrt(max(.01,near2))))/(1.+.30*near2)+.012));
    }
    // Glowing colours are added as light, then return to display values.
    float3 warm=display3(fire);
    float3 mist=lerp(horizon(-look),cave*(1.+.5*clamp(-look.y+.25,0.,1.)),mine);
    float3 rgb;
    if(kind>11.5){
        // Falling water.
        float along=place.y*5.+time*13.;
        float lane=floor((abs(N.x)>abs(N.z)?place.z:place.x)*7.);
        float strand=hash3(float3(lane+40.,floor(along*.6+hash3(float3(lane+9.,2.,1.))*9.),5.));
        rgb=base*(lit*.9+warm*.8)*(.55+.75*strand)+float3(.22,.28,.34)*step(.80,strand);
        return float4(lerp(rgb,mist,fog),1.);
    }
    if(kind>9.5&&kind<10.5){
        // Molten rock: dark plates drifting over the glow.
        float3 flow=float3(at.x*.42+time*.05,time*.07,at.z*.42-time*.035);
        float heat=soft(flow)*.62+soft(flow*2.7+float3(9.,3.,5.))*.38;
        float vein=1.-smoothstep(.0,.17,abs(heat-.5));
        rgb=lerp(base*.20,lerp(float3(1.,.27,.05),float3(1.,.78,.26),vein*vein),clamp(vein*1.15+.12*sin(time*.6+at.x),0.,1.));
        return float4(lerp(rgb,mist,fog*.72),1.);
    }
    if(kind>8.5&&kind<9.5){
        float fresnel=.14+.80*pow(1.-max(0.,dot(face,look)),3.);
        float3 up=normalize(float3(mirror.x,max(.03,mirror.y),mirror.z));
        float3 seen=lerp(heaven(up),cave*1.35+float3(.02,.03,.04),mine);
        rgb=lerp(base*(lit*.55+warm*.55),seen,fresnel)+display3(shine)*1.25;
        float glint=hash3(float3(at.x*6.+80.,floor(time*1.6),at.z*6.+80.));
        rgb+=float3(.35,.42,.52)*step(.9965,glint);
        return float4(lerp(rgb,mist,fog*.8),1.);
    }
    if(kind>.5&&kind<1.5){
        // Crystal, lantern glass and glowing caps keep their cut.
        float cut=.98+.30*dot(N,normalize(float3(-.45,.75,-.48)))+.09*sin(place.x*5.+place.y*7.);
        rgb=base*cut+base*base*(.16+.60*rim)+float3(.045,.035,.040);
        rgb*=.86+.42*grain;
        return float4(lerp(rgb,mist,fog*.70),1.);
    }
    rgb=base*lit+lerp(float3(.11,.14,.22),cave*.35,mine)*rim*(.20+light)*(1.-.8*room);
    // Years of smoke have blacked the firebox.
    float3 nook=abs(place-HOME-float3(-4.08,1.2,0.));
    fire*=1.-.68*step(nook.x,.385)*step(nook.y,.661)*step(nook.z,.672);
    float3 glowing=linear3(base)*fire+fire*.0012+(gloss*(.05+.22*grain)*room);
    if(kind>7.5&&kind<8.5){
        // Leaves let some light through and catch it on their edges.
        rgb+=base*(float3(.05,.08,.10)*(1.-mine));
        glowing+=linear3(base)*fire*.18;
    }
    if(kind>10.5){
        rgb*=1.-.34*wet;glowing*=1.-.55*wet;
        rgb+=wet*(cave*.55*pow(1.-max(0.,dot(N,look)),3.));
        glowing+=wet*shine*2.6;
    }
    rgb+=lerp(float3(.020,.020,.036),cave*.07,mine);
    rgb=film(display3(linear3(rgb)+glowing));
    rgb*=.697+grain*1.27;
    return float4(lerp(rgb,mist,fog),1.);

    }
    ENDCG
} } }
