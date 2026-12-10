// Fin de la salle 3 : toute la vue (décor, objets) se défait en tout petits pixels.
// Les « pixels » sont des cubes de 1,5 cm dans le MONDE (position reconstruite depuis la profondeur) :
// les deux yeux voient les mêmes, ils restent collés aux objets quand on tourne la tête.
Shader "Désillusion/Salle 3/FinPixels"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "FinPixels"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float _FinPixels;   // 0 = rien n'a bougé, 1,12 = tout est parti
            float _TaillePixel; // taille d'un pixel dans le monde (m)

            float Hasard(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            half4 Frag(Varyings entree) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(entree);
                float2 uv = entree.texcoord;
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                float p = _FinPixels;
                if (p <= 0.0) return c;
                float d = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                d = lerp(UNITY_NEAR_CLIP_VALUE, 1, d);
                #endif
                float3 w = ComputeWorldSpacePosition(uv, d, UNITY_MATRIX_I_VP);
                float3 v = w - _WorldSpaceCameraPos;
                float l = length(v);
                if (l > 10.0) w = _WorldSpaceCameraPos + v / l * 10.0; // ciel par la fenêtre
                float taille = max(_TaillePixel, 0.004) * (l > 3.0 ? 2.0 : 1.0);
                float3 cube = floor(w / taille);
                float r = Hasard(cube);
                // surtout au hasard, un peu du haut vers le bas
                float ordre = r * 0.8 + 0.2 * saturate((2.8 - w.y) / 2.8);
                float avance = (p - ordre) / 0.09;
                if (avance >= 1.0) return half4(0, 0, 0, 1);
                if (avance > 0.0)
                {
                    // juste avant de partir, le pixel s'éclaire et scintille
                    float sc = Hasard(cube + floor(_Time.y * 14.0));
                    half3 lueur = half3(0.72, 0.84, 1.0) * (0.55 + 0.45 * sc);
                    c.rgb = lerp(c.rgb, lueur * 0.8, saturate(avance * 1.6) * 0.6);
                    c.rgb *= 1.0 - saturate(avance - 0.6) * 2.0;
                }
                return c;
            }
            ENDHLSL
        }
    }
}
