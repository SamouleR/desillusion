Shader "Desillusion/Demon de l abysse en vol"
{
    Properties
    {
        _BaseMap ("Couleur du modèle", 2D) = "white" {}
        _Flight ("Phase, opacité, rafale, piqué", Vector) = (0, 0.85, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Back
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _Flight;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 weights : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fog : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 p = input.positionOS;
                float3 n = input.normalOS;
                float lateral = sign(p.x);
                float delayed = _Flight.x - input.weights.x * 0.96 + lateral * 0.17;
                float beat = (sin(delayed) * (0.50 + _Flight.z * 0.19) - 0.22 * _Flight.w) * input.weights.x;
                float2 hinge = float2(lateral * 0.28, -0.16);
                float2 offset = p.xz - hinge;
                float c = cos(beat * lateral), s = sin(beat * lateral);
                p.xz = hinge + float2(c * offset.x - s * offset.y, s * offset.x + c * offset.y);
                n.xz = float2(c * n.x - s * n.z, s * n.x + c * n.z);
                p.y += cos(delayed) * input.weights.x * 0.09;

                // Lift the face as the body pitches forward. Leave the wing roots alone.
                float head = smoothstep(0.55, 0.91, p.y) * (1 - smoothstep(0.18, 0.38, abs(p.x)));
                float tilt = -0.78 * head;
                float2 neck = float2(0.59, 0.16);
                float2 face = p.yz - neck;
                float hc = cos(tilt), hs = sin(tilt);
                p.yz = neck + float2(hc * face.x - hs * face.y, hs * face.x + hc * face.y);
                n.yz = float2(hc * n.y - hs * n.z, hs * n.y + hc * n.z);

                float tail = input.weights.y;
                float trailing = _Flight.x * 0.61 - tail * 3.0;
                p.x += sin(trailing) * tail * 0.33;
                p.z += cos(trailing + 1.1) * tail * 0.17;
                p.y += sin(trailing - 0.8) * tail * 0.14;

                VertexPositionInputs pos = GetVertexPositionInputs(p);
                output.positionCS = pos.positionCS;
                output.world = pos.positionWS;
                output.normal = TransformObjectToWorldNormal(n);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normal);
                half3 view = normalize(GetWorldSpaceViewDir(input.world));
                half3 textureColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half rim = pow(1 - saturate(dot(normal, view)), 3);
                half lit = saturate(dot(normal, normalize(half3(0.24, 0.86, 0.37))));
                half detail = dot(textureColor, half3(0.2126, 0.7152, 0.0722));
                half3 color = half3(0.003, 0.0045, 0.007)
                    + detail * (0.022 + 0.072 * lit) * half3(0.65, 0.79, 1)
                    + rim * half3(0.011, 0.018, 0.034);
                return half4(lerp(color, MixFog(color, input.fog), 0.12), saturate(_Flight.y * 1.22));
            }
            ENDHLSL
        }
    }
}
