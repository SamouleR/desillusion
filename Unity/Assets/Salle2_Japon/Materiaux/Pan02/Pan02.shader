Shader "Sanctuaire/Pan02" {
 Properties { _Tint("Pigment",Color)=(1,1,1,1) }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint;
 CBUFFER_END
 struct A{float3 p:POSITION;float3 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float fog:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
  B b;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
  b.w=TransformObjectToWorld(a.p);b.p=TransformWorldToHClip(b.w);
  b.n=TransformObjectToWorldNormal(a.n);b.fog=ComputeFogFactor(b.p.z);return b;
 }
 half4 frag(B i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 n=normalize(i.n),L=normalize(float3(-.57,.62,-.69));
  float d=saturate(dot(n,L)*.61+.39);
  float3 light=float3(.22,.23,.29)+float3(.71,.47,.29)*d+float3(.14,.20,.29)*saturate(n.y)+GetMainLight().color*.31;
  return half4(MixFog(_Tint.rgb*light,i.fog),1);
 }
 ENDHLSL
 }
 }
}
