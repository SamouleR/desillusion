Shader "Sanctuaire/Etiquette" {
 Properties { _MainTex("Font",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZTest LEqual ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct A {float3 p:POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;half4 col:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.p=TransformObjectToHClip(a.p);o.uv=a.uv;o.col=a.col;return o;}
 half4 frag(V i):SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 return half4(i.col.rgb,i.col.a*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a); }
 ENDHLSL
 }
 }
}
