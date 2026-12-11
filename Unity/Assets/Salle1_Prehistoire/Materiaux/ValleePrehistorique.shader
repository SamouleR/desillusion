Shader "Desillusion/Vallee Prehistorique"
{
    Properties
    {
        _BaseMap("Texture", 2D) = "white" {}
        _RockMap("Roche", 2D) = "gray" {}
        _TrailMap("Gravier", 2D) = "gray" {}
        _BaseColor("Couleur", Color) = (1,1,1,1)
        _Cutoff("Découpe", Range(0,1)) = 0
        _Mode("0 Maillage, 1 Terrain, 2 Eau", Float) = 0
        _Wind("Vent", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_RockMap); SAMPLER(sampler_RockMap);
            TEXTURE2D(_TrailMap); SAMPLER(sampler_TrailMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff, _Mode, _Wind;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : COLOR;
                half fog : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 p = TransformObjectToWorld(input.positionOS);
                float phase = dot(p.xz, float2(.058, .042));
                float t = _Time.y;
                float2 root = TransformObjectToWorld(float3(0,0,0)).xz;
                float seed = frac(sin(dot(root, float2(12.9898,78.233))) * 43758.5453);
                float gust = .7 + .28 * sin(t*.44 - phase);
                float sway = (sin(t * (.94 + seed*.66) + seed*6.28 + phase) + .32 * sin(t * (2.1+seed) - phase)) * gust * (.74+seed*.5) * _Wind * input.color.a;
                p.xz += float2(sway, sway * (.22 + seed*.47));
                output.positionWS = p;
                output.positionCS = TransformWorldToHClip(p);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                half4 tint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(tint.a - _Cutoff);
                if (_Mode > .5 && _Mode < 1.5)
                {
                    float2 xy = input.positionWS.xz * .78;
                    half3 leaves = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, xy).rgb;
                    half3 grit = SAMPLE_TEXTURE2D(_TrailMap, sampler_TrailMap, xy * 1.1).rgb;
                    half3 stone = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, xy * .65).rgb;
                    float pathCenter = .85*sin(input.positionWS.z*.24) + .38*sin(input.positionWS.z*.51);
                    float track = 1-smoothstep(.52,1.35,abs(input.positionWS.x-pathCenter));
                    half3 litter = leaves * (.78 + .48*SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,xy*.17).g);
                    tint.rgb = lerp(lerp(litter,stone,input.color.r*.72),grit,max(track*.8,input.color.g*.52));
                    half h = dot(litter,half3(.24,.62,.14));
                    normal = normalize(normal + half3(-ddx(h),0,-ddy(h))*.85);
                    tint.rgb = lerp(tint.rgb, grit * half3(.44,.55,.44), .76 * input.color.b);
                }
                                if (_Mode > 2.5)
                {
                    float3 v=input.positionWS;
                    float warp=.14*sin(v.y*2.7+v.z*.64)+.09*sin(v.x*1.8-v.z*.43);
                    half3 weights=pow(abs(normal),4);
                    weights/=max(.001,weights.x+weights.y+weights.z);
                    half3 strata=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.zy*float2(.58,.87)+warp).rgb*weights.x
                        +SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.xz*.78+warp).rgb*weights.y
                        +SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.xy*float2(.56,.83)+warp).rgb*weights.z;
                    tint.rgb=strata*_BaseColor.rgb*(.82+.18*sin(v.y*9.3+2.6*warp+v.z*.37));
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 ambient = max(SampleSH(normal), half3(.135,.145,.16));
                half3 direct = sun.color * saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                #ifdef _ADDITIONAL_LIGHTS
                uint additionalCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < additionalCount; ++i)
                {
                    Light local = GetAdditionalLight(i, input.positionWS);
                    direct += local.color * saturate(dot(normal, local.direction)) * local.distanceAttenuation;
                }
                #endif
                float3 emberDir = float3(-3.45, .87, -30.75) - input.positionWS;
                float spill = saturate(1-length(emberDir)/6.7);
                float flicker = .93 + .07*sin(_Time.y*6.4 + sin(_Time.y*9.3));
                direct += half3(2.4,.75,.19)*spill*spill*flicker*(.25+.75*saturate(dot(normal,normalize(emberDir+1e-4))));
                float3 ritualDir = float3(.8,1.3,2.1)-input.positionWS;
                float glow=saturate(1-length(ritualDir)/9);
                direct+=half3(2.6,1.19,.46)*glow*glow*(.36+.64*abs(dot(normal,normalize(ritualDir+.0001))));
                half3 result = tint.rgb * (ambient + direct);
                if (_Mode > 1.5 && _Mode < 2.5)
                {
                    float2 p = input.positionWS.xz;
                    float t = _Time.y;
                    half wave = sin(p.x * 7.1 + p.y * 3.2 + t * 1.7)
                                * sin(p.y * 9.0 - p.x * 1.5 - t * 2.9);
                    half shore = 1 - saturate(dot(normal, SafeNormalize(GetWorldSpaceViewDir(input.positionWS))));
                    result = tint.rgb * (.62 + .18 * wave) + half3(.36,.47,.49) * (.21 + .57 * shore * shore);
                }
                return half4(MixFog(result, input.fog), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
