Shader "EMS/ContactShadow"
{
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A a){V o;o.p=TransformObjectToHClip(a.p.xyz);o.uv=a.uv;return o;}
 half4 frag(V i):SV_Target{
 float2 p=(i.uv-.5)*float2(1.4,2);
 float body=exp(-pow(p.x/.24,4)-pow((p.y-.18)/.53,4));
 float legs=exp(-pow((abs(p.x)-.12)/.09,4)-pow((p.y+.52)/.35,4));
 float head=exp(-dot((p-float2(0,.73))/float2(.12,.14),(p-float2(0,.73))/float2(.12,.14)));
 return half4(.015,.02,.025,saturate(max(body,max(legs,head)))*.16);
 }
 ENDHLSL
 }}
}
