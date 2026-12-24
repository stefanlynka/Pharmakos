Shader "Pharmakos/HubrisEyes"
{
    // The dark of the HECATOMB moment, with two eye-shaped pools of light that open over the player's portrait
    // (HubrisMoment drives it). A full-screen UI Image: it darkens what's under it except inside the eyes, and adds a
    // little of the god's light there. Lengths are in screen heights.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Dark ("Darkness", Range(0, 1)) = 0
        _Open ("Eyes open", Range(0, 1)) = 0
        _Center ("Between the eyes (screen 0-1)", Vector) = (0.5, 0.3, 0, 0)
        _Aspect ("Screen width / height", Float) = 1.7778
        _Eye ("Half width, half height, distance from centre, slant", Vector) = (0.22, 0.115, 0.185, 0.16)
        _Soft ("Edge softness", Range(0.002, 0.1)) = 0.022
        _Bridge ("Light between the eyes (radius, strength)", Vector) = (0.13, 0.75, 0, 0)
        _Iris ("Pupil radius, ring radius, ring width, ring strength", Vector) = (0.036, 0.066, 0.016, 0.2)
        _Tint ("The god's light", Color) = (1, 0.86, 0.55, 1)
        _Beam ("Light added in the pools", Range(0, 1)) = 0.05
        _Lift ("How much the pools brighten what they fall on", Range(0, 4)) = 1.6
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always

        CGINCLUDE
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            float _Dark, _Open, _Aspect, _Soft, _Beam, _Lift;
            float4 _Center, _Eye, _Bridge, _Iris;
            fixed4 _Tint;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            // side: -1 left eye, 1 right. Returns the pool of light (x) and the iris ring in it (y).
            float2 Eye(float2 p, float side)
            {
                float2 q = float2((p.x - side * _Eye.z) * side, p.y); // x runs from the inner corner outward
                q.y -= q.x * _Eye.w;                                    // the inner corners sit lower: a glare
                float u = q.x / _Eye.x;
                float lid = _Eye.y * _Open * saturate(1 - u * u);
                float upper = lid * 0.8, lower = lid;                   // the upper lid presses down
                float edge = q.y > 0 ? upper - q.y : lower + q.y;
                float pool = smoothstep(-_Soft * 0.35, _Soft, edge) * step(abs(u), 1) * smoothstep(0.02, 0.2, _Open);
                float r = length(q);
                float pupil = smoothstep(_Iris.x - 0.008, _Iris.x + 0.006, r);
                float ring = exp(-pow((r - _Iris.y) / _Iris.z, 2));
                return float2(pool * lerp(0.05, 1, pupil), pool * ring);
            }

            void Light(float2 uv, out float light, out float ring)
            {
                float2 p = (uv - _Center.xy) * float2(_Aspect, 1);
                float2 l = Eye(p, -1), r = Eye(p, 1);
                float bridge = smoothstep(_Bridge.x, _Bridge.x * 0.35, length(p * float2(1, 0.9))) * _Bridge.y * _Open;
                light = max(max(l.x, r.x), bridge);
                ring = max(l.y, r.y);
            }

            // The dark everywhere but in the pools, and a little of the god's light in them
            fixed4 fragDark(v2f i) : SV_Target
            {
                float light, ring;
                Light(i.uv, light, ring);
                float alpha = _Dark * (1 - light);
                float3 glow = _Tint.rgb * (light * _Beam + ring * _Iris.w) * _Dark;
                return fixed4(glow, alpha) * i.color.a;
            }

            // The pools brighten the board itself: result = board * (1 + lift)
            fixed4 fragLift(v2f i) : SV_Target
            {
                float light, ring;
                Light(i.uv, light, ring);
                return fixed4(_Tint.rgb * (light * 0.6 + ring) * _Lift * _Dark * i.color.a, 0);
            }
        ENDCG

        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDark
            ENDCG
        }

        Pass
        {
            Blend DstColor One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragLift
            ENDCG
        }
    }
}
