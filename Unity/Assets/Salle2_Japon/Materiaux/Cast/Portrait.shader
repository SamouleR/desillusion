Shader "Sanctuaire/Portrait" {
 Properties { _Cotton("Coton",2D)="white" {}  _Tint("Robe",Color)=(1,1,1,1) }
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
 TEXTURE2D(_Cotton); SAMPLER(sampler_Cotton);
 struct A{float2 cloth:TEXCOORD1;float3 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B{float2 cloth:TEXCOORD4;float4 p:SV_POSITION;float3 n:TEXCOORD0;float4 c:COLOR;float3 w:TEXCOORD1;float3 q:TEXCOORD2;float2 uv:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A a){
  B b;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(b);
  b.w=TransformObjectToWorld(a.p);b.p=TransformWorldToHClip(b.w);
  b.n=TransformObjectToWorldNormal(a.n);b.q=a.p;
  b.c=float4(a.c.rgb*a.c.rgb,ComputeFogFactor(b.p.z));b.uv=a.uv;b.cloth=a.cloth;return b;
 }
 half4 frag(B i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 n=normalize(i.n),view=GetWorldSpaceNormalizeViewDir(i.w);
  float3 L=normalize(float3(-.57,.62,-.69));
  float d=saturate(dot(n,L)*.61+.39);
  float3 light=float3(.155,.17,.22)+float3(.71,.47,.29)*d+float3(.14,.20,.29)*saturate(n.y)+GetMainLight().color*.31;
  float3 base=i.c.rgb;
  if(i.uv.x>.5){
   float2 st=float2(i.q.x+i.q.z*.64,i.q.y)*1350;
   float fade=1-saturate(length(fwidth(st))*.32);
   base*=1+fade*.07*(sin(st.x)+cos(st.y));
   if(i.uv.x>1.5)base*=_Tint.rgb;
   float3 cotton=SAMPLE_TEXTURE2D(_Cotton,sampler_Cotton,i.cloth*3).rgb;
   float folds=sin(i.q.x*83+i.q.y*4+sin(i.q.y*10))+0.55*sin(i.q.x*144-i.q.y*6);
   base*=1+.044*folds+.052*sin(i.q.y*83+8*i.q.x)*exp(-abs(i.q.y-1.13)*11);
   base*=.70+.55*dot(cotton,float3(.3,.58,.12));
  }
  float sheen=pow(saturate(dot(n,normalize(view+L))),32)*i.uv.y;
  float rim=pow(1-saturate(dot(view,n)),4)*saturate(n.y+.35);
  return half4(MixFog(base*light+sheen*float3(1,.83,.68)+rim*float3(.035,.045,.066),i.c.a),1);
 }
 ENDHLSL
 }
 }
}

