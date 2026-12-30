// Soft glow in the air around a lamp. Every quad turns to the camera on its own.
Shader "Hotel/Poswiata"
{
    Properties
    {
        _Color ("Kolor", Color) = (1,.80,.52,1)
        _Strength ("Siła", Range(0,1)) = .3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcColor
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Wypiek.cginc"

            float4 _Color;
            float _Strength;

            struct Glow { float4 clipPos : SV_POSITION; float2 uv : TEXCOORD0; float power : TEXCOORD1; };

            Glow vert(RoomInput v)
            {
                Glow o;
                // uv1.x holds the size of the quad, its middle is the lamp.
                float size = v.uv1.x;
                float3 middle = v.vertex.xyz - float3((v.uv - .5) * size, 0);
                float3 world = mul(unity_ObjectToWorld, float4(middle, 1)).xyz;
                float3 room = world - float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23) + _Anchor.xyz;
                float3 p = mul(UNITY_MATRIX_V, float4(world, 1)).xyz;
                // Towards the camera, so that the wall behind the lamp does not cut it.
                float reach = min(size * .45, max(length(p) - .4, 0));
                float scale = (length(p) - reach) / max(length(p), 1e-3);
                p *= scale;
                p.xy += (v.uv - .5) * size * scale;
                o.clipPos = mul(UNITY_MATRIX_P, float4(p, 1));
                o.uv = v.uv * 2 - 1;
                o.power = (v.color.r + v.color.g) * LampsAt(room.z) + v.color.b * _Power.y;
                return o;
            }

            float4 frag(Glow i) : SV_Target
            {
                float r = saturate(1 - length(i.uv));
                float3 c = ToLinear(_Color.rgb) * (i.power * _Strength * r * r * (.35 + .65 * r));
            #ifdef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c) * r;
            #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
