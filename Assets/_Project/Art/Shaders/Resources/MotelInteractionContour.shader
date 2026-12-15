Shader "Hidden/Motel/InteractionContour"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float4 maskVertex(float3 p:POSITION):SV_POSITION { return TransformObjectToHClip(p); }
        half4 focusMask():SV_Target { return 1.0h; }
        ENDHLSL
        Pass
        {
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex maskVertex
            #pragma fragment focusMask
            ENDHLSL
        }
        Pass
        {
            Cull Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment outline
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half readMask(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,uv,0).r; }
            half4 outline(Varyings input):SV_Target
            {
                float2 uv = input.texcoord;
                float2 p = _BlitTexture_TexelSize.xy * clamp(_ScreenParams.y / 760.,1.,3.);
                half m = readMask(uv);
                half near = max(max(readMask(uv+p*float2(1,0)),readMask(uv-p*float2(1,0))),
                                max(readMask(uv+p*float2(0,1)),readMask(uv-p*float2(0,1))));
                float2 q = p*.707;
                half diag = max(max(readMask(uv+q),readMask(uv-q)),
                                max(readMask(uv+q*float2(1,-1)),readMask(uv-q*float2(1,-1))));
                return half4(1.0h,.89h,.68h,saturate(max(near,diag)-m)*.82h);
            }
            ENDHLSL
        }
    }
}
