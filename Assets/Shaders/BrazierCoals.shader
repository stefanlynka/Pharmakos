Shader "Pharmakos/BrazierCoals"
{
    // The bed of coals in a brazier's bowl (see FlickeringFireEffect). Unlit: dark charcoal (warped noise on the object's x/z)
    // with organic seams glowing in the painted fire's value bands, hottest in the
    // middle of the bed and breathing slowly. Opaque, so it hides the flames' base and the bowl's floor.
    Properties
    {
        _CoalDark ("Charcoal", Color) = (0.035, 0.025, 0.022, 1)
        _CoalLit ("Charcoal (lit face)", Color) = (0.16, 0.09, 0.06, 1)
        [HDR] _EmberColor ("Glow edge (oxblood)", Color) = (0.5, 0.06, 0.02, 1)
        [HDR] _FlameColor ("Glow (orange)", Color) = (1.6, 0.45, 0.08, 1)
        [HDR] _CoreColor ("Glow heart (pale gold)", Color) = (2.6, 1.6, 0.7, 1)
        _CellScale ("Lumps across the bed", Float) = 6
        _CrackWidth ("Seam width", Range(0.01, 0.5)) = 0.12
        _Radius ("Bed radius (object units)", Float) = 0.74
        _Heat ("Heat", Range(0, 2)) = 1
        _Speed ("Breathing speed", Float) = 0.35
        _Seed ("Seed", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalOS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _CoalDark;
                half4 _CoalLit;
                half4 _EmberColor;
                half4 _FlameColor;
                half4 _CoreColor;
                half _CellScale;
                half _CrackWidth;
                half _Radius;
                half _Heat;
                half _Speed;
                float _Seed;
            CBUFFER_END

            float2 Hash22(float2 p)
            {
                float3 a = frac(float3(p.xyx) * float3(443.897, 441.423, 437.195));
                a += dot(a, a.yzx + 19.19);
                return frac((a.xx + a.yz) * a.zy);
            }

            float Hash21(float2 p)
            {
                return Hash22(p).x;
            }

            float Noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), u.x),
                            lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), u.x), u.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.positionOS = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                return o;
            }

            float Fbm(float2 p)
            {
                float total = 0, amp = 0.55, norm = 0;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    total += Noise2(p) * amp;
                    norm += amp;
                    p = p * 2.07 + float2(13.1, 7.7);
                    amp *= 0.5;
                }
                return total / norm;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 xz = i.positionOS.xz;
                float2 p = xz * _CellScale + _Seed * 7.13;
                float t = _Time.y * _Speed;
                float r = length(xz) / max(_Radius, 1e-3);

                // Seams: the ridges of warped noise make organic crack lines between the lumps (no tidy cells)
                float2 warp = float2(Fbm(p * 0.5 + 3.3), Fbm(p * 0.5 + 8.1)) - 0.5;
                float ridge = 1.0 - abs(Fbm(p + warp * 2.2) * 2.0 - 1.0);
                float seam = smoothstep(1.0 - _CrackWidth, 1.0, ridge);
                // Lumps: broad soft value variation, the charcoal catching a little firelight on its tops
                float body = Fbm(p * 0.8 + 21.7);

                // Hot under the flames in the middle of the bed and cooling to the rim, in slowly drifting pools
                float pools = Fbm(xz * 2.6 + float2(_Seed, t * 0.5));
                float heat = saturate(1.3 - r * 1.15) * (0.35 + 0.9 * pools) * _Heat;

                // Glow lives in the seams and, where it's hottest, wells up between them
                float well = smoothstep(0.7, 1.05, heat) * smoothstep(0.45, 0.75, body);
                float glow = saturate(max(seam * heat * 1.15, well * 0.8));

                float facing = saturate(i.normalOS.y);
                half3 coal = lerp(_CoalDark.rgb, _CoalLit.rgb, smoothstep(0.35, 0.8, body) * facing * (1.0 - seam));
                // A film of ash on the cooler outer coals, in specks rather than a sheet
                float ashSpeck = smoothstep(0.62, 0.78, Fbm(p * 1.7 + 40.0));
                coal = lerp(coal, half3(0.13, 0.115, 0.105), ashSpeck * smoothstep(0.5, 0.95, r) * 0.45);

                half3 glowColor = lerp(_EmberColor.rgb, _FlameColor.rgb, smoothstep(0.4, 0.62, glow));
                glowColor = lerp(glowColor, _CoreColor.rgb, smoothstep(0.85, 0.97, glow));
                half3 color = lerp(coal, glowColor, smoothstep(0.12, 0.3, glow));
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
