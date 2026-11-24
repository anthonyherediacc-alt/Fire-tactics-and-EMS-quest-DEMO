Shader "EMS/PatientBloodFilm"
{
    Properties
    {
        [MainTexture] _BaseMap("Coverage and depth", 2D) = "white" {}
        _Opacity("Coverage scale", Range(0,1)) = .9
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half _Opacity;
            CBUFFER_END
            struct Attributes {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2; half coverage : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes v) {
                Varyings o=(Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos=GetVertexPositionInputs(v.positionOS.xyz);
                o.positionWS=pos.positionWS; o.positionCS=pos.positionCS;
                o.normalWS=TransformObjectToWorldNormal(v.normalOS); o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
                o.coverage=v.color.a;return o;
            }
            half4 Frag(Varyings i) : SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 mask=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
                half alpha=mask.a*i.coverage*_Opacity;
                clip(alpha-.009h);
                half3 n=normalize(i.normalWS), view=GetWorldSpaceNormalizeViewDir(i.positionWS);
                if(dot(n,view)<0) n=-n;
                Light key=GetMainLight(); half nl=saturate(dot(n,key.direction));
                half gloss=pow(saturate(dot(n,SafeNormalize(key.direction+view))),40);
                half3 pigment=lerp(half3(.17h,.012h,.016h),half3(.051h,.0035h,.006h),alpha);
                return half4(pigment*(.55h+.52h*nl)+.11h*key.color*gloss,alpha);
            }
            ENDHLSL
        }
    }
}
