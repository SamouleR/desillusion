Shader "Sanctuaire/Halo" {
 SubShader {
 Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Blend One One
 ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float3 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 center:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){
  V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
  o.w=TransformObjectToWorld(a.p);o.p=TransformWorldToHClip(o.w);
  o.center=TransformObjectToWorld(float3(0,0,0));return o;
 }
 float4 frag(V i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float d=length(cross(i.w-i.center,GetWorldSpaceNormalizeViewDir(i.w)));
  float g=exp(-max(0,d-.131)*42)*smoothstep(.21,.17,d);
  return float4(float3(.29,.105,.006)*g,0);
 }
 ENDHLSL
 }
 }
}
