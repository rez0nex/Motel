Shader "Motel/Soft contact"
{
    Properties { _BaseMap("Falloff", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V {float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0;};
            V vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o;o.positionCS=TransformObjectToHClip(p);o.uv=uv;return o;
            }
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            half4 frag(V i):SV_Target
            {
                return half4(.008,.003,.001,SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a);
            }
            ENDHLSL
        }
    }
}
