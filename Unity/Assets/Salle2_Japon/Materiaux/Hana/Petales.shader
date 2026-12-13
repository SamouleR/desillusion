Shader "Sanctuaire/Floraison" {
 Properties { _MainTex("Flowers",2D)="white"{} _Color("Petals",Color)=(1,.5,.7,1) }
 SubShader {
 Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 float4 _Color;
 CBUFFER_END
 struct A{float3 p:POSITION;float2 uv:TEXCOORD0;float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 tint:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
  B b;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
  b.p=TransformObjectToHClip(a.p);b.uv=a.uv;
  float sky=saturate(.49+a.n.y*.52);
  float3 light=GetMainLight().color;
  b.tint=float4((.218+light*.53)*(.27+sky*1.14)*_Color.rgb,ComputeFogFactor(b.p.z));return b;
 }
 half4 frag(B i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  half4 t=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
  clip(t.a-.34);return half4(MixFog(t.rgb*i.tint.rgb,i.tint.w),1);
 }
 ENDHLSL
 }
 }
}

