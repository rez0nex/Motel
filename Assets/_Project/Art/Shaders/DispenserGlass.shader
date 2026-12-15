Shader "Motel/Dispenser glass"
{
    Properties { _BaseColor("Tint", Color)=(.22,.54,.8,.29) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            struct V { float4 clip:SV_POSITION; float3 normal:TEXCOORD0; float3 pos:TEXCOORD1; };
            V vert(float3 p:POSITION,float3 n:NORMAL)
            {
                V o;
                o.clip=TransformObjectToHClip(p);o.pos=TransformObjectToWorld(p);
                o.normal=TransformObjectToWorldNormal(n);return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal),v=GetWorldSpaceNormalizeViewDir(i.pos);
                half rim=pow(1-saturate(dot(n,v)),3);
                float2 uv=GetNormalizedScreenSpaceUV(i.clip.xy)+TransformWorldToViewDir(n).xy*.007;
                half3 through=SampleSceneColor(uv)*lerp(1,_BaseColor.rgb,.45);
                half3 r=reflect(-v,n);
                half3 env=SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0,samplerunity_SpecCube0,r,2).rgb;
                half glint=pow(saturate(dot(r,normalize(float3(.45,.7,.39)))),32);
                half3 color=through*.62 + _BaseColor.rgb*.23 + (.12h+rim*.52h)*env + glint*.66h + rim*.2h;
                return half4(color,saturate(.32h+_BaseColor.a+rim*.27h));
            }
            ENDHLSL
        }
    }
}
