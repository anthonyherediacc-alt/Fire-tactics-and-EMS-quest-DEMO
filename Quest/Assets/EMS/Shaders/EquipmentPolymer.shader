Shader "EMS/EquipmentPolymer" {
 Properties {
  [MainColor] _BaseColor("Polymer tint and opacity",Color)=(.7,.9,.85,.18)
  _Smoothness("Smoothness",Range(0,1))=.72
  [Enum(UnityEngine.Rendering.CullMode)] _Cull("Face culling",Float)=2
 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"} Pass {
 Tags {"LightMode"="UniversalForward"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull [_Cull]
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.5
 #pragma multi_compile _ XR_HARD_OCCLUSION XR_SOFT_OCCLUSION
 #pragma multi_compile _ XR_LINEAR_DEPTH
 #pragma multi_compile_instancing
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "EMSDepthOcclusion.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor;float _Smoothness;
 CBUFFER_END
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){V o=(V)0;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);return o;}
 struct F {half4 color:SV_Target;uint coverage:SV_Coverage;};
 F frag(V i,bool front:SV_IsFrontFace){
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float visibility=EMSDepthVisibility(i.world,unity_StereoEyeIndex);clip(visibility-.001);
  float3 n=normalize(i.normal)*(front?1:-1);float3 view=GetWorldSpaceNormalizeViewDir(i.world);
  InputData input=(InputData)0;input.positionWS=i.world;input.normalWS=n;input.viewDirectionWS=view;input.bakedGI=SampleSH(n);input.shadowMask=half4(1,1,1,1);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);input.vertexLighting=VertexLighting(i.world,n);
  SurfaceData surface=(SurfaceData)0;surface.albedo=_BaseColor.rgb;surface.smoothness=_Smoothness;surface.occlusion=1;surface.alpha=1;surface.normalTS=half3(0,0,1);
  F o;o.color=UniversalFragmentPBR(input,surface);
  // A slight edge tint keeps thin clear material legible without opaque face coverage.
  o.color.a=saturate(_BaseColor.a+.20*pow(1-abs(dot(n,view)),3));o.coverage=EMSDepthCoverage(visibility);return o;
 }
 ENDHLSL
 } }
}
