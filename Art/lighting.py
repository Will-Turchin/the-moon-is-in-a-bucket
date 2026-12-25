"""Shared shading for Unity built-in and standalone OpenGL."""
from pathlib import Path
res=Path(__file__).resolve().parents[1]/'MoonBucket/Assets/Resources'
vertex='''
    float distanceToEye=length(world-eye);
    vec3 N=normalize(normal);
    vec3 look=normalize(eye-world);
    float mine=clamp(-eye.y*.15,0.,1.);
    float fog=1.-exp(-pow(distanceToEye*mix(.030,.066,mine),1.67));
    float haze=clamp(.45-.6*look.y+.12*sin(world.x*.31+world.z*.32),0.,1.);
    vec3 mist=mix(vec3(.20,.21,.37),vec3(.46,.5,.78),haze);
    mist=mix(mist,vec3(.22,.135,.29),mine);
    vec3 key=normalize(vec3(-.58,.82,.24));
    float light=max(dot(N,key),0.);
    float rim=pow(1.-max(0.,dot(N,look)),3.);
    vec3 lit=vec3(.54,.53,.68)+vec3(.28,.31,.46)*light+vec3(.14,.145,.185)*N.y;
    lit*=1.-mine*.27;
    vec3 fire=vec3(0.,0.,0.);
    for(int j=0;j<12;j++){
        vec3 d=lamps[j].xyz-world;
        float power=lamps[j].w;
        float fall=max(0.,1.-length(d)/max(.01,abs(power)));
        float incidence=max(0.,dot(N,normalize(d+vec3(.001,.001,.001))));
        fire+=fall*fall*(.34+1.12*incidence)*(power<0.?vec3(.50,.31,1.02):vec3(1.53,.86,.34));
    }
    fire+=mine*vec3(.38,.32,.29)*max(0.,1.-distanceToEye*.15);
    vec3 rgb=base*(lit+fire)+vec3(.13,.16,.25)*rim*(.18+light)+fire*.033;
    if(tag>.5)rgb=base*1.02+vec3(.057,.038,.027);
    if(tag>1.5)rgb=base;
    // Moonlit canopy shadows, with a soft toe in the foreground.
    float dapple=.50+.21*sin(world.x*1.38+world.z*.49)+.22*cos(world.z*1.46-world.x*.77)+.07*sin(world.x*4.+world.y);
    if(tag<.5){
        rgb*=mix(.73,1.04,dapple);
        rgb+=vec3(.039,.033,.043);
        rgb=rgb/(1.+max(0.,max(rgb.r,max(rgb.g,rgb.b))-.81)*.67);
    }
    color=vec4(rgb,fog);
    if(tag>3.5)mist=world-eye;
    air=mist;
'''
pixel='''
    if(kind>4.5){
        float x=local.x+.153*local.y;
        float cone=clamp(.67-.28*local.y-abs(x),0.,1.);
        float beams=.61+.19*sin(x*17.)+.1*sin(x*31.)+.065*cos(x*47.);
        return vec4(.68,.75,1.,cone*beams*clamp(1.-abs(local.y),0.,1.)*.36);
    }
    if(kind>3.5){
        vec3 ray=normalize(air);
        float h=clamp(ray.y,0.,1.);
        vec3 night=mix(vec3(.43,.46,.73),vec3(.068,.055,.19),sqrt(h));
        float stars=hash3(floor(ray*447.));
        night+=vec3(.64,.66,.73)*smoothstep(.997,1.,stars)*h;
        return vec4(night,1.);
    }
    if(kind>1.5){
        float r=length(local.xy);
        float a=clamp(1.-r,0.,1.);
        if(kind<2.5)return vec4(color.rgb,a*a*a*(1.-color.a)*.56);
        return vec4(.048,.029,.067,.73*a*(1.-color.a));
    }
    vec3 q=floor(local*(length(local)<.57?59.:19.));
    float grain=hash3(q)*.155+hash3(floor(q*.333))*.175+hash3(floor(q*.11))*.151;
    vec3 ink=color.rgb*(.697+grain*1.27);
    if(kind>.5)ink=mix(color.rgb,ink,.37);
    return vec4(mix(ink,air,color.a),1.);
'''
noise='''
float hash3(vec3 p){
    p=fract(p*vec3(.1031,.103,.0973));
    p+=dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z);
}
'''
common='uniform vec3 eye; uniform vec4 lamps[12];'
v='''#version 330
in vec3 vertexPosition,vertexNormal;
in vec4 vertexColor;
uniform mat4 mvp,matModel;
out vec4 color;
out vec3 air,local;
out float kind;
'''+common+'''
void main(){
    gl_Position=mvp*vec4(vertexPosition,1.);
    vec3 flip=vec3(1.,1.,-1.);
    vec3 world=(matModel*vec4(vertexPosition,1.)).xyz*flip;
    vec3 normal=(matModel*vec4(vertexNormal,0.)).xyz*flip;
    vec3 base=vertexColor.rgb;
    float tag=vertexColor.a*255.;
    local=vertexPosition*flip;kind=tag;
'''+vertex+'}'
f='''#version 330
in vec4 color;
in vec3 air,local;
in float kind;
out vec4 finalColor;
'''+noise+'vec4 paint(){'+pixel+'}\nvoid main(){finalColor=paint();}'
(res/'Grove/fernVS.txt').write_text(v)
(res/'Grove/fernFS.txt').write_text(f)
def cg(s):
    return s.replace('vec','float').replace('fract(','frac(').replace('mix(','lerp(')
for fx in (False,True):
    name='Firefly' if fx else 'Lantern'
    code='Shader "Pond/'+name+'" { SubShader { Pass {\n'+('ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Off' if fx else '')+'''
    CGPROGRAM
    #pragma target 3.5
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    struct outputData { float4 pos:SV_POSITION; float4 c:TEXCOORD0; float3 mist:TEXCOORD1; float3 p:TEXCOORD2; float tag:TEXCOORD3; };
    '''+cg(common+noise)+'''
    outputData vert(appdata_full v){
        outputData o;
        o.pos=UnityObjectToClipPos(v.vertex);
        float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
        float3 normal=UnityObjectToWorldNormal(v.normal);
        float3 base=v.color.rgb;
        float tag=v.color.a*255.;
        float4 color;float3 air;
    '''+cg(vertex)+'''
        o.c=color;o.mist=air;o.p=v.vertex.xyz;o.tag=tag;return o;
    }
    float4 frag(outputData i):SV_Target{
        float4 color=i.c;float3 air=i.mist,local=i.p;float kind=i.tag;
    '''+cg(pixel)+'''
    }
    ENDCG
} } }
'''
    (res/(name+'.shader')).write_text(code)

