Shader "EMS/ContactShadow"
{
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.5
 #pragma multi_compile _ XR_HARD_OCCLUSION XR_SOFT_OCCLUSION
 #pragma multi_compile _ XR_LINEAR_DEPTH
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "EMSDepthOcclusion.hlsl"
 struct A{float4 p:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){V o=(V)0;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.world=TransformObjectToWorld(a.p.xyz);o.p=TransformWorldToHClip(o.world);o.uv=a.uv;return o;}
 half4 frag(V i):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float2 p=(i.uv-.5)*float2(1.4,2);
 float body=exp(-pow(p.x/.24,4)-pow((p.y-.18)/.53,4));
 float legs=exp(-pow((abs(p.x)-.12)/.09,4)-pow((p.y+.52)/.35,4));
 float head=exp(-dot((p-float2(0,.73))/float2(.12,.14),(p-float2(0,.73))/float2(.12,.14)));
 return half4(.015,.02,.025,saturate(max(body,max(legs,head)))*.16*EMSDepthVisibility(i.world,unity_StereoEyeIndex));
 }
 ENDHLSL
 }}
}
