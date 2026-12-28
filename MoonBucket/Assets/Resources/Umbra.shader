Shader "Pond/Umbra" { SubShader { Cull Off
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
        if(kind>.5&&kind<7.5||kind>12.5)discard;
    if(max(abs(view.x),abs(view.y))*.985>view.z||length(view)<window1.w)discard;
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
