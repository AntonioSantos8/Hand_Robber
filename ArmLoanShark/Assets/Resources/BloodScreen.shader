// Sangue escorrendo pela tela, todo procedural (sem textura). Feito pra uma RawImage que cobre a
// tela inteira num Canvas. _Progress vai de 0 (nada) a 1 (escorrido até embaixo).
Shader "UI/BloodScreen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Progress ("Progress", Range(0, 1)) = 0
        _Columns ("Columns", Float) = 26
        _Seed ("Seed", Float) = 3.7
        _Aspect ("Aspect (width / height)", Float) = 1.7777
        _BloodColor ("Blood", Color) = (0.45, 0.01, 0.01, 1)
        _DarkColor ("Blood Edge", Color) = (0.16, 0, 0, 1)
        _VignetteColor ("Vignette", Color) = (0.08, 0, 0, 1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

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
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            float _Progress;
            float _Columns;
            float _Seed;
            float _Aspect;
            float4 _BloodColor;
            float4 _DarkColor;
            float4 _VignetteColor;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float hash1 (float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            // smoothstep que aceita a > b (borda invertida), igual ao protótipo.
            float ss (float a, float b, float x)
            {
                float t = saturate((x - a) / (b - a));
                return t * t * (3.0 - 2.0 * t);
            }

            // Uma camada de gotas. px/py em "unidades de coluna"; py = 0 no topo da tela.
            void DripLayer (float px, float py, float progress, float columns, float seed, float aa,
                            out float mask, out float spec, out float edge)
            {
                float col = floor(px);
                float fx = frac(px) - 0.5;
                float h1 = hash1(col + seed);
                float h2 = hash1(col * 1.37 + seed + 4.1);
                float h3 = hash1(col * 2.11 + seed + 8.3);

                // Nem toda coluna tem gota; as que têm variam de largura, atraso e velocidade.
                float width = lerp(0.12, 0.38, h2 * h2) * step(0.3, h1);
                float start = h3 * 0.35;
                float speed = lerp(0.55, 1.35, h1);
                float t = saturate((progress - start) / (1.0 - start));
                float len = (t * t) * speed * columns / 1.25 + 0.6;

                float k = saturate(py / max(len, 0.001));
                float w = width * lerp(1.15, 0.85, k);
                float fx2 = fx + sin(py * 1.7 + col * 3.1) * 0.035;

                float body = ss(w + aa, w - aa, abs(fx2)) * ss(len + aa, len - aa, py);
                float tipR = w * 1.35;
                float d = length(float2(fx2, (py - len) * 0.9));
                float tip = ss(tipR + aa, tipR - aa, d) * step(0.0001, t) * step(0.0001, width);

                mask = max(body, tip);
                spec = ss(0.04, 0.0, abs(fx2 + w * 0.45)) * mask * 0.16 * ss(0.15, 0.3, w);
                edge = ss(0.0, w * 0.7, w - abs(fx2));
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float u = i.uv.x;
                float y = 1.0 - i.uv.y;
                float px = u * _Aspect * _Columns;
                float py = y * _Columns;
                const float aa = 0.04;

                float m1, s1, e1, m2, s2, e2;
                DripLayer(px, py, _Progress, _Columns, _Seed, aa, m1, s1, e1);
                DripLayer(px * 0.55 + 0.5, py * 0.55, _Progress * 0.9, _Columns * 0.55, _Seed + 17.0, aa, m2, s2, e2);

                // Lâmina de sangue no topo com borda irregular.
                float band = _Progress * 0.22 + 0.03 * sin(u * 37.0) + 0.02 * sin(u * 91.0 + 1.3);
                float sheet = ss(band + 0.01, band - 0.01, y) * step(0.02, _Progress);

                float mask = max(max(m1, m2), sheet);
                float edge = max(max(e1 * m1, e2 * m2), sheet);
                float spec = max(s1, s2);
                float3 blood = lerp(_DarkColor.rgb, _BloodColor.rgb, edge) + spec;

                // Vinheta escura que fecha conforme o sangue escorre.
                float2 v = float2((u - 0.5) * _Aspect / 1.4, i.uv.y - 0.5);
                float vig = ss(0.35, 0.85, length(v)) * saturate(_Progress * 1.5) * 0.85;

                float alpha = saturate(mask * 0.97 + vig * (1.0 - mask));
                float3 rgb = (blood * mask + _VignetteColor.rgb * vig * (1.0 - mask)) / max(alpha, 0.0001);
                return fixed4(rgb, alpha * i.color.a);
            }
            ENDCG
        }
    }
}
