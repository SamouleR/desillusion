Shader "Desillusion/Disques de l eclipse"
{
    Properties
    {
        _Separation ("Ecart des astres", Float) = 0.58
        _Screen ("Projection sur papier", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Separation;
                float _Screen;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p = (input.uv - 0.5) * 4.7;
                float distanceSun = length(p);
                float distanceMoon = length(p - float2(_Separation, 0));
                float antialias = max(fwidth(distanceSun), 0.009);
                float sun = 1 - smoothstep(1 - antialias, 1 + antialias, distanceSun);
                float moon = 1 - smoothstep(1.055 - antialias, 1.055 + antialias, distanceMoon);
                float crescent = sun * (1 - moon);
                if (_Screen > 0.5)
                    return half4(1, 0.76, 0.43, crescent * 0.86);
                float totality = 1 - smoothstep(0.025, 0.105, abs(_Separation));
                float theta = atan2(p.y, p.x);
                float streamers = 0.55 + 0.25 * sin(theta * 3 + 0.4) + 0.18 * cos(theta * 7 - 0.8);
                float falloff = exp(-max(distanceSun - 1.03, 0) * lerp(10, 4.3, streamers));
                float corona = falloff * (1 - moon) * totality;
                float limb = lerp(0.66, 1.08, sqrt(saturate(1 - distanceSun * distanceSun)));
                half3 photosphere = half3(1, 0.94, 0.82) * limb;
                half3 coronaColor = lerp(half3(0.31, 0.43, 0.62), half3(0.94, 0.95, 1), saturate(falloff));
                float darkDisc = moon * totality;
                half opacity = saturate(crescent + corona * 0.84 + darkDisc * 0.92);
                half3 color = (photosphere * crescent + coronaColor * corona * 0.84
                    + half3(0.004, 0.007, 0.012) * darkDisc * 0.92) / max(opacity, 0.001);
                return half4(color, opacity);
            }
            ENDHLSL
        }
    }
}

