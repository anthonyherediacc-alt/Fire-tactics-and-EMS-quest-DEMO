Shader "EMS/Station exterior"
{
    Properties
    {
        _Aggregate ("Road aggregate",2D)="gray" {}
        _Daylight ("Desert daylight",2D)="gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ STATION_SKY
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p:SV_POSITION; float2 metres:TEXCOORD0; float2 uv:TEXCOORD1; float wide:TEXCOORD2; float3 world:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            TEXTURE2D(_Aggregate); SAMPLER(sampler_Aggregate);
            TEXTURE2D(_Daylight); SAMPLER(sampler_Daylight);
            V vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(v.p.xyz);o.p=TransformWorldToHClip(o.world);
                float2 size=float2(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m02_m12_m22));
                o.metres=v.p.xz*size;
                o.wide=step(20,size.x);
                o.uv=v.uv;
                return o;
            }

            half4 frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 color;
                #if defined(STATION_SKY)
                return half4(SAMPLE_TEXTURE2D(_Daylight,sampler_Daylight,i.uv).rgb,1);
                #else
                float2 p=i.metres;
                half2 aggregate=SAMPLE_TEXTURE2D(_Aggregate,sampler_Aggregate,p*.86).rg;
                half weather=SAMPLE_TEXTURE2D(_Aggregate,sampler_Aggregate,p*.114+float2(.26,.71)).g;
                color=lerp(half3(.248,.250,.244),half3(.417,.408,.379),saturate(aggregate.r*.65+weather*.37));
                color*=.93+.16*weather;
                if(i.wide<.5)
                {
                    float2 edge=abs(p-float2(-.8,.7));
                    float rails=1-smoothstep(.038,.051,abs(edge.x-2.8));
                    rails*=1-smoothstep(3.95,4.02,edge.y);
                    float end=1-smoothstep(.036,.049,abs(p.y-4.67));
                    end*=1-smoothstep(2.77,2.82,edge.x);
                    float wear=smoothstep(.21,.60,aggregate.r*.65+weather*.35);
                    color=lerp(color,half3(.76,.65,.38),max(rails,end)*wear*.88);
                    float2 car=(p-float2(-1.7,1.65))/float2(1.95,.87);
                    float2 pallet=(p-float2(.35,1.55))/float2(1.16,.52);
                    half dirty=smoothstep(.36,.74,weather*.65+aggregate.r*.35);
                    color*=1-.29*saturate(1-dot(car,car))-.21*saturate(1-dot(pallet,pallet))*(.69+.31*dirty);
                }
                color=lerp(color,half3(.53,.51,.44),smoothstep(15,53,distance(GetCameraPositionWS(),i.world))*.27);
                #ifndef UNITY_COLORSPACE_GAMMA
                color=SRGBToLinear(color);
                #endif
                return half4(color,1);
                #endif
            }
            ENDHLSL
        }
    }
}
