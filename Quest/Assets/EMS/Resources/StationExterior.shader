Shader "EMS/Station exterior"
{
    Properties { _Aggregate ("Road aggregate",2D)="gray" {} }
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
            struct A { float4 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p:SV_POSITION; float3 local:TEXCOORD0; float3 world:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            TEXTURE2D(_Aggregate); SAMPLER(sampler_Aggregate);
            V vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(v.p.xyz);o.p=TransformWorldToHClip(o.world);
                o.local=v.p.xyz;return o;
            }

            half4 frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 color;
                #if defined(STATION_SKY)
                float3 d=normalize(i.world-GetCameraPositionWS());
                float az=atan2(d.z,d.x);
                float high=.051+.016*sin(az*3.0+.5)+.024*sin(az*7.0)+.008*sin(az*14.0+1.2)+.004*sin(az*31.0);
                float low=.028+.012*sin(az*5.0+.4)+.017*sin(az*9.0+.9)+.005*sin(az*21.0);
                float horizon=smoothstep(0,.88,d.y);
                color=lerp(half3(.79,.82,.81),half3(.37,.58,.76),sqrt(horizon));
                color=lerp(half3(.55,.58,.61),color,smoothstep(high-.002,high+.002,d.y));
                color=lerp(half3(.45,.47,.50),color,smoothstep(low-.002,low+.002,d.y));
                color=lerp(half3(.44,.44,.40),color,smoothstep(-.018,.008,d.y));
                #else
                // Convert to metres in the incident frame, preserving the grain scale on both meshes.
                float2 size=float2(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m02_m12_m22));
                float2 p=i.local.xz*size;
                half4 aggregate=SAMPLE_TEXTURE2D(_Aggregate,sampler_Aggregate,p*.66);
                half weather=SAMPLE_TEXTURE2D(_Aggregate,sampler_Aggregate,p*.099+float2(.26,.71)).g;
                color=lerp(half3(.245,.249,.249),half3(.422,.408,.387),saturate(aggregate.r*.87+weather*.28));
                color*=.88+.15*weather;
                if(size.x<20)
                {
                    float2 edge=abs(p-float2(-.8,.7));
                    float rails=1-smoothstep(.038,.051,abs(edge.x-2.8));
                    rails*=1-smoothstep(3.95,4.02,edge.y);
                    float end=1-smoothstep(.036,.049,abs(p.y-4.67));
                    end*=1-smoothstep(2.77,2.82,edge.x);
                    float wear=smoothstep(.21,.60,aggregate.r*.65+weather*.35);
                    color=lerp(color,half3(.70,.64,.43),max(rails,end)*wear*.78);
                    float2 car=(p-float2(-1.7,1.65))/float2(1.95,.87);
                    float2 pallet=(p-float2(.35,1.55))/float2(1.16,.52);
                    color*=1-.26*saturate(1-dot(car,car))-.18*saturate(1-dot(pallet,pallet));
                }
                #endif
                #ifndef UNITY_COLORSPACE_GAMMA
                color=SRGBToLinear(color);
                #endif
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
