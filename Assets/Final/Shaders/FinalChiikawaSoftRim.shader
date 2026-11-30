Shader "Final/Chiikawa Soft Rim Blinn Phong"
{
 Properties {
  _BaseMap("Original pattern",2D)="white"{}
  _BaseColor("Original color",Color)=(1,1,1,1)
  _SpecularStrength("Subtle highlight",Range(0,0.2))=0.10
  _Shininess("Highlight exponent",Range(4,128))=32
  _DiffuseStrength("Diffuse",Range(0,1))=0.86
  [HideInInspector] _Cutoff("Cutoff",Float)=0.5
  [HideInInspector] _Cull("Cull",Float)=2
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Name "SoftBlinnPhong"
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST; half4 _BaseColor; half _SpecularStrength,_Shininess,_DiffuseStrength,_Cutoff,_Cull;
 CBUFFER_END
 struct A {float3 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
 struct V {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;};
 V vert(A v){V o;o.positionWS=TransformObjectToWorld(v.positionOS);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
 // 직접 계산: Lambert 확산 + Blinn-Phong 반사. 기존 조명의 색/거리/그림자만 URP에서 받는다.
 half3 Shade(Light light,half3 n,half3 view,half3 albedo){
  half ndl=saturate(dot(n,light.direction));
  half3 halfway=SafeNormalize(light.direction+view);
  half spec=pow(saturate(dot(n,halfway)),_Shininess)*_SpecularStrength*ndl;
  // 시선에 수직인 가장자리에만 따뜻한 반사광을 더한다. 빛 방향과 그림자에 따라 제한한다.
  half rim=pow(1-saturate(dot(n,view)),2.5h)*smoothstep(-0.2h,0.65h,dot(n,light.direction));
  half3 diffuse=albedo*ndl*_DiffuseStrength;
  return (diffuse+albedo*half3(1.0,0.87,0.69)*rim*0.32h+spec*half3(1.0,0.93,0.82))*light.color*light.distanceAttenuation*light.shadowAttenuation;
 }
 half4 frag(V v):SV_Target {
  half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.uv).rgb*_BaseColor.rgb;
  half3 n=normalize(v.normalWS),view=GetWorldSpaceNormalizeViewDir(v.positionWS);
  half3 color=albedo*max(SampleSH(n),half3(0,0,0));
  color+=Shade(GetMainLight(TransformWorldToShadowCoord(v.positionWS)),n,view,albedo);
  InputData inputData=(InputData)0;inputData.positionWS=v.positionWS;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.positionCS);
  #if USE_CLUSTER_LIGHT_LOOP
  UNITY_LOOP for(uint lightIndex=0;lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);lightIndex++){color+=Shade(GetAdditionalLight(lightIndex,v.positionWS,half4(1,1,1,1)),n,view,albedo);}
  #endif
  uint count=GetAdditionalLightsCount();
  LIGHT_LOOP_BEGIN(count)
   color+=Shade(GetAdditionalLight(lightIndex,v.positionWS,half4(1,1,1,1)),n,view,albedo);
  LIGHT_LOOP_END
  return half4(MixFog(color,v.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
