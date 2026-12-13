Shader "Sanctuaire/Cire" {
 Properties { _Heat("Chaleur",Float)=0 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _Heat;
 CBUFFER_END
 struct A{ float3 p:POSITION;float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct B{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 q:TEXCOORD1;float3 w:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
  B b;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
  b.p=TransformObjectToHClip(a.p);b.q=a.p;b.n=TransformObjectToWorldNormal(a.n);b.w=TransformObjectToWorld(a.p);return b;
 }
 half4 frag(B i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 n=normalize(i.n),v=GetWorldSpaceNormalizeViewDir(i.w),l=normalize(float3(-.72,.6,-.52));
  float d=saturate(dot(n,l)*.48+.52);
  float3 c=float3(.95,.725,.383)*(.26+.53*d)*lerp(.6,1,smoothstep(.03,.069,i.q.y));
  c+=.11*pow(saturate(dot(n,normalize(l+v))),22);
  c+=_Heat*float3(1.34,.69,.17)*exp(-max(0,.194-i.q.y)*39);
  return half4(c,1);
 }
 ENDHLSL
 }
 }
}
