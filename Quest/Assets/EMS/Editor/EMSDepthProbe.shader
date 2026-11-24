Shader "Hidden/EMS/DepthProbe" {
Properties { _Eye("Eye",Int)=0 _TestPoint("World sample",Vector)=(0,0,2,1) }
SubShader { Tags {"RenderPipeline"="UniversalPipeline"} Pass { ZTest Always ZWrite Off Cull Off
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ XR_HARD_OCCLUSION XR_SOFT_OCCLUSION
#pragma multi_compile _ XR_LINEAR_DEPTH
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "../Shaders/EMSDepthOcclusion.hlsl"
int _Eye;float4 _TestPoint;
struct V{float4 p:SV_POSITION;};
V vert(uint id:SV_VertexID){V o;o.p=GetFullScreenTriangleVertexPosition(id);return o;}
float4 frag(V i):SV_Target {float v=EMSDepthVisibility(_TestPoint.xyz,_Eye);return float4(v,v,v,1);}
ENDHLSL
}}}
