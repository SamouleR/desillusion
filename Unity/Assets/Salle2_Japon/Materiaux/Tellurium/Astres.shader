Shader "Sanctuaire/Astres" {
Properties {
 _MainTex("Atlas",2D)="white"{}
 _Kind("Astre", Float)=0
 _Lamp("Source",Vector)=(0,0,0,1)
 _Orb("Satellite",Vector)=(0,0,0,1)
}
SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 float4 _Lamp, _Orb;
 float _Kind;
 CBUFFER_END
 struct A {float3 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a){
  V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
  o.w=TransformObjectToWorld(a.p);o.p=TransformWorldToHClip(o.w);
  o.n=TransformObjectToWorldNormal(normalize(a.p));o.local=a.p;return o;
 }
 // Fraction of the luminous disk covered by the lunar disk as seen from this point.
 float coverage(float3 s,float3 m){
  float a=asin(saturate(.131/length(s))), b=asin(saturate(.039/length(m)));
  float d=acos(clamp(dot(normalize(s),normalize(m)),-1.,1.));
  if(d>=a+b)return 0;
  if(d<=abs(a-b))return min(1.,b*b/(a*a));
  float x=(d*d+a*a-b*b)/(2*d);
  return saturate((a*a*acos(clamp(x/a,-1.,1.))+b*b*acos(clamp((d-x)/b,-1.,1.))-d*sqrt(max(0.,a*a-x*x)))/(PI*a*a));
 }
 float4 frag(V i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 n=normalize(i.n),q=normalize(i.local),v=GetWorldSpaceNormalizeViewDir(i.w);
  float facing=saturate(dot(n,v));
  if(_Kind>1.5) return float4(lerp(float3(1,.39,.022),float3(1,.88,.13),pow(facing,.62)) + .36*pow(saturate(dot(n,normalize(float3(-1,.55,-.4)))),55),1);
  float3 s=_Lamp.xyz-i.w,l=normalize(s);
  float2 uv=float2(.5+atan2(-q.z,-q.x)/(2*PI),.5+asin(clamp(q.y,-1.,1.))/PI);
  float3 paint=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb;
  float shadow=_Kind<.5 ? coverage(s,_Orb.xyz-i.w) : 0;
  float3 fill=float3(.28,.29,.34)*(.84+.16*n.y);
  float3 key=float3(1.38,1.08,.68)*saturate((dot(n,l)+.12)/1.12);
  float sheen=pow(saturate(dot(n,normalize(l+v))),60)*.28;
  return float4(paint*(fill*(1-.55*shadow)+key*(1-shadow))+sheen*(1-shadow)+.045*pow(1-facing,3),1);
 }
 ENDHLSL
 }
}
}

