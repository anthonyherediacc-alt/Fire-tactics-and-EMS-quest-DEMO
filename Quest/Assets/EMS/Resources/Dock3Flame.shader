Shader "EMS/Dock3 Flame"
{
    Properties { _Clock ("Incident time", Float) = 0 _FlameAtlas ("Animated flame", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            TEXTURE2D(_FlameAtlas); SAMPLER(sampler_FlameAtlas);
            CBUFFER_START(UnityPerMaterial)
            float _Clock;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(input); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 centre=TransformObjectToWorld(float3(0,0,0));
                float3 toEye=GetCameraPositionWS()-centre;
                float3 flatEye=float3(toEye.x,0,toEye.z);
                float3 right=dot(flatEye,flatEye)>1e-6 ? SafeNormalize(cross(float3(0,1,0),flatEye)) : float3(1,0,0);
                float width=length(TransformObjectToWorldDir(float3(1,0,0),false));
                float height=length(TransformObjectToWorldDir(float3(0,1,0),false));
                float3 world=centre+right*(input.pos.x*width)+float3(0,input.pos.y*height,0);
                o.pos=TransformWorldToHClip(world);o.uv=input.uv;return o;
            }
            half4 Flame(float2 p, float speed, float offset)
            {
                float frame = fmod(floor(_Clock * speed + offset), 72);
                float2 tile = float2(fmod(frame,12), 5-floor(frame/12));
                float inside = step(0,min(p.x,p.y))*step(max(p.x,p.y),1);
                float2 uv=(tile+clamp(p,.008,.992))/float2(12,6);
                half4 flame=SAMPLE_TEXTURE2D(_FlameAtlas,sampler_FlameAtlas,uv);
                flame.a*=inside;
                return flame;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float seed=frac(dot(unity_ObjectToWorld._m03_m23,float2(.343,.673)))*71;
                half4 a=Flame(float2((i.uv.x-.31)*1.41+.5,i.uv.y*1.32+.02),25,seed);
                half4 b=Flame(float2((i.uv.x-.55)*1.03+.5,i.uv.y*1.04+.03),29,seed+19);
                half4 c=Flame(float2((i.uv.x-.77)*1.65+.5,i.uv.y*1.52+.01),23,seed+37);
                half alpha=1-(1-a.a)*(1-b.a)*(1-c.a);
                half3 rgb=(a.rgb*a.a+b.rgb*b.a+c.rgb*c.a)/max(.001,a.a+b.a+c.a);
                half3 radiance=rgb*1.65;
                return half4(radiance/(1+max(radiance.r,max(radiance.g,radiance.b))*.23),alpha);
            }
            ENDHLSL
        }
    }
}
