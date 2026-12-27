Shader "Winda/Helena"
{
    Properties
    {
        _MainTex ("Kolor", 2D) = "white" {}
        _Gaze ("Zmiana twarzy", Range(0,1)) = 0
        _Blend ("Udział drugiej postaci", Range(0,1)) = 0
        [Toggle] _Demon ("Druga postać", Float) = 0
        _EyeSpacing ("Rozstaw oczu w metrach", Float) = 0.064
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard

        sampler2D _MainTex;
        float4x4 _WorldToEyes;
        float _EyeSpacing, _Gaze, _Blend, _Demon;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float4 screenPos;
        };

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            // Both skins use the same fixed pattern in the mirror render target.
            // Each pixel belongs to exactly one form, regardless of draw order.
            float2 pixel = floor((i.screenPos.xy / i.screenPos.w) * _ScreenParams.xy);
            float noise = frac(52.982 * frac(dot(pixel, float2(.06711056, .00583715))));
            float threshold = (floor(256.0 * noise) + .5) / 256.0;
            clip((step(threshold, _Blend) - .5) * (_Demon - .5));

            half3 color = tex2D(_MainTex, i.uv_MainTex).rgb;
            // Metres relative to the midpoint of the eyes. UV layouts differ
            // between the two heads. The mask follows the animated skull.
            float3 p = mul(_WorldToEyes, float4(i.worldPos, 1)).xyz;
            float3 face = (p + float3(0, .026, 0)) / float3(.075, .13, .09);
            float pallor = _Gaze * (1 - smoothstep(.60, 1.12, dot(face, face)));
            half luma = dot(color, half3(.30, .59, .11));
            half3 cold = saturate(lerp(luma, color.r, .35) * half3(1.07, 1.18, 1.22));
            color = lerp(color, cold, .84 * pallor);

            float3 eye = float3(abs(p.x) - .5 * _EyeSpacing, p.yz) / float3(.019, .011, .024);
            float d = dot(eye, eye);
            float socket = 1 - smoothstep(.3, 5.0, d);
            float pupil = 1 - smoothstep(.40, 1.55, d);
            color *= 1 - .52 * _Gaze * socket;
            color *= 1 - .99 * smoothstep(0, .79, _Gaze) * pupil;

            // Match the other passenger under the same moving ceiling light.
            o.Albedo = color;
            o.Smoothness = .16;
            o.Emission = .235 * color;
            o.Alpha = 1;
        }
        ENDCG
    }
}
