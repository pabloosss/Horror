// Round bakelite button of the lift. The numeral and the rim light up from inside.
Shader "Hotel/Przycisk"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Cyfry i ich blask", 2D) = "black" {}
        _Glow ("Podświetlenie", Range(0,1)) = 0
        _Ink ("Cyfra", Color) = (.93,.89,.78,1)
        _Lit ("Cyfra podświetlona", Color) = (1,.80,.40,1)
        _Body ("Bakelit", Color) = (.105,.092,.085,1)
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
            float4 _Ink, _Lit, _Body;
            float _Glow;

            RoomVaryings vert(RoomInput v)
            {
                RoomVaryings o = RoomVertex(v);
                return o;
            }

            float4 frag(RoomVaryings i) : SV_Target
            {
                float3 mark = tex2D(_MainTex, i.uv.xy).rgb;
                float2 p = (frac(i.uv.xy * float2(4, 2)) - .5) * 2;
                float r = length(p);
                float3 normal = normalize(i.normal);
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float on = 1 - _CabinDim;

                // The cabin lamp hangs in front of the panel and above it.
                float3 lamp = normalize(float3(-.55, .62, -.56));
                float light = (.16 + .62 * saturate(dot(normal, lamp))) * (.08 + .92 * on);
                float shine = pow(saturate(dot(normalize(lamp + view), normal)), 90) * .55 * on;
                float edge = pow(1 - saturate(dot(normal, view)), 4) * .10 * on;

                float3 rgb = ToLinear(_Body.rgb) * light + shine + edge;
                float3 ink = lerp(ToLinear(_Ink.rgb) * (.14 + .72 * light), ToLinear(_Lit.rgb) * 1.9, saturate(_Glow * 1.25));
                rgb = lerp(rgb, ink, mark.r);
                // Warm light under the cap: around the numeral and in a thin rim.
                float rim = smoothstep(.80, .90, r) * (1 - smoothstep(.95, 1.02, r));
                rgb += ToLinear(_Lit.rgb) * _Glow * (mark.g * .34 + mark.b * .16 + rim * 1.25);
                return float4(ToScreen(rgb * 1.7, i.clipPos.xy), 1);
            }
            ENDCG
        }
    }
}
