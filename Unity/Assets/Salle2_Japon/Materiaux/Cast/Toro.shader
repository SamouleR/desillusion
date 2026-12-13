Shader "Sanctuaire/Toro" {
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
 struct A{float3 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B{float4 p:SV_POSITION;float3 n:TEXCOORD0;float4 c:COLOR;float3 w:TEXCOORD1;float3 q:TEXCOORD2;float2 uv:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
  B b;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
  b.w=TransformObjectToWorld(a.p);b.p=TransformWorldToHClip(b.w);
  b.n=TransformObjectToWorldNormal(a.n);b.q=a.p;
  b.c=float4(a.c.rgb*a.c.rgb,ComputeFogFactor(b.p.z));b.uv=a.uv;return b;
 }
 float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
 float noise(float3 p){
 float3 k=floor(p),a=frac(p);a=a*a*(3-2*a);
 return lerp(lerp(lerp(hash(k),hash(k+float3(1,0,0)),a.x),lerp(hash(k+float3(0,1,0)),hash(k+float3(1,1,0)),a.x),a.y),
 lerp(lerp(hash(k+float3(0,0,1)),hash(k+float3(1,0,1)),a.x),lerp(hash(k+float3(0,1,1)),hash(k+1),a.x),a.y),a.z);}
 half4 frag(B i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 n=normalize(i.n),q=i.q;
  float y=q.y,r=max(abs(q.x),abs(q.z)),d=length(float2(min(abs(q.x),abs(q.z)),y-.977));
  float3 l=float3(1,.38,.081);
  float3 color;
  if(abs(i.uv.x-1)<.1)color=l*(.47+2.2*exp(-d*d*280))+float3(1,1,.61)*exp(-d*d*910);
  else{
   float mottled=noise(i.w*13),grain=noise(i.w*94);
   float moss=smoothstep(.57,.74,mottled*.72+.36*grain+.12*n.y)*saturate((.46-y)*6+step(1.16,y));
   float3 base=lerp(i.c.rgb,float3(.064,.091,.017),moss)*(.34+.68*grain+.41*mottled)*(.76+.40*noise(i.w*310));
   float lit=saturate(dot(n,normalize(float3(-.44,.78,-.51))));
   base*=lerp(.60,1.,smoothstep(.05,.46,y));color=base*(float3(.24,.26,.35)+lit*float3(.46,.43,.42)+GetMainLight().color*.21);
   color+=l*(.32*exp(-12*length(float2(y-.977,r-.09)))+.16*exp(-8*d))*saturate(1.2-r*3);
  }
  return half4(MixFog(color,i.c.a),1);
 }
 ENDHLSL
 }
 }
}

