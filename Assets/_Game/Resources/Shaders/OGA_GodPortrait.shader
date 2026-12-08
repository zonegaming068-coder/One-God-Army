// Animated Epic Fantasy god portrait for the God Selection / Upgrade screens.
// The figure (soft mask) breathes on a slow 4 s loop while the background stays still, and original
// procedural electric arcs crackle around the open palm and the bolt hand. Everything is computed in
// the fragment shader, so it renders at the game's full frame rate with no extra textures but a tiny mask.
Shader "OneGodArmy/UI/GodPortrait"
{
    Properties
    {
        [PerRendererData] _MainTex ("Portrait", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _MaskTex ("Figure Mask (R)", 2D) = "white" {}
        _Period ("Loop Seconds", Float) = 4
        _Breath ("Breath Amount", Float) = 0.008
        _Sway ("Sway Amount", Float) = 0.0012
        _Aspect ("Width / Height", Float) = 0.914
        _Spark0 ("Spark 0 (xy centre, z radius)", Vector) = (0.2, 0.3, 0.085, 0)
        _Spark1 ("Spark 1 (xy centre, z radius)", Vector) = (0.87, 0.62, 0.06, 0)
        _Bolt ("Bolt segment (x0,y0,x1,y1)", Vector) = (0.79, 0.3, 0.97, 0.98)
        _Eyes ("Eyes (xy)", Vector) = (0.455, 0.905, 0, 0)
        _Electric ("Electric Colour", Color) = (0.45, 0.78, 1, 1)
        _Intensity ("Effect Intensity", Float) = 1

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; };

            sampler2D _MainTex, _MaskTex;
            fixed4 _Color, _Electric;
            float4 _ClipRect, _Spark0, _Spark1, _Bolt, _Eyes;
            float _Period, _Breath, _Sway, _Aspect, _Intensity;

            v2f vert (appdata v)
            {
                v2f o;
                o.world = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash11(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float noise1(float x) { float i = floor(x); float f = frac(x); f = f * f * (3 - 2 * f); return lerp(hash11(i), hash11(i + 1), f); }
            // Value noise that repeats every P cells (seamless around a circle), re-seeded by s.
            float noiseP(float x, float P, float s) { float i = floor(x); float f = frac(x); f = f * f * (3 - 2 * f); return lerp(hash11(fmod(i, P) + s), hash11(fmod(i + 1, P) + s), f); }

            // Crackling arcs around a point: a jagged ring that is only partly lit, re-rolled ~14 times a second.
            float Arcs(float2 uv, float4 s, float t, float seed)
            {
                float2 p = (uv - s.xy) * float2(_Aspect, 1);
                float r = length(p);
                float a = atan2(p.y, p.x) / 6.2831853 + 0.5;
                float step = floor(t * 14 + seed * 7);
                float jag = (noiseP(a * 22, 22, step * 3.1) - 0.5) * 0.35 + (noiseP(a * 61, 61, step * 1.7 + 5) - 0.5) * 0.12;
                float ring = s.z * (0.8 + 0.25 * hash11(step + seed)) * (1 + jag);
                float d = abs(r - ring);
                float lit = smoothstep(0.45, 0.8, noiseP(a * 5, 5, step * 2.3 + seed * 11));
                float core = (1 - smoothstep(0.0, 0.0035, d)) * lit;
                float glow = exp(-d * 160) * lit * 0.5;
                float inner = exp(-r / max(0.001, s.z) * 2.2) * (0.25 + 0.2 * noise1(t * 9 + seed));
                return core + glow + inner;
            }

            float SegDist(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                float h = saturate(dot(pa, ba) / dot(ba, ba));
                return length(pa - ba * h);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                float ph = t * 6.2831853 / max(0.1, _Period);
                float m = tex2D(_MaskTex, i.uv).r;

                // Figure breathes up from the ground; background (mask 0) never moves.
                float2 disp;
                disp.y = -sin(ph) * _Breath * saturate(i.uv.y * 1.1);
                disp.x = sin(ph * 0.5 + i.uv.y * 2.5) * _Sway * i.uv.y;
                float2 uv = i.uv + disp * m;

                fixed4 col = tex2D(_MainTex, uv) * i.color;

                // Effects travel with the figure.
                float2 fuv = uv;
                float e = 0;
                e += Arcs(fuv, _Spark0, t, 1.0);
                e += Arcs(fuv, _Spark1, t, 2.0) * 0.85;
                float bolt = exp(-SegDist(fuv * float2(_Aspect, 1), _Bolt.xy * float2(_Aspect, 1), _Bolt.zw * float2(_Aspect, 1)) * 70);
                float surge = 0.35 + 0.65 * pow(noise1(t * 3.3), 2) + 0.4 * step(0.93, hash11(floor(t * 14)));
                e += bolt * surge * 0.45;
                float2 de = (fuv - _Eyes.xy) * float2(_Aspect, 1);
                e += exp(-dot(de, de) * 2600) * (0.35 + 0.25 * sin(ph * 2)) ;
                e *= _Intensity;

                col.rgb += _Electric.rgb * e + saturate(e - 0.8) * 0.6;

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
