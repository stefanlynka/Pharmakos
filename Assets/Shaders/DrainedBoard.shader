// The board a run ended on, behind the defeat screen (GameOverScreen): a still of the fight that loses its colour, then
// its light, from the edges in, as _Drain goes 0 to 1.
Shader "Pharmakos/UI/DrainedBoard"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "black" {}
        _Drain ("Drain", Range(0, 1)) = 0
        _Tint ("Drained Tint", Color) = (0.93, 0.86, 0.76, 1)
        _Colour ("Colour Left", Range(0, 1)) = 0.12
        _Light ("Light Left", Range(0, 1)) = 0.34
        _Edge ("Light Left at the Edges", Range(0, 1)) = 0.05
        _Blur ("Blur (pixels at 1080p)", Range(0, 8)) = 2.5
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            half _Drain, _Colour, _Light, _Edge, _Blur;
            half4 _Tint;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            // Two rings of eight, the inner one turned half a step, so lettering softens instead of doubling.
            half3 Sample(float2 uv)
            {
                float2 r = _Blur * _Drain * float2(9.0 / 16.0, 1.0) / 1080.0;
                half3 c = tex2D(_MainTex, uv).rgb * 2.0;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * 0.7853982;
                    c += tex2D(_MainTex, uv + r * float2(cos(a), sin(a))).rgb;
                    c += tex2D(_MainTex, uv + r * 0.55 * float2(cos(a + 0.3926991), sin(a + 0.3926991))).rgb * 1.5;
                }
                return c / 22.0;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half3 c = Sample(i.uv);
                half lum = dot(c, half3(0.2126, 0.7152, 0.0722));
                // colour goes first, the light after it
                half gone = saturate(_Drain * 1.6);
                c = lerp(c, lum * _Tint.rgb, gone * (1.0 - _Colour));
                float2 d = (i.uv - 0.5) * 2.0;
                half edge = smoothstep(0.25, 1.35, length(d));
                c *= lerp(1.0, lerp(_Light, _Edge, edge), smoothstep(0.15, 1.0, _Drain));
                return fixed4(c * i.color.rgb, i.color.a);
            }
            ENDCG
        }
    }
}
