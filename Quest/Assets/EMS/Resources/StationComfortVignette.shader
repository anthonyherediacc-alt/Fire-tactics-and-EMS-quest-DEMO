Shader "EMS/Station Movement Comfort"
{
    Properties { _Strength ("Opacity", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Strength;
            CBUFFER_END
            struct A { float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 position:SV_POSITION; float2 edge:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A input)
            {
                V output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.edge=input.uv*2-1;
                output.position=float4(output.edge,UNITY_NEAR_CLIP_VALUE,1);
                return output;
            }
            half4 frag(V input):SV_Target
            {
                half radius=length(input.edge);
                half darken=smoothstep(lerp(.92,.53,_Strength),1.17,radius)*_Strength;
                clip(darken-.004);
                return half4(.014,.019,.024,darken);
            }
            ENDHLSL
        }
    }
}
