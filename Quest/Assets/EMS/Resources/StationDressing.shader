Shader "EMS/Station dressing"
{
    Properties
    {
        _Atlas ("Station fixture labels", 2D)="white" {}
        _IncidentTime ("Incident seconds", Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass
        {
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Atlas); SAMPLER(sampler_Atlas);
            CBUFFER_START(UnityPerMaterial)
            float4 _Atlas_ST;
            float _IncidentTime;
            CBUFFER_END
            struct Attributes
            {
                float4 position : POSITION;
                half3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 flex : TEXCOORD1;
                half4 shade : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 tint : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p=input.position.xyz;
                if (input.flex.x > 0)
                {
                    float angle=_IncidentTime*1.36 + p.x*.35;
                    float flex=sin(angle)*.0045 + sin(angle*1.83)*.0015;
                    p += input.normal*(input.flex.x*flex);
                }
                o.position=TransformObjectToHClip(p);
                o.uv=input.uv;
                half day=saturate(dot(input.normal,half3(.566,.754,.334))*.72+.30);
                half3 diffuse=lerp(half3(.58,.65,.71),half3(1,.94,.83),day);
                o.tint=diffuse*input.shade.rgb;
                return o;
            }
            half4 frag(Varyings v) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);
                half4 atlas=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,v.uv);
                clip(atlas.a-.53);
                return half4(atlas.rgb*v.tint,1);
            }
            ENDHLSL
        }
    }
}
