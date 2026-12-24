Shader "Pharmakos/BrushStrokeReveal"
{
    // Animation state comes from vertex color (SpriteRenderer.color / particle color) so strokes keep batching:
    //   r = reveal progress (0 hidden -> 1 fully painted in)
    //   g = erase progress  (0 nothing wiped -> 1 fully wiped)
    //   b = per-stroke noise seed (shifts the bristle pattern)
    //   a = overall opacity
    // The stroke travels along _StrokeAngle in the sprite's UV space (0 = bottom to top, 45 = bottom-left to top-right).
    // Changing the angle per renderer needs a MaterialPropertyBlock, which breaks batching for that renderer, so for
    // large numbers of strokes keep the angle at 0 and rotate the transforms instead.
    // Requires sprites that are not packed into a Sprite Atlas, so UVs span 0-1 across the sprite.
    // Living paint (optional, _LIVING_PAINT; Docs/StyleGuide.md "Effects (VFX)"): a dark contour round each stroke's
    // painted shape, a dark band eating in ahead of the wipe (the stroke chars away rather than vanishing), and paint
    // flowing through the still silhouette: a seamless brush texture (R paint, G bristle) scrolls along the stroke,
    // streaking its colour and tearing its edges so they lick. Off by default, so plain strokes are unchanged.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HDR] _Color ("Tint", Color) = (1, 1, 1, 1)
        _NoiseTex ("Edge Noise (R)", 2D) = "gray" {}
        _EdgeNoise ("Edge Noise Amount", Range(0, 1)) = 0.3
        _EdgeSoftness ("Edge Softness", Range(0.001, 0.5)) = 0.06
        _StrokeAngle ("Stroke Angle (degrees clockwise from up)", Range(-180, 180)) = 0
        [Toggle(_USE_STROKE_ORDER)] _UseStrokeOrder ("Use Stroke Order Map", Float) = 0
        _StrokeOrderTex ("Stroke Order (R: 0 paints first, 1 paints last)", 2D) = "black" {}
        [Header(Living paint)]
        [Toggle(_LIVING_PAINT)] _LivingPaint ("Living Paint", Float) = 0
        [HDR] _ContourColor ("Contour Colour", Color) = (0.3, 0.04, 0.02, 1)
        _ContourWidth ("Contour Width (sprite UV)", Range(0.002, 0.1)) = 0.03
        _ContourStrength ("Contour Strength", Range(0, 1)) = 0.8
        _CharWidth ("Char Band Ahead Of The Wipe", Range(0, 0.4)) = 0.12
        [NoScaleOffset] _FlowTex ("Flow Brush (R paint, G bristle)", 2D) = "white" {}
        _FlowScale ("Flow Scale (x across, y along)", Vector) = (1.2, 0.8, 0, 0)
        _FlowSpeed ("Flow Speed (along the stroke)", Float) = 0.6
        _FlowStreak ("Flow Streaks", Range(0, 1)) = 0.5
        _FlowErode ("Flow Tears The Edges", Range(0, 1)) = 0.5
        // Fire wants a crisp cut edge; smoke wants to melt into what's behind it. 0 leaves the stroke as it was.
        _PaintSoftness ("Soft Edge (smoke)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "False"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _USE_STROKE_ORDER
            #pragma shader_feature_local _LIVING_PAINT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);
            TEXTURE2D(_StrokeOrderTex);
            SAMPLER(sampler_StrokeOrderTex);
            TEXTURE2D(_FlowTex);
            SAMPLER(sampler_FlowTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float4 _NoiseTex_ST;
                half _EdgeNoise;
                half _EdgeSoftness;
                float _StrokeAngle;
                half4 _ContourColor;
                half _ContourWidth;
                half _ContourStrength;
                half _CharWidth;
                float4 _FlowScale;
                half _FlowSpeed;
                half _FlowStreak;
                half _FlowErode;
                half _PaintSoftness;
            CBUFFER_END

            // Mean alpha over two wide rings: how deep inside the paint this pixel is, falling off gently past the edge
            float WideInside(float2 uv)
            {
                float sum = 0;
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * (PI / 8.0);
                    float radius = (i % 2) == 0 ? 0.045 : 0.09;
                    sum += SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv + float2(sin(angle), cos(angle)) * radius, 0).a;
                }
                return sum / 16.0;
            }

            // 0 at the corner the stroke starts from, 1 at the opposite corner, for any angle.
            float StrokeCoordinate(float2 uv)
            {
                float angleRad = _StrokeAngle * (PI / 180.0);
                float2 dir = float2(sin(angleRad), cos(angleRad));
                float extent = abs(dir.x) + abs(dir.y);
                return dot(uv - 0.5, dir) / extent + 0.5;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

                #if defined(_USE_STROKE_ORDER)
                    float t = SAMPLE_TEXTURE2D(_StrokeOrderTex, sampler_StrokeOrderTex, input.uv).r;
                #else
                    float t = StrokeCoordinate(input.uv);
                #endif

                float2 noiseUV = input.uv * _NoiseTex_ST.xy + _NoiseTex_ST.zw + float2(input.color.b * 7.31, input.color.b * 3.17);
                float n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUV).r;
                float halfNoise = _EdgeNoise * 0.5;
                t += (n - 0.5) * _EdgeNoise;

                // Remap so progress 0 is fully hidden and 1 is fully shown regardless of noise and softness.
                float s = _EdgeSoftness;
                float reveal = lerp(-halfNoise - s, 1.0 + halfNoise, input.color.r);
                float erase = lerp(-halfNoise - s, 1.0 + halfNoise, input.color.g);
                float shown = smoothstep(t - s, t, reveal) * (1.0 - smoothstep(t - s, t, erase));

                half3 rgb = tex.rgb * _Color.rgb;
                half a = tex.a;

                #if defined(_LIVING_PAINT)
                    // How far inside the painted shape this pixel is: the mean alpha on a ring round it. Near the
                    // edge (and in the gaps between bristles) the ring catches empty canvas.
                    float r = _ContourWidth;
                    float ring = 0;
                    ring += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( r, 0)).a;
                    ring += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-r, 0)).a;
                    ring += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0,  r)).a;
                    ring += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0, -r)).a;
                    ring += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( r,  r) * 0.7071).a;
                    ring += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-r,  r) * 0.7071).a;
                    ring += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( r, -r) * 0.7071).a;
                    ring += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-r, -r) * 0.7071).a;
                    float inside = ring * 0.125;
                    float edge = 1.0 - smoothstep(0.64, 0.9, inside);   // a narrow, sharp band: a half-blend reads as mud

                    // Paint flowing along the stroke through its still shape
                    float seed = input.color.b;
                    float2 flowUV = float2(input.uv.x * _FlowScale.x + seed * 5.37,
                                           input.uv.y * _FlowScale.y - _Time.y * _FlowSpeed + seed * 2.91);
                    half2 flow = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, flowUV).rg;
                    rgb *= lerp(1.0, 0.7 + 0.6 * flow.g, _FlowStreak);
                    // Gaps in the flowing paint tear the edges, so the silhouette licks instead of sitting still
                    float torn = saturate(1.0 - (1.0 - flow.r) * _FlowErode * edge * 1.5);
                    float softAlpha = a;
                    a *= torn;

                    // Crisp painted edges: a dark rim at low opacity reads as a muddy halo, so the soft alpha fringe
                    // is tightened and the contour sits inside the paint
                    a = smoothstep(0.28, 0.42, a);

                    // Soft (smoke): the paint thins out toward its edge and the dark rim is a slow shade, not a line
                    if (_PaintSoftness > 0.001)
                    {
                        float deep = WideInside(input.uv);
                        softAlpha = saturate(softAlpha * 1.2) * smoothstep(0.2, 0.9, deep) * lerp(1.0, torn, 0.35);
                        a = lerp(a, softAlpha, _PaintSoftness);
                        edge = lerp(edge, 1.0 - smoothstep(0.35, 0.95, deep), _PaintSoftness);
                    }

                    // The stroke chars away: a dark band runs ahead of the wipe
                    float charBand = _CharWidth > 0 ? smoothstep(t - s - _CharWidth, t - s, erase) * step(0.001, input.color.g) : 0;
                    float contour = saturate(max(edge * _ContourStrength, charBand));
                    rgb = lerp(rgb, _ContourColor.rgb, contour);
                #endif

                half alpha = a * _Color.a * input.color.a * shown;
                clip(alpha - 0.001);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
