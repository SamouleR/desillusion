Shader "Desillusion/Reflet sur le bois"
{
    Properties
    {
        _Separation ("Ecart des astres", Float) = 0.58
        _Strength ("Lueur", Float) = 1
        _Bottom ("Seuil", Float) = -.23
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Separation;
                float _Strength, _Bottom;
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
                float y = (input.uv.y - .5) * .79 - .077;
                float rim = 1 - smoothstep(.83, 1.16, distanceSun);
                float crescent = rim * smoothstep(.91, 1.20, distanceMoon);
                float groove = smoothstep(0,.12,abs(frac((y - _Bottom) / .030) - .5));
                float amount = (crescent + .12 * rim) * smoothstep(.055,.24,abs(_Separation)) * _Strength * smoothstep(_Bottom, _Bottom+.013, y);
                return half4(half3(.053,.028,.011) * amount * lerp(.35,1,groove),0);
            }
            ENDHLSL
        }
    }
}
