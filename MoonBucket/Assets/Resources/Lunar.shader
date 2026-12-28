Shader "Pond/Lunar" { SubShader { Pass {
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    #define LOOK(s,uv) tex2Dlod(s,float4(uv,0.,0.))
    sampler2D texture0,texture1,texture2;
    struct outputData { float4 pos:SV_POSITION; float3 place:TEXCOORD0; float3 facing:TEXCOORD1; float tag:TEXCOORD2; };
    
uniform float3 eye,axisX,axisY,axisZ;
uniform float4 orb;   // Centre, radius
uniform float4 pool;  // Water level, water radius, time, stillness
uniform float4 glow;  // Tint, brightness
uniform float4 mood;  // Alarm, hurt, phase, probe available

float hash3(float3 p){
    p=frac(p*float3(.1031,.103,.0973));
    p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
}

float3 moonColor(float3 n,float3 E){
    float3 l=float3(dot(n,axisX),dot(n,axisY),dot(n,axisZ));
    float4 t=LOOK(texture0,float2(atan2(l.z,l.x)*.15915494+.5,asin(clamp(l.y,-1.,1.))*.31830989+.5));
    float3 east=normalize(float3(-l.z,.0001,l.x));
    float3 north=normalize(float3(.0001,1.,0.)-l*l.y);
    float3 b=normalize(l-east*(t.g-.502)*2.6-north*(t.b-.502)*2.6);
    b=axisX*b.x+axisY*b.y+axisZ*b.z;
    // The phase faces every viewer alike, so the moon reads as a clock.
    float3 V=normalize(eye-orb.xyz);
    float3 side=normalize(cross(float3(0.,1.,0.),V+float3(.001,0.,.001)));
    float a=(1.-mood.z)*2.25+.42;
    float3 sun=normalize(V*cos(a)+side*sin(a)+float3(0.,.30,0.));
    float inc=dot(b,sun);
    float day=smoothstep(-.10,.24,inc);
    float limb=max(0.,dot(n,E));
    float3 c=glow.rgb*(pow(t.r,1.25)*day*(.94+.60*max(0.,inc)));
    c+=lerp(float3(.23,.30,.58),glow.rgb*.45,.12+.45*mood.x)*(t.r*(1.-day)*(.55+.55*dot(b,V)));
    c*=.80+.20*limb;
    c+=glow.rgb*(pow(1.-limb,3.)*.26);
    float pulse=.5+.5*sin(pool.z*(2.+4.5*mood.x)+l.y*8.+l.x*5.);
    float3 silver=lerp(float3(1.,.47,.16),float3(.55,1.,.84),pool.w);
    c+=silver*(t.a*(.10+mood.x*(.45+.75*pulse)+.8*mood.y+.5*pool.w));
    return c*(1.+.55*mood.y);
}
float ball(float3 o,float3 d){
    float3 q=o-orb.xyz;
    float b=dot(q,d),h=b*b-dot(q,q)+orb.w*orb.w;
    if(h<0.)return -1.;
    return -b-sqrt(h);
}
float barrel(float3 o,float3 d,float r){
    float a=max(.00001,dot(d.xz,d.xz)),b=dot(o.xz,d.xz),c=dot(o.xz,o.xz)-r*r;
    return (-b+sqrt(max(0.,b*b-a*c)))/a;
}
float3 stave(float3 p,float3 n){
    float a=atan2(p.z,p.x)*2.5464791+.5;
    float id=floor(a),f=a-id;
    float seam=smoothstep(0.,.06,f)*smoothstep(1.,.94,f);
    float shade=hash3(float3(id+31.,7.,3.));
    float grain=hash3(floor(float3(f*7.+id*13.+40.,p.y*31.+50.,id+20.)))*.5+hash3(floor(float3(f*21.+id*13.+40.,p.y*9.+50.,id+20.)))*.5;
    float3 c=lerp(float3(.36,.20,.13),float3(.60,.36,.20),shade)*(.66+.6*grain)*lerp(.30,1.,seam);
    float3 m=orb.xyz-p;
    float lit=(.30+max(0.,dot(n,normalize(m))))*glow.w/(1.+7.*dot(m,m));
    return c*(float3(.30,.31,.42)+glow.rgb*lit*1.25);
}
float3 sky(float3 P,float3 R){
    float3 far=lerp(float3(.27,.29,.56),float3(.040,.038,.150),sqrt(clamp(R.y,0.,1.)));
    // Correct for parallax: neighbours in the probe stand a few metres away.
    float3 q=normalize(P+R*4.-float3(0.,1.05,0.));
    float2 uv=float2(q.x,-q.z)/(max(.05,q.y)*2.7474774);
    float edge=max(abs(uv.x),abs(uv.y));
    float3 seen=LOOK(texture2,uv*.5+.5).rgb;
    return lerp(far,seen,mood.w*(1.-smoothstep(.86,.99,edge)));
}
float3 water(float3 P){
    float4 w=LOOK(texture1,P.xz/1.44+.5);
    float time=pool.z,calm=1.-.88*pool.w;
    float2 q=P.xz;
    float2 fine=float2(cos(q.x*41.+q.y*17.+time*3.1)+.7*cos(q.x*67.-q.y*39.-time*4.3),
                   cos(q.y*47.-q.x*21.-time*2.7)+.7*cos(q.y*71.+q.x*33.+time*3.9))*(.011*calm);
    float3 N=normalize(float3(-w.g-fine.x,1.,-w.b-fine.y));
    float3 E=normalize(eye-P);
    float face=max(.02,dot(N,E));
    // Schlick, with a slightly raised floor so the night sky reads against the glow below.
    float fresnel=.10+.90*pow(1.-face,4.);

    // Down through the surface.
    float3 d=refract(-E,N,.7502);
    float bed=(.17-P.y)/min(-.02,d.y),wall=barrel(P,d,pool.y-.02),t=min(bed,wall);
    float hit=ball(P+d*.002,d);
    float3 under;
    if(hit>0.&&hit<t){
        t=hit;
        float3 n=normalize(P+d*t-orb.xyz);
        under=moonColor(n,-d);
        float curve=LOOK(texture1,(P.xz+d.xz*t)/1.44+.5).a;
        under*=.86+.14/max(.45,abs(1.+max(0.,pool.x-P.y-d.y*t)*.25*curve));
    }else{
        float3 b=P+d*t;
        float3 n=float3(0.,1.,0.);
        if(wall<bed)n=normalize(float3(-b.x,.18,-b.z));
        under=stave(b,n);
        // Ripples act as lenses. Their curvature gathers light into moving bands.
        float depth=max(0.,pool.x-b.y);
        float curve=LOOK(texture1,b.xz/1.44+.5).a
            +calm*(3.6*sin(b.x*23.+time*1.7+2.*sin(b.z*15.-time))+3.6*sin(b.z*21.-time*1.4+2.*sin(b.x*17.+b.y*9.+time)));
        float focus=1./max(.22,abs(1.+depth*.25*curve));
        under*=.62+.46*focus;
    }
    float3 haze=exp(float3(-2.1,-.80,-.50)*t);
    float nearest=clamp(dot(orb.xyz-P,d),0.,t);
    float gap=max(0.,length(P+d*nearest-orb.xyz)-orb.w);
    float3 milk=glow.rgb*float3(.62,.90,1.)*(.17*glow.w*exp(-gap*8.5));
    under=under*haze+(milk+float3(.010,.032,.060))*(float3(1.,1.,1.)-exp(float3(-2.6,-2.6,-2.6)*t));

    // And off it.
    float3 R=reflect(-E,N);
    R=normalize(float3(R.x,max(.02,R.y),R.z));
    float3 over;
    hit=ball(P,R);
    if(hit>0.)over=moonColor(normalize(P+R*hit-orb.xyz),-R);
    else{
        float out1=barrel(P,R,.700);
        float3 b=P+R*out1;
        if(b.y<1.)over=stave(b,normalize(float3(-b.x,0.,-b.z)));
        else over=sky(P,R);
    }
    float3 c=lerp(under,over,fresnel);
    float3 key=normalize(float3(-.58,.82,.24));
    c+=float3(.62,.70,.95)*pow(max(0.,dot(R,key)),260.);
    // Water climbs whatever it touches.
    float touch=abs(length(P-orb.xyz)-orb.w);
    c+=glow.rgb*(.42*exp(-touch*85.));
    c+=float3(.10,.13,.17)*exp(-max(0.,pool.y-length(P.xz))*70.);
    return c;
}
float3 lunarPaint(float3 P,float3 n,float kind){
    float far=length(P-eye);
    float fog=1.-exp(-pow(far*.0150,1.55));
    float3 c;
    if(kind>6.5)c=water(P);
    else{
        n=normalize(n);
        c=moonColor(n,normalize(eye-P));
        float above=P.y-pool.x;
        if(orb.y<pool.x+.6&&above<.22){
            float web=sin(P.x*31.+pool.z*2.1+2.*sin(P.y*27.-pool.z))*sin(P.z*29.-pool.z*1.7+2.*sin(P.y*23.+pool.z));
            c+=glow.rgb*(.14*max(0.,web)*(1.-above/.22)*(1.-.8*pool.w));
            c*=lerp(.80,1.,smoothstep(.0,.028,above));
        }
        fog*=.6*(1.-.75*smoothstep(6.,20.,orb.y));
    }
    return lerp(c,float3(.27,.29,.56),fog);
}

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
