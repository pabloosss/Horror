// A painting with 32 frames. Frame 0 is the ordinary picture, 1-19 the change, 20-31 a loop.
Shader "Hotel/Obraz"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("32 klatki, 8 x 4", 2D) = "white" {}
        _Color ("Kolor", Color) = (1,1,1,1)
        _Smooth ("Gładkość", Range(0,1)) = .42
        _Frame ("Klatka", Range(0,31)) = 0
        _Next ("Następna klatka", Range(0,31)) = 0
        _Alive ("Świecenie w ciemności", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma vertex RoomVertex
            #pragma fragment frag
            #pragma target 3.0
            #include "Wypiek.cginc"

            sampler2D _MainTex;
            float4 _Color;
            float _Smooth, _Frame, _Next, _Alive;

            // The mesh covers the first cell, in the top left corner.
            float2 Cell(float2 uv, float frame)
            {
                frame = floor(frame);
                float row = floor(frame / 8);
                // Half a texel of margin keeps the neighbours out of the edge.
                uv = clamp(uv, float2(.0004, .7508), float2(.1246, .9992));
                return uv + float2((frame - row * 8) / 8, -row / 4);
            }

            float4 frag(RoomVaryings i) : SV_Target
            {
                float2 dx = ddx(i.uv.xy), dy = ddy(i.uv.xy);
                float3 a = tex2Dgrad(_MainTex, Cell(i.uv.xy, _Frame), dx, dy).rgb;
                float3 b = tex2Dgrad(_MainTex, Cell(i.uv.xy, _Next), dx, dy).rgb;
                float3 albedo = ToLinear(lerp(a, b, frac(_Frame))) * ToLinear(_Color.rgb);
                float3 light = BakedLight(i.uv.zw, i.room.z);
                float3 rgb = Surface(albedo, 0, _Smooth, normalize(i.normal), light, i);
                rgb += albedo * (_Alive * .42);
                return float4(ToScreen(rgb * _Exposure, i.clipPos.xy), 1);
            }
            ENDCG
        }
    }
}
