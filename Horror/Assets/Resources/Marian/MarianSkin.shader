Shader "Winda/MarianV2"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Ubranie i sylwetka", 2D) = "white" {}
        [NoScaleOffset] _Portrait ("Portret", 2D) = "white" {}
        _Monster ("Negatyw", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard

        sampler2D _MainTex, _Portrait;
        half _Monster;
        struct Input
        {
            float2 uv_MainTex;
            float2 uv2_Portrait;
            float4 color : COLOR;
        };

        // UVs and masks travel with the skin, including the independent lids,
        // moving irises and jaw. Solid inserts pack linear RGB in UV0.xy, UV1.x.
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            half insert = step(i.uv2_Portrait.y, -.5);
            half3 color = lerp(tex2D(_MainTex, i.uv_MainTex).rgb,
                               tex2D(_Portrait, i.uv2_Portrait).rgb, i.color.r);
            color = lerp(color, half3(i.uv_MainTex, i.uv2_Portrait.x), insert);
            half eye = insert * i.color.g;
            half enamel = insert * (1 - i.color.g);

            half gray = dot(color, half3(.28, .61, .11));
            half3 negative = lerp(gray * half3(.28, .31, .34),
                                  gray * half3(.95, 1.14, 1.19), i.color.b);
            negative *= 1 - .93 * saturate(1.6 * i.color.g);
            negative = lerp(negative, half3(.051, .004, .008) * (.25 + gray), i.color.a);
            negative = lerp(negative, color, enamel);
            // A pinpoint of light remains in the black sockets as his pupils track you.
            negative = lerp(negative, color * (.008 + .77 * step(.84, color.r)), eye);
            color = lerp(color, negative, _Monster);
            o.Albedo = color;
            o.Emission = .235 * color;
            o.Smoothness = .16 + .26 * insert;
            o.Alpha = 1;
        }
        ENDCG
    }
}
