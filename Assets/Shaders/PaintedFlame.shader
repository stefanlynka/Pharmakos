Shader "Pharmakos/PaintedFlame"
{
    // Painted brazier flame (see BrazierFire in FlickeringFireEffect.cs). The mesh is a few flame tongues, each a quad
    // stored at its pivot (the tongue's base) and turned to face the camera here: uv1 holds the corner offset in the
    // object's units, colour r a per-tongue seed and g its heat. Like the painted burn strokes it has a value range:
    // oxblood edges, an orange body and a pale-gold heart low in the flame. The tongues are torn into shape by the
    // painted fire strokes themselves (_BrushTex, Tools/VFX/build_flame_brush.py) scrolling up through them, and the
    // strokes' bristles streak the bands. Tongues face the camera's plane, so they point up the screen like a painting.
    // Alpha-blended, no depth write; their bases are sunk into the coals, which hide them.
    Properties
    {
        [HDR] _EmberColor ("Edge (oxblood)", Color) = (0.42, 0.06, 0.03, 1)
        [HDR] _FlameColor ("Body (orange)", Color) = (1.4, 0.45, 0.1, 1)
        [HDR] _CoreColor ("Heart (pale gold)", Color) = (2.4, 1.6, 0.8, 1)
        _Intensity ("Intensity", Float) = 1
        _EdgeAt ("Edge threshold", Range(0, 1)) = 0.08
        _BodyAt ("Body threshold", Range(0, 1)) = 0.3
        _CoreAt ("Heart threshold", Range(0, 1)) = 0.62
        _Softness ("Band softness", Range(0.001, 0.2)) = 0.035
        _Width ("Width", Range(0.1, 1)) = 0.42
        _Speed ("Speed", Float) = 1
        _Wobble ("Wobble", Range(0, 1)) = 0.35
        _Sway ("Sway", Range(0, 1)) = 0.25
        [NoScaleOffset] _BrushTex ("Brush (R paint, G bristle)", 2D) = "white" {}
        _BrushScale ("Brush scale (x across, y up)", Vector) = (0.7, 0.45, 0, 0)
        _Rise ("Brush rise speed", Float) = 0.35
        _Erode ("Tongue breakup", Range(0, 2)) = 0.9
        _Streak ("Brush streaks", Range(0, 0.5)) = 0.2
        _Billboard ("Point up the screen (0 = stand upright in the world)", Range(0, 1)) = 1
        _FollowUpright ("Lean with the brazier near the frame's edges (0 = straight up the screen)", Range(0, 1)) = 0.35
        _Seed ("Seed", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;   // the tongue's pivot
                float2 uv : TEXCOORD0;           // 0-1 across and up the tongue
                float2 corner : TEXCOORD1;       // corner offset from the pivot, object units (x across, y up)
                float4 color : COLOR;            // r seed, g heat
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 data : TEXCOORD1;        // seed, heat
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _EmberColor;
                half4 _FlameColor;
                half4 _CoreColor;
                half _Intensity;
                half _EdgeAt;
                half _BodyAt;
                half _CoreAt;
                half _Softness;
                half _Width;
                half _Speed;
                half _Wobble;
                half _Sway;
                half _Erode;
                half _Streak;
                half _Billboard;
                half _FollowUpright;
                float _Seed;
                float4 _BrushScale;
                half _Rise;
            CBUFFER_END

            TEXTURE2D(_BrushTex);
            SAMPLER(sampler_BrushTex);

            float Hash21(float2 p)
            {
                p = frac(p * float2(443.897, 441.423));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.y);
            }

            float Noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), u.x),
                            lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float total = 0, amp = 0.55, norm = 0;
                [unroll] for (int i = 0; i < 3; i++)
                {
                    total += Noise2(p) * amp;
                    norm += amp;
                    p = p * 2.03 + float2(13.1, 7.7);
                    amp *= 0.5;
                }
                return total / norm;
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 pivotWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 upColumn = float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21);
                float scale = length(upColumn);
                float3 objectUp = upColumn / max(scale, 1e-5);

                // Facing the camera's plane, like a painting. A camera looking down makes true verticals lean out
                // toward the edges of the frame, so straight up the screen reads as off-angle on a brazier near an
                // edge: _FollowUpright turns each tongue to the on-screen direction of the brazier's own upright
                // through its pivot (the perspective projection of that line), still flat to the camera.
                float3 camRight = UNITY_MATRIX_V[0].xyz;
                float3 camUp = UNITY_MATRIX_V[1].xyz;

                float3 pivotVS = TransformWorldToView(pivotWS);
                float3 upVS = TransformWorldToViewDir(objectUp);
                // d/dt of (P + tU).xy / -(P + tU).z at t = 0, up to a positive factor; an orthographic camera keeps U.xy
                float2 screenUp = unity_OrthoParams.w > 0.5 ? upVS.xy : upVS.xy * -pivotVS.z + pivotVS.xy * upVS.z;
                float screenUpLength = length(screenUp);
                screenUp = screenUpLength > 1e-5 ? screenUp / screenUpLength : float2(0, 1);
                screenUp = normalize(lerp(float2(0, 1), screenUp, _FollowUpright));

                float3 planeUp = camRight * screenUp.x + camUp * screenUp.y;
                float3 planeRight = camRight * screenUp.y - camUp * screenUp.x;
                float3 up = normalize(lerp(objectUp, planeUp, _Billboard));
                float3 right = normalize(lerp(camRight, planeRight, _Billboard));

                float3 positionWS = pivotWS + (right * input.corner.x + up * input.corner.y) * scale;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = input.uv;
                o.data = float2(input.color.r * 17.31 + _Seed, input.color.g);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float seed = i.data.x;
                float y = saturate(i.uv.y);
                float x = i.uv.x - 0.5;
                float t = _Time.y * _Speed + seed * 3.7;

                // Slow lean of the whole tongue, more at the top, and rising turbulence through it
                float sway = (Noise2(float2(t * 0.55, seed)) - 0.5) * 2.0 * _Sway * y * y;
                float n1 = Fbm(float2(x * 2.4 + seed, y * 1.7 - t * 1.1));
                float n2 = Fbm(float2(x * 5.2 + seed * 2.1, y * 3.4 - t * 1.9));
                float xd = x + sway + (n1 - 0.5) * _Wobble * (0.15 + y);

                // Teardrop: widest a fifth of the way up, tapering to a point
                float w = _Width * 0.5 * sqrt(saturate(y / 0.2)) * pow(saturate(1.0 - y), 0.8);
                float shape = saturate(1.0 - abs(xd) / max(w, 1e-3));

                // The painted fire strokes, scrolling up through the flame (Tools/VFX/build_flame_brush.py): where the
                // paint is thin the flame tears, so its edges and tongues are real brush marks
                float2 brushUV = float2(xd * _BrushScale.x + seed * 0.37, y * _BrushScale.y - t * _Rise);
                half2 brush = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, brushUV).rg;
                float gap = 1.0 - brush.r;

                // Hot low in the flame and down its middle, cooling up into the tips. Gaps in the paint eat into it,
                // more toward the edges and tips (they only ever take away, so the quad's edges never show)
                float heat = shape * (1.15 - 0.95 * y);
                heat -= gap * _Erode * (0.12 + 0.6 * y + 0.4 * (1.0 - shape));
                heat -= (n2 - 0.5) * 0.15 * shape;
                heat *= i.data.y;

                // The strokes' own light and dark streaks make the band edges ragged and painted
                float streak = brush.g;
                heat += (streak - 0.5) * _Streak * saturate(shape * 3.0);
                heat = min(heat, shape * 2.0);

                half soft = _Softness;
                half alpha = smoothstep(_EdgeAt, _EdgeAt + soft, heat) * smoothstep(0.04, 0.24, y);   // thin at the base, so where the tongue dips into the coals never shows as a line
                half toBody = smoothstep(_BodyAt - soft, _BodyAt + soft, heat);
                half toCore = smoothstep(_CoreAt - soft, _CoreAt + soft, heat);
                half3 color = lerp(_EmberColor.rgb, _FlameColor.rgb, toBody);
                color = lerp(color, _CoreColor.rgb, toCore);
                color *= 0.75 + 0.5 * streak;

                float flicker = 0.9 + 0.2 * Noise2(float2(t * 2.3, seed * 1.3));
                return half4(color * _Intensity * flicker, alpha);
            }
            ENDHLSL
        }
    }
}
