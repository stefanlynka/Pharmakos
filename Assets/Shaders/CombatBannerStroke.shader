Shader "Pharmakos/CombatBannerStroke"
{
    // The combat banners' brush stroke (FightBanner drives it): glaze dragged across the board, clay showing between
    // the bristles. The texture is data (Tools/VFX/build_banner_stroke.py): R clay, G each bristle's lead or lag,
    // B wet sheen, A paint. _Reveal paints it in along its length and _Erase chars it away the same way.
    Properties
    {
        [PerRendererData] _MainTex ("Stroke", 2D) = "white" {}
        _Glaze ("Body", Color) = (0.078, 0.067, 0.063, 1)
        _Clay ("Between the bristles", Color) = (0.61, 0.29, 0.165, 1)
        _Heart ("Driest bristles, and the wet front", Color) = (0.85, 0.45, 0.25, 1)
        _Furrow ("Body in the bristles' furrows", Color) = (0.078, 0.067, 0.063, 1)
        _Grain ("How much the furrows show", Range(0, 1)) = 0
        _Sheen ("Wet sheen", Range(0, 0.3)) = 0.05
        _Rag ("How far bristles run ahead of each other", Range(0, 0.5)) = 0.16
        _Front ("Width of the wet front", Range(0.005, 0.2)) = 0.05
        _Char ("Width of the dark band ahead of the wipe", Range(0, 0.3)) = 0.12
        [Toggle] _Flip ("Painted from the right", Float) = 0
        _Reveal ("Painted in", Range(0, 1)) = 1
        _Erase ("Wiped away", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            sampler2D _MainTex;
            fixed4 _Glaze, _Clay, _Heart, _Furrow;
            float _Grain, _Sheen, _Rag, _Front, _Char, _Flip, _Reveal, _Erase;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                uv.x = lerp(uv.x, 1 - uv.x, _Flip);   // the texture is always painted from its left
                fixed4 data = tex2D(_MainTex, uv);

                // Fronts run from before the stroke to past its end whatever the bristle's lag
                float t = uv.x + data.g * _Rag;
                float full = 1 + _Rag;
                float reveal = lerp(-_Front, full + _Front, _Reveal);
                float erase = lerp(-0.02, full + 0.02, _Erase);
                float shown = smoothstep(0, 0.012, reveal - t) * smoothstep(0, 0.02, t - erase);

                // Squared: the blend is in linear light, where a faint streak would read as a bright one
                float3 body = lerp(_Glaze.rgb, _Furrow.rgb, _Grain * (1 - saturate(data.g * 2 - 0.5)));
                float3 rgb = lerp(body, _Clay.rgb, data.r * data.r);
                rgb = lerp(rgb, _Heart.rgb, saturate(data.r * 2 - 1.35));
                rgb += data.b * _Sheen * _Clay.rgb;

                float wet = (1 - smoothstep(0, _Front, reveal - t)) * step(_Reveal, 0.999);
                rgb = lerp(rgb, _Heart.rgb, wet * (0.35 + 0.5 * data.g));
                float charred = (1 - smoothstep(0, _Char, t - erase)) * step(0.001, _Erase);
                rgb *= 1 - 0.8 * charred;

                return fixed4(rgb, data.a * shown * i.color.a);
            }
            ENDCG
        }
    }
}
