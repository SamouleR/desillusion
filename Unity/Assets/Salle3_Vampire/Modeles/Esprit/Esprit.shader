Shader "Désillusion/Salle 3/Esprit"
{
    Properties
    {
        _BaseMap("Tissu et visage", 2D) = "white" {}
        _Opacite("Opacité", Range(0, 1)) = 0
        _Dissolution("Dissolution", Range(0, 1)) = 0
        _CoupeY("Coupe sous cette hauteur (monde)", Float) = -1000
        _CoupeCercueil("Cercueil : centre xz, axe latéral xz", Vector) = (0, 0, 1, 0)
        _CoupeLargeur("Demi-largeur du cercueil (monde)", Float) = 1000
        [HideInInspector] _EcrireProfondeur("Écriture profondeur", Float) = 0
        [HideInInspector] _MasqueCouleur("Masque couleur", Float) = 15
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            ZWrite [_EcrireProfondeur]
            ColorMask [_MasqueCouleur]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _PROFONDEUR
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Opacite;
                float _Dissolution;
                float _CoupeY;
                float4 _CoupeCercueil;
                float _CoupeLargeur;
            CBUFFER_END

            struct Entree
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 repos1 : TEXCOORD1; // MercyRig : position au repos (x, hauteur)
                float2 repos2 : TEXCOORD2; // MercyRig : (profondeur, 1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Sortie
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half3 normalWS : TEXCOORD3;
                half brume : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Sortie Vert(Entree entree)
            {
                Sortie sortie;
                UNITY_SETUP_INSTANCE_ID(entree);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(sortie);
                VertexPositionInputs position = GetVertexPositionInputs(entree.positionOS);
                sortie.positionCS = position.positionCS;
                sortie.positionWS = position.positionWS;
                // modèle skinné : on garde la position de repos pour que le fondu monte des pieds à la tête
                sortie.positionOS = entree.repos2.y > 0.5 ? float3(entree.repos1.x, entree.repos1.y, entree.repos2.x) : entree.positionOS;
                sortie.normalWS = TransformObjectToWorldNormal(entree.normalOS);
                sortie.uv = TRANSFORM_TEX(entree.uv, _BaseMap);
                sortie.brume = ComputeFogFactor(position.positionCS.z);
                return sortie;
            }

            // Bruit de valeur dans le plan de la robe, adouci pour éviter du scintillement en VR.
            float Graine(float2 p)
            {
                float3 v = frac(float3(p.xyx) * 0.1031);
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }

            float Nappe(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Graine(i), Graine(i + float2(1, 0)), f.x),
                    lerp(Graine(i + float2(0, 1)), Graine(i + 1), f.x), f.y);
            }

            half4 Frag(Sortie fragment) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(fragment);
                clip(fragment.positionWS.y - _CoupeY); // ce qui est sous le drap ne se voit pas
                // rien ne dépasse sur les côtés du cercueil
                clip(_CoupeLargeur - abs(dot(fragment.positionWS.xz - _CoupeCercueil.xy, _CoupeCercueil.zw)));
                float3 p = fragment.positionOS;
                float hauteur = saturate(p.y / 1.65);
                float nappe = Nappe(float2(p.x + p.z * 0.32, p.y) * float2(8.5, 5.2)
                    + float2(_Time.y * 0.23, -_Time.y * 0.36));
                float trame = Nappe(float2(p.x, p.y + p.z) * float2(30, 18) + float2(0, -_Time.y * 0.5));
                float niveau = hauteur + (nappe - 0.5) * 0.23 + (trame - 0.5) * 0.08;
                float seuil = 0.38 + _Dissolution;
                half densite = smoothstep(seuil - 0.09, seuil + 0.16, niveau);
                half contour = smoothstep(seuil - 0.055, seuil + 0.04, niveau)
                    * (1.0 - smoothstep(seuil + 0.04, seuil + 0.19, niveau));
                // La passe de profondeur garde la surface la plus proche. La robe reste transparente
                // sur le décor, en masquant les triangles internes du corps et du bonnet.
                clip(_Opacite * (densite * 0.62h + contour * 0.23h) - 0.008h);
                #if defined(_PROFONDEUR)
                    return 0;
                #else
                half3 normale = normalize(fragment.normalWS);
                half3 vue = GetWorldSpaceNormalizeViewDir(fragment.positionWS);
                half lisere = pow(1.0h - saturate(dot(normale, vue)), 2.0h);
                half3 tissu = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, fragment.uv).rgb;
                half valeur = sqrt(saturate(dot(tissu, half3(0.25h, 0.58h, 0.17h))));
                half3 couleur = lerp(half3(0.075h, 0.14h, 0.18h), half3(0.48h, 0.68h, 0.71h), valeur);
                couleur += half3(0.13h, 0.23h, 0.24h) * (lisere + contour * 0.8h);
                half alpha = saturate(_Opacite * (densite * (0.62h + lisere * 0.30h) + contour * 0.23h));
                return half4(MixFog(couleur, fragment.brume), alpha);
                #endif
            }
            ENDHLSL
        }
    }
}
