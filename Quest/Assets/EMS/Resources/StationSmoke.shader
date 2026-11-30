Shader "EMS/Station Smoke"
{
    Properties
    {
        _SmokeAtlas ("Smoke coverage and tone", 2D) = "black" {}
        _Clock ("Case time", Float) = 0
        _ZoneHeat ("Active fires", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-8" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SmokeAtlas);
            SAMPLER(sampler_SmokeAtlas);
            CBUFFER_START(UnityPerMaterial)
            float _Clock;
            float4 _ZoneHeat;
            CBUFFER_END

            struct Attributes
            {
                float4 origin : POSITION;
                float2 corner : TEXCOORD0;
                float2 seed : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half2 life : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float zone = v.seed.x;
                float puff = v.seed.y;
                float heat = zone < .5 ? _ZoneHeat.x : zone < 1.5 ? _ZoneHeat.y : _ZoneHeat.z;
                float age = frac(_Clock * .35 + puff / 3. + zone * .17);
                float3 local = v.origin.xyz + float3(.62 * age, .43 + .24 * heat + 1.38 * age, .35 * age);
                local.x += .13 * sin(7 * age + 2 * puff + zone) * age;
                float3 centre = TransformObjectToWorld(local);
                float3 eye = GetCameraPositionWS() - centre;
                eye.y = 0;
                float3 right = dot(eye, eye) > 1e-6 ? SafeNormalize(cross(float3(0,1,0), eye)) : float3(1,0,0);
                float2 p = v.corner - .5;
                float turn = .6 * puff + .76 * age + zone;
                float c = cos(turn);
                float s = sin(turn);
                p = float2(c * p.x - s * p.y, s * p.x + c * p.y);
                float size = (.37 + .82 * age) * (.75 + .25 * heat) * step(.0001, heat);
                float3 position = centre + size * (right * p.x + float3(0, p.y, 0));
                float tile = fmod(zone + puff, 4);
                o.uv = (float2(fmod(tile,2), floor(tile * .5)) + lerp(.04,.96,v.corner)) * .5;
                o.life = half2(smoothstep(0,.18,age) * (1-smoothstep(.5,1,age)) * heat, age);
                o.position = TransformWorldToHClip(position);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half2 field = SAMPLE_TEXTURE2D(_SmokeAtlas, sampler_SmokeAtlas, i.uv).rg;
                half amount = field.r * i.life.x * .36;
                half sh = .025 + .048 * i.life.y + .028 * field.g;
                return half4(sh * half3(1.07,1.02,.96), amount);
            }
            ENDHLSL
        }
    }
}
