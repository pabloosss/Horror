Shader "Hotel/Wnetrze"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Wzór", 2D) = "white" {}
        _Tile ("Powtórzenia na metr", Vector) = (1,1,0,0)
        [Toggle(_PATTERN)] _Pattern ("Tekstura to maska trzech kolorów", Float) = 0
        _Color ("Kolor", Color) = (1,1,1,1)
        _Color2 ("Kolor wzoru (R)", Color) = (1,1,1,1)
        _Color3 ("Drugi kolor wzoru (G)", Color) = (0,0,0,1)
        [Toggle(_RELIEF)] _Relief ("Mapa normalnych", Float) = 0
        [NoScaleOffset] _BumpMap ("Wypukłości", 2D) = "bump" {}
        _Smooth ("Gładkość", Range(0,1)) = .3
        _Metal ("Metal", Range(0,1)) = 0
        _Emission ("Siła świecenia", Float) = 0
        _EmissionColor ("Kolor świecenia", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Ukryte strony", Float) = 2
    }
    SubShader
    {
        // Batching would lose the position of the object inside its room.
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            Cull [_Cull]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma shader_feature_local _PATTERN
            #pragma shader_feature_local _RELIEF
            #include "Wypiek.cginc"

            sampler2D _MainTex, _BumpMap;
            float4 _Tile, _Color, _Color2, _Color3, _EmissionColor;
            float _Smooth, _Metal, _Emission;

            RoomVaryings vert(RoomInput v)
            {
                RoomVaryings o = RoomVertex(v);
                o.uv.xy *= _Tile.xy;
                return o;
            }

            float4 frag(RoomVaryings i, float side : VFACE) : SV_Target
            {
                float3 tex = tex2D(_MainTex, i.uv.xy).rgb;
                float3 tint = ToLinear(_Color.rgb);
                float3 albedo;
            #ifdef _PATTERN
                // Same mix as in Blender: colours are blended as they look on the screen.
                #ifdef UNITY_COLORSPACE_GAMMA
                    float3 a = _Color.rgb, b = _Color2.rgb, c = _Color3.rgb;
                #else
                    float3 a = LinearToGammaSpace(_Color.rgb), b = LinearToGammaSpace(_Color2.rgb), c = LinearToGammaSpace(_Color3.rgb);
                #endif
                albedo = GammaToLinearSpace(lerp(lerp(a, b, tex.r), c, tex.g) * tex.b * 2);
            #else
                albedo = ToLinear(tex) * tint;
            #endif

                float3 normal = normalize(i.normal) * (side < 0 ? -1 : 1);
            #ifdef _RELIEF
                // Tangent frame from the derivatives of position and texture coordinates.
                float3 dp1 = ddx(i.world), dp2 = ddy(i.world);
                float2 du1 = ddx(i.uv.xy), du2 = ddy(i.uv.xy);
                float3 p1 = cross(normal, dp1), p2 = cross(dp2, normal);
                float3 t = p2 * du1.x + p1 * du2.x, bt = p2 * du1.y + p1 * du2.y;
                float k = rsqrt(max(max(dot(t, t), dot(bt, bt)), 1e-20));
                float3 n = tex2D(_BumpMap, i.uv.xy).rgb * 2 - 1;
                normal = normalize(t * k * n.x + bt * k * n.y + normal * n.z);
            #endif

                float3 light = BakedLight(i.uv.zw, i.room.z);
                float3 rgb = Surface(albedo, _Metal, _Smooth, normal, light, i);
                float glow = (i.glow.r + i.glow.g) * LampsAt(i.room.z) + i.glow.b * _Power.y;
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                rgb += albedo * ToLinear(_EmissionColor.rgb) * (_Emission * glow * (.74 + .26 * abs(dot(normal, view))));
                return float4(ToScreen(rgb * _Exposure, i.clipPos.xy), 1);
            }
            ENDCG
        }
    }
}
