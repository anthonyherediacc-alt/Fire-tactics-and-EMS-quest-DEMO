Shader "EMS/PatientSurface" {
 Properties {
  [MainColor] _BaseColor("Base color",Color)=(1,1,1,1) [MainTexture] _BaseMap("Source diffuse",2D)="white"{}
  _NormalMap("Clothing normal",2D)="bump"{} _NormalStrength("Normal strength",Range(0,1))=0
  _OcclusionMap("Source occlusion",2D)="white"{} _Cutoff("Alpha cutoff",Range(0,1))=0
  _Smoothness("Smoothness",Range(0,1))=.2 _Metallic("Metallic",Range(0,1))=0
  _Clothing("Clothing opening",Float)=0 _Skin("Skin wound",Float)=0 _Patch("Exposed surface",Float)=0
  _Blood("Blood",Range(0,1))=.6 _Staining("Staining",Range(0,1))=.65 _Wetness("Wound wetness",Range(0,1))=.35 _WoundRadius("Radius",Float)=.019
 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {
 Tags {"LightMode"="UniversalForward"} Cull Back
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.5
 #pragma multi_compile _ XR_HARD_OCCLUSION XR_SOFT_OCCLUSION
 #pragma multi_compile _ XR_LINEAR_DEPTH
 #pragma multi_compile_instancing
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "EMSDepthOcclusion.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 TEXTURE2D(_NormalMap);SAMPLER(sampler_NormalMap);
 TEXTURE2D(_OcclusionMap);SAMPLER(sampler_OcclusionMap);
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor;float4 _BaseMap_ST;float _NormalStrength,_Cutoff,_Smoothness,_Metallic;
 float _Clothing,_Skin,_Patch,_Blood,_WoundRadius,_Staining,_Wetness;float4 _WoundCenter;float4x4 _PatientWorldToLocal;
 CBUFFER_END
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;float4 tangent:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){V o=(V)0;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.world=TransformObjectToWorld(a.positionOS.xyz-a.normalOS*.003*_Patch);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.uv=TRANSFORM_TEX(a.uv,_BaseMap);o.tangent=float4(TransformObjectToWorldDir(a.tangentOS.xyz),a.tangentOS.w*GetOddNegativeScale());return o;}
 struct F {half4 color:SV_Target;uint coverage:SV_Coverage;};
 F frag(V i) {
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float visibility=EMSDepthVisibility(i.world,unity_StereoEyeIndex);clip(visibility-.001);
 half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);clip(tex.a-_Cutoff);
 float3 p=mul(_PatientWorldToLocal,float4(i.world,1)).xyz;
 float2 q=(p.xz-_WoundCenter.xz)/max(_WoundRadius,.001);q.y*=.75;
 float r=length(q);float irregular=1+.13*sin(q.x*7+q.y*9)+.06*cos(q.y*21);
 float front=step(.09,p.y);
 if(_Clothing>.5 && front>.5)clip(r-1.65*irregular);
 if(_Patch>.5){clip(front-.5);clip(1.8*irregular-r);}
 float3 c=_BaseColor.rgb*tex.rgb;
 float stain=(1-smoothstep(2,4,r))*front*_Staining*_Blood;
 if(_Clothing>.5)c=lerp(c,float3(.12,.015,.012),stain*.75);
 if(_Skin>.5){float bruise=(1-smoothstep(1,2.5,r))*front;c=lerp(c,float3(.28,.07,.055),bruise*.65);float core=(1-smoothstep(.55,1.1*irregular,r))*front;c=lerp(c,float3(.12,.012,.009),core);}
 float3 normal=normalize(i.normal);
 if(_NormalStrength>0 && dot(i.tangent.xyz,i.tangent.xyz)>.1){float3 n=UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,i.uv),_NormalStrength);float3 tangent=normalize(i.tangent.xyz);float3 bitangent=cross(normal,tangent)*i.tangent.w;normal=normalize(n.x*tangent+n.y*bitangent+n.z*normal);}
 InputData input=(InputData)0;input.positionWS=i.world;input.normalWS=normal;input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);input.shadowCoord=TransformWorldToShadowCoord(i.world);input.bakedGI=SampleSH(normal);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);input.shadowMask=half4(1,1,1,1);input.vertexLighting=VertexLighting(i.world,normal);
 SurfaceData surface=(SurfaceData)0;surface.albedo=c;surface.metallic=_Metallic;surface.smoothness=saturate(_Smoothness+_Wetness*_Skin*front*(1-smoothstep(1,2.5,r))*.4);surface.occlusion=SAMPLE_TEXTURE2D(_OcclusionMap,sampler_OcclusionMap,i.uv).r;surface.alpha=1;surface.normalTS=half3(0,0,1);
 F output;output.color=UniversalFragmentPBR(input,surface);output.color.a=1;output.coverage=EMSDepthCoverage(visibility);return output;
 }
 ENDHLSL
 } }
}
