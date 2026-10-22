Shader "EMS/PatientSurface" {
 Properties { _BaseColor("Base color",Color)=(.5,.3,.2,1) _Clothing("Clothing opening",Float)=0 _Skin("Skin wound",Float)=0 _Patch("Exposed surface",Float)=0 _Blood("Blood",Range(0,1))=.6 _Staining("Staining",Range(0,1))=.65 _Wetness("Wound wetness",Range(0,1))=.35 _WoundRadius("Radius",Float)=.019 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {
 Tags {"LightMode"="UniversalForward"} Cull Back
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor;float _Clothing,_Skin,_Patch,_Blood,_WoundRadius,_Staining,_Wetness;float4 _WoundCenter;float4x4 _PatientWorldToLocal;
 CBUFFER_END
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;};
 struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;};
 V vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz-a.normalOS*.003*_Patch);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);return o;}
 half4 frag(V i):SV_Target {
 float3 p=mul(_PatientWorldToLocal,float4(i.world,1)).xyz;
 float2 q=(p.xz-_WoundCenter.xz)/max(_WoundRadius,.001);q.y*=.75;
 float r=length(q);float irregular=1+.13*sin(q.x*7+q.y*9)+.06*cos(q.y*21);
 float front=step(.09,p.y);
 if(_Clothing>.5 && front>.5)clip(r-1.65*irregular);
 if(_Patch>.5){clip(front-.5);clip(1.8*irregular-r);}
 float3 c=_BaseColor.rgb;
 float stain=(1-smoothstep(2,4,r))*front*_Staining*_Blood;
 if(_Clothing>.5)c=lerp(c,float3(.12,.015,.012),stain*.75);
 if(_Skin>.5){float bruise=(1-smoothstep(1,2.5,r))*front;c=lerp(c,float3(.28,.07,.055),bruise*.65);float core=(1-smoothstep(.55,1.1*irregular,r))*front;c=lerp(c,float3(.12,.012,.009),core);}
 Light l=GetMainLight();float ndl=saturate(dot(normalize(i.normal),l.direction));float3 ambient=SampleSH(normalize(i.normal));
 float3 halfway=normalize(l.direction+GetWorldSpaceNormalizeViewDir(i.world));
 float wet=pow(saturate(dot(normalize(i.normal),halfway)),48)*_Wetness*_Skin*front*(1-smoothstep(1,2.5,r));
 return half4(c*(ambient+l.color*(.18+.82*ndl))+l.color*wet*.35,1);
 }
 ENDHLSL
 } }
}


