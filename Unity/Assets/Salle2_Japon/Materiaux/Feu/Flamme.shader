Shader "Sanctuaire/Feu" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
 Pass {
 Cull Off ZWrite Off Blend One OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A{float3 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B{float4 p:SV_POSITION;float2 xy:TEXCOORD0;float seed:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
  B b;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
  float3 origin=TransformObjectToWorld(0),up=TransformObjectToWorldDir(float3(0,1,0),false);
  float3 side=normalize(cross(up,GetWorldSpaceViewDir(origin))+float3(1e-6,0,0));
  b.p=TransformWorldToHClip(origin+side*length(TransformObjectToWorldDir(float3(1,0,0),false))*a.p.x+up*a.p.y);
  b.xy=a.p.xy;b.seed=dot(origin,float3(10,9,16));return b;
 }
 half4 frag(B i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float t=_Time.y*6+i.seed, y=i.xy.y;
  float x=i.xy.x-y*y*(.080*sin(t-3*y)+.069*sin(t*2.7-5*y))-.022*sin(10*y-t*2);
  float h=saturate(y),w=.26*pow(max(.0001,sin(3.14159*pow(h,.68))),.77)*(1-.35*h);
  float edge=smoothstep(-.044,.045,w-abs(x))*smoothstep(-.025,.049,y)*(1-smoothstep(.86,1,y));
  float core=(1-smoothstep(.016,.16,abs(x)))*(1-smoothstep(.35,.8,y));
  float3 col=lerp(float3(1.65,.32,.018),float3(3.5,2.4,.69),core);
  col=lerp(float3(.28,.29,.92),col,smoothstep(.01,.17,y));
  float halo=exp(-6*length(float2(x,(y-.35)*.66)))*saturate((y+.22)*5)*saturate((1.22-y)*4);
  return half4(col*edge+float3(1,.29,.02)*halo*.75,edge*.93);
 }
 ENDHLSL
 }
 }
}

