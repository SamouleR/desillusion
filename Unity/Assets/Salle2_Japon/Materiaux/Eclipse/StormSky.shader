Shader "Desillusion/Ciel orageux"
{
    Properties { _Exposure ("Lumière", Float) = 0.19 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Exposure;
            CBUFFER_END
            struct Vertex { float3 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Fragment { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Fragment Vert(Vertex input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Fragment output = (Fragment)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.pos = TransformObjectToHClip(input.pos);
                output.ray = input.pos;
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                    lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Frag(Fragment input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 d = normalize(input.ray);
                float2 p = d.xz * (3.4 / max(0.26, d.y + 0.43));
                p += float2(_Time.y * 0.025, -_Time.y * 0.017);
                float fold = Noise(p * 0.42) * 1.5;
                p += float2(fold, -fold * 0.73);
                float density = 0.60 * Noise(p) + 0.26 * Noise(p * 2.13) + 0.14 * Noise(p * 4.1);
                float clouds = smoothstep(0.33, 0.72, density);
                float horizon = exp(-12 * abs(d.y - 0.045));
                float glow = pow(saturate(dot(d, normalize(float3(0.033, 0.30, 1)))), 11);
                float light = lerp(0.56, 1.38, _Exposure);
                half3 air = half3(0.014, 0.022, 0.039) * light;
                half3 cloud = lerp(half3(0.010, 0.014, 0.023), half3(0.052, 0.069, 0.095), clouds * (0.53 + 0.47 * glow)) * light;
                half lower = smoothstep(-0.02, 0.13, d.y);
                half3 color = air + cloud * lower + half3(0.023, 0.031, 0.047) * horizon * light;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
