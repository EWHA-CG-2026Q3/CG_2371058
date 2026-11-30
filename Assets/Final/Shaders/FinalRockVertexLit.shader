Shader "Final/Rock Vertex Lit"
{
    Properties
    {
        _BaseColor("Vertex Color Tint",Color)=(1,1,1,1)
        _Smoothness("Smoothness",Range(0,1))=0.1
        [HideInInspector] _BaseMap("Base Map",2D)="white"{}
        [HideInInspector] _Metallic("Metallic",Float)=0
        [HideInInspector] _SpecColor("Specular",Color)=(0.2,0.2,0.2,1)
        [HideInInspector] _Cutoff("Cutoff",Float)=0.5
        [HideInInspector] _Cull("Cull",Float)=2
        [HideInInspector] _Surface("Surface",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Name "ForwardLit"
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            // 표준 Lit과 같은 조명/그림자와 재질 상수 배치를 유지하고 색 입력만 COLOR로 받는다.
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes {float3 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half4 color:TEXCOORD2;half fog:TEXCOORD3;};
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS=TransformObjectToWorld(v.positionOS);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                o.color=v.color; // 삼각형 내부에서 부드럽게 보간된다. 월드 위치로 무늬를 다시 만들지 않는다.
                o.fog=ComputeFogFactor(o.positionCS.z);return o;
            }
            half4 frag(Varyings v):SV_Target
            {
                InputData inputData=(InputData)0;
                inputData.positionWS=v.positionWS;
                inputData.normalWS=normalize(v.normalWS);
                inputData.viewDirectionWS=GetWorldSpaceNormalizeViewDir(v.positionWS);
                inputData.shadowCoord=TransformWorldToShadowCoord(v.positionWS);
                inputData.bakedGI=SampleSH(inputData.normalWS);
                inputData.vertexLighting=VertexLighting(v.positionWS,inputData.normalWS);
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.positionCS);
                inputData.shadowMask=half4(1,1,1,1);
                SurfaceData surface=(SurfaceData)0;
                surface.albedo=v.color.rgb*_BaseColor.rgb;
                surface.alpha=1;surface.normalTS=half3(0,0,1);
                surface.smoothness=_Smoothness;surface.occlusion=1;
                half4 result=UniversalFragmentPBR(inputData,surface);
                result.rgb=MixFog(result.rgb,v.fog);return result;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
