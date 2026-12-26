Shader "OneGodArmy/Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _Flash ("Flash Amount", Range(0,1)) = 0
        _Shade ("Volume Shading", Range(0,1)) = 0
        _ShadeRadius ("Shading Radius (texels)", Float) = 7
        _OutlineColor ("Outline Color", Color) = (0.08,0.05,0.12,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _FlashColor;
                half _Flash;
                half _Shade;
                float _ShadeRadius;
                half4 _OutlineColor;
                float4 _MainTex_TexelSize;
            CBUFFER_END

            half A(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a; }
            

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                // SpriteRenderer.color reaches the shader either as vertex colour or as unity_SpriteColor
                // (SRP Batcher path); multiplying both is correct on every path, as URP's sprite shaders do.
                o.color = v.color * unity_SpriteColor;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                [branch] if (_Shade > 0.001)
                {
                    // Gives flat-coloured sprite art some volume: rounded shading from how deep a pixel sits inside
                    // the silhouette, a light rim on top edges, a shadow on bottom edges and a dark outline.
                    float2 ts = _MainTex_TexelSize.xy;
                    float r = _ShadeRadius;
                    half inner = (A(i.uv + float2( r, 0) * ts) + A(i.uv + float2(-r, 0) * ts) + A(i.uv + float2(0,  r) * ts) + A(i.uv + float2(0, -r) * ts)
                                + A(i.uv + float2( 0.7, 0.7) * r * ts) + A(i.uv + float2(-0.7, 0.7) * r * ts) + A(i.uv + float2(0.7, -0.7) * r * ts) + A(i.uv + float2(-0.7, -0.7) * r * ts)) * 0.125;
                    half up = A(i.uv + float2(-0.8, 2.2) * ts);
                    half down = A(i.uv + float2(0.6, -2.4) * ts);
                    half3 lit = tex.rgb * lerp(0.6, 1.14, inner * inner);
                    lit += (1 - up) * tex.a * 0.4 * _Shade;
                    lit *= 1 - (1 - down) * tex.a * 0.35 * _Shade;
                    tex.rgb = lerp(tex.rgb, lit, _Shade);
                    // outline around the silhouette
                    half o = max(max(A(i.uv + float2(2.2, 0) * ts), A(i.uv + float2(-2.2, 0) * ts)), max(A(i.uv + float2(0, 2.2) * ts), A(i.uv + float2(0, -2.2) * ts)));
                    half oa = saturate(o - tex.a) * _OutlineColor.a * _Shade;
                    half na = tex.a + oa * (1 - tex.a);
                    tex.rgb = (tex.rgb * tex.a + _OutlineColor.rgb * oa * (1 - tex.a)) / max(na, 0.001);
                    tex.a = na;
                }
                half4 c = tex * i.color;
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);
                return c;
            }
            ENDHLSL
        }
    }
}
