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
        #include "UnityCG.cginc"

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
            half3 solid = half3(i.uv_MainTex, i.uv2_Portrait.x);
            half glint = step(.84, solid.r);
            #if defined(UNITY_COLORSPACE_GAMMA)
                solid = LinearToGammaSpace(saturate(solid));
            #endif
            color = lerp(color, solid, insert);
            half eye = insert * i.color.g;
            // The blue mask separates the matte hair from the oral cavity.
            half enamel = insert * (1 - i.color.g) * i.color.b;

            half gray = dot(color, half3(.28, .61, .11));
            half3 negative = lerp(gray * half3(.28, .31, .34),
                                  gray * half3(.95, 1.14, 1.19), i.color.b);
            negative *= 1 - .93 * saturate(1.6 * i.color.g);
            negative = lerp(negative, half3(.051, .004, .008) * (.25 + gray), i.color.a);
            negative = lerp(negative, color, enamel);
            // A pinpoint of light remains in the black sockets as his pupils track you.
            negative = lerp(negative, color * (.008 + .77 * glint), eye);
            color = lerp(color, negative, _Monster);
            o.Albedo = color;
            o.Emission = .235 * color;
            o.Smoothness = .16 + .26 * insert * i.color.b;
            o.Alpha = 1;
        }
        ENDCG
    }
}
