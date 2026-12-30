// Floor indicator above the door: a lit numeral behind dark glass and two arrows.
Shader "Hotel/Wskaznik"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Cyfry i ich blask", 2D) = "black" {}
        _Digit ("Piętro", Range(-1,7)) = 0
        _Direction ("Kierunek jazdy", Range(-1,1)) = 0
        _Glow ("Podświetlenie", Range(0,1)) = 1
        _Lit ("Kolor światła", Color) = (1,.62,.22,1)
        _Wide ("Szerokość do wysokości", Float) = 2.42
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Wypiek.cginc"

            sampler2D _MainTex;
            float4 _Lit;
            float _Digit, _Direction, _Glow, _Wide;

            struct Varyings { float4 clipPos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.clipPos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // Triangle pointing up. Returns the shape and a soft glow around it.
            float2 Arrow(float2 p)
            {
                float d = max(abs(p.x) * .86 + p.y * .5, -p.y) - .085;
                float w = max(fwidth(d), 1e-4);
                return float2(1 - smoothstep(-w, w, d), exp(-max(d, 0) * 13));
            }

            float4 frag(Varyings i) : SV_Target
            {
                // Height of the glass is 1, its middle is 0.
                float2 p = (i.uv - .5) * float2(_Wide, 1);
                float minus = step(_Digit, -.5);
                float digit = floor(abs(_Digit) + .5);
                float row = floor(digit / 4);
                float2 cell = p + .5 - float2(.14 * minus, 0);
                float2 at = float2((digit - row * 4 + cell.x) / 4, (1 - row + cell.y) / 2);
                float inside = step(abs(cell.x - .5), .49);
                float3 mark = tex2Dgrad(_MainTex, at, ddx(cell) * float2(.25, .5), ddy(cell) * float2(.25, .5)).rgb * inside;
                float light = mark.r * 1.7 + mark.g * .30 + mark.b * .22;

                if (minus > .5)
                {
                    float d = max(abs(p.x + .21) - .107, abs(p.y) - .028);
                    float w = max(fwidth(d), 1e-4);
                    light += (1 - smoothstep(-w, w, d)) * 1.7 + exp(-max(d, 0) * 17) * .3;
                }
                float2 up = Arrow(p - float2(-.82, 0)), down = Arrow(float2(p.x - .82, -p.y));
                float rises = saturate(_Direction), falls = saturate(-_Direction);
                light += up.x * lerp(.035, 1.7, rises) + up.y * .30 * rises;
                light += down.x * lerp(.035, 1.7, falls) + down.y * .30 * falls;

                float3 rgb = ToLinear(_Lit.rgb) * (light * _Glow);
                // Dark glass catches a little of the ceiling lamp.
                rgb += float3(.010, .008, .006) + .012 * smoothstep(-.1, .5, p.y) * (1 - _CabinDim);
                return float4(ToScreen(rgb * 1.7, i.clipPos.xy), 1);
            }
            ENDCG
        }
    }
}
