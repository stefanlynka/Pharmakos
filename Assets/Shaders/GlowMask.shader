// Draws nothing, but blocks the see-through things behind it: an invisible sheet. The card and row glows are filled
// shapes whose middle is meant to be hidden by the object in front, so something with no solid face of its own (the
// painted row frames on the starting devotion screen) needs one of these behind it.
Shader "Pharmakos/GlowMask"
{
    SubShader
    {
        // After everything solid (so what it lies on still shows) and before the glows
        Tags { "Queue" = "Transparent-60" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
