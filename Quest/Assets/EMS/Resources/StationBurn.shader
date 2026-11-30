Shader "EMS/StationBurn"
{
    Properties
    {
        _BurnMap ("Patient UV moulage", 2D) = "black" {}
        _SurfaceMap ("Relief and moisture", 2D) = "gray" {}
        _SkinDetail ("Creases and epidermal relief", 2D) = "gray" {}
        _SiteKind ("Site", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-8" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BurnMap); SAMPLER(sampler_BurnMap);
            TEXTURE2D(_SurfaceMap); SAMPLER(sampler_SurfaceMap);
            TEXTURE2D(_SkinDetail); SAMPLER(sampler_SkinDetail);
            CBUFFER_START(UnityPerMaterial)
            float4x4 _WorldToSite;
            float _SiteKind;
            CBUFFER_END
            struct Attributes { float4 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; half3 normal:TEXCOORD2; float3 site:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(input.position.xyz);
                o.position=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(input.normal);
                o.site=mul(_WorldToSite,float4(o.world,1)).xyz;
                o.uv=input.uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 mark=SAMPLE_TEXTURE2D(_BurnMap,sampler_BurnMap,i.uv);
                half2 relief=SAMPLE_TEXTURE2D(_SurfaceMap,sampler_SurfaceMap,i.uv).rg;
                half3 grain=SAMPLE_TEXTURE2D(_SkinDetail,sampler_SkinDetail,i.uv*22).rgb;
                half skin=1-step(1.5,_SiteKind);
                half crust=(1-smoothstep(.08,.53,relief.y))*smoothstep(.80,.98,mark.a)*skin;
                half edge=smoothstep(.26,.68,relief.y)*skin;
                half fissure=grain.g*crust;
                half roof=smoothstep(.28,.89,grain.b)*edge;
                mark.rgb*=1-.67*fissure;
                mark.rgb+=half3(.038,.024,.014)*smoothstep(.33,.61,grain.g)*(1-grain.g)*crust;
                mark.rgb=lerp(mark.rgb,half3(.48,.25,.17),roof*.65);
                half height=relief.x*.00135+(grain.r-.45)*(.00195*crust+.00065*edge)+roof*.00135;
                float3 n=normalize(i.normal);
                // Surface gradients in metres preserve relief scale at grazing angles and on moving fingers.
                float3 dx=ddx(i.world),dy=ddy(i.world),tx=cross(dy,n),ty=cross(n,dx);
                float determinant=dot(dx,tx);
                float3 gradient=(ddx(height)*tx+ddy(height)*ty)*(sign(determinant)/max(abs(determinant),1e-12));
                n=normalize(n-gradient/max(1,length(gradient)*.85));
                clip(mark.a-.016);
                // Only disambiguates left/right UV reuse. All visible injury boundaries were baked in the patient UVs.
                clip(3.35-length(i.site));
                Light light=GetMainLight();
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                half3 diffuse=max(half3(.28,.27,.26),SampleSH(n)) + light.color*(.12+.83*saturate(dot(n,light.direction)));
                half gloss=pow(saturate(dot(n,SafeNormalize(light.direction+view))),lerp(16,53,relief.y));
                return half4(mark.rgb*diffuse + light.color*gloss*relief.y*.18, mark.a);
            }
            ENDHLSL
        }
    }
}
