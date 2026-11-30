Shader "EMS/Station surface"
{
    Properties
    {
        _Grain ("Surface grain",2D) = "gray" {}
        _Identity ("Signs",2D) = "white" {}
        _Tint ("Pigment", Vector) = (.6,.6,.59,1)
        _LabelRect ("Atlas offset and size", Vector) = (0,0,1,1)
        _Finish ("Weathered finish", Float) = 0
        _Cull ("Cull mode", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ STATION_IDENTITY
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            TEXTURE2D(_Identity); SAMPLER(sampler_Identity);
            float4 _EMSStationInterior;
            half3 _EMSStationDaylight;
            half3 _EMSStationBounce;
            half _EMSStationGain;
            CBUFFER_START(UnityPerMaterial)
            float4x4 _WorldToStation;
            half4 _Tint;
            float4 _LabelRect;
            half _Finish;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 texcoord : TEXCOORD2;
                float3 eye : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 world=TransformObjectToWorld(input.position.xyz);
                output.position=TransformWorldToHClip(world);
                output.local=mul(_WorldToStation,float4(world,1)).xyz;
                output.normal=mul((float3x3)_WorldToStation,TransformObjectToWorldNormal(input.normal));
                output.texcoord=input.texcoord;
                output.eye=mul(_WorldToStation,float4(GetCameraPositionWS(),1)).xyz-output.local;
                return output;
            }

            half Coverage(float2 position, float2 minimum, float2 maximum, half falloff)
            {
                float2 delta=min(position-minimum,maximum-position);
                return smoothstep(-falloff,falloff,min(delta.x,delta.y));
            }

            half4 Fragment(Varyings input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 color;
                #if defined(STATION_IDENTITY)
                float2 uv=_LabelRect.xy+saturate(input.texcoord)*_LabelRect.zw;
                color=SAMPLE_TEXTURE2D(_Identity,sampler_Identity,uv).rgb;
                if(_Finish>5.5)
                {
                    half3 n=normalize(input.normal);
                    half diffuse=.68+.34*saturate(dot(n,half3(-.41,.84,.42)));
                    half height=lerp(.71,1,smoothstep(.15,1.3,input.local.y));
                    color*=diffuse*height;
                }
                return half4(color,1);
                #else
                float3 p=input.local;
                half3 n=normalize(input.normal);
                float2 projection=abs(n.y)>.55?p.xz:(abs(n.x)>abs(n.z)?p.zy:p.xy);
                half2 grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,projection*.79).rg;
                half weather=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,projection*.104+float2(.27,.44)).g;
                half shaded=Coverage(p.xz,float2(-17.4,-7.9),float2(1.85,9.2),.95);
                half inside=Coverage(p.xz,_EMSStationInterior.xy,_EMSStationInterior.zw,.28);
                half3 albedo=_Tint.rgb*lerp(.86,1.095,weather);
                half roughness=.79;
                if(_Finish>.5 && _Finish<2.5)
                {
                    // Ground and cement accrue wear at room scale and fine aggregate up close.
                    albedo*=lerp(.69,1.17,grain.x);
                    roughness=lerp(.88,.99,grain.x);
                    if(_Finish>1.5)
                    {
                        float2 tile=abs(frac(p.xz*1.49)-.5);
                        float distanceToEdge=.5-max(tile.x,tile.y);
                        float spread=max(.012,fwidth(distanceToEdge));
                        half seams=(1-smoothstep(.015,.015+spread,distanceToEdge))*saturate(1-.82*max(fwidth(p.x),fwidth(p.z)));
                        albedo*=1-.26*seams;
                        roughness=lerp(.67,.84,grain.x);
                    }
                }
                else
                {
                    half splash=1-smoothstep(.11,.65,p.y);
                    albedo*=1-splash*lerp(.09,.25,weather);
                    albedo*=lerp(.955,1.05,grain.x);
                    roughness=lerp(.71,.87,weather);
                }
                // In-scene daylight stays fixed while the HMD turns. One warm direct term,
                // cool hemispherical fill and rough dielectric reflection replace extra lights.
                half3 lightDir=half3(-.50,.72,-.48);
                half lambert=saturate(dot(n,lightDir));
                half shadow=(1-shaded*.76)*(1-inside*.78);
                half3 ambient=lerp(half3(.52,.55,.54),half3(.69,.79,.84),saturate(n.y*.5+.5));
                half3 direct=_EMSStationDaylight*(shadow*lambert*.59);
                half3 halfAxis=SafeNormalize(lightDir+normalize(input.eye));
                half halfCos=saturate(dot(n,halfAxis));
                half width=roughness*roughness;
                width*=width;
                half lobe=halfCos*halfCos*(width-1)+1;
                half spec=min(.11,width/max(.001,lobe*lobe)*.021)*shadow*lambert;
                half3 bounce=_EMSStationBounce*(inside*(1-.55*lambert));
                color=albedo*(ambient+direct+bounce)+spec*half3(1.14,1.01,.85);
                if(_Finish>3.5)color=albedo*(1.08+.10*grain.x);
                // Narkowicz's fitted ACES curve applied to luminance preserves pigment hue.
                // This shades the station in one pass without grading the rest of the view.
                color*=_EMSStationGain;
                half luma=Luminance(color);
                half mapped=saturate(luma*(2.51*luma+.03)/(luma*(2.43*luma+.59)+.14));
                color*=mapped/max(luma,.001);
                half distanceFog=smoothstep(16,41,length(input.eye))*.17;
                color=lerp(color,half3(.36,.39,.39),distanceFog);
                #ifdef UNITY_COLORSPACE_GAMMA
                color=LinearToSRGB(color);
                #endif
                return half4(color,1);
                #endif
            }
            ENDHLSL
        }
    }
}

