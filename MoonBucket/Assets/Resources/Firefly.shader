Shader "Pond/Firefly" { SubShader { Pass {
ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Off
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    struct outputData { float4 pos:SV_POSITION; float4 c:TEXCOORD0; float3 mist:TEXCOORD1; float3 p:TEXCOORD2; float tag:TEXCOORD3; };
    uniform float3 eye; uniform float4 lamps[12];
float hash3(float3 p){
    p=frac(p*float3(.1031,.103,.0973));
    p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
}

    outputData vert(appdata_full v){
        outputData o;
        o.pos=UnityObjectToClipPos(v.vertex);
        float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
        float3 normal=UnityObjectToWorldNormal(v.normal);
        float3 base=v.color.rgb;
        float tag=v.color.a*255.;
        float4 color;float3 air;
    
    float distanceToEye=length(world-eye);
    float3 N=normalize(normal);
    float3 look=normalize(eye-world);
    float mine=clamp(-eye.y*.15,0.,1.);
    float fog=1.-exp(-pow(distanceToEye*lerp(.030,.066,mine),1.67));
    float haze=clamp(.45-.6*look.y+.12*sin(world.x*.31+world.z*.32),0.,1.);
    float3 mist=lerp(float3(.20,.21,.37),float3(.46,.5,.78),haze);
    mist=lerp(mist,float3(.22,.135,.29),mine);
    float3 key=normalize(float3(-.58,.82,.24));
    float light=max(dot(N,key),0.);
    float rim=pow(1.-max(0.,dot(N,look)),3.);
    float3 lit=float3(.54,.53,.68)+float3(.28,.31,.46)*light+float3(.14,.145,.185)*N.y;
    lit*=1.-mine*.27;
    float3 fire=float3(0.,0.,0.);
    for(int j=0;j<12;j++){
        float3 d=lamps[j].xyz-world;
        float power=lamps[j].w;
        float fall=max(0.,1.-length(d)/max(.01,abs(power)));
        float incidence=max(0.,dot(N,normalize(d+float3(.001,.001,.001))));
        fire+=fall*fall*(.34+1.12*incidence)*(power<0.?float3(.50,.31,1.02):float3(1.53,.86,.34));
    }
    fire+=mine*float3(.38,.32,.29)*max(0.,1.-distanceToEye*.15);
    float3 rgb=base*(lit+fire)+float3(.13,.16,.25)*rim*(.18+light)+fire*.033;
    if(tag>.5)rgb=base*1.02+float3(.057,.038,.027);
    if(tag>1.5)rgb=base;
    // Moonlit canopy shadows, with a soft toe in the foreground.
    float dapple=.50+.21*sin(world.x*1.38+world.z*.49)+.22*cos(world.z*1.46-world.x*.77)+.07*sin(world.x*4.+world.y);
    if(tag<.5){
        rgb*=lerp(.73,1.04,dapple);
        rgb+=float3(.039,.033,.043);
        rgb=rgb/(1.+max(0.,max(rgb.r,max(rgb.g,rgb.b))-.81)*.67);
    }
    color=float4(rgb,fog);
    if(tag>3.5)mist=world-eye;
    air=mist;

        o.c=color;o.mist=air;o.p=v.vertex.xyz;o.tag=tag;return o;
    }
    float4 frag(outputData i):SV_Target{
        float4 color=i.c;float3 air=i.mist,local=i.p;float kind=i.tag;
    
    if(kind>4.5){
        float x=local.x+.153*local.y;
        float cone=clamp(.67-.28*local.y-abs(x),0.,1.);
        float beams=.61+.19*sin(x*17.)+.1*sin(x*31.)+.065*cos(x*47.);
        return float4(.68,.75,1.,cone*beams*clamp(1.-abs(local.y),0.,1.)*.36);
    }
    if(kind>3.5){
        float3 ray=normalize(air);
        float h=clamp(ray.y,0.,1.);
        float3 night=lerp(float3(.43,.46,.73),float3(.068,.055,.19),sqrt(h));
        float stars=hash3(floor(ray*447.));
        night+=float3(.64,.66,.73)*smoothstep(.997,1.,stars)*h;
        return float4(night,1.);
    }
    if(kind>1.5){
        float r=length(local.xy);
        float a=clamp(1.-r,0.,1.);
        if(kind<2.5)return float4(color.rgb,a*a*a*(1.-color.a)*.56);
        return float4(.048,.029,.067,.73*a*(1.-color.a));
    }
    float3 q=floor(local*(length(local)<.57?59.:19.));
    float grain=hash3(q)*.155+hash3(floor(q*.333))*.175+hash3(floor(q*.11))*.151;
    float3 ink=color.rgb*(.697+grain*1.27);
    if(kind>.5)ink=lerp(color.rgb,ink,.37);
    return float4(lerp(ink,air,color.a),1.);

    }
    ENDCG
} } }
